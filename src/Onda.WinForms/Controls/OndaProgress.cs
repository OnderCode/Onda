using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda;

/// <summary>İlerleme göstergesinin biçimi.</summary>
public enum OndaProgressStyle
{
    /// <summary>Yatay çubuk.</summary>
    Bar,
    /// <summary>Halka (ortasında yüzde).</summary>
    Ring,
}

/// <summary>İlerleme rengi.</summary>
public enum OndaProgressKind
{
    /// <summary>Vurgu rengi.</summary>
    Primary,
    /// <summary>Yeşil.</summary>
    Success,
    /// <summary>Sarı.</summary>
    Warning,
    /// <summary>Kırmızı.</summary>
    Danger,
    /// <summary>Mavi.</summary>
    Info,
    /// <summary>Doluluğa göre kendiliğinden: <see cref="OndaProgress.WarnAt"/> altı yeşil, sonra sarı, <see cref="OndaProgress.DangerAt"/> üstü kırmızı (depo/kota doluluğu gibi).</summary>
    Auto,
}

/// <summary>
/// İlerleme göstergesi: çubuk ya da halka, belirsiz (indeterminate) animasyon, yüzde yazısı,
/// değer değişince yumuşak geçiş ve durum renkleri.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaProgress))]
public class OndaProgress : OndaControl, IOndaAccessible
{
    float _value, _min, _max = 100f;
    OndaProgressStyle _style = OndaProgressStyle.Bar;
    OndaProgressKind _kind = OndaProgressKind.Primary;
    bool _indeterminate, _showText = true;
    string _caption = "";
    int _warnAt = 75, _dangerAt = 90, _thickness;
    float _phaseMs;
    readonly Tween _shown = new();

    /// <summary>Değer değişince.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>İlerlemeyi oluşturur.</summary>
    public OndaProgress()
    {
        TabStop = false;
        Size = new Size(Dpi(240), Dpi(24));
    }

    /// <summary>Geçerli değer (<see cref="Minimum"/>..<see cref="Maximum"/>).</summary>
    [Category("Onda"), DefaultValue(0f)]
    public float Value
    {
        get => _value;
        set
        {
            float v = MathX.Clamp(value, _min, _max);
            if (v == _value) return;
            _value = v;
            float p = Fraction(v, _min, _max);
            if (IsHandleCreated && Visible) { _shown.To(p, 450, OndaMotion.EaseOut); Animate(); }
            else _shown.Snap(p);
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            A11yNotify(AccessibleEvents.ValueChange);
        }
    }

    /// <summary>En küçük değer.</summary>
    [Category("Onda"), DefaultValue(0f)]
    public float Minimum { get => _min; set { _min = value; if (_max <= _min) _max = _min + 1; Resync(); } }

    /// <summary>En büyük değer.</summary>
    [Category("Onda"), DefaultValue(100f)]
    public float Maximum { get => _max; set { _max = Math.Max(value, _min + 0.0001f); Resync(); } }

    void Resync()
    {
        _value = MathX.Clamp(_value, _min, _max);
        _shown.Snap(Fraction(_value, _min, _max));
        Invalidate();
    }

    /// <summary>Çubuk ya da halka.</summary>
    [Category("Onda"), DefaultValue(OndaProgressStyle.Bar)]
    public OndaProgressStyle ProgressStyle
    {
        get => _style;
        set
        {
            _style = value;
            Size = value == OndaProgressStyle.Ring ? new Size(Dpi(96), Dpi(96)) : new Size(Dpi(240), Dpi(24));
            Invalidate();
        }
    }

    /// <summary>Renk (Auto = doluluğa göre yeşil/sarı/kırmızı).</summary>
    [Category("Onda"), DefaultValue(OndaProgressKind.Primary)]
    public OndaProgressKind Kind { get => _kind; set { _kind = value; Invalidate(); } }

    /// <summary>Belirsiz ilerleme: süre bilinmiyorsa çubuk kayar, halka döner.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Indeterminate
    {
        get => _indeterminate;
        set { _indeterminate = value; Animate(); Invalidate(); A11yNotify(AccessibleEvents.StateChange); }
    }

    /// <summary>Yüzde yazısı (çubukta sağda, halkada ortada).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowText { get => _showText; set { _showText = value; Invalidate(); } }

