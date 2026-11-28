using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>Araç çubuğu öğesinin tabanı.</summary>
public abstract class OndaToolbarItem
{
    internal Action? Changed;
    protected void Touch() => Changed?.Invoke();
    /// <summary>Serbest veri.</summary>
    public object? Tag { get; set; }
}

/// <summary>Ayırıcı çizgi.</summary>
public sealed class OndaToolbarSeparator : OndaToolbarItem { }

/// <summary>Kalan boşluğu dolduran öğe; sonrasındakiler sağa yaslanır.</summary>
public sealed class OndaToolbarSpacer : OndaToolbarItem { }

/// <summary>Düğme; <see cref="DropDownItems"/> doluysa tıklayınca açılır menü gösterir.</summary>
public sealed class OndaToolbarButton : OndaToolbarItem
{
    string _text = "", _icon = "", _hint = "";
    bool _enabled = true;
    OndaAction? _action;

    public OndaToolbarButton() { }
    public OndaToolbarButton(string text, string icon = "", EventHandler? onClick = null)
    {
        _text = text; _icon = icon;
        if (onClick != null) Click += onClick;
    }

    /// <summary>Düğme tıklanınca (açılır menü öğeleri için de).</summary>
    public event EventHandler? Click;

    public string Text { get => _text; set { _text = value ?? ""; Touch(); } }
    public string Icon { get => _icon; set { _icon = value ?? ""; Touch(); } }
    /// <summary>Fareyle üzerine gelince gösterilen ipucu.</summary>
    public string Hint { get => _hint; set { _hint = value ?? ""; Touch(); } }
    public bool Enabled { get => _enabled; set { _enabled = value; Touch(); } }

    /// <summary>Hazır eylem: metin ve ikonu <see cref="OndaActions.Get(OndaAction)"/>'ten alır.</summary>
    public OndaAction? Action
    {
        get => _action;
        set
        {
            _action = value;
            if (value is { } a) { var (t, i, _) = OndaActions.Get(a); _text = t; _icon = i; }
            Touch();
        }
    }

    /// <summary>Açılır menü öğeleri (düğme ve ayırıcı olabilir).</summary>
    public Collection<OndaToolbarItem> DropDownItems { get; } = new();

    internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
}

/// <summary>Araç çubuğu tıklama verisi.</summary>
public class OndaToolbarItemEventArgs : EventArgs
{
    public OndaToolbarItemEventArgs(OndaToolbarButton item) { Item = item; }
    public OndaToolbarButton Item { get; }
}

/// <summary>Öğe koleksiyonu; değişince çubuğu yeniler.</summary>
public sealed class OndaToolbarItemCollection : Collection<OndaToolbarItem>
{
    readonly OndaToolbar _owner;
    internal OndaToolbarItemCollection(OndaToolbar owner) { _owner = owner; }

    protected override void InsertItem(int index, OndaToolbarItem item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        base.InsertItem(index, item);
        item.Changed = _owner.ItemsChanged;
        _owner.ItemsChanged();
    }

    protected override void RemoveItem(int index)
    {
        this[index].Changed = null;
        base.RemoveItem(index);
        _owner.ItemsChanged();
    }

    protected override void ClearItems()
    {
        foreach (var i in this) i.Changed = null;
        base.ClearItems();
        _owner.ItemsChanged();
    }

    protected override void SetItem(int index, OndaToolbarItem item)
    {
        this[index].Changed = null;
        base.SetItem(index, item);
        item.Changed = _owner.ItemsChanged;
        _owner.ItemsChanged();
    }
}

/// <summary>
/// ERP düğme şeridi: düz (ghost) düğmeler, ayırıcı, sağa yaslı boşluk, açılır menülü düğme.
/// Sığmayan öğeler sağdaki "…" menüsüne gider.
/// </summary>
[ToolboxItem(true), DefaultEvent("ItemClicked")]
public class OndaToolbar : OndaControl, IMessageFilter, IOndaAccessible
{
    int BarH => Dpi(44);
    int BtnH => Dpi(32);
    int PadX => Dpi(12);
    int SepW => Dpi(13);
    int Gap => Dpi(2);

