using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

public sealed class OndaMenuItem
{
    public OndaMenuItem() { }
    public OndaMenuItem(string text, string icon, object? tag = null) { Text = text; Icon = icon; Tag = tag; }

    /// <summary>Menü satırında görünen metin.</summary>
    public string Text { get; set; } = "";
    /// <summary>Satırın solundaki Segoe Fluent Icons glifi.</summary>
    public string Icon { get; set; } = "";
    /// <summary>Sağdaki sayaç rozeti. Örn: "12".</summary>
    public string? Badge { get; set; }
    /// <summary>Öğeye bağlanan kullanıcı verisi.</summary>
    public object? Tag { get; set; }
    /// <summary>Doluysa öğe tıklanamayan bir grup başlığıdır (seçilemez).</summary>
    public bool IsHeader { get; set; }

    /// <summary>Verilen metinle bir grup başlığı öğesi oluşturur.</summary>
    public static OndaMenuItem Header(string text) => new() { Text = text, IsHeader = true };
}

/// <summary>
/// ERP yan menüsü: marka alanı, gruplu menü, rozetler, kayarak daralma,
/// kullanıcı kartı ve tek tıkla açık/koyu tema düğmesi.
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaSideMenu))]
public class OndaSideMenu : OndaControl, IOndaAccessible
{
    int BrandH => Dpi(72);
    int ItemH => Dpi(42);
    int HeaderItemH => Dpi(32);
    int UserH => Dpi(68);
    int ExpandedPx => Dpi(ExpandedWidth);
    int CollapsedPx => Dpi(CollapsedWidth);
    OndaMenuItem? _selected;
    int _hover = -1;  // menü satırı; -2 marka, -3 tema düğmesi
    bool _collapsed;
    float _scrollY, _targetY;   // öğe listesinin dikey kaydırması (cihaz pikseli)

    /// <summary>Seçili menü öğesi değişince.</summary>
    public event EventHandler? SelectedChanged;

    public OndaSideMenu()
    {
        Dock = DockStyle.Left;
        Width = ExpandedPx;
        Cursor = Cursors.Hand;
        TabStop = true;
        Resize += OnResized;
        MouseWheel += OnWheel;
    }

    /// <summary>Menü öğeleri (başlıklar dahil), görünme sırasıyla.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaMenuItem> Items { get; } = new();

    /// <summary>Marka alanındaki ana başlık.</summary>
    [Category("Onda"), DefaultValue("Onda")] public string Title { get; set; } = "Onda";
    /// <summary>Marka alanında başlığın altındaki küçük yazı.</summary>
    [Category("Onda"), DefaultValue("ERP")] public string Subtitle { get; set; } = "ERP";
    /// <summary>Alttaki kullanıcı kartında görünen ad; boşsa kart gösterilmez.</summary>
    [Category("Onda"), DefaultValue("")] public string UserName { get; set; } = "";
    /// <summary>Kullanıcı kartında adın altında görünen rol/unvan.</summary>
    [Category("Onda"), DefaultValue("")] public string UserRole { get; set; } = "";
    /// <summary>Açık/koyu tema düğmesini gösterir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool ShowThemeToggle { get; set; } = true;
    /// <summary>Menü açıkken genişlik (mantıksal px).</summary>
    [Category("Onda"), DefaultValue(256)] public int ExpandedWidth { get; set; } = 256;
    /// <summary>Menü daraltılmışken genişlik (mantıksal px).</summary>
    [Category("Onda"), DefaultValue(72)] public int CollapsedWidth { get; set; } = 72;

    /// <summary>Menü daraltılmış (yalnız ikon) mı; değişim kayarak animasyonla olur.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Collapsed
    {
        get => _collapsed;
        set { _collapsed = value; if (IsHandleCreated) Animate(); else Width = value ? CollapsedPx : ExpandedPx; A11yNotify(AccessibleEvents.StateChange); }
    }

