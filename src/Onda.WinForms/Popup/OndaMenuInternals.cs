using System.Diagnostics;

namespace Onda;

/// <summary>Menü gezinme durumu: seviye yığını + her seviyedeki seçili sıra (görselden bağımsız, test edilebilir).</summary>
internal sealed class OndaMenuNavigator
{
    readonly List<(IList<OndaContextMenuItem> Items, int Index)> _levels = new();

    public OndaMenuNavigator(IList<OndaContextMenuItem> root) { _levels.Add((root, -1)); }

    /// <summary>Açık seviye sayısı (1 = yalnız ana menü).</summary>
    public int Depth => _levels.Count;
    public IList<OndaContextMenuItem> ItemsAt(int depth) => _levels[depth].Items;
    public int IndexAt(int depth) => _levels[depth].Index;
    public IList<OndaContextMenuItem> CurrentItems => _levels[_levels.Count - 1].Items;
    public int Index => _levels[_levels.Count - 1].Index;
    public OndaContextMenuItem? Current => Index >= 0 && Index < CurrentItems.Count ? CurrentItems[Index] : null;

    public static bool Selectable(OndaContextMenuItem it) => !it.IsSeparator && !it.IsHeader && it.Enabled;

    public static bool HasSub(OndaContextMenuItem it) => it.SubItems.Count > 0;

    static int FirstSelectable(IList<OndaContextMenuItem> items)
    {
        for (int i = 0; i < items.Count; i++) if (Selectable(items[i])) return i;
        return -1;
    }

    void Set(int depth, int index) => _levels[depth] = (_levels[depth].Items, index);

    /// <summary>Ayırıcı, başlık ve devre dışı öğeleri atlayarak ±1 gider; uçlarda sarar.</summary>
    public bool Move(int dir)
    {
        var items = CurrentItems;
        int n = items.Count;
        if (n == 0) return false;
        int cur = Index;
        int i = cur < 0 ? (dir > 0 ? -1 : n) : cur;
        for (int step = 0; step < n; step++)
        {
            i = ((i + dir) % n + n) % n;
            if (Selectable(items[i])) { Set(Depth - 1, i); return true; }
        }
        return false;
    }

    public bool First()
    {
        int i = FirstSelectable(CurrentItems);
        if (i < 0) return false;
        Set(Depth - 1, i);
        return true;
    }

    public bool Last()
    {
        var items = CurrentItems;
        for (int i = items.Count - 1; i >= 0; i--)
            if (Selectable(items[i])) { Set(Depth - 1, i); return true; }
        return false;
    }

    /// <summary>Verilen seviyedeki sırayı seçer; daha derin seviyeleri kapatır.</summary>
    public void SetIndex(int depth, int index)
    {
        if (depth < 0 || depth >= Depth) return;
        if (depth < Depth - 1) _levels.RemoveRange(depth + 1, Depth - depth - 1);
        Set(depth, index);
    }

    /// <summary>Seçili öğenin alt menüsünü açar. <paramref name="selectFirst"/>: klavyeyle açılınca ilk öğe seçilir.</summary>
    public bool OpenSub(bool selectFirst)
    {
        var cur = Current;
        if (cur == null || !cur.Enabled || !HasSub(cur)) return false;
        _levels.Add((cur.SubItems, selectFirst ? FirstSelectable(cur.SubItems) : -1));
        return true;
    }

    /// <summary>Bir seviye geri (alt menüyü kapatır).</summary>
    public bool Back()
    {
        if (Depth <= 1) return false;
        _levels.RemoveAt(Depth - 1);
        return true;
    }

    /// <summary>Enter/Boşluk: alt menülü öğede alt menüyü açar (leaf null), değilse çalıştırılacak öğeyi verir.</summary>
    public bool Activate(out OndaContextMenuItem? leaf)
    {
        leaf = null;
        var cur = Current;
        if (cur == null || !Selectable(cur)) return false;
        if (HasSub(cur)) return OpenSub(true);
        leaf = cur;
        return true;
    }