    readonly OndaToolbarItemCollection _items;
    readonly ToolTip _tip = new();
    List<Slot>? _slots;
    List<OndaToolbarItem> _overflow = new();
    Rectangle _moreRect;
    int _hover = -1;
    bool _hoverMore;
    OndaToolbarItem? _pressed;
    OndaPopup? _popup;
    Form? _anchorForm;
    string _lastTip = "";

    struct Slot
    {
        public OndaToolbarItem Item;
        public Rectangle Rect;
    }

    /// <summary>Bir düğme (veya menü öğesi) tıklanınca.</summary>
    public event EventHandler<OndaToolbarItemEventArgs>? ItemClicked;

    public OndaToolbar()
    {
        _items = new OndaToolbarItemCollection(this);
        Height = BarH;
        Width = Dpi(480);
        TabStop = false;
    }

    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaToolbarItemCollection Items => _items;

    protected override Size DefaultSize => new(Dpi(480), BarH);

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        => base.SetBoundsCore(x, y, width, BarH, specified); // yükseklik sabit

    // ---------------- Kolay API ----------------

    public OndaToolbarButton AddButton(string text, string icon = "", EventHandler? onClick = null)
    {
        var b = new OndaToolbarButton(text, icon, onClick);
        _items.Add(b);
        return b;
    }

    public OndaToolbarButton AddAction(OndaAction action, EventHandler? onClick = null)
    {
        var b = new OndaToolbarButton { Action = action };
        if (onClick != null) b.Click += onClick;
        _items.Add(b);
        return b;
    }

    public OndaToolbarSeparator AddSeparator() { var s = new OndaToolbarSeparator(); _items.Add(s); return s; }
    public OndaToolbarSpacer AddSpacer() { var s = new OndaToolbarSpacer(); _items.Add(s); return s; }

    /// <summary>Düğmeyi tıklamış gibi çalıştırır (menülü düğmede menüyü açar).</summary>
    public void PerformClick(OndaToolbarButton b)
    {
        if (!b.Enabled) return;
        if (b.DropDownItems.Count > 0) { OpenMenu(b.DropDownItems, SlotRect(b)); return; }
        Fire(b);
    }

    void Fire(OndaToolbarButton b)
    {
        CloseMenu();
        b.RaiseClick();
        ItemClicked?.Invoke(this, new OndaToolbarItemEventArgs(b));
    }

    internal void ItemsChanged() { _slots = null; Invalidate(); }

    // ---------------- Yerleşim ----------------

    int ButtonWidth(OndaToolbarButton b)
    {
        int w = PadX * 2;
        bool hasIcon = b.Icon.Length > 0, hasText = b.Text.Length > 0;
        if (hasIcon) w += Dpi(16);
        if (hasIcon && hasText) w += Dpi(7);
        if (hasText) w += Gfx.Measure(b.Text, OndaTheme.FontSemibold).Width;
        if (b.DropDownItems.Count > 0) w += Dpi(6) + Dpi(10);
        return Math.Max(w, BtnH);
    }

    int ItemWidth(OndaToolbarItem i) => i switch
    {
        OndaToolbarButton b => ButtonWidth(b),
        OndaToolbarSeparator => SepW,
        _ => 0,
    };

