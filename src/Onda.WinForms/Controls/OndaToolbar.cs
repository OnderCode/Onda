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

    /// <summary>Düğmenin metni.</summary>
    public string Text { get => _text; set { _text = value ?? ""; Touch(); } }
    /// <summary>Düğmenin Segoe Fluent Icons glifi.</summary>
    public string Icon { get => _icon; set { _icon = value ?? ""; Touch(); } }
    /// <summary>Fareyle üzerine gelince gösterilen ipucu.</summary>
    public string Hint { get => _hint; set { _hint = value ?? ""; Touch(); } }
    /// <summary>Kapalıysa düğme soluk görünür ve tıklanamaz.</summary>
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

    System.Windows.Input.ICommand? _command;
    object? _commandParam;
    SynchronizationContext? _commandContext;

    /// <summary>
    /// Tıklanınca (CanExecute doğruysa) çalıştırılan komut. <c>CanExecuteChanged</c> olayı <see cref="Enabled"/> değerini günceller
    /// (komut atanırken yakalanan arayüz bağlamına aktarılır). Düğme bir araç çubuğundan çıkarılınca komutu null yapmak olay bağlantısını keser.
    /// </summary>
    public System.Windows.Input.ICommand? Command
    {
        get => _command;
        set
        {
            if (ReferenceEquals(_command, value)) return;
            if (_command != null) _command.CanExecuteChanged -= OnCommandCanExecuteChanged;
            _command = value;
            _commandContext = SynchronizationContext.Current;
            if (_command != null) _command.CanExecuteChanged += OnCommandCanExecuteChanged;
            SyncCommandEnabled();
        }
    }

    /// <summary><see cref="Command"/>'a CanExecute/Execute'ta verilen parametre.</summary>
    public object? CommandParameter { get => _commandParam; set { _commandParam = value; SyncCommandEnabled(); } }

    void OnCommandCanExecuteChanged(object? sender, EventArgs e)
    {
        var ctx = _commandContext;
        if (ctx != null && SynchronizationContext.Current != ctx) ctx.Post(_ => SyncCommandEnabled(), null);
        else SyncCommandEnabled();
    }

    void SyncCommandEnabled()
    {
        if (_command == null) return;
        bool can;
        try { can = _command.CanExecute(_commandParam); } catch { can = false; }
        if (_enabled != can) Enabled = can;
    }

    internal void RaiseClick()
    {
        Click?.Invoke(this, EventArgs.Empty);
        var cmd = _command;
        if (cmd != null && cmd.CanExecute(_commandParam)) cmd.Execute(_commandParam);
    }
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
[System.Drawing.ToolboxBitmap(typeof(OndaToolbar))]
public class OndaToolbar : OndaControl, IMessageFilter, IOndaAccessible
{
    int BarH => Dpi(44);
    int BtnH => Dpi(32);
    int PadX => Dpi(12);
    int SepW => Dpi(13);
    int Gap => Dpi(2);

