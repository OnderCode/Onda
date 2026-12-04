using System;
using System.Globalization;

namespace Onda;

/// <summary>Filtre ifadesinin uygulandığı değer türü: kolonun (özelliğin) türünden belirlenir.</summary>
public enum OndaFilterValueType
{
    /// <summary>Metin: içerir, <c>abc*</c> ile başlar, <c>=abc</c> eşittir.</summary>
    Text,
    /// <summary>Sayı: <c>&gt;1000</c>, <c>&lt;&gt;0</c>, <c>100..500</c>, <c>250</c> (eşittir).</summary>
    Number,
    /// <summary>Tarih: <c>15.03.2026</c>, <c>03.2026</c>, <c>2026</c>, <c>&gt;=01.01.2026</c>, <c>01.01.2026..31.03.2026</c>.</summary>
    Date,
    /// <summary>Mantıksal: evet/hayır, true/false, 1/0.</summary>
    Boolean,
}

/// <summary>Çözülmüş filtre ifadesinin biçimi.</summary>
public enum OndaFilterKind
{
    /// <summary>Boş ifade: her değer uyar.</summary>
    None,
    /// <summary>Metin eşleşmesi (<see cref="OndaFilterTerm.Text"/>, <see cref="OndaFilterTerm.TextMatch"/>).</summary>
    Text,
    /// <summary>Sayı karşılaştırması (<see cref="OndaFilterTerm.Op"/>, <see cref="OndaFilterTerm.Number"/>).</summary>
    Compare,
    /// <summary>Kapalı sayı aralığı; uçlardan biri boş olabilir (<see cref="OndaFilterTerm.Low"/>, <see cref="OndaFilterTerm.High"/>).</summary>
    Range,
    /// <summary>Yarı açık tarih aralığı [<see cref="OndaFilterTerm.From"/>, <see cref="OndaFilterTerm.To"/>); <see cref="OndaFilterTerm.Negate"/> ise dışı.</summary>
    DateRange,
    /// <summary>Mantıksal eşitlik (<see cref="OndaFilterTerm.Boolean"/>).</summary>
    Boolean,
}

/// <summary>Metin filtresinin eşleşme biçimi.</summary>
public enum OndaTextMatch
{
    /// <summary>Metnin herhangi bir yerinde geçer (varsayılan).</summary>
    Contains,
    /// <summary>Metin bununla başlar (ifade <c>*</c> ile biter: <c>ist*</c>).</summary>
    StartsWith,
    /// <summary>Metin tam olarak budur (ifade <c>=</c> ile başlar: <c>=Ankara</c>).</summary>
    Equals,
}

/// <summary>
/// Grid filtre satırı ifadesinin türe göre çözülmüş hâli. Sunucu modunda hem bellekteki sağlayıcı
/// (<see cref="Matches"/>) hem de <see cref="OndaQueryableDataProvider{T}"/> (ifade ağacı) aynı çözümlemeyi kullanır;
/// böylece aynı ifade iki yerde aynı satırları getirir.
/// </summary>
/// <example>
/// <code>
/// var t = OndaFilterTerm.Parse("100..500", OndaFilterValueType.Number);   // Range: 100 ≤ x ≤ 500
/// var d = OndaFilterTerm.Parse("&gt;=01.03.2026", OndaFilterValueType.Date);  // DateRange: From = 01.03.2026
/// bool ok = t.Matches(250m);
/// </code>
/// </example>
public sealed class OndaFilterTerm
{
    OndaFilterTerm(OndaFilterKind kind, OndaFilterValueType type) { Kind = kind; ValueType = type; }

    /// <summary>İfadenin biçimi.</summary>
    public OndaFilterKind Kind { get; private set; }

    /// <summary>Çözümlemenin yapıldığı değer türü.</summary>
    public OndaFilterValueType ValueType { get; }

    /// <summary>Metin filtresinde aranan metin (katlanmamış, kırpılmış).</summary>
    public string Text { get; private set; } = "";

    /// <summary>Metin filtresinin eşleşme biçimi.</summary>
    public OndaTextMatch TextMatch { get; private set; }

    /// <summary>Sayı karşılaştırmasının işleci.</summary>
    public OndaCompare Op { get; private set; }

    /// <summary>Sayı karşılaştırmasının değeri.</summary>
    public double Number { get; private set; }

