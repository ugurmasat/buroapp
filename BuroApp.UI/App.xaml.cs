using System.Windows;
using BuroApp.Data;
using Microsoft.EntityFrameworkCore;
using System.Windows.Markup;
using System.IO;

namespace BuroApp.UI;

public partial class App : Application
{
    public static string ConnectionString { get; private set; } = ""; public static string DocumentsRoot { get; } = @"C:\BuroApp\Documents";
    public static BuroApp.Core.Entities.AppUser? CurrentUser { get; set; }

    public static BuroDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<BuroDbContext>()
            .UseSqlServer(ConnectionString).Options;
        return new BuroDbContext(options);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var culture = new System.Globalization.CultureInfo("tr-TR");
        System.Threading.Thread.CurrentThread.CurrentCulture = culture;
        System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(
                System.Windows.Markup.XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        var cs = Environment.GetEnvironmentVariable("BURO_DB");
        if (string.IsNullOrWhiteSpace(cs))
        {
            MessageBox.Show("BURO_DB ortam değişkeni bulunamadı.", "Hata");
            Shutdown();
            return;
        }
        ConnectionString = cs;
        Directory.CreateDirectory(DocumentsRoot);

        new LoginWindow().Show();
    }
}