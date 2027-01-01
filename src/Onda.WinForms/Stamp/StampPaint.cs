using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Kaşenin çizimi: eğik çift çerçeve, silik mürekkep. Aynı kaşe her açılışta aynı görünür.</summary>
internal static class StampPaint
{
    public static Color Ink(OndaMessageKind? kind)
    {
        var c = OndaTheme.Colors;
        var ink = kind switch
        {
            OndaMessageKind.Success => c.Success,
            OndaMessageKind.Warning => c.Warning,
            OndaMessageKind.Error => c.Danger,
            null => c.TextMuted, // tanımı kalkmış kaşe
            _ => OndaTheme.Accent,
        };
        return OndaTheme.Mode == OndaThemeMode.Dark ? ColorX.Blend(ink, Color.White, 0.18f) : ink; // koyu zeminde silik mürekkep kaybolur
    }

    /// <summary>Metinden değişmeyen sayı: string.GetHashCode her çalıştırmada başkadır.</summary>
    internal static uint Seed(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) h = unchecked((h ^ ch) * 16777619);
        return h == 0 ? 1 : h;
    }

    internal static float Angle(uint seed) => -9f + seed % 50 / 10f; // −9° … −4°

    /// <summary>Kaşeyi saydam bitmap'e çizer. <paramref name="hint"/> verilirse altına düz bir satır ekler (taşınırken).</summary>
    public static Bitmap Render(string name, string line, Color ink, int dpi, float scale, uint seed, bool rtl, string hint = "")
    {
        float S(float px) => px * dpi / 96f * scale;
        var format = OndaPeek.TextFormat(rtl, false);
        format.Alignment = StringAlignment.Center;
        format.LineAlignment = StringAlignment.Center;
        format.FormatFlags &= ~StringFormatFlags.LineLimit; // kutuya kıl payı sığmayan satır hiç çizilmiyor
        float pt = 19f * scale;
        var family = OndaTheme.FontSemibold.FontFamily;
        var big = new Font(family, pt, FontStyle.Bold);
        var small = new Font(family, Math.Max(5f, 8.5f * scale), FontStyle.Bold);
        try
        {
            SizeF n, l, h;
            using (var one = new Bitmap(1, 1))
            using (var mg = OndaPeek.TextGraphics(one, dpi))
            {
                SizeF M(string s, Font f) => s.Length == 0 ? SizeF.Empty : mg.MeasureString(s, f, int.MaxValue, format);
                n = M(name, big);
                if (n.Width > S(280))
                {
                    var fit = new Font(family, pt * S(280) / n.Width, FontStyle.Bold);
                    big.Dispose();
                    big = fit;
                    n = M(name, big);
                }
                l = M(line, small);
                h = M(hint, OndaTheme.FontSmall);
            }
            float w = Math.Max(S(128), Math.Max(n.Width, Math.Min(l.Width, S(240))) + S(34));
            float ht = n.Height + (line.Length > 0 ? l.Height + S(1) : 0) + S(16);
            float angle = Angle(seed);
            double rad = angle * Math.PI / 180, cos = Math.Abs(Math.Cos(rad)), sin = Math.Abs(Math.Sin(rad));
            int bw = (int)Math.Ceiling(w * cos + ht * sin) + 4, bh = (int)Math.Ceiling(w * sin + ht * cos) + 4;
            float hintH = hint.Length > 0 ? h.Height + OndaDpi.ScaleFor(8f, dpi) : 0, hintW = h.Width + OndaDpi.ScaleFor(18f, dpi);
            // ipucu satırı kaşeyi kaydırmasın: bitmap'in ortası kaşenin ortasıdır
            int tw = hint.Length > 0 ? Math.Max(bw, (int)Math.Ceiling(hintW) + 2) : bw, th = bh + 2 * (int)Math.Ceiling(hintH);

            var bmp = new Bitmap(tw, th, PixelFormat.Format32bppPArgb);
            using var g = OndaPeek.TextGraphics(bmp, dpi);
            g.Smooth();
            g.TextRenderingHint = TextRenderingHint.AntiAlias; // eğik yazı ızgaraya oturtulmaz
            var st = g.Save();
            g.TranslateTransform(tw / 2f, th / 2f);
            g.RotateTransform(angle);
            var box = new RectangleF(-w / 2, -ht / 2, w, ht);
            Gfx.FillRound(g, ColorX.Alpha(OndaTheme.Colors.Surface, 120), box, S(7));
            Gfx.FillRound(g, ColorX.Alpha(ink, 20), box, S(7));
            var outer = RectangleF.Inflate(box, -S(2), -S(2));
            Gfx.DrawRound(g, ink, outer, S(6), Math.Max(1.4f, S(2.6f)));
            Gfx.DrawRound(g, ink, RectangleF.Inflate(outer, -S(4), -S(4)), S(3), Math.Max(0.7f, S(1)));
            using (var b = new SolidBrush(ink))
            {
                float top = box.Y + S(8);
                g.DrawString(name, big, b, new RectangleF(box.X, top, w, n.Height), format);
                if (line.Length > 0) g.DrawString(line, small, b, new RectangleF(box.X + S(14), top + n.Height + S(1), w - S(28), l.Height + 1), format);
            }
            g.Restore(st);
            g.Flush();
            Wear(bmp, seed, Math.Max(2f, S(9)));

            if (hint.Length > 0)
            {
                var c = OndaTheme.Colors;
                var pill = new RectangleF((tw - hintW) / 2, th - hintH + 1, hintW, hintH - 2);
                Gfx.FillRound(g, c.Text, pill, pill.Height / 2);
                using var b = new SolidBrush(c.Surface);
                g.DrawString(hint, OndaTheme.FontSmall, b, pill, format);
            }
            return bmp;
        }
        finally { big.Dispose(); small.Dispose(); format.Dispose(); }
    }

    /// <summary>Mürekkebi yer yer silikleştirir.</summary>
    static void Wear(Bitmap bmp, uint seed, float cell)
    {
        static float Rnd(uint seed, int x, int y)
        {
            uint h = unchecked(seed ^ (uint)x * 374761393u ^ (uint)y * 668265263u);
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        try
        {
            var px = new byte[data.Stride * h];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            for (int y = 0; y < h; y++)
            {
                int gy = (int)(y / cell);
                float fy = y / cell - gy;
                for (int x = 0; x < w; x++)
                {
                    int i = y * data.Stride + x * 4;
                    if (px[i + 3] == 0) continue;
                    int gx = (int)(x / cell);
                    float fx = x / cell - gx;
                    float a = OndaMotion.Lerp(Rnd(seed, gx, gy), Rnd(seed, gx + 1, gy), fx), b = OndaMotion.Lerp(Rnd(seed, gx, gy + 1), Rnd(seed, gx + 1, gy + 1), fx);
                    float k = 0.66f + 0.42f * OndaMotion.Lerp(a, b, fy) - 0.16f * Rnd(seed + 7, x, y);
                    k = MathX.Clamp(k, 0.45f, 0.95f);
                    for (int c = 0; c < 4; c++) px[i + c] = (byte)(px[i + c] * k);
                }
            }
            Marshal.Copy(px, 0, data.Scan0, px.Length);
        }
        finally { bmp.UnlockBits(data); }
    }

    /// <summary>Tablodaki küçük kaşe. Hücre boşsa başa, doluysa sona yaslanır.</summary>
    public static void Small(Graphics g, string name, string more, Color ink, Rectangle cell, int dpi, bool atEnd)
    {
        int S(int px) => OndaDpi.ScaleFor(px, dpi);
        using var font = new Font(OndaTheme.FontSmall, FontStyle.Bold);
        int pad = S(8), moreW = more.Length > 0 ? Gfx.Measure(more, font).Width + S(6) : 0;
        int w = Math.Min(Gfx.Measure(name, font).Width + S(14), cell.Width - pad * 2 - moreW), h = Math.Min(S(20), cell.Height - S(10));
        if (w < S(24) || h < S(10)) return;
        int x = atEnd ? cell.Right - pad - moreW - w : cell.X + pad;
        var r = new Rectangle(x, cell.Y + (cell.Height - h) / 2, w, h);
        var st = g.Save();
        g.Smooth();
        g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
        if (Gfx.Ambient == RtlMode.Transform) g.ScaleTransform(-1, 1); // tablo yansıtılmış çiziliyor: yazı ters çıkmasın
        g.RotateTransform(-Math.Min(4f, 260f / w)); // uzun kaşe satırdan taşmasın
        var box = new RectangleF(-w / 2f, -h / 2f, w, h);
        Gfx.FillRound(g, ColorX.Alpha(OndaTheme.Colors.Surface, 215), box, S(4));
        Gfx.FillRound(g, ColorX.Alpha(ink, 22), box, S(4));
        Gfx.DrawRound(g, ink, box, S(4), Math.Max(1f, S(1) * 1.3f));
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (var f = OndaPeek.TextFormat(false, false))
        using (var b = new SolidBrush(ink))
        {
            f.Alignment = f.LineAlignment = StringAlignment.Center;
            f.FormatFlags &= ~StringFormatFlags.LineLimit;
            g.DrawString(name, font, b, RectangleF.Inflate(box, -S(3), 0), f);
        }
        g.Restore(st);
        if (moreW > 0) Gfx.Text(g, more, font, new Rectangle(r.Right + S(4), cell.Y, moreW, cell.Height), OndaTheme.Colors.TextMuted, Gfx.Left);
    }
}
