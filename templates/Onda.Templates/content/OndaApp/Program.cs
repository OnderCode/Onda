using System.Globalization;
using Onda;

namespace OndaApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        // İngilizce arayüz için: OndaStrings.Current = OndaStrings.English();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OndaMessageBox.Error(null, e.Exception.Message, "Beklenmeyen hata");

//-:cnd:noEmit
#if NETFRAMEWORK
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#else
        ApplicationConfiguration.Initialize();
#endif
//+:cnd:noEmit
        AppSettings.Load().ApplyTheme();
        Application.Run(new MainForm());
    }
}
