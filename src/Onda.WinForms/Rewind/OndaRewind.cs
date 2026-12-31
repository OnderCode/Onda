using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>Geçmişteki bir değer geri getirilmeden önceki bilgi (<see cref="OndaRewind.Restoring"/>).</summary>
public sealed class OndaRestoreEventArgs : CancelEventArgs
{
    /// <summary>Olay bilgisini oluşturur.</summary>
    public OndaRestoreEventArgs(object item, object key, OndaGridColumn column, object? currentValue, object? value)
    {
        Item = item; Key = key; Column = column; CurrentValue = currentValue; Value = value;
    }

    /// <summary>Kayıt.</summary>
    public object Item { get; }
    /// <summary>Kaydın anahtarı.</summary>
    public object Key { get; }
    /// <summary>Kolon.</summary>
    public OndaGridColumn Column { get; }
    /// <summary>Alan adı.</summary>
    public string Field => Column.Field;
    /// <summary>Bugünkü değer.</summary>
    public object? CurrentValue { get; }
    /// <summary>Geri getirilecek değer.</summary>
    public object? Value { get; }
    /// <summary>True yapılırsa tablo hücreye yazmaz: değeri siz yazdınız demektir.</summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Tablonun geçmişini gösteren zaman çubuğu. Çubuk geri çekilince <see cref="OndaGrid"/> o andaki hâline döner: değişen hücreler
/// işaretlenir, sonradan silinen satırlar geri gelir, sonradan eklenenler kaybolur. Sıralama, filtre, arama ve toplamlar da o ana göredir.
/// Geçmişteyken tablo salt okunurdur; Esc bugüne döndürür.
/// </summary>
/// <example>
/// <code>
/// var gecmis = new OndaChangeLog&lt;Urun&gt;(u => u.Id);
/// gecmis.Load(db.Degisiklikler);
/// var sarma = new OndaRewind { Grid = grid, Log = gecmis, Dock = DockStyle.Bottom };
/// </code>
/// </example>
[ToolboxItem(true), DefaultEvent("PositionChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaRewind))]
public partial class OndaRewind : OndaControl, IOndaAccessible
{
    /// <summary>Tek hareketin parlatacağı en çok hücre değişikliği (uzun sıçramada her şey parlamasın).</summary>
    const int MaxGlow = 400;

    OndaGrid? _grid;
    OndaChangeLog? _log;
    ContextMenuStrip? _heldMenu;
    int _pos;               // günlükteki konum; _log.Count = bugün
    int _focus = -1;        // çubukta anlatılan değişiklik
    DateTime _time;         // geçmişteyken gösterilen an
    OndaChange? _anchor;    // konumun hemen solundaki değişiklik (günlük değişince yerini bulmak için)
    string _infoTime = "", _infoText = "";
    readonly Tween _glow = new();
    readonly HashSet<(object key, string field)> _glowing = new();
    readonly Past _past;

    /// <summary>Çubuğu oluşturur; <see cref="Grid"/> ve <see cref="Log"/> verin.</summary>
    public OndaRewind()
    {
        _past = new Past(this);
        TabStop = true;
        Size = new Size(640, 84);
        AccessibleRole = AccessibleRole.Slider;
    }

    /// <summary>Test için değiştirilebilen saat.</summary>
    internal Func<DateTime> Clock = () => DateTime.Now;

    // ---------------- Özellikler ----------------

    /// <summary>Geçmişi gösterilecek tablo.</summary>
    [Category("Onda"), DefaultValue(null)]
    public OndaGrid? Grid
    {
        get => _grid;
        set
        {
            if (_grid == value) return;
            GoToNow();
            if (_grid != null)
            {
                _grid.KeyDown -= GridKeyDown; _grid.MouseUp -= GridMouseUp;
                _grid.CellValueChanged -= GridCellChanged; _grid.Disposed -= GridDisposed;
            }
            _grid = value;
            if (_grid != null)
            {
                _grid.KeyDown += GridKeyDown; _grid.MouseUp += GridMouseUp;
                _grid.CellValueChanged += GridCellChanged; _grid.Disposed += GridDisposed;
            }
            Invalidate();
        }
    }

    /// <summary>Değişiklik günlüğü (<see cref="OndaChangeLog{T}"/>).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaChangeLog? Log
    {
        get => _log;
        set
        {
            if (_log == value) return;
            GoToNow();
            if (_log != null) _log.Changed -= LogChanged;
            _log = value;
            if (_log != null) _log.Changed += LogChanged;
            _pos = _log?.Count ?? 0;
            _viewFrom = _viewTo = null;
            UpdateInfo();
            Invalidate();
        }
    }

    /// <summary>
    /// Tabloda yapılan hücre düzenlemeleri günlüğe kendiliğinden yazılsın mı. Değişiklikleri uygulama kaydedip günlüğe ekliyorsa
    /// kapalı bırakın, yoksa iki kez yazılır.
    /// </summary>
    [Category("Onda"), DefaultValue(false)]
    public bool RecordEdits { get; set; }

    /// <summary>
    /// Geçmişteyken sağ tık menüsünde "Bu değeri geri getir" çıksın mı. Tablo düzenlenebilir değilse yalnız <see cref="Restoring"/>
    /// olayı dinleniyorsa kullanılabilir.
    /// </summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowRestore { get; set; } = true;

    /// <summary>Kaydın çubukta ve ipucunda görünecek adı. Verilmezse ilk metin kolonu kullanılır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, string>? RecordName { get; set; }

    /// <summary>Tablo geçmişteki bir anı mı gösteriyor.</summary>
    [Browsable(false)]
    public bool IsRewound => _log != null && _pos < _log.Count;

    /// <summary>Gösterilen an; bugündeyken null.</summary>
    [Browsable(false)]
    public DateTime? Time => IsRewound ? _time : null;

    /// <summary>Şu an anlatılan değişiklik (son geçilen); bugündeyken null.</summary>
    [Browsable(false)]
    public OndaChange? CurrentChange => IsRewound && _focus >= 0 && _focus < _log!.Count ? _log.Changes[_focus] : null;

    /// <summary>Gösterilen an değişince.</summary>
    public event EventHandler? PositionChanged;

    /// <summary>Bir hücre geçmişteki değerine döndürülmeden önce. İptal edilebilir ya da değer uygulamaca yazılabilir.</summary>
    public event EventHandler<OndaRestoreEventArgs>? Restoring;

    // ---------------- Gezinme ----------------

    bool Usable => _log is { Count: > 0 } && _grid is { IsServerMode: false, IsDisposed: false };

    /// <summary>Tabloyu verilen andaki hâline getirir. O andan sonra değişiklik yoksa bugüne döner.</summary>
    public void GoTo(DateTime time)
    {
        if (!Usable) return;
        if (time.Kind == DateTimeKind.Utc) time = time.ToLocalTime();
        int p = _log!.PositionAt(time);
        MoveTo(p, time, p < _pos ? p : p - 1, false);
    }

    /// <summary>Bugünkü hâle döner; tablo yeniden düzenlenebilir olur.</summary>
    public void GoToNow() { if (IsRewound) MoveTo(_log!.Count, default, -1, false); }

    /// <summary>Bir önceki değişikliğin öncesine gider: o değişikliğin hücresinde eski değer görünür. Başta ise false.</summary>
    public bool GoToPrevious() => Step(-1);

    /// <summary>Bir sonraki değişikliği uygular. Bugündeyse false.</summary>
    public bool GoToNext() => Step(1);

    bool Step(int count)
    {
        if (!Usable) return false;
        int p = MathX.Clamp(_pos + count, 0, _log!.Count);
        if (p == _pos) return false;
        int focus = p < _pos ? p : p - 1;
        MoveTo(p, _log.Changes[focus].Time, focus, true);
        return true;
    }

    /// <summary>Hücrenin bulunulan andan önceki (ya da sonraki) değişikliğine gider; yoksa false.</summary>
    public bool GoToCellChange(object item, OndaGridColumn column, bool previous)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        if (column == null) throw new ArgumentNullException(nameof(column));
        if (!Usable) return false;
        var key = _log!.KeyOf(item);
        int i = previous ? _log.PreviousUpdate(key, column.Field, _pos) : _log.NextUpdate(key, column.Field, _pos);
        if (i < 0) return false;
        MoveTo(previous ? i : i + 1, _log.Changes[i].Time, i, true);
        return true;
    }

    void MoveTo(int pos, DateTime time, int focus, bool reveal)
    {
        var log = _log!;
        int old = _pos;
        bool was = IsRewound;
        _pos = pos; _time = time; _focus = focus;
        _anchor = pos > 0 && pos <= log.Count ? log.Changes[pos - 1] : null;
        bool now = pos >= log.Count;
        if (now) _focus = -1;

        if (old != pos)
        {
            _glowing.Clear();
            int from = Math.Min(old, pos), to = Math.Min(Math.Max(old, pos), log.Count);
            if (to - from <= MaxGlow)
                for (int i = from; i < to; i++)
                    if (log.Changes[i].Kind == OndaChangeKind.Updated) _glowing.Add((log.Changes[i].Key, log.Changes[i].Field.ToUpperInvariant()));
            _glow.Snap(1f);
            _glow.To(0f, 900, OndaMotion.Linear);
            Animate();
        }
        if (_grid is { IsDisposed: false } g)
        {
            if (!was && !now) { _heldMenu = g.ContextMenuStrip; g.ContextMenuStrip = null; }
            if (old != pos || was == now) g.SetPast(now ? null : _past);
            if (now && _heldMenu != null) { g.ContextMenuStrip ??= _heldMenu; _heldMenu = null; }
            if (reveal && CurrentChange is { } c && RowOf(c.Key) is { } row) g.Reveal(row, g.ColumnOf(c.Field));
        }
        KeepInView();
        UpdateInfo();
        Invalidate();
        if (_grid is { IsHandleCreated: true, IsDisposed: false } gg) { gg.Invalidate(); if (_dragging) gg.Update(); } // sürüklerken fare olayları çizimi geciktirmesin
        if (old == pos && was == IsRewound) return;
        PositionChanged?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.ValueChange);
    }

    void LogChanged(object? sender, EventArgs e)
    {
        var log = _log!;
        if (!GridRewound) { _pos = log.Count; UpdateInfo(); Invalidate(); return; }
        // geçmişteyken yeni değişiklik geldi: aynı anda kal
        int p = _anchor == null ? 0 : _pos <= log.Count && _pos > 0 && ReferenceEquals(log.Changes[_pos - 1], _anchor) ? _pos : log.PositionAt(_time);
        MoveTo(Math.Min(p, log.Count), _time, MathX.Clamp(_focus, -1, log.Count - 1), false);
        if (_grid is { IsDisposed: false } g) g.SetPast(IsRewound ? _past : null);
    }

    // Günlük büyüyünce IsRewound yanıltır (konum artık son değildir): önceki durum tablodan okunur.
    bool GridRewound => _grid is { IsRewound: true };

    // ---------------- Geri getirme ----------------

    /// <summary>
    /// Geçmişteyken hücreyi o anki değerine döndürür: bugüne dönülür, değer hücreye yazılır ve <see cref="OndaGrid.CellValueChanged"/> tetiklenir.
    /// Değer zaten aynıysa, satır silinmişse ya da işlem iptal edilirse false.
    /// </summary>
    public bool Restore(object item, OndaGridColumn column)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        if (column == null) throw new ArgumentNullException(nameof(column));
        if (!CanRestore(item, column, out var value)) return false;
        var grid = _grid!;
        var e = new OndaRestoreEventArgs(item, _log!.KeyOf(item)!, column, grid.LiveValue(column, item), value);
        Restoring?.Invoke(this, e);
        if (e.Cancel) return false;
        GoToNow();
        bool done = e.Handled || grid.WriteValue(item, column, value);
        if (e.Handled) grid.RefreshData();
        if (done) { grid.SelectedItem = item; grid.Reveal(item, column); }
        return done;
    }

