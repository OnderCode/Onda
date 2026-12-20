using System.Globalization;

namespace Onda.Studio;

static class Program
{
    /// <summary>"--shots klasör": tasarımcı ekranlarının görüntüsünü alıp kapanır (kontrol için).</summary>
    public static string? ShotsDir { get; private set; }

    [STAThread]
    static void Main(string[] args)
    {
        int si = Array.IndexOf(args, "--shots");
        if (si >= 0 && si + 1 < args.Length) ShotsDir = args[si + 1];
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OndaToast.Error(e.Exception.Message, "Beklenmeyen hata");
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
