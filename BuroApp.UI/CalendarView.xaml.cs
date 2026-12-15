using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CalendarView : UserControl
{
    private DateTime _displayMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateOnly _selectedDate = DateOnly.FromDateTime(DateTime.Today);
    private List<CaseEvent> _monthEvents = new();

    private static readonly string[] MonthNames =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    };

    public CalendarView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadMonthAsync();
    }

    private static Brush ColorFor(CaseEventType type) => type switch
    {
        CaseEventType.Hearing => new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6)),
        CaseEventType.Discovery => new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6)),
        CaseEventType.DetentionReview => new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44)),
        CaseEventType.JudicialControlReview => new SolidColorBrush(Color.FromRgb(0xF9, 0x73, 0x16)),
        _ => new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF))
    };

    private async void Filter_Changed(object sender, RoutedEventArgs e) => await LoadMonthAsync();
    private async void PrevMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(-1);
        await LoadMonthAsync();
    }
    private async void NextMonth_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(1);
        await LoadMonthAsync();
    }
    private async void Today_Click(object sender, RoutedEventArgs e)
    {
        _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _selectedDate = DateOnly.FromDateTime(DateTime.Today);
        await LoadMonthAsync();
    }

    private async Task LoadMonthAsync()
    {
        try
        {
            MonthYearText.Text = $"{MonthNames[_displayMonth.Month - 1]} {_displayMonth.Year}";

            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.CaseEvents.AsNoTracking()
                .Include(x => x.CaseFile)!.ThenInclude(c => c!.Client)
                .Where(x => x.EventDate.Year == _displayMonth.Year && x.EventDate.Month == _displayMonth.Month);

            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(x => !x.CaseFile!.IsConfidential || x.CaseFile.ResponsibleLawyerId == me.Id);

            if (ShowCompletedBox.IsChecked != true)
                q = q.Where(x => !x.IsCompleted);

            _monthEvents = await q.ToListAsync();

            BuildGrid();
            RefreshDayList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Takvim yüklenemedi: " + ex.Message);
        }
    }

    private void BuildGrid()
    {
        DaysGrid.Children.Clear();

        var firstOfMonth = new DateTime(_displayMonth.Year, _displayMonth.Month, 1);
        var offset = ((int)firstOfMonth.DayOfWeek + 6) % 7; // Pazartesi = 0
        var gridStart = firstOfMonth.AddDays(-offset);

        for (int i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var day = DateOnly.FromDateTime(date);
            var isCurrentMonth = date.Month == _displayMonth.Month;
            var isToday = day == DateOnly.FromDateTime(DateTime.Today);
            var isSelected = day == _selectedDate;

            var dayTypes = _monthEvents.Where(x => x.EventDate == day)
                .Select(x => x.Type).Distinct().Take(4).ToList();

            var dots = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            foreach (var t in dayTypes)
            {
                dots.Children.Add(new Ellipse
                {
                    Width = 7,
                    Height = 7,
                    Margin = new Thickness(1.5, 0, 1.5, 0),
                    Fill = ColorFor(t)
                });
            }

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = date.Day.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center,
                FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                Foreground = isCurrentMonth ? Brushes.Black : Brushes.LightGray
            });
            stack.Children.Add(dots);

            var border = new Border
            {
                Margin = new Thickness(2),
                BorderThickness = new Thickness(isToday ? 2 : 1),
                BorderBrush = isToday ? Brushes.SteelBlue : Brushes.LightGray,
                Background = isSelected ? new SolidColorBrush(Color.FromRgb(0xDD, 0xEA, 0xFB)) : Brushes.White,
                Tag = day,
                Child = stack,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            border.MouseLeftButtonUp += Day_Click;

            DaysGrid.Children.Add(border);
        }
    }

    private void Day_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is Border b && b.Tag is DateOnly day)
        {
            _selectedDate = day;
            BuildGrid();
            RefreshDayList();
        }
    }

    private void RefreshDayList()
    {
        SelectedDateText.Text = $"Seçili Gün: {_selectedDate:dd.MM.yyyy}";

        var dayEvents = _monthEvents.Where(x => x.EventDate == _selectedDate)
            .OrderBy(x => x.EventTime).ToList();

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

    private async void AddEvent_Click(object sender, RoutedEventArgs e)
    {
        if (new CalendarQuickAddWindow(_selectedDate.ToDateTime(TimeOnly.MinValue)) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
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