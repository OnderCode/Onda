using System;
using System.Collections.Generic;
using System.Linq;

namespace Onda;

/// <summary>Bellekteki kaşeler: kayda göre hızlı bulma ve boş yer seçme. Arayüzsüzdür.</summary>
internal sealed class StampBook
{
    static readonly IReadOnlyList<OndaStampMark> None = Array.Empty<OndaStampMark>();

    readonly Dictionary<string, OndaStampMark> _all = new(StringComparer.Ordinal);
    readonly Dictionary<(string, string), List<OndaStampMark>> _byRecord = new();

    /// <summary>Her değişiklikte artar.</summary>
    public int Version { get; private set; }

    public int Count => _all.Count;

    /// <summary>Okunan kaşeleri yerleştirir; bir şey değiştiyse true.</summary>
    public bool Set(IEnumerable<OndaStampMark> marks)
    {
        var now = new Dictionary<string, OndaStampMark>(StringComparer.Ordinal);
        foreach (var m in marks)
            if (m != null && !string.IsNullOrEmpty(m.Id) && !string.IsNullOrEmpty(m.RecordType) && !string.IsNullOrEmpty(m.RecordKey) && !string.IsNullOrWhiteSpace(m.Name))
                now[m.Id] = m;
        if (now.Count == _all.Count && now.All(p => _all.TryGetValue(p.Key, out var old) && Same(old, p.Value))) return false;
        _all.Clear();
        foreach (var p in now) _all.Add(p.Key, p.Value);
        Index();
        return true;
    }

    static bool Same(OndaStampMark a, OndaStampMark b) =>
        a.Name == b.Name && a.Author == b.Author && a.CreatedAt == b.CreatedAt && a.X.Equals(b.X) && a.Y.Equals(b.Y)
        && a.RecordType == b.RecordType && a.RecordKey == b.RecordKey;

    public void Put(OndaStampMark m) { _all[m.Id] = m; Index(); }

    public void Remove(string id) { if (_all.Remove(id)) Index(); }

    public bool Has(string id) => _all.ContainsKey(id);

    void Index()
    {
        Version++;
        _byRecord.Clear();
        foreach (var m in _all.Values.OrderByDescending(m => m.CreatedAt).ThenBy(m => m.Id, StringComparer.Ordinal))
        {
            var k = (m.RecordType, m.RecordKey);
            if (!_byRecord.TryGetValue(k, out var list)) _byRecord.Add(k, list = new List<OndaStampMark>());
            list.Add(m);
        }
    }

    /// <summary>Kaydın kaşeleri, yenisi önde.</summary>
    public IReadOnlyList<OndaStampMark> For(string type, string key) => _byRecord.TryGetValue((type, key), out var list) ? list : None;

    /// <summary>0..1 arasına çeker; sayı değilse ortadır.</summary>
    public static double Unit(double v) => double.IsNaN(v) ? 0.5 : Math.Min(1, Math.Max(0, v));

    static readonly (double X, double Y)[] Spots =
    {
        (0.78, 0.24), (0.78, 0.5), (0.78, 0.76), (0.48, 0.24), (0.48, 0.5), (0.48, 0.76), (0.2, 0.24), (0.2, 0.5), (0.2, 0.76),
    };

    /// <summary>Yeni kaşenin duracağı ilk boş yer; yer kalmadıysa ilki biraz kaydırılır.</summary>
    public static (double X, double Y) Free(IReadOnlyList<OndaStampMark> there)
    {
        foreach (var s in Spots)
            if (!there.Any(m => Math.Abs(Unit(m.X) - s.X) < 0.25 && Math.Abs(Unit(m.Y) - s.Y) < 0.2)) return s;
        double shift = there.Count % 6 * 0.02;
        return (Spots[0].X - shift, Spots[0].Y + shift);
    }
}
