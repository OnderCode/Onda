using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda;

/// <summary>Renk panelindeki sayı kutularının kimliği.</summary>
internal enum ColorField { Hex, R, G, B, H, S, L, A }

/// <summary>Renk panelinin giriş biçimi.</summary>
internal enum ColorMode { Hex, Rgb, Hsl }

/// <summary>
/// <see cref="OndaColorPicker"/> açılır paneli: doygunluk/parlaklık karesi, ton ve saydamlık çubukları, damlalık, hex/RGB/HSL kutuları,
/// hazır renkler, özel renkler ve son kullanılanlar. Açılır pencere odak almadığı için yazı girişi sahibi kontrolün tuş olaylarıyla yürür.
/// </summary>
[ToolboxItem(false)]
internal sealed class OndaColorPanel : OndaControl
{
    /// <summary>Hazır renk paleti: ilk sıra Onda vurgu renkleri.</summary>
    internal static readonly Color[] Palette =
    {
        Color.FromArgb(37, 99, 235), Color.FromArgb(124, 58, 237), Color.FromArgb(219, 39, 119), Color.FromArgb(220, 38, 38),
        Color.FromArgb(234, 88, 12), Color.FromArgb(5, 150, 105), Color.FromArgb(13, 148, 136), Color.FromArgb(71, 85, 105),
        Color.FromArgb(234, 179, 8), Color.FromArgb(132, 204, 22), Color.FromArgb(14, 165, 233), Color.FromArgb(79, 70, 229),
        Color.FromArgb(244, 63, 94), Color.FromArgb(146, 98, 57), Color.FromArgb(156, 163, 175), Color.FromArgb(17, 24, 39),
    };

    const int PerRow = 8;

    float _h, _s = 1f, _v = 1f;
    int _a = 255;
    bool _allowAlpha;
    ColorMode _mode = ColorMode.Hex;
    Color[] _custom = Array.Empty<Color>(), _recent = Array.Empty<Color>();
    enum Drag { None, Sv, Hue, Alpha }
    enum Area { Sv, Hue, Alpha }
    Drag _drag;
    Area _area = Area.Sv;
    int _edit = -1, _hoverSw = -1, _hoverBtn = -1; // hoverBtn: -2 damlalık, 0..2 mod
    string? _buf;
    Lay _lay = new();

    /// <summary>Renk kullanıcı tarafından (sürükleme, yazma, ok tuşu) değişince.</summary>
    internal event Action<Color>? ColorChanged;
    /// <summary>Hazır/özel/son kullanılan renklerden biri seçilince.</summary>
    internal event Action<Color>? SwatchChosen;
    /// <summary>Damlalık düğmesine basılınca.</summary>
    internal event Action? EyedropperRequested;

    internal OndaColorPanel()
    {
        TabStop = false;
        SetStyle(ControlStyles.Selectable, false);
        BackColor = OndaTheme.Colors.Surface;
        Rebuild();
    }

    // ---------------- Durum ----------------

