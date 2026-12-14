using System.Windows;
using System.Windows.Controls;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CalendarView : UserControl
{
    private List<CaseEvent> _monthEvents = new();

    public CalendarView()
    {
        InitializeComponent();
        CalendarControl.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await LoadMonthAsync();
    }

    private async void CalendarControl_DisplayDateChanged(object sender, CalendarDateChangedEventArgs e)
        => await LoadMonthAsync();

    private void CalendarControl_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        => RefreshDayList();

    private async void Filter_Changed(object sender, RoutedEventArgs e) => await LoadMonthAsync();

    private async Task LoadMonthAsync()
    {
        try
        {
            var displayDate = CalendarControl.DisplayDate;
            MonthLabelText.Text = $"{displayDate:MMMM yyyy} Ayındaki Tüm Kayıtlar";

            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.CaseEvents.AsNoTracking()
                .Include(x => x.CaseFile)!.ThenInclude(c => c!.Client)
                .Where(x => x.EventDate.Year == displayDate.Year && x.EventDate.Month == displayDate.Month);

            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(x => !x.CaseFile!.IsConfidential || x.CaseFile.ResponsibleLawyerId == me.Id);

            if (ShowCompletedBox.IsChecked != true)
                q = q.Where(x => !x.IsCompleted);

            _monthEvents = await q.OrderBy(x => x.EventDate).ThenBy(x => x.EventTime).ToListAsync();

            MonthGrid.ItemsSource = _monthEvents.Select(x => new
            {
                x.EventDate,
                x.EventTime,
                TypeLabel = Labels.Of(x.Type),
                FileNo = x.CaseFile?.FileNo,
                x.Title
            }).ToList();

            RefreshDayList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Takvim yüklenemedi: " + ex.Message);
        }
    }

    private void RefreshDayList()
    {
        var selected = CalendarControl.SelectedDate;
        SelectedDateText.Text = selected.HasValue ? $"Seçili Gün: {selected.Value:dd.MM.yyyy}" : "Bir gün seçin";

        if (!selected.HasValue)
        {
            DayGrid.ItemsSource = null;
            return;
        }

        var day = DateOnly.FromDateTime(selected.Value);
        var dayEvents = _monthEvents.Where(x => x.EventDate == day).ToList();

        DayGrid.ItemsSource = dayEvents.Select(x => new
        {
            x.Id,
            x.EventTime,
            TypeLabel = Labels.Of(x.Type),
            FileNo = x.CaseFile?.FileNo,
            CaseTitle = x.CaseFile?.Title,
            x.Title,
            x.IsCompleted
        }).ToList();
    }

    private void DayGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var has = DayGrid.SelectedItem != null;
        CompleteButton.IsEnabled = has;
        DeleteButton.IsEnabled = has;
    }

    private void MonthGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (MonthGrid.SelectedItem == null) return;
        dynamic row = MonthGrid.SelectedItem;
        DateOnly date = row.EventDate;
        CalendarControl.SelectedDate = date.ToDateTime(TimeOnly.MinValue);
        CalendarControl.DisplayDate = CalendarControl.SelectedDate.Value;
    }

    private async void AddEvent_Click(object sender, RoutedEventArgs e)
    {
        var date = CalendarControl.SelectedDate ?? DateTime.Today;
        if (new CalendarQuickAddWindow(date) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadMonthAsync();
    }

    private async void Complete_Click(object sender, RoutedEventArgs e)
    {
        if (DayGrid.SelectedItem == null) return;
        dynamic row = DayGrid.SelectedItem;
        int id = row.Id;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseEvents.FindAsync(id);
            if (entity == null) return;
            entity.IsCompleted = !entity.IsCompleted;
            entity.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await LoadMonthAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Güncellenemedi: " + ex.Message);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (DayGrid.SelectedItem == null) return;
        dynamic row = DayGrid.SelectedItem;
        int id = row.Id;
        string title = row.Title;

        if (MessageBox.Show($"\"{title}\" kaydı silinsin mi?", "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseEvents.FindAsync(id);
            if (entity == null) return;
            db.CaseEvents.Remove(entity);
            await db.SaveChangesAsync();
            await LoadMonthAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Silinemedi: " + ex.Message);
        }
    }
}