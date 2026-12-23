using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace Onda;

/// <summary>Bağlam menüsü öğesi: normal, ayırıcı, başlık, onaylı, alt menülü ya da tehlikeli.</summary>
public sealed class OndaContextMenuItem
{
    bool _sep, _header;

    public OndaContextMenuItem() { }

    public OndaContextMenuItem(string text, string icon = "", Action? onClick = null, string shortcut = "")
    {
        Text = text ?? ""; Icon = icon ?? ""; Shortcut = shortcut ?? "";
        if (onClick != null) Click += (_, _) => onClick();
    }

    /// <summary>Ayırıcı çizgi öğesi.</summary>
    public static OndaContextMenuItem Separator() => new() { _sep = true };
    /// <summary>Soluk küçük başlık öğesi.</summary>
    public static OndaContextMenuItem Header(string text) => new() { _header = true, Text = text ?? "" };

    /// <summary>Öğenin yazısı.</summary>
    public string Text { get; set; } = "";
    /// <summary>Segoe Fluent/MDL2 ikon glifi.</summary>
    public string Icon { get; set; } = "";
    /// <summary>Sağda gösterilen kısayol metni (örn. "Ctrl+C").</summary>
    public string Shortcut { get; set; } = "";
    /// <summary>Öğe seçilebilir mi; false ise soluk çizilir.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Solda onay işareti gösterir.</summary>
    public bool Checked { get; set; }
    /// <summary>Tıklanınca <see cref="Checked"/> değerini tersler.</summary>
    public bool CheckOnClick { get; set; }
    /// <summary>Tehlikeli işlem (Sil gibi): Danger renginde çizilir.</summary>
    public bool Danger { get; set; }
    /// <summary>Öğeye iliştirilen serbest veri.</summary>
    public object? Tag { get; set; }
    /// <summary>Öğe ayırıcı çizgi mi.</summary>
    public bool IsSeparator => _sep;
    /// <summary>Öğe başlık mı.</summary>
    public bool IsHeader => _header;
    /// <summary>Alt menü öğeleri; doluysa öğe ▸ ile alt menü açar.</summary>
    public Collection<OndaContextMenuItem> SubItems { get; } = new();

    /// <summary>Öğe çalıştırılınca.</summary>
    public event EventHandler? Click;

    internal void RaiseClick()
    {
        if (CheckOnClick) Checked = !Checked;
        Click?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Menü öğesi tıklama verisi.</summary>
public sealed class OndaContextMenuItemEventArgs : EventArgs
{
    public OndaContextMenuItemEventArgs(OndaContextMenuItem item) { Item = item; }
    public OndaContextMenuItem Item { get; }
}

/// <summary>
/// Web uygulamalarındaki gibi sağ tık / düğme menüsü: ikon, kısayol metni, başlık, onay işareti,
/// alt menü, tehlikeli öğe, açılış animasyonu ve tam klavye kullanımı (↑↓ → ← Enter Esc, harfle atlama).
/// </summary>
public sealed class OndaContextMenu : IMessageFilter
{
    const int HoverOpenMs = 200, AnimMs = 130;
    [ThreadStatic] static OndaContextMenu? _current;   // her arayüz iş parçacığının kendi açık menüsü
    static readonly ConditionalWeakTable<Control, AttachInfo> Attached = new();

    readonly List<OndaMenuLevel> _levels = new();
    OndaMenuNavigator? _nav;
    Control? _owner;
    Form? _hooked;
    int _dpi = 96;
    System.Windows.Forms.Timer? _hoverTimer, _animTimer;
    int _pendDepth = -1, _pendIdx = -1;

    /// <summary>Menü öğeleri.</summary>
    public Collection<OndaContextMenuItem> Items { get; } = new();

    /// <summary>Açılış animasyonu (fade + 4 px kayma).</summary>
    public bool Animated { get; set; } = true;

    /// <summary>Bir öğe çalıştırıldığında (menü kapandıktan sonra).</summary>
    public event EventHandler<OndaContextMenuItemEventArgs>? ItemClicked;
    /// <summary>Menü açılınca.</summary>
    public event EventHandler? Opened;
    /// <summary>Menü kapanınca.</summary>
    public event EventHandler? Closed;

    /// <summary>Menü şu an açık mı.</summary>
    public bool IsOpen => _nav != null;

    /// <summary>Menüye öğe ekler; <paramref name="onClick"/> öğe seçilince çalışır, <paramref name="shortcut"/> sağda gösterilen kısayol metnidir.</summary>
    public OndaContextMenuItem Add(string text, string icon = "", Action? onClick = null, string shortcut = "")
    {
        var it = new OndaContextMenuItem(text, icon, onClick, shortcut);
        Items.Add(it);
        return it;
    }

    /// <summary>Kısayolu <see cref="Keys"/> olarak verilen öğe ekler (metin <see cref="OndaActions.KeyText"/> ile üretilir).</summary>
    public OndaContextMenuItem AddKeyed(string text, string icon, Action? onClick, Keys shortcut)
        => Add(text, icon, onClick, OndaActions.KeyText(shortcut));

    /// <summary>Alt menülü öğe ekler; alt öğeleri dönen öğenin SubItems koleksiyonuna ekleyin.</summary>
    public OndaContextMenuItem AddSubMenu(string text, string icon = "")
    {
        var it = new OndaContextMenuItem(text, icon);
        Items.Add(it);
        return it;
    }

    /// <summary>Ayırıcı çizgi ekler.</summary>
    public OndaContextMenuItem AddSeparator() { var s = OndaContextMenuItem.Separator(); Items.Add(s); return s; }
    /// <summary>Soluk küçük başlık öğesi ekler.</summary>
    public OndaContextMenuItem AddHeader(string text) { var h = OndaContextMenuItem.Header(text); Items.Add(h); return h; }

    // ---------------- Açma ----------------

    /// <summary>Kontrolün istemci koordinatındaki noktada açar.</summary>
    public void Show(Control owner, Point clientPoint)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        Open(owner, owner.PointToScreen(clientPoint), Rectangle.Empty, false, false);
    }

    /// <summary>Ekran koordinatındaki noktada açar.</summary>
    public void Show(Point screenPoint) => Open(null, screenPoint, Rectangle.Empty, false, false);

    /// <summary>Kontrolün istemci alanındaki bir dikdörtgenin (düğme) altında açar.</summary>
    public void ShowBelow(Control owner, Rectangle anchor)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        Open(owner, Point.Empty, owner.RectangleToScreen(anchor), true, false);
    }