    List<Slot> Slots()
    {
        if (_slots != null) return _slots;
        var slots = new List<Slot>();
        _overflow = new List<OndaToolbarItem>();
        _moreRect = Rectangle.Empty;
        int avail = Width - Dpi(8);
        int gap = Gap;
        int total = 0;
        foreach (var i in _items) total += ItemWidth(i) + gap;
        int count = _items.Count;
        int fit = count;
        if (total > avail)
        {
            // "…" düğmesine yer bırakıp sığanları say
            int limit = avail - BtnH - gap, used = 0;
            fit = 0;
            for (int k = 0; k < count; k++)
            {
                int w = ItemWidth(_items[k]) + gap;
                if (used + w > limit) break;
                used += w; fit++;
            }
            for (int k = fit; k < count; k++) _overflow.Add(_items[k]);
            // sondaki ayırıcılar görünmesin
            while (fit > 0 && _items[fit - 1] is OndaToolbarSeparator or OndaToolbarSpacer) { _overflow.Insert(0, _items[fit - 1]); fit--; }
        }

        int y = (BarH - BtnH) / 2;
        int x = Dpi(4);
        int fixedW = 0, spacers = 0;
        for (int k = 0; k < fit; k++)
        {
            if (_items[k] is OndaToolbarSpacer) spacers++;
            else fixedW += ItemWidth(_items[k]) + gap;
        }
        int extra = _overflow.Count == 0 && spacers > 0 ? Math.Max(0, avail - fixedW) / spacers : 0;
        for (int k = 0; k < fit; k++)
        {
            var it = _items[k];
            int w = it is OndaToolbarSpacer ? extra : ItemWidth(it);
            slots.Add(new Slot { Item = it, Rect = new Rectangle(x, y, w, BtnH) });
            x += w + (it is OndaToolbarSpacer ? 0 : gap);
        }
        // taşma menüsünde yalnız düğme/ayırıcı kalsın (boşluklar atılır)
        _overflow.RemoveAll(i => i is OndaToolbarSpacer);
        while (_overflow.Count > 0 && _overflow[0] is OndaToolbarSeparator) _overflow.RemoveAt(0);
        if (_overflow.Count > 0) _moreRect = new Rectangle(Width - BtnH - Dpi(4), y, BtnH, BtnH);
        _slots = slots;
        return slots;
    }

    Rectangle SlotRect(OndaToolbarItem it)
    {
        foreach (var s in Slots()) if (s.Item == it) return s.Rect;
        return _moreRect.IsEmpty ? new Rectangle(0, 0, 1, BarH) : _moreRect;
    }

    /// <summary>Şu an çubukta görünen (taşmayan) öğe sayısı.</summary>
    [Browsable(false)] public int VisibleItemCount => Slots().Count;
    /// <summary>"…" menüsüne giden öğe sayısı.</summary>
    [Browsable(false)] public int OverflowCount { get { Slots(); return _overflow.Count; } }

    protected override void OnResize(EventArgs e) { _slots = null; CloseMenu(); base.OnResize(e); }
    protected override void OnDpiScaleChanged() { _slots = null; CloseMenu(); }

    // ---------------- Fare ----------------

