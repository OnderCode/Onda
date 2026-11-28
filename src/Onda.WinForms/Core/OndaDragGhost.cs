using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Onda;

/// <summary>
/// Sürükle-bırak "hayaleti": öğe 2x süper örneklemeyle bir bitmap'e çizilir, fareyle birlikte
/// gölgeli ve hafif büyütülmüş (kalkmış) görünümde taşınır.
/// </summary>
internal static class OndaDragGhost
{
    public const int Scale = 2;

    /// <summary>w×h mantıksal piksellik, 2x çözünürlüklü saydam bitmap; <paramref name="paint"/> mantıksal koordinatta çizer.</summary>
    public static Bitmap Make(int w, int h, int dpi, Action<Graphics> paint)
    {
        var bmp = new Bitmap(Math.Max(1, w) * Scale, Math.Max(1, h) * Scale, PixelFormat.Format32bppPArgb);
        bmp.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.Smooth();
        g.ScaleTransform(Scale, Scale);
        paint(g);
        return bmp;
    }

    /// <summary>Ölçekli/dönen grafikte TextRenderer çalışmaz; hayalet içinde yazı GDI+ ile çizilir.</summary>
    public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags)
    {
        var old = g.TextRenderingHint;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        using var fmt = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
        {
            Trimming = (flags & TextFormatFlags.EndEllipsis) != 0 ? StringTrimming.EllipsisCharacter : StringTrimming.None,
            LineAlignment = StringAlignment.Center,
            Alignment = (flags & TextFormatFlags.HorizontalCenter) != 0 ? StringAlignment.Center : StringAlignment.Near,
        };
        using var br = new SolidBrush(c);
        // GDI+ ve TextRenderer ölçüleri ayrışır; kısaltma yalnız gerçekten taşan yazıda olsun
        g.DrawString(s, f, br, new Rectangle(r.X, r.Y, (int)(r.Width * 1.12f) + 4, r.Height), fmt);
        g.TextRenderingHint = old;
    }

    /// <summary>
    /// Hayaleti <paramref name="topLeft"/> konumuna çizer. <paramref name="body"/> bitmap içindeki kartın (gölge verilecek) alanı;
    /// <paramref name="lift"/> 0..1 kalkma derecesi (gölge derinliği), <paramref name="zoom"/> büyütme.
    /// </summary>
    public static void Draw(Graphics g, Bitmap bmp, PointF topLeft, RectangleF body, float radius, float zoom, float lift, float k)
    {
        float w = bmp.Width / (float)Scale, h = bmp.Height / (float)Scale;
        var st = g.Save();
        g.Smooth();
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TranslateTransform(topLeft.X + body.X + body.Width / 2f, topLeft.Y + body.Y + body.Height / 2f);
        g.ScaleTransform(zoom, zoom);
        g.TranslateTransform(-(body.X + body.Width / 2f), -(body.Y + body.Height / 2f));

        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        int baseA = light ? 36 : 100;
        lift = MathX.Clamp(lift, 0f, 1f);
        for (int i = 6; i >= 1; i--)
        {
            float s = i * 1.7f * k * lift;
            int a = (int)(baseA * lift / (1 + i * 0.55f));
            Gfx.FillRound(g, Color.FromArgb(Math.Max(0, a), 0, 0, 0),
                new RectangleF(body.X - s, body.Y - s + 6f * k * lift, body.Width + 2 * s, body.Height + 2 * s), radius + s);
        }
        g.DrawImage(bmp, new RectangleF(0, 0, w, h), new RectangleF(0, 0, bmp.Width, bmp.Height), GraphicsUnit.Pixel);
        g.Restore(st);
    }

    /// <summary>Kesikli çizgili yer tutucu (sürüklenen öğenin kaynak/hedef boşluğu).</summary>
    public static void Placeholder(Graphics g, RectangleF r, float radius, Color accent, float k)
    {
        Gfx.FillRound(g, ColorX.Alpha(accent, 14), r, radius);
        using var path = Gfx.Round(new RectangleF(r.X + 0.75f * k, r.Y + 0.75f * k, r.Width - 1.5f * k, r.Height - 1.5f * k), radius);
        using var pen = new Pen(ColorX.Alpha(accent, 110), 1.5f * k) { DashStyle = DashStyle.Dash };
        g.DrawPath(pen, path);
    }
}
