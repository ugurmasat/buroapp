using System.Windows;
using BuroApp.Core;

namespace BuroApp.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var me = App.CurrentUser!;
        UserText.Text = $"{me.FullName}\n({Labels.Of(me.Role)})";

        AccountingButton.Visibility = Permissions.CanViewAccounting(me.Role)
            ? Visibility.Visible : Visibility.Collapsed;
        UsersButton.Visibility = Permissions.CanManageUsers(me.Role)
            ? Visibility.Visible : Visibility.Collapsed;

        ContentArea.Content = new DashboardView();
    }

    private void ClientsButton_Click(object sender, RoutedEventArgs e)
        => ContentArea.Content = new ClientsView();

    private void CasesButton_Click(object sender, RoutedEventArgs e)
        => ContentArea.Content = new CasesView();
    private void CalendarButton_Click(object sender, RoutedEventArgs e)
=> ContentArea.Content = new CalendarView();
    private void AccountingButton_Click(object sender, RoutedEventArgs e)
=> ContentArea.Content = new ReportsView();

    private void UsersButton_Click(object sender, RoutedEventArgs e)
        => ContentArea.Content = new UsersView();
    private void DashboardButton_Click(object sender, RoutedEventArgs e)
=> ContentArea.Content = new DashboardView();

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        new LoginWindow().Show();
        Close();
    }
}