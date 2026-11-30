using Onda;

namespace OndaApp;

/// <summary>Kullanıcı tercihleri (tema, vurgu rengi, köşe). %LOCALAPPDATA%\OndaApp\ayarlar.txt dosyasında saklanır.</summary>
sealed class AppSettings
{
    public OndaThemeMode Mode { get; set; } = OndaThemeMode.Light;
    public int AccentArgb { get; set; } = Color.FromArgb(37, 99, 235).ToArgb();
    public int Radius { get; set; } = 8;

    static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OndaApp", "ayarlar.txt");

    public static AppSettings Load()
    {
        var s = new AppSettings();
        try
        {
            if (!File.Exists(FilePath)) return s;
            foreach (var line in File.ReadAllLines(FilePath))
            {
                var parts = line.Split(new[] { '=' }, 2);
                if (parts.Length != 2 || !int.TryParse(parts[1], out var v)) continue;
                switch (parts[0])
                {
                    case "mode": s.Mode = v == 1 ? OndaThemeMode.Dark : OndaThemeMode.Light; break;
                    case "accent": s.AccentArgb = v; break;
                    case "radius": s.Radius = Math.Max(0, Math.Min(16, v)); break;
                }
            }
        }
        catch { /* bozuk ya da okunamayan dosya: varsayılanlar */ }
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllLines(FilePath, new[] { $"mode={(int)Mode}", $"accent={AccentArgb}", $"radius={Radius}" });
        }
        catch { /* ayar kaydedilemezse uygulama çalışmaya devam eder */ }
    }

    public void ApplyTheme()
    {
        OndaTheme.Radius = Radius;
        OndaTheme.Apply(Mode, Color.FromArgb(AccentArgb));
    }

    /// <summary>Temanın şu anki hâlini (ör. yan menüdeki ay simgesiyle değiştirilmiş) okur ve kaydeder.</summary>
    public static void SaveCurrent()
    {
        var s = Load();
        s.Mode = OndaTheme.Mode;
        s.AccentArgb = OndaTheme.Accent.ToArgb();
        s.Radius = OndaTheme.Radius;
        s.Save();
    }
}
