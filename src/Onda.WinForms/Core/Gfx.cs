using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Çizim yardımcıları.</summary>
public static class Gfx
{
    public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
    public const TextFormatFlags Left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

    public static void Smooth(this Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 1) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, Color c, RectangleF r, float radius)
    {
        if (c.A == 0) return;
        using var path = Round(r, radius);
        using var b = new SolidBrush(c);
        g.FillPath(b, path);
    }

    public static void DrawRound(Graphics g, Color c, RectangleF r, float radius, float width = 1f)
    {
        if (c.A == 0) return;
        float i = width / 2f;
        using var path = Round(new RectangleF(r.X + i, r.Y + i, r.Width - width, r.Height - width), radius);
        using var p = new Pen(c, width);
        g.DrawPath(p, path);
    }

    /// <remarks>
    /// TextRenderer (GDI), PreserveGraphicsClipping verilmezse Graphics'in kırpma alanını yok sayar: kaydırılan bir
    /// listede yazılar başlığın ve filtre satırının üstüne taşar. Bayrak her zaman eklenir.
    /// </remarks>
    public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags = Left)
        => TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.PreserveGraphicsClipping);

    public static Size Measure(string s, Font f) => TextRenderer.MeasureText(s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
}
