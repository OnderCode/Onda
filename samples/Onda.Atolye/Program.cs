using System.Globalization;

namespace Onda.Atolye;

static class Program
{
    /// <summary>"--shots klasör": her bileşenin ekran görüntüsü (kontrol için).</summary>
    public static string? ShotsDir { get; private set; }
    /// <summary>"--check dosya": her örneğin bütün senaryolarını çalıştırır, hataları dosyaya yazar.</summary>
    public static string? CheckFile { get; private set; }

    [STAThread]
    static void Main(string[] args)
    {
        int si = Array.IndexOf(args, "--shots");
        if (si >= 0 && si + 1 < args.Length) ShotsDir = args[si + 1];
        int ci = Array.IndexOf(args, "--check");
        if (ci >= 0 && ci + 1 < args.Length) CheckFile = args[ci + 1];
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OndaToast.Error(e.Exception.Message, "Beklenmeyen hata");
        ApplicationConfiguration.Initialize();
        int ti = Array.IndexOf(args, "--toolbox-icons");
        if (ti >= 0 && ti + 1 < args.Length) { ToolboxIcons.Write(args[ti + 1]); return; }
        Application.Run(new MainForm());
    }
}
