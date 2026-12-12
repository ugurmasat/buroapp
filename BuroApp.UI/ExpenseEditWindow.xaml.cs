using System.Globalization;
using System.Windows;
using BuroApp.Core.Entities;

namespace BuroApp.UI;

public partial class ExpenseEditWindow : Window
{
    private readonly int _caseId;

    public ExpenseEditWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
        TypeBox.ItemsSource = Enum.GetValues<ExpenseType>();
        TypeBox.SelectedItem = ExpenseType.CourtFee;
        DateBox.SelectedDate = DateTime.Today;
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
            db.Expenses.Add(new Expense
            {
                CaseFileId = _caseId,
                Type = (ExpenseType)TypeBox.SelectedItem,
                Amount = amount,
                ExpenseDate = DateOnly.FromDateTime(DateBox.SelectedDate ?? DateTime.Today),
                Description = string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(),
                ReceiptNo = string.IsNullOrWhiteSpace(ReceiptBox.Text) ? null : ReceiptBox.Text.Trim(),
                IsReimbursed = ReimbursedBox.IsChecked == true,
                ReimbursedDate = ReimbursedBox.IsChecked == true ? DateOnly.FromDateTime(DateTime.Today) : null,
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