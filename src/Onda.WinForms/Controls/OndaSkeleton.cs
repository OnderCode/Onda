using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>İskelet biçimi.</summary>
public enum OndaSkeletonShape
{
    /// <summary>Birkaç metin satırı (son satır kısa).</summary>
    Text,
    /// <summary>Yuvarlak avatar (genişlik/yükseklikten küçüğü çap).</summary>
    Circle,
    /// <summary>Yuvarlak köşeli blok (görsel, kart gövdesi).</summary>
    Rect,
}

/// <summary>
/// Yükleme iskeleti: içerik gelene kadar kartın/metnin yerini tutan, üstünden ışık süzülen gri şekiller.
/// Birden fazla iskeleti yan yana koyarak kart, liste satırı ya da profil kartı iskeleti kurulur.
/// <see cref="OndaTheme.Animations"/> kapalıyken parlama durur, şekiller sabit kalır.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaSkeleton))]
public class OndaSkeleton : OndaControl
{
    const int ShimmerPeriodMs = 1500;
    static readonly float[] LineFractions = { 1.00f, 0.92f, 0.78f, 0.96f, 0.85f, 0.70f };

    OndaSkeletonShape _shape = OndaSkeletonShape.Text;
    int _lines = 3;
    bool _shimmer = true;
    float _phaseMs;
    string? _loading;

    public OndaSkeleton()
    {
        TabStop = false;
        Size = new Size(Dpi(240), TextHeight(_lines));
        AccessibleRole = AccessibleRole.Animation;
    }

    /// <summary>Şekil: metin satırları, yuvarlak avatar ya da blok.</summary>
    [Category("Onda"), DefaultValue(OndaSkeletonShape.Text)]
    public OndaSkeletonShape Shape
    {
        get => _shape;
        set { _shape = value; if (value == OndaSkeletonShape.Text) Height = TextHeight(_lines); Invalidate(); }
    }

    /// <summary>Metin biçiminde satır sayısı (1..20). Yükseklik buna göre ayarlanır.</summary>
    [Category("Onda"), DefaultValue(3)]
    public int Lines
    {
        get => _lines;
        set { _lines = MathX.Clamp(value, 1, 20); if (_shape == OndaSkeletonShape.Text) Height = TextHeight(_lines); Invalidate(); }
    }

    /// <summary>Üzerinden ışık süzülsün mü?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool Shimmer
    {
        get => _shimmer;
        set { _shimmer = value; Animate(); Invalidate(); }
    }

    /// <summary>Ekran okuyucunun okuduğu ad.</summary>
    [Category("Onda"), DefaultValue("Yükleniyor")]
    public string LoadingText
    {
        get => _loading ?? OndaStrings.Current.Loading;
        set { _loading = value; AccessibleName = LoadingText; }
    }

    // ---------------- Yerleşim (saf mantık) ----------------

    /// <summary>Satır yüksekliği (mantıksal 10 px).</summary>
    int LineH => Dpi(10);
    int LineGap => Dpi(10);

    int TextHeight(int lines) => lines * Dpi(10) + (lines - 1) * Dpi(10);

    /// <summary>
    /// Metin satırlarının dikdörtgenleri: yukarıdan aşağı, sabit aralıklı; genişlikler sabit bir desenle değişir,
    /// çok satırlı metnin son satırı kısadır (%60).
    /// </summary>
    internal static Rectangle[] LineRects(Rectangle bounds, int lines, int lineH, int gap)
    {
        lines = Math.Max(1, lines);
        var list = new Rectangle[lines];
        for (int i = 0; i < lines; i++)
        {
            float f = lines > 1 && i == lines - 1 ? 0.60f : LineFractions[i % LineFractions.Length];
            list[i] = new Rectangle(bounds.X, bounds.Y + i * (lineH + gap), (int)Math.Round(bounds.Width * f), lineH);
        }
        return list;
    }

    /// <summary>Şekil yolu: çizim ve parlama kırpması için.</summary>
    GraphicsPath BuildPath()
    {
        var path = new GraphicsPath();
        var b = new Rectangle(0, 0, Width, Height);
        switch (_shape)
        {
            case OndaSkeletonShape.Circle:
                int d = Math.Min(Width, Height);
                path.AddEllipse((Width - d) / 2f, (Height - d) / 2f, d, d);
                break;
            case OndaSkeletonShape.Rect:
                path.AddPath(Gfx.Round(b, Dpi((float)OndaTheme.Radius)), false);
                break;
            default:
                foreach (var r in LineRects(b, _lines, LineH, LineGap))
                    path.AddPath(Gfx.Round(r, r.Height / 2f), false);
                break;
        }
        return path;
    }

    // ---------------- Hareket ----------------

    /// <summary>0..1 parlama konumu.</summary>
    internal float ShimmerPhase => _phaseMs / ShimmerPeriodMs;

    internal void StepShimmer(int ms) => _phaseMs = (_phaseMs + ms) % ShimmerPeriodMs;

    bool Running => _shimmer && OndaMotion.On && IsHandleCreated && Visible;

    protected override bool OnAnimate()
    {
        if (!Running) return false;
        StepShimmer(OndaMotion.FrameMs);
        return true;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Animate(); }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); Animate(); }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var baseColor = ColorX.Alpha(C.Text, dark ? 26 : 20);
        var glow = ColorX.Alpha(dark ? Color.White : Color.White, dark ? 24 : 150);

        using var path = BuildPath();
        using (var br = new SolidBrush(baseColor)) g.FillPath(br, path);

        if (_shimmer && OndaMotion.On && Width > 4)
        {
            // yatay kayan yumuşak ışık bandı, şekillerle kırpılır
            float bandW = Math.Max(Dpi(60), Width * 0.45f);
            float t = ShimmerPhase;
            float x = -bandW + (Width + bandW) * t;
            var band = new RectangleF(x, 0, bandW, Height);
            using var lg = new LinearGradientBrush(new RectangleF(x, 0, bandW, Math.Max(1, Height)), Color.Transparent, Color.Transparent, 0f);
            lg.InterpolationColors = new ColorBlend
            {
                Positions = new[] { 0f, 0.5f, 1f },
                Colors = new[] { ColorX.Alpha(glow, 0), glow, ColorX.Alpha(glow, 0) },
            };
            var st = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            g.FillRectangle(lg, band);
            g.Restore(st);
        }
    }
}
