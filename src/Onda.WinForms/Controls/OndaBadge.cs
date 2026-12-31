using System.ComponentModel;

namespace Onda;

/// <summary>Rozetin anlam rengi.</summary>
public enum OndaBadgeKind
{
    /// <summary>Gri, nötr.</summary>
    Neutral,
    /// <summary>Vurgu rengi.</summary>
    Primary,
    /// <summary>Yeşil: başarılı, aktif.</summary>
    Success,
    /// <summary>Sarı: dikkat, bekliyor.</summary>
    Warning,
    /// <summary>Kırmızı: hata, iptal.</summary>
    Danger,
    /// <summary>Mavi: bilgi.</summary>
    Info,
}

/// <summary>Rozetin dolgu biçimi.</summary>
public enum OndaBadgeStyle
{
    /// <summary>Yumuşak (saydam) dolgu, renkli yazı.</summary>
    Soft,
    /// <summary>Tam dolgu, beyaz yazı.</summary>
    Solid,
    /// <summary>Yalnız renkli çerçeve.</summary>
    Outline,
}

/// <summary>
/// Durum etiketi: yumuşak dolgulu hap, isteğe bağlı baş noktası (yanıp sönen), sayılı (bildirim) ve yalnız nokta biçimleri.
/// Metne göre kendiliğinden boyutlanır.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaBadge))]
public class OndaBadge : OndaControl
{
    OndaBadgeKind _kind = OndaBadgeKind.Neutral;
    OndaBadgeStyle _style = OndaBadgeStyle.Soft;
    bool _dot, _pulse;
    int _count = -1, _maxCount = 99;
    Color _custom = Color.Empty;
    float _phaseMs;

    private protected override Font DefaultThemeFont => OndaTheme.FontSemiboldSmall;

    /// <summary>Rozeti oluşturur.</summary>
    public OndaBadge()
    {
        TabStop = false;
        AccessibleRole = AccessibleRole.StaticText;
        base.Font = OndaTheme.FontSemiboldSmall;
        AutoSize = true;
        Fit();
    }

    /// <summary>Anlam rengi.</summary>
    [Category("Onda"), DefaultValue(OndaBadgeKind.Neutral)]
    public OndaBadgeKind Kind { get => _kind; set { _kind = value; Invalidate(); } }

    /// <summary>Soft (yumuşak), Solid (dolu) ya da Outline (çerçeve).</summary>
    [Category("Onda"), DefaultValue(OndaBadgeStyle.Soft)]
    public OndaBadgeStyle BadgeStyle { get => _style; set { _style = value; Invalidate(); } }

    /// <summary>Metnin başında renkli nokta. Metin boşsa yalnız nokta çizilir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ShowDot
    {
        get => _dot;
        set { _dot = value; Fit(); Animate(); Invalidate(); }
    }

    /// <summary>Noktanın çevresinde dalga yayılsın (canlı/çevrimiçi hissi).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Pulse
    {
        get => _pulse;
        set { _pulse = value; Animate(); Invalidate(); }
    }

    /// <summary>Sayılı rozet: 0 ve üstü verilirse metin yerine sayı gösterilir (-1 = sayı yok).</summary>
    [Category("Onda"), DefaultValue(-1)]
    public int Count
    {
        get => _count;
        set { _count = Math.Max(-1, value); Fit(); Invalidate(); UpdateAccessibleName(); }
    }

    /// <summary>Bu sayıdan büyükse "99+" yazılır.</summary>
    [Category("Onda"), DefaultValue(99)]
    public int MaxCount
    {
        get => _maxCount;
        set { _maxCount = Math.Max(1, value); Fit(); Invalidate(); }
    }

    /// <summary>Anlam renginin yerine kendi rengin.</summary>
    [Category("Onda")]
    public Color CustomColor { get => _custom; set { _custom = value; Invalidate(); } }
    bool ShouldSerializeCustomColor() => !_custom.IsEmpty;
    void ResetCustomColor() => _custom = Color.Empty;

    /// <summary>Çizilecek metin (sayılıysa sayı).</summary>
    internal string Shown => CountText(_count, _maxCount, Text);

    /// <summary>Sayılı rozetin metni: 120 → "99+".</summary>
    internal static string CountText(int count, int max, string? text)
        => count < 0 ? text ?? "" : count > max ? max + "+" : count.ToString();

