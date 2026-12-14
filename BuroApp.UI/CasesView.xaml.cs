using System.Windows;
using System.Windows.Controls;
using BuroApp.Core;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CasesView : UserControl
{
    public CasesView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var q = db.Clients.AsNoTracking().Where(c => c.IsActive);

            var text = SearchBox.Text?.Trim();
            if (!string.IsNullOrEmpty(text))
                q = q.Where(c => c.FullName.Contains(text) || (c.Phone != null && c.Phone.Contains(text)));

            var clients = await q.OrderBy(c => c.FullName).ToListAsync();
            var clientIds = clients.Select(c => c.Id).ToList();

            var counts = await db.Cases.AsNoTracking()
                .Where(x => clientIds.Contains(x.ClientId))
                .GroupBy(x => x.ClientId)
                .Select(g => new { ClientId = g.Key, Count = g.Count() })
                .ToListAsync();
            var countLookup = counts.ToDictionary(x => x.ClientId, x => x.Count);

            Grid.ItemsSource = clients.Select(c => new
            {
                c.Id,
                c.FullName,
                TypeLabel = Labels.Of(c.Type),
                c.Phone,
                CaseCount = countLookup.TryGetValue(c.Id, out var n) ? n : 0
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => await LoadAsync();

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem == null)
        {
            MessageBox.Show("Önce bir müvekkil seçin.");
            return;
        }

        dynamic row = Grid.SelectedItem;
        int clientId = row.Id;
        string fullName = row.FullName;

        new ClientCasesWindow(clientId, fullName) { Owner = Window.GetWindow(this) }.ShowDialog();
    }
}