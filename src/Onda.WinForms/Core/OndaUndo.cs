using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Form genelinde geri al / yinele: <see cref="Attach"/> kökün altındaki Onda giriş kontrollerinin değişikliklerini
/// bir <see cref="OndaUndoStack"/>'e yazar; Ctrl+Z, Ctrl+Y ve Ctrl+Shift+Z formun her yerinde çalışır.
/// <code>
/// var session = OndaUndo.Attach(this);
/// OndaUndo.BindButtons(undoButton, redoButton, session.Stack);
/// </code>
/// </summary>
public static class OndaUndo
{
    /// <summary>
    /// <paramref name="root"/> altındaki OndaTextBox, OndaNumericUpDown, OndaDatePicker, OndaTimePicker, OndaDateRangePicker,
    /// OndaLookup/OndaComboBox, OndaCheckBox/OndaSwitch/OndaRadio, OndaSegmented, OndaTagBox ve OndaRating değişikliklerini kaydeder.
    /// Sonradan eklenen kontroller de izlenir. <paramref name="stack"/> verilmezse yeni bir yığın kurulur.
    /// </summary>
    public static OndaUndoSession Attach(Control root, OndaUndoStack? stack = null)
        => new OndaUndoSession(root ?? throw new ArgumentNullException(nameof(root)), stack ?? new OndaUndoStack());

    /// <summary>Düğmeleri yığına bağlar: tıklayınca geri al / yinele; <c>CanUndo</c>/<c>CanRedo</c>'ya göre etkin ya da pasif olur. Bağı kaldırmak için dönen nesneyi kapatın.</summary>
    public static IDisposable BindButtons(OndaButton undoButton, OndaButton redoButton, OndaUndoStack stack)
    {
        if (undoButton == null) throw new ArgumentNullException(nameof(undoButton));
        if (redoButton == null) throw new ArgumentNullException(nameof(redoButton));
        if (stack == null) throw new ArgumentNullException(nameof(stack));
        void Sync()
        {
            if (!undoButton.IsDisposed) undoButton.Enabled = stack.CanUndo;
            if (!redoButton.IsDisposed) redoButton.Enabled = stack.CanRedo;
        }
        EventHandler onUndo = (_, _) => stack.Undo();
        EventHandler onRedo = (_, _) => stack.Redo();
        EventHandler onChanged = (_, _) => Sync();
        undoButton.Click += onUndo;
        redoButton.Click += onRedo;
        stack.Changed += onChanged;
        Sync();
        return new Unbinder(() =>
        {
            undoButton.Click -= onUndo;
            redoButton.Click -= onRedo;
            stack.Changed -= onChanged;
        });
    }

    /// <summary>Araç çubuğu düğmeleri için <see cref="BindButtons(OndaButton, OndaButton, OndaUndoStack)"/>; ipucu yığının "Geri al: …" metnini gösterir.</summary>
    public static IDisposable BindButtons(OndaToolbarButton undoButton, OndaToolbarButton redoButton, OndaUndoStack stack)
    {
        if (undoButton == null) throw new ArgumentNullException(nameof(undoButton));
        if (redoButton == null) throw new ArgumentNullException(nameof(redoButton));
        if (stack == null) throw new ArgumentNullException(nameof(stack));
        void Sync()
        {
            undoButton.Enabled = stack.CanUndo;
            redoButton.Enabled = stack.CanRedo;
            undoButton.Hint = stack.UndoText;
            redoButton.Hint = stack.RedoText;
        }
        EventHandler onUndo = (_, _) => stack.Undo();
        EventHandler onRedo = (_, _) => stack.Redo();
        EventHandler onChanged = (_, _) => Sync();
        undoButton.Click += onUndo;
        redoButton.Click += onRedo;
        stack.Changed += onChanged;
        Sync();
        return new Unbinder(() =>
        {
            undoButton.Click -= onUndo;
            redoButton.Click -= onRedo;
            stack.Changed -= onChanged;
        });
    }

    sealed class Unbinder(Action undo) : IDisposable
    {
        Action? _undo = undo;
        public void Dispose() { var u = _undo; _undo = null; u?.Invoke(); }
    }
}

/// <summary>
/// <see cref="OndaUndo.Attach"/> oturumu: izlenen kontroller, kısayol tuşları ve yığın. Kapatınca (Dispose) izleme ve kısayollar kalkar.
/// </summary>
public sealed class OndaUndoSession : IDisposable, IMessageFilter
{
    const int WM_KEYDOWN = 0x0100;

    readonly Dictionary<Control, UndoField> _fields = new();
    readonly HashSet<Control> _hooked = new();
    int _suppress, _writing;
    bool _disposed, _filterOn;

    internal OndaUndoSession(Control root, OndaUndoStack stack)
    {
        Root = root;
        Stack = stack;
        Scan(root);
        Application.AddMessageFilter(this);
        _filterOn = true;
    }

