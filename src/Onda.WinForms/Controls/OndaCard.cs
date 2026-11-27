using System.ComponentModel;

namespace Onda;

/// <summary>Başlıklı, yuvarlak köşeli kart. İçine kontrol bırakılabilir (designer destekli).</summary>
[ToolboxItem(true)]
public class OndaCard : Panel
{
    int HeaderH => OndaDpi.ScaleFor(52, DeviceDpi);
    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
    float Dpi(float px) => OndaDpi.ScaleFor(px, DeviceDpi);
    string _title = "", _icon = "";

    public OndaCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Padding = new Padding(Dpi(16));
        Size = new Size(Dpi(320), Dpi(200));
        OndaTheme.Changed += ThemeChanged;
    }

    [Category("Onda"), DefaultValue("")]
    public string Title { get => _title; set { _title = value ?? ""; PerformLayout(); Invalidate(); } }

    /// <summary>Başlığın solundaki ikon glifi.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Invalidate(); } }

    /// <summary>İçerik alanının başladığı Y (başlık varsa başlığın altı).</summary>
    [Browsable(false)]
    public int ContentTop => _title.Length > 0 ? HeaderH + Padding.Top : Padding.Top;

    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            if (_title.Length == 0) return r;
            return new Rectangle(r.X, r.Y + HeaderH, r.Width, Math.Max(0, r.Height - HeaderH));
        }
    }

    void ThemeChanged(object? s, EventArgs e) { if (!IsDisposed) Invalidate(true); }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        PerformLayout();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = OndaTheme.Colors;
        var r = new RectangleF(0, 0, Width, Height);
        float rad = Dpi((float)OndaTheme.Radius + 4);

        Gfx.FillRound(g, c.Surface, r, rad);
        Gfx.DrawRound(g, c.Border, r, rad);

        if (_title.Length > 0)
        {
            int x = Dpi(16);
            if (_icon.Length > 0)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 30), new RectangleF(x, Dpi(12), Dpi(28), Dpi(28)), Dpi(7f));
                Gfx.Text(g, _icon, OndaTheme.IconFont, new Rectangle(x, Dpi(12), Dpi(28), Dpi(28)), c.Primary, Gfx.Center);
                x += Dpi(38);
            }
            Gfx.Text(g, _title, OndaTheme.FontTitle, new Rectangle(x, 0, Width - x - Dpi(16), HeaderH), c.Text);
            using var p = new Pen(c.Border);
            g.DrawLine(p, 1, HeaderH - 1, Width - 2, HeaderH - 1);
        }
        base.OnPaint(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
