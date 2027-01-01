using System.Runtime.CompilerServices;

namespace Onda;

/// <summary>Kaşelenecek kayıt ve menünün açılacağı yer. Tabloda <see cref="Root"/> null'dur: kaşenin yeri seçilmez.</summary>
internal sealed class StampTarget
{
    public Control? Root;
    public Control Anchor = null!;
    public Rectangle AnchorArea;
    public object Record = null!;
    public string Type = "", Key = "";
}

/// <summary>
/// <see cref="OndaStamp"/>'in işi: kaşeleri okur, izinleri sorar, basar ve kaldırır. Formun üstündeki görüntü StampEngine.View.cs'te,
/// menü ve yer seçme StampEngine.Place.cs'tedir. Kaydı tanıma <see cref="TrailEngine"/>'dedir. Her arayüz iş parçacığının kendi örneği vardır.
/// </summary>
internal sealed partial class StampEngine : IMessageFilter
{
    [ThreadStatic] static StampEngine? _current;
    public static StampEngine Current => _current ??= new StampEngine();
    static StampEngine? Live => _current is { Enabled: true } e && e._book.Count > 0 ? e : null;

    /// <summary>Test: bu iş parçacığını temiz başlatır.</summary>
    internal static StampEngine Reset()
    {
        _current?.Disable();
        return _current = new StampEngine();
    }

    internal sealed record Definition(string Name, OndaMessageKind Kind, Func<object, bool>? CanUse);

    /// <summary>Pencereye dönünce kaşeler en çok bu sıklıkta yeniden okunur.</summary>
    const int StaleMs = 10_000;

    readonly StampBook _book = new();
    readonly List<Definition> _defs = new();
    readonly ConditionalWeakTable<OndaGrid, string> _columns = new();
    IOndaStampStore? _store;
    Func<string?> _user = () => null;

    public bool Enabled { get; private set; }
    public Keys Shortcut { get; set; } = Keys.Control | Keys.Shift | Keys.D;
    public Func<OndaStampMark, bool>? CanRemove { get; set; }
    public event EventHandler<OndaStampingEventArgs>? Stamping;
    public event EventHandler<OndaStampEventArgs>? Stamped, Removed;

    // ---- testler
    internal Func<DateTime> Now = () => DateTime.Now;
    internal Func<int> Ticks = () => Environment.TickCount;
    internal Func<Keys> Modifiers = () => Control.ModifierKeys;
    internal Func<Control?> Focused = FieldAccess.Focused;
    internal Func<Form?> Active = () => Form.ActiveForm;
    internal Func<Point> Mouse = () => Cursor.Position;
    /// <summary>Kaşeler arka planda okunur; testler bekletmeden çalıştırır.</summary>
    internal Func<Func<List<OndaStampMark>>, Task<List<OndaStampMark>>> Run = f => Task.Run(f);

    public void Enable(IOndaStampStore store, Func<string?> user)
    {
        CancelPlacing();
        (_store, _user) = (store, user);
        _book.Set(Array.Empty<OndaStampMark>()); // başka firmanın kaşeleri kalmasın
        _loading = null;
        if (!Enabled)
        {
            Enabled = true;
            Application.AddMessageFilter(this);
            Application.Idle += OnIdle;
        }
        Changed();
        Reload();
    }

    public void Disable()
    {
        if (!Enabled) return;
        CancelPlacing();
        _menu?.Close();
        Enabled = false;
        Application.RemoveMessageFilter(this);
        Application.Idle -= OnIdle;
        _loading = null;
        _book.Set(Array.Empty<OndaStampMark>());
        Changed();
        ClearViews();
    }

    void Need()
    {
        if (!Enabled) throw new InvalidOperationException("Önce OndaStamp.Enable(...) çağırın.");
    }

    public void Define(string name, OndaMessageKind kind, Func<object, bool>? canUse)
    {
        name = StickyBook.Clean(name).Trim();
        if (name.Length is 0 or > OndaStampMark.MaxNameLength) throw new ArgumentException("Kaşe adı 1-" + OndaStampMark.MaxNameLength + " harf olmalı.", nameof(name));
        var def = new Definition(name, kind, canUse);
        int i = _defs.FindIndex(d => d.Name == name);
        if (i < 0) _defs.Add(def); else _defs[i] = def;
        Changed();
    }

    public void ShowIn(OndaGrid grid, string field)
    {
        _columns.Remove(grid);
        if (field.Length > 0) _columns.Add(grid, field);
        grid.Invalidate();
    }

    // ---------------- Okuma ----------------

