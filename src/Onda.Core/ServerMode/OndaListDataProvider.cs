using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Onda;

/// <summary>
/// Bellekteki listeyi sunucu modu sağlayıcısı olarak sunar: filtre (<see cref="OndaFilterTerm"/>), arama ve sıralama
/// <see cref="OndaDataView{TItem,TColumn}"/> motoruyla yapılır, sonuç aynı sorgu biçimi için bir kez hesaplanıp sayfalar ondan kesilir.
/// Testler, küçük/orta veri ve gerçek sağlayıcı yazılmadan önce ekranı denemek için uygundur.
/// </summary>
/// <typeparam name="T">Satır türü.</typeparam>
/// <example>
/// <code>
/// grid.SetDataProvider(new OndaListDataProvider&lt;Siparis&gt;(siparisler));
/// </code>
/// </example>
public class OndaListDataProvider<T> : IOndaDataProvider<T>
{
    readonly object _gate = new object();
    readonly Func<T, string, object?>? _value;
    List<T> _items;
    string? _shape;
    IReadOnlyList<T> _view = new T[0];
    Dictionary<string, double>? _totals;
    int _builds;

    /// <param name="items">Kayıtlar (kopyalanır; değişince <see cref="SetItems"/> çağırın).</param>
    /// <param name="value">İsteğe bağlı değer okuyucu (satır, kolon adı) → değer. Verilmezse özellikler adla okunur.</param>
    public OndaListDataProvider(IEnumerable<T>? items, Func<T, string, object?>? value = null)
    {
        _items = items?.ToList() ?? new List<T>();
        _value = value;
    }

    /// <summary>Sayı/tarih filtrelerinin ve metin görünümünün kültürü (varsayılan: oluşturulduğu andaki kültür).</summary>
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    /// <summary>Bütün kayıtlar.</summary>
    public IReadOnlyList<T> Items { get { lock (_gate) return _items; } }

    /// <summary>Kayıtları değiştirir; hesaplanmış görünüm atılır.</summary>
    public void SetItems(IEnumerable<T>? items)
    {
        lock (_gate)
        {
            _items = items?.ToList() ?? new List<T>();
            _shape = null;
            _view = new T[0];
            _totals = null;
        }
    }

    /// <summary>Görünümün (filtre + arama + sıralama) kaç kez yeniden hesaplandığı (önbellek denetimi için).</summary>
    internal int ViewBuildCount => _builds;

    /// <summary>Bellekteki listeyi sorguya göre süzer, sıralar ve istenen sayfayı döndürür.</summary>
    /// <inheritdoc />
    public Task<OndaDataPage<T>> FetchAsync(OndaDataQuery query, CancellationToken cancellationToken)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<T> view;
        Dictionary<string, double>? totals;
        lock (_gate)
        {
            if (!string.Equals(_shape, query.ShapeKey, StringComparison.Ordinal))
            {
                var built = Build(query, cancellationToken);
                _view = built.view;
                _totals = built.totals;
                _shape = query.ShapeKey;
                _builds++;
            }
            view = _view;
            totals = _totals;
        }
        int skip = Math.Min(query.Skip, view.Count), take = Math.Min(query.Take, view.Count - skip);
        var page = new T[take];
        for (int i = 0; i < take; i++) page[i] = view[skip + i];
        return Task.FromResult(new OndaDataPage<T>(page, view.Count, totals));
    }

    object? Value(T item, string column)
    {
        if (_value != null) return _value(item, column);
        var g = OndaMembers<T>.Getter(column) ?? throw new ArgumentException($"'{typeof(T).Name}' türünde '{column}' adlı özellik yok.", nameof(column));
        return g(item);
    }

    Type? ColumnType(string column, List<T> items)
    {
        var t = OndaMembers<T>.MemberType(column);
        if (t != null || _value == null) return t;
        foreach (var it in items) if (_value(it, column) is { } v) return v.GetType();
        return null;
    }

    (IReadOnlyList<T> view, Dictionary<string, double>? totals) Build(OndaDataQuery q, CancellationToken ct)
    {
        var culture = Culture;
        var source = _items;

        // 1) Kolon filtreleri: sunucu sağlayıcısıyla aynı çözümleme (OndaFilterTerm)
        IEnumerable<T> filtered = source;
        if (q.Filters.Count > 0)
        {
            if (_value == null) // bilinmeyen kolon hemen, anlaşılır hata versin
                foreach (var col in q.Filters.Keys)
                    if (OndaMembers<T>.Getter(col) == null) throw new ArgumentException($"'{typeof(T).Name}' türünde '{col}' adlı özellik yok.", nameof(q));
            var terms = q.Filters.Select(kv => (col: kv.Key, term: OndaFilterTerm.Parse(kv.Value, OndaFilterTerm.ValueTypeOf(ColumnType(kv.Key, source)), culture)))
                                 .Where(t => t.term.Kind != OndaFilterKind.None).ToArray();
            if (terms.Length > 0)
            {
                var list = new List<T>();
                int n = 0;
                foreach (var it in source)
                {
                    if ((++n & 0x1FFF) == 0) ct.ThrowIfCancellationRequested();
                    bool ok = true;
                    foreach (var t in terms) if (!t.term.Matches(Value(it, t.col), culture)) { ok = false; break; }
                    if (ok) list.Add(it);
                }
                filtered = list;
            }
        }
        ct.ThrowIfCancellationRequested();

        // 2) Arama ve tek kolon sıralama: grid'in kendi motoru
        var dv = new OndaDataView<T, string>((it, c) => Value(it, c), (it, c) => OndaFilterTerm.DisplayText(Value(it, c), culture)) { Culture = culture };
        dv.SetSource(filtered);
        dv.SearchText = q.Search;
        dv.SearchColumns = q.SearchColumns.Count > 0 ? q.SearchColumns : OndaMembers<T>.StringProperties();
        if (q.Sorts.Count == 1) dv.Sort(q.Sorts[0].Column, q.Sorts[0].Descending);
        IReadOnlyList<T> view = dv.Refresh();
        ct.ThrowIfCancellationRequested();

        // 3) Çok kolonlu sıralama: kararlı, OndaValues.Compare kuralıyla
        if (q.Sorts.Count > 1)
        {
            var sorts = q.Sorts.ToArray();
            var keys = new object?[sorts.Length][];
            for (int s = 0; s < sorts.Length; s++)
            {
                keys[s] = new object?[view.Count];
                for (int i = 0; i < view.Count; i++) keys[s][i] = Value(view[i], sorts[s].Column);
            }
            var idx = Enumerable.Range(0, view.Count).ToArray();
            Array.Sort(idx, (a, b) =>
            {
                for (int s = 0; s < sorts.Length; s++)
                {
                    int r = OndaValues.Compare(keys[s][a], keys[s][b], culture);
                    if (r != 0) return sorts[s].Descending ? -r : r;
                }
                return a.CompareTo(b);
            });
            var sorted = new T[idx.Length];
            for (int i = 0; i < idx.Length; i++) sorted[i] = view[idx[i]];
            view = sorted;
        }

        // 4) Toplamlar
        Dictionary<string, double>? totals = null;
        if (q.TotalColumns.Count > 0)
        {
            totals = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var col in q.TotalColumns)
            {
                double sum = 0;
                foreach (var it in view) sum += OndaValues.ToNumber(Value(it, col)) ?? 0;
                totals[col] = sum;
            }
        }
        return (view, totals);
    }
}
