using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Onda;

/// <summary>
/// Grid'in arayüzden bağımsız veri motoru: kolon filtreleri (<c>&gt;1000</c>, <c>ist</c>), çok kelimeli Türkçe arama,
/// kararlı sıralama ve toplamlar. WinForms ve Blazor grid'i aynı motoru kullanır; böylece aynı veride aynı satırları gösterir.
/// </summary>
/// <typeparam name="TItem">Satır türü.</typeparam>
/// <typeparam name="TColumn">Kolon türü (arayüzün kendi kolon sınıfı). Değer ve metin, kurucudaki fonksiyonlarla okunur.</typeparam>
/// <example>
/// <code>
/// var view = new OndaDataView&lt;Urun, string&gt;((u, c) => c == "Fiyat" ? u.Fiyat : u.Ad, (u, c) => ...);
/// view.SetFilter("Fiyat", "&gt;100", numeric: true);
/// view.SearchText = "kalem mavi";
/// view.Sort("Fiyat", descending: true);
/// var rows = view.Refresh();
/// </code>
/// </example>
public sealed class OndaDataView<TItem, TColumn> where TColumn : class
{
    readonly Func<TItem, TColumn, object?> _value;
    readonly Func<TItem, TColumn, string> _text;
    readonly List<Filter> _filters = new List<Filter>();
    List<TItem> _source = new List<TItem>();
    List<TItem> _items = new List<TItem>();
    string[] _words = new string[0];
    string _search = "";

    /// <param name="value">Hücrenin ham değeri (sıralama, sayısal filtre ve toplam için).</param>
    /// <param name="text">Hücrenin ekranda görünen metni (arama ve metin filtresi için).</param>
    public OndaDataView(Func<TItem, TColumn, object?> value, Func<TItem, TColumn, string> text)
    {
        _value = value ?? throw new ArgumentNullException(nameof(value));
        _text = text ?? throw new ArgumentNullException(nameof(text));
    }

    /// <summary>Sayısal filtrelerin ve metin sıralamasının kültürü (varsayılan: o anki kültür).</summary>
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    /// <summary>Bütün kayıtlar (filtresiz).</summary>
    public IReadOnlyList<TItem> Source => _source;

    /// <summary>Son <see cref="Refresh"/> sonucu: filtrelenmiş ve sıralanmış satırlar.</summary>
    public IReadOnlyList<TItem> Items => _items;

    /// <summary>Kayıtları değiştirir. Sonucu görmek için <see cref="Refresh"/> çağırın.</summary>
    public void SetSource(IEnumerable<TItem>? items) => _source = items?.ToList() ?? new List<TItem>();

    // ---------------- Filtre ----------------

    /// <summary>
    /// Kolon filtresi koyar (boş ifade filtreyi kaldırır). Sayısal kolonda <c>&gt;1000</c>, <c>&lt;&gt;0</c>, <c>=12,5</c>
    /// karşılaştırma olarak, diğer her şey Türkçe duyarsız "içerir" araması olarak uygulanır. İfade burada bir kez çözülür.
    /// </summary>
    public void SetFilter(TColumn column, string? expression, bool numeric = false)
    {
        if (column == null) throw new ArgumentNullException(nameof(column));
        _filters.RemoveAll(f => ReferenceEquals(f.Column, column));
        string e = (expression ?? "").Trim();
        if (e.Length == 0) return;
        OndaNumberFilter? num = numeric && OndaFilter.TryParseNumber(e, Culture, out var nf) ? nf : (OndaNumberFilter?)null;
        _filters.Add(new Filter(column, num, OndaText.Fold(e)));
    }

    /// <summary>Bütün kolon filtrelerini kaldırır (arama kalır).</summary>
    public void ClearFilters() => _filters.Clear();

    /// <summary>Filtresi olan kolon sayısı.</summary>
    public int FilterCount => _filters.Count;

    // ---------------- Arama ----------------

    /// <summary>Arama metni. Her kelime, <see cref="SearchColumns"/> kolonlarından en az birinde geçmelidir.</summary>
    public string SearchText
    {
        get => _search;
        set { _search = value ?? ""; _words = OndaText.Words(_search); }
    }

    /// <summary>Aramanın katlanmış kelimeleri (vurgulama için <see cref="OndaText.Highlights"/>'a verilir).</summary>
    public IReadOnlyList<string> SearchWords => _words;

    /// <summary>Aramanın baktığı kolonlar.</summary>
    public IReadOnlyList<TColumn> SearchColumns { get; set; } = new TColumn[0];

    // ---------------- Sıralama ----------------

    /// <summary>Etkin sıralama kolonu; null ise kaynak sırası.</summary>
    public TColumn? SortColumn { get; private set; }
    /// <summary>Sıralama azalan mı; kolon yoksa her zaman false.</summary>
    public bool SortDescending { get; private set; }

