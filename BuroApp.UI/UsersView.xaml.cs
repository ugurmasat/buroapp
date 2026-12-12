using System.Windows;
using System.Windows.Controls;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!Permissions.CanManageUsers(App.CurrentUser!.Role))
        {
            MessageBox.Show("Bu ekran için yetkiniz yok.");
            return;
        }

        try
        {
            using var db = App.CreateDb();
            Grid.ItemsSource = await db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new UserEditWindow(null) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not AppUser u) return;
        if (new UserEditWindow(u.Id) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }
}