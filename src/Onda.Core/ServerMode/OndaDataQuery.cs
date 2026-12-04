using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Onda;

/// <summary>Sorgunun tek sıralama ölçütü: kolon (özellik) adı ve yön.</summary>
public sealed class OndaSortField : IEquatable<OndaSortField>
{
    /// <param name="column">Kolon / özellik adı (iç içe özellik için nokta: <c>Musteri.Sehir</c>).</param>
    /// <param name="descending">Azalan sıralama.</param>
    public OndaSortField(string column, bool descending = false)
    {
        if (string.IsNullOrWhiteSpace(column)) throw new ArgumentException("Kolon adı boş olamaz.", nameof(column));
        Column = column.Trim();
        Descending = descending;
    }

    /// <summary>Kolon / özellik adı.</summary>
    public string Column { get; }

    /// <summary>Azalan sıralama mı.</summary>
    public bool Descending { get; }

    /// <summary>Kolon adı (büyük/küçük harf duyarlı) ve yön aynıysa eşittir.</summary>
    public bool Equals(OndaSortField? other) => other != null && other.Descending == Descending && string.Equals(other.Column, Column, StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as OndaSortField);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Column) * 2 + (Descending ? 1 : 0);

    /// <summary><c>Tutar desc</c> biçiminde.</summary>
    public override string ToString() => Descending ? Column + " desc" : Column;
}

/// <summary>
/// Sunucu modunda bir sayfanın isteği: hangi satırlar (<see cref="Skip"/>/<see cref="Take"/>), hangi sırayla
/// (<see cref="Sorts"/>), hangi kolon filtreleri (<see cref="Filters"/>, grid filtre satırı sözdizimi: <c>&gt;1000</c>,
/// <c>100..500</c>, <c>&lt;&gt;0</c>, <c>ist*</c>) ve hangi arama metniyle (<see cref="Search"/>, çok kelimeli).
/// Değiştirilemez; <c>With…</c> yöntemleri yeni kopya döner. Değer eşitliği vardır ve <see cref="ToString"/> önbellek anahtarıdır.
/// </summary>
/// <example>
/// <code>
/// var q = new OndaDataQuery(skip: 0, take: 100)
///     .WithSort("Tarih", descending: true)
///     .WithFilter("Tutar", "&gt;1.000")
///     .WithSearch("ankara kırtasiye");
/// var page = await provider.FetchAsync(q, ct);
/// </code>
/// </example>
public sealed class OndaDataQuery : IEquatable<OndaDataQuery>
{
    static readonly string[] NoStrings = new string[0];
    static readonly OndaSortField[] NoSorts = new OndaSortField[0];
    static readonly IReadOnlyDictionary<string, string> NoFilters = new Dictionary<string, string>();

    string? _key, _shape;

    /// <summary>İlk 100 satırı isteyen boş sorgu.</summary>
    public OndaDataQuery() : this(0, 100) { }

