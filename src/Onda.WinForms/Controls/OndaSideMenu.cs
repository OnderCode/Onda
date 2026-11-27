using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

public sealed class OndaMenuItem
{
    public OndaMenuItem() { }
    public OndaMenuItem(string text, string icon, object? tag = null) { Text = text; Icon = icon; Tag = tag; }

    public string Text { get; set; } = "";
    public string Icon { get; set; } = "";
    /// <summary>Sağdaki sayaç rozeti. Örn: "12".</summary>
    public string? Badge { get; set; }
    public object? Tag { get; set; }
    public bool IsHeader { get; set; }

    public static OndaMenuItem Header(string text) => new() { Text = text, IsHeader = true };
}

/// <summary>
/// ERP yan menüsü: marka alanı, gruplu menü, rozetler, kayarak daralma,
/// kullanıcı kartı ve tek tıkla açık/koyu tema düğmesi.
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedChanged")]
public class OndaSideMenu : OndaControl
{
    const int BrandH = 72, ItemH = 42, HeaderItemH = 32, UserH = 68;
    OndaMenuItem? _selected;
    int _hover = -1;  // menü satırı; -2 marka, -3 tema düğmesi
    bool _collapsed;

    public event EventHandler? SelectedChanged;

    public OndaSideMenu()
    {
        Dock = DockStyle.Left;
        Width = ExpandedWidth;
        Cursor = Cursors.Hand;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaMenuItem> Items { get; } = new();

    [Category("Onda"), DefaultValue("Onda")] public string Title { get; set; } = "Onda";
    [Category("Onda"), DefaultValue("ERP")] public string Subtitle { get; set; } = "ERP";
    [Category("Onda"), DefaultValue("")] public string UserName { get; set; } = "";
    [Category("Onda"), DefaultValue("")] public string UserRole { get; set; } = "";
    [Category("Onda"), DefaultValue(true)] public bool ShowThemeToggle { get; set; } = true;
    [Category("Onda"), DefaultValue(256)] public int ExpandedWidth { get; set; } = 256;
    [Category("Onda"), DefaultValue(72)] public int CollapsedWidth { get; set; } = 72;

    [Category("Onda"), DefaultValue(false)]
    public bool Collapsed
    {
        get => _collapsed;
        set { _collapsed = value; if (IsHandleCreated) Animate(); else Width = value ? CollapsedWidth : ExpandedWidth; }
    }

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
        }
    }

    protected override bool OnAnimate()
    {
        int target = _collapsed ? CollapsedWidth : ExpandedWidth;
        if (Width == target) return false;
        int step = Math.Max(4, Math.Abs(target - Width) / 4);
        Width = Width < target ? Math.Min(target, Width + step) : Math.Max(target, Width - step);
        return Width != target;
    }

    /// <summary>0..1: metinlerin görünürlüğü (daralırken solar).</summary>
    float TextAlpha => Math.Clamp((Width - CollapsedWidth - 40) / (float)Math.Max(1, ExpandedWidth - CollapsedWidth - 40), 0f, 1f);

    IEnumerable<(int index, OndaMenuItem item, Rectangle r)> MenuRows()
    {
        int y = BrandH + 8;
        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i];
            int h = it.IsHeader ? HeaderItemH : ItemH;
            yield return (i, it, new Rectangle(10, y, Width - 20, h));
            y += h + (it.IsHeader ? 0 : 2);
        }
    }

    Rectangle BrandRect => new(14, 16, 40, 40);
    Rectangle ToggleRect => new(Width - 44, 22, 30, 30);
    Rectangle ThemeRect => new(Width - 48, Height - UserH + 18, 34, 34);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = -1;
        if (BrandRect.Contains(e.Location) || (!_collapsed && ToggleRect.Contains(e.Location))) h = -2;
        else if (ShowThemeToggle && TextAlpha > 0.5f && ThemeRect.Contains(e.Location)) h = -3;
        else foreach (var (i, it, r) in MenuRows()) if (!it.IsHeader && r.Contains(e.Location)) { h = i; break; }
        if (h != _hover) { _hover = h; Invalidate(); }
        Cursor = h == -1 ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_hover == -2) Collapsed = !Collapsed;
        else if (_hover == -3) OndaTheme.Toggle();
        else if (_hover >= 0 && _hover < Items.Count) SelectedItem = Items[_hover];
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float ta = TextAlpha;
        using (var bg = new SolidBrush(c.Surface)) g.FillRectangle(bg, ClientRectangle);
        using (var line = new Pen(c.Border)) g.DrawLine(line, Width - 1, 0, Width - 1, Height);

        // marka
        var br = BrandRect;
        using (var lg = new LinearGradientBrush(br, c.Primary, ColorX.HueShift(c.Primary, 40), LinearGradientMode.ForwardDiagonal))
        using (var bp = Gfx.Round(br, 11))
            g.FillPath(lg, bp);
        Gfx.Text(g, Title.Length > 0 ? Title[..1].ToUpperInvariant() : "O", OndaTheme.FontSemiboldLarge, br, Color.White, Gfx.Center);
        if (ta > 0)
        {
            Gfx.Text(g, Title, OndaTheme.FontTitle, new Rectangle(br.Right + 12, br.Y + 1, Width - br.Right - 60, 22), Fade(c.Text, ta));
            Gfx.Text(g, Subtitle, OndaTheme.FontSmall, new Rectangle(br.Right + 12, br.Y + 21, Width - br.Right - 60, 18), Fade(c.TextMuted, ta));
            var tr = ToggleRect;
            if (_hover == -2) Gfx.FillRound(g, ColorX.Alpha(c.Text, 14), tr, 8);
            Gfx.Text(g, "", OndaTheme.IconFontSmall, tr, Fade(c.TextMuted, ta), Gfx.Center);
        }

        // menü
        foreach (var (i, it, r) in MenuRows())
        {
            if (r.Bottom > Height - UserH) break;
            if (it.IsHeader)
            {
                if (ta > 0.05f) Gfx.Text(g, it.Text.ToUpper(System.Globalization.CultureInfo.CurrentCulture), OndaTheme.FontSemiboldSmall, new Rectangle(r.X + 10, r.Y + 6, r.Width, r.Height - 6), Fade(c.TextMuted, ta));
                else using (var p = new Pen(c.Border)) g.DrawLine(p, r.X + 12, r.Y + r.Height / 2, r.Right - 12, r.Y + r.Height / 2);
                continue;
            }
            bool sel = it == _selected;
            if (sel)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, OndaTheme.Mode == OndaThemeMode.Light ? 26 : 45), r, OndaTheme.Radius);
                Gfx.FillRound(g, c.Primary, new RectangleF(r.X - 10, r.Y + 10, 4, r.Height - 20), 2);
            }
            else if (i == _hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 12), r, OndaTheme.Radius);

            var fg = sel ? ColorX.Readable(c.Primary) : c.Text;
            int iconX = r.X + (CollapsedWidth - 20) / 2 - 10 - 2;
            Gfx.Text(g, it.Icon, OndaTheme.IconFont, new Rectangle(iconX, r.Y, 24, r.Height), sel ? fg : c.TextMuted, Gfx.Center);
            if (ta > 0)
                Gfx.Text(g, it.Text, sel ? OndaTheme.FontSemibold : OndaTheme.Font, new Rectangle(iconX + 36, r.Y, r.Width - (iconX + 36 - r.X) - 40, r.Height), Fade(fg, ta));

            if (!string.IsNullOrEmpty(it.Badge))
            {
                if (ta > 0.5f)
                {
                    int bw = Math.Max(22, Gfx.Measure(it.Badge, OndaTheme.FontSemiboldSmall).Width + 12);
                    var bb = new RectangleF(r.Right - bw - 10, r.Y + (r.Height - 20) / 2f, bw, 20);
                    Gfx.FillRound(g, sel ? c.Primary : ColorX.Alpha(c.Primary, 30), bb, 10);
                    Gfx.Text(g, it.Badge, OndaTheme.FontSemiboldSmall, Rectangle.Round(bb), sel ? Color.White : ColorX.Readable(c.Primary), Gfx.Center);
                }
                else using (var dot = new SolidBrush(c.Danger)) g.FillEllipse(dot, iconX + 18, r.Y + 9, 7, 7);
            }
        }

        // kullanıcı kartı
        if (UserName.Length > 0)
        {
            int uy = Height - UserH;
            using (var p = new Pen(c.Border)) g.DrawLine(p, 12, uy, Width - 13, uy);
            var av = new Rectangle((CollapsedWidth - 40) / 2, uy + 14, 40, 40);
            using (var lg = new LinearGradientBrush(av, ColorX.HueShift(c.Primary, -30), ColorX.HueShift(c.Primary, 50), LinearGradientMode.ForwardDiagonal))
                g.FillEllipse(lg, av);
            string initials = string.Concat(UserName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpper(w[0])));
            Gfx.Text(g, initials, OndaTheme.FontSemibold, av, Color.White, Gfx.Center);
            if (ta > 0)
            {
                Gfx.Text(g, UserName, OndaTheme.FontSemibold, new Rectangle(av.Right + 12, av.Y + 1, Width - av.Right - 66, 20), Fade(c.Text, ta));
                Gfx.Text(g, UserRole, OndaTheme.FontSmall, new Rectangle(av.Right + 12, av.Y + 21, Width - av.Right - 66, 18), Fade(c.TextMuted, ta));
            }
        }
        if (ShowThemeToggle && ta > 0.5f)
        {
            var tr = ThemeRect;
            Gfx.FillRound(g, ColorX.Alpha(c.Text, _hover == -3 ? 22 : 10), tr, 10);
            Gfx.Text(g, OndaTheme.Mode == OndaThemeMode.Light ? "" : "", OndaTheme.IconFont, tr, Fade(c.Text, ta), Gfx.Center);
        }
    }

    // GDI metni saydamlığı desteklemez; zemin rengine doğru karıştırarak soldururuz
    static Color Fade(Color c, float a) => ColorX.Blend(OndaTheme.Colors.Surface, c, a);
}
