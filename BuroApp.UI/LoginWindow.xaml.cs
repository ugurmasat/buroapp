using System.Windows;
using BuroApp.Data;

namespace BuroApp.UI;

public partial class LoginWindow : Window
{
    private bool _firstRun;

    public LoginWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            using var db = App.CreateDb();
            _firstRun = !await new AuthService(db).AnyUserAsync();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Veritabanına bağlanılamadı: " + ex.Message;
            ActionButton.IsEnabled = false;
            return;
        }

        if (_firstRun)
        {
            TitleText.Text = "İlk Yönetici Hesabı";
            NameLabel.Visibility = Visibility.Visible;
            FullNameBox.Visibility = Visibility.Visible;
            ActionButton.Content = "Hesabı Oluştur";
            Height = 400;
        }
    }

    private async void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var username = UsernameBox.Text;
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            ErrorText.Text = "Kullanıcı adı ve şifre gerekli.";
            return;
        }

        try
        {
            using var db = App.CreateDb();
            var auth = new AuthService(db);

            if (_firstRun)
            {
                if (string.IsNullOrWhiteSpace(FullNameBox.Text) || password.Length < 8)
                {
                    ErrorText.Text = "Ad soyad gerekli, şifre en az 8 karakter olmalı.";
                    return;
                }
                await auth.CreateFirstAdminAsync(username, FullNameBox.Text, password);
            }

            var user = await auth.LoginAsync(username, password);
            if (user == null)
            {
                ErrorText.Text = "Kullanıcı adı veya şifre hatalı.";
                return;
            }

            App.CurrentUser = user;
            new MainWindow().Show();
            Close();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Hata: " + ex.Message;
        }
    }
}