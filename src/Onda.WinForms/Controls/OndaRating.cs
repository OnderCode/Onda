using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda;

/// <summary>
/// Yıldız puanlama: yarım yıldız (isteğe bağlı), üzerine gelince önizleme, klavye (ok tuşları, Home/End, rakamlar) ve salt okunur mod.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaRating))]
public class OndaRating : OndaControl, IOndaAccessible
{
    float _value;
    int _max = 5, _starSize = 22;
    bool _half, _readOnly, _allowClear = true, _showValue;
    float _hoverValue = -1f;
    int _hoverStar = -1;

    /// <summary>Puan değişince.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>Puanlamayı oluşturur.</summary>
    public OndaRating()
    {
        TabStop = true;
        Cursor = Cursors.Hand;
        FitSize();
    }

    /// <summary>Puan (0..<see cref="MaxStars"/>). Yarım yıldız kapalıysa tam sayıya yuvarlanır.</summary>
    [Category("Onda"), DefaultValue(0f)]
    public float Value
    {
        get => _value;
        set
        {
            float v = Snap(value, _max, _half);
            if (v == _value) return;
            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
            A11yNotify(AccessibleEvents.ValueChange);
        }
    }

    /// <summary>Yıldız sayısı (3..10).</summary>
    [Category("Onda"), DefaultValue(5)]
    public int MaxStars
    {
        get => _max;
        set { _max = MathX.Clamp(value, 3, 10); _value = Snap(_value, _max, _half); FitSize(); Invalidate(); }
    }

    /// <summary>0,5'lik puanlara izin ver.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowHalf
    {
        get => _half;
        set { _half = value; _value = Snap(_value, _max, _half); Invalidate(); }
    }

