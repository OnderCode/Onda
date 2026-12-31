using System.ComponentModel;

namespace Onda;

/// <summary>
/// Başlıklı, yuvarlak köşeli kart. İçine kontrol bırakılabilir (designer destekli).
/// <see cref="Hoverable"/> açıksa üzerine gelince yükselir, gölgesi derinleşir, kenarlığı vurgu rengine kayar;
/// <see cref="Clickable"/> ile tıklanabilir (imleç, basılı hali, klavye) bir kart olur.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaCard))]
[Designer(typeof(Onda.Design.OndaContainerDesigner))]
public class OndaCard : Panel
{
    int HeaderH => OndaDpi.ScaleFor(52, DeviceDpi);

    /// <summary>Başlık şeridinin yeri (kontrol koordinatı).</summary>
    internal Rectangle TitleBar { get { int p = _hoverable ? Dpi(4) : 0; return new Rectangle(p, p, Math.Max(0, Width - p * 2), HeaderH); } }
    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
    float Dpi(float px) => OndaDpi.ScaleFor(px, DeviceDpi);
    string _title = "", _icon = "";

    bool _hoverable, _clickable, _hot, _pressed, _moving;
    int _liftPx, _baseY;
    readonly Tween _hover = new(), _press = new();
    readonly System.Windows.Forms.Timer _clock = new() { Interval = 15 };