    /// <summary>Başlık: çubukta üst satırda solda, halkada yüzdenin altında.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Caption { get => _caption; set { _caption = value ?? ""; Invalidate(); } }

    /// <summary>Auto renkte sarıya geçilen yüzde.</summary>
    [Category("Onda"), DefaultValue(75)]
    public int WarnAt { get => _warnAt; set { _warnAt = MathX.Clamp(value, 0, 100); Invalidate(); } }

    /// <summary>Auto renkte kırmızıya geçilen yüzde.</summary>
    [Category("Onda"), DefaultValue(90)]
    public int DangerAt { get => _dangerAt; set { _dangerAt = MathX.Clamp(value, 0, 100); Invalidate(); } }

    /// <summary>Halka kalınlığı (mantıksal piksel); 0 = boyuta göre.</summary>
    [Category("Onda"), DefaultValue(0)]
    public int Thickness { get => _thickness; set { _thickness = Math.Max(0, value); Invalidate(); } }

    // ---------------- Mantık ----------------

    /// <summary>0..1 oran.</summary>
    internal static float Fraction(float value, float min, float max)
        => max <= min ? 0f : MathX.Clamp((value - min) / (max - min), 0f, 1f);

    /// <summary>Auto türün doluluğa göre çözülmüş hali.</summary>
    internal static OndaProgressKind ResolveKind(OndaProgressKind kind, float percent, int warnAt, int dangerAt)
    {
        if (kind != OndaProgressKind.Auto) return kind;
        return percent >= dangerAt ? OndaProgressKind.Danger : percent >= warnAt ? OndaProgressKind.Warning : OndaProgressKind.Success;
    }

    /// <summary>Hedef orana göre yüzde (animasyonsuz).</summary>
    internal float Percent => Fraction(_value, _min, _max) * 100f;

    /// <summary>Çizilen (animasyonlu) oran.</summary>
    internal float ShownFraction => _shown.Value;

    internal bool StepMotion(int ms) => _shown.Advance(ms);

    /// <summary>Yüzde yazısı: "65%" (Türkçe biçim, % başta değil sonda).</summary>
    internal static string PercentText(float percent) => Math.Round(percent).ToString("0", CultureInfo.InvariantCulture) + "%";

    Color KindColor()
    {
        var k = ResolveKind(_kind, Percent, _warnAt, _dangerAt);
        return k switch
        {
            OndaProgressKind.Success => C.Success,
            OndaProgressKind.Warning => C.Warning,
            OndaProgressKind.Danger => C.Danger,
            OndaProgressKind.Info => C.Info,
            _ => C.Primary,
        };
    }

    // ---------------- Hareket ----------------

    const int IndeterminatePeriodMs = 1500;
    const TextFormatFlags RightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    bool Running => _indeterminate && OndaMotion.On && IsHandleCreated && Visible;