    /// <summary>Seçili menü öğesi; başlık öğeleri seçilemez. Değişince <see cref="SelectedChanged"/> tetiklenir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaMenuItem? SelectedItem
    {
        get => _selected;
        set
        {
            if (_selected == value || value is { IsHeader: true }) return;
            _selected = value;
            Invalidate();
            SelectedChanged?.Invoke(this, EventArgs.Empty);
            int idx = value == null ? -1 : Items.IndexOf(value);
            if (idx >= 0) { A11yNotify(AccessibleEvents.SelectionAdd, idx); A11yNotify(AccessibleEvents.Focus, idx); }
        }
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        if (Math.Abs(_scrollY - _targetY) < 0.5f) _scrollY = _targetY;
        else { _scrollY += (_targetY - _scrollY) * 0.3f; more = true; }

        int target = _collapsed ? CollapsedPx : ExpandedPx;
        if (Width != target)
        {
            int step = Math.Max(Dpi(4), Math.Abs(target - Width) / 4);
            Width = Width < target ? Math.Min(target, Width + step) : Math.Max(target, Width - step);
            if (Width != target) more = true;
        }
        return more;
    }

    // ---------------- Kaydırma ----------------

    /// <summary>Alttaki kullanıcı/tema bölümünün yüksekliği (yoksa 0).</summary>
    int BottomH => UserName.Length > 0 || ShowThemeToggle ? UserH : 0;

    /// <summary>Kayan öğe listesinin görünür alanı: marka bölümünün altı, kullanıcı bölümünün üstü.</summary>
    Rectangle ListViewport => new(0, BrandH, Width, Math.Max(0, Height - BrandH - BottomH));

    /// <summary>Öğe listesinin kaydırılmamış toplam yüksekliği.</summary>
    int ContentHeight
    {
        get
        {
            int y = Dpi(8);
            foreach (var it in Items) y += it.IsHeader ? HeaderItemH : ItemH + Dpi(2);
            return y + Dpi(8);
        }
    }

    internal int MaxScroll => Math.Max(0, ContentHeight - ListViewport.Height);
    internal float ScrollOffset => _scrollY;
    internal float TargetScroll => _targetY;

    internal void ScrollTo(float y, bool smooth = true)
    {
        _targetY = MathX.Clamp(y, 0, MaxScroll);
        if (!smooth) _scrollY = _targetY;
        Animate();
    }

    /// <summary>Öğeyi görünür alana kaydırır.</summary>
    internal void EnsureVisible(OndaMenuItem item, bool smooth = true)
    {
        int idx = Items.IndexOf(item);
        if (idx < 0) return;
        int top = Dpi(8);
        for (int i = 0; i < idx; i++) top += Items[i].IsHeader ? HeaderItemH : ItemH + Dpi(2);
        int bottom = top + (item.IsHeader ? HeaderItemH : ItemH);
        int view = ListViewport.Height;
        if (top < _targetY)
        {
            // yukarı çıkarken üstteki başlık da görünsün
            int t = top;
            if (idx > 0 && Items[idx - 1].IsHeader) t -= HeaderItemH + Dpi(8);
            ScrollTo(Math.Max(0, t), smooth);
        }
        else if (bottom + Dpi(8) > _targetY + view) ScrollTo(bottom + Dpi(8) - view, smooth);
    }

    /// <summary>Konumdaki menü öğesinin sırası (başlık ve boşluk için -1).</summary>
    internal int HitTestItem(Point p)
    {
        if (!ListViewport.Contains(p)) return -1;
        foreach (var (i, it, r) in MenuRows()) if (!it.IsHeader && r.Contains(p)) return i;
        return -1;
    }

    // protected geçersiz kılma yerine olaylar: genel API büyümesin
    void OnResized(object? s, EventArgs e)
    {
        if (_targetY > MaxScroll) ScrollTo(_targetY);
    }

    void OnWheel(object? s, MouseEventArgs e)
    {
        if (MaxScroll <= 0) return;
        ScrollTo(_targetY - e.Delta / 120f * ItemH * 2);
        OnMouseMove(new MouseEventArgs(MouseButtons.None, 0, e.X, e.Y, 0));
    }

    /// <summary>0..1: metinlerin görünürlüğü (daralırken solar).</summary>
    float TextAlpha => MathX.Clamp((Width - CollapsedPx - Dpi(40)) / (float)Math.Max(1, ExpandedPx - CollapsedPx - Dpi(40)), 0f, 1f);

