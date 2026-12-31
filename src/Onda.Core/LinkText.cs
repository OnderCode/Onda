using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Onda;

/// <summary>
/// Kayıt bağlantısının metni: <c>stoktakip://Siparis/1042?field=Vade</c>. Metin dışarıdan gelir; burada yalnız çözülür, hiçbir şey çalıştırılmaz.
/// </summary>
internal sealed class LinkText
{
    /// <summary>Bir metinde bakılan en çok karakter ve bir bağlantının en uzun hâli.</summary>
    public const int MaxScan = 64 * 1024, MaxLength = 2000;
    const int MaxPart = 200;

    public LinkText(string type, string key, string? field = null, string? name = null, string? column = null, string? scope = null)
    {
        Type = type; Key = key; Field = field; Name = name; Column = column; Scope = scope;
    }

    /// <summary>Kaydın tür adı (kod adı; dile göre değişmez).</summary>
    public string Type { get; }
    public string Key { get; }
    /// <summary>Alanın başlığı.</summary>
    public string? Field { get; }
    /// <summary>Alanın koddaki adı; iki tarafın dili farklıysa başlık yerine bununla bulunur.</summary>
    public string? Name { get; }
    /// <summary>Tablo kolonunun alanı.</summary>
    public string? Column { get; }
    /// <summary>Firma, şube, yıl: başka yerdeki aynı numara karışmasın.</summary>
    public string? Scope { get; }

    /// <summary>Şema harfle başlar; harf, rakam, + - . içerir.</summary>
    public static bool ValidScheme(string? s) =>
        s is { Length: > 1 and <= 40 } && IsLower(s[0]) && s.All(c => IsLower(c) || c is >= '0' and <= '9' or '+' or '-' or '.');

    static bool IsLower(char c) => c is >= 'a' and <= 'z';

    public string ToString(string scheme)
    {
        var sb = new StringBuilder(scheme).Append("://");
        Escape(sb, Type); sb.Append('/'); Escape(sb, Key);
        char sep = '?';
        void Part(string name, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            sb.Append(sep).Append(name).Append('=');
            Escape(sb, value!);
            sep = '&';
        }
        Part("field", Field); Part("name", Name); Part("column", Column); Part("scope", Scope);
        return sb.ToString();
    }

    // Harfler (Türkçe dahil) okunur kalır; ötekiler, mesajlaşma programlarının bağlantıyı kestiği ya da biçim saydığı işaretler, kaçışlanır.
    static void Escape(StringBuilder sb, string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (char.IsLetterOrDigit(c) || c is '-' or '_') { sb.Append(c); continue; }
            string one = char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]) ? s.Substring(i++, 2) : c.ToString();
            foreach (byte b in Encoding.UTF8.GetBytes(one)) sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Metnin içindeki ilk geçerli bağlantı; yoksa null. Çevresindeki sohbet yazısı önemsenmez.</summary>
    public static LinkText? Find(string? text, string scheme)
    {
        if (text == null) return null;
        string head = scheme + "://";
        int end = Math.Min(text.Length, MaxScan);
        for (int i = 0; (i = text.IndexOf(head, i, end - i, StringComparison.OrdinalIgnoreCase)) >= 0; i += head.Length)
        {
            if (i > 0 && char.IsLetterOrDigit(text[i - 1])) continue;
            int from = i + head.Length, to = from;
            while (to < end && !char.IsWhiteSpace(text[to]) && text[to] is not ('"' or '<' or '>')) to++;
            if (to - i > MaxLength) continue;
            if (Read(text.Substring(from, to - from).TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}', '\'', '*', '~', '”', '’', '…')) is { } link) return link;
        }
        return null;
    }

    static LinkText? Read(string s)
    {
        int q = s.IndexOf('?');
        string path = q < 0 ? s : s.Substring(0, q);
        int slash = path.IndexOf('/');
        if (slash <= 0 || path.IndexOf('/', slash + 1) >= 0) return null;
        string type = Decode(path.Substring(0, slash)), key = Decode(path.Substring(slash + 1));
        if (type.Length == 0 || key.Length is 0 or > MaxPart || key.Any(char.IsControl)) return null;
        string? field = null, name = null, column = null, scope = null;
        if (q >= 0)
            foreach (var part in s.Substring(q + 1).Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string value = Decode(part.Substring(eq + 1));
                if (value.Length is 0 or > MaxPart) continue;
                switch (part.Substring(0, eq))
                {
                    case "field": field ??= value; break;
                    case "name": name ??= value; break;
                    case "column": column ??= value; break;
                    case "scope": scope ??= value; break;
                }
            }
        return new LinkText(type, key, field, name, column, scope);
    }

    static string Decode(string s) => Uri.UnescapeDataString(s);

    /// <summary>
    /// Dışarıdan gelen metnin ekranda gösterilecek hâli: satır sonu ve yazının yönünü değiştiren görünmez işaretler atılır, uzunu kısalır.
    /// </summary>
    public static string Display(string? s, int max = 60)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (char c in s!)
            if (char.GetUnicodeCategory(c) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)) sb.Append(c);
        string t = sb.ToString().Trim();
        return t.Length > max ? t.Substring(0, max - 1) + "…" : t;
    }

    // ---------------- Anahtar ----------------

    /// <summary>Anahtarın bağlantıdaki yazılışı; bağlantıya konamayan türse ya da kayıt henüz anahtar almamışsa null.</summary>
    public static string? KeyText(object? key) => key switch
    {
        string s => s.Trim().Length == 0 || s.Length > MaxPart || s.Any(char.IsControl) ? null : s,
        Guid g => g == Guid.Empty ? null : g.ToString("D"),
        int or long or short or byte or uint or ulong or ushort or sbyte or decimal =>
            Convert.ToDecimal(key, CultureInfo.InvariantCulture) == 0 ? null : Convert.ToString(key, CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>Metni anahtar türüne çevirir (kültürden bağımsız).</summary>
    public static bool TryKey(string text, System.Type type, out object? key)
    {
        key = null;
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string)) { key = text; return true; }
        if (type == typeof(Guid))
        {
            if (!Guid.TryParseExact(text, "D", out var g)) return false;
            key = g;
            return true;
        }
        if (type != typeof(int) && type != typeof(long) && type != typeof(short) && type != typeof(byte) && type != typeof(uint) && type != typeof(ulong)
            && type != typeof(ushort) && type != typeof(sbyte) && type != typeof(decimal)) return false;
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d)) return false;
        if (type != typeof(decimal) && d != decimal.Truncate(d)) return false;
        try { key = Convert.ChangeType(d, type, CultureInfo.InvariantCulture); return true; }
        catch (OverflowException) { return false; }
    }
}
