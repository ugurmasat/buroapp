using System.Windows;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class ClientCasesWindow : Window
{
    private readonly int _clientId;

    public ClientCasesWindow(int clientId, string clientName)
    {
        InitializeComponent();
        _clientId = clientId;
        ClientNameText.Text = clientName;


        var visible = Permissions.CanViewAccounting(App.CurrentUser!.Role) ? Visibility.Visible : Visibility.Collapsed;
        FeeButton.Visibility = visible;
        ExpenseButton.Visibility = visible;


        var canEditCases = Permissions.CanEditCases(App.CurrentUser!.Role);
        NewButton.Visibility = canEditCases ? Visibility.Visible : Visibility.Collapsed;



        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.Cases.AsNoTracking()
                .Include(c => c.ResponsibleLawyer)
                .Where(c => c.ClientId == _clientId);

            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(c => !c.IsConfidential || c.ResponsibleLawyerId == me.Id);

            if (IncludeClosedBox.IsChecked != true)
                q = q.Where(c => c.Status != CaseStatus.Closed && c.Status != CaseStatus.Archived);

            Grid.ItemsSource = await q.OrderByDescending(c => c.Id).ToListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void Filter_Changed(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new CaseEditWindow(null, _clientId) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) return;
        if (new CaseEditWindow(c.Id) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }

    private void Fee_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) { MessageBox.Show("Önce bir dosya seçin."); return; }
        new FeeAgreementWindow(c.Id) { Owner = this }.ShowDialog();
    }

    private void Expense_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) { MessageBox.Show("Önce bir dosya seçin."); return; }
        new ExpensesWindow(c.Id) { Owner = this }.ShowDialog();
    }

    private void Events_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) { MessageBox.Show("Önce bir dosya seçin."); return; }
        new CaseEventsWindow(c.Id) { Owner = this }.ShowDialog();
    }
    private void Documents_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) { MessageBox.Show("Önce bir dosya seçin."); return; }
        new CaseDocumentsWindow(c.Id, c.FileNo) { Owner = this }.ShowDialog();
    }
    private async void Links_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) { MessageBox.Show("Önce bir dosya seçin."); return; }
        new CaseLinksWindow(c.Id) { Owner = this }.ShowDialog();
        await LoadAsync();
    }
}