    /// <summary>Değişikliklerin yazıldığı yığın.</summary>
    public OndaUndoStack Stack { get; }

    /// <summary>İzlenen kök.</summary>
    public Control Root { get; }

    /// <summary>False iken değişiklikler kaydedilmez (kısayollar yine çalışır).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Şu an izlenen giriş kontrolü sayısı.</summary>
    public int TrackedCount => _fields.Count;

    /// <summary>
    /// Dönen nesne kapatılana kadar yapılan değişiklikler (örn. koddan değer yükleme) geçmişe yazılmaz;
    /// kapanınca kontrollerin güncel değerleri başlangıç sayılır.
    /// </summary>
    public IDisposable Suppress()
    {
        _suppress++;
        return new Releaser(() => { if (_suppress > 0) _suppress--; if (_suppress == 0) Sync(); });
    }

    /// <summary>Bütün kontrollerin güncel değerini "önceki değer" olarak alır (değerleri koddan yükledikten sonra çağırın).</summary>
    public void Sync()
    {
        foreach (var f in _fields.Values) f.Last = f.Read();
    }

    /// <summary>Kökün altında sonradan eklenen kontrolleri de izlemeye alır (kendiliğinden yapılır; yalnız gerekirse çağırın).</summary>
    public void Rescan() => Scan(Root);

    /// <summary>Ctrl+Z geri alır; Ctrl+Y ve Ctrl+Shift+Z yineler. Tuş bu kısayollardan biriyse true (tüketildi).</summary>
    internal bool HandleShortcut(Keys keyData, Control? focused = null)
    {
        if (_disposed) return false;
        var key = keyData & Keys.KeyCode;
        bool ctrl = (keyData & Keys.Control) != 0, shift = (keyData & Keys.Shift) != 0, alt = (keyData & Keys.Alt) != 0;
        if (!ctrl || alt) return false;
        bool undo = key == Keys.Z && !shift, redo = key == Keys.Y || (key == Keys.Z && shift);
        if (!undo && !redo) return false;
        if (focused != null && !ShouldHandle(focused)) return false;
        if (undo) Stack.Undo(); else Stack.Redo();
        return true;
    }

    // Bazı kontrollerin kendi geri alması var; onlara karışma.
    static bool ShouldHandle(Control focused)
    {
        for (Control? c = focused; c != null; c = c.Parent)
        {
            if (c is OndaSignaturePad) return false;
            if (c is OndaGrid g) return !g.IsInlineEditing || !(focused is TextBoxBase);
            if (c is OndaInputBase || c is OndaTagBox) return true;
        }
        // Onda dışı düz metin kutuları (TextBox, RichTextBox) kendi geri almasını korur
        return !(focused is TextBoxBase);
    }

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (_disposed || m.Msg != WM_KEYDOWN) return false;
        var key = (Keys)(int)(long)m.WParam;
        if (key != Keys.Z && key != Keys.Y) return false;
        var mods = Control.ModifierKeys;
        if ((mods & Keys.Control) == 0) return false;
        var target = Control.FromChildHandle(m.HWnd);
        if (target == null || (target != Root && !Root.Contains(target))) return false;
        if (!(target.FindForm() is { } form) || form != Form.ActiveForm) return false;
        return HandleShortcut(key | mods, target);
    }

    // ---------------- İzleme ----------------

    void Scan(Control c)
    {
        if (_disposed) return;
        if (_hooked.Add(c))
        {
            c.ControlAdded += OnControlAdded;
            c.ControlRemoved += OnControlRemoved;
            c.Disposed += OnControlDisposed;
        }
        if (!_fields.ContainsKey(c) && UndoField.Create(Changed, c) is { } f)
        {
            _fields[c] = f;
            f.Last = f.Read();
            f.Hook();
        }
        foreach (Control child in c.Controls) Scan(child);
    }

    void OnControlAdded(object? sender, ControlEventArgs e) => Scan(e.Control!);

    void OnControlRemoved(object? sender, ControlEventArgs e) => Forget(e.Control!);

    void OnControlDisposed(object? sender, EventArgs e)
    {
        if (sender is Control c) ForgetOne(c);
    }

    void Forget(Control c)
    {
        ForgetOne(c);
        foreach (Control child in c.Controls) Forget(child);
    }

    void ForgetOne(Control c)
    {
        if (_hooked.Remove(c))
        {
            c.ControlAdded -= OnControlAdded;
            c.ControlRemoved -= OnControlRemoved;
            c.Disposed -= OnControlDisposed;
        }
        if (_fields.TryGetValue(c, out var f)) { f.Unhook(); _fields.Remove(c); }
    }

    internal void Changed(UndoField f)
    {
        var now = f.Read();
        if (_disposed || !Enabled || _suppress > 0 || _writing > 0 || Stack.IsApplying) { f.Last = now; return; }
        if (f.Same(f.Last, now)) return;
        var cmd = new FieldChange(this, f, f.Last, now);
        f.Last = now;
        Stack.Record(cmd);
    }

    internal void Write(UndoField f, object? value)
    {
        _writing++;
        try { f.Write(value); }
        finally { _writing--; }
        f.Last = f.Read();
        if (!_disposed) Reveal(f.Control);
    }

    void Reveal(Control c)
    {
        if (c.IsDisposed || !c.IsHandleCreated) return;
        for (Control? p = c.Parent; p != null; p = p.Parent)
            if (p is ScrollableControl sc && sc.AutoScroll) sc.ScrollControlIntoView(c);
        if (!c.Visible) return;
        if (c is OndaInputBase ib) ib.FocusInput(); else c.Focus();
        UndoFlash.Show(c);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_filterOn) Application.RemoveMessageFilter(this);
        _filterOn = false;
        foreach (var f in _fields.Values) f.Unhook();
        _fields.Clear();
        foreach (var c in _hooked)
        {
            c.ControlAdded -= OnControlAdded;
            c.ControlRemoved -= OnControlRemoved;
            c.Disposed -= OnControlDisposed;
        }
        _hooked.Clear();
    }

    sealed class Releaser(Action release) : IDisposable
    {
        Action? _r = release;
        public void Dispose() { var r = _r; _r = null; r?.Invoke(); }
    }

    // Bir alanın değişikliği; yazı alanlarında ardışık değişiklikler tek adımda birleşir.
    sealed class FieldChange : IOndaMergeableUndoable
    {
        readonly OndaUndoSession _s;
        readonly UndoField _f;
        readonly object? _old;
        object? _new;

        public FieldChange(OndaUndoSession s, UndoField f, object? old, object? @new) { _s = s; _f = f; _old = old; _new = @new; Name = string.Format(OndaStrings.Current.UndoChangeFormat, f.Label); }

        public string Name { get; }
        public void Undo() => _s.Write(_f, _old);
        public void Redo() => _s.Write(_f, _new);

        public bool TryMerge(IOndaUndoable next)
        {
            if (!_f.Mergeable || !(next is FieldChange n) || !ReferenceEquals(n._f, _f)) return false;
            _new = n._new;
            return true;
        }
    }
}