    int HitSlot(Point p)
    {
        var s = Slots();
        for (int i = 0; i < s.Count; i++)
            if (s[i].Item is OndaToolbarButton && s[i].Rect.Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitSlot(e.Location);
        bool more = !_moreRect.IsEmpty && _moreRect.Contains(e.Location);
        if (h != _hover || more != _hoverMore)
        {
            _hover = h; _hoverMore = more;
            bool live = (h >= 0 && ((OndaToolbarButton)Slots()[h].Item).Enabled) || more;
            Cursor = live ? Cursors.Hand : Cursors.Default;
            string hint = h >= 0 ? ((OndaToolbarButton)Slots()[h].Item).Hint : "";
            if (hint != _lastTip) { _lastTip = hint; _tip.SetToolTip(this, hint.Length > 0 ? hint : null); }
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; _hoverMore = false; base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        _pressed = null;
        if (_moreRect.Contains(e.Location)) { OpenMenu(_overflow, _moreRect); return; }
        int h = HitSlot(e.Location);
        if (h >= 0) _pressed = Slots()[h].Item;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var p = _pressed; _pressed = null;
        if (e.Button == MouseButtons.Left && p is OndaToolbarButton b && SlotRect(b).Contains(e.Location)) PerformClick(b);
        Invalidate();
    }

    // ---------------- Açılır menü ----------------

    void OpenMenu(IList<OndaToolbarItem> entries, Rectangle anchor)
    {
        CloseMenu();
        var list = new OndaMenuList(entries, Fire);
        _popup = new OndaPopup(list);
        _popup.ShowAt(this, new Rectangle(anchor.X, anchor.Y, anchor.Width, anchor.Height + Dpi(4)), list.MenuSizeFor(DeviceDpi));
        Application.AddMessageFilter(this);
        _anchorForm = FindForm();
        if (_anchorForm != null) { _anchorForm.Deactivate += OwnerChanged; _anchorForm.Move += OwnerChanged; }
    }

    void OwnerChanged(object? s, EventArgs e) => CloseMenu();

    /// <summary>Açık menüyü kapatır.</summary>
    public void CloseMenu()
    {
        if (_popup == null) return;
        Application.RemoveMessageFilter(this);
        if (_anchorForm != null) { _anchorForm.Deactivate -= OwnerChanged; _anchorForm.Move -= OwnerChanged; _anchorForm = null; }
        var p = _popup; _popup = null;
        p.Hide(); p.Dispose();
    }

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (_popup == null) return false;
        if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
        {
            var c = FromHandle(m.HWnd);
            bool inside = c != null && (_popup.Contains(c) || c == _popup);
            if (!inside && IsHandleCreated) BeginInvoke(CloseMenu);
        }
        else if (m.Msg == 0x100 && (Keys)(int)m.WParam == Keys.Escape) BeginInvoke(CloseMenu);
        return false;
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, 0, Width, Height);
        using (var pen = new Pen(c.Border)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);

        var slots = Slots();
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s.Item is OndaToolbarSeparator)
            {
                using var pen = new Pen(c.Border);
                int x = s.Rect.X + s.Rect.Width / 2;
                g.DrawLine(pen, x, Dpi(10), x, Height - Dpi(11));
            }
            else if (s.Item is OndaToolbarButton btn)
                DrawButton(g, btn, s.Rect, i == _hover, btn == _pressed);
        }
        if (!_moreRect.IsEmpty)
        {
            DrawBack(g, _moreRect, _hoverMore, _popup != null, true);
            Gfx.Text(g, "", OndaTheme.IconFont, _moreRect, c.Text, Gfx.Center);
        }
    }

    void DrawBack(Graphics g, Rectangle r, bool hover, bool pressed, bool enabled)
    {
        if (!enabled) return;
        int a = pressed ? 40 : hover ? 20 : 0; // OndaButton Ghost: hover 20, basılı +30
        if (a > 0) Gfx.FillRound(g, ColorX.Alpha(C.Text, a), r, Dpi((float)OndaTheme.Radius));
    }

    void DrawButton(Graphics g, OndaToolbarButton b, Rectangle r, bool hover, bool pressed)
    {
        var c = C;
        DrawBack(g, r, hover, pressed, b.Enabled);
        var fg = b.Enabled ? c.Text : ColorX.Blend(c.Text, c.Background, 0.5f);
        var iconCol = b.Enabled ? (b.Action is OndaAction.Delete ? c.Danger : c.Primary) : fg;
        int x = r.X + PadX;
        if (b.Icon.Length > 0)
        {
            Gfx.Text(g, b.Icon, OndaTheme.IconFont, new Rectangle(x, r.Y, Dpi(16), r.Height), iconCol, Gfx.Center);
            x += Dpi(16) + Dpi(7);
        }
        if (b.Text.Length > 0)
        {
            int tw = Gfx.Measure(b.Text, OndaTheme.FontSemibold).Width;
            Gfx.Text(g, b.Text, OndaTheme.FontSemibold, new Rectangle(x, r.Y, tw + Dpi(2), r.Height), fg, Gfx.Left);
            x += tw + Dpi(6);
        }
        if (b.DropDownItems.Count > 0)
            Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(x, r.Y, Dpi(10), r.Height), fg, Gfx.Center);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    IEnumerable<OndaToolbarButton> Buttons => _items.OfType<OndaToolbarButton>();

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.ToolBar;
    string IOndaAccessible.A11yName => OndaStrings.Current.A11yToolbar;
    int IOndaAccessible.A11yChildCount => Buttons.Count();

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var b = Buttons.ElementAt(i);
        Slots();
        var rect = SlotRect(b);
        string name = b.Text.Length > 0 ? b.Text : b.Hint;
        var st = b.Enabled ? AccessibleStates.Focusable : AccessibleStates.Unavailable;
        if (b.DropDownItems.Count > 0) st |= AccessibleStates.HasPopup;
        return new(name, AccessibleRole.PushButton, st, rect, null, b.Enabled ? OndaStrings.Current.ActionClick : null);
    }

    void IOndaAccessible.A11yChildAction(int i) => PerformClick(Buttons.ElementAt(i));

    protected override void Dispose(bool disposing)
    {
        if (disposing) { CloseMenu(); _tip.Dispose(); }
        base.Dispose(disposing);
    }
}

