using System.Globalization;

namespace Onda;

/// <summary>Renk seçicinin dönüşümleri: RGB ↔ HSV ↔ HSL ↔ hex. Arayüzsüzdür ve her yerde aynı yuvarlamayı kullanır.</summary>
internal static class OndaColorMath
{
    /// <summary>0..1 değeri 0..255'e yuvarlar.</summary>
    internal static int Byte(float v) => MathX.Clamp((int)Math.Round(v * 255f, MidpointRounding.AwayFromZero), 0, 255);

    /// <summary>Tonu 0..360 aralığına sarar (360 → 0).</summary>
    internal static float WrapHue(float h) { h %= 360f; return h < 0 ? h + 360f : h; }

    static Color FromUnit(float r, float g, float b, int a) => Color.FromArgb(a, Byte(r), Byte(g), Byte(b));

    /// <summary>RGB → (ton 0..360, doygunluk 0..1, parlaklık 0..1). Gri renkte ton 0.</summary>
    internal static (float H, float S, float V) ToHsv(Color c)
    {
        float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        return (Hue(r, g, b, max, d), max <= 0f ? 0f : d / max, max);
    }

    static float Hue(float r, float g, float b, float max, float d)
    {
        if (d <= 0f) return 0f;
        float h = max == r ? ((g - b) / d) % 6f : max == g ? (b - r) / d + 2f : (r - g) / d + 4f;
        return WrapHue(h * 60f);
    }

    /// <summary>HSV → RGB. Ton 0..360, doygunluk ve parlaklık 0..1.</summary>
    internal static Color FromHsv(float h, float s, float v, int alpha = 255)
    {
        h = WrapHue(h); s = MathX.Clamp(s, 0f, 1f); v = MathX.Clamp(v, 0f, 1f);
        float c = v * s, x = c * (1f - Math.Abs(h / 60f % 2f - 1f)), m = v - c;
        (float r, float g, float b) = h < 60f ? (c, x, 0f) : h < 120f ? (x, c, 0f) : h < 180f ? (0f, c, x) : h < 240f ? (0f, x, c) : h < 300f ? (x, 0f, c) : (c, 0f, x);
        return FromUnit(r + m, g + m, b + m, alpha);
    }

    /// <summary>RGB → (ton 0..360, doygunluk 0..1, açıklık 0..1).</summary>
    internal static (float H, float S, float L) ToHsl(Color c)
    {
        float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        float l = (max + min) / 2f;
        float s = d <= 0f ? 0f : d / (1f - Math.Abs(2f * l - 1f));
        return (Hue(r, g, b, max, d), MathX.Clamp(s, 0f, 1f), l);
    }

    /// <summary>HSL → RGB. Ton 0..360, doygunluk ve açıklık 0..1.</summary>
    internal static Color FromHsl(float h, float s, float l, int alpha = 255)
    {
        h = WrapHue(h); s = MathX.Clamp(s, 0f, 1f); l = MathX.Clamp(l, 0f, 1f);
        float c = (1f - Math.Abs(2f * l - 1f)) * s, x = c * (1f - Math.Abs(h / 60f % 2f - 1f)), m = l - c / 2f;
        (float r, float g, float b) = h < 60f ? (c, x, 0f) : h < 120f ? (x, c, 0f) : h < 180f ? (0f, c, x) : h < 240f ? (0f, x, c) : h < 300f ? (x, 0f, c) : (c, 0f, x);
        return FromUnit(r + m, g + m, b + m, alpha);
    }

    /// <summary>"#RRGGBB" (saydamsa ve istenirse "#RRGGBBAA"; büyük harf).</summary>
    internal static string ToHex(Color c, bool withAlpha = false)
    {
        string s = c.R.ToString("X2", CultureInfo.InvariantCulture) + c.G.ToString("X2", CultureInfo.InvariantCulture) + c.B.ToString("X2", CultureInfo.InvariantCulture);
        if (withAlpha && c.A < 255) s += c.A.ToString("X2", CultureInfo.InvariantCulture);
        return "#" + s;
    }

    /// <summary>"#abc", "abc", "#aabbcc", "#abcd", "#aabbccdd" (sondaki iki hane saydamlık, CSS gibi) biçimlerini çözer.</summary>
    internal static bool TryParseHex(string? text, out Color color)
    {
        color = Color.Empty;
        string s = (text ?? "").Trim();
        if (s.StartsWith("#", StringComparison.Ordinal)) s = s.Substring(1);
        if (s.Length is not (3 or 4 or 6 or 8)) return false;
        foreach (char ch in s) if (!Uri.IsHexDigit(ch)) return false;
        if (s.Length <= 4)
        {
            var sb = new System.Text.StringBuilder(s.Length * 2);
            foreach (char ch in s) sb.Append(ch).Append(ch);
            s = sb.ToString();
        }
        int Part(int i) => int.Parse(s.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        color = Color.FromArgb(s.Length == 8 ? Part(3) : 255, Part(0), Part(1), Part(2));
        return true;
    }

    /// <summary>İki rengin RGB değerleri aynı mı (saydamlığa bakmadan).</summary>
    internal static bool SameRgb(Color a, Color b) => a.R == b.R && a.G == b.G && a.B == b.B;

    /// <summary>Renk üzerinde okunur (siyah ya da beyaz) yazı rengi.</summary>
    internal static Color OnColor(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 150 ? Color.FromArgb(30, 30, 30) : Color.White;
}