    public OndaCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Padding = new Padding(Dpi(16));
        Size = new Size(Dpi(320), Dpi(200));
        OndaTheme.Changed += ThemeChanged;
        _clock.Tick += (_, _) => StepMotion(OndaMotion.FrameMs);
        MouseEnter += (_, _) => Poke();
        ControlAdded += (_, e) => Hook(e.Control!);
    }

    /// <inheritdoc />
    public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

    bool ShouldSerializeBackColor() => base.BackColor != Color.Transparent;   // saydam varsayılan: tasarımcı yazmasın

    /// <inheritdoc />
    public override void ResetBackColor() => base.BackColor = Color.Transparent;

    /// <summary>Kartın başlığı; boşsa başlık şeridi çizilmez.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Title { get => _title; set { _title = value ?? ""; PerformLayout(); Invalidate(); } }

    /// <summary>Başlığın solundaki ikon glifi.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Invalidate(); } }

    /// <summary>Üzerine gelince 2 px yükselir, gölge derinleşir, kenarlık vurgu rengine kayar. Gölge payı için çizim 4 px içeri çekilir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Hoverable
    {
        get => _hoverable;
        set { _hoverable = value; if (!value) { _hot = false; Retarget(); } Invalidate(); }
    }

    /// <summary>Kart tıklanabilir: el imleci, basılı hali, Tab ile odak ve Enter/Boşluk ile <see cref="Control.Click"/>.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Clickable
    {
        get => _clickable;
        set
        {
            _clickable = value;
            Cursor = value ? Cursors.Hand : Cursors.Default;
            TabStop = value;
            AccessibleRole = value ? AccessibleRole.PushButton : AccessibleRole.Default;
            Invalidate();
        }
    }

    /// <summary>İçerik alanının başladığı Y (başlık varsa başlığın altı).</summary>
    [Browsable(false)]
    public int ContentTop => _title.Length > 0 ? HeaderH + Padding.Top : Padding.Top;

    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            if (_title.Length == 0) return r;
            return new Rectangle(r.X, r.Y + HeaderH, r.Width, Math.Max(0, r.Height - HeaderH));
        }
    }

    readonly ThemeGate _themeGate = new();

    void ThemeChanged(object? s, EventArgs e) { if (!_themeGate.Defer(this, ApplyTheme)) ApplyTheme(); }

    void ApplyTheme() { if (!IsDisposed) Invalidate(true); }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_themeGate.TakeDirty()) ApplyTheme();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        PerformLayout();
        Invalidate();
    }

    // ---------------- Hareket ----------------

    /// <summary>0..1 hover değeri.</summary>
    internal float HoverValue => _hover.Value;
    internal float PressValue => _press.Value;
    internal int LiftPx => _liftPx;

    /// <summary>Test/iç kullanım: fare durumunu doğrudan verir.</summary>
    internal void SetHot(bool hot) { _hot = hot; Retarget(); }

    void Hook(Control c)
    {
        c.MouseEnter += (_, _) => Poke();
        c.ControlAdded += (_, e) => Hook(e.Control!);
        foreach (Control k in c.Controls) Hook(k);
    }

    bool CursorInside()
        => IsHandleCreated && Visible && RectangleToScreen(ClientRectangle).Contains(Cursor.Position);

    void Poke()
    {
        if (!_hoverable) return;
        _hot = CursorInside();
        Retarget();
    }

    void Retarget()
    {
        _hover.To(_hoverable && _hot ? 1f : 0f, 180, OndaMotion.EaseOut);
        _press.To(_clickable && _pressed && _hot ? 1f : 0f, 90, OndaMotion.EaseOut);
        ApplyLift();
        Invalidate();
        if (IsHandleCreated && !_clock.Enabled && (!_hover.Done || !_press.Done || (_hoverable && _hot))) _clock.Start();
    }

    /// <summary>Bir animasyon karesi ilerletir (zamanlayıcı bunu çağırır; testler doğrudan çağırabilir).</summary>
    internal void StepMotion(int ms)
    {
        if (IsDisposed) { _clock.Stop(); return; }
        if (_hoverable && IsHandleCreated)
        {
            bool inside = CursorInside();
            if (_hot && !inside) { _hot = false; Retarget(); }
            else if (!_hot && inside && !_pressed && _clock.Enabled) { _hot = true; Retarget(); }
        }
        bool more = _hover.Advance(ms) | _press.Advance(ms);
        ApplyLift();
        Invalidate();
        if (!more && !(_hoverable && _hot)) _clock.Stop();
    }

    void ApplyLift()
    {
        int lift = _hoverable && Dock == DockStyle.None
            ? (int)Math.Round(Dpi(2f) * _hover.Value * (1f - _press.Value)) : 0;
        if (lift == _liftPx) return;
        if (_liftPx == 0) _baseY = Top;
        _liftPx = lift;
        _moving = true;
        try { SetBounds(Left, _baseY - lift, 0, 0, BoundsSpecified.Y); }
        finally { _moving = false; }
    }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        // yerleşim kodu "mantıksal" Y verir; yükselme farkı üstüne biner
        if (!_moving && (specified & BoundsSpecified.Y) != 0) { _baseY = y; y -= _liftPx; }
        base.SetBoundsCore(x, y, width, height, specified);
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!_hoverable && !_clickable) return;
        // çocuk kontrole geçiş de MouseLeave üretir: imleç hâlâ kartın içindeyse hover sürer
        _hot = CursorInside();
        _pressed = false;
        Retarget();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_clickable && e.Button == MouseButtons.Left) { _pressed = true; _hot = true; if (CanFocus) Focus(); Retarget(); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_pressed) { _pressed = false; Retarget(); }
    }

    protected override bool IsInputKey(Keys keyData)
        => (_clickable && ((keyData & Keys.KeyCode) == Keys.Enter || (keyData & Keys.KeyCode) == Keys.Space)) || base.IsInputKey(keyData);

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (_clickable && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)) OnClick(EventArgs.Empty);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); if (_clickable) Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); if (_clickable) Invalidate(); }

    // ---------------- Çizim ----------------

    bool IsRtl => RightToLeft == RightToLeft.Yes;
    Rectangle RtlM(Rectangle r) => IsRtl ? Gfx.Mirror(r, Width) : r;
    RectangleF RtlM(RectangleF r) => IsRtl ? new RectangleF(Width - r.Right, r.Y, r.Width, r.Height) : r;

    const int WM_PAINT = 0x000F, WM_PRINT = 0x0317, WM_PRINTCLIENT = 0x0318;

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        // sağdan sola: başlık yerleşimi yansır, Gfx.Text hizayı kendisi çevirir
        if (m.Msg == WM_PAINT || m.Msg == WM_PRINT || m.Msg == WM_PRINTCLIENT)
        {
            var old = Gfx.SetAmbient(IsRtl ? RtlMode.Full : RtlMode.Off);
            try { base.WndProc(ref m); }
            finally { Gfx.SetAmbient(old); }
            return;
        }
        base.WndProc(ref m);
    }

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = OndaTheme.Colors;
        float rad = Dpi((float)OndaTheme.Radius + 4);
        float h = _hover.Value, pr = _press.Value;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;

        int pad = _hoverable ? Dpi(4) : 0;
        var r = new RectangleF(pad, pad, Width - pad * 2, Height - pad * 2);
        if (pr > 0) r = RectangleF.Inflate(r, -Dpi(1f) * pr, -Dpi(1f) * pr);

        if (_hoverable && !dark)
        {
            // yumuşak gölge: üst üste binen, giderek saydamlaşan katmanlar
            const int layers = 5;
            float depth = h * (1f - pr * 0.6f);
            for (int i = layers; i >= 1; i--)
            {
                float spread = Dpi(0.7f) * i * (1f + depth * 0.6f);
                int a = (int)((3 + 5 * depth) * (layers - i + 1) / (float)layers * 1.6f);
                var sr = new RectangleF(r.X - spread * 0.6f, r.Y - spread * 0.2f + Dpi(1f + 2f * depth), r.Width + spread * 1.2f, r.Height + spread * 0.6f);
                sr.Intersect(new RectangleF(0, 0, Width, Height));
                Gfx.FillRound(g, Color.FromArgb(Math.Max(1, a), 17, 24, 39), sr, rad + spread * 0.5f);
            }
        }

        var fill = dark && _hoverable ? ColorX.Blend(c.Surface, c.Text, 0.05f * h) : c.Surface;
        var border = _hoverable ? ColorX.Blend(c.Border, c.Primary, 0.85f * h) : c.Border;
        Gfx.FillRound(g, fill, r, rad);
        Gfx.DrawRound(g, border, r, rad);
        if (_clickable && Focused && ShowFocusCues)
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), RectangleF.Inflate(r, -Dpi(3f), -Dpi(3f)), Math.Max(1f, rad - Dpi(3f)), Dpi(2f));

        if (_title.Length > 0)
        {
            int w = Width - pad * 2;
            int x = pad + Dpi(16);
            if (_icon.Length > 0)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 30), RtlM(new RectangleF(x, pad + Dpi(12), Dpi(28), Dpi(28))), Dpi(7f));
                Gfx.Text(g, _icon, OndaTheme.IconFont, RtlM(new Rectangle(x, pad + Dpi(12), Dpi(28), Dpi(28))), c.Primary, Gfx.Center);
                x += Dpi(38);
            }
            Gfx.Text(g, _title, OndaTheme.FontTitle, RtlM(new Rectangle(x, pad, Math.Max(0, pad + w - x - Dpi(16)), HeaderH)), c.Text);
            using var p = new Pen(c.Border);
            g.DrawLine(p, pad + 1, pad + HeaderH - 1, pad + w - 2, pad + HeaderH - 1);
        }
        base.OnPaint(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { OndaTheme.Changed -= ThemeChanged; _clock.Dispose(); }
        base.Dispose(disposing);
    }
}
