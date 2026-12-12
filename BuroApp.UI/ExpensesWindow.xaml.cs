using System.Windows;
using BuroApp.Core;
using BuroApp.Core.Entities;
using BuroApp.Data;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class ExpensesWindow : Window
{
    private readonly int _caseId;

    public ExpensesWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
        NewButton.Visibility = Permissions.CanEditAccounting(App.CurrentUser!.Role) ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var c = await db.Cases.FirstOrDefaultAsync(x => x.Id == _caseId);
            if (c == null) { Close(); return; }
            CaseTitleText.Text = $"{c.FileNo} - {c.Title}";

            var list = await db.Expenses.AsNoTracking()
                .Where(x => x.CaseFileId == _caseId)
                .OrderByDescending(x => x.ExpenseDate).ToListAsync();

            Grid.ItemsSource = list;
            TotalText.Text = $"Toplam Masraf: {list.Sum(x => x.Amount):N2} TL";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new ExpenseEditWindow(_caseId) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }
}