    internal void OpenBelow(Control owner, Rectangle anchor, bool selectFirst)
        => Open(owner, Point.Empty, owner.RectangleToScreen(anchor), true, selectFirst);

    /// <summary>Kontrolde sağ tık (ve Menü tuşu / Shift+F10) ile menü açar; her seferinde yeni menü üretilir.</summary>
    public static void Attach(Control control, Func<OndaContextMenu> factory)
    {
        if (control == null) throw new ArgumentNullException(nameof(control));
        if (factory == null) throw new ArgumentNullException(nameof(factory));
        Detach(control);
        Attached.Add(control, new AttachInfo(control, factory));
    }

    /// <summary><see cref="Attach"/> ile bağlanan menüyü kaldırır.</summary>
    public static void Detach(Control control)
    {
        if (Attached.TryGetValue(control, out var info)) { info.Dispose(); Attached.Remove(control); }
    }

    sealed class AttachInfo : IDisposable
    {
        readonly Control _c;
        readonly Func<OndaContextMenu> _f;
        public AttachInfo(Control c, Func<OndaContextMenu> f)
        {
            _c = c; _f = f;
            c.MouseUp += OnUp; c.KeyDown += OnKey;
        }
        // tablo geçmişi gösterirken bugünkü kayda işlem yapan menü açılmaz; OndaRewind kendi menüsünü gösterir
        bool Rewound => _c is OndaGrid { IsRewound: true };
        void OnUp(object? s, MouseEventArgs e) { if (e.Button == MouseButtons.Right && !Rewound) _f()?.Show(_c, e.Location); }
        void OnKey(object? s, KeyEventArgs e)
        {
            if (!Rewound && (e.KeyCode == Keys.Apps || (e.Shift && e.KeyCode == Keys.F10)))
            {
                e.Handled = true;
                _f()?.Show(_c, new Point(_c.Width / 2, _c.Height / 2));
            }
        }
        public void Dispose() { _c.MouseUp -= OnUp; _c.KeyDown -= OnKey; }
    }

    int S(int px) => OndaDpi.ScaleFor(px, _dpi);

