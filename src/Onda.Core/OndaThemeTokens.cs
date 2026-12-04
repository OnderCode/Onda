using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Onda;

/// <summary>Bileşenlerin satır ve giriş yüksekliği yoğunluğu.</summary>
public enum OndaDensity
{
    /// <summary>Sıkı: daha çok satır sığar.</summary>
    Compact,
    /// <summary>Varsayılan.</summary>
    Normal,
    /// <summary>Ferah: dokunmatik ekranlar ve büyük monitörler için.</summary>
    Comfortable,
}

/// <summary>Renk yardımcıları (arayüzden bağımsız): "#RRGGBB" okuma/yazma ve WCAG kontrastı. Renkler 0xRRGGBB tamsayısıdır.</summary>
public static class OndaThemeColor
{
    /// <summary>"#RRGGBB" (büyük harf).</summary>
    public static string ToHex(int rgb) => "#" + (rgb & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);

    /// <summary>"#RRGGBB", "RRGGBB", "#RGB" ve "#RRGGBBAA" (saydamlık atılır) biçimlerini okur; boşlukları yok sayar.</summary>
    public static bool TryParse(string? text, out int rgb)
    {
        rgb = 0;
        if (text == null) return false;
        var s = text.Trim();
        if (s.StartsWith("#", StringComparison.Ordinal)) s = s.Substring(1);
        if (s.Length == 3)
            s = new string(new[] { s[0], s[0], s[1], s[1], s[2], s[2] });
        else if (s.Length == 8)
            s = s.Substring(0, 6);
        if (s.Length != 6) return false;
        return int.TryParse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }

