namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Tema düzenleyici: düşük kontrast uyarısı; {0} = ölçülen oran.</summary>
    public string ThemeContrastLow { get; set; } = "Düşük kontrast ({0}:1) — en az 4,5:1 önerilir";

    /// <summary>Tema dosyası aç/kaydet penceresinin süzgeci.</summary>
    public string ThemeFileFilter { get; set; } = "Onda teması (*.json)|*.json";

    /// <summary>JSON panoya kopyalanınca.</summary>
    public string ThemeCopied { get; set; } = "Tema JSON'u panoya kopyalandı";

    /// <summary>Tema dosyaya yazılınca.</summary>
    public string ThemeSaved { get; set; } = "Tema dosyaya kaydedildi";

    /// <summary>Dosya geçerli bir tema değilse.</summary>
    public string ThemeLoadFailed { get; set; } = "Dosya geçerli bir Onda teması değil";

    partial void EnglishThemeEditor()
    {
        ThemeContrastLow = "Low contrast ({0}:1) — at least 4.5:1 recommended";
        ThemeFileFilter = "Onda theme (*.json)|*.json";
        ThemeCopied = "Theme JSON copied to clipboard";
        ThemeSaved = "Theme saved to file";
        ThemeLoadFailed = "The file is not a valid Onda theme";
    }
}
