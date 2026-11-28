using System.Drawing.Text;

namespace Onda;

public enum OndaThemeMode { Light, Dark }

/// <summary>Temanın renk paleti. Tüm Onda bileşenleri renklerini buradan alır.</summary>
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

    public static OndaThemeMode Mode { get; private set; } = OndaThemeMode.Light;
    public static Color Accent { get; private set; } = DefaultAccent;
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

    public static Font Font { get; } = new("Segoe UI", 9.75f);
    public static Font FontSemibold { get; } = new("Segoe UI Semibold", 9.75f);
    public static Font FontSmall { get; } = new("Segoe UI", 8.25f);
    public static Font FontSemiboldSmall { get; } = new("Segoe UI Semibold", 8.75f);
    public static Font FontSemiboldLarge { get; } = new("Segoe UI Semibold", 11f);
    public static Font FontValue { get; } = new("Segoe UI Semibold", 20f);
    public static Font FontTitle { get; } = new("Segoe UI Semibold", 11.25f);
    public static Font FontHeader { get; } = new("Segoe UI Semibold", 18f);
    public static Font FontMono { get; } = new("Consolas", 10.5f);

    /// <summary>Windows 11'de Segoe Fluent Icons, Windows 10'da Segoe MDL2 Assets.</summary>
    public static string IconFamily { get; } = FindIconFamily();
    public static Font IconFont { get; } = new(IconFamily, 10.5f);
    public static Font IconFontSmall { get; } = new(IconFamily, 8f);
    public static Font IconFontLarge { get; } = new(IconFamily, 16f);

    public static void Apply(OndaThemeMode mode, Color? accent = null)
    {
        Mode = mode;
        if (accent is { } a) Accent = a;
        Colors = Build(Mode, Accent);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void Toggle() => Apply(Mode == OndaThemeMode.Light ? OndaThemeMode.Dark : OndaThemeMode.Light);

    static OndaPalette Build(OndaThemeMode m, Color a) => m == OndaThemeMode.Light
        ? new(Hex(0xF3F5F9), Hex(0xFFFFFF), Hex(0xF0F2F6), Hex(0xDCE1E8), Hex(0xB4BCC8),
              Hex(0x111827), Hex(0x6B7280), a, Color.White,
              Hex(0x16A34A), Hex(0xD97706), Hex(0xDC2626), Hex(0x2563EB))
        : new(Hex(0x0F1115), Hex(0x181B21), Hex(0x21252D), Hex(0x2D323C), Hex(0x4A5160),
              Hex(0xE8EAED), Hex(0x9AA1AC), ColorX.Shade(a, 0.10f), Color.White,
              Hex(0x22C55E), Hex(0xF59E0B), Hex(0xEF4444), Hex(0x3B82F6));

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