    /// <summary>WCAG göreli parlaklığı (0 siyah, 1 beyaz).</summary>
    public static double Luminance(int rgb)
    {
        double Ch(int v)
        {
            double c = v / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Ch((rgb >> 16) & 255) + 0.7152 * Ch((rgb >> 8) & 255) + 0.0722 * Ch(rgb & 255);
    }

    /// <summary>WCAG kontrast oranı (1 ile 21 arası).</summary>
    public static double Contrast(int a, int b)
    {
        double la = Luminance(a), lb = Luminance(b);
        double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>Normal metin için WCAG AA eşiği (4.5:1) sağlanıyor mu.</summary>
    public static bool IsReadable(int foreground, int background) => Contrast(foreground, background) >= MinTextContrast;

    /// <summary>Normal metin için en düşük kontrast oranı (WCAG AA): 4.5.</summary>
    public const double MinTextContrast = 4.5;
}

/// <summary>Bir kontrast uyarısı: hangi ön plan/zemin çifti, oran kaç.</summary>
public sealed class OndaContrastIssue
{
    internal OndaContrastIssue(string foregroundToken, string backgroundToken, double ratio)
    {
        ForegroundToken = foregroundToken; BackgroundToken = backgroundToken; Ratio = ratio;
    }

    /// <summary>Yazı rengi belirteci (örn. "text").</summary>
    public string ForegroundToken { get; }

    /// <summary>Zemin belirteci (örn. "background").</summary>
    public string BackgroundToken { get; }

    /// <summary>Ölçülen oran.</summary>
    public double Ratio { get; }
}

/// <summary>Açık ya da koyu bir paletin 13 rengi (0xRRGGBB).</summary>
public sealed class OndaThemePalette
{
    /// <summary>Belirteç adları (JSON anahtarları), düzenleyici sırasıyla.</summary>
    public static readonly IReadOnlyList<string> TokenNames = new[]
    {
        "background", "surface", "surfaceAlt", "border", "borderStrong", "text", "textMuted",
        "primary", "onPrimary", "success", "warning", "danger", "info",
    };

    /// <summary>Sayfa zemini.</summary>
    public int Background { get; set; }
    /// <summary>Kart ve giriş yüzeyi.</summary>
    public int Surface { get; set; }
    /// <summary>İkincil yüzey (başlık şeridi, salt okunur alan).</summary>
    public int SurfaceAlt { get; set; }
    /// <summary>İnce kenarlık.</summary>
    public int Border { get; set; }
    /// <summary>Belirgin kenarlık.</summary>
    public int BorderStrong { get; set; }
    /// <summary>Ana metin.</summary>
    public int Text { get; set; }
    /// <summary>Soluk metin.</summary>
    public int TextMuted { get; set; }
    /// <summary>Vurgu (birincil) rengi.</summary>
    public int Primary { get; set; }
    /// <summary>Vurgu renginin üstündeki yazı rengi.</summary>
    public int OnPrimary { get; set; }
    /// <summary>Başarı.</summary>
    public int Success { get; set; }
    /// <summary>Uyarı.</summary>
    public int Warning { get; set; }
    /// <summary>Hata / tehlike.</summary>
    public int Danger { get; set; }
    /// <summary>Bilgi.</summary>
    public int Info { get; set; }

    /// <summary>Adıyla renk okur/yazar (büyük-küçük harf duyarsız). Bilinmeyen ad ArgumentException verir.</summary>
    public int this[string token]
    {
        get
        {
            switch (Norm(token))
            {
                case "background": return Background;
                case "surface": return Surface;
                case "surfacealt": return SurfaceAlt;
                case "border": return Border;
                case "borderstrong": return BorderStrong;
                case "text": return Text;
                case "textmuted": return TextMuted;
                case "primary": return Primary;
                case "onprimary": return OnPrimary;
                case "success": return Success;
                case "warning": return Warning;
                case "danger": return Danger;
                case "info": return Info;
                default: throw new ArgumentException("Bilinmeyen belirteç: " + token, nameof(token));
            }
        }
        set
        {
            value &= 0xFFFFFF;
            switch (Norm(token))
            {
                case "background": Background = value; break;
                case "surface": Surface = value; break;
                case "surfacealt": SurfaceAlt = value; break;
                case "border": Border = value; break;
                case "borderstrong": BorderStrong = value; break;
                case "text": Text = value; break;
                case "textmuted": TextMuted = value; break;
                case "primary": Primary = value; break;
                case "onprimary": OnPrimary = value; break;
                case "success": Success = value; break;
                case "warning": Warning = value; break;
                case "danger": Danger = value; break;
                case "info": Info = value; break;
                default: throw new ArgumentException("Bilinmeyen belirteç: " + token, nameof(token));
            }
        }
    }

    internal static bool IsToken(string token)
    {
        var n = Norm(token);
        foreach (var t in TokenNames) if (Norm(t) == n) return true;
        return false;
    }

    static string Norm(string s) => (s ?? "").Trim().ToLowerInvariant();

    /// <summary>Kopyasını verir.</summary>
    public OndaThemePalette Clone()
    {
        var p = new OndaThemePalette();
        foreach (var t in TokenNames) p[t] = this[t];
        return p;
    }

    /// <summary>İki palet aynı renklere sahip mi.</summary>
    public bool SameAs(OndaThemePalette? other)
    {
        if (other == null) return false;
        foreach (var t in TokenNames) if (this[t] != other[t]) return false;
        return true;
    }

    /// <summary>
    /// Okunabilirlik denetimi: metin ve soluk metin zemin/yüzey üzerinde, vurgu üstü yazı vurgu üzerinde
    /// WCAG 4.5:1'in altındaysa uyarı listesine girer.
    /// </summary>
    public IReadOnlyList<OndaContrastIssue> ContrastIssues()
    {
        var list = new List<OndaContrastIssue>();
        void Check(string fg, string bg)
        {
            double r = OndaThemeColor.Contrast(this[fg], this[bg]);
            if (r < OndaThemeColor.MinTextContrast) list.Add(new OndaContrastIssue(fg, bg, r));
        }
        Check("text", "background");
        Check("text", "surface");
        Check("textMuted", "surface");
        Check("onPrimary", "primary");
        return list;
    }

    /// <summary>Onda'nın varsayılan açık paleti.</summary>
    public static OndaThemePalette DefaultLight() => new OndaThemePalette
    {
        Background = 0xF3F5F9, Surface = 0xFFFFFF, SurfaceAlt = 0xF0F2F6, Border = 0xDCE1E8, BorderStrong = 0xB4BCC8,
        Text = 0x111827, TextMuted = 0x6B7280, Primary = 0x2563EB, OnPrimary = 0xFFFFFF,
        Success = 0x16A34A, Warning = 0xD97706, Danger = 0xDC2626, Info = 0x2563EB,
    };

    /// <summary>Onda'nın varsayılan koyu paleti.</summary>
    public static OndaThemePalette DefaultDark() => new OndaThemePalette
    {
        Background = 0x0F1115, Surface = 0x181B21, SurfaceAlt = 0x21252D, Border = 0x2D323C, BorderStrong = 0x4A5160,
        Text = 0xE8EAED, TextMuted = 0x9AA1AC, Primary = 0x3A72ED, OnPrimary = 0xFFFFFF,
        Success = 0x22C55E, Warning = 0xF59E0B, Danger = 0xEF4444, Info = 0x3B82F6,
    };
}

/// <summary>
/// Tema belirteçleri: açık ve koyu palet, köşe yuvarlaklığı, yazı tipi ve yoğunluk. JSON dosyasına yazılıp okunabilir
/// (<see cref="ToJson"/> / <see cref="FromJson"/>); WinForms'ta <c>OndaTheme.Apply(tokens)</c> ile uygulanır.
/// </summary>
public sealed class OndaThemeTokens
{
    /// <summary>Temanın adı (dosyada görünür).</summary>
    public string Name { get; set; } = "Onda";

    /// <summary>Etkin mod koyu mu.</summary>
    public bool IsDark { get; set; }

    /// <summary>Açık palet.</summary>
    public OndaThemePalette Light { get; set; } = OndaThemePalette.DefaultLight();

    /// <summary>Koyu palet.</summary>
    public OndaThemePalette Dark { get; set; } = OndaThemePalette.DefaultDark();

    /// <summary>Köşe yuvarlaklığı, piksel (0–20).</summary>
    public int Radius { get => _radius; set => _radius = Math.Max(0, Math.Min(20, value)); }
    int _radius = 8;

    /// <summary>Yazı tipi ailesi.</summary>
    public string FontFamily { get => _family; set => _family = string.IsNullOrWhiteSpace(value) ? "Segoe UI" : value.Trim(); }
    string _family = "Segoe UI";

    /// <summary>Temel yazı boyutu, punto (6–24).</summary>
    public float FontSize { get => _size; set => _size = Math.Max(6f, Math.Min(24f, value)); }
    float _size = 9.75f;

    /// <summary>Satır / giriş yoğunluğu.</summary>
    public OndaDensity Density { get; set; } = OndaDensity.Normal;

    /// <summary>Etkin moddaki palet.</summary>
    public OndaThemePalette Active => IsDark ? Dark : Light;

    /// <summary>Onda'nın varsayılan teması.</summary>
    public static OndaThemeTokens Default() => new OndaThemeTokens();

    /// <summary>Kopyasını verir.</summary>
    public OndaThemeTokens Clone() => new OndaThemeTokens
    {
        Name = Name, IsDark = IsDark, Light = Light.Clone(), Dark = Dark.Clone(),
        Radius = Radius, FontFamily = FontFamily, FontSize = FontSize, Density = Density,
    };

    /// <summary>Yoğunluğun yükseklik çarpanı: sıkı 0.85, normal 1, ferah 1.15.</summary>
    public static float DensityScale(OndaDensity d) => d == OndaDensity.Compact ? 0.85f : d == OndaDensity.Comfortable ? 1.15f : 1f;

    /// <summary>İki tema aynı mı.</summary>
    public bool SameAs(OndaThemeTokens? o) =>
        o != null && Name == o.Name && IsDark == o.IsDark && Radius == o.Radius && FontFamily == o.FontFamily
        && Math.Abs(FontSize - o.FontSize) < 0.001f && Density == o.Density && Light.SameAs(o.Light) && Dark.SameAs(o.Dark);

    // ---------------- JSON ----------------

    /// <summary>Girintili JSON; renkler "#RRGGBB".</summary>
    public string ToJson()
    {
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append("  \"name\": ").Append(Quote(Name)).Append(",\n");
        sb.Append("  \"mode\": \"").Append(IsDark ? "dark" : "light").Append("\",\n");
        sb.Append("  \"radius\": ").Append(Radius.ToString(CultureInfo.InvariantCulture)).Append(",\n");
        sb.Append("  \"fontFamily\": ").Append(Quote(FontFamily)).Append(",\n");
        sb.Append("  \"fontSize\": ").Append(FontSize.ToString("0.##", CultureInfo.InvariantCulture)).Append(",\n");
        sb.Append("  \"density\": \"").Append(Density.ToString().ToLowerInvariant()).Append("\",\n");
        AppendPalette(sb, "light", Light, true);
        AppendPalette(sb, "dark", Dark, false);
        sb.Append("}\n");
        return sb.ToString();
    }

    static void AppendPalette(StringBuilder sb, string key, OndaThemePalette p, bool comma)
    {
        sb.Append("  \"").Append(key).Append("\": {\n");
        for (int i = 0; i < OndaThemePalette.TokenNames.Count; i++)
        {
            var t = OndaThemePalette.TokenNames[i];
            sb.Append("    \"").Append(t).Append("\": \"").Append(OndaThemeColor.ToHex(p[t])).Append('"');
            sb.Append(i < OndaThemePalette.TokenNames.Count - 1 ? ",\n" : "\n");
        }
        sb.Append(comma ? "  },\n" : "  }\n");
    }

    static string Quote(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (var ch in s)
        {
            switch (ch)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(ch);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }

    /// <summary>
    /// JSON'u okur ve belirteçleri verir; asla özel durum fırlatmaz. Eksik ya da geçersiz değerler varsayılanda kalır,
    /// bilinmeyen anahtarlar yok sayılır. Hiç okunamıyorsa (sözdizimi bozuk) varsayılan tema döner.
    /// </summary>
    public static OndaThemeTokens FromJson(string? json) => TryFromJson(json, out var t) ? t : Default();

    /// <summary>
    /// <see cref="FromJson"/> gibi okur ama sözdizimi bozuksa (ya da kök bir nesne değilse) false döner.
    /// Yorum satırları, sondaki virgül ve tek tırnak kabul edilir.
    /// </summary>
    public static bool TryFromJson(string? json, out OndaThemeTokens tokens)
    {
        tokens = Default();
        if (string.IsNullOrWhiteSpace(json)) return false;
        var root = MiniJson.Parse(json!) as Dictionary<string, object?>;
        if (root == null) return false;

        if (Str(root, "name") is string n && n.Trim().Length > 0) tokens.Name = n.Trim();
        if (Str(root, "mode") is string m) tokens.IsDark = string.Equals(m.Trim(), "dark", StringComparison.OrdinalIgnoreCase);
        if (Num(root, "radius") is double r) tokens.Radius = (int)Math.Round(r);
        if (Str(root, "fontFamily") is string ff) tokens.FontFamily = ff;
        if (Num(root, "fontSize") is double fs) tokens.FontSize = (float)fs;
        if (Str(root, "density") is string d)
        {
            var dn = d.Trim().ToLowerInvariant();
            tokens.Density = dn == "compact" ? OndaDensity.Compact : dn == "comfortable" ? OndaDensity.Comfortable : OndaDensity.Normal;
        }
        ReadPalette(Get(root, "light") as Dictionary<string, object?>, tokens.Light);
        ReadPalette(Get(root, "dark") as Dictionary<string, object?>, tokens.Dark);
        return true;
    }

    static void ReadPalette(Dictionary<string, object?>? src, OndaThemePalette target)
    {
        if (src == null) return;
        foreach (var kv in src)
        {
            if (!OndaThemePalette.IsToken(kv.Key)) continue;
            if (kv.Value is string s && OndaThemeColor.TryParse(s, out var rgb)) target[kv.Key] = rgb;
        }
    }

    static object? Get(Dictionary<string, object?> d, string key)
    {
        foreach (var kv in d) if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
        return null;
    }

    static string? Str(Dictionary<string, object?> d, string key) => Get(d, key) as string;

    static double? Num(Dictionary<string, object?> d, string key)
    {
        var v = Get(d, key);
        if (v is double x) return x;
        if (v is string s && double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var y)) return y;
        return null;
    }
}

/// <summary>Küçük, toleranslı JSON okuyucu (nesne, dizi, metin, sayı, true/false/null; yorum ve sondaki virgül serbest).</summary>
internal static class MiniJson
{
    /// <summary>Değeri ağaca çevirir: nesne = Dictionary, dizi = List, sayı = double, metin = string, mantıksal = bool, null = null. Hata varsa null.</summary>
    public static object? Parse(string text)
    {
        try
        {
            var p = new Reader(text);
            p.SkipWs();
            var v = p.Value(0);
            p.SkipWs();
            return v;
        }
        catch (FormatException) { return null; }
    }

    sealed class Reader
    {
        readonly string _s;
        int _i;
        public Reader(string s) { _s = s.Length > 0 && s[0] == '﻿' ? s.Substring(1) : s; }

        FormatException Err() => new FormatException("JSON hatası, konum " + _i);

        public void SkipWs()
        {
            while (_i < _s.Length)
            {
                char c = _s[_i];
                if (char.IsWhiteSpace(c)) _i++;
                else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '/') { while (_i < _s.Length && _s[_i] != '\n') _i++; }
                else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '*')
                {
                    int e = _s.IndexOf("*/", _i + 2, StringComparison.Ordinal);
                    _i = e < 0 ? _s.Length : e + 2;
                }
                else break;
            }
        }

        public object? Value(int depth)
        {
            if (depth > 32 || _i >= _s.Length) throw Err();
            char c = _s[_i];
            if (c == '{') return Obj(depth);
            if (c == '[') return Arr(depth);
            if (c == '"' || c == '\'') return Str();
            if (c == '-' || c == '+' || c == '.' || char.IsDigit(c)) return Num();
            if (Word("true")) return true;
            if (Word("false")) return false;
            if (Word("null")) return null;
            throw Err();
        }

        bool Word(string w)
        {
            if (string.CompareOrdinal(_s, _i, w, 0, w.Length) != 0) return false;
            _i += w.Length;
            return true;
        }

        object Obj(int depth)
        {
            var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            _i++;
            while (true)
            {
                SkipWs();
                if (_i >= _s.Length) throw Err();
                if (_s[_i] == '}') { _i++; return d; }
                if (_s[_i] == ',') { _i++; continue; }
                if (_s[_i] != '"' && _s[_i] != '\'') throw Err();
                var key = Str();
                SkipWs();
                if (_i >= _s.Length || _s[_i] != ':') throw Err();
                _i++;
                SkipWs();
                d[key] = Value(depth + 1);
            }
        }

        object Arr(int depth)
        {
            var l = new List<object?>();
            _i++;
            while (true)
            {
                SkipWs();
                if (_i >= _s.Length) throw Err();
                if (_s[_i] == ']') { _i++; return l; }
                if (_s[_i] == ',') { _i++; continue; }
                l.Add(Value(depth + 1));
            }
        }

        string Str()
        {
            char q = _s[_i++];
            var sb = new StringBuilder();
            while (true)
            {
                if (_i >= _s.Length) throw Err();
                char c = _s[_i++];
                if (c == q) return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (_i >= _s.Length) throw Err();
                char e = _s[_i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (_i + 4 > _s.Length || !int.TryParse(_s.Substring(_i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var cp)) throw Err();
                        sb.Append((char)cp);
                        _i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
        }

        object Num()
        {
            int st = _i;
            while (_i < _s.Length && (char.IsDigit(_s[_i]) || "+-.eE".IndexOf(_s[_i]) >= 0)) _i++;
            if (!double.TryParse(_s.Substring(st, _i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) throw Err();
            return v;
        }
    }
}
