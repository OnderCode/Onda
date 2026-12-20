using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>
/// Turun üst katmanı: sahibin istemci alanını kaplayan, odak almayan, piksel başına saydam (katmanlı) pencere.
/// Karartmayı, hedefin deliğini, vurgu halkasını ve balonu tek bir bitmap olarak çizer; fare ve klavyeyi kendi işler.
/// </summary>
internal sealed class TourOverlay : Form, IMessageFilter
{
    const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104, WM_MOUSEACTIVATE = 0x21;
    const int MoveMs = 340, FadeInMs = 240, FadeOutMs = 160;

    enum Hit { None, Back, Next, Skip, Balloon, Hole }

    struct Frame
    {
        public RectangleF Hole, Bubble;
        public bool HasHole;
        public float Arrow;
        public OndaTourPlacement Side;
    }

    /// <summary>Balonun içeriğinin balonun sol üst köşesine göre yerleşimi.</summary>
    sealed class Metrics
    {
        public Size Size;
        public Rectangle Icon, Title, Text, Skip, Dots, Count, Back, Next;
        public bool HasIcon, HasText, HasSkip, HasBack, HasDots, HasCount;
        public int Radius, Pad, ArrowH, ArrowHalf, DotD, DotGap, Pill;
        public string CountText = "";
    }

    readonly OndaTour _tour;
    readonly Form _owner;
    readonly Surface _surf = new();
    readonly Tween _move = new(1), _fade = new(0);
    readonly System.Windows.Forms.Timer _timer = new() { Interval = OndaMotion.FrameMs };
    readonly System.Windows.Forms.Timer _poll = new() { Interval = 150 };
    readonly Stopwatch _sw = new();
    readonly Font _underline = new(OndaTheme.FontSmall, FontStyle.Underline);

    OndaTourStep? _step;
    Metrics? _metrics;
    Frame _from, _to, _cur;
    Rectangle _holeRect, _bounds;
    Size _size;
    Point _loc;
    int _index, _count, _dpi, _last;
    bool _hasFrame, _closing, _detached;
    Hit _hover = Hit.None, _down = Hit.None;

    public TourOverlay(OndaTour tour, Form owner)
    {
        _tour = tour;
        _owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = OndaStrings.Current.TourName;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        _dpi = owner.DeviceDpi;
        var r = OwnerClientScreen();
        _size = r.Size;
        _loc = r.Location;
        Bounds = r;
        RecomputeBounds();
        _timer.Tick += (_, _) => Tick();
        _poll.Tick += (_, _) => Sync();
        owner.Resize += OwnerChanged;
        owner.LocationChanged += OwnerChanged;
        OndaTheme.Changed += ThemeChanged;
        Application.AddMessageFilter(this);
    }