    bool CanRestore(object item, OndaGridColumn col, out object? value)
    {
        value = null;
        if (!AllowRestore || !IsRewound || _grid == null || _past.IsRemoved(item)) return false;
        if (Restoring == null && !(_grid.AllowEdit && !col.ReadOnly && _grid.CanWrite(col))) return false;
        return _past.TryGetValue(item, col, out value) && !Equals(value, _grid.LiveValue(col, item));
    }

    // ---------------- Tablo olayları ----------------

    void GridCellChanged(object? sender, OndaCellEventArgs e)
    {
        if (RecordEdits && _log != null && _log.KeyOf(e.Item) != null) _log.RecordUpdate(e.Item, e.Column.Field, e.OldValue, e.NewValue);
    }

    void GridDisposed(object? sender, EventArgs e) => _grid = null;

    void GridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (e.Alt && (e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown)) { Step(e.KeyCode == Keys.PageUp ? -1 : 1); Eat(e); }
        else if (!IsRewound) return;
        else if (e.KeyData == Keys.Escape) { GoToNow(); Eat(e); }
        else if ((e.KeyCode == Keys.Apps || (e.Shift && e.KeyCode == Keys.F10)) && _grid!.CurrentCell() is { } cell)
        {
            Eat(e);
            CellMenu(cell.Item, cell.Column).Show(_grid, new Point(cell.Bounds.Left + Dpi(12), cell.Bounds.Bottom));
        }
    }

    static void Eat(KeyEventArgs e) => e.SuppressKeyPress = e.Handled = true;

    void GridMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right || !IsRewound || _grid?.CellAt(e.Location) is not { } cell) return;
        _grid.SelectedItem = cell.Item;
        CellMenu(cell.Item, cell.Column).Show(_grid, e.Location);
    }

    internal OndaContextMenu CellMenu(object item, OndaGridColumn col)
    {
        var s = OndaStrings.Current;
        var m = new OndaContextMenu();
        var key = _log!.KeyOf(item);
        if (AllowRestore)
        {
            bool can = CanRestore(item, col, out var v);
            m.Add(OndaStrings.Format(s.RewindRestoreFormat, Shown(col, can ? v : _grid!.GetValue(col, item))), OndaIcons.Undo, () => Restore(item, col)).Enabled = can;
            m.AddSeparator();
        }
        m.Add(s.RewindCellPrevious, OndaIcons.Back, () => GoToCellChange(item, col, true)).Enabled = _log.PreviousUpdate(key, col.Field, _pos) >= 0;
        m.Add(s.RewindCellNext, OndaIcons.Forward, () => GoToCellChange(item, col, false)).Enabled = _log.NextUpdate(key, col.Field, _pos) >= 0;
        m.AddSeparator();
        m.Add(s.RewindBackToNow, OndaIcons.Clock, GoToNow, "Esc");
        return m;
    }

    // ---------------- Metinler ----------------

    static CultureInfo Cul => CultureInfo.CurrentCulture;

    internal static string TimeText(DateTime t) => t.ToString("d MMMM yyyy ddd HH:mm", Cul);

    string Shown(OndaGridColumn col, object? value)
    {
        var t = _grid!.TextOf(col, value);
        return t.Length == 0 ? OndaStrings.Current.RewindBlank : t;
    }

    object? RowOf(object key)
    {
        if (_grid == null || _log == null) return null;
        foreach (var it in _grid.AllRows) if (key.Equals(_log.KeyOf(it))) return it;
        return null;
    }

    string NameOf(OndaChange c)
    {
        object? row = c.Item ?? RowOf(c.Key);
        if (row == null && _grid != null)
            foreach (var it in _grid.LiveRows) if (c.Key.Equals(_log!.KeyOf(it))) { row = it; break; }
        if (row == null) return Convert.ToString(c.Key, Cul) ?? "";
        if (RecordName != null) return RecordName(row) ?? "";
        var col = _grid?.Columns.FirstOrDefault(x => x.Visible && x.Kind == OndaColumnKind.Text && x.Field.Length > 0);
        return col == null ? Convert.ToString(c.Key, Cul) ?? "" : _grid!.GetText(col, row);
    }

    /// <summary>Değişikliğin tek satırlık anlatımı.</summary>
    internal string Describe(OndaChange c)
    {
        var s = OndaStrings.Current;
        string name = NameOf(c), text;
        if (c.Kind == OndaChangeKind.Added) text = OndaStrings.Format(s.RewindAddedFormat, name);
        else if (c.Kind == OndaChangeKind.Removed) text = OndaStrings.Format(s.RewindRemovedFormat, name);
        else
        {
            var col = _grid?.ColumnOf(c.Field);
            var type = col?.Prop?.PropertyType;
            string Val(object? v) => col != null ? Shown(col, v) : Convert.ToString(v, Cul) is { Length: > 0 } x ? x : s.RewindBlank;
            text = OndaStrings.Format(s.RewindUpdatedFormat, name, col is { Caption.Length: > 0 } ? col.Caption : c.Field, Val(c.OldAs(type)), Val(c.NewAs(type)));
        }
        return c.User.Length > 0 ? c.User + " · " + text : text;
    }

    void UpdateInfo()
    {
        var s = OndaStrings.Current;
        if (IsRewound)
        {
            _infoTime = TimeText(_time);
            _infoText = CurrentChange is { } c ? Describe(c) : "";
        }
        else
        {
            _infoTime = s.RewindNow;
            _infoText = _grid is { IsServerMode: true } ? s.RewindServerMode
                : _log is { Count: > 0 } ? OndaStrings.Format(s.RewindCountFormat, _log.Count.ToString("N0", Cul)) : s.RewindEmpty;
        }
    }

    internal string InfoText => _infoTime + " · " + _infoText;

    // ---------------- Animasyon, temizlik ----------------

    /// <inheritdoc />
    protected override bool OnAnimate()
    {
        if (_glow.Done) return false;
        bool more = _glow.Advance();
        if (!more) _glowing.Clear();
        _grid?.Invalidate();
        return more;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Grid = null;
            if (_log != null) _log.Changed -= LogChanged;
        }
        base.Dispose(disposing);
    }

    // Tablonun geçmişi okuduğu taraf.
    sealed class Past : IOndaGridPast
    {
        readonly OndaRewind _o;
        readonly HashSet<object> _removed = new(ByRef.Instance);
        public Past(OndaRewind o) { _o = o; }

        public DateTime Time => _o._time;

        sealed class ByRef : IEqualityComparer<object>
        {
            public static readonly ByRef Instance = new();
            bool IEqualityComparer<object>.Equals(object? a, object? b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }

        public List<object> Rows(List<object> live)
        {
            var rows = _o._log!.RowsAt(live, _o._pos);
            _removed.Clear();
            _removed.UnionWith(rows);
            _removed.ExceptWith(live);
            return rows;
        }

        public bool TryGetValue(object item, OndaGridColumn col, out object? value)
        {
            value = null;
            var log = _o._log!;
            int i = log.NextUpdate(log.KeyOf(item), col.Field, _o._pos);
            if (i < 0) return false;
            value = log.Changes[i].OldAs(col.Prop?.PropertyType);
            return true;
        }

        public bool IsRemoved(object item) => _removed.Contains(item);

        public float Glow(object item, OndaGridColumn col)
        {
            if (_o._glowing.Count == 0 || _o._log!.KeyOf(item) is not { } key) return 0f;
            return _o._glowing.Contains((key, col.Field.ToUpperInvariant())) ? _o._glow.Value : 0f;
        }

        public bool IsFocus(object item, OndaGridColumn col) =>
            _o.CurrentChange is { Kind: OndaChangeKind.Updated } c && string.Equals(c.Field, col.Field, StringComparison.OrdinalIgnoreCase) && c.Key.Equals(_o._log!.KeyOf(item));

        public string? Tip(object item, OndaGridColumn col)
        {
            var log = _o._log!;
            int i = log.NextUpdate(log.KeyOf(item), col.Field, _o._pos);
            if (i < 0) return null;
            var s = OndaStrings.Current;
            var c = log.Changes[i];
            var grid = _o._grid!;
            string by = OndaStrings.Format(s.RewindChangedByFormat, c.User.Length > 0 ? c.User + ", " + TimeText(c.Time) : TimeText(c.Time));
            return OndaStrings.Format(s.RewindCellFormat, _o.Shown(col, c.OldAs(col.Prop?.PropertyType)), _o.Shown(col, grid.LiveValue(col, item))) + "\n" + by;
        }

        public void Exit() => _o.GoToNow();
    }
}