    IEnumerable<(int index, OndaMenuItem item, Rectangle r)> MenuRows()
    {
        int y = BrandH + Dpi(8) - (int)Math.Round(_scrollY);
        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i];
            int h = it.IsHeader ? HeaderItemH : ItemH;
            yield return (i, it, new Rectangle(Dpi(10), y, Width - Dpi(20), h));
            y += h + (it.IsHeader ? 0 : Dpi(2));
        }
    }

    Rectangle BrandRect => new(Dpi(14), Dpi(16), Dpi(40), Dpi(40));
    Rectangle ToggleRect => new(Width - Dpi(44), Dpi(22), Dpi(30), Dpi(30));
    Rectangle ThemeRect => new(Width - Dpi(48), Height - UserH + Dpi(18), Dpi(34), Dpi(34));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = -1;
        // sağdan sola: yerleşim soldan sağa hesaplanır, fare noktası yansıtılarak aranır
        var pt = IsRtl ? new Point(Width - 1 - e.X, e.Y) : e.Location;
        if (BrandRect.Contains(pt) || (!_collapsed && ToggleRect.Contains(pt))) h = -2;
        else if (ShowThemeToggle && TextAlpha > 0.5f && ThemeRect.Contains(pt)) h = -3;
        else h = HitTestItem(pt);
        if (h != _hover) { _hover = h; Invalidate(); UpdateCollapsedTip(h); }
        Cursor = h == -1 ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; OndaTooltip.Hide(); base.OnMouseLeave(e); }

    // Daraltılmışken öğe adı ipucu olarak sağda görünür
    void UpdateCollapsedTip(int h)
    {
        if (h >= 0 && h < Items.Count && _collapsed && Width <= CollapsedPx + Dpi(8))
            foreach (var (i, it, r) in MenuRows())
                if (i == h) { OndaTooltip.Show(this, RtlRect(r), it.Text, placement: IsRtl ? OndaTooltipPlacement.Auto : OndaTooltipPlacement.Right); return; }
        OndaTooltip.Hide();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_hover == -2) Collapsed = !Collapsed;
        else if (_hover == -3) OndaTheme.Toggle();
        else if (_hover >= 0 && _hover < Items.Count) { SelectedItem = Items[_hover]; EnsureVisible(Items[_hover]); }
    }

    private protected override bool SupportsRtl => true;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float ta = TextAlpha;
        bool rtl = IsRtl;
        // sağdan sola: aşağıdaki geometri soldan sağa hesaplanır, çizerken yansıtılır
        Rectangle M(Rectangle r) => rtl ? Mirror(r) : r;
        RectangleF MF(RectangleF r) => rtl ? RtlRect(r) : r;
        using (var bg = new SolidBrush(c.Surface)) g.FillRectangle(bg, ClientRectangle);
        int lineX = rtl ? 0 : Width - 1;
        using (var line = new Pen(c.Border)) g.DrawLine(line, lineX, 0, lineX, Height);

        // marka
        var br = BrandRect;
        var brM = M(br);
        using (var lg = new LinearGradientBrush(brM, c.Primary, ColorX.HueShift(c.Primary, 40), LinearGradientMode.ForwardDiagonal))
        using (var bp = Gfx.Round(brM, Dpi(11f)))
            g.FillPath(lg, bp);
        Gfx.Text(g, Title.Length > 0 ? Title.Substring(0, 1).ToUpperInvariant() : "O", OndaTheme.FontSemiboldLarge, brM, Color.White, Gfx.Center);
        if (ta > 0)
        {
            Gfx.Text(g, Title, OndaTheme.FontTitle, M(new Rectangle(br.Right + Dpi(12), br.Y + Dpi(1), Width - br.Right - Dpi(60), Dpi(22))), Fade(c.Text, ta));
            Gfx.Text(g, Subtitle, OndaTheme.FontSmall, M(new Rectangle(br.Right + Dpi(12), br.Y + Dpi(21), Width - br.Right - Dpi(60), Dpi(18))), Fade(c.TextMuted, ta));
            var tr = M(ToggleRect);
            if (_hover == -2) Gfx.FillRound(g, ColorX.Alpha(c.Text, 14), tr, Dpi(8f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, tr, Fade(c.TextMuted, ta), Gfx.Center);
        }

        // menü: yalnız öğe listesi kayar; marka ve kullanıcı bölümü sabit
        var oldClip = g.Clip;
        g.SetClip(ListViewport, CombineMode.Intersect);
        foreach (var (i, it, r) in MenuRows())
        {
            if (r.Bottom < BrandH) continue;
            if (r.Y > Height - BottomH) break;
            if (it.IsHeader)
            {
                if (ta > 0.05f) Gfx.Text(g, it.Text.ToUpper(System.Globalization.CultureInfo.CurrentCulture), OndaTheme.FontSemiboldSmall, M(new Rectangle(r.X + Dpi(10), r.Y + Dpi(6), r.Width, r.Height - Dpi(6))), Fade(c.TextMuted, ta));
                else using (var p = new Pen(c.Border)) g.DrawLine(p, r.X + Dpi(12), r.Y + r.Height / 2, r.Right - Dpi(12), r.Y + r.Height / 2);
                continue;
            }
            bool sel = it == _selected;
            if (sel)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, OndaTheme.Mode == OndaThemeMode.Light ? 26 : 45), M(r), Dpi((float)OndaTheme.Radius));
                Gfx.FillRound(g, c.Primary, MF(new RectangleF(r.X - Dpi(10), r.Y + Dpi(10), Dpi(4), r.Height - Dpi(20))), Dpi(2f));
            }
            else if (i == _hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 12), M(r), Dpi((float)OndaTheme.Radius));

            if (sel && ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 170), M(r), Dpi((float)OndaTheme.Radius), Dpi(1.5f));
            var fg = sel ? ColorX.Readable(c.Primary) : c.Text;
            int iconX = r.X + (CollapsedPx - Dpi(20)) / 2 - Dpi(10) - Dpi(2);
            Gfx.Text(g, it.Icon, OndaTheme.IconFont, M(new Rectangle(iconX, r.Y, Dpi(24), r.Height)), sel ? fg : c.TextMuted, Gfx.Center);
            if (ta > 0)
                Gfx.Text(g, it.Text, sel ? OndaTheme.FontSemibold : OndaTheme.Font, M(new Rectangle(iconX + Dpi(36), r.Y, r.Width - (iconX + Dpi(36) - r.X) - Dpi(40), r.Height)), Fade(fg, ta));

            if (!string.IsNullOrEmpty(it.Badge))
            {
                if (ta > 0.5f)
                {
                    int bw = Math.Max(Dpi(22), Gfx.Measure(it.Badge!, OndaTheme.FontSemiboldSmall).Width + Dpi(12));
                    var bb = MF(new RectangleF(r.Right - bw - Dpi(10), r.Y + (r.Height - Dpi(20)) / 2f, bw, Dpi(20)));
                    Gfx.FillRound(g, sel ? c.Primary : ColorX.Alpha(c.Primary, 30), bb, Dpi(10f));
                    Gfx.Text(g, it.Badge!, OndaTheme.FontSemiboldSmall, Rectangle.Round(bb), sel ? Color.White : ColorX.Readable(c.Primary), Gfx.Center);
                }
                else using (var dot = new SolidBrush(c.Danger)) { var dr = MF(new RectangleF(iconX + Dpi(18), r.Y + Dpi(9), Dpi(7), Dpi(7))); g.FillEllipse(dot, dr.X, dr.Y, dr.Width, dr.Height); }
            }
        }

        g.Clip = oldClip;
        oldClip.Dispose();
        PaintScrollbar(g, c);

        // kullanıcı kartı
        if (UserName.Length > 0)
        {
            int uy = Height - UserH;
            using (var p = new Pen(c.Border)) g.DrawLine(p, Dpi(12), uy, Width - Dpi(13), uy);
            var av0 = new Rectangle((CollapsedPx - Dpi(40)) / 2, uy + Dpi(14), Dpi(40), Dpi(40));
            var av = M(av0);
            using (var lg = new LinearGradientBrush(av, ColorX.HueShift(c.Primary, -30), ColorX.HueShift(c.Primary, 50), LinearGradientMode.ForwardDiagonal))
                g.FillEllipse(lg, av);
            string initials = string.Concat(UserName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpper(w[0])));
            Gfx.Text(g, initials, OndaTheme.FontSemibold, av, Color.White, Gfx.Center);
            if (ta > 0)
            {
                Gfx.Text(g, UserName, OndaTheme.FontSemibold, M(new Rectangle(av0.Right + Dpi(12), av0.Y + Dpi(1), Width - av0.Right - Dpi(66), Dpi(20))), Fade(c.Text, ta));
                Gfx.Text(g, UserRole, OndaTheme.FontSmall, M(new Rectangle(av0.Right + Dpi(12), av0.Y + Dpi(21), Width - av0.Right - Dpi(66), Dpi(18))), Fade(c.TextMuted, ta));
            }
        }
        if (ShowThemeToggle && ta > 0.5f)
        {
            var tr = M(ThemeRect);
            Gfx.FillRound(g, ColorX.Alpha(c.Text, _hover == -3 ? 22 : 10), tr, Dpi(10f));
            Gfx.Text(g, OndaTheme.Mode == OndaThemeMode.Light ? "" : "", OndaTheme.IconFont, tr, Fade(c.Text, ta), Gfx.Center);
        }
    }

    void PaintScrollbar(Graphics g, OndaPalette c)
    {
        int max = MaxScroll;
        if (max <= 0 || Width <= CollapsedPx / 2) return;
        var vp = ListViewport;
        int trackH = vp.Height - Dpi(8);
        int thumbH = Math.Max(Dpi(24), (int)(trackH * (vp.Height / (float)ContentHeight)));
        int thumbY = vp.Y + Dpi(4) + (int)((trackH - thumbH) * (_scrollY / max));
        bool moving = Math.Abs(_scrollY - _targetY) >= 0.5f;
        int alpha = moving ? 130 : 40 + (int)(90 * HoverT);
        Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, alpha), RtlRect(new RectangleF(Width - Dpi(7), thumbY, Dpi(3), thumbH)), Dpi(1.5f));
    }

    // ---------------- Klavye ----------------

    protected override bool IsInputKey(Keys k) => k is Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        int dir = e.KeyCode switch { Keys.Down => 1, Keys.Up => -1, _ => 0 };
        if (dir != 0 || e.KeyCode is Keys.Home or Keys.End)
        {
            int i = _selected == null ? -1 : Items.IndexOf(_selected);
            int n = Items.Count;
            if (e.KeyCode == Keys.Home) { i = -1; dir = 1; }
            else if (e.KeyCode == Keys.End) { i = n; dir = -1; }
            for (int k = i + dir; k >= 0 && k < n; k += dir)
                if (!Items[k].IsHeader) { SelectedItem = Items[k]; EnsureVisible(Items[k]); break; }
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => string.IsNullOrEmpty(Title) ? OndaStrings.Current.A11yMenu : Title;
    string? IOndaAccessible.A11yValue => _selected?.Text;
    AccessibleStates IOndaAccessible.A11yState => _collapsed ? AccessibleStates.Collapsed : AccessibleStates.Expanded;
    int IOndaAccessible.A11yChildCount => Items.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var it = Items[i];
        var bounds = RtlRect(MenuRows().FirstOrDefault(r => r.index == i).r);
        if (it.IsHeader) return new(it.Text, AccessibleRole.StaticText, AccessibleStates.ReadOnly, bounds);
        bool sel = it == _selected;
        string name = string.IsNullOrEmpty(it.Badge) ? it.Text : it.Text + ", " + it.Badge;
        return new(name, AccessibleRole.ListItem,
            AccessibleStates.Selectable | AccessibleStates.Focusable | (sel ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None),
            bounds, null, OndaStrings.Current.ActionOpen);
    }

    void IOndaAccessible.A11yChildAction(int i) { if (i >= 0 && i < Items.Count) SelectedItem = Items[i]; }

    // GDI metni saydamlığı desteklemez; zemin rengine doğru karıştırarak soldururuz
    static Color Fade(Color c, float a) => ColorX.Blend(OndaTheme.Colors.Surface, c, a);
}
