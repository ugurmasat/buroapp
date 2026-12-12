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
                NewInstallmentPanel.Visibility = Visibility.Visible;
            }
            else
            {
                FeeTypeBox.SelectedItem = _agreement.FeeType;
                FixedAmountBox.Text = _agreement.FixedAmount?.ToString(CultureInfo.InvariantCulture);
                CaseValueBox.Text = _agreement.CaseValue?.ToString(CultureInfo.InvariantCulture);
                PercentageBox.Text = _agreement.PercentageRate?.ToString(CultureInfo.InvariantCulture);
                VatBox.Text = _agreement.VatRate.ToString(CultureInfo.InvariantCulture);
                SignedPicker.SelectedDate = _agreement.SignedDate.ToDateTime(TimeOnly.MinValue);
                NotesBox.Text = _agreement.Notes;
                NewInstallmentPanel.Visibility = Visibility.Collapsed;
                InstallmentsGrid.ItemsSource = _agreement.Installments.OrderBy(i => i.InstallmentNo).ToList();
                UpdateTotalText();
            }

            UpdatePanels();
            SaveButton.Visibility = _canEdit ? Visibility.Visible : Visibility.Collapsed;
            if (!_canEdit) RootPanel.IsEnabled = false; // Kapat (X) her zaman çalışır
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
            if (!decimal.TryParse(FixedAmountBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var fa) || fa <= 0)
            {
                ErrorText.Text = "Sabit tutar geçersiz.";
                return;
            }
            fixedAmount = fa;
        }
        else
        {
            if (!decimal.TryParse(CaseValueBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var cv) || cv <= 0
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
            InstallmentsGrid.ItemsSource = _agreement.Installments.OrderBy(i => i.InstallmentNo).ToList();
            NewInstallmentPanel.Visibility = Visibility.Collapsed;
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

    private async void MarkPaid_Click(object sender, RoutedEventArgs e) => await SetStatus(InstallmentStatus.Paid);
    private async void MarkPending_Click(object sender, RoutedEventArgs e) => await SetStatus(InstallmentStatus.Pending);

    private async Task SetStatus(InstallmentStatus status)
    {
        if (_db == null || InstallmentsGrid.SelectedItem is not Installment inst) return;
        try
        {
            inst.Status = status;
            inst.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            InstallmentsGrid.Items.Refresh();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Güncellenemedi: " + ex.Message;
        }
    }
}