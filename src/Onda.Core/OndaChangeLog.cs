using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace Onda;

/// <summary>Değişikliğin türü.</summary>
public enum OndaChangeKind
{
    /// <summary>Kaydın bir alanı değişti.</summary>
    Updated,
    /// <summary>Kayıt eklendi.</summary>
    Added,
    /// <summary>Kayıt silindi.</summary>
    Removed,
}

/// <summary>Bir kayıttaki tek değişiklik: ne zaman, hangi kayıt, hangi alan, eski ve yeni değer, kim.</summary>
public sealed class OndaChange
{
    object? _oldCoerced, _newCoerced;
    Type? _oldType, _newType;

    OndaChange(OndaChangeKind kind, DateTime time, object key, string field, object? oldValue, object? newValue, string user, object? item)
    {
        Kind = kind;
        Time = time.Kind == DateTimeKind.Utc ? time.ToLocalTime() : time;
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Field = field ?? throw new ArgumentNullException(nameof(field));
        OldValue = oldValue; NewValue = newValue; User = user ?? ""; Item = item;
    }

    /// <summary>
    /// Alan değişikliği. Değerler metin olarak saklanıyorsa (denetim tabloları gibi) kültürden bağımsız biçimde olmalıdır
    /// (<c>5.25</c>, <c>2026-12-23</c>); alanın türüne kendiliğinden çevrilir.
    /// </summary>
    /// <param name="time">Değişikliğin zamanı (UTC verilirse yerel saate çevrilir).</param>
    /// <param name="key">Kaydın anahtarı.</param>
    /// <param name="field">Alan (özellik ya da sütun) adı.</param>
    /// <param name="oldValue">Önceki değer.</param>
    /// <param name="newValue">Yeni değer.</param>
    /// <param name="user">Değiştiren kişi (bilinmiyorsa boş).</param>
    public OndaChange(DateTime time, object key, string field, object? oldValue, object? newValue, string user = "")
        : this(OndaChangeKind.Updated, time, key, field, oldValue, newValue, user, null) { }

    /// <summary>Kayıt ekleme: bu andan önce kayıt yoktur.</summary>
    public static OndaChange Added(DateTime time, object key, string user = "") =>
        new OndaChange(OndaChangeKind.Added, time, key, "", null, null, user, null);

    /// <summary>Kayıt silme. <paramref name="item"/> silinen kaydın son hâlidir; verilmezse satır geçmişte gösterilemez.</summary>
    public static OndaChange Removed(DateTime time, object key, object? item, string user = "") =>
        new OndaChange(OndaChangeKind.Removed, time, key, "", null, null, user, item);

    /// <summary>Tür.</summary>
    public OndaChangeKind Kind { get; }
    /// <summary>Zaman (yerel saat).</summary>
    public DateTime Time { get; }
    /// <summary>Kaydın anahtarı.</summary>
    public object Key { get; }
    /// <summary>Alan adı; ekleme ve silmede boştur.</summary>
    public string Field { get; }
    /// <summary>Önceki değer.</summary>
    public object? OldValue { get; }
    /// <summary>Yeni değer.</summary>
    public object? NewValue { get; }
    /// <summary>Değiştiren kişi; bilinmiyorsa boş.</summary>
    public string User { get; }
    /// <summary>Silinen kaydın son hâli (yalnız silmede).</summary>
    public object? Item { get; }

    /// <summary>Eski değer, alanın türüne çevrilmiş (sonuç saklanır: tablo çizerken ve sıralarken sık okunur).</summary>
    internal object? OldAs(Type? type)
    {
        if (type == null) return OldValue;
        if (_oldType != type) { _oldCoerced = Coerce(OldValue, type); _oldType = type; }
        return _oldCoerced;
    }

    internal object? NewAs(Type? type)
    {
        if (type == null) return NewValue;
        if (_newType != type) { _newCoerced = Coerce(NewValue, type); _newType = type; }
        return _newCoerced;
    }

    /// <summary>Değeri türe çevirir; çevrilemezse olduğu gibi bırakır (yanlış değer göstermektense saklanan yazı görünsün).</summary>
    internal static object? Coerce(object? value, Type type)
    {
        if (value == null || value is DBNull) return value;
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t.IsInstanceOfType(value)) return value;
        try
        {
            if (value is string s)
            {
                if (s.Length == 0) return t == typeof(string) ? s : null;
                if (t == typeof(DateTime)) return DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.None);
                if (t == typeof(bool) && (s == "0" || s == "1")) return s == "1";
                return TypeDescriptor.GetConverter(t).ConvertFromInvariantString(s) ?? value;
            }
            if (t.IsEnum) return Enum.ToObject(t, value);
            return value is IConvertible ? Convert.ChangeType(value, t, CultureInfo.InvariantCulture) : value;
        }
        catch (Exception) { return value; }
    }
}

