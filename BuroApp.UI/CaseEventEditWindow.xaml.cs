using System.Globalization;
using System.Windows;
using BuroApp.Core.Entities;

namespace BuroApp.UI;

public partial class CaseEventEditWindow : Window
{
    private readonly int _caseId;

    public CaseEventEditWindow(int caseId)
    {
        InitializeComponent();
        _caseId = caseId;
        TypeBox.ItemsSource = Enum.GetValues<CaseEventType>();
        TypeBox.SelectedItem = CaseEventType.Hearing;
        DateBox.SelectedDate = DateTime.Today;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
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
                CaseFileId = _caseId,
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