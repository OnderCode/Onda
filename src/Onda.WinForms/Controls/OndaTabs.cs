using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>Sekme sayfası: <see cref="OndaTabs"/> içine eklenir, alanı sekme şeridinin altını doldurur.</summary>
[ToolboxItem(false)]
public class OndaTabPage : OndaPanel
{
    string _icon = "";
    string _badge = "";
    bool _closable;

    public OndaTabPage() { }
    public OndaTabPage(string text) { Text = text; }

    /// <summary>Sekme başlığındaki glif (Segoe Fluent/MDL2).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Changed(); } }

    /// <summary>Başlığın yanındaki rozet metni (boşsa yok).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Badge { get => _badge; set { _badge = value ?? ""; Changed(); } }

    /// <summary>true: sekmede kapatma (x) düğmesi görünür.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Closable { get => _closable; set { _closable = value; Changed(); } }

    [Browsable(true), Category("Onda")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text { get => base.Text; set => base.Text = value ?? ""; }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Changed(); }

    void Changed() => (Parent as OndaTabs)?.StripChanged();
}

/// <summary>Sekme olayı verisi.</summary>
public class OndaTabPageEventArgs : EventArgs
{
    public OndaTabPageEventArgs(OndaTabPage page) { Page = page; }
    public OndaTabPage Page { get; }
}

/// <summary>Sekme kapanırken: <see cref="CancelEventArgs.Cancel"/> true yapılırsa kapanmaz.</summary>
public class OndaTabClosingEventArgs : CancelEventArgs
{
    public OndaTabClosingEventArgs(OndaTabPage page) { Page = page; }
    public OndaTabPage Page { get; }
}

/// <summary>Sayfa koleksiyonu; Add/Remove sayfayı kontrolün içine alır/çıkarır.</summary>
public sealed class OndaTabPageCollection : Collection<OndaTabPage>
{
    readonly OndaTabs _owner;
    internal OndaTabPageCollection(OndaTabs owner) { _owner = owner; }

    protected override void InsertItem(int index, OndaTabPage item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (Contains(item)) throw new ArgumentException("Sayfa zaten ekli.", nameof(item));
        base.InsertItem(index, item);
        _owner.PageInserted(index, item);
    }

    protected override void RemoveItem(int index)
    {
        var p = this[index];
        base.RemoveItem(index);
        _owner.PageRemoved(index, p);
    }

    protected override void ClearItems()
    {
        while (Count > 0) RemoveAt(Count - 1);
    }

    protected override void SetItem(int index, OndaTabPage item)
    {
        RemoveAt(index);
        Insert(index, item);
    }
}

/// <summary>
/// Sekmeli kap: üstte çizilen sekme şeridi (kayan Primary çizgi, rozet, kapatma düğmesi, taşınca kaydırma okları),
/// altında seçili sayfa. Ctrl+Tab / Ctrl+Shift+Tab ile gezilir; şerit odaktayken ←/→.
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedIndexChanged")]
public class OndaTabs : OndaControl, IOndaAccessible
{
    int StripH => Dpi(42);
    int ArrowW => Dpi(26);
    int TabPad => Dpi(14);
    int Gap => Dpi(2);

    readonly OndaTabPageCollection _pages = null!;
    int _sel = -1, _hover = -1, _hoverClose = -1;
    int _scroll;
    float _ulX, _ulW;
    bool _ulInit;
    Rectangle[]? _rects;
    int _total;
    int _arrowHover; // -1 sol, 1 sağ, 0 yok

    /// <summary>Seçili sekme değişince.</summary>
    public event EventHandler? SelectedIndexChanged;
    /// <summary>Sekme kapatılmadan önce (iptal edilebilir).</summary>
    public event EventHandler<OndaTabClosingEventArgs>? TabClosing;
    /// <summary>Sekme kapatıldıktan sonra.</summary>
    public event EventHandler<OndaTabPageEventArgs>? TabClosed;

    public OndaTabs()
    {
        _pages = new OndaTabPageCollection(this);
        Size = new Size(Dpi(480), Dpi(300));
        TabStop = true;
    }

    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTabPageCollection TabPages => _pages;