    /// <summary>Yalnız gösterim: tıklama, hover ve odak yok.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set { _readOnly = value; TabStop = !value; Cursor = value ? Cursors.Default : Cursors.Hand; _hoverValue = -1; _hoverStar = -1; Invalidate(); }
    }

    /// <summary>Seçili puana yeniden tıklayınca puan sıfırlanır.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowClear { get => _allowClear; set => _allowClear = value; }

    /// <summary>Yıldız boyutu (mantıksal piksel).</summary>
    [Category("Onda"), DefaultValue(22)]
    public int StarSize
    {
        get => _starSize;
        set { _starSize = MathX.Clamp(value, 10, 64); FitSize(); Invalidate(); }
    }

    /// <summary>Yıldızların sağında sayısal puanı ("4,5") göster.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ShowValue
    {
        get => _showValue;
        set { _showValue = value; FitSize(); Invalidate(); }
    }

    // ---------------- Mantık ----------------

    /// <summary>Puanı 0..max aralığına alıp tam ya da yarım adıma yuvarlar.</summary>
    internal static float Snap(float v, int max, bool half)
    {
        v = MathX.Clamp(v, 0f, max);
        return half ? (float)(Math.Round(v * 2.0, MidpointRounding.AwayFromZero) / 2.0) : (float)Math.Round(v, MidpointRounding.AwayFromZero);
    }

    /// <summary>x konumundaki puan: yıldızın sol yarısı yarım, sağ yarısı tam (yarım açıksa); dışında en yakın uç.</summary>
    internal static float ValueAt(float x, float starW, float gap, int max, bool half)
    {
        if (x <= 0) return half ? 0.5f : 1f;
        float pitch = starW + gap;
        int i = (int)(x / pitch);
        if (i >= max) return max;
        float rel = MathX.Clamp((x - i * pitch) / starW, 0f, 1f);
        float v = half ? i + (rel <= 0.5f ? 0.5f : 1f) : i + 1f;
        return MathX.Clamp(v, half ? 0.5f : 1f, max);
    }

    /// <summary>Puan metni: 4,5 → "4,5"; 4 → "4".</summary>
    internal static string ValueText(float v) => v.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR"));

    float Step => _half ? 0.5f : 1f;
    float StarW => Dpi(_starSize);
    float Gap => Dpi(Math.Max(2, _starSize / 8));
    float Shown => _hoverValue >= 0 ? _hoverValue : _value;

    int TextW => _showValue ? Dpi(8) + Gfx.Measure("5,5", OndaTheme.FontSemibold).Width + Dpi(4) : 0;

    void FitSize()
    {
        int w = (int)Math.Ceiling(_max * StarW + (_max - 1) * Gap) + TextW;
        Size = new Size(w + Dpi(2), (int)StarW + Dpi(6));
    }

    void SetFromUser(float v)
    {
        v = Snap(v, _max, _half);
        if (_allowClear && v == _value) v = 0f;
        Value = v;
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_readOnly) return;
        float x = e.X - Dpi(1);
        float starsW = _max * StarW + (_max - 1) * Gap;
        if (x < -Dpi(2) || x > starsW + Dpi(2) || e.Y < 0 || e.Y > Height) { ClearHover(); return; }
        float v = ValueAt(x, StarW, Gap, _max, _half);
        int star = (int)Math.Ceiling(v) - 1;
        if (v != _hoverValue || star != _hoverStar) { _hoverValue = v; _hoverStar = star; Invalidate(); }
    }

    void ClearHover()
    {
        if (_hoverValue < 0 && _hoverStar < 0) return;
        _hoverValue = -1f; _hoverStar = -1; Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { ClearHover(); base.OnMouseLeave(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_readOnly || e.Button != MouseButtons.Left || _hoverValue < 0) return;
        SetFromUser(_hoverValue);
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_readOnly) return;
        switch (e.KeyCode)
        {
            case Keys.Right: case Keys.Up: Value = _value + Step; e.Handled = true; break;
            case Keys.Left: case Keys.Down: Value = _value - Step; e.Handled = true; break;
            case Keys.Home: Value = 0f; e.Handled = true; break;
            case Keys.End: Value = _max; e.Handled = true; break;
            default:
                if (e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9) { Value = e.KeyCode - Keys.D0; e.Handled = true; }
                else if (e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9) { Value = e.KeyCode - Keys.NumPad0; e.Handled = true; }
                break;
        }
    }

    // ---------------- Çizim ----------------

    /// <summary>10 köşeli, uçları yumuşatılabilir yıldız yolu.</summary>
    internal static GraphicsPath StarPath(RectangleF box)
    {
        float cx = box.X + box.Width / 2f, cy = box.Y + box.Height / 2f + box.Height * 0.03f;
        float ro = Math.Min(box.Width, box.Height) / 2f, ri = ro * 0.46f;
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float r = i % 2 == 0 ? ro : ri;
            pts[i] = new PointF(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
        }
        var p = new GraphicsPath();
        p.AddPolygon(pts);
        return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var on = Enabled ? c.Warning : ColorX.Alpha(c.TextMuted, 150);
        var off = ColorX.Alpha(c.BorderStrong, dark ? 140 : 190);
        float sw = StarW, gap = Gap;
        float y = (Height - sw) / 2f;
        float shown = Shown;
        bool preview = _hoverValue >= 0 && _hoverValue != _value;

        for (int i = 0; i < _max; i++)
        {
            float x = Dpi(1) + i * (sw + gap);
            var box = new RectangleF(x, y, sw, sw);
            if (i == _hoverStar && !_readOnly) box.Inflate(sw * 0.07f, sw * 0.07f);
            float fill = MathX.Clamp(shown - i, 0f, 1f);

            using var path = StarPath(box);
            using (var br = new SolidBrush(off)) g.FillPath(br, path);
            using (var pj = new Pen(off, Dpi(1.2f)) { LineJoin = LineJoin.Round }) g.DrawPath(pj, path);
            if (fill > 0f)
            {
                var col = preview ? ColorX.Shade(on, dark ? 0.1f : 0.05f) : on;
                var st = g.Save();
                float cw = fill >= 1f ? box.Width + 2 : box.Width * fill + 1;
                g.SetClip(new RectangleF(box.X - 1, box.Y - 1, cw, box.Height + 2), CombineMode.Intersect);
                using (var br = new SolidBrush(col)) g.FillPath(br, path);
                using (var pj = new Pen(col, Dpi(1.2f)) { LineJoin = LineJoin.Round }) g.DrawPath(pj, path);
                g.Restore(st);
            }
        }

        if (ShowFocusRing)
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), new RectangleF(0, 0, Width, Height), Dpi(6f), 1.5f);

        if (_showValue)
        {
            float starsEnd = Dpi(1) + _max * sw + (_max - 1) * gap;
            var tr = new Rectangle((int)starsEnd + Dpi(8), 0, Width - (int)starsEnd - Dpi(8), Height);
            Gfx.Text(g, ValueText(shown), OndaTheme.FontSemibold, tr, shown > 0 ? c.Text : c.TextMuted, Gfx.Left);
        }
        PaintStickyFold(g, new RectangleF(0, 0, Width, Height));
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
    AccessibleRole IOndaAccessible.A11yRole => _readOnly ? AccessibleRole.StaticText : AccessibleRole.Slider;
    string IOndaAccessible.A11yName => AccessibleName ?? OndaStrings.Current.RatingName;
    string? IOndaAccessible.A11yValue => ValueText(_value) + " / " + _max;
    AccessibleStates IOndaAccessible.A11yState => _readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None;
}