/// <summary>Bir giriş kontrolünün değerini okuma/yazma/izleme bağdaştırıcısı.</summary>
internal sealed class UndoField
{
    readonly Action<UndoField> _changed;
    readonly Func<object?> _read;
    readonly Action<object?> _write;
    readonly Action<EventHandler> _add, _remove;
    readonly Func<object?, object?, bool>? _same;
    readonly EventHandler _handler;
    bool _hooked;

    UndoField(Action<UndoField> changed, Control control, Func<object?> read, Action<object?> write,
        Action<EventHandler> add, Action<EventHandler> remove, bool mergeable, Func<object?, object?, bool>? same = null)
    {
        _changed = changed; Control = control; _read = read; _write = write; _add = add; _remove = remove;
        Mergeable = mergeable; _same = same;
        _handler = (_, _) => _changed(this);
    }

    public Control Control { get; }
    public bool Mergeable { get; }
    public object? Last { get; set; }

    public object? Read() => _read();
    public void Write(object? v) => _write(v);
    public bool Same(object? a, object? b) => _same != null ? _same(a, b) : Equals(a, b);

    public void Hook() { if (!_hooked) { _add(_handler); _hooked = true; } }
    public void Unhook() { if (_hooked) { _remove(_handler); _hooked = false; } }

    /// <summary>Alanın başlığı: giriş başlığı, onay kutusu metni, erişilebilir ad ya da kontrol adı.</summary>
    public string Label
    {
        get
        {
            string s = Control switch
            {
                OndaInputBase ib => ib.Label,
                OndaCheckableControl cb => cb.Text,
                _ => "",
            };
            if (string.IsNullOrWhiteSpace(s)) s = Control.AccessibleName ?? "";
            if (string.IsNullOrWhiteSpace(s)) s = Control.Name;
            if (string.IsNullOrWhiteSpace(s)) s = Control.GetType().Name;
            return s.Trim();
        }
    }

    static bool SameTags(object? a, object? b)
    {
        var x = a as string[]; var y = b as string[];
        if (x == null || y == null || x.Length != y.Length) return false;
        for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
        return true;
    }

