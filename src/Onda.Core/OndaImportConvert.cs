using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Onda;

/// <summary>
/// İçe aktarma için değer çevirileri: Türkçe ("1.234,56") ve İngilizce ("1,234.56") sayı yazımı, tarih biçimleri,
/// evet/hayır sözcükleri, sayı/tarih/GUID/enum hedefleri. Arayüzden bağımsızdır.
/// </summary>
public static class OndaImportConvert
{
    static readonly HashSet<string> TrueWords = new(StringComparer.Ordinal) { "evet", "e", "dogru", "true", "yes", "y", "t", "1", "x", "var", "on" };
    static readonly HashSet<string> FalseWords = new(StringComparer.Ordinal) { "hayir", "h", "yanlis", "false", "no", "n", "f", "0", "yok", "off" };

    static readonly string[] DayFirst =
    {
        "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "dd.MM.yyyy HH:mm:ss", "d.M.yyyy H:mm:ss",
        "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm", "dd/MM/yyyy HH:mm:ss", "d/M/yyyy H:mm:ss",
        "dd-MM-yyyy", "d-M-yyyy", "dd-MM-yyyy HH:mm", "dd-MM-yyyy HH:mm:ss", "dd.MM.yy", "d.M.yy",
    };

    static readonly string[] Iso =
    {
        "yyyy-MM-dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFF",
        "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFK", "yyyy/MM/dd", "yyyy.MM.dd", "yyyyMMdd",
    };

    static readonly CultureInfo Tr = OndaFormat.Tr;

    /// <summary>Boş hücre mi (null ya da boşluktan ibaret metin)?</summary>
    public static bool IsEmpty(object? value) => value == null || (value is string s && s.Trim().Length == 0);