/// <summary>Açılır menü listesi (araç çubuğu için iç kullanım).</summary>
internal sealed class OndaMenuList : OndaControl
{
    int RowH => Dpi(32);
    int SepH => Dpi(9);
    int PadY => Dpi(4);
    readonly List<OndaToolbarItem> _entries;
    readonly Action<OndaToolbarButton> _pick;
    int _hover = -1;

    public OndaMenuList(IList<OndaToolbarItem> entries, Action<OndaToolbarButton> pick)
    {
        _entries = entries.ToList();
        _pick = pick;
    }

    /// <summary>Menü boyutu; sahibin DPI'ına göre (pencere henüz o ekranda değildir).</summary>
    public Size MenuSizeFor(int dpi)
    {
        int S(int px) => OndaDpi.ScaleFor(px, dpi);
        int w = S(160);
        foreach (var b in _entries.OfType<OndaToolbarButton>())
            w = Math.Max(w, S(12 + 16 + 8 + 24) + Gfx.Measure(b.Text, OndaTheme.Font).Width);
        return new Size(w, S(4) * 2 + _entries.Sum(e => e is OndaToolbarSeparator ? S(9) : S(32)));
    }

    int RowTop(int idx)
    {
        int y = PadY;
        for (int i = 0; i < idx; i++) y += _entries[i] is OndaToolbarSeparator ? SepH : RowH;
        return y;
    }

    int Hit(int py)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            int t = RowTop(i), h = _entries[i] is OndaToolbarSeparator ? SepH : RowH;
            if (py >= t && py < t + h) return _entries[i] is OndaToolbarButton b && b.Enabled ? i : -1;
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = Hit(e.Y);
        if (h != _hover) { _hover = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; base.OnMouseLeave(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int h = Hit(e.Y);
        if (e.Button == MouseButtons.Left && h >= 0) _pick((OndaToolbarButton)_entries[h]);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);
        for (int i = 0; i < _entries.Count; i++)
        {
            int t = RowTop(i);
            if (_entries[i] is OndaToolbarSeparator)
            {
                using var pen = new Pen(c.Border);
                g.DrawLine(pen, Dpi(10), t + SepH / 2, Width - Dpi(10), t + SepH / 2);
                continue;
            }
            if (_entries[i] is not OndaToolbarButton btn) continue;
            var r = new Rectangle(Dpi(4), t, Width - Dpi(8), RowH);
            if (i == _hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), r, Dpi((float)OndaTheme.Radius - 2));
            var fg = btn.Enabled ? c.Text : ColorX.Blend(c.Text, c.Background, 0.5f);
            int x = Dpi(12);
            if (btn.Icon.Length > 0) Gfx.Text(g, btn.Icon, OndaTheme.IconFont, new Rectangle(x, t, Dpi(16), RowH), btn.Enabled ? c.Primary : fg, Gfx.Center);
            x += Dpi(16) + Dpi(8);
            Gfx.Text(g, btn.Text, OndaTheme.Font, new Rectangle(x, t, Width - x - Dpi(8), RowH), fg, Gfx.Left);
        }
    }
}