    internal static UndoField? Create(Action<UndoField> s, Control c)
    {
        switch (c)
        {
            case OndaTextBox t when t.Kind != OndaInputKind.Password:
                return new UndoField(s, c, () => t.Text, v => t.Text = (string?)v ?? "", h => t.TextChanged += h, h => t.TextChanged -= h, true);
            case OndaNumericUpDown n:
                return new UndoField(s, c, () => n.Value, v => n.Value = (decimal?)v, h => n.ValueChanged += h, h => n.ValueChanged -= h, true);
            case OndaDatePicker d:
                return new UndoField(s, c, () => d.Value, v => d.Value = (DateTime?)v, h => d.ValueChanged += h, h => d.ValueChanged -= h, false);
            case OndaTimePicker tp:
                return new UndoField(s, c, () => tp.Value, v => tp.Value = (TimeSpan?)v, h => tp.ValueChanged += h, h => tp.ValueChanged -= h, false);
            case OndaDateRangePicker r:
                return new UndoField(s, c, () => (r.Start, r.End), v => { var (a, b) = ((DateTime?, DateTime?))v!; r.SetRange(a, b); }, h => r.RangeChanged += h, h => r.RangeChanged -= h, false);
            case OndaLookup l:
                return new UndoField(s, c, () => l.SelectedItem, v => l.SelectedItem = v, h => l.SelectedValueChanged += h, h => l.SelectedValueChanged -= h, false);
            case OndaCheckableControl cb:
                return new UndoField(s, c, () => cb.Checked, v => cb.Checked = (bool)v!, h => cb.CheckedChanged += h, h => cb.CheckedChanged -= h, false);
            case OndaSegmented sg:
                return new UndoField(s, c, () => sg.SelectedIndex, v => sg.SelectedIndex = (int)v!, h => sg.SelectedIndexChanged += h, h => sg.SelectedIndexChanged -= h, false);
            case OndaRating rt:
                return new UndoField(s, c, () => rt.Value, v => rt.Value = (float)v!, h => rt.ValueChanged += h, h => rt.ValueChanged -= h, false);
            case OndaTagBox tb:
                return new UndoField(s, c, () => tb.Tags.ToArray(), v => tb.SetTags((string[])v!), h => tb.TagsChanged += h, h => tb.TagsChanged -= h, false, SameTags);
            default:
                return null;
        }
    }
}

/// <summary>Geri alınan alanın çevresinde kısa süre sönen vurgu halkası (yalnız hareket açıkken).</summary>
static class UndoFlash
{
    const int DurationMs = 520;

    sealed class Item
    {
        public Control Control = null!;
        /// <summary>Kontrolün içinde vurgulanacak yer (tablo hücresi); null: kontrolün kendisi.</summary>
        public Rectangle? Inner;
        public int Elapsed;
    }

    // Arayüz iş parçacığına özel: başka iş parçacığının penceresine çizmek (Update) onu bekletir
    [ThreadStatic] static List<Item>? _active;
    static List<Item> Active => _active ??= new List<Item>();
    [ThreadStatic] static System.Windows.Forms.Timer? _timer;

    public static void Show(Control c, Rectangle? inner = null)
    {
        if (!OndaMotion.On || c.Parent == null || !c.IsHandleCreated) return;
        Active.RemoveAll(i => ReferenceEquals(i.Control, c));
        Active.Add(new Item { Control = c, Inner = inner });
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = 15 };
            _timer.Tick += (_, _) => Step(OndaMotion.FrameMs);
        }
        if (!_timer.Enabled) _timer.Start();
    }

    static Rectangle Area(Control c) => Rectangle.Inflate(c.Bounds, OndaDpi.ScaleFor(4, c.DeviceDpi), OndaDpi.ScaleFor(4, c.DeviceDpi));

    internal static void Step(int ms)
    {
        foreach (var it in Active.ToArray())
        {
            var c = it.Control;
            var parent = it.Inner != null ? c : c.Parent;
            if (c.IsDisposed || parent == null || parent.IsDisposed || !parent.IsHandleCreated) { Active.Remove(it); continue; }
            it.Elapsed += ms;
            var area = it.Inner ?? Area(c);
            // kalem kenarın bir piksel dışına da taşar; o piksel yenilenmezse çizgi ekranda kalır
            parent.Invalidate(Rectangle.Inflate(area, 2, 2), true);
            if (it.Elapsed >= DurationMs) { Active.Remove(it); parent.Update(); continue; }
            parent.Update();
            float t = (float)it.Elapsed / DurationMs;
            int alpha = (int)(170 * (1 - OndaMotion.EaseOut(t)));
            try
            {
                using var g = parent.CreateGraphics();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(ColorX.Alpha(OndaTheme.Accent, alpha), Math.Max(2f, OndaDpi.ScaleFor(2, c.DeviceDpi)));
                using var path = RoundRect(Rectangle.Inflate(area, -1, -1), OndaDpi.ScaleFor(OndaTheme.Radius + 3, c.DeviceDpi));
                g.DrawPath(pen, path);
            }
            catch (ObjectDisposedException) { Active.Remove(it); }
        }
        if (Active.Count == 0) _timer?.Stop();
    }

    static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