    static char Fold(char ch)
    {
        // Türkçe i/ı/İ/I aynı tuş sayılır
        if (ch is 'İ' or 'ı' or 'I' or 'i') return 'I';
        return char.ToUpperInvariant(ch);
    }

    /// <summary>Harfle hızlı atlama: seçiliden sonraki, baş harfi eşleşen ilk seçilebilir öğe.</summary>
    public bool TypeChar(char ch)
    {
        var items = CurrentItems;
        int n = items.Count;
        if (n == 0) return false;
        char f = Fold(ch);
        for (int step = 1; step <= n; step++)
        {
            int i = ((Index + step) % n + n) % n;
            var it = items[i];
            if (Selectable(it) && it.Text.Length > 0 && Fold(it.Text[0]) == f) { Set(Depth - 1, i); return true; }
        }
        return false;
    }
}

/// <summary>Konum sonucu: pencere dikdörtgeni ve açılış yönü.</summary>
internal readonly record struct MenuPlacement(Rectangle Bounds, bool Up, bool Left);

/// <summary>Menü konumu hesabı (ekran çalışma alanına göre kaydırma/çevirme).</summary>
internal static class OndaMenuPlacement
{
    /// <summary>Tıklama noktasında; sağa/aşağıya sığmazsa sola/yukarı çevirir.</summary>
    public static MenuPlacement AtPoint(Size size, Point pt, Rectangle wa)
    {
        int x = pt.X, y = pt.Y;
        bool left = false, up = false;
        if (x + size.Width > wa.Right)
        {
            x = pt.X - size.Width; left = true;
            if (x < wa.Left) x = Math.Max(wa.Left, wa.Right - size.Width);
        }
        if (y + size.Height > wa.Bottom)
        {
            y = pt.Y - size.Height; up = true;
            if (y < wa.Top) y = Math.Max(wa.Top, wa.Bottom - size.Height);
        }
        x = Math.Max(x, wa.Left); y = Math.Max(y, wa.Top);
        return new MenuPlacement(new Rectangle(x, y, size.Width, size.Height), up, left);
    }

    /// <summary>Bir öğenin (düğmenin) altında; sığmazsa üstünde.</summary>
    public static MenuPlacement Below(Size size, Rectangle anchor, Rectangle wa, int gap)
    {
        int x = Math.Max(wa.Left, Math.Min(anchor.Left, wa.Right - size.Width));
        int y = anchor.Bottom + gap;
        bool up = false;
        if (y + size.Height > wa.Bottom)
        {
            int ay = anchor.Top - gap - size.Height;
            if (ay >= wa.Top) { y = ay; up = true; }
            else y = Math.Max(wa.Top, wa.Bottom - size.Height);
        }
        return new MenuPlacement(new Rectangle(x, y, size.Width, size.Height), up, false);
    }

    /// <summary>Alt menü: üst menünün sağında (ilk öğe ana öğeyle hizalı); sığmazsa solda.</summary>
    public static MenuPlacement Side(Size size, Rectangle row, Rectangle parent, Rectangle wa, int overlap, int padY)
    {
        int x = parent.Right - overlap;
        bool left = false;
        if (x + size.Width > wa.Right)
        {
            x = parent.Left - size.Width + overlap; left = true;
            if (x < wa.Left) x = wa.Left;
        }
        int y = row.Top - padY;
        if (y + size.Height > wa.Bottom) y = wa.Bottom - size.Height;
        if (y < wa.Top) y = wa.Top;
        return new MenuPlacement(new Rectangle(x, y, size.Width, size.Height), false, left);
    }
}

