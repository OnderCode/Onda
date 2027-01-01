using System.Runtime.CompilerServices;

namespace Onda;

/// <summary>Notun yapıştığı yer: kaydın bir alanı ve onu ekranda gösteren kutu ya da hücre.</summary>
internal sealed class StickySpot
{
    public Control Host = null!;
    public object? Item;
    public OndaGridColumn? Column;
    public string Type = "", Key = "", Field = "", Label = "";

    /// <summary>Ekrandaki yeri (kontrol koordinatı); görünmüyorsa null.</summary>
    public Rectangle? Bounds()
    {
        if (Host.IsDisposed || !Host.Visible || !Host.IsHandleCreated) return null;
        if (Host is not OndaGrid g) return ((OndaControl)Host).MarkArea;
        var r = Rectangle.Intersect(g.FindBounds(Item, Column!), g.DataArea);
        return r.Width > 0 && r.Height > 0 ? r : null;
    }

    public Rectangle? ScreenBounds() => Bounds() is { } r ? Host.RectangleToScreen(r) : null;

    public bool Same(StickySpot? o) => o != null && o.Host == Host && o.Type == Type && o.Key == Key && o.Column == Column && o.Field == Field && o.Label == Label;
}

/// <summary>
/// <see cref="OndaSticky"/>'nin işi: notları okur, hangi alanda görüneceklerini bulur, kartı açar. Kaydı tanıma <see cref="TrailEngine"/>'dedir.
/// Her arayüz iş parçacığının kendi örneği vardır.
/// </summary>
internal sealed partial class StickyEngine : IMessageFilter
{
    [ThreadStatic] static StickyEngine? _current;
    public static StickyEngine Current => _current ??= new StickyEngine();
    static StickyEngine? Live => _current is { Enabled: true } e && e._book.Count > 0 ? e : null;

    /// <summary>Test: bu iş parçacığını temiz başlatır.</summary>
    internal static StickyEngine Reset()
    {
        _current?.Disable();
        return _current = new StickyEngine();
    }

    /// <summary>Pencereye dönünce notlar en çok bu sıklıkta yeniden okunur.</summary>
    const int StaleMs = 10_000;

    readonly StickyBook _book = new();
    readonly ConditionalWeakTable<Control, string> _names = new();
    readonly ConditionalWeakTable<Control, Map> _maps = new();
    IOndaStickyStore? _store;
    Func<string?> _user = () => null;

    public bool Enabled { get; private set; }
    public Keys Shortcut { get; set; } = Keys.Shift | Keys.F2;
    public Keys NextShortcut { get; set; } = Keys.Control | Keys.Shift | Keys.F2;
    public bool ShowOnFocus { get; set; } = true;
    public Func<OndaStickyNote, bool>? CanRemove { get; set; }

    // ---- testler
    internal Func<DateTime> Now = () => DateTime.Now;
    internal Func<int> Ticks = () => Environment.TickCount;
    internal Func<Keys> Modifiers = () => Control.ModifierKeys;
    internal Func<Control?> Focused = FieldAccess.Focused;
    internal Func<Form?> Active = () => Form.ActiveForm;
    internal Func<Point> Mouse = () => Cursor.Position;
    /// <summary>Notlar arka planda okunur; testler bekletmeden çalıştırır.</summary>
    internal Func<Func<List<OndaStickyNote>>, Task<List<OndaStickyNote>>> Run = f => Task.Run(f);

    public void Enable(IOndaStickyStore store, Func<string?> user)
    {
        (_store, _user) = (store, user);
        _book.Set(Array.Empty<OndaStickyNote>()); // başka firmanın notları kalmasın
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
        CloseCard();
        Enabled = false;
        Application.RemoveMessageFilter(this);
        Application.Idle -= OnIdle;
        _timer?.Dispose();
        _timer = null;
        _loading = null;
        _hover = null;
        _book.Set(Array.Empty<OndaStickyNote>());
        Changed();
    }

    void Need()
    {
        if (!Enabled) throw new InvalidOperationException("Önce OndaSticky.Enable(...) çağırın.");
    }

    // ---------------- Okuma ----------------