    /// <param name="skip">Atlanacak satır sayısı (negatifse 0).</param>
    /// <param name="take">İstenen satır sayısı (negatifse 0).</param>
    /// <param name="sorts">Sıralama ölçütleri (ilk ölçüt önce uygulanır).</param>
    /// <param name="filters">Kolon adı → filtre ifadesi. Boş ifadeler atılır.</param>
    /// <param name="search">Arama metni; boşlukla ayrılan her kelime arama kolonlarından en az birinde geçmeli.</param>
    /// <param name="searchColumns">Aramanın baktığı kolonlar; boşsa sağlayıcı kendi varsayılanını (metin kolonları) kullanır.</param>
    /// <param name="totalColumns">Toplamı istenen kolonlar (<see cref="OndaDataPage{T}.Totals"/>).</param>
    public OndaDataQuery(int skip, int take, IEnumerable<OndaSortField>? sorts = null, IEnumerable<KeyValuePair<string, string>>? filters = null,
        string? search = null, IEnumerable<string>? searchColumns = null, IEnumerable<string>? totalColumns = null)
    {
        Skip = Math.Max(0, skip);
        Take = Math.Max(0, take);
        Sorts = sorts?.Where(s => s != null).ToArray() ?? NoSorts;
        if (filters != null)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in filters)
            {
                if (string.IsNullOrWhiteSpace(kv.Key)) continue;
                string v = (kv.Value ?? "").Trim();
                if (v.Length == 0) d.Remove(kv.Key.Trim()); else d[kv.Key.Trim()] = v;
            }
            Filters = d.Count == 0 ? NoFilters : d;
        }
        else Filters = NoFilters;
        Search = (search ?? "").Trim();
        SearchColumns = Clean(searchColumns);
        TotalColumns = Clean(totalColumns);
    }

    static string[] Clean(IEnumerable<string>? cols) =>
        cols == null ? NoStrings : cols.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.Ordinal).ToArray();

    /// <summary>Atlanacak satır sayısı.</summary>
    public int Skip { get; }

    /// <summary>İstenen satır sayısı (sayfa boyu).</summary>
    public int Take { get; }

    /// <summary>Sıralama ölçütleri; boşsa sağlayıcının doğal sırası.</summary>
    public IReadOnlyList<OndaSortField> Sorts { get; }

    /// <summary>Kolon filtreleri: kolon adı → ifade (boş ifade içermez).</summary>
    public IReadOnlyDictionary<string, string> Filters { get; }

    /// <summary>Arama metni (kırpılmış; boş olabilir).</summary>
    public string Search { get; }

    /// <summary>Aramanın baktığı kolonlar; boşsa sağlayıcı kendi varsayılanını kullanır.</summary>
    public IReadOnlyList<string> SearchColumns { get; }

    /// <summary>Toplamı istenen kolonlar.</summary>
    public IReadOnlyList<string> TotalColumns { get; }

    /// <summary>Arama metninin kelimeleri (boşluklardan bölünmüş, katlanmamış).</summary>
    public string[] SearchWords => Search.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

    OndaDataQuery Copy(int? skip = null, int? take = null, IEnumerable<OndaSortField>? sorts = null, IEnumerable<KeyValuePair<string, string>>? filters = null,
        string? search = null, IEnumerable<string>? searchColumns = null, IEnumerable<string>? totalColumns = null) =>
        new OndaDataQuery(skip ?? Skip, take ?? Take, sorts ?? Sorts, filters ?? Filters, search ?? Search, searchColumns ?? SearchColumns, totalColumns ?? TotalColumns);

    /// <summary>Aynı sorgunun başka bir sayfası.</summary>
    public OndaDataQuery WithPage(int skip, int take) => skip == Skip && take == Take ? this : Copy(skip, take);

    /// <summary>Sıralamayı tek kolona çevirir (null ya da boş: sıralamayı kaldırır).</summary>
    public OndaDataQuery WithSort(string? column, bool descending = false) =>
        Copy(sorts: string.IsNullOrWhiteSpace(column) ? NoSorts : new[] { new OndaSortField(column!, descending) });

    /// <summary>Var olan sıralamanın sonuna ikincil ölçüt ekler (aynı kolon varsa yönü güncellenir).</summary>
    public OndaDataQuery ThenBy(string column, bool descending = false)
    {
        var f = new OndaSortField(column, descending);
        return Copy(sorts: Sorts.Where(s => !string.Equals(s.Column, f.Column, StringComparison.Ordinal)).Concat(new[] { f }).ToArray());
    }

    /// <summary>Kolon filtresi koyar; boş ifade o kolonun filtresini kaldırır.</summary>
    public OndaDataQuery WithFilter(string column, string? expression)
    {
        if (string.IsNullOrWhiteSpace(column)) throw new ArgumentException("Kolon adı boş olamaz.", nameof(column));
        var d = Filters.ToDictionary(k => k.Key, k => k.Value, StringComparer.Ordinal);
        string e = (expression ?? "").Trim();
        if (e.Length == 0) d.Remove(column.Trim()); else d[column.Trim()] = e;
        return Copy(filters: d);
    }

    /// <summary>Bütün kolon filtrelerini kaldırır.</summary>
    public OndaDataQuery WithoutFilters() => Filters.Count == 0 ? this : Copy(filters: NoFilters);

    /// <summary>Arama metnini değiştirir.</summary>
    public OndaDataQuery WithSearch(string? search, IEnumerable<string>? columns = null) => Copy(search: search ?? "", searchColumns: columns);

    /// <summary>Toplamı istenen kolonları değiştirir.</summary>
    public OndaDataQuery WithTotals(IEnumerable<string>? columns) => Copy(totalColumns: columns ?? NoStrings);

    /// <summary>
    /// Sayfa dışındaki her şey (sıralama, filtre, arama, kolonlar) aynı mı. Aynı biçimdeki sorgular aynı toplam satır
    /// sayısını verir; sayfa önbelleği biçim değişince geçersiz olur.
    /// </summary>
    public bool SameShape(OndaDataQuery? other) => other != null && string.Equals(ShapeKey, other.ShapeKey, StringComparison.Ordinal);

    /// <summary>Sayfa bilgisi (Skip/Take) olmadan önbellek anahtarı.</summary>
    public string ShapeKey => _shape ??= BuildShape();

    string BuildShape()
    {
        var sb = new StringBuilder();
        if (Sorts.Count > 0) { sb.Append("sort="); sb.Append(string.Join(",", Sorts.Select(s => Escape(s.Column) + (s.Descending ? " desc" : "")))); sb.Append(';'); }
        foreach (var kv in Filters.OrderBy(k => k.Key, StringComparer.Ordinal))
            sb.Append("filter[").Append(Escape(kv.Key)).Append("]=").Append(Escape(kv.Value)).Append(';');
        if (Search.Length > 0) sb.Append("search=").Append(Escape(Search)).Append(';');
        if (SearchColumns.Count > 0) sb.Append("in=").Append(string.Join("|", SearchColumns.Select(Escape))).Append(';');
        if (TotalColumns.Count > 0) sb.Append("sum=").Append(string.Join("|", TotalColumns.Select(Escape))).Append(';');
        return sb.ToString();
    }

    static string Escape(string s)
    {
        if (s.IndexOfAny(new[] { ';', '=', '[', ']', '|', ',', '\\' }) < 0) return s;
        var sb = new StringBuilder(s.Length + 4);
        foreach (char ch in s)
        {
            if (ch == ';' || ch == '=' || ch == '[' || ch == ']' || ch == '|' || ch == ',' || ch == '\\') sb.Append('\\');
            sb.Append(ch);
        }
        return sb.ToString();
    }

    /// <summary>Kararlı, okunur önbellek anahtarı: <c>skip=200;take=100;sort=Tarih desc;filter[Tutar]=&gt;1000;search=kalem;</c></summary>
    public override string ToString() =>
        _key ??= "skip=" + Skip.ToString(CultureInfo.InvariantCulture) + ";take=" + Take.ToString(CultureInfo.InvariantCulture) + ";" + ShapeKey;

    /// <summary>Bütün alanlar aynıysa eşittir (filtre sırası önemsiz, sıralama sırası önemli).</summary>
    public bool Equals(OndaDataQuery? other) => other != null && (ReferenceEquals(this, other) || string.Equals(ToString(), other.ToString(), StringComparison.Ordinal));

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as OndaDataQuery);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(ToString());
}
