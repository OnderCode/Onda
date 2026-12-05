using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// İş akışı durum şeridi (Teklif → Onay → Sevk → Fatura → Kapandı): her adımda ikon, ad ve tarih/kişi alt yazısı;
/// durumlar Tamamlandı / Sürüyor / Bekliyor / Atlandı / Başarısız. Süren adımda nabız halkası, tamamlanan kısma kadar
/// animasyonla dolan çizgi. Dar alanda kendiliğinden dikey olur. Kayıt detay ekranlarının üst şeridi içindir
/// (sihirbaz adımlarının yerine geçmez: bu bir durum göstergesidir).
/// </summary>
[ToolboxItem(true), DefaultEvent("StepClick")]
[System.Drawing.ToolboxBitmap(typeof(OndaStatusFlow))]
public class OndaStatusFlow : OndaControl, IOndaAccessible
{
    const int MarkerPx = 30, PadPx = 12, HeaderPad = 10, NameH = 20, CapH = 18, RowPx = 58, PulseMs = 1700;

    readonly OndaStatusStepCollection _steps;
    OndaFlowOrientation _orientation = OndaFlowOrientation.Auto;
    bool _allowClick, _primed;
    int _minStepW = 120, _lastCurrent = -2, _hover = -1, _focusIdx = -1, _pressIdx = -1;
    string? _a11yName;
    Tween[] _fill = Array.Empty<Tween>(), _fail = Array.Empty<Tween>(), _cur = Array.Empty<Tween>(), _pop = Array.Empty<Tween>(), _line = Array.Empty<Tween>();
    readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary><see cref="AllowStepClick"/> açıkken bir adıma tıklanınca (ya da Enter/Space ile seçilince).</summary>
    public event EventHandler<OndaStatusStepEventArgs>? StepClick;

    /// <summary>Geçerli adım değişince (ilerletme, geri alma, hata ya da adımın durumu elle değişince).</summary>
    public event EventHandler? CurrentChanged;

