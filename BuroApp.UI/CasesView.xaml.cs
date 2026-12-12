using System.Windows;
using System.Windows.Controls;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;
using BuroApp.Core;

namespace BuroApp.UI;

public partial class CasesView : UserControl
{
    public CasesView()


    {
        InitializeComponent();
        FeeButton.Visibility = Permissions.CanViewAccounting(App.CurrentUser!.Role) ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
        ExpenseButton.Visibility = Permissions.CanViewAccounting(App.CurrentUser!.Role) ? Visibility.Visible : Visibility.Collapsed;
        EventsButton.Visibility = Visibility.Visible;

    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.Cases.AsNoTracking()
                .Include(c => c.Client)
                .Include(c => c.ResponsibleLawyer)
                .AsQueryable();

            // Gizli dosyalar: sadece ortak avukat ve sorumlu avukat görür
            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(c => !c.IsConfidential || c.ResponsibleLawyerId == me.Id);

            if (IncludeClosedBox.IsChecked != true)
                q = q.Where(c => c.Status != CaseStatus.Closed && c.Status != CaseStatus.Archived);

            var text = SearchBox.Text?.Trim();
            if (!string.IsNullOrEmpty(text))
                q = q.Where(c => c.FileNo.Contains(text)
                              || c.Title.Contains(text)
                              || c.Client!.FullName.Contains(text)
                              || (c.CaseNumber != null && c.CaseNumber.Contains(text))
                              || (c.OpposingParty != null && c.OpposingParty.Contains(text)));

            Grid.ItemsSource = await q.OrderByDescending(c => c.Id).ToListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        => await LoadAsync();

    private async void Filter_Changed(object sender, RoutedEventArgs e)
        => await LoadAsync();

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        if (new CaseEditWindow(null) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c) return;
        if (new CaseEditWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog() == true)
            await LoadAsync();
    }

    private void Fee_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c)
        {
            MessageBox.Show("Önce bir dosya seçin.");
            return;
        }
        new FeeAgreementWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void Expense_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c)
        {
            MessageBox.Show("Önce bir dosya seçin.");
            return;
        }
        new ExpensesWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog();
    }
    private void Events_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not CaseFile c)
        {
            MessageBox.Show("Önce bir dosya seçin.");
            return;
        }
        new CaseEventsWindow(c.Id) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private async void Deactivate_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Client c) return;
        if (!Permissions.CanEditAccounting(App.CurrentUser!.Role) && App.CurrentUser.Role != UserRole.PartnerLawyer)
        {
            MessageBox.Show("Bu işlem için yetkiniz yok.");
            return;
        }
        if (MessageBox.Show($"{c.FullName} pasifleştirilsin mi? Geçmiş kayıtları etkilenmez, sadece yeni dosya açarken listede görünmez.",
            "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.Clients.FindAsync(c.Id);
            if (entity == null) return;
            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("İşlem başarısız: " + ex.Message);
        }
    }

}