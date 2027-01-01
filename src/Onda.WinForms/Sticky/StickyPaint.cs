using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Yapışkan notun renkleri ve alanın kıvrılan köşesi.</summary>
internal static class StickyPaint
{
    static bool Dark => OndaTheme.Mode == OndaThemeMode.Dark;

    /// <summary>Not kâğıdı: temanın yüzeyine karışmış uyarı rengi.</summary>
    public static Color Paper => ColorX.Blend(OndaTheme.Colors.Surface, OndaTheme.Colors.Warning, Dark ? 0.13f : 0.14f);

    public static Color Edge => ColorX.Blend(OndaTheme.Colors.Border, OndaTheme.Colors.Warning, Dark ? 0.45f : 0.55f);

    /// <summary>Kâğıdın üstündeki küçük yazı: temanın soluk rengi kâğıtta fazla silik kalır.</summary>
    public static Color Muted => ColorX.Blend(OndaTheme.Colors.TextMuted, OndaTheme.Colors.Text, 0.3f);

    /// <summary>Dikdörtgenin üst köşesini kıvırır: sağ üst, sağdan solada sol üst.</summary>
    public static void Fold(Graphics g, RectangleF r, float size, float radius, bool left)
    {
        if (r.Width < size || r.Height < size) return;
        var col = OndaTheme.Colors.Warning;
        float x = left ? r.X : r.Right, inner = left ? r.X + size : r.Right - size;
        var st = g.Save();
        g.Smooth();
        using (var clip = Gfx.Round(r, radius)) g.SetClip(clip, CombineMode.Intersect);
        using (var b = new SolidBrush(col)) g.FillPolygon(b, new[] { new PointF(inner, r.Y), new PointF(x, r.Y), new PointF(x, r.Y + size) });
        using (var p = new Pen(ColorX.Shade(col, Dark ? 0.35f : -0.3f), Math.Max(1f, size / 11f))) g.DrawLine(p, inner, r.Y, x, r.Y + size);
        g.Restore(st);
    }
}
