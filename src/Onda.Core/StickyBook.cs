using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Onda;

/// <summary>Bellekteki notlar: kayda göre hızlı bulma ve notu ekrandaki alana eşleme. Arayüzsüzdür.</summary>
internal sealed class StickyBook
{
    static readonly IReadOnlyList<OndaStickyNote> None = Array.Empty<OndaStickyNote>();

    readonly Dictionary<string, OndaStickyNote> _all = new(StringComparer.Ordinal);
    readonly Dictionary<(string, string), List<OndaStickyNote>> _byRecord = new();

    /// <summary>Her değişiklikte artar.</summary>
    public int Version { get; private set; }

    public int Count => _all.Count;

    /// <summary>Okunan notları yerleştirir; bir şey değiştiyse true.</summary>
    public bool Set(IEnumerable<OndaStickyNote> notes)
    {
        var now = new Dictionary<string, OndaStickyNote>(StringComparer.Ordinal);
        foreach (var n in notes)
            if (n != null && !string.IsNullOrEmpty(n.Id) && !string.IsNullOrEmpty(n.RecordType) && !string.IsNullOrEmpty(n.RecordKey) && !string.IsNullOrWhiteSpace(n.Text))
                now[n.Id] = n;
        if (now.Count == _all.Count && now.All(p => _all.TryGetValue(p.Key, out var old) && Same(old, p.Value))) return false;
        _all.Clear();
        foreach (var p in now) _all.Add(p.Key, p.Value);
        Index();
        return true;
    }

    static bool Same(OndaStickyNote a, OndaStickyNote b) =>
        a.Text == b.Text && a.Field == b.Field && a.Label == b.Label && a.Author == b.Author && a.Until == b.Until
        && a.CreatedAt == b.CreatedAt && a.RecordType == b.RecordType && a.RecordKey == b.RecordKey;

    public void Put(OndaStickyNote n) { _all[n.Id] = n; Index(); }

    public void Remove(string id) { if (_all.Remove(id)) Index(); }

    void Index()
    {
        Version++;
        _byRecord.Clear();
        foreach (var n in _all.Values.OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id, StringComparer.Ordinal))
        {
            var k = (n.RecordType, n.RecordKey);
            if (!_byRecord.TryGetValue(k, out var list)) _byRecord.Add(k, list = new List<OndaStickyNote>());
            list.Add(n);
        }
    }

    /// <summary>Kaydın bugün görünen notları, yenisi önde.</summary>
    public IReadOnlyList<OndaStickyNote> For(string type, string key, DateTime today)
    {
        if (!_byRecord.TryGetValue((type, key), out var list)) return None;
        return list.Exists(n => Expired(n, today)) ? list.Where(n => !Expired(n, today)).ToList() : list;
    }

    static bool Expired(OndaStickyNote n, DateTime today) => n.Until is { } u && u.Date < today.Date;

    /// <summary>
    /// Notun alanı: önce koddaki ad, sonra görünen başlık. Yoksa -1.
    /// </summary>
    public static int Find(OndaStickyNote note, IReadOnlyList<(string?[] Ids, string Label)> fields)
    {
        if (note.Field.Length > 0)
            for (int i = 0; i < fields.Count; i++)
                foreach (var id in fields[i].Ids) if (string.Equals(id, note.Field, StringComparison.OrdinalIgnoreCase)) return i;
        if (note.Label.Length > 0)
            for (int i = 0; i < fields.Count; i++) if (string.Equals(fields[i].Label, note.Label, StringComparison.CurrentCultureIgnoreCase)) return i;
        return -1;
    }

    /// <summary>XML'e yazılamayan denetim karakterlerini ve eşi olmayan yarım karakterleri atar.</summary>
    public static string Clean(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new System.Text.StringBuilder(s!.Length);
        for (int i = 0; i < s.Length; i++)
        {
            if (i + 1 < s.Length && XmlConvert.IsXmlSurrogatePair(s[i + 1], s[i])) { sb.Append(s[i]).Append(s[++i]); continue; }
            if (XmlConvert.IsXmlChar(s[i])) sb.Append(s[i]);
        }
        return sb.ToString();
    }
}
