using System.Windows;
using System.Windows.Controls;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;
using BuroApp.Core;

namespace BuroApp.UI;

public partial class ClientsView : UserControl
{
    public ClientsView()
    {
        InitializeComponent();
        LedgerButton.Visibility = Permissions.CanViewAccounting(App.CurrentUser!.Role) ? Visibility.Visible : Visibility.Collapsed;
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
                q = q.Where(c => c.FullName.Contains(text)
                              || (c.NationalOrTaxId != null && c.NationalOrTaxId.Contains(text))
                              || (c.Phone != null && c.Phone.Contains(text)));

            Grid.ItemsSource = await q.OrderBy(c => c.FullName).ToListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        => await LoadAsync();

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new ClientEditWindow(null) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Client c) return;
        if (new ClientEditWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }
    private void Ledger_Click(object sender, RoutedEventArgs e)
{
    if (Grid.SelectedItem is not Client c)
    {
        MessageBox.Show("Önce bir müvekkil seçin.");
        return;
    }
    new ClientLedgerWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog();
}
}