    Task<List<OndaStickyNote>>? _loading;
    int _loadedAt, _loadVersion;
    bool _again, _loadFailed;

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
            if (t.Exception?.GetBaseException() is { } ex) OndaDiagnostics.Report("OndaSticky.Load", ex);
            if (!_loadFailed) OndaToast.Warning(OndaStrings.Current.StickyLoadFailed); // ağ koptuysa her pencerede yinelenmesin
            _loadFailed = true;
            return;
        }
        _loadFailed = false;
        // okurken bu bilgisayarda not yazıldı ya da kaldırıldı: okunan liste eskidir
        if (_again || _loadVersion != _book.Version) { Reload(); return; }
        if (!_book.Set(t.Result)) return;
        _lastFocus = IntPtr.Zero; // üstünde durulan alana not gelmiş olabilir
        Changed();
    }

    /// <summary>Notlar değişti: açık pencerelerdeki köşeler yenilenir.</summary>
    static void Changed()
    {
        foreach (var f in TrailEngine.MyForms()) f.Invalidate(true);
    }

    /// <summary>Form başka kaydı göstermeye başladı: değeri aynı kalan alan kendiliğinden yenilenmez.</summary>
    public static void RecordChanged(Control root)
    {
        if (Live is not { } e) return;
        e._maps.Remove(root);
        e._lastFocus = IntPtr.Zero;
        root.Invalidate(true);
    }

    // ---------------- Yazma ----------------

    public string User => _user()?.Trim() ?? "";

    public bool IsMine(OndaStickyNote n) => User is { Length: > 0 } u && string.Equals(n.Author, u, StringComparison.CurrentCultureIgnoreCase);

    public bool MayRemove(OndaStickyNote n) => CanRemove?.Invoke(n) ?? true;

    public bool Save(OndaStickyNote note)
    {
        try { _store!.Save(note); }
        catch (Exception ex)
        {
            OndaDiagnostics.Report("OndaSticky.Save", ex);
            OndaToast.Error(OndaStrings.Current.StickySaveFailed);
            return false;
        }
        _book.Put(note);
        Changed();
        return true;
    }

    public bool Remove(OndaStickyNote note)
    {
        try { _store!.Remove(note); }
        catch (Exception ex)
        {
            OndaDiagnostics.Report("OndaSticky.Remove", ex);
            OndaToast.Error(OndaStrings.Current.StickySaveFailed);
            return false;
        }
        _book.Remove(note.Id);
        Changed();
        OndaToast.Undo(OndaStrings.Current.StickyRemoved, () => { if (Enabled) Save(note); });
        return true;
    }

    public OndaStickyNote NewNote(StickySpot at, string text, DateTime? until) => new()
    {
        RecordType = at.Type, RecordKey = at.Key, Field = at.Field, Label = at.Label,
        Text = Tidy(text), Author = User, CreatedAt = Now(), Until = until?.Date,
    };

    public static string Tidy(string? text)
    {
        string s = StickyBook.Clean(text).Trim();
        return s.Length > OndaStickyNote.MaxTextLength ? s.Substring(0, OndaStickyNote.MaxTextLength).TrimEnd() : s;
    }

    public OndaStickyNote? Add(object record, string field, string text, DateTime? until)
    {
        Need();
        if (TrailEngine.Current.TypeOf(record) is not { } type || KeyOf(type, record) is not { } key)
            throw new ArgumentException("Kaydın türü OndaSticky.Register ile tanıtılmamış ya da kaydın anahtarı yok.", nameof(record));
        var n = NewNote(new StickySpot { Type = TrailEngine.Current.LinkName(type), Key = key, Field = field.Trim(), Label = field.Trim() }, text, until);
        if (n.Text.Length == 0) throw new ArgumentException("Not boş.", nameof(text));
        return Save(n) ? n.Clone() : null;
    }

    public IReadOnlyList<OndaStickyNote> Notes(object record)
    {
        Need();
        return TrailEngine.Current.TypeOf(record) is { } type && KeyOf(type, record) is { } key
            ? _book.For(TrailEngine.Current.LinkName(type), key, Now()).Select(n => n.Clone()).ToList() : Array.Empty<OndaStickyNote>();
    }

    static string? KeyOf(TrailType type, object record) => LinkText.KeyText(type.Key(record));

    // ---------------- Hangi not hangi alanda ----------------

    /// <summary>Bir formdaki alanların notları. Kısa süre saklanır: her alanın çizimi formu baştan taramasın.</summary>
    sealed class Map
    {
        public object? Record;
        public int Version, At;
        public readonly Dictionary<Control, List<OndaStickyNote>> Fields = new();
    }

    const int MapMs = 500;

    public void SetField(Control c, string name)
    {
        _names.Remove(c);
        if (name.Length > 0) _names.Add(c, name);
    }

    string?[] IdsOf(Control c) => new[]
    {
        _names.TryGetValue(c, out var n) ? n : null,
        c.DataBindings.Count > 0 ? c.DataBindings[0].BindingMemberInfo.BindingField : null,
        c.Name,
    };

    /// <summary>Formdaki alanlar sekme sırasıyla; programın gizledikleri de vardır (Shown: false).</summary>
    static IEnumerable<(Control Field, bool Shown)> Walk(Control root, Func<Control, bool> skip, bool shown = true)
    {
        foreach (var c in root.Controls.Cast<Control>().OrderBy(x => x.TabIndex))
        {
            if (skip(c)) continue;
            // kapalı sekme ve bölüm gizli sayılmaz: kullanıcı oraya gidebilir
            bool own = shown && (root is OndaTabs or OndaAccordion || FieldAccess.ShownItself(c));
            if (c is OndaGrid || TrailEngine.FieldOf(c) == c) yield return (c, own);
            else foreach (var x in Walk(c, skip, own)) yield return x;
        }
    }

    (Map Map, string Type, string Key)? MapFor(Control c)
    {
        var trail = TrailEngine.Current;
        if (trail.OwnerObject(c) is not var (root, type, record) || KeyOf(type, record) is not { } key) return null;
        string name = trail.LinkName(type);
        var notes = _book.For(name, key, Now());
        if (notes.Count == 0) return null;
        if (_maps.TryGetValue(root, out var m) && m.Version == _book.Version && ReferenceEquals(m.Record, record) && unchecked(Ticks() - m.At) is >= 0 and < MapMs)
            return (m, name, key);

        m = new Map { Record = record, Version = _book.Version, At = Ticks() };
        var fields = Walk(root, x => trail.ObjectAt(x) is { } other && !ReferenceEquals(other, record)).Where(f => f.Field is not OndaGrid).ToList();
        var look = fields.Select(f => (IdsOf(f.Field), FieldAccess.LabelOf(f.Field))).ToList();
        foreach (var n in notes)
        {
            int i = StickyBook.Find(n, look);
            // programın gizlediği alanın notu da gizlidir; formda hiç olmayan alanın notu ilk alanda, kendi adıyla durur
            if (i < 0) i = fields.FindIndex(f => f.Shown);
            if (i < 0 || !fields[i].Shown) continue;
            if (!m.Fields.TryGetValue(fields[i].Field, out var list)) m.Fields.Add(fields[i].Field, list = new List<OndaStickyNote>());
            list.Add(n);
        }
        _maps.Remove(root);
        _maps.Add(root, m);
        return (m, name, key);
    }

    /// <summary>Alanda not var mı (çizim sırasında sorulur).</summary>
    public static bool HasNotes(Control c) =>
        Live is { } e && TrailEngine.FieldOf(c) == c && e.MapFor(c) is { } m && m.Map.Fields.ContainsKey(c);

    /// <summary>Sekmenin içindeki alanların notları.</summary>
    public static int CountIn(Control page) =>
        Live is { } e && e.MapFor(page) is { } m ? m.Map.Fields.Where(p => page.Contains(p.Key)).Sum(p => p.Value.Count) : 0;

    /// <summary>Satırın notları, görünen kolonlara dağıtılmış; yoksa null.</summary>
    public static Dictionary<OndaGridColumn, List<OndaStickyNote>>? RowNotes(OndaGrid grid, object item) => Live?.RowOf(grid, item);

    Dictionary<OndaGridColumn, List<OndaStickyNote>>? RowOf(OndaGrid grid, object item)
    {
        var trail = TrailEngine.Current;
        if (trail.TypeOf(item) is not { } type || KeyOf(type, item) is not { } key) return null;
        var notes = _book.For(trail.LinkName(type), key, Now());
        if (notes.Count == 0 || grid.ShownColumns.Count == 0) return null;
        var look = grid.Columns.Select(c => (new string?[] { c.Field }, c.Caption)).ToList();
        Dictionary<OndaGridColumn, List<OndaStickyNote>>? map = null;
        foreach (var n in notes)
        {
            int i = StickyBook.Find(n, look);
            var col = i < 0 ? grid.ShownColumns[0] : grid.Columns[i];
            if (!grid.ShownColumns.Contains(col)) continue;
            map ??= new();
            if (!map.TryGetValue(col, out var list)) map.Add(col, list = new List<OndaStickyNote>());
            list.Add(n);
        }
        return map;
    }

    /// <summary>Yerdeki notlar, yenisi önde.</summary>
    public IReadOnlyList<OndaStickyNote> NotesAt(StickySpot s)
    {
        if (s.Host.IsDisposed || _book.Count == 0) return Array.Empty<OndaStickyNote>();
        if (s.Host is OndaGrid g) return RowOf(g, s.Item!) is { } row && row.TryGetValue(s.Column!, out var l) ? l : Array.Empty<OndaStickyNote>();
        return MapFor(s.Host) is var (m, type, key) && type == s.Type && key == s.Key && m.Fields.TryGetValue(s.Host, out var list)
            ? list : Array.Empty<OndaStickyNote>();
    }

    // ---------------- Yer bulma ----------------

    StickySpot? FieldSpot(Control? field, out bool unsaved)
    {
        unsaved = false;
        if (field == null || TrailEngine.Current.OwnerObject(field) is not var (_, type, record)) return null;
        for (Control? p = field; p != null; p = p.Parent) if (p is IOndaTrailRecord { IsNewRecord: true }) unsaved = true;
        string? key = KeyOf(type, record);
        unsaved |= key == null;
        if (unsaved) return null;
        return new StickySpot
        {
            Host = field, Type = TrailEngine.Current.LinkName(type), Key = key!, Label = FieldAccess.LabelOf(field),
            Field = IdsOf(field).FirstOrDefault(s => !string.IsNullOrEmpty(s)) ?? "",
        };
    }

    static StickySpot? CellSpot(OndaGrid g, object item, OndaGridColumn col, out bool unsaved)
    {
        unsaved = false;
        if (TrailEngine.Current.TypeOf(item) is not { } type) return null;
        if (KeyOf(type, item) is not { } key) { unsaved = true; return null; }
        return new StickySpot { Host = g, Item = item, Column = col, Type = TrailEngine.Current.LinkName(type), Key = key, Field = col.Field, Label = col.Caption };
    }

    /// <summary>Klavyenin üstünde durduğu alan ya da hücre.</summary>
    StickySpot? SpotOf(Control? focus, out bool unsaved)
    {
        unsaved = false;
        for (Control? p = focus; p != null; p = p.Parent)
            if (p is OndaGrid g) return g.CurrentCell() is { } cell ? CellSpot(g, cell.Item, cell.Column, out unsaved) : null;
        return FieldSpot(TrailEngine.FieldOf(focus), out unsaved);
    }

    /// <summary>Penceredeki notlu yerler, sekme sırasıyla.</summary>
    List<StickySpot> SpotsIn(Form form)
    {
        var list = new List<StickySpot>();
        foreach (var (c, shown) in Walk(form, x => x is OndaPage && x.FindForm() is OndaShell sh && x != sh.CurrentPage))
        {
            if (!shown) continue;
            if (c is OndaGrid g)
            {
                foreach (var item in g.FindRows())
                    if (RowOf(g, item) is { } row)
                        foreach (var col in g.ShownColumns) if (row.ContainsKey(col) && CellSpot(g, item, col, out _) is { } cell) list.Add(cell);
            }
            else if (HasNotes(c) && FieldSpot(c, out _) is { } s) list.Add(s);
        }
        return list;
    }
}