    internal Color Color => OndaColorMath.FromHsv(_h, _s, _v, _allowAlpha ? _a : 255);
    internal float Hue => _h;
    internal float Sat => _s;
    internal float Val => _v;
    internal int Alpha => _a;
    internal bool IsEditing => _edit >= 0;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal ColorMode Mode { get => _mode; set { _mode = value; _edit = -1; _buf = null; Rebuild(); Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool AllowAlpha { get => _allowAlpha; set { _allowAlpha = value; _edit = -1; Rebuild(); Invalidate(); } }

    /// <summary>Paneli bir renge ayarlar (olay tetiklemez). Gri/siyahta ton korunur.</summary>
    internal void SetColor(Color c)
    {
        if (c.IsEmpty) c = Color.FromArgb(37, 99, 235);
        var (h, s, v) = OndaColorMath.ToHsv(c);
        if (s > 0f && v > 0f) _h = h;
        _s = s; _v = v; _a = c.A;
        _buf = null;
        Invalidate();
    }

    internal void SetLists(Color[]? custom, IReadOnlyList<Color> recent)
    {
        _custom = custom ?? Array.Empty<Color>();
        var r = new Color[recent.Count];
        for (int i = 0; i < r.Length; i++) r[i] = recent[i];
        _recent = r;
        Rebuild();
        Invalidate();
    }

    /// <summary>Panelin gereken yüksekliği (kayıt listeleri ve saydamlık çubuğuna göre).</summary>
    internal int PreferredHeight => _lay.Height;
    internal int PreferredWidth => Dpi(288);

    void Raise() { _buf = null; ColorChanged?.Invoke(Color); Invalidate(); }

    void SetHsv(float h, float s, float v)
    {
        _h = OndaColorMath.WrapHue(h); _s = MathX.Clamp(s, 0f, 1f); _v = MathX.Clamp(v, 0f, 1f);
        Raise();
    }

    // ---------------- Yerleşim ----------------

    sealed class Lay
    {
        public Rectangle Sv, Hue, Alpha, Eye, Preview;
        public Rectangle[] Modes = new Rectangle[3];
        public List<(ColorField Id, Rectangle R)> Fields = new();
        public List<(Rectangle R, Color C)> Swatches = new();
        public List<(Rectangle R, string Text)> Captions = new();
        public int Height;
    }

    internal static IReadOnlyList<ColorField> FieldsOf(ColorMode m, bool alpha)
    {
        var l = new List<ColorField>();
        switch (m)
        {
            case ColorMode.Hex: l.Add(ColorField.Hex); break;
            case ColorMode.Rgb: l.AddRange(new[] { ColorField.R, ColorField.G, ColorField.B }); break;
            default: l.AddRange(new[] { ColorField.H, ColorField.S, ColorField.L }); break;
        }
        if (alpha) l.Add(ColorField.A);
        return l;
    }

    void Rebuild()
    {
        var L = new Lay();
        int w = PreferredWidth, pad = Dpi(12), inner = w - pad * 2;
        int y = pad;
        L.Sv = new Rectangle(pad, y, inner, Dpi(150));
        y = L.Sv.Bottom + Dpi(12);

        int bar = Dpi(12), btn = Dpi(32);
        int rowH = _allowAlpha ? bar * 2 + Dpi(8) : btn;
        L.Eye = new Rectangle(pad, y, btn, btn);
        L.Preview = new Rectangle(w - pad - btn, y, btn, btn);
        int bx = L.Eye.Right + Dpi(12), bw = L.Preview.X - Dpi(12) - bx;
        int by = y + (btn - rowH) / 2;
        if (!_allowAlpha) by = y + (btn - bar) / 2;
        L.Hue = new Rectangle(bx, by, bw, bar);
        L.Alpha = _allowAlpha ? new Rectangle(bx, by + bar + Dpi(8), bw, bar) : Rectangle.Empty;
        y += btn + Dpi(14);

        int segW = inner / 3, segH = Dpi(26);
        for (int i = 0; i < 3; i++) L.Modes[i] = new Rectangle(pad + i * segW, y, i == 2 ? inner - segW * 2 : segW, segH);
        y += segH + Dpi(8);

        var ids = FieldsOf(_mode, _allowAlpha);
        int gap = Dpi(6), fh = Dpi(32);
        int alphaW = Dpi(70);
        int x = pad;
        for (int i = 0; i < ids.Count; i++)
        {
            int fw;
            int main = _allowAlpha ? ids.Count - 1 : ids.Count;
            if (ids[i] == ColorField.A) fw = alphaW;
            else
            {
                int avail = inner - (_allowAlpha ? alphaW + gap : 0) - gap * (main - 1);
                fw = avail / main;
            }
            if (i == ids.Count - 1) fw = pad + inner - x;
            L.Fields.Add((ids[i], new Rectangle(x, y, fw, fh)));
            x += fw + gap;
        }
        y += fh + Dpi(14);

        int sw = Dpi(24);
        int step = PerRow > 1 ? (inner - sw) / (PerRow - 1) : 0;
        void Group(string caption, IReadOnlyList<Color> colors)
        {
            if (colors.Count == 0) return;
            L.Captions.Add((new Rectangle(pad, y, inner, Dpi(16)), caption));
            y += Dpi(20);
            for (int i = 0; i < colors.Count; i++)
            {
                int col = i % PerRow, row = i / PerRow;
                L.Swatches.Add((new Rectangle(pad + col * step, y + row * (sw + Dpi(8)), sw, sw), colors[i]));
            }
            int rows = (colors.Count + PerRow - 1) / PerRow;
            y += rows * (sw + Dpi(8)) + Dpi(2);
        }
        Group(OndaStrings.Current.ColorPickerSwatches, Palette);
        Group(OndaStrings.Current.ColorPickerCustom, _custom.Length > 16 ? _custom.Take(16).ToArray() : _custom);
        Group(OndaStrings.Current.ColorPickerRecent, _recent);
        L.Height = y + pad - Dpi(6);
        _lay = L;
        if (Height != L.Height || Width != w) Size = new Size(w, L.Height);
    }

    protected override void OnDpiScaleChanged() { Rebuild(); }

    // ---------------- Alan metinleri ----------------

    internal int FieldValue(ColorField f)
    {
        var c = Color;
        switch (f)
        {
            case ColorField.R: return c.R;
            case ColorField.G: return c.G;
            case ColorField.B: return c.B;
            case ColorField.A: return (int)Math.Round(_a / 255.0 * 100.0, MidpointRounding.AwayFromZero);
        }
        var (h, s, l) = OndaColorMath.ToHsl(c);
        if (s <= 0f) h = _h;
        return f switch
        {
            ColorField.H => (int)Math.Round(h, MidpointRounding.AwayFromZero) % 360,
            ColorField.S => (int)Math.Round(s * 100f, MidpointRounding.AwayFromZero),
            _ => (int)Math.Round(l * 100f, MidpointRounding.AwayFromZero),
        };
    }

    static int MaxOf(ColorField f) => f switch { ColorField.H => 360, ColorField.S or ColorField.L or ColorField.A => 100, _ => 255 };

    string FieldText(ColorField f)
    {
        if (f == ColorField.Hex) return OndaColorMath.ToHex(Color).Substring(1);
        return FieldValue(f).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Bir alanın değerini ayarlar (sınırlara kırpar) ve olay tetikler.</summary>
    internal void SetField(ColorField f, int value)
    {
        value = MathX.Clamp(value, 0, MaxOf(f));
        var c = OndaColorMath.FromHsv(_h, _s, _v);
        switch (f)
        {
            case ColorField.A: _a = (int)Math.Round(value / 100.0 * 255.0, MidpointRounding.AwayFromZero); Raise(); return;
            case ColorField.R: c = Color.FromArgb(value, c.G, c.B); break;
            case ColorField.G: c = Color.FromArgb(c.R, value, c.B); break;
            case ColorField.B: c = Color.FromArgb(c.R, c.G, value); break;
            default:
                {
                    var (h, s, l) = OndaColorMath.ToHsl(c);
                    if (s <= 0f) h = _h;
                    if (f == ColorField.H) h = value; else if (f == ColorField.S) s = value / 100f; else l = value / 100f;
                    c = OndaColorMath.FromHsl(h, s, l);
                    var hv = OndaColorMath.ToHsv(c);
                    _h = f == ColorField.H ? OndaColorMath.WrapHue(value) : hv.S > 0f && hv.V > 0f ? hv.H : _h;
                    _s = hv.S; _v = hv.V;
                    Raise();
                    return;
                }
        }
        var (nh, ns, nv) = OndaColorMath.ToHsv(c);
        if (ns > 0f && nv > 0f) _h = nh;
        _s = ns; _v = nv;
        Raise();
    }

    void SetHexText(string text)
    {
        if (!OndaColorMath.TryParseHex(text, out var c)) return;
        var (h, s, v) = OndaColorMath.ToHsv(c);
        if (s > 0f && v > 0f) _h = h;
        _s = s; _v = v;
        if (_allowAlpha && text.Trim().TrimStart('#').Length is 4 or 8) _a = c.A;
        ColorChanged?.Invoke(Color);
        Invalidate();
    }

    // ---------------- Fare ----------------

    Rectangle Hit(Rectangle r) => Rectangle.Inflate(r, 0, Dpi(5));

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var p = e.Location;
        if (_edit >= 0 && !HitField(p, out _)) EndEdit();

        if (_lay.Sv.Contains(p)) { _drag = Drag.Sv; _area = Area.Sv; DragTo(p); Capture = true; return; }
        if (Hit(_lay.Hue).Contains(p)) { _drag = Drag.Hue; _area = Area.Hue; DragTo(p); Capture = true; return; }
        if (_allowAlpha && Hit(_lay.Alpha).Contains(p)) { _drag = Drag.Alpha; _area = Area.Alpha; DragTo(p); Capture = true; return; }
        if (_lay.Eye.Contains(p)) { EyedropperRequested?.Invoke(); return; }
        for (int i = 0; i < 3; i++)
            if (_lay.Modes[i].Contains(p)) { Mode = (ColorMode)i; return; }
        if (HitField(p, out int fi)) { BeginEdit(fi); return; }
        foreach (var (r, c) in _lay.Swatches)
            if (r.Contains(p)) { SetColorKeepAlpha(c); SwatchChosen?.Invoke(Color); return; }
    }

    void SetColorKeepAlpha(Color c)
    {
        var (h, s, v) = OndaColorMath.ToHsv(c);
        if (s > 0f && v > 0f) _h = h;
        _s = s; _v = v; _buf = null;
        ColorChanged?.Invoke(Color);
        Invalidate();
    }

    bool HitField(Point p, out int index)
    {
        for (int i = 0; i < _lay.Fields.Count; i++)
            if (_lay.Fields[i].R.Contains(p)) { index = i; return true; }
        index = -1;
        return false;
    }

    void DragTo(Point p)
    {
        switch (_drag)
        {
            case Drag.Sv:
                SetHsv(_h, (p.X - _lay.Sv.X) / (float)_lay.Sv.Width, 1f - (p.Y - _lay.Sv.Y) / (float)_lay.Sv.Height);
                break;
            case Drag.Hue:
                SetHsv(Math.Min(359.99f, MathX.Clamp((p.X - _lay.Hue.X) / (float)_lay.Hue.Width, 0f, 1f) * 360f), _s, _v);
                break;
            case Drag.Alpha:
                _a = OndaColorMath.Byte((p.X - _lay.Alpha.X) / (float)_lay.Alpha.Width);
                Raise();
                break;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag != Drag.None) { DragTo(e.Location); return; }
        var p = e.Location;
        int sw = -1, btn = -1;
        for (int i = 0; i < _lay.Swatches.Count; i++) if (_lay.Swatches[i].R.Contains(p)) { sw = i; break; }
        if (_lay.Eye.Contains(p)) btn = -2;
        for (int i = 0; i < 3; i++) if (_lay.Modes[i].Contains(p)) btn = i;
        bool hand = sw >= 0 || btn != -1 || HitField(p, out _) || Hit(_lay.Hue).Contains(p) || (_allowAlpha && Hit(_lay.Alpha).Contains(p));
        Cursor = _lay.Sv.Contains(p) ? Cursors.Cross : hand ? Cursors.Hand : Cursors.Default;
        if (sw != _hoverSw || btn != _hoverBtn) { _hoverSw = sw; _hoverBtn = btn; Invalidate(); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag != Drag.None) { _drag = Drag.None; Capture = false; }
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverSw = -1; _hoverBtn = -1; Invalidate(); base.OnMouseLeave(e); }

    // ---------------- Klavye (sahibi kontrolün açık pencere tuşları) ----------------

    void BeginEdit(int index)
    {
        _edit = index;
        _buf = null; // ilk tuş değeri değiştirir
        _fresh = true;
        Invalidate();
    }

    bool _fresh;

    void EndEdit() { _edit = -1; _buf = null; Invalidate(); }

    internal static char? KeyChar(Keys k, bool hex)
    {
        if (k >= Keys.D0 && k <= Keys.D9) return (char)('0' + (k - Keys.D0));
        if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return (char)('0' + (k - Keys.NumPad0));
        if (hex && k >= Keys.A && k <= Keys.F) return (char)('A' + (k - Keys.A));
        return null;
    }

    /// <summary>Açık pencereye gelen tuşu işler; işlendiyse true (Enter/Esc hariç: onları sahibi kontrol karar verir).</summary>
    internal bool HandleKey(KeyEventArgs e)
    {
        var k = e.KeyCode;
        if (_edit >= 0 && _edit < _lay.Fields.Count) return HandleFieldKey(e);

        int big = e.Shift ? 10 : 1;
        if (e.Control && (k is Keys.Left or Keys.Right)) { SetHsv(_h + (k == Keys.Right ? big : -big), _s, _v); return true; }
        if (e.Control && _allowAlpha && (k is Keys.Up or Keys.Down)) { _a = MathX.Clamp(_a + (k == Keys.Up ? big : -big) * 3, 0, 255); Raise(); return true; }
        int dir = k is Keys.Right or Keys.Up ? 1 : k is Keys.Left or Keys.Down ? -1 : 0;
        if (dir == 0) return false;
        bool horizontal = k is Keys.Left or Keys.Right;
        switch (_area)
        {
            case Area.Hue: SetHsv(_h + dir * big, _s, _v); break;
            case Area.Alpha when _allowAlpha: _a = MathX.Clamp(_a + dir * big * 3, 0, 255); Raise(); break;
            default:
                if (horizontal) SetHsv(_h, _s + dir * 0.01f * big, _v);
                else SetHsv(_h, _s, _v + dir * 0.01f * big);
                break;
        }
        return true;
    }

    bool HandleFieldKey(KeyEventArgs e)
    {
        var f = _lay.Fields[_edit].Id;
        bool hex = f == ColorField.Hex;
        var k = e.KeyCode;
        int max = hex ? 6 : 3;
        if (k is Keys.Enter or Keys.Tab) { EndEdit(); return k == Keys.Enter; }
        if (k == Keys.Back || k == Keys.Delete)
        {
            string cur = _buf ?? (_fresh ? "" : FieldText(f));
            _buf = cur.Length > 0 && k == Keys.Back ? cur.Substring(0, cur.Length - 1) : "";
            _fresh = false;
            ApplyBuffer(f);
            return true;
        }
        if (!hex && (k is Keys.Up or Keys.Down))
        {
            SetField(f, FieldValue(f) + (k == Keys.Up ? 1 : -1) * (e.Shift ? 10 : 1));
            _buf = null; _fresh = true;
            return true;
        }
        var ch = KeyChar(k, hex);
        if (ch == null || e.Control || e.Alt) return k is not (Keys.Escape);
        string b = _fresh || _buf == null ? "" : _buf;
        if (b.Length >= max) b = "";
        _buf = b + ch.Value;
        _fresh = false;
        ApplyBuffer(f);
        return true;
    }

    void ApplyBuffer(ColorField f)
    {
        string b = _buf ?? "";
        var keep = b;
        if (f == ColorField.Hex)
        {
            if (b.Length is 3 or 6) SetHexText(b);
        }
        else if (b.Length > 0 && int.TryParse(b, NumberStyles.None, CultureInfo.InvariantCulture, out int v)) SetField(f, v);
        _buf = keep;
        Invalidate();
    }

    // ---------------- Çizim ----------------

    static void Checker(Graphics g, RectangleF r, float cell)
    {
        using var light = new SolidBrush(Color.FromArgb(255, 255, 255));
        using var dark = new SolidBrush(Color.FromArgb(206, 208, 212));
        var st = g.Save();
        g.SetClip(r, CombineMode.Intersect);
        g.FillRectangle(light, r);
        int cols = (int)Math.Ceiling(r.Width / cell), rows = (int)Math.Ceiling(r.Height / cell);
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
                if ((i + j) % 2 == 1) g.FillRectangle(dark, r.X + i * cell, r.Y + j * cell, cell, cell);
        g.Restore(st);
    }

    void Knob(Graphics g, float cx, float cy, Color fill)
    {
        float d = Dpi(16f), r = d / 2f;
        using (var sh = new Pen(ColorX.Alpha(Color.Black, 70), Dpi(1f))) g.DrawEllipse(sh, cx - r - Dpi(1.2f), cy - r - Dpi(1.2f), d + Dpi(2.4f), d + Dpi(2.4f));
        using (var br = new SolidBrush(fill)) g.FillEllipse(br, cx - r, cy - r, d, d);
        using (var p = new Pen(Color.White, Dpi(2.5f))) g.DrawEllipse(p, cx - r + Dpi(1.2f), cy - r + Dpi(1.2f), d - Dpi(2.4f), d - Dpi(2.4f));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);
        var L = _lay;
        var cur = Color;
        float rad = Dpi(8f);

        // doygunluk / parlaklık karesi
        var st = g.Save();
        using (var path = Gfx.Round(L.Sv, rad))
        {
            g.SetClip(path, CombineMode.Intersect);
            var big = Rectangle.Inflate(L.Sv, 1, 1);
            using (var lg = new LinearGradientBrush(big, Color.White, OndaColorMath.FromHsv(_h, 1f, 1f), 0f)) g.FillRectangle(lg, big);
            using (var lg = new LinearGradientBrush(big, Color.FromArgb(0, 0, 0, 0), Color.Black, 90f)) g.FillRectangle(lg, big);
        }
        g.Restore(st);
        Gfx.DrawRound(g, ColorX.Alpha(c.Text, 28), L.Sv, rad, 1f);
        var opaque = OndaColorMath.FromHsv(_h, _s, _v);
        Knob(g, L.Sv.X + _s * L.Sv.Width, L.Sv.Y + (1f - _v) * L.Sv.Height, opaque);

        // ton çubuğu
        PaintBar(g, L.Hue, () =>
        {
            using var lg = new LinearGradientBrush(Rectangle.Inflate(L.Hue, 1, 1), Color.Red, Color.Red, 0f);
            var cb = new ColorBlend(7) { Positions = new[] { 0f, 1 / 6f, 2 / 6f, 3 / 6f, 4 / 6f, 5 / 6f, 1f } };
            cb.Colors = new[] { Color.FromArgb(255, 0, 0), Color.FromArgb(255, 255, 0), Color.FromArgb(0, 255, 0), Color.FromArgb(0, 255, 255), Color.FromArgb(0, 0, 255), Color.FromArgb(255, 0, 255), Color.FromArgb(255, 0, 0) };
            lg.InterpolationColors = cb;
            g.FillRectangle(lg, Rectangle.Inflate(L.Hue, 1, 1));
        });
        Knob(g, L.Hue.X + Math.Min(_h, 360f) / 360f * L.Hue.Width, L.Hue.Y + L.Hue.Height / 2f, OndaColorMath.FromHsv(_h, 1f, 1f));

        if (_allowAlpha)
        {
            PaintBar(g, L.Alpha, () =>
            {
                Checker(g, L.Alpha, Dpi(6f));
                using var lg = new LinearGradientBrush(Rectangle.Inflate(L.Alpha, 1, 1), Color.FromArgb(0, opaque), opaque, 0f);
                g.FillRectangle(lg, Rectangle.Inflate(L.Alpha, 1, 1));
            });
            Knob(g, L.Alpha.X + _a / 255f * L.Alpha.Width, L.Alpha.Y + L.Alpha.Height / 2f, Color.FromArgb(_a, opaque));
        }

        // damlalık düğmesi ve önizleme
        bool eyeHot = _hoverBtn == -2;
        Gfx.FillRound(g, eyeHot ? ColorX.Alpha(c.Primary, 24) : c.SurfaceAlt, L.Eye, Dpi(8f));
        Gfx.DrawRound(g, eyeHot ? c.Primary : c.Border, L.Eye, Dpi(8f), 1f);
        DrawEyedropperIcon(g, L.Eye, eyeHot ? c.Primary : c.Text);

        var pv = L.Preview;
        st = g.Save();
        using (var path = Gfx.Round(pv, Dpi(8f)))
        {
            g.SetClip(path, CombineMode.Intersect);
            if (cur.A < 255) Checker(g, pv, Dpi(6f));
            using var br = new SolidBrush(cur);
            g.FillRectangle(br, pv);
        }
        g.Restore(st);
        Gfx.DrawRound(g, ColorX.Alpha(c.Text, 40), pv, Dpi(8f), 1f);

        // biçim seçici
        var seg = Rectangle.Union(L.Modes[0], L.Modes[2]);
        Gfx.FillRound(g, c.SurfaceAlt, seg, Dpi(8f));
        string[] names = { "HEX", "RGB", "HSL" };
        for (int i = 0; i < 3; i++)
        {
            var r = Rectangle.Inflate(L.Modes[i], -Dpi(2), -Dpi(2));
            bool sel = (int)_mode == i;
            if (sel)
            {
                Gfx.FillRound(g, c.Surface, r, Dpi(6f));
                Gfx.DrawRound(g, c.Border, r, Dpi(6f), 1f);
            }
            else if (_hoverBtn == i) Gfx.FillRound(g, ColorX.Alpha(c.Text, 12), r, Dpi(6f));
            Gfx.Text(g, names[i], OndaTheme.FontSemiboldSmall, r, sel ? c.Text : c.TextMuted, Gfx.Center);
        }

        // sayı kutuları
        for (int i = 0; i < L.Fields.Count; i++)
        {
            var (id, r) = L.Fields[i];
            bool editing = i == _edit;
            Gfx.FillRound(g, c.Surface, r, Dpi(8f));
            Gfx.DrawRound(g, editing ? c.Primary : c.Border, r, Dpi(8f), editing ? Dpi(1.6f) : 1f);
            string label = id == ColorField.Hex ? "#" : id.ToString();
            var lr = new Rectangle(r.X + Dpi(9), r.Y, Dpi(14), r.Height);
            Gfx.Text(g, label, OndaTheme.FontSemiboldSmall, lr, c.TextMuted, Gfx.Left);
            string text = editing && _buf != null ? _buf : FieldText(id);
            var tr = new Rectangle(r.X + Dpi(22), r.Y, r.Width - Dpi(22) - Dpi(id == ColorField.A ? 20 : 8), r.Height);
            var flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            Gfx.Text(g, text, id == ColorField.Hex ? OndaTheme.FontMono : OndaTheme.Font, tr, c.Text, id == ColorField.Hex ? TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding : flags);
            if (id == ColorField.A) Gfx.Text(g, "%", OndaTheme.FontSmall, new Rectangle(r.Right - Dpi(20), r.Y, Dpi(14), r.Height), c.TextMuted, Gfx.Center);
            if (editing)
            {
                int tw = text.Length == 0 ? 0 : Gfx.Measure(text + ".", id == ColorField.Hex ? OndaTheme.FontMono : OndaTheme.Font).Width - Gfx.Measure(".", id == ColorField.Hex ? OndaTheme.FontMono : OndaTheme.Font).Width;
                int cx = id == ColorField.Hex ? tr.X + tw + Dpi(1) : tr.Right + Dpi(1);
                using var pen = new Pen(c.Primary, Dpi(1.4f));
                g.DrawLine(pen, cx, r.Y + Dpi(8), cx, r.Bottom - Dpi(8));
            }
        }

        // başlıklar ve renk kutucukları
        foreach (var (r, t) in L.Captions) Gfx.Text(g, t, OndaTheme.FontSemiboldSmall, r, c.TextMuted, Gfx.Left);
        for (int i = 0; i < L.Swatches.Count; i++)
        {
            var (r, col) = L.Swatches[i];
            bool hot = i == _hoverSw, sel = OndaColorMath.SameRgb(col, cur);
            var rr = hot ? RectangleF.Inflate(r, Dpi(1.5f), Dpi(1.5f)) : (RectangleF)r;
            Gfx.FillRound(g, col, rr, Dpi(7f));
            Gfx.DrawRound(g, ColorX.Alpha(c.Text, dark ? 60 : 36), rr, Dpi(7f), 1f);
            if (sel)
            {
                Gfx.DrawRound(g, c.Primary, RectangleF.Inflate(rr, Dpi(3f), Dpi(3f)), Dpi(9f), Dpi(1.6f));
                Gfx.Text(g, "", OndaTheme.IconFontSmall, Rectangle.Round(rr), OndaColorMath.OnColor(col), Gfx.Center);
            }
        }
    }

    void PaintBar(Graphics g, Rectangle r, Action fill)
    {
        var st = g.Save();
        using (var path = Gfx.Round(r, r.Height / 2f)) { g.SetClip(path, CombineMode.Intersect); fill(); }
        g.Restore(st);
        Gfx.DrawRound(g, ColorX.Alpha(C.Text, 28), r, r.Height / 2f, 1f);
    }

    static void DrawEyedropperIcon(Graphics g, Rectangle box, Color col)
    {
        float s = Math.Min(box.Width, box.Height) / 32f;
        float cx = box.X + box.Width / 2f, cy = box.Y + box.Height / 2f;
        using var pen = new Pen(col, 2.4f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        // gövde: sol alttan sağ üste
        g.DrawLine(pen, cx - 7 * s, cy + 7 * s, cx + 3 * s, cy - 3 * s);
        // ucundaki yuvarlak başlık
        using var thick = new Pen(col, 5.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(thick, cx + 5 * s, cy - 5 * s, cx + 7 * s, cy - 7 * s);
        // damla ucu
        using var br = new SolidBrush(col);
        g.FillEllipse(br, cx - 9.6f * s, cy + 8.2f * s, 2.8f * s, 2.8f * s);
    }
}
