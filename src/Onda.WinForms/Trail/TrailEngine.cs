using System.Runtime.CompilerServices;

namespace Onda;

/// <summary>Gösterdiği kaydı bilen form (<see cref="OndaEditForm{T}"/>).</summary>
internal interface IOndaTrailRecord
{
    object? Record { get; }
    bool IsNewRecord { get; }
}

/// <summary>Tanıtılmış kayıt türü.</summary>
internal sealed record TrailType(Type Type, Type KeyType, string Name, Func<object, object?> Key, Func<object, string?>? Title, Action<object?>? Open);

/// <summary>Bir kaydın kimliği. Tanıtılmış türde anahtar, değilse nesnenin kendisi (zayıf başvuru: kaydı bellekte tutmaz).</summary>
internal sealed class TrailRecord
{
    public TrailType? Type;
    public object? Key;
    public WeakReference<object> Object = null!;
    public string Text = "";

    public bool Is(object? record)
    {
        if (record == null) return false;
        if (Type != null) return Type.Type.IsInstanceOfType(record) && Equals(Type.Key(record), Key);
        return Object.TryGetTarget(out var o) && (ReferenceEquals(o, record) || Equals(o, record));
    }

    public bool Same(TrailRecord? other)
    {
        if (other == null || other.Type?.Type != Type?.Type) return false;
        if (Type != null) return Equals(Key, other.Key);
        return Object.TryGetTarget(out var a) && other.Object.TryGetTarget(out var b) && (ReferenceEquals(a, b) || Equals(a, b));
    }

    public static bool Same(TrailRecord? a, TrailRecord? b) => a == null ? b == null : a.Same(b);
}

/// <summary>
/// <see cref="OndaTrail"/>'in işi: değişiklikleri izler, yerleri saklar, geri götürür (TrailEngine.Go.cs) ve listeyi yönetir (TrailEngine.List.cs).
/// Her arayüz iş parçacığının kendi örneği vardır.
/// </summary>
internal sealed partial class TrailEngine : IMessageFilter
{
    [ThreadStatic] static TrailEngine? _current;
    public static TrailEngine Current => _current ??= new TrailEngine();

    /// <summary>Test: bu iş parçacığını temiz başlatır.</summary>
    internal static TrailEngine Reset()
    {
        _current?.SetEnabled(false);
        return _current = new TrailEngine();
    }

    sealed class Watch(UndoField field)
    {
        public readonly UndoField Field = field;
        public string Text = "";
    }

    sealed class Box { public object? Value; }

    readonly ConditionalWeakTable<Control, Watch> _watched = new();
    readonly ConditionalWeakTable<Control, Box> _records = new();
    readonly ConditionalWeakTable<Control, Box> _ignored = new();
    readonly List<TrailType> _types = new();

    TrailEngine() { History = new TrailHistory<OndaTrailPlace>(SamePlace, 20); }

    public TrailHistory<OndaTrailPlace> History { get; }
    public bool Enabled { get; private set; }
    public Keys Shortcut { get; set; } = Keys.Control | Keys.Shift | Keys.Back;
    public bool ShowValues { get; set; } = true;
    public event EventHandler<OndaRevealEventArgs>? RevealRequested;

    /// <summary>Test: saat.</summary>
    internal Func<DateTime> Now = () => DateTime.Now;

    public void SetEnabled(bool on)
    {
        if (Enabled == on) return;
        Enabled = on;
        if (on) { Application.AddMessageFilter(this); return; }
        Application.RemoveMessageFilter(this);
        Clear();
    }

    public void Clear()
    {
        CloseList();
        StopWaiting();
        History.Clear();
    }

    public void Register(TrailType type)
    {
        // OndaTrail ve OndaLink ayrı ayrı tanıtabilir: sonrakinde verilmeyen, öncekinden kalır
        if (_types.Find(t => t.Type == type.Type && t.KeyType == type.KeyType) is { } old)
            type = type with { Title = type.Title ?? old.Title, Open = type.Open ?? old.Open };
        _types.RemoveAll(t => t.Type == type.Type);
        _types.Add(type);
    }