    internal bool DotOnly => _dot && Shown.Length == 0;

    Color Base => !_custom.IsEmpty ? _custom : _kind switch
    {
        OndaBadgeKind.Primary => C.Primary,
        OndaBadgeKind.Success => C.Success,
        OndaBadgeKind.Warning => C.Warning,
        OndaBadgeKind.Danger => C.Danger,
        OndaBadgeKind.Info => C.Info,
        _ => C.TextMuted,
    };

    // ---------------- Boyut ----------------

    int H => Dpi(22);

    /// <summary>Metne göre ölçü: yükseklik sabit, genişlik içeriğe göre.</summary>
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (DotOnly) return new Size(Dpi(16), Dpi(16));
        string t = Shown;
        int tw = t.Length == 0 ? 0 : Gfx.Measure(t, Font).Width;
        int w = tw + Dpi(20);
        if (_dot) w += Dpi(10);
        if (_count >= 0) w = Math.Max(H, tw + Dpi(14));
        return new Size(Math.Max(H, w), H);
    }

    void Fit()
    {
        if (AutoSize) Size = GetPreferredSize(Size.Empty);
    }

    protected override void OnTextChanged(EventArgs e) { Fit(); UpdateAccessibleName(); base.OnTextChanged(e); }
    protected override void OnFontChanged(EventArgs e) { Fit(); base.OnFontChanged(e); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Fit(); Animate(); }
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); Animate(); }

    void UpdateAccessibleName() => AccessibleName = Shown;

    // ---------------- Hareket ----------------

    const int PulsePeriodMs = 1600;
    internal float PulsePhase => _phaseMs / PulsePeriodMs;

    protected override bool OnAnimate()
    {
        if (!(_pulse && _dot && OndaMotion.On && IsHandleCreated && Visible)) return false;
        _phaseMs = (_phaseMs + OndaMotion.FrameMs) % PulsePeriodMs;
        return true;
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var col = Base;
        var textCol = dark ? ColorX.Shade(col, 0.25f) : ColorX.Shade(col, _kind == OndaBadgeKind.Warning ? -0.30f : -0.18f);
        if (_kind == OndaBadgeKind.Neutral && _custom.IsEmpty) textCol = ColorX.Blend(C.TextMuted, C.Text, 0.35f);

        var rect = new RectangleF(0, 0, Width, Height);
        if (DotOnly)
        {
            DrawDot(g, new PointF(Width / 2f, Height / 2f), Dpi(4f), col);
            return;
        }

        float rad = Height / 2f;
        Color fg;
        switch (_style)
        {
            case OndaBadgeStyle.Solid:
                Gfx.FillRound(g, col, rect, rad);
                fg = _kind == OndaBadgeKind.Warning ? Color.FromArgb(40, 28, 0) : Color.White;
                break;
            case OndaBadgeStyle.Outline:
                Gfx.DrawRound(g, ColorX.Alpha(col, 150), rect, rad);
                fg = textCol;
                break;
            default:
                Gfx.FillRound(g, ColorX.Alpha(col, dark ? 40 : 30), rect, rad);
                fg = textCol;
                break;
        }

        float x = 0;
        string t = Shown;
        var tr = new Rectangle(0, 0, Width, Height);
        if (_dot)
        {
            Color dotCol = _style == OndaBadgeStyle.Solid ? fg : col;
            DrawDot(g, new PointF(Dpi(11f), Height / 2f), Dpi(3f), dotCol);
            x = Dpi(20);
            tr = new Rectangle((int)x, 0, Width - (int)x - Dpi(8), Height);
            Gfx.Text(g, t, Font, tr, fg, Gfx.Left);
        }
        else
        {
            Gfx.Text(g, t, Font, tr, fg, Gfx.Center);
        }
        PaintFindMark(g);
    }

    void DrawDot(Graphics g, PointF c, float r, Color col)
    {
        if (_pulse && OndaMotion.On)
        {
            float p = PulsePhase;
            float pr = r + Dpi(5.5f) * p;
            using var b = new SolidBrush(ColorX.Alpha(col, (int)(150 * (1 - p))));
            g.FillEllipse(b, c.X - pr, c.Y - pr, pr * 2, pr * 2);
        }
        using var db = new SolidBrush(col);
        g.FillEllipse(db, c.X - r, c.Y - r, r * 2, r * 2);
    }
}