    Task<List<OndaStampMark>>? _loading;
    int _loadedAt, _loadVersion;
    bool _again, _loadFailed;
    IntPtr _lastActive;

    public void Refresh() { Need(); Reload(); }

    void Reload()
    {
        if (_loading != null) { _again = true; return; }
        var store = _store!;
        _again = false;
        _loadVersion = _book.Version;
        _loading = Run(() => store.Load().ToList());
        if (_loading.IsCompleted) FinishLoad(); else StartTimer();
    }

    void FinishLoad()
    {
        var t = _loading!;
        _loading = null;
        _loadedAt = Ticks();
        if (t.Status != TaskStatus.RanToCompletion)
        {
            if (t.Exception?.GetBaseException() is { } ex) OndaDiagnostics.Report("OndaStamp.Load", ex);
            if (!_loadFailed) OndaToast.Warning(OndaStrings.Current.StampLoadFailed); // ağ koptuysa her pencerede yinelenmesin
            _loadFailed = true;
            return;
        }
        _loadFailed = false;
        // okurken bu bilgisayarda kaşe basıldı ya da kaldırıldı: okunan liste eskidir
        if (_again || _loadVersion != _book.Version) { Reload(); return; }
        if (_book.Set(t.Result)) Changed();
    }

    void OnIdle(object? sender, EventArgs e) => Idle();

    internal void Idle()
    {
        if (!Enabled) return;
        var active = Active();
        var a = active is { IsHandleCreated: true } ? active.Handle : IntPtr.Zero;
        if (a == _lastActive || a == IntPtr.Zero) return;
        _lastActive = a;
        _rescan = true;
        if (_book.Count > 0) StartTimer();
        if (unchecked(Ticks() - _loadedAt) is < 0 or >= StaleMs) Reload();
    }

    /// <summary>Kaşeler değişti: formların üstündekiler ve tablolar yenilenir.</summary>
    void Changed()
    {
        _rescan = true;
        foreach (var f in TrailEngine.MyForms()) InvalidateGrids(f);
        if (Enabled && (_book.Count > 0 || _views.Count > 0)) Sync();
    }

    void InvalidateGrids(Control root)
    {
        if (root is OndaGrid g) { if (_columns.TryGetValue(g, out _)) g.Invalidate(); return; }
        foreach (Control c in root.Controls) InvalidateGrids(c);
    }

    /// <summary>Form başka kaydı göstermeye başladı.</summary>
    public static void RecordChanged(Control root)
    {
        if (_current is not { Enabled: true } e) return;
        if (e._placing is { } p && (p.Root == root || root.Contains(p.Root))) e.CancelPlacing();
        if (e.Menu is { } menu && e._menuRoot == root) menu.Close(); // menü önceki kaydındı
        if (e._book.Count == 0) return;
        e._rescan = true;
        e.Sync();
    }

    // ---------------- Basma ve kaldırma ----------------

    public string User => _user()?.Trim() ?? "";