    [Category("Onda"), DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _sel;
        set
        {
            if (_pages.Count == 0) value = -1;
            else value = MathX.Clamp(value, 0, _pages.Count - 1);
            if (value == _sel) return;
            _sel = value;
            ApplyVisibility();
            EnsureSelectedVisible();
            if (IsHandleCreated && Visible) Animate(); else SnapUnderline();
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            A11yNotify(AccessibleEvents.SelectionAdd, value);
            A11yNotify(AccessibleEvents.Focus, value);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTabPage? SelectedTab
    {
        get => _sel >= 0 && _sel < _pages.Count ? _pages[_sel] : null;
        set { int i = value == null ? -1 : _pages.IndexOf(value); if (i >= 0) SelectedIndex = i; }
    }

    /// <summary>Sayfa alanı (şeridin altı).</summary>
    [Browsable(false)]
    public Rectangle PageArea => new(0, StripH, Width, Math.Max(0, Height - StripH));

    // ---------------- Sayfa yönetimi ----------------

    internal void PageInserted(int index, OndaTabPage p)
    {
        p.Dock = DockStyle.None;
        p.Visible = false;
        Controls.Add(p);
        if (_sel >= index && _sel >= 0) _sel++;
        _rects = null;
        if (_sel < 0) { _sel = 0; SnapUnderline(); SelectedIndexChanged?.Invoke(this, EventArgs.Empty); }
        ApplyVisibility();
        LayoutPages();
        Invalidate();
    }

    internal void PageRemoved(int index, OndaTabPage p)
    {
        Controls.Remove(p);
        _rects = null;
        bool changed = false;
        if (_pages.Count == 0) { changed = _sel != -1; _sel = -1; }
        else if (index < _sel) _sel--;
        else if (index == _sel) { _sel = Math.Min(index, _pages.Count - 1); changed = true; }
        if (_hover >= _pages.Count) _hover = -1;
        _hoverClose = -1;
        ApplyVisibility();
        ClampScroll();
        SnapUnderline();
        Invalidate();
        if (changed) SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    void ApplyVisibility()
    {
        for (int i = 0; i < _pages.Count; i++) _pages[i].Visible = i == _sel;
        LayoutPages();
    }

    void LayoutPages()
    {
        var r = PageArea;
        foreach (var p in _pages) if (p.Bounds != r) p.Bounds = r;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_pages == null) return; // taban kurucu sırasında
        _rects = null;
        LayoutPages();
        ClampScroll();
    }

    internal void StripChanged() { _rects = null; ClampScroll(); Invalidate(); }

    /// <summary>Sekmeyi kapatma isteği: önce TabClosing, iptal edilmediyse kaldırır ve sayfayı yok eder.</summary>
    public bool CloseTab(OndaTabPage page)
    {
        if (!_pages.Contains(page)) return false;
        var args = new OndaTabClosingEventArgs(page);
        TabClosing?.Invoke(this, args);
        if (args.Cancel) return false;
        _pages.Remove(page);
        TabClosed?.Invoke(this, new OndaTabPageEventArgs(page));
        page.Dispose();
        return true;
    }

    /// <summary>Sonraki (+1) / önceki (-1) sekmeye döngüyle geçer.</summary>
    public void SelectNext(int dir)
    {
        if (_pages.Count == 0) return;
        SelectedIndex = (_sel + dir + _pages.Count) % _pages.Count;
    }

    // ---------------- Şerit yerleşimi ----------------

    bool Overflows => TotalWidth() > Width - Dpi(8);
    int ViewW => Overflows ? Width - ArrowW * 2 - Dpi(4) : Width;

    int TotalWidth() { Rects(); return _total; }

    Rectangle[] Rects()
    {
        if (_rects != null) return _rects;
        var res = new Rectangle[_pages.Count];
        int x = Dpi(4);
        for (int i = 0; i < res.Length; i++)
        {
            var p = _pages[i];
            int w = TabPad * 2;
            bool hasIcon = p.Icon.Length > 0;
            if (hasIcon) w += Dpi(16) + Dpi(6);
            w += TitleWidth(p);
            if (p.Badge.Length > 0) w += Dpi(8) + BadgeWidth(p.Badge);
            if (p.Closable) w += Dpi(8) + Dpi(18);
            res[i] = new Rectangle(x, 0, w, StripH);
            x += w + Gap;
        }
        _total = x + Dpi(2);
        _rects = res;
        return res;
    }

    int FullTitleWidth(OndaTabPage p) => Gfx.Measure(p.Text, OndaTheme.FontSemibold).Width;
    /// <summary>Çok uzun başlıklar 220 px'te "…" ile kesilir (tam ad ipucunda).</summary>
    int TitleWidth(OndaTabPage p) => Math.Min(FullTitleWidth(p), Dpi(220));

    int BadgeWidth(string s) => Math.Max(Dpi(20), Gfx.Measure(s, OndaTheme.FontSemiboldSmall).Width + Dpi(12));

    void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, Math.Max(0, TotalWidth() - ViewW));

    void EnsureSelectedVisible()
    {
        if (_sel < 0 || _sel >= _pages.Count) return;
        var r = Rects()[_sel];
        int view = ViewW;
        if (r.Left - _scroll < 0) _scroll = Math.Max(0, r.Left - Dpi(4));
        else if (r.Right - _scroll > view) _scroll = r.Right - view + Dpi(4);
        ClampScroll();
    }

    Rectangle LeftArrow => new(Width - ArrowW * 2 - Dpi(2), 0, ArrowW, StripH - Dpi(2));
    Rectangle RightArrow => new(Width - ArrowW, 0, ArrowW, StripH - Dpi(2));

    Rectangle CloseRect(Rectangle tab) => new(tab.Right - TabPad + Dpi(2) - Dpi(18), (StripH - Dpi(18)) / 2, Dpi(18), Dpi(18));

    void SnapUnderline()
    {
        if (_sel < 0 || _sel >= _pages.Count) { _ulInit = false; return; }
        var r = Rects()[_sel];
        _ulX = r.X; _ulW = r.Width; _ulInit = true;
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        if (_sel >= 0 && _sel < _pages.Count)
        {
            var r = Rects()[_sel];
            if (!_ulInit) { SnapUnderline(); }
            else
            {
                _ulX += (r.X - _ulX) * 0.3f; _ulW += (r.Width - _ulW) * 0.3f;
                if (Math.Abs(r.X - _ulX) < 0.5f && Math.Abs(r.Width - _ulW) < 0.5f) { _ulX = r.X; _ulW = r.Width; }
                else more = true;
            }
        }
        return more;
    }

    // ---------------- Fare / klavye ----------------

    int HitTab(Point p, out bool onClose)
    {
        onClose = false;
        if (p.Y < 0 || p.Y >= StripH || p.X >= ViewW) return -1;
        var rs = Rects();
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i]; r.Offset(-_scroll, 0);
            if (r.Contains(p))
            {
                if (_pages[i].Closable) onClose = CloseRect(r).Contains(p);
                return i;
            }
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTab(e.Location, out bool oc);
        int hc = oc ? h : -1;
        int ah = Overflows && LeftArrow.Contains(e.Location) ? -1 : Overflows && RightArrow.Contains(e.Location) ? 1 : 0;
        if (h != _hover || hc != _hoverClose || ah != _arrowHover)
        {
            _hover = h; _hoverClose = hc; _arrowHover = ah;
            Cursor = h >= 0 || ah != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
            UpdateTitleTip(h, oc);
        }
    }

