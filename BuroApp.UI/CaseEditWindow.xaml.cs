using System.Windows;
using BuroApp.Core.Entities;
using BuroApp.Data;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CaseEditWindow : Window
{
    private readonly int? _id;
    private readonly int? _presetClientId;

    public int? CreatedCaseId { get; private set; }

    public CaseEditWindow(int? id, int? presetClientId = null)
    {
        InitializeComponent();
        _id = id;
        _presetClientId = presetClientId;

        CaseTypeBox.ItemsSource = Enum.GetValues<CaseType>();
        StatusBox.ItemsSource = Enum.GetValues<CaseStatus>();
        CaseTypeBox.SelectedItem = CaseType.Civil;
        StatusBox.SelectedItem = CaseStatus.Open;
        OpenedPicker.SelectedDate = DateTime.Today;
        FileNoBox.Text = "(Kayıtta otomatik verilir)";
        Title = id == null ? "Yeni Dosya" : "Dosyayı Düzenle";

        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var db = App.CreateDb();

            ClientBox.ItemsSource = await db.Clients.AsNoTracking()
                .Where(c => c.IsActive).OrderBy(c => c.FullName).ToListAsync();

            if (_id == null && _presetClientId.HasValue)
            {
                ClientBox.SelectedValue = _presetClientId.Value;
                ClientBox.IsEnabled = false;
            }

            var lawyers = await db.Users.AsNoTracking()
                .Where(u => u.IsActive && (u.Role == UserRole.PartnerLawyer || u.Role == UserRole.Lawyer))
                .OrderBy(u => u.FullName).ToListAsync();
            lawyers.Insert(0, new AppUser { Id = 0, FullName = "(Atanmadı)" });
            LawyerBox.ItemsSource = lawyers;
            LawyerBox.SelectedValue = 0;

            if (_id == null) return;

            var c = await db.Cases.FindAsync(_id);
            if (c == null) { Close(); return; }

            FileNoBox.Text = c.FileNo;
            ClientBox.SelectedValue = c.ClientId;
            TitleBox.Text = c.Title;
            CaseTypeBox.SelectedItem = c.CaseType;
            StatusBox.SelectedItem = c.Status;
            CourtBox.Text = c.Court;
            CaseNumberBox.Text = c.CaseNumber;
            OpposingBox.Text = c.OpposingParty;
            LawyerBox.SelectedValue = c.ResponsibleLawyerId ?? 0;
            OpenedPicker.SelectedDate = c.OpenedDate.ToDateTime(TimeOnly.MinValue);
            ConfidentialBox.IsChecked = c.IsConfidential;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Yüklenemedi: " + ex.Message;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (ClientBox.SelectedValue is not int clientId)
        {
            ErrorText.Text = "Müvekkil seçilmeli.";
            return;
        }
        if (string.IsNullOrWhiteSpace(TitleBox.Text))
        {
            ErrorText.Text = "Konu gerekli.";
            return;
        }

        // Aynı anda iki kişi dosya açarsa dosya no çakışabilir; birkaç kez yeniden dene
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var db = App.CreateDb();
                CaseFile c;
                if (_id == null)
                {
                    c = new CaseFile { FileNo = await NextFileNoAsync(db) };
                    db.Cases.Add(c);
                }
                else
                {
                    c = await db.Cases.FindAsync(_id) ?? throw new Exception("Kayıt bulunamadı.");
                    c.UpdatedAt = DateTime.UtcNow;
                }

                c.ClientId = clientId;
                c.Title = TitleBox.Text.Trim();
                c.CaseType = (CaseType)CaseTypeBox.SelectedItem;
                c.Status = (CaseStatus)StatusBox.SelectedItem;
                c.Court = Clean(CourtBox.Text);
                c.CaseNumber = Clean(CaseNumberBox.Text);
                c.OpposingParty = Clean(OpposingBox.Text);
                c.ResponsibleLawyerId = LawyerBox.SelectedValue is int lid && lid > 0 ? lid : null;
                c.OpenedDate = DateOnly.FromDateTime(OpenedPicker.SelectedDate ?? DateTime.Today);
                c.IsConfidential = ConfidentialBox.IsChecked == true;

                await db.SaveChangesAsync();
                if (_id == null) CreatedCaseId = c.Id;
                DialogResult = true;
                return;
            }
            catch (DbUpdateConcurrencyException)
            {
                ErrorText.Text = "Bu kayıt başka biri tarafından değiştirilmiş. Pencereyi kapatıp yeniden açın.";
                return;
            }
            catch (DbUpdateException) when (_id == null && attempt < 2)
            {
                // Dosya no çakıştı, döngü yeni numarayla tekrar dener
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Kaydedilemedi: " + ex.Message;
                return;
            }
        }
        ErrorText.Text = "Dosya numarası üretilemedi, tekrar deneyin.";
    }

    // 2026/001, 2026/002 ... şeklinde yıllık sıra numarası
    private static async Task<string> NextFileNoAsync(BuroDbContext db)
    {
        var year = DateTime.Today.Year;
        var prefix = $"{year}/";
        var existing = await db.Cases.AsNoTracking()
            .Where(c => c.FileNo.StartsWith(prefix))
            .Select(c => c.FileNo).ToListAsync();

        int max = 0;
        foreach (var no in existing)
            if (int.TryParse(no.AsSpan(prefix.Length), out var n) && n > max) max = n;

        return $"{prefix}{max + 1:000}";
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}