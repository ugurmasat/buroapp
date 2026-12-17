using System.Windows;
using System.Windows.Controls;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class LinkCaseWindow : Window
{
    private readonly int _caseId;

    public LinkCaseWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
        Loaded += async (_, _) => await SearchAsync("");
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        => await SearchAsync(SearchBox.Text);

    private async Task SearchAsync(string? text)
    {
        try
        {
            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var existingLinkIds = await db.CaseFileLinks.AsNoTracking()
                .Where(l => l.CaseFileId == _caseId || l.LinkedCaseFileId == _caseId)
                .Select(l => l.CaseFileId == _caseId ? l.LinkedCaseFileId : l.CaseFileId)
                .ToListAsync();

            var q = db.Cases.AsNoTracking()
                .Include(c => c.Client)
                .Where(c => c.Id != _caseId && !existingLinkIds.Contains(c.Id));

            if (me.Role != UserRole.PartnerLawyer)
                q = q.Where(c => !c.IsConfidential || c.ResponsibleLawyerId == me.Id);

            text = text?.Trim();
            if (!string.IsNullOrEmpty(text))
                q = q.Where(c => c.FileNo.Contains(text) || c.Title.Contains(text)
                              || c.Client!.FullName.Contains(text));

            var cases = await q.OrderByDescending(c => c.Id).Take(30).ToListAsync();

            CaseBox.ItemsSource = cases.Select(c => new
            {
                c.Id,
                Display = $"{c.FileNo} - {c.Title} ({c.Client?.FullName})"
            }).ToList();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Dosyalar yüklenemedi: " + ex.Message;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (CaseBox.SelectedValue is not int otherCaseId)
        {
            ErrorText.Text = "Dosya seçilmeli.";
            return;
        }

        try
        {
            using var db = App.CreateDb();
            db.CaseFileLinks.Add(new CaseFileLink
            {
                CaseFileId = _caseId,
                LinkedCaseFileId = otherCaseId,
                Note = string.IsNullOrWhiteSpace(NoteBox.Text) ? null : NoteBox.Text.Trim()
            });
            await db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Kaydedilemedi: " + ex.Message;
        }
    }
}