    public void SetRecord(Control root, object? record)
    {
        _records.Remove(root);
        if (record != null) _records.Add(root, new Box { Value = record });
        StickyEngine.RecordChanged(root);
        StampEngine.RecordChanged(root);
    }

    public void Ignore(Control control)
    {
        if (!_ignored.TryGetValue(control, out _)) _ignored.Add(control, new Box());
    }

    // ---------------- Kullanıcı mı değiştirdi ----------------

    // Değer değişikliği yalnız kullanıcının o alana verdiği girdi işlenirken geldiyse sayılır. Süzgeç iletiyi dağıtılmadan görür:
    // alan o anda izlemeye alınır, böylece pencereleri baştan taramak gerekmez ve eski değer de bilinir.
    Control? _input, _leaving, _leavingBox;

    static bool IsInput(int msg) => msg is >= 0x100 and <= 0x109 or >= 0x201 and <= 0x20E;
    static bool IsMouseDown(int msg) => msg is 0x201 or 0x204 or 0x207 or 0x20B;

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (!Enabled) return false;
        if (!IsInput(m.Msg))
        {
            // basılı tutulan artır/azalt düğmesi zamanlayıcıyla ilerler: düğme bırakılana kadar aynı girdi sayılır
            if (_input != null && Control.MouseButtons == MouseButtons.None) { _input = null; StopLeaving(); }
            return false;
        }
        if (FilterKey(ref m)) return true;
        var target = Control.FromChildHandle(m.HWnd);
        FilterMouse(m.Msg, target);
        // F tuşları ve Alt birleşimleri yazı değil komuttur ("F5: yenile", "F8: sonraki kayıt"): alanı kod doldurur
        bool command = m.Msg is 0x104 or 0x105 || (m.Msg is 0x100 or 0x101 && (int)(long)m.WParam is >= (int)Keys.F1 and <= (int)Keys.F24);
        Touch(command ? null : target, IsMouseDown(m.Msg));
        return false;
    }

    /// <summary>Kullanıcı girdisi bu kontrole gidiyor: değişirse kullanıcının değişikliğidir.</summary>
    internal void Touch(Control? target, bool mouseDown = false)
    {
        _input = FieldOf(target);
        // Açılır listeler ayrı ve odak almayan bir penceredir: içindeki tıklama, odağı tutan alanındır.
        if (_input == null && target?.FindForm() is OndaPopup) _input = FieldOf(FocusedControl());
        // Başka yere tıklayınca eski alan odağı kaybederken yazılanı değere çevirebilir (tarih, sayı). Yalnız odak gidene kadar:
        // sonrasında tıklanan liste satırı aynı alana başka bir kaydı yükleyebilir.
        StopLeaving();
        if (mouseDown && FocusedControl() is { } box && FieldOf(box) is { } old && old != _input)
        {
            (_leaving, _leavingBox) = (old, box);
            box.LostFocus += OnLeft;
        }
        if (_input != null) Observe(_input);
    }

    void OnLeft(object? sender, EventArgs e) => StopLeaving();

    void StopLeaving()
    {
        if (_leavingBox != null) _leavingBox.LostFocus -= OnLeft;
        _leaving = _leavingBox = null;
    }

    static Control? FocusedControl() => FieldAccess.Focused();

    // İzlenebilen giriş kontrolü (kendisi ya da üstü). Tablonun iç kutuları alan değildir; hücreyi tablo haber verir.
    internal static Control? FieldOf(Control? c)
    {
        for (; c != null; c = c.Parent)
        {
            if (c is OndaGrid or OndaTextBox { Kind: OndaInputKind.Password }) return null;
            if (c is OndaTextBox or OndaNumericUpDown or OndaDatePicker or OndaTimePicker or OndaDateRangePicker or OndaLookup
                or OndaCheckableControl or OndaSegmented or OndaRating or OndaTagBox) return c.Parent is OndaGrid ? null : c;
        }
        return null;
    }

    void Observe(Control c)
    {
        if (!_watched.TryGetValue(c, out var w))
        {
            Watch? made = null;
            var field = UndoField.Create(_ => Changed(made!), c);
            if (field == null) return;
            made = w = new Watch(field) { Text = Display(c) };
            _watched.Add(c, w);
            field.Hook();
        }
        // Odak alırken yüklenen değerleri de "önceki değer" say (izleme bu alanı daha önce görmüş olabilir)
        else w.Text = Display(c);
    }

    void Changed(Watch w)
    {
        var c = w.Field.Control;
        string old = w.Text, now = Display(c);
        w.Text = now;
        if (!Enabled || old == now || (c != _input && c != _leaving)) return;
        Record(c, old, now);
    }

    void Record(Control c, string old, string now)
    {
        if (IsIgnored(c)) return;
        var owner = OwnerOf(c);
        string label = LabelOf(c);
        // Adı olmayan kutu arama ya da süzme kutusudur; listede anlatılamaz
        if (label.Length == 0) return;
        Add(new OndaTrailPlace { Field = label, OldText = old, NewText = now, Owner = owner }, c);
    }

    /// <summary>Tablo haber verir: kullanıcı hücreyi değiştirdi.</summary>
    public static void CellEdited(OndaGrid grid, object item, OndaGridColumn col, object? old, object? now)
    {
        if (_current is not { Enabled: true } e || e.IsIgnored(grid)) return;
        string Text(object? v) => v is bool b ? OnOff(b) : grid.TextOf(col, v);
        var row = e.Describe(item);
        if (row.Text.Length == 0) row.Text = grid.TitleOf(item);
        e.Add(new OndaTrailPlace { Field = col.Caption, OldText = Text(old), NewText = Text(now), Owner = e.OwnerOf(grid), Row = row, Column = col.Field }, grid);
    }

    void Add(OndaTrailPlace p, Control target)
    {
        p.Target = new WeakReference<Control>(target);
        p.TargetId = IdOf(target);
        p.Time = Now();
        var page = PageOf(target);
        if (target.FindForm() is OndaShell shell && page != null && shell.Pages.FirstOrDefault(e => e.Page == page) is { } entry)
        {
            p.PageKey = entry.Key;
            p.PageParameter = (page as OndaPage)?.Parameter;
        }
        p.Record = p.Row?.Text is { Length: > 0 } r ? r : p.Owner?.Text is { Length: > 0 } o ? o
            : page is OndaPage { Title.Length: > 0 } op ? op.Title : target.FindForm()?.Text ?? "";
        p.OldText = Short(p.OldText); p.NewText = Short(p.NewText);
        // yazarken her harf aynı yerin sürmesidir: ilk değer korunur
        History.Push(p, (before, last) => { if (last && before.NewText != null) p.OldText = before.OldText; });
    }

    static string? Short(string? s)
    {
        if (s == null) return null;
        s = s.Replace("\r\n", " ").Replace('\n', ' ').Trim();
        return s.Length > 60 ? s.Substring(0, 59) + "…" : s;
    }

    // ---------------- Tanıma ----------------

    bool IsIgnored(Control c)
    {
        for (Control? p = c; p != null; p = p.Parent) if (_ignored.TryGetValue(p, out _)) return true;
        return false;
    }

    /// <summary>Sayfa: kabuğun sayfası olan en üstteki kontrol.</summary>
    static Control? PageOf(Control c)
    {
        if (c.FindForm() is not OndaShell shell) return null;
        for (Control? p = c; p != null; p = p.Parent)
            foreach (var e in shell.Pages) if (e.Page == p) return p;
        return null;
    }

    internal TrailType? TypeOf(object record)
    {
        // EF Core vekil sınıfları türden türer: en yakın tanıtılmış taban kullanılır
        for (var t = record.GetType(); t != null && t != typeof(object); t = t.BaseType)
            if (_types.Find(x => x.Type == t) is { } r) return r;
        return _types.Find(x => x.Type.IsInterface && x.Type.IsInstanceOfType(record));
    }

    TrailRecord Describe(object record)
    {
        var type = TypeOf(record);
        var r = new TrailRecord { Type = type, Object = new WeakReference<object>(record) };
        if (type != null) Name(r, record);
        else if (record is string s) r.Text = s; // kaydı olmayan bölümün adı
        return r;
    }

    static void Name(TrailRecord r, object record)
    {
        r.Key = r.Type!.Key(record);
        var title = r.Type.Title?.Invoke(record);
        if (string.IsNullOrWhiteSpace(title)) title = Convert.ToString(r.Key);
        r.Text = (r.Type.Name + " " + title).Trim();
    }

    /// <summary>Kontrolün içinde bulunduğu formun gösterdiği kayıt.</summary>
    TrailRecord? OwnerOf(Control c)
    {
        for (Control? p = c; p != null; p = p.Parent) if (RecordAt(p) is { } r) return r;
        return null;
    }

    /// <summary>Kontrolün kendisinin gösterdiği kayıt (üstündekilere bakmaz).</summary>
    TrailRecord? RecordAt(Control p)
    {
        if (_records.TryGetValue(p, out var box)) return Describe(box.Value!);
        if (p is IOndaTrailRecord { Record: { } rec })
        {
            var r = Describe(rec);
            if (r.Text.Length == 0) r.Text = p.Text.TrimEnd(' ', '•');
            return r;
        }
        return p is OndaPage { Parameter: { } prm } && TypeOf(prm) != null ? Describe(prm) : null;
    }

    static string LabelOf(Control c) => FieldAccess.LabelOf(c);

    static string IdOf(Control c) => c.GetType().Name + "|" + c.Name + "|" + (c is OndaGrid ? "" : LabelOf(c));

    static string OnOff(bool on) => on ? OndaStrings.Current.TrailOn : OndaStrings.Current.TrailOff;

    static string Display(Control c) => c switch
    {
        OndaCheckableControl ch => OnOff(ch.Checked),
        OndaSegmented s => s.SelectedIndex >= 0 && s.SelectedIndex < s.Items.Length ? s.Items[s.SelectedIndex] : "",
        OndaRating r => r.Value.ToString("0.#"),
        OndaTagBox t => string.Join(", ", t.Tags),
        _ => c.Text,
    };

    static bool SamePlace(OndaTrailPlace a, OndaTrailPlace b)
    {
        if (a.Column != b.Column || a.TargetId != b.TargetId || !TrailRecord.Same(a.Row, b.Row) || !TrailRecord.Same(a.Owner, b.Owner)) return false;
        if (a.PageKey != b.PageKey || !Equals(a.PageParameter, b.PageParameter)) return false;
        // kapanıp yeniden açılan pencere: kontrol başka, kayıt aynı
        if (a.Owner?.Type != null) return true;
        return a.Target.TryGetTarget(out var x) && b.Target.TryGetTarget(out var y) && x == y;
    }

    /// <summary>Kayıt formu kapandı: vazgeçilen değer gösterilmez, hiç kaydedilmemiş yeni kaydın yerleri düşer.</summary>
    public static void EditClosed(Form form, bool saved)
    {
        if (_current is not { Enabled: true } e || form is not IOndaTrailRecord { Record: { } rec } info) return;
        foreach (var p in e.History.Items.ToList())
        {
            if (!p.Target.TryGetTarget(out var t) || t.FindForm() != form) continue;
            if (!saved)
            {
                if (info.IsNewRecord) e.History.Remove(p); else p.OldText = p.NewText = null;
            }
            else if (p.Owner is { Type: not null } o)
            {
                bool own = p.Record == o.Text;
                Name(o, rec); // anahtar kaydederken verilmiş, ad değişmiş olabilir
                if (own) p.Record = o.Text;
            }
        }
    }
}
