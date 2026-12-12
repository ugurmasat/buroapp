using System.Linq;
using System.Windows;
using BuroApp.Core;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class ClientLedgerWindow : Window
{
    private readonly int _clientId;

    public ClientLedgerWindow(int clientId)
    {
        InitializeComponent();
        _clientId = clientId;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var client = await db.Clients.FindAsync(_clientId);
            if (client == null) { Close(); return; }
            ClientNameText.Text = client.FullName;

            var cases = await db.Cases.AsNoTracking()
                .Where(c => c.ClientId == _clientId)
                .Select(c => new { c.Id, c.FileNo, c.Title })
                .ToListAsync();
            var caseIds = cases.Select(c => c.Id).ToList();

            var agreements = await db.FeeAgreements.AsNoTracking()
                .Include(f => f.Installments)
                .Where(f => caseIds.Contains(f.CaseFileId) && f.IsActive)
                .ToListAsync();

            var installmentIds = agreements.SelectMany(a => a.Installments).Select(i => i.Id).ToList();

            var payments = await db.Payments.AsNoTracking()
                .Where(p => installmentIds.Contains(p.InstallmentId))
                .ToListAsync();

            var expenses = await db.Expenses.AsNoTracking()
                .Where(x => caseIds.Contains(x.CaseFileId))
                .ToListAsync();

            var rows = cases.Select(c =>
            {
                var caseAgreements = agreements.Where(a => a.CaseFileId == c.Id).ToList();
                var caseInstallmentIds = caseAgreements.SelectMany(a => a.Installments).Select(i => i.Id).ToList();

                var feeTotal = caseAgreements.Sum(a => a.TotalWithVat);
                var paidTotal = payments.Where(p => caseInstallmentIds.Contains(p.InstallmentId)).Sum(p => p.Amount);
                var expenseTotal = expenses.Where(x => x.CaseFileId == c.Id && !x.IsReimbursed).Sum(x => x.Amount);

                return new
                {
                    c.FileNo,
                    c.Title,
                    FeeTotal = feeTotal,
                    PaidTotal = paidTotal,
                    ExpenseTotal = expenseTotal,
                    Balance = feeTotal + expenseTotal - paidTotal
                };
            }).ToList();

            CaseGrid.ItemsSource = rows;

            var fileNoById = cases.ToDictionary(c => c.Id, c => c.FileNo);
            var installmentToCase = agreements.SelectMany(a => a.Installments.Select(i => (i.Id, a.CaseFileId))).ToDictionary(x => x.Id, x => x.CaseFileId);

            PaymentsGrid.ItemsSource = payments
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.PaymentDate,
                    FileNo = installmentToCase.TryGetValue(p.InstallmentId, out var cid) && fileNoById.TryGetValue(cid, out var fn) ? fn : "",
                    p.Amount,
                    Method = Labels.Of(p.Method),
                    p.ReceiptNo
                }).ToList();

            var totalFee = rows.Sum(r => r.FeeTotal);
            var totalPaid = rows.Sum(r => r.PaidTotal);
            var totalExpense = rows.Sum(r => r.ExpenseTotal);
            var balance = totalFee + totalExpense - totalPaid;

            FeeTotalText.Text = $"Toplam Vekalet Ücreti (KDV Dahil): {totalFee:N2} TL";
            PaidTotalText.Text = $"Toplam Tahsilat: {totalPaid:N2} TL";
            ExpenseTotalText.Text = $"Tahsil Edilmemiş Masraf: {totalExpense:N2} TL";
            BalanceText.Text = balance >= 0
                ? $"Müvekkil Borcu: {balance:N2} TL"
                : $"Müvekkil Alacağı: {-balance:N2} TL";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Yüklenemedi: " + ex.Message);
        }
    }
}