    void Open(Control? owner, Point screenPt, Rectangle anchorScreen, bool below, bool selectFirst)
    {
        Close();
        _current?.Close();
        if (!Items.Any(i => !i.IsSeparator && !i.IsHeader)) return;
        _owner = owner;
        _dpi = owner?.DeviceDpi ?? Form.ActiveForm?.DeviceDpi ?? 96;
        _nav = new OndaMenuNavigator(Items);
        if (selectFirst) _nav.First();

        var lvl = MakeLevel(Items, 0);
        var wa = Screen.FromPoint(below ? anchorScreen.Location : screenPt).WorkingArea;
        var size = lvl.Panel.MenuSize;
        var pl = below ? OndaMenuPlacement.Below(size, anchorScreen, wa, S(4)) : OndaMenuPlacement.AtPoint(size, screenPt, wa);
        Present(lvl, pl);
        lvl.Panel.SetSelected(_nav.Index);

        _current = this;
        Application.AddMessageFilter(this);
        _hooked = owner?.FindForm() ?? Form.ActiveForm;
        if (_hooked != null) { _hooked.Deactivate += OwnerChanged; _hooked.Move += OwnerChanged; _hooked.Resize += OwnerChanged; }
        Opened?.Invoke(this, EventArgs.Empty);
    }

    OndaMenuLevel MakeLevel(IList<OndaContextMenuItem> items, int depth)
    {
        var panel = new OndaMenuPanel(this, items, depth, _dpi);
        var lvl = new OndaMenuLevel { Panel = panel, Window = new OndaMenuWindow(panel) };
        _levels.Add(lvl);
        return lvl;
    }

    void Present(OndaMenuLevel lvl, MenuPlacement pl)
    {
        lvl.End = pl.Bounds.Location;
        int d = S(4);
        lvl.Offset = lvl.Panel.Depth == 0 ? new Point(0, pl.Up ? d : -d) : new Point(pl.Left ? d : -d, 0);
        var owner = _owner?.FindForm() ?? Form.ActiveForm;
        if (Animated)
        {
            lvl.Window.Opacity = 0;
            var b = pl.Bounds; b.Offset(lvl.Offset);
            lvl.Window.Present(b, owner);
            lvl.Window.Location = new Point(lvl.End.X + lvl.Offset.X, lvl.End.Y + lvl.Offset.Y);
            lvl.Clock.Restart();
            lvl.Animating = true;
            _animTimer ??= MakeTimer(15, AnimTick);
            _animTimer.Start();
        }
        else lvl.Window.Present(pl.Bounds, owner);
    }

    System.Windows.Forms.Timer MakeTimer(int ms, EventHandler tick)
    {
        var t = new System.Windows.Forms.Timer { Interval = ms };
        t.Tick += tick;
        return t;
    }

    void AnimTick(object? s, EventArgs e)
    {
        bool more = false;
        foreach (var l in _levels)
        {
            if (!l.Animating) continue;
            float t = Math.Min(1f, l.Clock.ElapsedMilliseconds / (float)AnimMs);
            float k = Animator.EaseOut(t);
            if (t >= 1f)
            {
                l.Animating = false;
                l.Window.Location = l.End;
                l.Window.Opacity = 1;
                continue;
            }
            more = true;
            l.Window.Opacity = k;
            l.Window.Location = new Point(l.End.X + (int)Math.Round(l.Offset.X * (1 - k)), l.End.Y + (int)Math.Round(l.Offset.Y * (1 - k)));
        }
        if (!more) _animTimer?.Stop();
    }

    // ---------------- Durum eşitleme ----------------

    void Sync()
    {
        if (_nav == null) return;
        while (_levels.Count > _nav.Depth)
        {
            var l = _levels[_levels.Count - 1];
            _levels.RemoveAt(_levels.Count - 1);
            l.Window.Hide(); l.Window.Dispose();
        }
        for (int d = _levels.Count; d < _nav.Depth; d++)
        {
            var parent = _levels[d - 1];
            var lvl = MakeLevel(_nav.ItemsAt(d), d);
            var row = parent.Panel.RectangleToScreen(parent.Panel.RowRect(_nav.IndexAt(d - 1)));
            var pr = parent.Window.Bounds;
            var wa = Screen.FromRectangle(pr).WorkingArea;
            Present(lvl, OndaMenuPlacement.Side(lvl.Panel.MenuSize, row, pr, wa, S(2), S(5)));
        }
        for (int d = 0; d < _levels.Count; d++) _levels[d].Panel.SetSelected(_nav.IndexAt(d));
    }

    internal int OpenLevelCount => _levels.Count;
    internal OndaMenuNavigator? Navigator => _nav;