    /// <summary>Sayı aralığının alt ucu (dahil); null ise alt sınır yok.</summary>
    public double? Low { get; private set; }

    /// <summary>Sayı aralığının üst ucu (dahil); null ise üst sınır yok.</summary>
    public double? High { get; private set; }

    /// <summary>Tarih aralığının başı (dahil); null ise alt sınır yok.</summary>
    public DateTime? From { get; private set; }

    /// <summary>Tarih aralığının sonu (hariç); null ise üst sınır yok.</summary>
    public DateTime? To { get; private set; }

    /// <summary>Tarih aralığı tersine çevrilmiş mi (<c>&lt;&gt;15.03.2026</c>: o gün dışındaki tarihler).</summary>
    public bool Negate { get; private set; }

    /// <summary>Mantıksal filtrenin aradığı değer.</summary>
    public bool Boolean { get; private set; }

    /// <summary>Özellik türünden filtre değer türünü bulur (sayı, tarih, mantıksal; geri kalanı metin).</summary>
    public static OndaFilterValueType ValueTypeOf(Type? type)
    {
        if (type == null) return OndaFilterValueType.Text;
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(bool)) return OndaFilterValueType.Boolean;
        if (t == typeof(DateTime) || t == typeof(DateTimeOffset)) return OndaFilterValueType.Date;
        if (t.IsEnum) return OndaFilterValueType.Text;
        switch (Type.GetTypeCode(t))
        {
            case TypeCode.Byte: case TypeCode.SByte: case TypeCode.Int16: case TypeCode.UInt16: case TypeCode.Int32: case TypeCode.UInt32:
            case TypeCode.Int64: case TypeCode.UInt64: case TypeCode.Single: case TypeCode.Double: case TypeCode.Decimal:
                return OndaFilterValueType.Number;
            default:
                return OndaFilterValueType.Text;
        }
    }

    /// <summary>
    /// İfadeyi verilen türe göre çözer. Türe uymayan ifade (sayı kolonunda "abc") metin filtresine düşer.
    /// Sayılar ve tarihler <paramref name="culture"/> biçimiyle okunur (varsayılan: o anki kültür; tr-TR'de 1.250,50).
    /// </summary>
    public static OndaFilterTerm Parse(string? expression, OndaFilterValueType type, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        string e = (expression ?? "").Trim();
        if (e.Length == 0) return new OndaFilterTerm(OndaFilterKind.None, type);
        switch (type)
        {
            case OndaFilterValueType.Number:
                if (TryParseNumberTerm(e, culture, out var n)) return n;
                break;
            case OndaFilterValueType.Date:
                if (TryParseDateTerm(e, culture, out var d)) return d;
                break;
            case OndaFilterValueType.Boolean:
                if (TryParseBool(e, out bool b)) return new OndaFilterTerm(OndaFilterKind.Boolean, type) { Boolean = b };
                break;
        }
        return TextTerm(e, type);
    }

    static OndaFilterTerm TextTerm(string e, OndaFilterValueType type)
    {
        var t = new OndaFilterTerm(OndaFilterKind.Text, type) { TextMatch = OndaTextMatch.Contains, Text = e };
        if (e.Length > 1 && e[0] == '=') { t.TextMatch = OndaTextMatch.Equals; t.Text = e.Substring(1).Trim(); }
        else if (e.Length > 1 && e[e.Length - 1] == '*') { t.TextMatch = OndaTextMatch.StartsWith; t.Text = e.Substring(0, e.Length - 1).Trim(); }
        if (t.Text.Length == 0) t.Kind = OndaFilterKind.None;
        return t;
    }

    // ---------------- Sayı ----------------

    static bool TryParseNumberTerm(string e, CultureInfo culture, out OndaFilterTerm term)
    {
        term = null!;
        int dots = e.IndexOf("..", StringComparison.Ordinal);
        if (dots >= 0)
        {
            string a = e.Substring(0, dots).Trim(), b = e.Substring(dots + 2).Trim();
            double? lo = null, hi = null;
            if (a.Length > 0) { if (!TryNumber(a, culture, out var x)) return false; lo = x; }
            if (b.Length > 0) { if (!TryNumber(b, culture, out var y)) return false; hi = y; }
            if (lo == null && hi == null) return false;
            if (lo != null && hi != null && lo > hi) { var s = lo; lo = hi; hi = s; }
            term = new OndaFilterTerm(OndaFilterKind.Range, OndaFilterValueType.Number) { Low = lo, High = hi };
            return true;
        }
        if (OndaFilter.TryParseNumber(e, culture, out var nf))
        {
            term = new OndaFilterTerm(OndaFilterKind.Compare, OndaFilterValueType.Number) { Op = nf.Op, Number = nf.Value };
            return true;
        }
        if (TryNumber(e, culture, out var eq))
        {
            term = new OndaFilterTerm(OndaFilterKind.Compare, OndaFilterValueType.Number) { Op = OndaCompare.Equal, Number = eq };
            return true;
        }
        return false;
    }

    static bool TryNumber(string s, CultureInfo culture, out double value)
    {
        value = 0;
        foreach (char ch in s) if (!(char.IsDigit(ch) || ch == '.' || ch == ',' || ch == '-' || ch == ' ')) return false;
        return double.TryParse(s.Replace(" ", ""), NumberStyles.Number, culture, out value);
    }

    // ---------------- Tarih ----------------

    static bool TryParseDateTerm(string e, CultureInfo culture, out OndaFilterTerm term)
    {
        term = null!;
        var t = new OndaFilterTerm(OndaFilterKind.DateRange, OndaFilterValueType.Date);
        int dots = e.IndexOf("..", StringComparison.Ordinal);
        if (dots >= 0)
        {
            string a = e.Substring(0, dots).Trim(), b = e.Substring(dots + 2).Trim();
            if (a.Length == 0 && b.Length == 0) return false;
            if (a.Length > 0) { if (!TryPeriod(a, culture, out var s, out _)) return false; t.From = s; }
            if (b.Length > 0) { if (!TryPeriod(b, culture, out _, out var end)) return false; t.To = end; }
            if (t.From != null && t.To != null && t.From >= t.To)
            {
                // ters yazılmış aralık: 31.03..01.03
                if (!TryPeriod(b, culture, out var s2, out _) || !TryPeriod(a, culture, out _, out var e2)) return false;
                t.From = s2; t.To = e2;
            }
            term = t;
            return true;
        }

        string op = "";
        foreach (var o in new[] { ">=", "<=", "<>", ">", "<", "=" })
            if (e.StartsWith(o, StringComparison.Ordinal)) { op = o; break; }
        string rest = e.Substring(op.Length).Trim();
        if (!TryPeriod(rest, culture, out var start, out var stop)) return false;
        switch (op)
        {
            case ">": t.From = stop; break;           // o dönemden sonra
            case ">=": t.From = start; break;
            case "<": t.To = start; break;            // o dönemden önce
            case "<=": t.To = stop; break;
            case "<>": t.From = start; t.To = stop; t.Negate = true; break;
            default: t.From = start; t.To = stop; break; // gün / ay / yıl
        }
        term = t;
        return true;
    }

    static readonly string[] DayFormats = { "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd.MM.yy", "d.M.yy" };
    static readonly string[] MinuteFormats = { "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm" };
    static readonly string[] MonthFormats = { "MM.yyyy", "M.yyyy", "MM/yyyy", "M/yyyy", "yyyy-MM" };

    /// <summary>Tarih metninin kapsadığı dönem: gün, dakika, ay ya da yıl. [start, end).</summary>
    internal static bool TryPeriod(string s, CultureInfo culture, out DateTime start, out DateTime end)
    {
        start = end = default;
        s = s.Trim();
        if (s.Length == 0) return false;
        const DateTimeStyles st = DateTimeStyles.AllowWhiteSpaces;
        if (s.Length == 4 && int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year >= 1 && year <= 9998)
        {
            start = new DateTime(year, 1, 1); end = start.AddYears(1); return true;
        }
        if (DateTime.TryParseExact(s, MinuteFormats, CultureInfo.InvariantCulture, st, out var m)) { start = m; end = m.AddMinutes(1); return true; }
        if (DateTime.TryParseExact(s, DayFormats, CultureInfo.InvariantCulture, st, out var d)) { start = d.Date; end = start.AddDays(1); return true; }
        if (DateTime.TryParseExact(s, MonthFormats, CultureInfo.InvariantCulture, st, out var mo)) { start = new DateTime(mo.Year, mo.Month, 1); end = start.AddMonths(1); return true; }
        // kültürün kendi kısa tarih biçimi (ör. en-US 3/15/2026); en az bir ayırıcı ve rakam içermeli
        if (s.IndexOfAny(new[] { '.', '/', '-' }) > 0 && DateTime.TryParse(s, culture, st, out var c))
        {
            if (c.TimeOfDay == TimeSpan.Zero) { start = c; end = c.AddDays(1); } else { start = c; end = c.AddMinutes(1); }
            return true;
        }
        return false;
    }

    // ---------------- Mantıksal ----------------

    static bool TryParseBool(string e, out bool value)
    {
        switch (OndaText.Fold(e))
        {
            case "evet": case "e": case "true": case "1": case "x": case "yes": case "var": case "acik": value = true; return true;
            case "hayir": case "h": case "false": case "0": case "no": case "yok": case "kapali": value = false; return true;
            default: value = false; return false;
        }
    }

    // ---------------- Bellekte değerlendirme ----------------

    /// <summary>
    /// Değer bu filtreye uyuyor mu (bellekteki sağlayıcı ve testler için). Metin eşleşmesi Türkçe harf duyarsızdır
    /// (<see cref="OndaText.Fold"/>); boş değer, boş olmayan hiçbir filtreye uymaz.
    /// </summary>
    public bool Matches(object? value, CultureInfo? culture = null)
    {
        if (Kind == OndaFilterKind.None) return true;
        if (value is null || value is DBNull) return false;
        switch (Kind)
        {
            case OndaFilterKind.Compare:
                return new OndaNumberFilter(Op, Number).Matches(OndaValues.ToNumber(value));
            case OndaFilterKind.Range:
            {
                var n = OndaValues.ToNumber(value);
                if (n == null) return false;
                return (Low == null || n.Value >= Low.Value - 1e-9) && (High == null || n.Value <= High.Value + 1e-9);
            }
            case OndaFilterKind.DateRange:
            {
                DateTime? d = value is DateTime dt ? dt : value is DateTimeOffset dto ? dto.DateTime : (DateTime?)null;
                if (d == null) return false;
                bool inside = (From == null || d.Value >= From.Value) && (To == null || d.Value < To.Value);
                return inside != Negate;
            }
            case OndaFilterKind.Boolean:
                return value is bool b && b == Boolean;
            default:
                return MatchesText(DisplayText(value, culture ?? CultureInfo.CurrentCulture));
        }
    }

    /// <summary>Metin filtresini katlanmış karşılaştırmayla uygular.</summary>
    internal bool MatchesText(string? text)
    {
        string f = OndaText.Fold(text), w = OndaText.Fold(Text);
        switch (TextMatch)
        {
            case OndaTextMatch.StartsWith: return f.StartsWith(w, StringComparison.Ordinal);
            case OndaTextMatch.Equals: return string.Equals(f, w, StringComparison.Ordinal);
            default: return f.IndexOf(w, StringComparison.Ordinal) >= 0;
        }
    }

    /// <summary>Değerin metin araması ve metin filtresi için kullanılan görünümü (tarih dd.MM.yyyy).</summary>
    internal static string DisplayText(object? value, CultureInfo culture)
    {
        switch (value)
        {
            case null: case DBNull _: return "";
            case string s: return s;
            case DateTime d: return d.TimeOfDay == TimeSpan.Zero ? d.ToString("dd.MM.yyyy", culture) : d.ToString("dd.MM.yyyy HH:mm", culture);
            case IFormattable f: return f.ToString(null, culture);
            default: return value.ToString() ?? "";
        }
    }

    /// <summary>Hata ayıklama için okunur özet.</summary>
    public override string ToString()
    {
        var inv = CultureInfo.InvariantCulture;
        switch (Kind)
        {
            case OndaFilterKind.Compare: return new OndaNumberFilter(Op, Number).ToString();
            case OndaFilterKind.Range: return (Low?.ToString(inv) ?? "") + ".." + (High?.ToString(inv) ?? "");
            case OndaFilterKind.DateRange: return (Negate ? "not " : "") + "[" + (From?.ToString("s", inv) ?? "") + ", " + (To?.ToString("s", inv) ?? "") + ")";
            case OndaFilterKind.Boolean: return Boolean ? "true" : "false";
            case OndaFilterKind.Text: return TextMatch + ":" + Text;
            default: return "";
        }
    }
}
