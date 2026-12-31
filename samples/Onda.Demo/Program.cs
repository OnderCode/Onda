using System.Globalization;

namespace Onda.Demo;

static class Program
{
    /// <summary>"--shots klasör" ile açılırsa ekran görüntülerini kaydedip kapanır.</summary>
    public static string? ShotsDir { get; private set; }

    /// <summary>"--tour klasör [--docs]": bütün sayfaların açık/koyu ekran görüntüleri.</summary>
    public static string? TourDir { get; private set; }
    public static bool TourDocs { get; private set; }

    /// <summary>"--offscreen": tur, görünmeyen bir yerde ve odak almadan yapılır; bilgisayarı kullananı bölmez.</summary>
    public static bool Offscreen { get; private set; }

    [STAThread]
    static void Main(string[] args)
    {
        int si = Array.IndexOf(args, "--shots");
        if (si >= 0 && si + 1 < args.Length) ShotsDir = args[si + 1];
        int ti = Array.IndexOf(args, "--tour");
        if (ti >= 0 && ti + 1 < args.Length) TourDir = args[ti + 1];
        TourDocs = Array.IndexOf(args, "--docs") >= 0;
        Offscreen = TourDir != null && Array.IndexOf(args, "--offscreen") >= 0;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Report(e.ExceptionObject as Exception);
        ApplicationConfiguration.Initialize();
        try { Application.Run(new ShellForm()); }
        catch (Exception ex) { Report(ex); }
    }

    /// <summary>Beklenmeyen hatayı crash.log'a yazar ve gösterir.</summary>
    static void Report(Exception? ex)
    {
        try
        {
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\.."));
            File.AppendAllText(Path.Combine(root, "crash.log"), $"[{DateTime.Now:HH:mm:ss}] {ex}\r\n\r\n");
        }
        catch { }
        try { OndaMessageBox.Error(null, ex?.Message ?? "Bilinmeyen hata", "Beklenmeyen hata"); } catch { }
    }
}
