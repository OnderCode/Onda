using System.Drawing.Text;

namespace Onda;

public enum OndaThemeMode
{
    /// <summary>Açık tema.</summary>
    Light,
    /// <summary>Koyu tema.</summary>
    Dark
}

/// <summary>Temanın renk paleti. Tüm Onda bileşenleri renklerini buradan alır.</summary>
/// <param name="Background">Sayfa/pencere zemin rengi.</param>
/// <param name="Surface">Kart, panel ve giriş alanı yüzey rengi.</param>
/// <param name="SurfaceAlt">Yüzeyin alternatif (biraz farklı tonlu) rengi; başlık şeritleri ve ikincil alanlar için.</param>
/// <param name="Border">Normal kenarlık rengi.</param>
/// <param name="BorderStrong">Vurgulu (daha belirgin) kenarlık rengi.</param>
/// <param name="Text">Ana yazı rengi.</param>
/// <param name="TextMuted">Soluk, ikincil yazı rengi.</param>
/// <param name="Primary">Vurgu (ana) rengi.</param>
/// <param name="OnPrimary">Vurgu rengi üstündeki yazı rengi.</param>
/// <param name="Success">Başarı rengi.</param>
/// <param name="Warning">Uyarı rengi.</param>
/// <param name="Danger">Tehlike/hata rengi.</param>
/// <param name="Info">Bilgi rengi.</param>
public sealed record OndaPalette(
    Color Background, Color Surface, Color SurfaceAlt, Color Border, Color BorderStrong,
    Color Text, Color TextMuted,
    Color Primary, Color OnPrimary,
    Color Success, Color Warning, Color Danger, Color Info);

/// <summary>
/// Onda tema motoru. <c>OndaTheme.Apply(OndaThemeMode.Dark, Color.Purple)</c> ile
/// açık olan bütün ekranlar anında yeni temaya geçer.
/// </summary>
public static class OndaTheme
{
    static readonly Color DefaultAccent = Color.FromArgb(37, 99, 235);

    /// <summary>Tema veya vurgu rengi değiştiğinde tetiklenir.</summary>
    public static event EventHandler? Changed;

    /// <summary>Geçerli tema kipi (açık/koyu); değiştirmek için <see cref="Apply(OndaThemeMode, Color?)"/> ya da <see cref="Toggle"/> kullanılır.</summary>
    public static OndaThemeMode Mode { get; private set; } = OndaThemeMode.Light;
    /// <summary>Geçerli vurgu (ana) rengi.</summary>
    public static Color Accent { get; private set; } = DefaultAccent;
    /// <summary>Geçerli renk paleti; bileşenler renklerini buradan alır.</summary>
    public static OndaPalette Colors { get; private set; } = Build(OndaThemeMode.Light, DefaultAccent);

    static int _radius = 8;

    /// <summary>
    /// Geçiş animasyonları (toast, diyalog, kart, anahtar, onay kutusu, giriş odağı, iskelet) açık mı?
    /// Kapalıyken ya da Windows'ta animasyon efektleri kapalıyken (erişilebilirlik) her şey anında olur.
    /// </summary>
    public static bool Animations { get; set; } = true;

    internal static bool MotionOn
    {
        get
        {
            if (!Animations) return false;
            try { return SystemInformation.UIEffectsEnabled; } catch { return true; }
        }
    }

    /// <summary>Köşe yuvarlaklığı (piksel). Değişince bütün ekranlar güncellenir.</summary>
    public static int Radius
    {
        get => _radius;
        set { _radius = MathX.Clamp(value, 0, 20); Changed?.Invoke(null, EventArgs.Empty); }
    }

    // Yazı tipleri tema belirteciyle (Apply(OndaThemeTokens)) değişebilir; her değişimde takım yeniden kurulur.
    const string BaseFamily = "Segoe UI";
    const float BaseSize = 9.75f;
    static string _family = BaseFamily;
    static float _fontSize = BaseSize;
    static OndaThemeTokens? _tokens;
    static OndaDensity _density = OndaDensity.Normal;

