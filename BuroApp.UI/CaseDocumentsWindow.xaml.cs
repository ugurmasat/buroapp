using System.IO;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using BuroApp.Core.Entities;

namespace BuroApp.UI;

public partial class CaseDocumentsWindow : Window
{
    private readonly int _caseId;
    private readonly string _fileNo;

    public CaseDocumentsWindow(int caseId, string fileNo)
    {
        InitializeComponent();
        _caseId = caseId;
        _fileNo = fileNo;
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

            var docs = await db.CaseDocuments.AsNoTracking()
                .Include(x => x.UploadedByUser)
                .Where(x => x.CaseFileId == _caseId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            Grid.ItemsSource = docs.Select(d => new
            {
                d.Id,
                d.FileName,
                d.StoredPath,
                d.Description,
                SizeLabel = FormatSize(d.FileSizeBytes),
                d.UploadedByUser,
                d.CreatedAt
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Liste yüklenemedi: " + ex.Message);
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024 * 1024) return $"{bytes / (1024.0 * 1024):N1} MB";
        if (bytes >= 1024) return $"{bytes / 1024.0:N1} KB";
        return $"{bytes} B";
    }

    private void Grid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var has = Grid.SelectedItem != null;
        OpenButton.IsEnabled = has;
        DeleteButton.IsEnabled = has;
    }

    private async void Upload_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Yüklenecek belgeyi seçin",
            Filter = "Tüm Dosyalar|*.*",
            Multiselect = false
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var caseFolder = Path.Combine(App.DocumentsRoot, _fileNo.Replace("/", "-"));
            Directory.CreateDirectory(caseFolder);

            var safeName = $"{Guid.NewGuid():N}_{Path.GetFileName(dialog.FileName)}";
            var destPath = Path.Combine(caseFolder, safeName);
            File.Copy(dialog.FileName, destPath, overwrite: false);

            using var db = App.CreateDb();
            db.CaseDocuments.Add(new CaseDocument
            {
                CaseFileId = _caseId,
                FileName = Path.GetFileName(dialog.FileName),
                StoredPath = destPath,
                FileSizeBytes = new FileInfo(destPath).Length,
                UploadedByUserId = App.CurrentUser!.Id
            });
            await db.SaveChangesAsync();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Yüklenemedi: " + ex.Message);
        }
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem == null) return;
        dynamic row = Grid.SelectedItem;
        string path = row.StoredPath;

        if (!File.Exists(path))
        {
            MessageBox.Show("Dosya diskte bulunamadı. Taşınmış ya da silinmiş olabilir.");
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Açılamadı: " + ex.Message);
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem == null) return;
        dynamic row = Grid.SelectedItem;
        int id = row.Id;
        string path = row.StoredPath;
        string name = row.FileName;

        if (MessageBox.Show($"\"{name}\" silinsin mi? Bu işlem geri alınamaz.", "Onay", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        try
        {
            using var db = App.CreateDb();
            var entity = await db.CaseDocuments.FindAsync(id);
            if (entity == null) return;
            db.CaseDocuments.Remove(entity);
            await db.SaveChangesAsync();

            if (File.Exists(path)) File.Delete(path);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Silinemedi: " + ex.Message);
        }
    }
}