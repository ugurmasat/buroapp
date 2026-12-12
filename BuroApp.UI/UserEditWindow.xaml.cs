using System.Windows;
using BuroApp.Core.Entities;
using BuroApp.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class UserEditWindow : Window
{
    private readonly int? _id;

    public UserEditWindow(int? id)
    {
        InitializeComponent();
        _id = id;

        RoleBox.ItemsSource = Enum.GetValues<UserRole>();
        RoleBox.SelectedItem = UserRole.Secretary;
        Title = id == null ? "Yeni Kullanıcı" : "Kullanıcıyı Düzenle";
        PasswordLabel.Text = id == null
            ? "Şifre * (en az 8 karakter)"
            : "Yeni şifre (boş bırakırsan değişmez)";

        if (id != null) Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        using var db = App.CreateDb();
        var u = await db.Users.FindAsync(_id);
        if (u == null) { Close(); return; }

        UsernameBox.Text = u.Username;
        FullNameBox.Text = u.FullName;
        RoleBox.SelectedItem = u.Role;
        ActiveBox.IsChecked = u.IsActive;

        // Kendi rolünü ve aktifliğini değiştiremezsin (büroda yönetici kalmama riskine karşı)
        if (u.Id == App.CurrentUser!.Id)
        {
            RoleBox.IsEnabled = false;
            ActiveBox.IsEnabled = false;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var username = UsernameBox.Text.Trim();
        var fullName = FullNameBox.Text.Trim();
        var password = PasswordBox.Password;
        var role = (UserRole)RoleBox.SelectedItem;
        var active = ActiveBox.IsChecked == true;

        if (username.Length == 0 || fullName.Length == 0)
        {
            ErrorText.Text = "Kullanıcı adı ve ad soyad gerekli.";
            return;
        }
        if (_id == null && password.Length < 8)
        {
            ErrorText.Text = "Şifre en az 8 karakter olmalı.";
            return;
        }
        if (_id != null && password.Length > 0 && password.Length < 8)
        {
            ErrorText.Text = "Yeni şifre en az 8 karakter olmalı.";
            return;
        }

        try
        {
            using var db = App.CreateDb();

            if (await db.Users.AnyAsync(x => x.Username == username && x.Id != (_id ?? 0)))
            {
                ErrorText.Text = "Bu kullanıcı adı zaten kullanılıyor.";
                return;
            }

            AppUser u;
            if (_id == null)
            {
                u = new AppUser();
                db.Users.Add(u);
            }
            else
            {
                u = await db.Users.FindAsync(_id) ?? throw new Exception("Kayıt bulunamadı.");
                u.UpdatedAt = DateTime.UtcNow;

                // Aktif son ortak avukat pasifleştirilemez ya da rolü düşürülemez
                bool losesPartner = u.Role == UserRole.PartnerLawyer && u.IsActive
                                    && (role != UserRole.PartnerLawyer || !active);
                if (losesPartner)
                {
                    var others = await db.Users.CountAsync(x =>
                        x.Id != u.Id && x.IsActive && x.Role == UserRole.PartnerLawyer);
                    if (others == 0)
                    {
                        ErrorText.Text = "Büroda en az bir aktif ortak avukat kalmalı.";
                        return;
                    }
                }
            }

            u.Username = username;
            u.FullName = fullName;
            u.Role = role;
            u.IsActive = active;
            if (password.Length > 0) u.PasswordHash = PasswordService.Hash(password);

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
}