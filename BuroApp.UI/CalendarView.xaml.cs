using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CalendarView : UserControl
{
    public CalendarView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.CaseEvents.AsNoTracking()
                .Include(x => x.CaseFile)!.ThenInclude(c => c!.Client)
                .AsQueryable();

            // Gizli dosyaların etkinlikleri de aynı kurala tabi
            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(x => !x.CaseFile!.IsConfidential || x.CaseFile.ResponsibleLawyerId == me.Id);

            if (ShowCompletedBox.IsChecked != true)
                q = q.Where(x => !x.IsCompleted);

            var list = await q.OrderBy(x => x.EventDate).ThenBy(x => x.EventTime).ToListAsync();

            Grid.ItemsSource = list.Select(x => new
            {
                x.Id,
                x.EventDate,
                x.EventTime,
                TypeLabel = Labels.Of(x.Type),
                FileNo = x.CaseFile?.FileNo,
                CaseTitle = x.CaseFile?.Title,
                x.Title,
                x.IsCompleted
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void Filter_Changed(object sender, RoutedEventArgs e) => await LoadAsync();

    private void Grid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // İleride: ilgili dosyanın etkinlik penceresini doğrudan açmak istersek burada genişletiriz
    }
}