/// <summary>Odak çalmayan, gölgeli menü penceresi.</summary>
internal sealed class OndaMenuWindow : Form
{
    public OndaMenuWindow(Control content)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        Padding = new Padding(1);
        BackColor = OndaTheme.Colors.Border;
        content.Dock = DockStyle.Fill;
        Controls.Add(content);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x80; // NOACTIVATE | TOOLWINDOW
            cp.ClassStyle |= 0x20000;        // gölge
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } // MA_NOACTIVATE
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 3); }

    public void Present(Rectangle target, Form? owner)
    {
        BackColor = OndaTheme.Colors.Border;
        Bounds = target;
        if (Visible) return;
        if (owner != null && owner.Visible && !owner.IsDisposed) Show(owner); else { TopMost = true; Show(); }
        if (Bounds != target) Bounds = target; // farklı DPI'lı ekranda yeniden ölçeklenebilir
    }
}

/// <summary>Bir menü seviyesinin çizimi ve fare girişi.</summary>
internal sealed class OndaMenuPanel : OndaControl, IOndaAccessible
{
    readonly OndaContextMenu _menu;
    readonly IList<OndaContextMenuItem> _items;
    readonly int _depth, _dpi;
    readonly int[] _top, _h;
    readonly bool _iconCol, _hasArrow, _hasShortcut;
    int _sel = -1;

    public Size MenuSize { get; }

    int S(int px) => OndaDpi.ScaleFor(px, _dpi);
    float S(float px) => OndaDpi.ScaleFor(px, _dpi);
    int PadY => S(4);

