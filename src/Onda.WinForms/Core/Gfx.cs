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

    // ---------------- Sağdan sola ----------------

    [ThreadStatic] static RtlMode _ambient;
    [ThreadStatic] static int _ambientWidth;

    /// <summary>Çizim sırasında geçerli olan sağdan sola kipi (OndaControl, WM_PAINT boyunca ayarlar).</summary>
    internal static RtlMode Ambient => _ambient;

    /// <summary>Ortam kipini ayarlar; eskisini döner (iç içe çizimde geri yüklemek için). <paramref name="width"/>: Transform kipinde yansıma genişliği.</summary>
    internal static AmbientState SetAmbient(RtlMode mode, int width = 0)
    {
        var old = new AmbientState(_ambient, _ambientWidth);
        _ambient = mode; _ambientWidth = width;
        return old;
    }

    /// <summary>Daha önce <see cref="SetAmbient(RtlMode, int)"/> ile alınan durumu geri yükler.</summary>
    internal static void SetAmbient(AmbientState state) { _ambient = state.Mode; _ambientWidth = state.Width; }

    /// <summary>Metin hizasını tersine çevirir: Left ile Right yer değiştirir, ortalı metin aynı kalır.</summary>
    public static TextFormatFlags FlipAlign(TextFormatFlags flags)
    {
        if ((flags & TextFormatFlags.HorizontalCenter) != 0) return flags;
        return (flags & TextFormatFlags.Right) != 0 ? flags & ~TextFormatFlags.Right : flags | TextFormatFlags.Right;
    }

    /// <summary>Sağdan sola metin için bayrakları döner: hizayı çevirir ve okuma yönünü sağdan sola yapar.</summary>
    public static TextFormatFlags Rtl(TextFormatFlags flags) => FlipAlign(flags) | TextFormatFlags.RightToLeft;

    /// <summary>Dikdörtgeni, verilen genişlikteki bir alanın içinde yatay olarak yansıtır.</summary>
    public static Rectangle Mirror(Rectangle r, int containerWidth) => new(containerWidth - r.Right, r.Y, r.Width, r.Height);

    /// <summary>Tek bir yatay konumu (genişliği olan bir parçanın sol kenarı) alan içinde yansıtır.</summary>
    public static int MirrorX(int x, int width, int containerWidth) => containerWidth - x - width;

    /// <summary>Yazıyı, <paramref name="rtl"/> true ise sağdan sola (hiza ve okuma yönü çevrilmiş) çizer.</summary>
    public static void TextRtl(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags, bool rtl)
        => TextRenderer.DrawText(g, s, f, r, c, (rtl ? Rtl(flags) : flags) | TextFormatFlags.PreserveGraphicsClipping);

    /// <remarks>
    /// TextRenderer (GDI), PreserveGraphicsClipping verilmezse Graphics'in kırpma alanını yok sayar: kaydırılan bir
    /// listede yazılar başlığın ve filtre satırının üstüne taşar. Bayrak her zaman eklenir.
    /// </remarks>
    public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags = Left)
    {
        // ortam kipi: sağdan sola çizen bir kontrolün içindeysek hiza (Full) ve okuma yönü (Full/Reading) uygulanır
        switch (_ambient)
        {
            case RtlMode.Full: flags = Rtl(flags); break;
            case RtlMode.Reading: flags |= TextFormatFlags.RightToLeft; break;
            case RtlMode.Transform: // grafik yatay yansıtılmış çizilir ama GDI metni dönüşümü yok sayar: dikdörtgeni kendimiz yansıtırız
                TransformedText(g, s, f, r, c, Rtl(flags));
                return;
        }
        TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.PreserveGraphicsClipping);
    }

    // Yatay yansıtılmış Graphics üzerinde yazı: GDI metni dönüşümü uygulamaz ve dönüşümlü karmaşık kırpma bölgesiyle birlikte yazıyı
    // kaybedebilir. Bu yüzden dönüşüm geçici olarak kaldırılır, kırpma sınırları aygıt koordinatına yansıtılıp dikdörtgen olarak uygulanır.
    static void TransformedText(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags)
    {
        int w = _ambientWidth;
        var cb = g.ClipBounds;
        var device = new RectangleF(w - cb.Right, cb.Y, cb.Width, cb.Height);
        var mirrored = Mirror(r, w);
        var state = g.Save();
        try
        {
            g.ResetTransform();
            g.SetClip(device);
            TextRenderer.DrawText(g, s, f, mirrored, c, flags | TextFormatFlags.PreserveGraphicsClipping);
        }
        finally { g.Restore(state); }
    }

    public static Size Measure(string s, Font f) => TextRenderer.MeasureText(s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

    /// <summary>Metni ölçer; <paramref name="rtl"/> true ise sağdan sola okuma yönüyle (genişlik değişmez ama bitişik harf ölçüsü doğru olur).</summary>
    public static Size Measure(string s, Font f, bool rtl)
        => TextRenderer.MeasureText(s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | (rtl ? TextFormatFlags.RightToLeft : 0));
}

/// <summary>Çizim sırasındaki sağdan sola kipi.</summary>
internal enum RtlMode
{
    /// <summary>Soldan sağa.</summary>
    Off,
    /// <summary>Yalnız metnin okuma yönü (yerleşimi yansıtmayan kontroller).</summary>
    Reading,
    /// <summary>Yerleşim yansıtılmış; metin hizası da çevrilir.</summary>
    Full,
    /// <summary>Kontrol soldan sağa çizer ama Graphics yatay yansıtılmıştır; metin dikdörtgenleri Gfx.Text'te yansıtılır.</summary>
    Transform,
}

/// <summary>Çizim sırasındaki ortam kipi ve (Transform kipinde) yansıma genişliği.</summary>
internal readonly struct AmbientState
{
    public AmbientState(RtlMode mode, int width) { Mode = mode; Width = width; }
    public RtlMode Mode { get; }
    public int Width { get; }
}
