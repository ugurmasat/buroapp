using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class CalendarQuickAddWindow : Window
{
    private readonly DateTime _initialDate;

    public CalendarQuickAddWindow(DateTime initialDate)
    {
        InitializeComponent();
        _initialDate = initialDate;

        TypeBox.ItemsSource = Enum.GetValues<CaseEventType>();
        TypeBox.SelectedItem = CaseEventType.Hearing;
        DateBox.SelectedDate = initialDate;

        Loaded += async (_, _) => await SearchCasesAsync("");
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        => await SearchCasesAsync(SearchBox.Text);

    private async Task SearchCasesAsync(string? text)
    {
        try
        {
            using var db = App.CreateDb();
            var me = App.CurrentUser!;

            var q = db.Cases.AsNoTracking()
                .Include(c => c.Client)
                .Where(c => c.Status != CaseStatus.Closed && c.Status != CaseStatus.Archived);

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

        if (CaseBox.SelectedValue is not int caseId)
        {
            ErrorText.Text = "Dosya seçilmeli.";
            return;
        }
        if (string.IsNullOrWhiteSpace(TitleBox.Text))
        {
            ErrorText.Text = "Başlık gerekli.";
            return;
        }
        if (DateBox.SelectedDate == null)
        {
            ErrorText.Text = "Tarih gerekli.";
            return;
        }

        TimeOnly? time = null;
        if (!string.IsNullOrWhiteSpace(TimeBox.Text))
        {
            if (!TimeOnly.TryParseExact(TimeBox.Text.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            {
                ErrorText.Text = "Saat formatı geçersiz, örnek: 10:30";
                return;
            }
            time = t;
        }

        try
        {
            using var db = App.CreateDb();
            db.CaseEvents.Add(new CaseEvent
            {
                CaseFileId = caseId,
                Type = (CaseEventType)TypeBox.SelectedItem,
                Title = TitleBox.Text.Trim(),
                EventDate = DateOnly.FromDateTime(DateBox.SelectedDate.Value),
                EventTime = time,
                Notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim(),
                CreatedByUserId = App.CurrentUser!.Id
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