    public OndaMenuPanel(OndaContextMenu menu, IList<OndaContextMenuItem> items, int depth, int dpi)
    {
        _menu = menu; _items = items; _depth = depth; _dpi = dpi;
        TabStop = false;
        _top = new int[items.Count]; _h = new int[items.Count];
        int y = PadY, textMax = 0, scMax = 0, headMax = 0;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            int h = it.IsSeparator ? S(9) : it.IsHeader ? S(30) : S(32);
            _top[i] = y; _h[i] = h; y += h;
            if (it.IsSeparator) continue;
            if (it.IsHeader) { headMax = Math.Max(headMax, Gfx.Measure(it.Text, OndaTheme.FontSemiboldSmall).Width); continue; }
            textMax = Math.Max(textMax, Gfx.Measure(it.Text, OndaTheme.Font).Width);
            if (it.Shortcut.Length > 0) scMax = Math.Max(scMax, Gfx.Measure(it.Shortcut, OndaTheme.FontSmall).Width);
            if (it.Icon.Length > 0 || it.Checked) _iconCol = true;
            if (it.SubItems.Count > 0) _hasArrow = true;
        }
        _hasShortcut = scMax > 0;
        int w = S(8) + S(10) + (_iconCol ? S(28) : 0) + textMax + (scMax > 0 ? S(28) + scMax : 0) + (_hasArrow ? S(18) : 0) + S(10);
        w = Math.Max(w, headMax + S(36));
        w = Math.Min(Math.Max(w, S(176)), S(400));
        MenuSize = new Size(w + 2, y + PadY + 2); // +2: pencerenin 1 px çerçevesi
        _w = w;
    }

    readonly int _w;

    /// <summary>Panelin sahibi: seviye 0 = ana menü.</summary>
    public int Depth => _depth;
    public Rectangle RowRect(int i) => new(S(4), _top[i], _w - S(8), _h[i]);
    public int SelectedIndex => _sel;

    public void SetSelected(int i)
    {
        if (_sel == i) return;
        _sel = i;
        Invalidate();
        if (i >= 0) A11yNotify(AccessibleEvents.Focus, i);
    }

    int Hit(int py)
    {
        for (int i = 0; i < _items.Count; i++)
            if (py >= _top[i] && py < _top[i] + _h[i]) return _items[i].IsSeparator || _items[i].IsHeader ? -1 : i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int i = Hit(e.Y);
        if (i >= 0 && !_items[i].Enabled) i = -1;
        if (i >= 0) _menu.OnPanelHover(_depth, i);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        int i = Hit(e.Y);
        if (i < 0 || !_items[i].Enabled) return;
        int d = _depth;
        if (IsHandleCreated) BeginInvoke(new Action(() => _menu.OnPanelClick(d, i)));
        else _menu.OnPanelClick(d, i);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);
        float rad = S((float)Math.Max(2, OndaTheme.Radius - 2));
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            int t = _top[i], h = _h[i];
            if (it.IsSeparator)
            {
                using var pen = new Pen(c.Border);
                g.DrawLine(pen, S(10), t + h / 2, _w - S(10), t + h / 2);
                continue;
            }
            if (it.IsHeader)
            {
                Gfx.Text(g, it.Text, OndaTheme.FontSemiboldSmall, new Rectangle(S(14), t + S(6), _w - S(28), h - S(6)), c.TextMuted, Gfx.Left);
                continue;
            }
            var r = RowRect(i);
            bool sel = i == _sel, en = it.Enabled;
            if (sel && en) Gfx.FillRound(g, ColorX.Alpha(it.Danger ? c.Danger : c.Text, it.Danger ? 30 : 18), r, rad);
            var fg = !en ? ColorX.Blend(c.Text, c.Surface, 0.55f) : it.Danger ? c.Danger : c.Text;
            var muted = !en ? fg : it.Danger ? c.Danger : sel ? c.Text : c.TextMuted;

            int x = r.X + S(10);
            if (_iconCol)
            {
                var slot = new Rectangle(x, t, S(18), h);
                if (it.Checked) Gfx.Text(g, "", OndaTheme.IconFont, slot, en ? (it.Danger ? c.Danger : c.Primary) : fg, Gfx.Center);
                else if (it.Icon.Length > 0) Gfx.Text(g, it.Icon, OndaTheme.IconFont, slot, muted, Gfx.Center);
                x += S(28);
            }
            int right = r.Right - S(10);
            if (_hasArrow)
            {
                if (it.SubItems.Count > 0)
                    Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(right - S(12), t, S(12), h), muted, Gfx.Center);
                right -= S(18);
            }
            if (it.Shortcut.Length > 0)
            {
                int sw = Gfx.Measure(it.Shortcut, OndaTheme.FontSmall).Width;
                Gfx.Text(g, it.Shortcut, OndaTheme.FontSmall, new Rectangle(right - sw - S(2), t, sw + S(4), h),
                    en ? ColorX.Blend(c.TextMuted, c.Surface, 0.15f) : fg, Gfx.Center);
            }
            if (_hasShortcut) right -= S(28);
            Gfx.Text(g, it.Text, OndaTheme.Font, new Rectangle(x, t, Math.Max(0, right - x), h), fg, Gfx.Left);
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.MenuPopup;
    string IOndaAccessible.A11yName => OndaStrings.Current.A11yMenu;
    int IOndaAccessible.A11yChildCount => _items.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var it = _items[i];
        var rect = new Rectangle(0, _top[i], _w, _h[i]);
        if (it.IsSeparator) return new("", AccessibleRole.Separator, AccessibleStates.None, rect);
        if (it.IsHeader) return new(it.Text, AccessibleRole.StaticText, AccessibleStates.ReadOnly, rect);
        var st = AccessibleStates.Focusable | AccessibleStates.Selectable;
        if (!it.Enabled) st |= AccessibleStates.Unavailable;
        if (it.Checked) st |= AccessibleStates.Checked;
        if (it.SubItems.Count > 0) st |= AccessibleStates.HasPopup;
        if (i == _sel) st |= AccessibleStates.Selected | AccessibleStates.Focused;
        return new(it.Text, AccessibleRole.MenuItem, st, rect, it.Shortcut.Length > 0 ? it.Shortcut : null,
            it.Enabled ? (it.SubItems.Count > 0 ? OndaStrings.Current.ActionOpen : OndaStrings.Current.ActionClick) : null);
    }

    void IOndaAccessible.A11yChildAction(int i) => _menu.OnPanelClick(_depth, i);
}

/// <summary>Menü seviyesi: pencere + panel + açılış animasyonu durumu.</summary>
internal sealed class OndaMenuLevel
{
    public OndaMenuWindow Window = null!;
    public OndaMenuPanel Panel = null!;
    public Point End;
    public Point Offset;
    public readonly Stopwatch Clock = Stopwatch.StartNew();
    public bool Animating;
}
