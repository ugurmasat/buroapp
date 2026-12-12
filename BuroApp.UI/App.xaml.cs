using System.Windows;
using BuroApp.Data;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.UI;

public partial class App : Application
{
    public static string ConnectionString { get; private set; } = "";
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

        var cs = Environment.GetEnvironmentVariable("BURO_DB");
        if (string.IsNullOrWhiteSpace(cs))
        {
            MessageBox.Show("BURO_DB ortam değişkeni bulunamadı.", "Hata");
            Shutdown();
            return;
        }
        ConnectionString = cs;

        new LoginWindow().Show();
    }
}