    readonly OndaToolbarItemCollection _items;
    List<Slot>? _slots;
    List<OndaToolbarItem> _overflow = new();
    Rectangle _moreRect;
    int _hover = -1;
    bool _hoverMore;
    OndaToolbarItem? _pressed;
    OndaContextMenu? _menu;
    object? _menuSource;      // menüyü açan düğme (ya da _moreRef)
    object? _focusRef;        // klavye odağındaki düğme (ya da _moreRef)
    bool _suppressClick;
    static readonly object MoreRef = new();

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
        TabStop = true;
    }

    /// <summary>Araç çubuğu öğeleri (düğme, ayraç, boşluk), soldan sağa.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaToolbarItemCollection Items => _items;

    protected override Size DefaultSize => new(Dpi(480), BarH);

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        => base.SetBoundsCore(x, y, width, BarH, specified); // yükseklik sabit

    // ---------------- Kolay API ----------------

    /// <summary>Metin, ikon ve isteğe bağlı tıklama işleyicisiyle düğme ekler.</summary>
    public OndaToolbarButton AddButton(string text, string icon = "", EventHandler? onClick = null)
    {
        var b = new OndaToolbarButton(text, icon, onClick);
        _items.Add(b);
        return b;
    }

    /// <summary>Hazır bir eylemden (metin ve ikon <see cref="OndaActions"/>'tan) düğme ekler.</summary>
    public OndaToolbarButton AddAction(OndaAction action, EventHandler? onClick = null)
    {
        var b = new OndaToolbarButton { Action = action };
        if (onClick != null) b.Click += onClick;
        _items.Add(b);
        return b;
    }

    /// <summary>Düğme grupları arasına ayraç çizgisi ekler.</summary>
    public OndaToolbarSeparator AddSeparator() { var s = new OndaToolbarSeparator(); _items.Add(s); return s; }
    /// <summary>Kalan boşluğu dolduran esnek boşluk ekler; sonraki öğeler sağa yaslanır.</summary>
    public OndaToolbarSpacer AddSpacer() { var s = new OndaToolbarSpacer(); _items.Add(s); return s; }

    /// <summary>Düğmeyi tıklamış gibi çalıştırır (menülü düğmede menüyü açar).</summary>
    public void PerformClick(OndaToolbarButton b)
    {
        if (!b.Enabled) return;
        if (b.DropDownItems.Count > 0) { OpenMenu(b.DropDownItems, SlotRect(b), b, false); return; }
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
        // sağdan sola: yerleşim mantıksal sırayla hesaplandı, ekran konumları yansıtılır (hit-test ve çizim aynı dikdörtgenleri kullanır)
        if (IsRtl)
        {
            for (int k = 0; k < slots.Count; k++) slots[k] = new Slot { Item = slots[k].Item, Rect = Mirror(slots[k].Rect) };
            if (!_moreRect.IsEmpty) _moreRect = Mirror(_moreRect);
        }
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

    private protected override bool SupportsRtl => true;

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e) { _slots = null; base.OnRightToLeftChanged(e); }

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
            if (hint.Length > 0 && _menu == null) OndaTooltip.Show(this, Slots()[h].Rect, hint); else OndaTooltip.Hide();
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; _hoverMore = false; OndaTooltip.Hide(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        OndaTooltip.Hide();
        if (e.Button != MouseButtons.Left) return;
        _pressed = null;
        // açık menünün düğmesine tıklamak menüyü kapatır (yeniden açmaz)
        bool wasOpen = _menu != null;
        var src = _menuSource;
        if (_moreRect.Contains(e.Location))
        {
            if (wasOpen && src == MoreRef) { CloseMenu(); return; }
            OpenMenu(_overflow, _moreRect, MoreRef, false); return;
        }
        int h = HitSlot(e.Location);
        _suppressClick = false;
        if (h >= 0) { _pressed = Slots()[h].Item; _suppressClick = wasOpen && src == _pressed; }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var p = _pressed; _pressed = null;
        bool skip = _suppressClick; _suppressClick = false;
        if (e.Button == MouseButtons.Left && !skip && p is OndaToolbarButton b && SlotRect(b).Contains(e.Location)) PerformClick(b);
        Invalidate();
    }

    // ---------------- Açılır menü ----------------

    OndaContextMenu BuildMenu(IEnumerable<OndaToolbarItem> entries)
    {
        var m = new OndaContextMenu();
        FillMenu(m.Items, entries);
        return m;
    }

    void FillMenu(ICollection<OndaContextMenuItem> target, IEnumerable<OndaToolbarItem> entries)
    {
        foreach (var e in entries)
        {
            if (e is OndaToolbarSeparator) target.Add(OndaContextMenuItem.Separator());
            else if (e is OndaToolbarButton b)
            {
                var it = new OndaContextMenuItem(b.Text, b.Icon) { Enabled = b.Enabled, Tag = b, Danger = b.Action is OndaAction.Delete };
                if (b.DropDownItems.Count > 0) FillMenu(it.SubItems, b.DropDownItems);
                else it.Click += (_, _) => Fire(b);
                target.Add(it);
            }
        }
    }

    void OpenMenu(IList<OndaToolbarItem> entries, Rectangle anchor, object source, bool selectFirst)
    {
        CloseMenu();
        var m = BuildMenu(entries);
        _menu = m; _menuSource = source;
        m.Closed += (_, _) => { if (_menu == m) { _menu = null; _menuSource = null; Invalidate(); } };
        m.OpenBelow(this, anchor, selectFirst);
        if (!m.IsOpen) { _menu = null; _menuSource = null; }
        Invalidate();
    }

    /// <summary>Açık menüyü kapatır.</summary>
    public void CloseMenu()
    {
        var m = _menu;
        _menu = null; _menuSource = null;
        m?.Close();
    }

    internal bool IsMenuOpen => _menu?.IsOpen == true;
    internal OndaContextMenu? OpenMenuObject => _menu;

    bool IMessageFilter.PreFilterMessage(ref Message m) => false;

    // ---------------- Klavye ----------------

    List<object> FocusTargets()
    {
        var l = new List<object>();
        foreach (var s in Slots()) if (s.Item is OndaToolbarButton b && b.Enabled) l.Add(b);
        if (!_moreRect.IsEmpty) l.Add(MoreRef);
        return l;
    }

    Rectangle TargetRect(object t) => t == MoreRef ? _moreRect : SlotRect((OndaToolbarItem)t);

    /// <summary>Klavye odağındaki düğme (yoksa ilk etkin düğme).</summary>
    internal OndaToolbarButton? FocusedButton
    {
        get
        {
            var t = FocusTargets();
            if (t.Count == 0) return null;
            var cur = _focusRef != null && t.Contains(_focusRef) ? _focusRef : t[0];
            return cur as OndaToolbarButton;
        }
    }

    object? FocusTarget()
    {
        var t = FocusTargets();
        if (t.Count == 0) return null;
        return _focusRef != null && t.Contains(_focusRef) ? _focusRef : t[0];
    }

    void MoveFocus(int dir, bool ends = false)
    {
        var t = FocusTargets();
        if (t.Count == 0) return;
        int i = t.IndexOf(FocusTarget()!);
        i = ends ? (dir < 0 ? 0 : t.Count - 1) : MathX.Clamp(i + dir, 0, t.Count - 1);
        _focusRef = t[i];
        Invalidate();
    }

    /// <summary>Tuşu işler (←/→ düğmeler arası, ↓/Alt+↓/Enter/Boşluk menü açar ya da çalıştırır). İşlendiyse true.</summary>
    internal bool HandleNavKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        switch (key)
        {
            case Keys.Left: MoveFocus(IsRtl ? 1 : -1); return true; // sağdan sola: sol ok sonraki düğmeye gider
            case Keys.Right: MoveFocus(IsRtl ? -1 : 1); return true;
            case Keys.Home: MoveFocus(-1, true); return true;
            case Keys.End: MoveFocus(1, true); return true;
            case Keys.Down:
            case Keys.F4:
            case Keys.Enter:
            case Keys.Space:
            {
                var t = FocusTarget();
                if (t == null) return false;
                bool open = key is Keys.Down or Keys.F4;
                if (t == MoreRef) { OpenMenu(_overflow, _moreRect, MoreRef, true); return true; }
                var b = (OndaToolbarButton)t;
                if (b.DropDownItems.Count > 0) { OpenMenu(b.DropDownItems, SlotRect(b), b, true); return true; }
                if (open) return false;
                Fire(b);
                return true;
            }
        }
        return false;
    }

    protected override bool IsInputKey(Keys keyData)
    {
        if ((keyData & (Keys.Control | Keys.Alt)) == 0 || (keyData & Keys.KeyCode) == Keys.Down)
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Home: case Keys.End: case Keys.Down: return true;
                case Keys.Enter: return Focused;
            }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && HandleNavKey(e.KeyData)) e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnGotFocus(EventArgs e) { _focusRef ??= FocusTarget(); base.OnGotFocus(e); }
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
            {
                DrawButton(g, btn, s.Rect, i == _hover, btn == _pressed || btn == _menuSource);
                if (ShowFocusRing && FocusTarget() == (object)btn) DrawFocus(g, s.Rect);
            }
        }
        if (!_moreRect.IsEmpty)
        {
            DrawBack(g, _moreRect, _hoverMore, _menuSource == MoreRef, true);
            if (ShowFocusRing && FocusTarget() == MoreRef) DrawFocus(g, _moreRect);
            Gfx.Text(g, "", OndaTheme.IconFont, _moreRect, c.Text, Gfx.Center);
        }
    }

    void DrawFocus(Graphics g, Rectangle r) => Gfx.DrawRound(g, ColorX.Alpha(C.Primary, 230), r, Dpi((float)OndaTheme.Radius), Dpi(1.5f));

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
        // sağdan sola: düğmenin içi (ikon, metin, ok) kendi dikdörtgeni içinde yansır
        Rectangle In(Rectangle part) => IsRtl ? new Rectangle(r.X + r.Right - part.Right, part.Y, part.Width, part.Height) : part;
        int x = r.X + PadX;
        if (b.Icon.Length > 0)
        {
            Gfx.Text(g, b.Icon, OndaTheme.IconFont, In(new Rectangle(x, r.Y, Dpi(16), r.Height)), iconCol, Gfx.Center);
            x += Dpi(16) + Dpi(7);
        }
        if (b.Text.Length > 0)
        {
            int tw = Gfx.Measure(b.Text, OndaTheme.FontSemibold).Width;
            Gfx.Text(g, b.Text, OndaTheme.FontSemibold, In(new Rectangle(x, r.Y, tw + Dpi(2), r.Height)), fg, Gfx.Left);
            x += tw + Dpi(6);
        }
        if (b.DropDownItems.Count > 0)
            Gfx.Text(g, "", OndaTheme.IconFontSmall, In(new Rectangle(x, r.Y, Dpi(10), r.Height)), fg, Gfx.Center);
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
        if (Focused && FocusTarget() == (object)b) st |= AccessibleStates.Focused;
        if (b.DropDownItems.Count > 0) st |= AccessibleStates.HasPopup;
        return new(name, AccessibleRole.PushButton, st, rect, null, b.Enabled ? OndaStrings.Current.ActionClick : null);
    }

    void IOndaAccessible.A11yChildAction(int i) => PerformClick(Buttons.ElementAt(i));

    protected override void Dispose(bool disposing)
    {
        if (disposing) { CloseMenu(); OndaTooltip.Hide(); }
        base.Dispose(disposing);
    }
}
