using System.Windows;
using System.Windows.Controls;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var me = App.CurrentUser!;
            GreetingText.Text = $"Hoş geldin, {me.FullName}";

            var canSeeFinance = Permissions.CanViewAccounting(me.Role);
            FinancePanel.Visibility = canSeeFinance ? Visibility.Visible : Visibility.Collapsed;
            FinanceSection.Visibility = canSeeFinance ? Visibility.Visible : Visibility.Collapsed;

            using var db = App.CreateDb();
            var today = DateOnly.FromDateTime(DateTime.Today);
            var weekAhead = today.AddDays(7);

            // Açık dosya sayısı
            var caseQuery = db.Cases.AsNoTracking()
                .Where(c => c.Status != CaseStatus.Closed && c.Status != CaseStatus.Archived);
            if (me.Role != UserRole.PartnerLawyer)
                caseQuery = caseQuery.Where(c => !c.IsConfidential || c.ResponsibleLawyerId == me.Id);
            OpenCasesText.Text = (await caseQuery.CountAsync()).ToString();

            // Yaklaşan duruşma/süreler
            var eventQuery = db.CaseEvents.AsNoTracking()
                .Include(x => x.CaseFile)
                .Where(x => !x.IsCompleted && x.EventDate >= today && x.EventDate <= weekAhead);
            if (me.Role != UserRole.PartnerLawyer)
                eventQuery = eventQuery.Where(x => !x.CaseFile!.IsConfidential || x.CaseFile.ResponsibleLawyerId == me.Id);

            var events = await eventQuery.OrderBy(x => x.EventDate).ThenBy(x => x.EventTime).ToListAsync();
            UpcomingCountText.Text = events.Count.ToString();
            UpcomingGrid.ItemsSource = events.Select(x => new
            {
                x.EventDate,
                TypeLabel = Labels.Of(x.Type),
                FileNo = x.CaseFile?.FileNo,
                CaseTitle = x.CaseFile?.Title,
                x.Title
            }).ToList();

            if (!canSeeFinance) return;

            // Gecikmiş taksitler (ödenmemiş, vadesi geçmiş)
            var installments = await db.Installments.AsNoTracking()
                .Include(i => i.FeeAgreement)!.ThenInclude(f => f!.CaseFile)!.ThenInclude(c => c!.Client)
                .Where(i => i.DueDate < today)
                .ToListAsync();

            var installmentIds = installments.Select(i => i.Id).ToList();
            var paidByInstallment = await db.Payments.AsNoTracking()
                .Where(p => installmentIds.Contains(p.InstallmentId))
                .GroupBy(p => p.InstallmentId)
                .Select(g => new { InstallmentId = g.Key, Total = g.Sum(p => p.Amount) })
                .ToListAsync();
            var paidLookup = paidByInstallment.ToDictionary(x => x.InstallmentId, x => x.Total);

            var overdue = installments
                .Where(i => (paidLookup.TryGetValue(i.Id, out var paid) ? paid : 0) < i.Amount)
                .Select(i => new
                {
                    i.DueDate,
                    FileNo = i.FeeAgreement?.CaseFile?.FileNo,
                    ClientName = i.FeeAgreement?.CaseFile?.Client?.FullName,
                    Remaining = i.Amount - (paidLookup.TryGetValue(i.Id, out var p) ? p : 0)
                })
                .OrderBy(x => x.DueDate)
                .ToList();

            OverdueCountText.Text = overdue.Count.ToString();
            OverdueGrid.ItemsSource = overdue.Select(x => new
            {
                x.DueDate,
                x.FileNo,
                x.ClientName,
                Amount = x.Remaining
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Pano yüklenemedi: " + ex.Message);
        }
    }
}