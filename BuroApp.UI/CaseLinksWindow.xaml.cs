using System.Windows;
using BuroApp.Core;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CaseLinksWindow : Window
{
    private readonly int _caseId;

    public CaseLinksWindow(int caseId)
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

            var links = await db.CaseFileLinks.AsNoTracking()
                .Include(l => l.CaseFile)
                .Include(l => l.LinkedCaseFile)
                .Where(l => l.CaseFileId == _caseId || l.LinkedCaseFileId == _caseId)
                .ToListAsync();

            var rows = links.Select(l =>
            {
                var other = l.CaseFileId == _caseId ? l.LinkedCaseFile! : l.CaseFile!;
                return new
                {
                    LinkId = l.Id,
                    other.FileNo,
                    other.Title,
                    TypeLabel = Labels.Of(other.CaseType),
                    StatusLabel = Labels.Of(other.Status),
                    l.Note
                };
            }).ToList();

            Grid.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private void Grid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        => RemoveButton.IsEnabled = Grid.SelectedItem != null;

    private async void LinkExisting_Click(object sender, RoutedEventArgs e)
    {
        if (new LinkCaseWindow(_caseId) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }

    private async void NewLinked_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var db = App.CreateDb();
            var current = await db.Cases.FirstOrDefaultAsync(x => x.Id == _caseId);
            if (current == null) return;

            var editWindow = new CaseEditWindow(null, current.ClientId) { Owner = this };
            if (editWindow.ShowDialog() != true || editWindow.CreatedCaseId == null) return;

            var promptWindow = new SimplePromptWindow(
                "Bu iki dosya arasındaki ilişkiyi kısaca açıklayın (opsiyonel):", "İlişki Notu")
            { Owner = this };
            string? note = promptWindow.ShowDialog() == true ? promptWindow.ResultText : null;

            db.CaseFileLinks.Add(new CaseFileLink
            {
                CaseFileId = _caseId,
                LinkedCaseFileId = editWindow.CreatedCaseId.Value,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            });
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("İşlem başarısız: " + ex.Message);
        }
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem == null) return;
        dynamic row = Grid.SelectedItem;
        int linkId = row.LinkId;

        if (MessageBox.Show("Bu ilişki kaldırılsın mı?\n\nDosyaların kendisi silinmez, sadece aralarındaki bağlantı kalkar.",
            "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseFileLinks.FindAsync(linkId);
            if (entity == null) return;
            db.CaseFileLinks.Remove(entity);
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Kaldırılamadı: " + ex.Message);
        }
    }
}