    // Kesilen ya da yarım görünen sekme başlığının tam adı ipucunda
    void UpdateTitleTip(int h, bool onClose)
    {
        if (h >= 0 && !onClose)
        {
            var p = _pages[h];
            var r = Rects()[h]; r.Offset(-_scroll, 0);
            bool cut = FullTitleWidth(p) > TitleWidth(p) || r.Left < 0 || r.Right > ViewW;
            if (cut) { OndaTooltip.Show(this, r, p.Text); return; }
        }
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hover = -1; _hoverClose = -1; _arrowHover = 0;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Overflows)
        {
            if (LeftArrow.Contains(e.Location)) { ScrollBy(-Dpi(140)); return; }
            if (RightArrow.Contains(e.Location)) { ScrollBy(Dpi(140)); return; }
        }
        int i = HitTab(e.Location, out bool oc);
        if (i < 0) return;
        if (e.Button == MouseButtons.Middle) { if (_pages[i].Closable) CloseTab(_pages[i]); return; }
        if (e.Button != MouseButtons.Left) return;
        if (oc) { CloseTab(_pages[i]); return; }
        SelectedIndex = i;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Overflows && e.Y < StripH) ScrollBy(e.Delta > 0 ? -Dpi(100) : Dpi(100));
    }

    void ScrollBy(int d) { _scroll += d; ClampScroll(); Invalidate(); }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left && !e.Control) { SelectedIndex--; e.Handled = true; }
        else if (e.KeyCode == Keys.Right && !e.Control) { SelectedIndex++; e.Handled = true; }
        else if (e.KeyCode == Keys.Delete && SelectedTab is { Closable: true } t) { CloseTab(t); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_pages.Count > 1)
        {
            if (keyData == (Keys.Control | Keys.Tab)) { SelectNext(1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab)) { SelectNext(-1); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        // şerit zemini ve alt çizgi
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, 0, Width, StripH);
        using (var pen = new Pen(c.Border)) g.DrawLine(pen, 0, StripH - 1, Width, StripH - 1);
        if (_pages.Count == 0) return;

        var rs = Rects();
        int view = ViewW;
        var state = g.Save();
        g.SetClip(new Rectangle(0, 0, view, StripH));
        for (int i = 0; i < rs.Length; i++)
        {
            var p = _pages[i];
            var r = rs[i]; r.Offset(-_scroll, 0);
            if (r.Right < 0 || r.Left > view) continue;
            bool sel = i == _sel, hov = i == _hover;
            if (hov && !sel)
                Gfx.FillRound(g, ColorX.Alpha(c.Text, 14), new RectangleF(r.X, Dpi(6), r.Width, StripH - Dpi(12)), Dpi((float)OndaTheme.Radius));
            var col = sel ? c.Primary : hov ? c.Text : c.TextMuted;
            int x = r.X + TabPad;
            if (p.Icon.Length > 0)
            {
                Gfx.Text(g, p.Icon, OndaTheme.IconFont, new Rectangle(x, 0, Dpi(16), StripH - Dpi(2)), col, Gfx.Center);
                x += Dpi(22);
            }
            int tw = TitleWidth(p);
            Gfx.Text(g, p.Text, sel ? OndaTheme.FontSemibold : OndaTheme.Font, new Rectangle(x, 0, tw + Dpi(2), StripH - Dpi(2)),
                sel ? c.Text : col, Gfx.Left);
            x += tw + Dpi(8);
            if (p.Badge.Length > 0)
            {
                int bw = BadgeWidth(p.Badge);
                var br = new RectangleF(x, (StripH - Dpi(2) - Dpi(18)) / 2f, bw, Dpi(18));
                Gfx.FillRound(g, sel ? c.Primary : ColorX.Alpha(c.TextMuted, 50), br, Dpi(9f));
                Gfx.Text(g, p.Badge, OndaTheme.FontSemiboldSmall, Rectangle.Round(br), sel ? Color.White : c.Text, Gfx.Center);
            }
            if (p.Closable)
            {
                var cr = CloseRect(r);
                if (i == _hoverClose) Gfx.FillRound(g, ColorX.Alpha(c.Danger, 40), cr, Dpi(5f));
                Gfx.Text(g, "", OndaTheme.IconFontSmall, cr, i == _hoverClose ? c.Danger : c.TextMuted, Gfx.Center);
            }
        }
        // kayan çizgi
        if (_sel >= 0 && _sel < _pages.Count && _ulInit)
        {
            float ux = _ulX - _scroll;
            Gfx.FillRound(g, c.Primary, new RectangleF(ux + Dpi(6), StripH - Dpi(3), Math.Max(Dpi(4), _ulW - Dpi(12)), Dpi(3)), Dpi(1.5f));
        }
        g.Restore(state);

        if (Overflows)
        {
            DrawArrow(g, LeftArrow, "", _scroll > 0, _arrowHover == -1);
            DrawArrow(g, RightArrow, "", _scroll < _total - view, _arrowHover == 1);
        }
        if (ShowFocusRing && _sel >= 0 && _sel < rs.Length)
        {
            var r = rs[_sel]; r.Offset(-_scroll, 0);
            var state2 = g.Save();
            g.SetClip(new Rectangle(0, 0, view, StripH));
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), new RectangleF(r.X + Dpi(1), Dpi(5), r.Width - Dpi(2), StripH - Dpi(10)), Dpi((float)OndaTheme.Radius), Dpi(1.5f));
            g.Restore(state2);
        }
    }

    void DrawArrow(Graphics g, Rectangle r, string glyph, bool enabled, bool hover)
    {
        var c = C;
        if (hover && enabled) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), new RectangleF(r.X + Dpi(2), Dpi(8), r.Width - Dpi(4), StripH - Dpi(18)), Dpi(6f));
        Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, enabled ? c.Text : ColorX.Alpha(c.TextMuted, 90), Gfx.Center);
    }

    protected override void OnDpiScaleChanged() { _rects = null; _ulInit = false; SnapUnderline(); }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PageTabList;
    string IOndaAccessible.A11yName => OndaStrings.Current.A11yTabs;
    string? IOndaAccessible.A11yValue => SelectedTab?.Text;
    int IOndaAccessible.A11yChildCount => _pages.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var p = _pages[i];
        var r = Rects()[i]; r.Offset(-_scroll, 0);
        string name = p.Badge.Length > 0 ? p.Text + ", " + p.Badge : p.Text;
        return new(name, AccessibleRole.PageTab,
            AccessibleStates.Selectable | AccessibleStates.Focusable | (i == _sel ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None),
            r, null, OndaStrings.Current.ActionSelect);
    }

    void IOndaAccessible.A11yChildAction(int i) => SelectedIndex = i;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            foreach (var p in _pages.ToArray()) if (!p.IsDisposed) p.Dispose();
        base.Dispose(disposing);
    }
}
