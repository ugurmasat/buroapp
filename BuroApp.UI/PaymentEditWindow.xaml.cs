using System.Globalization;
using System.Windows;
using BuroApp.Core.Entities;

namespace BuroApp.UI;

public partial class PaymentEditWindow : Window
{
    private readonly int _installmentId;

    public PaymentEditWindow(int installmentId, decimal remaining)
    {
        InitializeComponent();
        _installmentId = installmentId;

        MethodBox.ItemsSource = Enum.GetValues<PaymentMethod>();
        MethodBox.SelectedItem = PaymentMethod.BankTransfer;
        DatePickerBox.SelectedDate = DateTime.Today;
        RemainingText.Text = $"Kalan Tutar: {remaining:N2} TL";
        AmountBox.Text = remaining > 0 ? remaining.ToString("0.##", CultureInfo.InvariantCulture) : "";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (!decimal.TryParse(AmountBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
        {
            ErrorText.Text = "Tutar geçerli olmalı.";
            return;
        }

        try
        {
            using var db = App.CreateDb();
            db.Payments.Add(new Payment
            {
                InstallmentId = _installmentId,
                Amount = amount,
                PaymentDate = DateOnly.FromDateTime(DatePickerBox.SelectedDate ?? DateTime.Today),
                Method = (PaymentMethod)MethodBox.SelectedItem,
                ReceiptNo = string.IsNullOrWhiteSpace(ReceiptBox.Text) ? null : ReceiptBox.Text.Trim(),
                Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim(),
                RecordedByUserId = App.CurrentUser!.Id
            });
            await db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Kaydedilemedi: " + ex.Message;
        }
    }
}