    // ---------------- Pencere ----------------

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x08000000 | 0x80; // LAYERED | NOACTIVATE | TOOLWINDOW
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)3; return; } // MA_NOACTIVATE: tıklama sahibin odağını çalmaz
        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e) { }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    Rectangle OwnerClientScreen() => new(_owner.PointToScreen(Point.Empty), _owner.ClientSize);

    int S(int px) => OndaDpi.ScaleFor(px, _dpi);

    void RecomputeBounds()
    {
        var full = new Rectangle(Point.Empty, _size);
        try
        {
            var wa = Screen.FromRectangle(new Rectangle(_loc, _size)).WorkingArea;
            var b = Rectangle.Intersect(full, new Rectangle(wa.X - _loc.X, wa.Y - _loc.Y, wa.Width, wa.Height));
            _bounds = b.Width > 0 && b.Height > 0 ? b : full;
        }
        catch { _bounds = full; }
    }

    // ---------------- Adım ----------------

    public void ShowStep(OndaTourStep step, int index, int count, bool animate)
    {
        if (_closing) return;
        _step = step;
        _index = index;
        _count = count;
        AccessibleName = step.Title;
        AccessibleDescription = step.Text;
        bool first = !_hasFrame;
        SyncGeometry();
        Rebuild(animate && !first && OndaMotion.On);
        if (!Visible)
        {
            Show(_owner);
            _fade.Snap(0);
            _fade.To(1, FadeInMs, OndaMotion.EaseOut);
            StartTimer();
            Render();
            _poll.Start();
        }
        if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
    }

    /// <summary>Sahibin konumu/boyutu/DPI'ı değiştiyse katman geometrisini günceller; değiştiyse true.</summary>
    bool SyncGeometry()
    {
        var r = OwnerClientScreen();
        if (r.Width <= 0 || r.Height <= 0) return false;
        int dpi = _owner.DeviceDpi;
        bool changed = r.Size != _size || r.Location != _loc || dpi != _dpi;
        _dpi = dpi;
        _size = r.Size;
        _loc = r.Location;
        if (changed) RecomputeBounds();
        return changed;
    }

    void OwnerChanged(object? s, EventArgs e) => Sync();

    /// <summary>Sahibi ve hedefi izler: taşındı/boyutlandıysa katmanı, hedef kaydıysa deliği günceller.</summary>
    void Sync()
    {
        if (_closing || _detached || _step == null || !_hasFrame) return;
        if (_owner.IsDisposed || !_owner.Visible || _owner.WindowState == FormWindowState.Minimized) return;
        var r = OwnerClientScreen();
        if (r.Width <= 0 || r.Height <= 0) return;

        bool sizeOrDpi = r.Size != _size || _owner.DeviceDpi != _dpi;
        var oldBounds = _bounds;
        var oldLoc = _loc;
        SyncGeometry();
        if (sizeOrDpi || _bounds != oldBounds)
        {
            Rebuild(false);
            return;
        }
        if (_loc != oldLoc) Present();
        if (HoleRect() != _holeRect) Rebuild(OndaMotion.On);
    }

    readonly ThemeGate _themeGate = new();

    void ThemeChanged(object? s, EventArgs e)
    {
        if (_themeGate.Defer(this, Rerender)) return;
        Rerender();
    }

    public void Rerender()
    {
        if (!_hasFrame || _detached || IsDisposed) return;
        Render();
    }

    /// <summary>Balon içeriğini ölçer, hedef çerçevesini hesaplar ve gerekirse oraya kaydırır.</summary>
    void Rebuild(bool animate)
    {
        if (_step == null) return;
        _metrics = Measure();
        var to = ComputeFrame();
        if (!_hasFrame || !animate)
        {
            _from = _to = _cur = to;
            _move.Snap(1);
        }
        else
        {
            _from = _cur;
            _to = to;
            if (_to.HasHole && !_from.HasHole) _from.Hole = ZeroAt(_to.Hole);
            else if (_from.HasHole && !_to.HasHole) _to.Hole = ZeroAt(_from.Hole);
            _move.Snap(0);
            _move.To(1f, MoveMs, OndaMotion.EaseOut);
            StartTimer();
        }
        _hasFrame = true;
        if (IsHandleCreated && Visible) Render();
    }

    static RectangleF ZeroAt(RectangleF r) => new(r.X + r.Width / 2f, r.Y + r.Height / 2f, 0, 0);

    Rectangle HoleRect()
    {
        var t = _step?.Target;
        if (t == null || t.IsDisposed || !t.IsHandleCreated || !t.Visible || t.Width <= 0 || t.Height <= 0) return Rectangle.Empty;
        var sr = t.RectangleToScreen(t.ClientRectangle);
        sr.Offset(-_loc.X, -_loc.Y);
        var spot = TourLayout.Spot(sr, S(_step!.Padding), _bounds);
        return spot.Width < 4 || spot.Height < 4 ? Rectangle.Empty : spot;
    }

    Frame ComputeFrame()
    {
        var m = _metrics!;
        _holeRect = HoleRect();
        bool has = !_holeRect.IsEmpty;
        var place = TourLayout.Place(m.Size, _holeRect, _bounds, _step!.Placement, S(12), m.ArrowH, S(12), m.Radius + m.ArrowHalf + S(2));
        return new Frame
        {
            Bubble = place.Bubble,
            Side = place.Side,
            Arrow = place.ArrowPos,
            HasHole = has,
            Hole = has ? _holeRect : new RectangleF(_bounds.X + _bounds.Width / 2f, _bounds.Y + _bounds.Height / 2f, 0, 0),
        };
    }

    // ---------------- İçerik ölçümü ----------------

    Metrics Measure()
    {
        var step = _step!;
        var strings = OndaStrings.Current;
        var m = new Metrics { Pad = S(18), Radius = S(12), ArrowH = S(8), ArrowHalf = S(9), DotD = S(6), DotGap = S(6), Pill = S(18) };
        bool last = _index >= _count - 1;
        int W = Math.Min(S(360), _bounds.Width - S(24));
        W = Math.Max(W, Math.Min(S(240), _bounds.Width));
        int cw = W - m.Pad * 2;

        using var bmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
        bmp.SetResolution(_dpi, _dpi);
        using var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();   // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala

        int Wid(string s, Font f) => (int)Math.Ceiling(g.MeasureString(s, f, PointF.Empty, fmt).Width) + 1;
        int Hei(string s, Font f, int w) => (int)Math.Ceiling(g.MeasureString(s, f, w, fmt).Height);

        // başlık satırı: [simge] başlık ........ Turu atla
        m.HasIcon = step.Icon.Length > 0;
        int iconD = S(36), iconGap = S(12);
        m.HasSkip = _tour.AllowSkip && !last;
        string skip = _tour.SkipLabel;
        int skipW = m.HasSkip ? Wid(skip, OndaTheme.FontSmall) : 0;
        int titleW = cw - (m.HasIcon ? iconD + iconGap : 0) - (m.HasSkip ? skipW + S(12) : 0);
        titleW = Math.Max(titleW, S(80));
        bool hasTitle = step.Title.Length > 0;
        int titleH = hasTitle ? Hei(step.Title, OndaTheme.FontTitle, titleW) : 0;
        int line1 = (int)Math.Ceiling(OndaTheme.FontTitle.GetHeight(g));
        int headH = Math.Max(m.HasIcon ? iconD : 0, titleH);
        int y = m.Pad;
        if (m.HasIcon) m.Icon = new Rectangle(m.Pad, y, iconD, iconD);
        if (hasTitle)
            m.Title = new Rectangle(m.Pad + (m.HasIcon ? iconD + iconGap : 0), y + (headH - titleH) / 2, titleW, titleH);
        if (m.HasSkip)
        {
            int sh = (int)Math.Ceiling(OndaTheme.FontSmall.GetHeight(g));
            m.Skip = new Rectangle(m.Pad + cw - skipW, y + Math.Max(0, (Math.Min(line1, headH) - sh) / 2), skipW, sh);
        }
        y += headH;

        m.HasText = step.Text.Length > 0;
        if (m.HasText)
        {
            y += hasTitle || m.HasIcon ? S(8) : 0;
            int th = Hei(step.Text, OndaTheme.Font, cw);
            m.Text = new Rectangle(m.Pad, y, cw, th);
            y += th;
        }

        // alt satır: ilerleme solda, düğmeler sağda
        y += (hasTitle || m.HasText) ? S(18) : 0;
        int btnH = S(32), gap = S(8);
        int nextW = Math.Max(S(80), Wid(last ? _tour.FinishLabel : _tour.NextLabel, OndaTheme.FontSemibold) + S(36));
        m.HasBack = _index > 0;
        int backW = m.HasBack ? Math.Max(S(72), Wid(_tour.BackLabel, OndaTheme.FontSemibold) + S(32)) : 0;
        int right = m.Pad + cw;
        m.Next = new Rectangle(right - nextW, y, nextW, btnH);
        if (m.HasBack) m.Back = new Rectangle(m.Next.X - gap - backW, y, backW, btnH);
        int btnsLeft = m.HasBack ? m.Back.X : m.Next.X;

        if (_tour.ShowProgress && _count > 1)
        {
            m.CountText = string.Format(CultureInfo.CurrentCulture, strings.TourStepFormat, _index + 1, _count);
            int countW = Wid(m.CountText, OndaTheme.FontSmall);
            int dotsW = _count <= 10 ? (_count - 1) * (m.DotD + m.DotGap) + m.Pill : 0;
            int avail = btnsLeft - S(12) - m.Pad;
            int sh = (int)Math.Ceiling(OndaTheme.FontSmall.GetHeight(g));
            if (dotsW > 0 && dotsW + S(10) + countW <= avail)
            {
                m.HasDots = true;
                m.Dots = new Rectangle(m.Pad, y + (btnH - m.DotD) / 2, dotsW, m.DotD);
                m.HasCount = true;
                m.Count = new Rectangle(m.Pad + dotsW + S(10), y + (btnH - sh) / 2, countW, sh);
            }
            else if (countW <= avail)
            {
                m.HasCount = true;
                m.Count = new Rectangle(m.Pad, y + (btnH - sh) / 2, countW, sh);
            }
        }

        y += btnH + m.Pad;
        m.Size = new Size(W, y);
        return m;
    }

    // ---------------- Animasyon ----------------

    void StartTimer()
    {
        _sw.Restart();
        _last = 0;
        _timer.Start();
    }

    void Tick()
    {
        int now = (int)_sw.ElapsedMilliseconds;
        int dt = Math.Max(1, now - _last);
        _last = now;
        bool moving = !_move.Done, fading = !_fade.Done;
        if (moving) _move.Advance(dt);
        if (fading) _fade.Advance(dt);
        if (moving) Render();
        else if (fading) Present();
        if (_move.Done && _fade.Done)
        {
            _timer.Stop();
            if (_closing) CloseNow();
        }
    }

    static Frame Lerp(Frame a, Frame b, float t)
    {
        static RectangleF L(RectangleF x, RectangleF y, float k)
            => new(OndaMotion.Lerp(x.X, y.X, k), OndaMotion.Lerp(x.Y, y.Y, k), OndaMotion.Lerp(x.Width, y.Width, k), OndaMotion.Lerp(x.Height, y.Height, k));
        return new Frame
        {
            Hole = L(a.Hole, b.Hole, t),
            Bubble = L(a.Bubble, b.Bubble, t),
            Arrow = OndaMotion.Lerp(a.Arrow, b.Arrow, t),
            Side = b.Side,
            HasHole = t >= 1f ? b.HasHole : a.HasHole || b.HasHole,
        };
    }

    float ContentAlpha() => _move.Done ? 1f : OndaMotion.EaseOut(MathX.Clamp((_move.Progress - 0.25f) / 0.75f, 0f, 1f));

    float ArrowAlpha() => _move.Done || _from.Side == _to.Side ? 1f : MathX.Clamp(_move.Progress, 0f, 1f);

    // ---------------- Çizim ----------------

    byte Alpha() => (byte)MathX.Clamp((int)Math.Round(255 * _fade.Value), 0, 255);

    void Present()
    {
        if (IsHandleCreated && _surf.Ready) _surf.Present(Handle, _loc, Alpha());
    }

    void Render()
    {
        if (!IsHandleCreated || _step == null || _metrics == null || _size.Width <= 0 || _size.Height <= 0) return;
        _surf.Ensure(_size.Width, _size.Height, _dpi);
        if (!_surf.Ready) return;
        _cur = Lerp(_from, _to, _move.Value);
        using (var g = _surf.Begin())
        {
            g.Clear(Color.Transparent);
            g.Smooth();
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            DrawScrim(g);
            DrawBalloon(g);
        }
        Present();
    }

    bool HoleVisible => _cur.Hole.Width >= 2f && _cur.Hole.Height >= 2f;

    float HoleRadius(RectangleF h) => Math.Max(0f, Math.Min(S(OndaTheme.Radius + 4), Math.Min(h.Width, h.Height) / 2f));

    void DrawScrim(Graphics g)
    {
        int W = _size.Width, H = _size.Height;
        int a = Math.Max(1, (int)Math.Round(255 * _tour.DimOpacity));
        using var brush = new SolidBrush(Color.FromArgb(a, 0, 0, 0));
        if (!HoleVisible)
        {
            var old0 = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            g.FillRectangle(brush, 0, 0, W, H);
            g.SmoothingMode = old0;
            return;
        }

        var h = _cur.Hole;
        int x0 = Math.Max(0, (int)Math.Floor(h.Left) - 2), y0 = Math.Max(0, (int)Math.Floor(h.Top) - 2);
        int x1 = Math.Min(W, (int)Math.Ceiling(h.Right) + 2), y1 = Math.Min(H, (int)Math.Ceiling(h.Bottom) + 2);

        // delikten uzak bantlar kenar yumuşatmasız (tam piksel), köşeler yumuşatmalı
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        if (y0 > 0) g.FillRectangle(brush, 0, 0, W, y0);
        if (y1 < H) g.FillRectangle(brush, 0, y1, W, H - y1);
        if (x0 > 0) g.FillRectangle(brush, 0, y0, x0, y1 - y0);
        if (x1 < W) g.FillRectangle(brush, x1, y0, W - x1, y1 - y0);
        g.SmoothingMode = old;

        float r = HoleRadius(h);
        using (var path = new GraphicsPath(FillMode.Alternate))
        {
            path.AddRectangle(new Rectangle(x0, y0, x1 - x0, y1 - y0));
            using var hp = Gfx.Round(h, r);
            path.AddPath(hp, false);
            g.FillPath(brush, path);
        }

        // delik tıklamayı yutsun diye neredeyse görünmez bir katman (alfa 0 olsa fare altındaki pencereye geçerdi)
        if (!_tour.AllowTargetInteraction)
        {
            using var hp = Gfx.Round(h, r);
            using var b = new SolidBrush(Color.FromArgb(1, 0, 0, 0));
            g.FillPath(b, hp);
        }

        // vurgu halkası
        var accent = OndaTheme.Colors.Primary;
        float rw = Math.Max(1f, S(2));
        float glow = S(5);
        Gfx.DrawRound(g, ColorX.Alpha(accent, 46), RectangleF.Inflate(h, glow, glow), r + glow, glow);
        Gfx.DrawRound(g, ColorX.Alpha(accent, 235), RectangleF.Inflate(h, rw, rw), r + rw, rw);
    }

    Color Fa(Color c, float k = 1f) => ColorX.Alpha(c, (int)(c.A * MathX.Clamp(k, 0f, 1f)));

    /// <summary>Okun yerel (yukarı bakan, tabanı y=0) çokgenini verilen payla daraltıp ekrana yerleştirir.</summary>
    PointF[] ArrowPoly(RectangleF b, OndaTourPlacement side, float pos, float inset)
    {
        var m = _metrics!;
        float ah = m.ArrowH, hw = m.ArrowHalf;
        float apexY = -ah + inset * (float)Math.Sqrt(hw * hw + ah * ah) / hw;
        float baseY = inset + 1f;
        float halfAtBase = (baseY - apexY) * hw / ah;
        var local = new[] { new PointF(-halfAtBase, baseY), new PointF(0, apexY), new PointF(halfAtBase, baseY) };

        PointF anchor;
        int angle;
        switch (side)
        {
            case OndaTourPlacement.Bottom: anchor = new PointF(b.X + pos, b.Y); angle = 0; break;
            case OndaTourPlacement.Top: anchor = new PointF(b.X + pos, b.Bottom); angle = 180; break;
            case OndaTourPlacement.Right: anchor = new PointF(b.X, b.Y + pos); angle = 270; break;
            default: anchor = new PointF(b.Right, b.Y + pos); angle = 90; break;
        }
        var res = new PointF[3];
        for (int i = 0; i < 3; i++)
        {
            float x = local[i].X, y = local[i].Y, rx, ry;
            switch (angle)
            {
                case 90: rx = -y; ry = x; break;
                case 180: rx = -x; ry = -y; break;
                case 270: rx = y; ry = -x; break;
                default: rx = x; ry = y; break;
            }
            res[i] = new PointF(anchor.X + rx, anchor.Y + ry);
        }
        return res;
    }

    void DrawBalloon(Graphics g)
    {
        var m = _metrics!;
        var c = OndaTheme.Colors;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var b = _cur.Bubble;
        if (b.Width < 4 || b.Height < 4) return;
        var side = _cur.Side;
        bool arrow = side != OndaTourPlacement.Auto;
        float aa = ArrowAlpha();
        float ca = ContentAlpha();
        float radius = m.Radius;

        // gölge
        int shadow = S(16);
        int layers = 8;
        for (int i = layers; i >= 1; i--)
        {
            float e = i * shadow / (float)layers;
            var sr = new RectangleF(b.X - e, b.Y - e + S(4), b.Width + e * 2, b.Height + e * 2);
            Gfx.FillRound(g, Color.FromArgb(dark ? 14 : 8, 0, 0, 0), sr, radius + e);
        }

        // kenarlık (dış şekil) ve yüzey (1 px içeri)
        float bw = Math.Max(1f, S(1));
        using (var outer = Gfx.Round(b, radius))
        using (var bb = new SolidBrush(c.BorderStrong))
        {
            g.FillPath(bb, outer);
            if (arrow) { using var ab = new SolidBrush(Fa(c.BorderStrong, aa)); g.FillPolygon(ab, ArrowPoly(b, side, _cur.Arrow, 0f)); }
        }
        var innerRect = RectangleF.Inflate(b, -bw, -bw);
        using (var inner = Gfx.Round(innerRect, Math.Max(0f, radius - bw)))
        using (var sb = new SolidBrush(c.Surface))
        {
            g.FillPath(sb, inner);
            if (arrow) { using var ab = new SolidBrush(Fa(c.Surface, aa)); g.FillPolygon(ab, ArrowPoly(b, side, _cur.Arrow, bw)); }
        }

        if (ca <= 0.01f) return;
        var o = new Point((int)Math.Round(b.X), (int)Math.Round(b.Y));
        RectangleF R(Rectangle r) => new(o.X + r.X, o.Y + r.Y, r.Width, r.Height);

        using var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();   // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala
        using var center = (StringFormat)StringFormat.GenericTypographic.Clone();   // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala
        center.Alignment = StringAlignment.Center;
        center.LineAlignment = StringAlignment.Center;
        center.FormatFlags |= StringFormatFlags.NoWrap;

        // simge
        if (m.HasIcon)
        {
            var ir = R(m.Icon);
            using (var ib = new SolidBrush(Fa(ColorX.Alpha(c.Primary, dark ? 44 : 28), ca))) g.FillEllipse(ib, ir);
            using var gb = new SolidBrush(Fa(c.Primary, ca));
            g.DrawString(_step!.Icon, OndaTheme.IconFont, gb, ir, center);
        }

        // başlık + metin
        if (_step!.Title.Length > 0)
        {
            using var tb = new SolidBrush(Fa(c.Text, ca));
            var tr = R(m.Title);
            g.DrawString(_step.Title, OndaTheme.FontTitle, tb, new RectangleF(tr.X, tr.Y, tr.Width, tr.Height + S(6)), fmt);
        }
        if (m.HasText)
        {
            using var xb = new SolidBrush(Fa(ColorX.Blend(c.Text, c.TextMuted, 0.4f), ca));
            var xr = R(m.Text);
            g.DrawString(_step.Text, OndaTheme.Font, xb, new RectangleF(xr.X, xr.Y, xr.Width, xr.Height + S(8)), fmt);
        }

        // "Turu atla"
        if (m.HasSkip)
        {
            bool hov = _hover == Hit.Skip;
            using var kb = new SolidBrush(Fa(hov ? c.Text : c.TextMuted, ca));
            g.DrawString(_tour.SkipLabel, hov ? _underline : OndaTheme.FontSmall, kb, R(m.Skip), fmt);
        }

        // ilerleme: noktalar + "2 / 5"
        if (m.HasDots)
        {
            float x = o.X + m.Dots.X, y = o.Y + m.Dots.Y;
            var off = ColorX.Alpha(c.BorderStrong, dark ? 200 : 255);
            for (int i = 0; i < _count; i++)
            {
                bool cur = i == _index;
                float w = cur ? m.Pill : m.DotD;
                using var db = new SolidBrush(Fa(cur ? c.Primary : off, ca));
                if (cur) { using var pp = Gfx.Round(new RectangleF(x, y, w, m.DotD), m.DotD / 2f); g.FillPath(db, pp); }
                else g.FillEllipse(db, x, y, w, m.DotD);
                x += w + m.DotGap;
            }
        }
        if (m.HasCount)
        {
            using var nb = new SolidBrush(Fa(c.TextMuted, ca));
            g.DrawString(m.CountText, OndaTheme.FontSmall, nb, R(m.Count), fmt);
        }

        // düğmeler
        bool last = _index >= _count - 1;
        if (m.HasBack) DrawButton(g, R(m.Back), _tour.BackLabel, primary: false, Hit.Back, ca, center);
        DrawButton(g, R(m.Next), last ? _tour.FinishLabel : _tour.NextLabel, primary: true, Hit.Next, ca, center);
    }

    void DrawButton(Graphics g, RectangleF r, string text, bool primary, Hit id, float ca, StringFormat center)
    {
        var c = OndaTheme.Colors;
        bool hov = _hover == id, press = _down == id && hov;
        float rad = S(OndaTheme.Radius);
        Color fill, fg;
        if (primary)
        {
            fill = press ? ColorX.Shade(c.Primary, -0.12f) : hov ? ColorX.Shade(c.Primary, 0.1f) : c.Primary;
            fg = c.OnPrimary;
        }
        else
        {
            fill = press ? ColorX.Blend(c.Surface, c.Text, 0.12f) : hov ? ColorX.Blend(c.Surface, c.Text, 0.06f) : c.Surface;
            fg = c.Text;
        }
        Gfx.FillRound(g, Fa(fill, ca), r, rad);
        if (!primary) Gfx.DrawRound(g, Fa(c.BorderStrong, ca), r, rad, 1f);
        using var tb = new SolidBrush(Fa(fg, ca));
        g.DrawString(text, OndaTheme.FontSemibold, tb, r, center);
    }

    // ---------------- Fare ----------------

    Point BubbleOrigin() => new((int)Math.Round(_cur.Bubble.X), (int)Math.Round(_cur.Bubble.Y));

    Hit HitTest(Point p)
    {
        if (!_hasFrame || _metrics == null) return Hit.None;
        var m = _metrics;
        var o = BubbleOrigin();
        Rectangle A(Rectangle r) => new(o.X + r.X, o.Y + r.Y, r.Width, r.Height);
        if (ContentAlpha() > 0.5f && !_closing)
        {
            if (A(m.Next).Contains(p)) return Hit.Next;
            if (m.HasBack && A(m.Back).Contains(p)) return Hit.Back;
            if (m.HasSkip && Rectangle.Inflate(A(m.Skip), S(4), S(4)).Contains(p)) return Hit.Skip;
        }
        if (Rectangle.Inflate(Rectangle.Round(_cur.Bubble), S(8), S(8)).Contains(p)) return Hit.Balloon;
        if (HoleVisible && _cur.Hole.Contains(p)) return Hit.Hole;
        return Hit.None;
    }

    void SetHover(Hit h)
    {
        Cursor = h is Hit.Back or Hit.Next or Hit.Skip ? Cursors.Hand : Cursors.Default;
        if (h == _hover) return;
        _hover = h;
        if (_move.Done) Render();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_closing) SetHover(HitTest(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(Hit.None);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _closing) return;
        _down = HitTest(e.Location);
        if (_down is Hit.Back or Hit.Next or Hit.Skip && _move.Done) Render();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _closing) return;
        var up = HitTest(e.Location);
        var down = _down;
        _down = Hit.None;
        if (down != up) { if (_move.Done) Render(); return; }
        switch (up)
        {
            case Hit.Next: _tour.OnBalloonNext(); break;
            case Hit.Back: _tour.OnBalloonBack(); break;
            case Hit.Skip: _tour.OnBalloonSkip(); break;
            case Hit.None: if (_tour.CloseOnOverlayClick) _tour.Stop(); break;
        }
        if (!_closing && IsHandleCreated && _move.Done) Render();
    }

    // ---------------- Klavye (odak sahipte kalır, ileti süzgeciyle yakalanır) ----------------

    public bool PreFilterMessage(ref Message m)
    {
        if ((m.Msg != WM_KEYDOWN && m.Msg != WM_SYSKEYDOWN) || _closing || _detached || !_hasFrame) return false;
        if (_owner.IsDisposed || !_owner.ContainsFocus) return false;
        if ((Control.ModifierKeys & (Keys.Control | Keys.Alt)) != 0) return false;
        var key = (Keys)(m.WParam.ToInt64() & 0xFFFF);
        switch (key)
        {
            case Keys.Escape:
                _tour.Stop();
                return true;
            case Keys.Right:
            case Keys.Return:
                if (TypingInField()) return false;
                _tour.OnBalloonNext();
                return true;
            case Keys.Left:
                if (TypingInField()) return false;
                _tour.OnBalloonBack();
                return true;
        }
        return false;
    }

    /// <summary>Hedefle etkileşime izin verilirken kullanıcı bir yazı alanındaysa ok/Enter tuşları ona kalır.</summary>
    bool TypingInField()
    {
        if (!_tour.AllowTargetInteraction) return false;
        Control? c = _owner.ActiveControl;
        while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl;
        return c is TextBoxBase || c is ComboBox;
    }

    // ---------------- Kapanış ----------------

    void Detach()
    {
        if (_detached) return;
        _detached = true;
        _poll.Stop();
        Application.RemoveMessageFilter(this);
        OndaTheme.Changed -= ThemeChanged;
        _owner.Resize -= OwnerChanged;
        _owner.LocationChanged -= OwnerChanged;
    }

    /// <summary>Katmanı karartmayı söndürerek kapatır.</summary>
    public void FadeOutAndClose()
    {
        if (_closing || IsDisposed) return;
        Detach();
        _closing = true;
        if (!OndaMotion.On || !Visible || !IsHandleCreated) { CloseNow(); return; }
        _fade.To(0f, FadeOutMs, OndaMotion.EaseIn);
        StartTimer();
    }

    /// <summary>Katmanı beklemeden kaldırır (sahip kapandı ya da bileşen atıldı).</summary>
    public void Abort()
    {
        _closing = true;
        Detach();
        CloseNow();
    }

    void CloseNow()
    {
        _timer.Stop();
        if (IsDisposed) return;
        try { Close(); }
        catch (InvalidOperationException) { } // pencere zaten kapanıyor
        if (!IsDisposed) Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Detach();
            _timer.Dispose();
            _poll.Dispose();
            _underline.Dispose();
            _surf.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------------- Piksel başına saydam yüzey ----------------

    /// <summary>
    /// GDI DIB bölümü: <see cref="Bitmap"/> aynı belleği sarar, böylece çizim doğrudan pencerenin yüzeyine yapılır ve
    /// her karede kopyalama gerekmez. <see cref="Present"/> UpdateLayeredWindow ile ekrana verir.
    /// </summary>
    sealed class Surface : IDisposable
    {
        IntPtr _memDc, _dib, _orig;
        Bitmap? _bmp;
        int _w, _h, _dpi;

        public bool Ready => _bmp != null;

        public void Ensure(int w, int h, int dpi)
        {
            if (_bmp != null && w == _w && h == _h && dpi == _dpi) return;
            Free();
            if (w <= 0 || h <= 0) return;
            if (_memDc == IntPtr.Zero) _memDc = CreateCompatibleDC(IntPtr.Zero);
            var bi = new BITMAPINFOHEADER
            {
                biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER)),
                biWidth = w,
                biHeight = -h, // yukarıdan aşağıya
                biPlanes = 1,
                biBitCount = 32,
            };
            _dib = CreateDIBSection(IntPtr.Zero, ref bi, 0, out var bits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero || bits == IntPtr.Zero) { _dib = IntPtr.Zero; return; }
            _orig = SelectObject(_memDc, _dib);
            _bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            _bmp.SetResolution(dpi, dpi);
            _w = w; _h = h; _dpi = dpi;
        }

        public Graphics Begin() => Graphics.FromImage(_bmp!);

        public void Present(IntPtr hwnd, Point loc, byte alpha)
        {
            if (_bmp == null) return;
            var size = new Size(_w, _h);
            var src = Point.Empty;
            var dst = loc;
            var blend = new BLEND { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };
            UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dst, ref size, _memDc, ref src, 0, ref blend, 2);
        }

        void Free()
        {
            _bmp?.Dispose();
            _bmp = null;
            if (_dib != IntPtr.Zero)
            {
                if (_memDc != IntPtr.Zero) SelectObject(_memDc, _orig);
                DeleteObject(_dib);
                _dib = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            Free();
            if (_memDc != IntPtr.Zero) { DeleteDC(_memDc); _memDc = IntPtr.Zero; }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BLEND { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, int crKey, ref BLEND pblend, int dwFlags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr ho);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);
    }
}