    /// <summary>Varsayılan yazı tipi (9,75 pt).</summary>
    public static Font Font { get; private set; } = MakeFont(BaseFamily, 9.75f, false);
    /// <summary>Varsayılan boyutta kalın yazı tipi.</summary>
    public static Font FontSemibold { get; private set; } = MakeFont(BaseFamily, 9.75f, true);
    /// <summary>Küçük yazı tipi (8,25 pt); ipucu ve ikincil metinler için.</summary>
    public static Font FontSmall { get; private set; } = MakeFont(BaseFamily, 8.25f, false);
    /// <summary>Küçük boyutta kalın yazı tipi.</summary>
    public static Font FontSemiboldSmall { get; private set; } = MakeFont(BaseFamily, 8.75f, true);
    /// <summary>Büyük boyutta kalın yazı tipi.</summary>
    public static Font FontSemiboldLarge { get; private set; } = MakeFont(BaseFamily, 11f, true);
    /// <summary>Büyük sayısal değerler için iri kalın yazı tipi (istatistik kartları).</summary>
    public static Font FontValue { get; private set; } = MakeFont(BaseFamily, 20f, true);
    /// <summary>Başlıklar için kalın yazı tipi (11,25 pt).</summary>
    public static Font FontTitle { get; private set; } = MakeFont(BaseFamily, 11.25f, true);
    /// <summary>Sayfa üst başlığı için iri kalın yazı tipi (18 pt).</summary>
    public static Font FontHeader { get; private set; } = MakeFont(BaseFamily, 18f, true);
    /// <summary>Sabit genişlikli (Consolas) yazı tipi; kod ve numaralar için.</summary>
    public static Font FontMono { get; } = new("Consolas", 10.5f);

    static Font MakeFont(string family, float pt, bool semibold)
    {
        if (family == BaseFamily) return new Font(semibold ? "Segoe UI Semibold" : BaseFamily, pt);
        return new Font(family, pt, semibold ? FontStyle.Bold : FontStyle.Regular);
    }

    static Font[] FontSet() => new[] { Font, FontSemibold, FontSmall, FontSemiboldSmall, FontSemiboldLarge, FontValue, FontTitle, FontHeader };

    /// <summary>Yazı ailesi ve temel boyut değişirse yazı tipi takımını yeniler; açık pencerelerdeki eski temel yazı tiplerini yenileriyle değiştirir.</summary>
    static void SetFonts(string family, float size)
    {
        if (family != BaseFamily && !FamilyInstalled(family)) family = BaseFamily;
        size = MathX.Clamp(size, 6f, 24f);
        if (family == _family && Math.Abs(size - _fontSize) < 0.001f) return;
        var old = FontSet();
        _family = family; _fontSize = size;
        float k = size / BaseSize;
        Font = MakeFont(family, 9.75f * k, false);
        FontSemibold = MakeFont(family, 9.75f * k, true);
        FontSmall = MakeFont(family, 8.25f * k, false);
        FontSemiboldSmall = MakeFont(family, 8.75f * k, true);
        FontSemiboldLarge = MakeFont(family, 11f * k, true);
        FontValue = MakeFont(family, 20f * k, true);
        FontTitle = MakeFont(family, 11.25f * k, true);
        FontHeader = MakeFont(family, 18f * k, true);
        var now = FontSet();
        foreach (Form f in Application.OpenForms) SwapFonts(f, old, now);
    }

    static void SwapFonts(Control c, Font[] old, Font[] now)
    {
        for (int i = 0; i < old.Length; i++)
            if (OndaDesign.SameFont(c.Font, old[i])) { c.Font = now[i]; break; }
        foreach (Control child in c.Controls) SwapFonts(child, old, now);
    }