/// <summary>
/// Kayıtların değişiklik günlüğü: bir tablonun geçmişteki herhangi bir andaki hâlini hesaplar. Kayıtların bugünkü hâline
/// ve değişikliklere bakar; ayrı kopya tutmaz. <see cref="OndaChangeLog{T}"/> ile oluşturulur. Arayüz iş parçacığından kullanın.
/// </summary>
public abstract class OndaChangeLog
{
    // Bir kaydın değişikliklerinin günlükteki sıraları (artan). Geçmişteki değer = konumdan sonraki ilk değişikliğin eski değeri.
    sealed class History
    {
        public readonly List<int> All = new List<int>();
        public readonly List<int> Life = new List<int>();
        public readonly Dictionary<string, List<int>> Fields = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
    }

    List<OndaChange> _list = new List<OndaChange>();
    readonly Dictionary<object, History> _byKey = new Dictionary<object, History>();
    readonly List<object> _removedKeys = new List<object>();

    private protected OndaChangeLog() { }

    /// <summary>Kaydın anahtarını döner; kayıt beklenen türde değilse null.</summary>
    public abstract object? KeyOf(object item);

    /// <summary>Kişi verilmeden kaydedilen değişikliklere yazılacak ad.</summary>
    public string User { get; set; } = "";

    /// <summary>Bütün değişiklikler, eskiden yeniye.</summary>
    public IReadOnlyList<OndaChange> Changes => _list;

    /// <summary>Değişiklik sayısı.</summary>
    public int Count => _list.Count;

    /// <summary>Günlüğe değişiklik eklenince ya da günlük boşaltılınca.</summary>
    public event EventHandler? Changed;

    // ---------------- Yazma ----------------