    static bool SameUser(string a, string b) => string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase);

    public bool MayRemove(OndaStampMark m) => CanRemove?.Invoke(m) ?? (User is { Length: > 0 } u && SameUser(m.Author, u));

    bool Allowed(Definition d, object record)
    {
        try { return d.CanUse?.Invoke(record) ?? true; }
        catch (Exception ex) { OndaDiagnostics.Report("OndaStamp.canUse", ex); return false; }
    }

    OndaStampMark? Mine(string type, string key, string name)
    {
        string user = User;
        return _book.For(type, key).FirstOrDefault(m => m.Name == name && SameUser(m.Author, user));
    }

    OndaStampMark New(string type, string key, string name, double x, double y) => new()
    {
        RecordType = type, RecordKey = key, Name = name, Author = StickyBook.Clean(User), CreatedAt = Now(), X = StampBook.Unit(x), Y = StampBook.Unit(y),
    };

    /// <summary>Kullanıcı bastı: izin, saklama, olaylar, geri alma.</summary>
    internal bool Press(StampTarget at, string name, double x, double y)
    {
        if (Mine(at.Type, at.Key, name) != null) return false;
        var m = New(at.Type, at.Key, name, x, y);
        var e = new OndaStampingEventArgs(at.Record, m.Clone());
        Stamping?.Invoke(null, e);
        if (e.IsCancelled)
        {
            OndaToast.Warning(e.Reason is { Length: > 0 } why ? why : string.Format(OndaStrings.Current.StampRefusedFormat, name));
            return false;
        }
        _pressed = m.Id; _pressedAt = Ticks();
        if (!Save(m)) return false;
        Say(string.Format(OndaStrings.Current.StampDoneFormat, name));
        OndaToast.Undo(string.Format(OndaStrings.Current.StampDoneFormat, name), () =>
        {
            if (Enabled && _book.Has(m.Id) && Delete(m)) Removed?.Invoke(null, new OndaStampEventArgs(at.Record, m.Clone()));
        }, null, OndaMessageKind.Success);
        Stamped?.Invoke(null, new OndaStampEventArgs(at.Record, m.Clone()));
        return true;
    }

    /// <summary>Kullanıcı kaldırdı.</summary>
    internal bool Lift(object record, OndaStampMark m)
    {
        if (!Delete(m)) return false;
        OndaToast.Undo(string.Format(OndaStrings.Current.StampRemovedFormat, m.Name), () =>
        {
            if (Enabled && !_book.Has(m.Id) && Save(m)) Stamped?.Invoke(null, new OndaStampEventArgs(record, m.Clone()));
        });
        Removed?.Invoke(null, new OndaStampEventArgs(record, m.Clone()));
        return true;
    }

    bool Save(OndaStampMark m)
    {
        try { _store!.Save(m.Clone()); }
        catch (Exception ex)
        {
            OndaDiagnostics.Report("OndaStamp.Save", ex);
            OndaToast.Error(OndaStrings.Current.StampSaveFailed);
            return false;
        }
        _book.Put(m);
        Changed();
        return true;
    }

    public bool Delete(OndaStampMark m)
    {
        Need();
        try { _store!.Remove(m.Clone()); }
        catch (Exception ex)
        {
            OndaDiagnostics.Report("OndaStamp.Remove", ex);
            OndaToast.Error(OndaStrings.Current.StampSaveFailed);
            return false;
        }
        _book.Remove(m.Id);
        Changed();
        return true;
    }

    public OndaStampMark? Add(object record, string name)
    {
        var (type, key) = Identify(record);
        name = StickyBook.Clean(name).Trim();
        if (name.Length is 0 or > OndaStampMark.MaxNameLength) throw new ArgumentException("Kaşe adı 1-" + OndaStampMark.MaxNameLength + " harf olmalı.", nameof(name));
        if (Mine(type, key, name) is { } there) return there.Clone();
        var (x, y) = StampBook.Free(_book.For(type, key));
        var m = New(type, key, name, x, y);
        return Save(m) ? m.Clone() : null;
    }

    public IReadOnlyList<OndaStampMark> Marks(object record)
    {
        Need();
        return IdOf(record) is var (type, key) ? _book.For(type, key).Select(m => m.Clone()).ToList() : Array.Empty<OndaStampMark>();
    }

    (string Type, string Key) Identify(object record)
    {
        Need();
        return IdOf(record) ?? throw new ArgumentException("Kaydın türü OndaStamp.Register ile tanıtılmamış ya da kaydın anahtarı yok.", nameof(record));
    }

    static (string Type, string Key)? IdOf(object record)
    {
        var trail = TrailEngine.Current;
        return trail.TypeOf(record) is { } type && LinkText.KeyText(type.Key(record)) is { } key ? (trail.LinkName(type), key) : null;
    }

    // ---------------- Metin ----------------

    internal static string ByLine(OndaStampMark m) => Join(m.Author, m.CreatedAt.ToString("d"));
    internal static string ByLineLong(OndaStampMark m) => Join(m.Author, m.CreatedAt.ToString("g"));
    static string Join(string who, string when) => who.Length == 0 ? when : who + " · " + when;
    internal static string Read(OndaStampMark m) => string.Format(OndaStrings.Current.StampReadFormat, m.Name, ByLineLong(m));

    Color InkOf(string name) => StampPaint.Ink(_defs.Find(d => d.Name == name)?.Kind);

    // ---------------- Tablo ----------------

    /// <summary>Hücrede gösterilecek kaşeler, yenisi önde; yoksa null (çizim sırasında sorulur).</summary>
    public static IReadOnlyList<OndaStampMark>? RowMarks(OndaGrid grid, object item, OndaGridColumn col) =>
        Live is { } e && e._columns.TryGetValue(grid, out var field) && col.Field == field && IdOf(item) is var (type, key)
        && e._book.For(type, key) is { Count: > 0 } list ? list : null;

    public static void PaintCell(Graphics g, OndaGrid grid, IReadOnlyList<OndaStampMark> marks, Rectangle cell, bool atEnd)
    {
        string more = marks.Count > 1 ? string.Format(OndaStrings.Current.StampMoreFormat, marks.Count - 1) : "";
        StampPaint.Small(g, marks[0].Name, more, _current!.InkOf(marks[0].Name), cell, grid.DeviceDpi, atEnd);
    }
}
