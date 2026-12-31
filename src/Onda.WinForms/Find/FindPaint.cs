namespace Onda;

/// <summary>Pencerede aramanın bir yerdeki işareti.</summary>
internal enum FindMark
{
    None,
    /// <summary>Aranan metin burada geçiyor.</summary>
    Match,
    /// <summary>Üstünde durulan sonuç.</summary>
    Current,
}

/// <summary>Bulunan yerlerin ortak çizimi. Tablo aramasıyla aynı renk: temanın uyarı rengi.</summary>
internal static class FindPaint
{
    /// <summary>Uyarı rengi zemindeki yazı (OndaBadge ile aynı).</summary>
    public static readonly Color OnWarning = Color.FromArgb(40, 28, 0);

    public static void Mark(Graphics g, RectangleF r, FindMark mark, float radius, float scale, bool fill)
    {
        if (mark == FindMark.None || r.Width < 4 || r.Height < 4) return;
        bool current = mark == FindMark.Current;
        var col = OndaTheme.Colors.Warning;
        g.Smooth();
        if (fill) Gfx.FillRound(g, ColorX.Alpha(col, current ? 80 : 45), r, radius);
        float w = (current ? 2.4f : 1.4f) * scale;
        r.Inflate(-w / 2f, -w / 2f);
        // halka kontrolün içinde kalır: dışına taşan kısım komşu yenilenince silinirdi
        if (current) Gfx.DrawRound(g, ColorX.Alpha(col, 70), RectangleF.Inflate(r, -w, -w), Math.Max(1f, radius - w), w);
        Gfx.DrawRound(g, ColorX.Alpha(col, current ? 255 : 150), r, radius, w);
    }
}
