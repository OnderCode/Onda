using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Onda;

// Yükleniyor iskeleti: veri satırları yerine gri çubuklar ve soldan sağa kayan parıltı (shimmer).
public partial class OndaGrid
{
    static readonly Stopwatch SkeletonClock = Stopwatch.StartNew();
    const int ShimmerMs = 1200;

    bool _loading;
    string? _loadingText;

    /// <summary>
    /// true iken veri satırları yerine iskelet satırlar çizilir (başlık ve filtre satırı normal kalır),
    /// alt bilgi <see cref="LoadingText"/> olur; erişilebilirlikte Busy durumu bildirilir. Veri gelince false yapın.
    /// </summary>
    [Category("Onda"), DefaultValue(false)]
    public bool IsLoading
    {
        get => _loading;
        set
        {
            if (_loading == value) return;
            RowDragEnd(false, false);
            EndFilterEdit();
            EndEdit();
            _loading = value;
            ClampScroll();
            if (value) Animate();
            Invalidate();
            try { AccessibilityNotifyClients(AccessibleEvents.StateChange, -1); } catch { }
        }
    }

    /// <summary>Yükleniyor durumunda alt bilgide görünen yazı.</summary>
    [Category("Onda")]
    public string LoadingText
    {
        get => _loadingText ?? OndaStrings.Current.Loading + "…";
        set { _loadingText = string.IsNullOrEmpty(value) ? null : value; Invalidate(); }
    }

    bool ShouldSerializeLoadingText() => _loadingText != null;
    void ResetLoadingText() => _loadingText = null;

    /// <summary>Çizilecek iskelet satır sayısı (8–12; görünür yüksekliğe göre).</summary>
    internal int SkeletonRowCount => MathX.Clamp(DataHeight / Math.Max(1, RowPx) + 1, 8, 12);

    /// <summary>Parıltı animasyonu çalışmalı mı: yalnız yükleniyorken ve görünürken.</summary>
    internal bool LoadingAnimationWanted => _loading && Visible && !IsDisposed && OndaMotion.On;

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (LoadingAnimationWanted) Animate();
    }

    // Deterministik (satır, kolon) → 0..1 değeri: her açılışta aynı iskelet.
    internal static float SkeletonFraction(int row, int col)
    {
        unchecked
        {
            uint h = (uint)(row * 73856093) ^ (uint)(col * 19349663) ^ 0x9E3779B9u;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
            return (h % 1000u) / 1000f;
        }
    }

    // Çubuk genişliği oranı: 0.35–0.85
    internal static float SkeletonWidthRatio(int row, int col) => 0.35f + SkeletonFraction(row, col) * 0.5f;

    void PaintSkeleton(Graphics g, OndaPalette c)
    {
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        var dataRect = new Rectangle(0, DataTop, Width, DataHeight);
        var st = g.Save();
        g.IntersectClip(dataRect);

        var baseCol = ColorX.Alpha(c.Text, light ? 28 : 26);
        var shine = light ? ColorX.Alpha(c.Surface, 215) : ColorX.Alpha(c.Text, 38);
        double phase = SkeletonClock.ElapsedMilliseconds % ShimmerMs / (double)ShimmerMs;
        float bandW = Math.Max(Dpi(140), Width / 3f);
        // Hareket kapalıysa (OndaTheme.Animations ya da Windows efektleri) parıltı çizilmez; gri çubuklar durağan kalır
        float bx = OndaMotion.On ? (float)(-bandW + phase * (Width + bandW * 2)) : -bandW * 3;
        var band = new RectangleF(bx, DataTop, bandW, DataHeight);
        using var shineBrush = new LinearGradientBrush(new PointF(bx, 0), new PointF(bx + bandW, 0), Color.Transparent, Color.Transparent)
        {
            InterpolationColors = new ColorBlend(3)
            {
                Colors = new[] { ColorX.Alpha(shine, 0), shine, ColorX.Alpha(shine, 0) },
                Positions = new[] { 0f, 0.5f, 1f },
            },
        };
        using var rowLine = new Pen(ColorX.Alpha(c.Border, 110));
        using var baseBrush = new SolidBrush(baseCol);
        var cols = ColumnRectsEx(0, RowPx).ToList();
        int fw = FrozenWidth;
        int n = SkeletonRowCount;

        for (int r = 0; r < n; r++)
        {
            int y = DataTop + r * RowPx;
            if (y >= DataBottom) break;
            int ci = 0;
            foreach (var (col, cr0, frozen) in cols)
            {
                int cidx = ci++;
                var cr = new Rectangle(cr0.X, y, cr0.Width, RowPx);
                if (cr.Right < 0 || cr.Left > Width || (!frozen && cr.Right <= fw)) continue;
                var clipSt = ClipScrolling(g, frozen, cr, fw, y, RowPx);
                int lead = Lead(col);
                int inner = cr.Width - CellPad * 2 - lead;
                if (inner > Dpi(8))
                {
                    RectangleF bar;
                    float h = Dpi(10);
                    float cy = y + RowPx / 2f;
                    switch (col.Kind)
                    {
                        case OndaColumnKind.Check:
                            bar = new RectangleF(cr.X + (cr.Width - Dpi(16)) / 2f, cy - Dpi(8), Dpi(16), Dpi(16));
                            DrawSkeletonBar(g, bar, Dpi(4f), baseBrush, shineBrush, band);
                            break;
                        case OndaColumnKind.Badge:
                        {
                            float w = Math.Min(inner, Dpi(54) + SkeletonFraction(r, cidx) * Dpi(30));
                            float x = col.EffectiveAlign == HorizontalAlignment.Center ? cr.X + (cr.Width - w) / 2f : col.EffectiveAlign == HorizontalAlignment.Right ? cr.Right - CellPad - w : cr.X + CellPad + lead;
                            DrawSkeletonBar(g, new RectangleF(x, cy - Dpi(11), w, Dpi(22)), Dpi(11f), baseBrush, shineBrush, band);
                            break;
                        }
                        case OndaColumnKind.Progress:
                            DrawSkeletonBar(g, new RectangleF(cr.X + CellPad + lead, cy - Dpi(3), Math.Max(Dpi(10), inner - Dpi(44)), Dpi(6)), Dpi(3f), baseBrush, shineBrush, band);
                            break;
                        default:
                        {
                            float w = Math.Max(Dpi(16), inner * SkeletonWidthRatio(r, cidx));
                            float x = col.EffectiveAlign == HorizontalAlignment.Right ? cr.Right - CellPad - w
                                : col.EffectiveAlign == HorizontalAlignment.Center ? cr.X + (cr.Width - w) / 2f
                                : cr.X + CellPad + lead;
                            DrawSkeletonBar(g, new RectangleF(x, cy - h / 2f, w, h), h / 2f, baseBrush, shineBrush, band);
                            break;
                        }
                    }
                }
                if (clipSt != null) g.Restore(clipSt);
            }
            g.DrawLine(rowLine, 0, y + RowPx - 1, Width, y + RowPx - 1);
        }
        g.Restore(st);
    }

    // Taban çubuk + (parıltı bandına değiyorsa) bandın çubukla kesişen kısmı.
    static void DrawSkeletonBar(Graphics g, RectangleF bar, float radius, Brush baseBrush, Brush shineBrush, RectangleF band)
    {
        using var path = Gfx.Round(bar, radius);
        g.FillPath(baseBrush, path);
        if (!bar.IntersectsWith(band)) return;
        var st = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        g.FillRectangle(shineBrush, RectangleF.Intersect(bar, band));
        g.Restore(st);
    }
}