    static bool FamilyInstalled(string family)
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => string.Equals(f.Name, family, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Satır / giriş yoğunluğu belirteci. Bileşenlerin varsayılan ölçüleri değişmez; <see cref="DensityScale"/> ile kendi yerleşiminize uygulayabilirsiniz.</summary>
    public static OndaDensity Density
    {
        get => _density;
        set { _density = value; if (_tokens != null) _tokens.Density = value; Changed?.Invoke(null, EventArgs.Empty); }
    }

    /// <summary><see cref="Density"/> için yükseklik çarpanı (sıkı 0,85; normal 1; ferah 1,15).</summary>
    public static float DensityScale => OndaThemeTokens.DensityScale(_density);

    /// <summary>Windows 11'de Segoe Fluent Icons, Windows 10'da Segoe MDL2 Assets.</summary>
    public static string IconFamily { get; } = FindIconFamily();
    /// <summary>Simge yazı tipi (Segoe Fluent Icons), orta boy.</summary>
    public static Font IconFont { get; } = new(IconFamily, 10.5f);
    /// <summary>Simge yazı tipi, küçük boy.</summary>
    public static Font IconFontSmall { get; } = new(IconFamily, 8f);
    /// <summary>Simge yazı tipi, büyük boy.</summary>
    public static Font IconFontLarge { get; } = new(IconFamily, 16f);

    /// <summary>Temayı ve isteğe bağlı vurgu rengini uygular; vurgu verilirse özel belirteç paleti bırakılır. Açık ekranlar <see cref="Changed"/> ile anında güncellenir.</summary>
    public static void Apply(OndaThemeMode mode, Color? accent = null)
    {
        Mode = mode;
        if (accent is { } a) { Accent = a; _tokens = null; }   // yeni vurgu rengi özel paleti bırakır
        if (_tokens != null) _tokens.IsDark = mode == OndaThemeMode.Dark;
        Colors = _tokens != null ? ToPalette(mode == OndaThemeMode.Dark ? _tokens.Dark : _tokens.Light) : Build(Mode, Accent);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Tema belirteçlerini (iki palet, köşe yuvarlaklığı, yazı tipi, yoğunluk) uygular; açık ekranlar anında güncellenir.
    /// Sonraki <see cref="Toggle"/> belirteçlerin öbür paletine geçer.
    /// </summary>
    public static void Apply(OndaThemeTokens tokens)
    {
        if (tokens == null) throw new ArgumentNullException(nameof(tokens));
        var t = tokens.Clone();
        _tokens = t;
        Mode = t.IsDark ? OndaThemeMode.Dark : OndaThemeMode.Light;
        Colors = ToPalette(t.Active);
        Accent = FromRgb(t.Light.Primary);
        _radius = MathX.Clamp(t.Radius, 0, 20);
        _density = t.Density;
        SetFonts(t.FontFamily, t.FontSize);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Şu anki temanın belirteçleri (Apply ile geri uygulanabilir, JSON'a yazılabilir).</summary>
    public static OndaThemeTokens Export()
    {
        OndaThemeTokens t;
        if (_tokens != null) t = _tokens.Clone();
        else
        {
            t = new OndaThemeTokens
            {
                Name = "Onda",
                Light = FromPalette(Build(OndaThemeMode.Light, Accent)),
                Dark = FromPalette(Build(OndaThemeMode.Dark, Accent)),
            };
        }
        t.IsDark = Mode == OndaThemeMode.Dark;
        t.Radius = _radius;
        t.Density = _density;
        t.FontFamily = _family;
        t.FontSize = _fontSize;
        return t;
    }

    /// <summary>JSON tema dosyasını okuyup uygular. Dosya okunamaz ya da geçerli bir tema değilse false döner ve tema değişmez.</summary>
    public static bool LoadFile(string path)
    {
        string json;
        try { json = File.ReadAllText(path); }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        if (!OndaThemeTokens.TryFromJson(json, out var tokens)) return false;
        Apply(tokens);
        return true;
    }

    /// <summary>Şu anki temayı JSON dosyasına yazar (UTF-8).</summary>
    public static void SaveFile(string path) => File.WriteAllText(path, Export().ToJson(), new System.Text.UTF8Encoding(false));

    static Color FromRgb(int rgb) => Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
    static int ToRgb(Color c) => (c.R << 16) | (c.G << 8) | c.B;

    static OndaPalette ToPalette(OndaThemePalette p) => new(
        FromRgb(p.Background), FromRgb(p.Surface), FromRgb(p.SurfaceAlt), FromRgb(p.Border), FromRgb(p.BorderStrong),
        FromRgb(p.Text), FromRgb(p.TextMuted), FromRgb(p.Primary), FromRgb(p.OnPrimary),
        FromRgb(p.Success), FromRgb(p.Warning), FromRgb(p.Danger), FromRgb(p.Info));

    static OndaThemePalette FromPalette(OndaPalette c) => new()
    {
        Background = ToRgb(c.Background), Surface = ToRgb(c.Surface), SurfaceAlt = ToRgb(c.SurfaceAlt),
        Border = ToRgb(c.Border), BorderStrong = ToRgb(c.BorderStrong), Text = ToRgb(c.Text), TextMuted = ToRgb(c.TextMuted),
        Primary = ToRgb(c.Primary), OnPrimary = ToRgb(c.OnPrimary), Success = ToRgb(c.Success),
        Warning = ToRgb(c.Warning), Danger = ToRgb(c.Danger), Info = ToRgb(c.Info),
    };

    /// <summary>Açık ve koyu tema arasında geçiş yapar.</summary>
    public static void Toggle() => Apply(Mode == OndaThemeMode.Light ? OndaThemeMode.Dark : OndaThemeMode.Light);

    /// <summary>Koyu temadayken de açık temanın renkleri: ekrandan dışarı çıkan resimler (OndaPostcard) hep açık çizilir.</summary>
    internal static OndaPalette LightColors => Mode == OndaThemeMode.Light ? Colors : _tokens != null ? ToPalette(_tokens.Light) : Build(OndaThemeMode.Light, Accent);

    static OndaPalette Build(OndaThemeMode m, Color a) => m == OndaThemeMode.Light
        ? new(Hex(0xF3F5F9), Hex(0xFFFFFF), Hex(0xF0F2F6), Hex(0xDCE1E8), Hex(0xB4BCC8),
              Hex(0x111827), Hex(0x6B7280), a, Color.White,
              Hex(0x16A34A), Hex(0xD97706), Hex(0xDC2626), Hex(0x2563EB))
        : new(Hex(0x0F1115), Hex(0x181B21), Hex(0x21252D), Hex(0x2D323C), Hex(0x4A5160),
              Hex(0xE8EAED), Hex(0x9AA1AC), DarkPrimary(a), Color.White,
              Hex(0x22C55E), Hex(0xF59E0B), Hex(0xEF4444), Hex(0x3B82F6));

    /// <summary>
    /// Koyu temada vurgu rengi zeminde seçilsin diye biraz açılır; ama üstündeki beyaz yazının kontrastı
    /// WCAG 4,5:1'in altına inmeyecek kadar (en çok %10).
    /// </summary>
    internal static Color DarkPrimary(Color a)
    {
        for (float t = 0.10f; t > 0f; t -= 0.01f)
        {
            var c = ColorX.Shade(a, t);
            if (ContrastWithWhite(c) >= 4.5) return c;
        }
        return a;
    }

    internal static double ContrastWithWhite(Color c)
    {
        static double Lin(int v) { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        double l = 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        return 1.05 / (l + 0.05);
    }
    static Color Hex(int rgb) => Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);

    static string FindIconFamily()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }
}

/// <summary>Renk yardımcıları.</summary>
public static class ColorX
{
    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    /// <summary>t &gt; 0 açar (beyaza), t &lt; 0 koyulaştırır (siyaha).</summary>
    public static Color Shade(Color c, float t) => t >= 0
        ? Blend(c, Color.FromArgb(c.A, 255, 255, 255), t)
        : Blend(c, Color.FromArgb(c.A, 0, 0, 0), -t);

    public static Color Alpha(Color c, int alpha) => Color.FromArgb(MathX.Clamp(alpha, 0, 255), c);

    /// <summary>Rengin tonunu derece cinsinden kaydırır (degrade uçları için).</summary>
    public static Color HueShift(Color c, float degrees)
    {
        float h = (c.GetHue() + degrees) % 360f; if (h < 0) h += 360f;
        return FromHsl(c.A, h, c.GetSaturation(), c.GetBrightness());
    }

    public static Color FromHsl(int a, float h, float s, float l)
    {
        float q = l < 0.5f ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
        float Hue(float t)
        {
            if (t < 0) t += 1; if (t > 1) t -= 1;
            return t < 1f / 6 ? p + (q - p) * 6 * t : t < 0.5f ? q : t < 2f / 3 ? p + (q - p) * (2f / 3 - t) * 6 : p;
        }
        float hk = h / 360f;
        return Color.FromArgb(a, (int)Math.Round(Hue(hk + 1f / 3) * 255), (int)Math.Round(Hue(hk) * 255), (int)Math.Round(Hue(hk - 1f / 3) * 255));
    }

    /// <summary>Koyu temada okunur kalsın diye rengi biraz açar.</summary>
    public static Color Readable(Color c) => OndaTheme.Mode == OndaThemeMode.Dark ? Shade(c, 0.25f) : c;
}
