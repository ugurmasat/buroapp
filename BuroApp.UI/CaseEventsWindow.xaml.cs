using System.Windows;
using System.Windows.Controls;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CaseEventsWindow : Window
{
    private readonly int _caseId;

    public CaseEventsWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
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

            Grid.ItemsSource = await db.CaseEvents.AsNoTracking()
                .Where(x => x.CaseFileId == _caseId)
                .OrderBy(x => x.EventDate).ToListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var has = Grid.SelectedItem is CaseEvent;
        CompleteButton.IsEnabled = has;
        DeleteButton.IsEnabled = has;
    }

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new CaseEventEditWindow(_caseId) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void Complete_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseEvent ev) return;
        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseEvents.FindAsync(ev.Id);
            if (entity == null) return;
            entity.IsCompleted = !entity.IsCompleted;
            entity.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Güncellenemedi: " + ex.Message);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseEvent ev) return;
        if (MessageBox.Show($"\"{ev.Title}\" kaydı silinsin mi?", "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseEvents.FindAsync(ev.Id);
            if (entity == null) return;
            db.CaseEvents.Remove(entity);
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Silinemedi: " + ex.Message);
        }
    }
}