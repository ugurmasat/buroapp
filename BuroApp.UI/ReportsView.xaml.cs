using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class ReportsView : UserControl
{
    private static readonly string[] MonthNames =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    };

    public ReportsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        var years = Enumerable.Range(DateTime.Today.Year - 4, 5).Reverse().ToList();
        YearBox.ItemsSource = years;
        YearBox.SelectedItem = DateTime.Today.Year;

        await LoadCaseProfitAsync();
        await LoadClientDebtAsync();
    }

    private async void YearBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => await LoadMonthlyAsync();

    private async Task LoadMonthlyAsync()
    {
        if (YearBox.SelectedItem is not int year) return;

        try
        {
            using var db = App.CreateDb();

            var payments = await db.Payments.AsNoTracking()
                .Where(p => p.PaymentDate.Year == year)
                .Select(p => new { p.PaymentDate.Month, p.Amount })
                .ToListAsync();

            var expenses = await db.Expenses.AsNoTracking()
                .Where(x => x.ExpenseDate.Year == year)
                .Select(x => new { x.ExpenseDate.Month, x.Amount })
                .ToListAsync();

            var rows = Enumerable.Range(1, 12).Select(m =>
            {
                var income = payments.Where(p => p.Month == m).Sum(p => p.Amount);
                var expense = expenses.Where(x => x.Month == m).Sum(x => x.Amount);
                return new { MonthName = MonthNames[m - 1], Income = income, Expense = expense, Net = income - expense };
            }).ToList();

            MonthlyGrid.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Aylık özet yüklenemedi: " + ex.Message);
        }
    }

    private async Task LoadCaseProfitAsync()
    {
        try
        {
            using var db = App.CreateDb();

            var cases = await db.Cases.AsNoTracking()
                .Include(c => c.Client)
                .Select(c => new { c.Id, c.FileNo, c.Title, ClientName = c.Client!.FullName })
                .ToListAsync();

            var agreements = await db.FeeAgreements.AsNoTracking()
                .Include(f => f.Installments)
                .Where(f => f.IsActive)
                .ToListAsync();

            var installmentToCase = agreements
                .SelectMany(a => a.Installments.Select(i => (i.Id, a.CaseFileId)))
                .ToDictionary(x => x.Id, x => x.CaseFileId);

            var payments = await db.Payments.AsNoTracking().ToListAsync();
            var expenses = await db.Expenses.AsNoTracking().ToListAsync();

            var rows = cases.Select(c =>
            {
                var income = payments
                    .Where(p => installmentToCase.TryGetValue(p.InstallmentId, out var cid) && cid == c.Id)
                    .Sum(p => p.Amount);
                var expense = expenses.Where(x => x.CaseFileId == c.Id).Sum(x => x.Amount);

                return new
                {
                    c.FileNo,
                    c.Title,
                    c.ClientName,
                    Income = income,
                    Expense = expense,
                    Profit = income - expense
                };
            }).OrderByDescending(r => r.Profit).ToList();

            CaseGrid.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Dosya kâr/zarar yüklenemedi: " + ex.Message);
        }
    }

    private async Task LoadClientDebtAsync()
    {
        try
        {
            using var db = App.CreateDb();

            var clients = await db.Clients.AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new { c.Id, c.FullName })
                .ToListAsync();

            var cases = await db.Cases.AsNoTracking()
                .Select(c => new { c.Id, c.ClientId })
                .ToListAsync();

            var agreements = await db.FeeAgreements.AsNoTracking()
                .Include(f => f.Installments)
                .Where(f => f.IsActive)
                .ToListAsync();

            var installmentToCase = agreements
                .SelectMany(a => a.Installments.Select(i => (i.Id, a.CaseFileId)))
                .ToDictionary(x => x.Id, x => x.CaseFileId);

            var payments = await db.Payments.AsNoTracking().ToListAsync();
            var expenses = await db.Expenses.AsNoTracking().Where(x => !x.IsReimbursed).ToListAsync();

            var rows = clients.Select(cl =>
            {
                var clientCaseIds = cases.Where(c => c.ClientId == cl.Id).Select(c => c.Id).ToList();
                var feeTotal = agreements.Where(a => clientCaseIds.Contains(a.CaseFileId)).Sum(a => a.TotalWithVat);
                var paidTotal = payments
                    .Where(p => installmentToCase.TryGetValue(p.InstallmentId, out var cid) && clientCaseIds.Contains(cid))
                    .Sum(p => p.Amount);
                var expenseTotal = expenses.Where(x => clientCaseIds.Contains(x.CaseFileId)).Sum(x => x.Amount);

                return new
                {
                    ClientName = cl.FullName,
                    FeeTotal = feeTotal,
                    PaidTotal = paidTotal,
                    ExpenseTotal = expenseTotal,
                    Balance = feeTotal + expenseTotal - paidTotal
                };
            }).Where(r => r.Balance != 0)
              .OrderByDescending(r => r.Balance)
              .ToList();

            DebtGrid.ItemsSource = rows;
            TotalDebtText.Text = $"Toplam Alacak: {rows.Sum(r => r.Balance):N2} TL";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Müvekkil borçları yüklenemedi: " + ex.Message);
        }
    }
}