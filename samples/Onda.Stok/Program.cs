using System.Globalization;

namespace Onda.Stok;

static class Program
{
    /// <summary>"--shots klasör": ekran görüntülerini kaydedip kapanır.</summary>
    public static string? ShotsDir { get; private set; }

    /// <summary>Ekran görüntüsü kipinde mi? (Bu kipte tercihler okunmaz/yazılmaz.)</summary>
    public static bool Shots => ShotsDir != null;

    [STAThread]
    static void Main(string[] args)
    {
        int si = Array.IndexOf(args, "--shots");
        if (si >= 0 && si + 1 < args.Length) ShotsDir = args[si + 1];
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OndaToast.Error(e.Exception.Message, "Beklenmeyen hata");
        ApplicationConfiguration.Initialize();
        if (Shots)
        {
            Depo.Varsayilan.Gecikme = 0;
            OndaStrings.UseTurkish();
            OndaTheme.Apply(OndaThemeMode.Light);
        }
        else Ayar.Uygula();
        Application.Run(new AnaForm());
    }
}