    // ---------------- Fare ----------------

    internal void OnPanelHover(int depth, int idx)
    {
        if (_nav == null || depth >= _nav.Depth) return;
        if (depth == _nav.Depth - 1 && _nav.IndexAt(depth) == idx) return;
        if (depth < _nav.Depth - 1 && _nav.IndexAt(depth) == idx) return; // alt menüsü açık ana öğe
        _nav.SetIndex(depth, idx);
        Sync();
        StopHover();
        if (OndaMenuNavigator.HasSub(_nav.ItemsAt(depth)[idx]))
        {
            _pendDepth = depth; _pendIdx = idx;
            _hoverTimer ??= MakeTimer(HoverOpenMs, (_, _) => HoverTick());
            _hoverTimer.Interval = HoverOpenMs;
            _hoverTimer.Start();
        }
    }

    void StopHover() { _hoverTimer?.Stop(); _pendDepth = _pendIdx = -1; }

    internal void HoverTick()
    {
        _hoverTimer?.Stop();
        if (_nav == null || _pendDepth != _nav.Depth - 1 || _nav.IndexAt(_pendDepth) != _pendIdx) return;
        if (_nav.OpenSub(false)) Sync();
    }

    internal void OnPanelClick(int depth, int idx)
    {
        if (_nav == null || depth >= _nav.Depth) return;
        var it = _nav.ItemsAt(depth)[idx];
        if (!OndaMenuNavigator.Selectable(it)) return;
        _nav.SetIndex(depth, idx);
        if (OndaMenuNavigator.HasSub(it)) { _nav.OpenSub(false); Sync(); return; }
        Choose(it);
    }

    void Choose(OndaContextMenuItem item)
    {
        Close();
        item.RaiseClick();
        ItemClicked?.Invoke(this, new OndaContextMenuItemEventArgs(item));
    }

    // ---------------- Klavye ----------------

    /// <summary>Açık menüye tuş gönderir; işlendiyse true.</summary>
    internal bool HandleKey(Keys key)
    {
        if (_nav == null) return false;
        switch (key)
        {
            case Keys.Down: _nav.Move(1); break;
            case Keys.Up: _nav.Move(-1); break;
            case Keys.Home: _nav.First(); break;
            case Keys.End: _nav.Last(); break;
            case Keys.Right: if (!_nav.OpenSub(true)) return true; break;
            case Keys.Left: if (!_nav.Back()) return true; break;
            case Keys.Escape: if (!_nav.Back()) { Close(); return true; } break;
            case Keys.Enter:
            case Keys.Space:
                if (_nav.Activate(out var leaf))
                {
                    if (leaf != null) { Choose(leaf); return true; }
                    break;
                }
                return true;
            case Keys.Tab: Close(); return false;
            default:
                if ((key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9))
                {
                    char ch = key >= Keys.D0 && key <= Keys.D9 ? (char)('0' + (key - Keys.D0)) : (char)('A' + (key - Keys.A));
                    _nav.TypeChar(ch);
                    break;
                }
                return false;
        }
        StopHover();
        Sync();
        return true;
    }

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (_nav == null) return false;
        if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
        {
            var c = Control.FromHandle(m.HWnd);
            bool inside = c != null && _levels.Any(l => l.Window == c || l.Window.Contains(c));
            if (!inside) { var anyC = _owner ?? (Control?)_hooked; if (anyC != null && anyC.IsHandleCreated) anyC.BeginInvoke(new Action(Close)); else Close(); }
        }
        else if (m.Msg == 0x100) return HandleKey((Keys)(int)m.WParam);
        return false;
    }

    void OwnerChanged(object? s, EventArgs e) => Close();

    /// <summary>Menüyü (ve açık alt menüleri) kapatır.</summary>
    public void Close()
    {
        if (_nav == null) return;
        _nav = null;
        StopHover();
        _animTimer?.Stop();
        Application.RemoveMessageFilter(this);
        if (_hooked != null) { _hooked.Deactivate -= OwnerChanged; _hooked.Move -= OwnerChanged; _hooked.Resize -= OwnerChanged; _hooked = null; }
        if (ReferenceEquals(_current, this)) _current = null;
        foreach (var l in _levels) { l.Window.Hide(); l.Window.Dispose(); }
        _levels.Clear();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Test/PNG: açık seviyelerin pencereleri.</summary>
    internal IReadOnlyList<OndaMenuLevel> Levels => _levels;
}
