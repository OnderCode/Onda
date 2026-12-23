using System.Globalization;
using Onda;
using SirketApp.Pages;

namespace SirketApp;

static class Program
{
    [STAThread]
    static int Main()
    {
//-:cnd:noEmit
#if !NETFRAMEWORK
        ApplicationConfiguration.Initialize();
#endif
//+:cnd:noEmit
        // Tema, pencere konumu ve hata günlüğü %LOCALAPPDATA%\SirketApp klasöründe saklanır
        var app = new Onda.OndaApp("SirketApp")
        {
            Culture = new CultureInfo("tr-TR"),      // arayüz İngilizce olsun isterseniz: "en-US"
            SingleInstance = true,                   // ikinci kez açılınca var olan pencere öne gelir
        };
        // Veritabanını hazırlamak gibi işler: uzun sürerse açılış ekranı görünür
        // app.Startup = async durum => { durum.Report("Veritabanı hazırlanıyor…"); await Veritabani.HazirlaAsync(); };
        return app.Run(BuildShell);
    }

    /// <summary>Menü ve sayfalar. Yeni sayfa için Pages klasörüne OndaPage'den türeyen bir sınıf yazıp buraya bir satır ekleyin.</summary>
    static void BuildShell(OndaShell shell)
    {
        shell.SideMenu.Subtitle = "COMPANY_NAME";
        shell.SideMenu.UserName = Environment.UserName;
        shell.SideMenu.UserRole = "Kullanıcı";

        shell.AddGroup("Genel");
        shell.AddPage<HomePage>("Ana sayfa", OndaIcons.Home, Keys.F2);
        shell.AddGroup("Kayıtlar");
        shell.AddPage<CustomersPage>("Müşteriler", OndaIcons.People, Keys.F3);
        shell.AddGroup("Uygulama");
        shell.AddPage<SettingsPage>("Ayarlar", OndaIcons.Settings, Keys.F4);

        // Ctrl+K paletinde de görünür
        shell.AddCommand("Yeni müşteri", () => shell.Navigate<CustomersPage>()?.NewRecord(), OndaIcons.AddPerson, Keys.Control | Keys.Shift | Keys.N);
    }
}