    /// <summary>Durum akışını oluşturur.</summary>
    public OndaStatusFlow()
    {
        _steps = new OndaStatusStepCollection(this);
        Size = new Size(Dpi(640), Dpi(HeaderPad + MarkerPx + 8 + NameH + CapH + 6));
        TabStop = false;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Akışın adımları.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public OndaStatusStepCollection Steps => _steps;

    /// <summary>Yön: Auto'da adım başına <see cref="MinStepWidth"/> sığmazsa dikey olur.</summary>
    [Category("Onda"), DefaultValue(OndaFlowOrientation.Auto)]
    public OndaFlowOrientation Orientation
    {
        get => _orientation;
        set { if (_orientation == value) return; _orientation = value; Invalidate(); }
    }

    /// <summary>Otomatik yönde adım başına gereken en az genişlik (mantıksal piksel, 60..400).</summary>
    [Category("Onda"), DefaultValue(120)]
    public int MinStepWidth
    {
        get => _minStepW;
        set { _minStepW = MathX.Clamp(value, 60, 400); Invalidate(); }
    }

    /// <summary>Adımlara tıklanabilsin (el imleci, klavyeyle gezme, <see cref="StepClick"/>).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowStepClick
    {
        get => _allowClick;
        set { _allowClick = value; TabStop = value; if (!value) { _hover = -1; OndaTooltip.Hide(); } Cursor = Cursors.Default; Invalidate(); }
    }

    /// <summary>Şu an dikey mi çiziliyor.</summary>
    [Browsable(false)]
    public bool IsVertical => StatusFlowLogic.IsVertical(_orientation, Width, _steps.Count, Dpi(_minStepW));

    /// <summary>Ekran okuyucu için kontrol adı (boşsa dil metni).</summary>
    [Category("Onda")]
    public string AccessibleListName { get => _a11yName ?? OndaStrings.Current.StatusFlowName; set => _a11yName = value; }
    bool ShouldSerializeAccessibleListName() => _a11yName != null;
    void ResetAccessibleListName() => _a11yName = null;

    /// <summary>Süren (ya da hatalı) adımın sırası; hepsi tamamsa adım sayısı, akış başlamadıysa -1. Atamak önceki adımları tamamlar, sonrakileri beklemeye alır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CurrentIndex
    {
        get => StatusFlowLogic.CurrentIndex(States());
        set { var s = States(); StatusFlowLogic.SetCurrent(s, value); Apply(s); }
    }

    /// <summary>Adım ekler ve döner.</summary>
    public OndaStatusStep AddStep(string text, string caption = "", string icon = "", OndaStepState state = OndaStepState.Pending)
    {
        var s = new OndaStatusStep(text, caption, icon, state);
        _steps.Add(s);
        return s;
    }

    /// <summary>Süren adımı tamamlayıp sıradakine geçer (ilk çağrıda akışı başlatır). Geçilemediyse (hata, bitti) false.</summary>
    public bool Advance() { var s = States(); bool ok = StatusFlowLogic.Advance(s); if (ok) Apply(s); return ok; }

    /// <summary>Hatalı adımı yeniden süren yapar; hata yoksa bir önceki adıma döner. Dönülemediyse false.</summary>
    public bool GoBack() { var s = States(); bool ok = StatusFlowLogic.GoBack(s); if (ok) Apply(s); return ok; }

    /// <summary>Süren adımı hatalı işaretler (akış orada durur).</summary>
    public bool Fail() { var s = States(); bool ok = StatusFlowLogic.Fail(s); if (ok) Apply(s); return ok; }

    /// <summary>Bütün adımları bekliyor durumuna alır.</summary>
    public void Reset() { var s = States(); for (int i = 0; i < s.Length; i++) s[i] = OndaStepState.Pending; Apply(s); }

    OndaStepState[] States() { var a = new OndaStepState[_steps.Count]; for (int i = 0; i < a.Length; i++) a[i] = _steps[i].State; return a; }

    void Apply(OndaStepState[] s)
    {
        for (int i = 0; i < s.Length; i++) if (_steps[i].State != s[i]) _steps[i].State = s[i];
    }

    // ---------------- Değişiklik bildirimi ----------------

    internal void StepsChanged()
    {
        SyncArrays();
        _hover = _pressIdx = -1;
        if (_focusIdx >= _steps.Count) _focusIdx = _steps.Count - 1;
        Changed(true);
    }

    internal void StepChanged(OndaStatusStep step, bool stateChanged)
    {
        if (stateChanged)
        {
            int i = _steps.IndexOf(step);
            if (i >= 0 && i < _pop.Length && _primed && OndaMotion.On) { _pop[i].Snap(0f); _pop[i].To(1f, 340, OndaMotion.Linear); }
        }
        Changed(stateChanged);
    }

    void Changed(bool states)
    {
        if (states) SyncTargets();
        int cur = CurrentIndex;
        if (cur != _lastCurrent)
        {
            bool first = _lastCurrent == -2;
            _lastCurrent = cur;
            if (!first) CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
        if (IsHandleCreated) Animate();
        Invalidate();
    }

    void SyncArrays()
    {
        int n = _steps.Count;
        if (_fill.Length == n) return;
        Tween[] Grow(Tween[] a, int len)
        {
            var r = new Tween[len];
            for (int i = 0; i < len; i++) r[i] = i < a.Length ? a[i] : new Tween();
            return r;
        }
        _fill = Grow(_fill, n); _fail = Grow(_fail, n); _cur = Grow(_cur, n); _pop = Grow(_pop, n); _line = Grow(_line, Math.Max(0, n - 1));
        _primed = false; // yeni adımlar animasyonsuz oturur
    }

    /// <summary>Tween hedeflerini adımların durumuna eşitler; ilk seferde animasyonsuz.</summary>
    internal void SyncTargets()
    {
        SyncArrays();
        bool anim = _primed && IsHandleCreated && Visible && OndaMotion.On;
        var s = States();
        for (int i = 0; i < s.Length; i++)
        {
            Set(_fill[i], s[i] == OndaStepState.Done ? 1f : 0f, 300, anim);
            Set(_fail[i], s[i] == OndaStepState.Failed ? 1f : 0f, 260, anim);
            Set(_cur[i], s[i] == OndaStepState.Current ? 1f : 0f, 260, anim);
            if (i < _line.Length) Set(_line[i], StatusFlowLogic.ConnectorFilled(s, i) ? 1f : 0f, 420, anim, OndaMotion.EaseInOut);
        }
        _primed = IsHandleCreated;
    }

    static void Set(Tween t, float target, int ms, bool animate, Func<float, float>? ease = null)
    {
        if (t.Target == target) return;
        if (animate) t.To(target, ms, ease); else t.Snap(target);
    }

    // ---------------- Hareket ----------------

    internal float Pulse => (float)((_clock.ElapsedMilliseconds % PulseMs) / (double)PulseMs);

    /// <summary>Bir hareket karesi (testler doğrudan çağırabilir).</summary>
    internal bool StepMotion(int ms)
    {
        bool more = false;
        for (int i = 0; i < _fill.Length; i++)
        {
            more |= _fill[i].Advance(ms);
            more |= _fail[i].Advance(ms);
            more |= _cur[i].Advance(ms);
            more |= _pop[i].Advance(ms);
        }
        foreach (var l in _line) more |= l.Advance(ms);
        return more;
    }

    protected override bool OnAnimate()
    {
        bool more = StepMotion(OndaMotion.FrameMs);
        // nabız: yalnız görünürken ve hareket açıkken sürer
        if (OndaMotion.On && Visible && HasCurrent()) more = true;
        return more;
    }

    bool HasCurrent()
    {
        for (int i = 0; i < _steps.Count; i++) if (_steps[i].State == OndaStepState.Current) return true;
        return false;
    }

    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) Animate(); }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SyncTargets();
        _primed = true;
        Animate();
    }

    // ---------------- Yerleşim ----------------

    int RowH => Dpi(RowPx);

    /// <summary>Verilen genişlikte gereken yükseklik (yatayda sabit, dikeyde adım sayısına göre).</summary>
    public int PreferredHeightFor(int width)
    {
        if (StatusFlowLogic.IsVertical(_orientation, width, _steps.Count, Dpi(_minStepW)))
            return Dpi(PadPx) * 2 + Math.Max(1, _steps.Count) * RowH;
        return Dpi(HeaderPad + MarkerPx + 8 + NameH + CapH + 6);
    }

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
    {
        int w = proposedSize.Width > 0 && proposedSize.Width < int.MaxValue ? proposedSize.Width : Width;
        return new Size(w, PreferredHeightFor(w));
    }

    internal FlowGeometry[] Geometry()
    {
        int n = _steps.Count;
        if (IsVertical)
            return StatusFlowLogic.Vertical(Width, n, Dpi(MarkerPx), RowH, Dpi(PadPx), Dpi(12), Dpi(NameH + CapH));
        int top = Dpi(HeaderPad);
        return StatusFlowLogic.Horizontal(Width, n, Dpi(MarkerPx), top, top + Dpi(MarkerPx) + Dpi(8), Dpi(NameH), Dpi(PadPx), Height);
    }

    Rectangle CaptionRect(FlowGeometry g)
        => IsVertical ? new Rectangle(g.Text.X, g.Text.Y + Dpi(NameH), g.Text.Width, Dpi(CapH))
                      : new Rectangle(g.Text.X, g.Text.Bottom, g.Text.Width, Dpi(CapH));

    // ---------------- Metinler ----------------

    internal static string StateText(OndaStepState s) => s switch
    {
        OndaStepState.Done => OndaStrings.Current.StatusFlowDone,
        OndaStepState.Current => OndaStrings.Current.StatusFlowCurrent,
        OndaStepState.Skipped => OndaStrings.Current.StatusFlowSkipped,
        OndaStepState.Failed => OndaStrings.Current.StatusFlowFailed,
        _ => OndaStrings.Current.StatusFlowPending,
    };

    /// <summary>Adımın alt yazısı: elle yazılan ya da (yoksa) süren/atlanan/hatalı adımın durum metni.</summary>
    internal static string CaptionOf(OndaStatusStep s)
    {
        if (s.Caption.Length > 0) return s.Caption;
        return s.State is OndaStepState.Current or OndaStepState.Skipped or OndaStepState.Failed ? StateText(s.State) : "";
    }

    // ---------------- Fare / klavye ----------------

    int HitStep(Point p)
    {
        var geo = Geometry();
        for (int i = 0; i < geo.Length; i++) if (geo[i].Bounds.Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitStep(e.Location);
        if (h == _hover) return;
        _hover = h;
        Cursor = _allowClick && h >= 0 ? Cursors.Hand : Cursors.Default;
        UpdateTip(h);
        Invalidate();
    }

    void UpdateTip(int h)
    {
        if (h < 0 || h >= _steps.Count) { OndaTooltip.Hide(); return; }
        var g = Geometry()[h];
        var st = _steps[h];
        string cap = CaptionOf(st);
        bool cut = Gfx.Measure(st.Text, OndaTheme.FontSemibold).Width > g.Text.Width
                   || (cap.Length > 0 && Gfx.Measure(cap, OndaTheme.FontSmall).Width > g.Text.Width);
        if (!cut) { OndaTooltip.Hide(); return; }
        OndaTooltip.Show(this, Rectangle.Union(g.Text, CaptionRect(g)), cap.Length > 0 ? cap : st.Text, cap.Length > 0 ? st.Text : null);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hover >= 0) { _hover = -1; OndaTooltip.Hide(); Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_allowClick && e.Button == MouseButtons.Left) { _pressIdx = HitStep(e.Location); if (_pressIdx >= 0) _focusIdx = _pressIdx; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int p = _pressIdx;
        _pressIdx = -1;
        if (_allowClick && e.Button == MouseButtons.Left && p >= 0 && p == HitStep(e.Location)) RaiseStepClick(p);
    }

    void RaiseStepClick(int i)
    {
        if (i < 0 || i >= _steps.Count) return;
        StepClick?.Invoke(this, new OndaStatusStepEventArgs(_steps[i], i));
    }

    /// <summary>Adımı klavyeyle/kodla seçmiş gibi <see cref="StepClick"/> tetikler (yalnız <see cref="AllowStepClick"/> açıkken).</summary>
    public void PerformStepClick(int index)
    {
        if (_allowClick && Enabled) RaiseStepClick(index);
    }

    protected override bool IsInputKey(Keys k) => _allowClick && k is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!_allowClick || _steps.Count == 0) return;
        int n = _steps.Count, f = _focusIdx < 0 ? Math.Max(0, CurrentIndex) : _focusIdx;
        f = MathX.Clamp(f, 0, n - 1);
        switch (e.KeyCode)
        {
            case Keys.Right: case Keys.Down: _focusIdx = Math.Min(n - 1, f + 1); break;
            case Keys.Left: case Keys.Up: _focusIdx = Math.Max(0, f - 1); break;
            case Keys.Home: _focusIdx = 0; break;
            case Keys.End: _focusIdx = n - 1; break;
            case Keys.Enter: case Keys.Space: _focusIdx = f; RaiseStepClick(f); e.Handled = true; Invalidate(); return;
            default: return;
        }
        e.Handled = true;
        Invalidate();
        A11yNotify(AccessibleEvents.Focus, _focusIdx);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        if (_focusIdx < 0 && _steps.Count > 0) _focusIdx = MathX.Clamp(CurrentIndex, 0, _steps.Count - 1);
        base.OnGotFocus(e);
    }

    // ---------------- Çizim ----------------

    static Color Lerp(Color a, Color b, float t) => ColorX.Blend(a, b, MathX.Clamp(t, 0f, 1f));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        if (!_primed || _fill.Length != _steps.Count) SyncTargets();
        int n = _steps.Count;
        if (n == 0) return;

        var c = C;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        bool vertical = IsVertical;
        var geo = Geometry();
        var states = States();

        // çizgiler (işaretçilerin altında)
        var track = ColorX.Alpha(c.BorderStrong, dark ? 150 : 200);
        var done = ColorX.Readable(c.Success);
        float lw = Dpi(3f), gap = Dpi(5f);
        for (int i = 0; i < n - 1; i++)
        {
            var a = geo[i].Marker; var b = geo[i + 1].Marker;
            float x1, y1, x2, y2;
            if (vertical) { x1 = x2 = a.X + a.Width / 2f; y1 = a.Bottom + gap; y2 = b.Top - gap; }
            else { y1 = y2 = a.Y + a.Height / 2f; x1 = a.Right + gap; x2 = b.Left - gap; }
            if ((vertical ? y2 - y1 : x2 - x1) <= 1f) continue;
            DrawLine(g, track, x1, y1, x2, y2, lw);
            float t = i < _line.Length ? _line[i].Value : 0f;
            if (t > 0.001f) DrawLine(g, done, x1, y1, x1 + (x2 - x1) * t, y1 + (y2 - y1) * t, lw);
        }

        for (int i = 0; i < n; i++) DrawStep(g, i, geo[i], _steps[i], states[i], vertical, dark);
    }

    static void DrawLine(Graphics g, Color col, float x1, float y1, float x2, float y2, float w)
    {
        using var pen = new Pen(col, w) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, x1, y1, x2, y2);
    }

    void DrawStep(Graphics g, int i, FlowGeometry geo, OndaStatusStep step, OndaStepState state, bool vertical, bool dark)
    {
        var c = C;
        float fill = _fill[i].Value, fail = _fail[i].Value, cur = _cur[i].Value;
        bool hot = _allowClick && Enabled && _hover == i;

        float scale = 1f + 0.12f * (float)Math.Sin(Math.PI * _pop[i].Value);
        var m = RectangleF.Inflate(geo.Marker, geo.Marker.Width * (scale - 1f) / 2f, geo.Marker.Height * (scale - 1f) / 2f);
        float bw = Dpi(state == OndaStepState.Current ? 2f : 1.6f);

        var success = ColorX.Readable(c.Success);
        var danger = ColorX.Readable(c.Danger);
        var primary = c.Primary;

        // nabız halkası + sabit hale
        if (state == OndaStepState.Current)
        {
            if (OndaMotion.On)
            {
                float p = Pulse, grow = Dpi(9f) * OndaMotion.EaseOut(p);
                var ring = RectangleF.Inflate(m, grow, grow);
                using var pen = new Pen(ColorX.Alpha(primary, (int)(110 * (1f - p) * cur)), Dpi(2f));
                g.DrawEllipse(pen, ring.X + Dpi(1f), ring.Y + Dpi(1f), ring.Width - Dpi(2f), ring.Height - Dpi(2f));
            }
            var halo = RectangleF.Inflate(m, Dpi(3.5f), Dpi(3.5f));
            using (var br = new SolidBrush(ColorX.Alpha(primary, (int)((dark ? 40 : 28) * cur)))) g.FillEllipse(br, halo);
        }
        if (hot)
        {
            var hh = RectangleF.Inflate(m, Dpi(4f), Dpi(4f));
            using var br = new SolidBrush(ColorX.Alpha(c.Text, dark ? 26 : 16));
            g.FillEllipse(br, hh);
        }

        // zemin ve kenarlık: bekliyor → süren → tamamlandı / hata
        var face = Lerp(c.Surface, Lerp(c.Surface, primary, dark ? 0.22f : 0.10f), cur);
        face = Lerp(face, success, fill);
        face = Lerp(face, danger, fail);
        var edge = Lerp(Lerp(ColorX.Alpha(c.BorderStrong, 255), primary, cur), success, fill);
        edge = Lerp(edge, danger, fail);
        if (!Enabled) { face = Lerp(face, c.Background, 0.4f); edge = Lerp(edge, c.Background, 0.4f); }

        using (var br = new SolidBrush(face)) g.FillEllipse(br, m);
        if (state == OndaStepState.Skipped)
        {
            using var pen = new Pen(ColorX.Alpha(c.TextMuted, 190), Dpi(1.4f)) { DashStyle = DashStyle.Dot };
            g.DrawEllipse(pen, m.X + bw / 2, m.Y + bw / 2, m.Width - bw, m.Height - bw);
        }
        else
        {
            using var pen = new Pen(edge, bw);
            g.DrawEllipse(pen, m.X + bw / 2, m.Y + bw / 2, m.Width - bw, m.Height - bw);
        }

        // klavye odağı
        if (ShowFocusRing && _allowClick && _focusIdx == i)
        {
            var fr = RectangleF.Inflate(m, Dpi(4.5f), Dpi(4.5f));
            using var pen = new Pen(ColorX.Alpha(primary, 170), Dpi(1.5f));
            g.DrawEllipse(pen, fr);
        }

        PaintGlyph(g, i, m, step, state, face, fill, fail);
        PaintText(g, geo, step, state, vertical, hot);
    }

    void PaintGlyph(Graphics g, int i, RectangleF m, OndaStatusStep step, OndaStepState state, Color face, float fill, float fail)
    {
        var c = C;
        var r = Rectangle.Round(m);
        if (state == OndaStepState.Skipped)
        {
            float cx = m.X + m.Width / 2f, cy = m.Y + m.Height / 2f, hw = m.Width * 0.17f;
            using var pen = new Pen(ColorX.Alpha(c.TextMuted, 200), Dpi(2f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, cx - hw, cy, cx + hw, cy);
            return;
        }

        float over = Math.Max(fill, fail);
        // kendi simgesi (numara ya da ikon): tamamlanma/hata ilerledikçe silinir
        if (over < 0.98f)
        {
            var col = Lerp(state == OndaStepState.Current || _cur[i].Value > 0.5f ? c.Primary : c.TextMuted, face, over);
            if (step.Icon.Length > 0) Gfx.Text(g, step.Icon, OndaTheme.IconFont, r, col, Gfx.Center);
            else Gfx.Text(g, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), OndaTheme.FontSemibold, r, col, Gfx.Center);
        }
        if (fill > 0.02f && state != OndaStepState.Failed)
            Gfx.Text(g, "", OndaTheme.IconFont, r, Lerp(face, Color.White, fill), Gfx.Center);
        if (fail > 0.02f)
            Gfx.Text(g, "", OndaTheme.IconFont, r, Lerp(face, Color.White, fail), Gfx.Center);
    }

    const TextFormatFlags CenterEllipsis = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

    void PaintText(Graphics g, FlowGeometry geo, OndaStatusStep step, OndaStepState state, bool vertical, bool hot)
    {
        var c = C;
        var nameCol = state switch
        {
            OndaStepState.Pending or OndaStepState.Skipped => c.TextMuted,
            OndaStepState.Failed => ColorX.Readable(c.Danger),
            _ => c.Text,
        };
        if (hot) nameCol = state is OndaStepState.Pending or OndaStepState.Skipped ? c.Text : nameCol;
        if (!Enabled) nameCol = ColorX.Blend(nameCol, c.Background, 0.45f);
        var flags = vertical ? Gfx.Left : CenterEllipsis;

        var tr = geo.Text;
        string cap = CaptionOf(step);
        if (vertical && cap.Length == 0) tr = new Rectangle(tr.X, tr.Y + Dpi(CapH) / 2, tr.Width, tr.Height - Dpi(CapH));
        Gfx.Text(g, step.Text, OndaTheme.FontSemibold, new Rectangle(tr.X, tr.Y, tr.Width, Dpi(NameH)), nameCol, flags);

        if (cap.Length == 0) return;
        var capCol = step.Caption.Length > 0 ? c.TextMuted : state switch
        {
            OndaStepState.Current => c.Primary,
            OndaStepState.Failed => ColorX.Readable(c.Danger),
            _ => c.TextMuted,
        };
        var cr = CaptionRect(geo);
        Gfx.Text(g, cap, OndaTheme.FontSmall, cr, capCol, flags);
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleName ?? AccessibleListName;
    string? IOndaAccessible.A11yValue
    {
        get
        {
            int cur = CurrentIndex;
            return cur >= 0 && cur < _steps.Count ? _steps[cur].Text : null;
        }
    }
#if NETFRAMEWORK
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
#endif
    int IOndaAccessible.A11yChildCount => _steps.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int index)
    {
        var st = _steps[index];
        var geo = Geometry();
        var b = index < geo.Length ? geo[index].Bounds : Rectangle.Empty;
        var s = AccessibleStates.None;
        if (st.State == OndaStepState.Current) s |= AccessibleStates.Selected;
        if (_allowClick) s |= AccessibleStates.Selectable | AccessibleStates.Focusable;
        string cap = st.Caption.Length > 0 ? ", " + st.Caption : "";
        return new OndaA11yChild(st.Text + ", " + StateText(st.State) + cap, AccessibleRole.ListItem, s, b, null,
            _allowClick ? OndaStrings.Current.ActionClick : null);
    }

    void IOndaAccessible.A11yChildAction(int index) => PerformStepClick(index);
}