    /// <summary>Tek değişiklik ekler. Zamanı eskiyse yerine yerleştirilir.</summary>
    public void Add(OndaChange change)
    {
        if (change == null) throw new ArgumentNullException(nameof(change));
        bool append = _list.Count == 0 || _list[_list.Count - 1].Time <= change.Time;
        _list.Add(change);
        if (append) Index(_list.Count - 1);
        else Rebuild();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Birden çok değişikliği tek seferde ekler (sırasız olabilir).</summary>
    public void AddRange(IEnumerable<OndaChange> changes)
    {
        if (changes == null) throw new ArgumentNullException(nameof(changes));
        int before = _list.Count;
        foreach (var c in changes) _list.Add(c ?? throw new ArgumentException("Boş değişiklik olamaz.", nameof(changes)));
        if (_list.Count == before) return;
        Rebuild();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Günlüğü verilen değişikliklerle baştan doldurur.</summary>
    public void Load(IEnumerable<OndaChange> changes)
    {
        if (changes == null) throw new ArgumentNullException(nameof(changes));
        var fresh = changes.ToList();
        if (fresh.Contains(null!)) throw new ArgumentException("Boş değişiklik olamaz.", nameof(changes));
        _list = fresh;
        Rebuild();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Günlüğü boşaltır.</summary>
    public void Clear() => Load(new OndaChange[0]);

    /// <summary>Şu anki zamanla alan değişikliği yazar.</summary>
    public void RecordUpdate(object item, string field, object? oldValue, object? newValue) =>
        Add(new OndaChange(DateTime.Now, RequireKey(item), field, oldValue, newValue, User));

    /// <summary>Şu anki zamanla kayıt ekleme yazar.</summary>
    public void RecordAdded(object item) => Add(OndaChange.Added(DateTime.Now, RequireKey(item), User));

    /// <summary>Şu anki zamanla kayıt silme yazar; kaydın son hâli saklanır.</summary>
    public void RecordRemoved(object item) => Add(OndaChange.Removed(DateTime.Now, RequireKey(item), item, User));

    object RequireKey(object item) =>
        KeyOf(item ?? throw new ArgumentNullException(nameof(item))) ?? throw new ArgumentException("Kaydın anahtarı yok.", nameof(item));

    void Rebuild()
    {
        _list = _list.OrderBy(c => c.Time).ToList(); // kararlı: aynı andaki değişiklikler geliş sırasını korur
        _byKey.Clear();
        _removedKeys.Clear();
        for (int i = 0; i < _list.Count; i++) Index(i);
    }

    void Index(int i)
    {
        var c = _list[i];
        if (!_byKey.TryGetValue(c.Key, out var h)) _byKey[c.Key] = h = new History();
        h.All.Add(i);
        if (c.Kind == OndaChangeKind.Updated)
        {
            if (!h.Fields.TryGetValue(c.Field, out var f)) h.Fields[c.Field] = f = new List<int>();
            f.Add(i);
            return;
        }
        if (c.Kind == OndaChangeKind.Removed && c.Item != null && !h.Life.Any(x => _list[x].Kind == OndaChangeKind.Removed)) _removedKeys.Add(c.Key);
        h.Life.Add(i);
    }

    // ---------------- Okuma ----------------

    /// <summary>
    /// Andaki konum: o ana kadar yapılmış değişikliklerin sayısı. <see cref="Count"/>'a eşitse tablo bugünkü hâlindedir.
    /// </summary>
    public int PositionAt(DateTime time)
    {
        int lo = 0, hi = _list.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (_list[mid].Time <= time) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    /// <summary>Kaydın değişiklikleri, eskiden yeniye; <paramref name="field"/> verilirse yalnız o alanınkiler.</summary>
    public IReadOnlyList<OndaChange> HistoryOf(object item, string? field = null)
    {
        var key = KeyOf(item ?? throw new ArgumentNullException(nameof(item)));
        if (key == null || !_byKey.TryGetValue(key, out var h)) return new OndaChange[0];
        var idx = field == null ? h.All : h.Fields.TryGetValue(field, out var f) ? f : new List<int>();
        return idx.Select(i => _list[i]).ToList();
    }

    /// <summary>Alanın verilen konumdaki değeri. O konumdan sonra hiç değişmemişse false: bugünkü değer geçerlidir.</summary>
    /// <param name="item">Kayıt.</param>
    /// <param name="field">Alan adı.</param>
    /// <param name="position"><see cref="PositionAt"/> ile bulunan konum.</param>
    /// <param name="value">O konumdaki değer.</param>
    public bool TryGetValueAt(object item, string field, int position, out object? value)
    {
        int i = NextUpdate(KeyOf(item ?? throw new ArgumentNullException(nameof(item))), field, position);
        value = i < 0 ? null : _list[i].OldValue;
        return i >= 0;
    }

    /// <summary>Konumdan sonra alanı ilk değiştiren kaydın sırası (kayıt o arada silinip yeniden eklenmişse öncesine bakılır); yoksa -1.</summary>
    internal int NextUpdate(object? key, string field, int position)
    {
        if (key == null || position >= _list.Count || !_byKey.TryGetValue(key, out var h) || !h.Fields.TryGetValue(field, out var f)) return -1;
        int i = First(f, position);
        if (i < 0) return -1;
        int life = First(h.Life, position);
        return life >= 0 && life < i ? -1 : i;
    }

    /// <summary>Konumdan önce alanı değiştiren son kaydın sırası; yoksa -1.</summary>
    internal int PreviousUpdate(object? key, string field, int position)
    {
        if (key == null || !_byKey.TryGetValue(key, out var h) || !h.Fields.TryGetValue(field, out var f)) return -1;
        int n = LowerBound(f, position);
        return n == 0 ? -1 : f[n - 1];
    }

    /// <summary>Bugünkü kayıtlardan, verilen konumdaki kayıtları çıkarır: sonradan eklenenler yoktur, sonradan silinenler vardır (sonda).</summary>
    public List<object> RowsAt(IEnumerable<object> current, int position)
    {
        if (current == null) throw new ArgumentNullException(nameof(current));
        var rows = new List<object>();
        if (position >= _list.Count) { rows.AddRange(current); return rows; }
        var seen = _removedKeys.Count > 0 ? new HashSet<object>() : null;
        foreach (var it in current)
        {
            var key = KeyOf(it);
            if (key != null) seen?.Add(key);
            if (RowAt(key, it, position) is object row) rows.Add(row);
        }
        if (seen != null)
            foreach (var key in _removedKeys)
                if (!seen.Contains(key) && RowAt(key, null, position) is object row) rows.Add(row);
        return rows;
    }

    object? RowAt(object? key, object? live, int position)
    {
        if (key == null || !_byKey.TryGetValue(key, out var h)) return live;
        int i = First(h.Life, position);
        if (i < 0) return live;
        return _list[i].Kind == OndaChangeKind.Added ? null : _list[i].Item;
    }

    static int First(List<int> sorted, int from)
    {
        int n = LowerBound(sorted, from);
        return n < sorted.Count ? sorted[n] : -1;
    }

    static int LowerBound(List<int> sorted, int value)
    {
        int lo = 0, hi = sorted.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (sorted[mid] < value) lo = mid + 1; else hi = mid;
        }
        return lo;
    }
}

/// <summary>Belirli bir kayıt türünün değişiklik günlüğü.</summary>
/// <typeparam name="T">Kayıt türü (DataTable için <c>DataRowView</c>).</typeparam>
/// <example>
/// <code>
/// var gecmis = new OndaChangeLog&lt;Urun&gt;(u => u.Id);
/// gecmis.Load(db.Degisiklikler.Select(d => new OndaChange(d.Zaman, d.UrunId, d.Alan, d.Eski, d.Yeni, d.Kisi)));
/// </code>
/// </example>
public sealed class OndaChangeLog<T> : OndaChangeLog where T : class
{
    readonly Func<T, object?> _key;

    /// <summary>Günlüğü oluşturur.</summary>
    /// <param name="key">Kaydın değişmeyen anahtarı (kimlik, kod). Türü, değişikliklerdeki anahtarla aynı olmalıdır.</param>
    public OndaChangeLog(Func<T, object?> key) { _key = key ?? throw new ArgumentNullException(nameof(key)); }

    /// <inheritdoc />
    public override object? KeyOf(object item) => item is T t ? _key(t) : null;
}