    /// <summary>Kolona göre sıralar (null: kaynak sırasına döner). Eşit değerler kaynak sırasını korur.</summary>
    public void Sort(TColumn? column, bool descending = false)
    {
        SortColumn = column;
        SortDescending = column != null && descending;
    }

    // ---------------- Sonuç ----------------

    /// <summary>Filtre, arama ve sıralamayı uygular; sonucu <see cref="Items"/> içine yazar ve döner.</summary>
    public IReadOnlyList<TItem> Refresh()
    {
        var filters = _filters.ToArray();
        var words = _words;
        var cols = SearchColumns.ToArray();
        var result = new List<TItem>(_source.Count);
        foreach (var it in _source)
        {
            if (filters.Length > 0 && !filters.All(f => Matches(f, it))) continue;
            if (words.Length > 0 && !OndaText.MatchesAll(words, cols.Select(c => _text(it, c)))) continue;
            result.Add(it);
        }

        if (SortColumn is TColumn sc)
        {
            var culture = Culture;
            bool desc = SortDescending;
            var keyed = result.Select((it, i) => new KeyValuePair<int, object?>(i, _value(it, sc))).ToList();
            keyed.Sort((a, b) =>
            {
                int r = OndaValues.Compare(a.Value, b.Value, culture);
                if (desc) r = -r;
                return r != 0 ? r : a.Key.CompareTo(b.Key);
            });
            result = keyed.Select(k => result[k.Key]).ToList();
        }
        _items = result;
        return _items;
    }

    /// <summary>Görünen satırlarda kolonun toplamı (sayı olmayan ve boş değerler 0 sayılır).</summary>
    public double Sum(TColumn column) => _items.Sum(it => OndaValues.ToNumber(_value(it, column)) ?? 0);

    /// <summary>Para gibi kuruş hassasiyeti gereken toplamlar için <see cref="Sum"/>'ın decimal hali.</summary>
    public decimal SumDecimal(TColumn column) => _items.Sum(it => OndaValues.ToDecimal(_value(it, column)) ?? 0m);

    bool Matches(Filter f, TItem item) =>
        f.Number is OndaNumberFilter n ? n.Matches(OndaValues.ToNumber(_value(item, f.Column))) : OndaText.Contains(_text(item, f.Column), f.Folded);

    sealed class Filter
    {
        public Filter(TColumn column, OndaNumberFilter? number, string folded) { Column = column; Number = number; Folded = folded; }
        public TColumn Column { get; }
        public OndaNumberFilter? Number { get; }
        public string Folded { get; }
    }
}

/// <summary>Grid değerleri için ortak karşılaştırma ve sayı çevirme kuralları (WinForms ve Blazor aynı kuralı kullanır).</summary>
public static class OndaValues
{
    /// <summary>
    /// Grid sıralama kuralı: boş değerler önce; metinler kültüre göre büyük/küçük harf duyarsız; aynı türler kendi karşılaştırmasıyla;
    /// farklı sayı türleri (int ile decimal) sayı olarak; geri kalanı metin olarak.
    /// </summary>
    public static int Compare(object? a, object? b, CultureInfo culture)
    {
        if (a is null || a is DBNull) return b is null || b is DBNull ? 0 : -1;
        if (b is null || b is DBNull) return 1;
        if (a is string sa && b is string sb) return string.Compare(sa, sb, culture, CompareOptions.IgnoreCase);
        if (a.GetType() == b.GetType() && a is IComparable ca) return ca.CompareTo(b);
        var da = ToNumber(a); var db = ToNumber(b);
        if (da != null && db != null) return da.Value.CompareTo(db.Value);
        return string.Compare(a.ToString(), b.ToString(), culture, CompareOptions.IgnoreCase);
    }

    /// <summary>Sayısal değeri double'a çevirir; metin, mantıksal, tarih ve boş değer için null.</summary>
    public static double? ToNumber(object? v)
    {
        switch (v)
        {
            case null: case DBNull _: case string _: case bool _: case DateTime _: return null;
            case double d: return d;
            case decimal m: return (double)m;
            case float f: return f;
            case int i: return i;
            case long l: return l;
            case short s: return s;
            case byte b: return b;
            case IConvertible c when !(v is Enum) && !(v is char):
                try { return c.ToDouble(CultureInfo.InvariantCulture); } catch (InvalidCastException) { return null; }
            default: return null;
        }
    }

    /// <summary>Sayısal değeri decimal'e çevirir; çevrilemezse null.</summary>
    public static decimal? ToDecimal(object? v)
    {
        switch (v)
        {
            case decimal m: return m;
            case double d when !double.IsNaN(d) && !double.IsInfinity(d) && Math.Abs(d) < 7.9e28: return (decimal)d;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f) && Math.Abs(f) < 7.9e28f: return (decimal)f;
            case int i: return i;
            case long l: return l;
            case short s: return s;
            case byte b: return b;
            default: return ToNumber(v) is double x && Math.Abs(x) < 7.9e28 ? (decimal)x : (decimal?)null;
        }
    }
}
