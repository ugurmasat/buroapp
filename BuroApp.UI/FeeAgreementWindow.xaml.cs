using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BuroApp.Core;
using BuroApp.Core.Entities;
using BuroApp.Data;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class FeeAgreementWindow : Window
{
    private readonly int _caseId;
    private BuroDbContext? _db;
    private FeeAgreement? _agreement;
    private bool _canEdit;

    public FeeAgreementWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
        FeeTypeBox.ItemsSource = Enum.GetValues<FeeType>();
        CurrencyInput.Attach(FixedAmountBox);
        CurrencyInput.Attach(CaseValueBox);
        Loaded += async (_, _) => await LoadAsync();
        Closed += (_, _) => _db?.Dispose();
    }

    private async Task LoadAsync()
    {
        try
        {
            _db = App.CreateDb();
            var c = await _db.Cases.Include(x => x.Client).FirstOrDefaultAsync(x => x.Id == _caseId);
            if (c == null) { Close(); return; }
            CaseTitleText.Text = $"{c.FileNo} - {c.Title} ({c.Client?.FullName})";

            _canEdit = Permissions.CanEditAccounting(App.CurrentUser!.Role);

            _agreement = await _db.FeeAgreements.Include(f => f.Installments)
                .FirstOrDefaultAsync(f => f.CaseFileId == _caseId && f.IsActive);

            if (_agreement == null)
            {
                FeeTypeBox.SelectedItem = FeeType.Fixed;
                VatBox.Text = "20";
                SignedPicker.SelectedDate = DateTime.Today;
                InstallmentCountPanelFixed.Visibility = Visibility.Visible;
            }
            else
            {
                FeeTypeBox.SelectedItem = _agreement.FeeType;
                FixedAmountBox.Text = _agreement.FixedAmount.HasValue ? CurrencyInput.Format(_agreement.FixedAmount.Value) : "";
                CaseValueBox.Text = _agreement.CaseValue.HasValue ? CurrencyInput.Format(_agreement.CaseValue.Value) : "";
                PercentageBox.Text = _agreement.PercentageRate?.ToString(CultureInfo.InvariantCulture);
                VatBox.Text = _agreement.VatRate.ToString(CultureInfo.InvariantCulture);
                SignedPicker.SelectedDate = _agreement.SignedDate.ToDateTime(TimeOnly.MinValue);
                NotesBox.Text = _agreement.Notes;
                InstallmentCountPanelFixed.Visibility = Visibility.Collapsed;

                await RefreshInstallmentsAsync();
                UpdateTotalText();
            }

            UpdatePanels();
            SaveButton.Visibility = _canEdit ? Visibility.Visible : Visibility.Collapsed;
            if (!_canEdit) RootPanel.IsEnabled = false;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Yüklenemedi: " + ex.Message;
        }
    }

    private void UpdatePanels()
    {
        var isFixed = (FeeType?)FeeTypeBox.SelectedItem == FeeType.Fixed;
        FixedPanel.Visibility = isFixed ? Visibility.Visible : Visibility.Collapsed;
        PercentPanel.Visibility = isFixed ? Visibility.Collapsed : Visibility.Visible;
    }

    private void FeeTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePanels();

    private void UpdateTotalText()
    {
        if (_agreement == null) return;
        TotalText.Text = $"Toplam: {_agreement.CalculatedTotal:N2} TL  —  KDV Dahil: {_agreement.TotalWithVat:N2} TL";
    }

    // Her taksitin durumunu, o taksite yapılan tahsilatların toplamına göre yeniden hesaplar
    private async Task RefreshInstallmentsAsync()
    {
        if (_db == null || _agreement == null) return;

        foreach (var inst in _agreement.Installments)
        {
            var paid = await _db.Payments.AsNoTracking()
                .Where(p => p.InstallmentId == inst.Id)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            inst.Status = paid >= inst.Amount ? InstallmentStatus.Paid
                : paid > 0 ? InstallmentStatus.Partial
                : inst.DueDate < DateOnly.FromDateTime(DateTime.Today) ? InstallmentStatus.Overdue
                : InstallmentStatus.Pending;
        }
        await _db.SaveChangesAsync();

        InstallmentsGrid.ItemsSource = null;
        InstallmentsGrid.ItemsSource = _agreement.Installments.OrderBy(i => i.InstallmentNo).ToList();
    }

    private async void InstallmentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => await LoadPaymentsAsync();

    private async Task LoadPaymentsAsync()
    {
        AddPaymentButton.IsEnabled = _canEdit && InstallmentsGrid.SelectedItem is Installment;

        if (_db == null || InstallmentsGrid.SelectedItem is not Installment inst)
        {
            PaymentsGrid.ItemsSource = null;
            return;
        }

        PaymentsGrid.ItemsSource = await _db.Payments.AsNoTracking()
            .Include(p => p.RecordedByUser)
            .Where(p => p.InstallmentId == inst.Id)
            .OrderBy(p => p.PaymentDate).ToListAsync();
    }

    private async Task<decimal> GetRemainingAsync(int installmentId, decimal amount)
    {
        if (_db == null) return amount;
        var paid = await _db.Payments.AsNoTracking()
            .Where(p => p.InstallmentId == installmentId)
            .SumAsync(p => (decimal?)p.Amount) ?? 0;
        return amount - paid;
    }

    private async void AddPayment_Click(object sender, RoutedEventArgs e)
    {
        if (InstallmentsGrid.SelectedItem is not Installment inst) return;

        var remaining = await GetRemainingAsync(inst.Id, inst.Amount);
        if (new PaymentEditWindow(inst.Id, remaining) { Owner = this }.ShowDialog() == true)
        {
            await RefreshInstallmentsAsync();
            await LoadPaymentsAsync();
        }
    }
    private void PaymentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    => DeletePaymentButton.IsEnabled = _canEdit && PaymentsGrid.SelectedItem is Payment;

    private async void DeletePayment_Click(object sender, RoutedEventArgs e)
    {
        if (_db == null || PaymentsGrid.SelectedItem is not Payment p) return;
        if (MessageBox.Show($"{p.Amount:N2} TL tutarındaki tahsilat silinsin mi? Bu işlem geri alınamaz.",
            "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            var entity = await _db.Payments.FindAsync(p.Id);
            if (entity == null) return;
            _db.Payments.Remove(entity);
            await _db.SaveChangesAsync();
            await RefreshInstallmentsAsync();
            await LoadPaymentsAsync();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Silinemedi: " + ex.Message;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (_db == null) return;

        if (!decimal.TryParse(VatBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var vat))
        {
            ErrorText.Text = "KDV oranı geçersiz.";
            return;
        }

        var feeType = (FeeType)FeeTypeBox.SelectedItem;
        decimal? fixedAmount = null, caseValue = null, percentage = null;

        if (feeType == FeeType.Fixed)
        {
            if (!CurrencyInput.TryParse(FixedAmountBox.Text, out var fa) || fa <= 0)
            {
                ErrorText.Text = "Sabit tutar geçersiz.";
                return;
            }
            fixedAmount = fa;
        }
        else
        {
            if (!CurrencyInput.TryParse(CaseValueBox.Text, out var cv) || cv <= 0
                || !decimal.TryParse(PercentageBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var pr) || pr <= 0)
            {
                ErrorText.Text = "Dava değeri ve oran geçerli olmalı.";
                return;
            }
            caseValue = cv;
            percentage = pr;
        }

        try
        {
            if (_agreement == null)
            {
                if (!int.TryParse(InstallmentCountBox.Text, out var count) || count < 1) count = 1;

                _agreement = new FeeAgreement
                {
                    CaseFileId = _caseId,
                    FeeType = feeType,
                    FixedAmount = fixedAmount,
                    CaseValue = caseValue,
                    PercentageRate = percentage,
                    VatRate = vat,
                    SignedDate = DateOnly.FromDateTime(SignedPicker.SelectedDate ?? DateTime.Today),
                    Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim()
                };
                _db.FeeAgreements.Add(_agreement);

                var total = _agreement.TotalWithVat;
                var baseAmount = Math.Round(total / count, 2);
                decimal running = 0;
                for (int i = 1; i <= count; i++)
                {
                    var amount = i == count ? total - running : baseAmount;
                    running += amount;
                    _agreement.Installments.Add(new Installment
                    {
                        InstallmentNo = i,
                        Amount = amount,
                        DueDate = _agreement.SignedDate.AddMonths(i - 1)
                    });
                }
            }
            else
            {
                _agreement.FeeType = feeType;
                _agreement.FixedAmount = fixedAmount;
                _agreement.CaseValue = caseValue;
                _agreement.PercentageRate = percentage;
                _agreement.VatRate = vat;
                _agreement.SignedDate = DateOnly.FromDateTime(SignedPicker.SelectedDate ?? DateTime.Today);
                _agreement.Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim();
                _agreement.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            UpdateTotalText();
            InstallmentCountPanelFixed.Visibility = Visibility.Collapsed;
            await RefreshInstallmentsAsync();
            MessageBox.Show("Kaydedildi.");
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorText.Text = "Kayıt başka biri tarafından değiştirilmiş. Pencereyi kapatıp yeniden açın.";
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Kaydedilemedi: " + ex.Message;
        }
    }
}