    protected override bool OnAnimate()
    {
        bool more = _shown.Advance();
        if (Running) { _phaseMs = (_phaseMs + OndaMotion.FrameMs) % IndeterminatePeriodMs; more = true; }
        return more;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Animate(); }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); Animate(); }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        if (_style == OndaProgressStyle.Ring) PaintRing(g); else PaintBar(g);
    }

    Color TrackColor => OndaTheme.Mode == OndaThemeMode.Dark ? ColorX.Blend(C.Border, C.SurfaceAlt, 0.3f) : ColorX.Blend(C.Border, C.SurfaceAlt, 0.35f);

    void PaintBar(Graphics g)
    {
        var col = KindColor();
        int barH = Dpi(8);
        bool withCaption = _caption.Length > 0;
        string pct = PercentText(_shown.Value * 100f);
        int textW = _showText && !_indeterminate ? Gfx.Measure("100%", OndaTheme.FontSemiboldSmall).Width + Dpi(10) : 0;

        int barW, barY;
        if (withCaption)
        {
            // üst satır: başlık solda, yüzde sağda; altında çubuk
            int headH = Math.Max(Dpi(18), Gfx.Measure("Ag", OndaTheme.FontSemiboldSmall).Height);
            Gfx.Text(g, _caption, OndaTheme.FontSemiboldSmall, new Rectangle(0, 0, Width - textW - Dpi(4), headH), C.Text, Gfx.Left);
            if (textW > 0)
                Gfx.Text(g, pct, OndaTheme.FontSemiboldSmall, new Rectangle(Width - textW, 0, textW, headH), C.TextMuted, RightFlags);
            barW = Width;
            barY = headH + Math.Max(Dpi(4), (Height - headH - barH) / 2);
            if (barY + barH > Height) barY = Height - barH;
        }
        else
        {
            barW = Width - textW;
            barY = (Height - barH) / 2;
            if (textW > 0)
                Gfx.Text(g, pct, OndaTheme.FontSemiboldSmall, new Rectangle(Width - textW + Dpi(10), 0, textW - Dpi(10), Height), C.TextMuted, RightFlags);
        }
        if (barW < 4) return;

        var track = new RectangleF(0, barY, barW, barH);
        float rad = barH / 2f;
        Gfx.FillRound(g, TrackColor, track, rad);

        using var trackPath = Gfx.Round(track, rad);
        var st = g.Save();
        g.SetClip(trackPath, CombineMode.Intersect);
        if (_indeterminate)
        {
            float t = OndaMotion.EaseInOut(_phaseMs / IndeterminatePeriodMs);
            float segW = barW * 0.38f;
            float x = -segW + (barW + segW) * t;
            Gfx.FillRound(g, col, new RectangleF(x, barY, segW, barH), rad);
        }
        else
        {
            float f = _shown.Value;
            if (f > 0.0001f)
            {
                float w = Math.Max(barH, barW * f);
                var fill = new RectangleF(0, barY, w, barH);
                using var lg = new LinearGradientBrush(new RectangleF(0, barY, Math.Max(1f, w), barH), ColorX.Shade(col, 0.12f), col, 0f);
                using var fp = Gfx.Round(fill, rad);
                g.FillPath(lg, fp);
            }
        }
        g.Restore(st);
    }

    void PaintRing(Graphics g)
    {
        var col = KindColor();
        int d = Math.Min(Width, Height);
        float th = _thickness > 0 ? Dpi((float)_thickness) : Math.Max(Dpi(4f), d * 0.095f);
        var box = new RectangleF((Width - d) / 2f + th / 2f + 1, (Height - d) / 2f + th / 2f + 1, d - th - 2, d - th - 2);
        if (box.Width < 4) return;

        using (var tp = new Pen(TrackColor, th)) g.DrawEllipse(tp, box);
        using (var pen = new Pen(col, th) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            if (_indeterminate)
            {
                float start = _phaseMs / IndeterminatePeriodMs * 360f - 90f;
                float sweep = 90f + 120f * (float)Math.Sin(_phaseMs / IndeterminatePeriodMs * Math.PI);
                g.DrawArc(pen, box, start, sweep);
            }
            else if (_shown.Value > 0.0001f)
            {
                float sweep = Math.Min(359.9f, 360f * _shown.Value);
                g.DrawArc(pen, box, -90f, sweep);
            }
        }

        if (!_showText || _indeterminate) return;
        string pct = PercentText(_shown.Value * 100f);
        var f = PrimitiveFonts.Get("Segoe UI Semibold", d * 0.22f);
        bool cap = _caption.Length > 0;
        int fh = Gfx.Measure("0", f).Height;
        var inner = new Rectangle((int)box.X, (int)box.Y, (int)box.Width, (int)box.Height);
        if (cap)
        {
            var cf = PrimitiveFonts.Get("Segoe UI", Math.Max(9f, d * 0.105f));
            int ch = Gfx.Measure("Ag", cf).Height;
            int top = inner.Y + (inner.Height - fh - ch) / 2;
            Gfx.Text(g, pct, f, new Rectangle(inner.X, top, inner.Width, fh), C.Text, Gfx.Center);
            Gfx.Text(g, _caption, cf, new Rectangle(inner.X + Dpi(8), top + fh, inner.Width - Dpi(16), ch), C.TextMuted, Gfx.Center);
        }
        else
            Gfx.Text(g, pct, f, inner, C.Text, Gfx.Center);
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.ProgressBar;
    string IOndaAccessible.A11yName => _caption;
    string? IOndaAccessible.A11yValue => _indeterminate ? null : PercentText(Percent);
    AccessibleStates IOndaAccessible.A11yState => _indeterminate ? AccessibleStates.Busy : AccessibleStates.None;
}