    /// <summary>
    /// Değeri hedef türe çevirir. Başarısızsa false. Boş değer için başarılı ve sonuç null (yok sayma kararı çağırana ait).
    /// Desteklenen hedefler: metin, sayısal türler, bool, DateTime(Offset), TimeSpan, Guid, enum ve bunların Nullable'ları.
    /// </summary>
    public static bool TryConvert(object? value, Type target, CultureInfo? culture, out object? result)
    {
        culture ??= Tr;
        result = null;
        var t = Nullable.GetUnderlyingType(target) ?? target;
        if (IsEmpty(value)) return true;

        if (t == typeof(string)) { result = OndaTable.CellText(value).Trim(); return true; }
        if (t == typeof(object)) { result = value; return true; }

        if (t == typeof(bool)) { if (TryParseBool(value, out bool b)) { result = b; return true; } return false; }

        if (t == typeof(DateTime))
        {
            if (TryDate(value, culture, out var d)) { result = d; return true; }
            return false;
        }
        if (t == typeof(DateTimeOffset))
        {
            if (TryDate(value, culture, out var d)) { result = new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), TimeZoneInfo.Local.GetUtcOffset(d)); return true; }
            return false;
        }
        if (t == typeof(TimeSpan))
        {
            if (value is DateTime dt) { result = dt.TimeOfDay; return true; }
            if (value is double days) { result = TimeSpan.FromDays(days); return true; }
            if (TimeSpan.TryParse(OndaTable.CellText(value).Trim(), CultureInfo.InvariantCulture, out var ts)) { result = ts; return true; }
            return false;
        }
        if (t == typeof(Guid))
        {
            if (Guid.TryParse(OndaTable.CellText(value).Trim(), out var g)) { result = g; return true; }
            return false;
        }
        if (t == typeof(char))
        {
            var cs = OndaTable.CellText(value).Trim();
            if (cs.Length == 1) { result = cs[0]; return true; }
            return false;
        }
        if (t.IsEnum) return TryEnum(value, t, out result);

        if (IsNumeric(t)) return TryNumber(value, t, culture, out result);
        return false;
    }

    static bool IsNumeric(Type t) =>
        t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) || t == typeof(sbyte) ||
        t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) ||
        t == typeof(decimal) || t == typeof(double) || t == typeof(float);

    static bool TryNumber(object? value, Type t, CultureInfo culture, out object? result)
    {
        result = null;
        decimal dec;
        double dbl = 0;
        bool haveDouble = false;
        switch (value)
        {
            case double d:
                if (double.IsNaN(d) || double.IsInfinity(d)) return false;
                dbl = d; haveDouble = true;
                if (t == typeof(double)) { result = d; return true; }
                if (t == typeof(float)) { result = (float)d; return true; }
                if (Math.Abs(d) > 7.9e27) return false;
                dec = (decimal)d;
                break;
            case bool b: dec = b ? 1 : 0; break;
            case DateTime dt: dec = (decimal)dt.ToOADate(); break;
            case decimal m: dec = m; break;
            case IConvertible ic when !(value is string):
                try { dec = ic.ToDecimal(CultureInfo.InvariantCulture); } catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException) { return false; }
                break;
            default:
                if (!TryParseDecimal(OndaTable.CellText(value), culture, out dec)) return false;
                break;
        }

        try
        {
            if (t == typeof(decimal)) { result = dec; return true; }
            if (t == typeof(double)) { result = haveDouble ? dbl : (double)dec; return true; }
            if (t == typeof(float)) { result = (float)dec; return true; }
            if (dec != decimal.Truncate(dec)) return false; // tam sayı hedefinde ondalık kabul edilmez
            result = Convert.ChangeType(dec, t, CultureInfo.InvariantCulture);
            return true;
        }
        catch (OverflowException) { return false; }
    }

    static bool TryEnum(object? value, Type t, out object? result)
    {
        result = null;
        if (value is double d && d == Math.Floor(d)) { try { var o = Enum.ToObject(t, (long)d); if (Enum.IsDefined(t, o)) { result = o; return true; } } catch (ArgumentException) { } return false; }
        var text = OndaTable.CellText(value).Trim();
        var folded = OndaText.Fold(text);
        foreach (var name in Enum.GetNames(t))
            if (OndaText.Fold(name) == folded) { result = Enum.Parse(t, name); return true; }
        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n))
        {
            try { var o = Enum.ToObject(t, n); if (Enum.IsDefined(t, o)) { result = o; return true; } } catch (ArgumentException) { }
        }
        return false;
    }

    // ---------------- Bool ----------------

    /// <summary>"evet/hayır/true/false/1/0/yes/no/doğru/yanlış" (büyük/küçük harf ve Türkçe karakter duyarsız) ve sayıları çevirir.</summary>
    public static bool TryParseBool(object? value, out bool result)
    {
        result = false;
        switch (value)
        {
            case bool b: result = b; return true;
            case double d: if (d == 1) { result = true; return true; } if (d == 0) return true; return false;
        }
        var w = OndaText.Fold(OndaTable.CellText(value).Trim());
        if (TrueWords.Contains(w)) { result = true; return true; }
        if (FalseWords.Contains(w)) { result = false; return true; }
        return false;
    }

    // ---------------- Sayı ----------------

    /// <summary>
    /// Yazılı sayıyı çevirir. Türkçe "1.234,56" ve İngilizce "1,234.56" otomatik ayırt edilir; para birimi simgesi, boşluk,
    /// "(5)" ve "5-" negatif yazımları kabul edilir. Tek ayraçlı ve üç haneli belirsiz durumlarda ("1.234") <paramref name="culture"/>
    /// ondalık ayracı belirler (varsayılan tr-TR: nokta binlik).
    /// </summary>
    public static bool TryParseDecimal(string? text, CultureInfo? culture, out decimal result)
    {
        result = 0;
        if (text == null) return false;
        culture ??= Tr;
        var s = text.Trim();
        if (s.Length == 0) return false;

        bool negative = false;
        if (s.Length > 2 && s[0] == '(' && s[s.Length - 1] == ')') { negative = true; s = s.Substring(1, s.Length - 2); }

        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c >= '0' && c <= '9') sb.Append(c);
            else if (c == '.' || c == ',') sb.Append(c);
            else if (c == '-' || c == '−') { if (sb.Length == 0 && !negative) negative = true; else if (i == s.Length - 1 && sb.Length > 0 && !negative) negative = true; else return false; }
            else if (c == '+') { if (sb.Length != 0) return false; }
            else if (c == ' ' || c == ' ' || c == ' ' || c == '\'' || c == '’' || c == '₺' || c == '$' || c == '€' || c == '£') continue;
            else if ((c == 'T' || c == 't') && i + 1 < s.Length && (s[i + 1] == 'L' || s[i + 1] == 'l')) { i++; }
            else return false;
        }
        var t = sb.ToString();
        if (t.Length == 0) return false;

        int dots = 0, commas = 0;
        foreach (var c in t) { if (c == '.') dots++; else if (c == ',') commas++; }

        char dec = '\0', thou = '\0';
        if (dots > 0 && commas > 0)
        {
            dec = t.LastIndexOf('.') > t.LastIndexOf(',') ? '.' : ',';
            thou = dec == '.' ? ',' : '.';
        }
        else if (dots > 0 || commas > 0)
        {
            char sep = dots > 0 ? '.' : ',';
            int n = dots > 0 ? dots : commas;
            if (n > 1) thou = sep;
            else
            {
                int idx = t.IndexOf(sep);
                int after = t.Length - idx - 1;
                string intPart = t.Substring(0, idx);
                bool intIsZero = intPart.Length == 0 || intPart.Trim('0').Length == 0;
                if (after != 3 || intIsZero) dec = sep;
                else
                {
                    string cd = culture.NumberFormat.NumberDecimalSeparator;
                    if (cd.Length == 1 && cd[0] == sep) dec = sep; else thou = sep;
                }
            }
        }

        string whole = t, frac = "";
        if (dec != '\0')
        {
            int di = t.IndexOf(dec);
            if (t.IndexOf(dec, di + 1) >= 0) return false;
            whole = t.Substring(0, di);
            frac = t.Substring(di + 1);
            if (frac.IndexOfAny(new[] { '.', ',' }) >= 0) return false;
        }
        if (thou != '\0')
        {
            var groups = whole.Split(thou);
            if (groups[0].Length < 1 || groups[0].Length > 3) return false;
            for (int i = 1; i < groups.Length; i++) if (groups[i].Length != 3) return false;
            whole = string.Concat(groups);
        }
        if (whole.IndexOfAny(new[] { '.', ',' }) >= 0) return false;
        if (whole.Length == 0 && frac.Length == 0) return false;

        var invariant = (whole.Length == 0 ? "0" : whole) + (frac.Length > 0 ? "." + frac : "");
        if (!decimal.TryParse(invariant, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result)) return false;
        if (negative) result = -result;
        return true;
    }

    // ---------------- Tarih ----------------

    static bool TryDate(object? value, CultureInfo culture, out DateTime result)
    {
        result = default;
        switch (value)
        {
            case DateTime dt: result = dt; return true;
            case double d:
                if (d < 1 || d > 2958465) return false;
                result = DateTime.FromOADate(d); return true;
        }
        return TryParseDate(OndaTable.CellText(value), culture, out result);
    }

    /// <summary>
    /// Yazılı tarihi çevirir: gün-ay-yıl (nokta, bölü, tire), ISO (yyyy-MM-dd[THH:mm:ss]) ve saatli biçimler.
    /// Gün önce biçimler önceliklidir; kültür ay-önce ise (ör. en-US) o kültürün düzeni öne alınır; olmazsa en-US denenir.
    /// </summary>
    public static bool TryParseDate(string? text, CultureInfo? culture, out DateTime result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        culture ??= Tr;
        var s = text!.Trim();
        const DateTimeStyles st = DateTimeStyles.AllowWhiteSpaces;

        bool monthFirst = culture.DateTimeFormat.ShortDatePattern.TrimStart().StartsWith("M", StringComparison.Ordinal);
        if (monthFirst && DateTime.TryParse(s, culture, st, out result)) return true;
        if (DateTime.TryParseExact(s, Iso, CultureInfo.InvariantCulture, st, out result)) return true;
        if (DateTime.TryParseExact(s, DayFirst, CultureInfo.InvariantCulture, st, out result)) return true;
        if (DateTime.TryParse(s, culture, st, out result)) return true;
        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("en-US"), st, out result)) return true;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, st, out result);
    }
}
