using System.Windows;
using BuroApp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class ClientEditWindow : Window
{
    private readonly int? _id;

    public ClientEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;

        TypeBox.ItemsSource = Enum.GetValues<ClientType>();
        TypeBox.SelectedItem = ClientType.Individual;
        Title = id == null ? "Yeni Müvekkil" : "Müvekkili Düzenle";

        if (id != null) Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        using var db = App.CreateDb();
        var c = await db.Clients.FindAsync(_id);
        if (c == null) { Close(); return; }

        TypeBox.SelectedItem = c.Type;
        NameBox.Text = c.FullName;
        IdBox.Text = c.NationalOrTaxId;
        PhoneBox.Text = c.Phone;
        EmailBox.Text = c.Email;
        AddressBox.Text = c.Address;
        NotesBox.Text = c.Notes;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ErrorText.Text = "Ad soyad / unvan gerekli.";
            return;
        }

        try
        {
            using var db = App.CreateDb();
            Client c;
            if (_id == null)
            {
                c = new Client();
                db.Clients.Add(c);
            }
            else
            {
                c = await db.Clients.FindAsync(_id) ?? throw new Exception("Kayıt bulunamadı.");
                c.UpdatedAt = DateTime.UtcNow;
            }

            c.Type = (ClientType)TypeBox.SelectedItem;
            c.FullName = NameBox.Text.Trim();
            c.NationalOrTaxId = Clean(IdBox.Text);
            c.Phone = Clean(PhoneBox.Text);
            c.Email = Clean(EmailBox.Text);
            c.Address = Clean(AddressBox.Text);
            c.Notes = Clean(NotesBox.Text);

            await db.SaveChangesAsync();
            DialogResult = true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorText.Text = "Bu kayıt başka biri tarafından değiştirilmiş. Pencereyi kapatıp yeniden açın.";
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Kaydedilemedi: " + ex.Message;
        }
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}