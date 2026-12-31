namespace Onda;

/// <summary>Pencerenin altında beliren şerit: "Sipariş 1042 · Vade [Aç] ✕". Odağı almaz; bir süre sonra kendisi gider, üstüne gelince bekler.</summary>
internal sealed class LinkBar : OndaControl
{
    internal const int LifeMs = 20000;
    const int None = -1, OpenBtn = 0, CloseBtn = 1;

    readonly Form _form;
    readonly string _title, _hint;
    readonly bool _warn;
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    readonly Tween _slide = new();
    readonly ToastTimer _life = new(LifeMs);
    int _last = Environment.TickCount;
    int _hot = None;

    /// <summary>Kullanıcı başka programda: şeridi görmüyor, süresi işlemez.</summary>
    internal Func<bool> Away = () => false;

    public event Action? OpenRequested, CloseRequested;

    public LinkBar(Form form, string title, string hint, bool warn)
    {
        (_form, _title, _hint, _warn) = (form, title, hint, warn);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        CausesValidation = false;
        AccessibleRole = AccessibleRole.Alert;
        AccessibleName = title;
        AccessibleDescription = hint;
        _form.Layout += OnFormLayout;
        _form.VisibleChanged += OnFormGone;
        _slide.Snap(1);
        _slide.To(0, 220);
        _form.Controls.Add(this);
        BringToFront();
        Place();
        _timer.Tick += (_, _) => Tick(MathX.Clamp(unchecked(Environment.TickCount - _last), 1, 60));
        _timer.Start();
        if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
    }

    private protected override bool SupportsRtl => true;

    internal string Title => _title;
    internal string Hint => _hint;

    public void RequestOpen() => OpenRequested?.Invoke();

    internal void Tick(int ms)
    {
        _last = Environment.TickCount;
        if (!_slide.Done) { _slide.Advance(ms); Place(); }
        else if (_timer.Interval != 100) _timer.Interval = 100;
        bool wait = Away() || IsHandleCreated && Visible && RectangleToScreen(ClientRectangle).Contains(Cursor.Position);
        // zamanlayıcı seyrekleşince adım 60 ms ile sınırlı kalmasın
        _life.Advance(_timer.Interval == 100 ? 100 : ms, wait);
        if (_life.Expired) CloseRequested?.Invoke();
    }

    // ---------------- Yer ----------------

    void OnFormLayout(object? sender, LayoutEventArgs e) => Place();
    void OnFormGone(object? sender, EventArgs e) { if (!_form.Visible) CloseRequested?.Invoke(); }

    void Place()
    {
        if (IsDisposed || _form.IsDisposed) return;
        var area = _form is OndaShell { CurrentPage: { Visible: true, Parent: not null } page }
            ? _form.RectangleToClient(page.Parent.RectangleToScreen(page.Bounds)) : Rectangle.Intersect(_form.ClientRectangle, _form.DisplayRectangle);
        if (area.Width <= 0 || area.Height <= 0) return;
        int want = Dpi(56) + Math.Max(Gfx.Measure(_title, OndaTheme.FontSemibold).Width, Gfx.Measure(_hint, OndaTheme.FontSmall).Width) + Dpi(20) + OpenW + Dpi(52);
        int w = Math.Min(Math.Max(want, Dpi(320)), Math.Max(Dpi(160), area.Width - Dpi(24))), h = Dpi(58);
        var r = new Rectangle(area.X + (area.Width - w) / 2, area.Bottom - h - Dpi(16) + (int)(_slide.Value * Dpi(40)), w, h);
        if (Bounds != r) Bounds = r;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        using var path = Gfx.Round(new RectangleF(-0.5f, -0.5f, Width + 1, Height + 1), Dpi(12f));
        var old = Region;
        Region = new Region(path); // altındaki kontroller köşelerde görünsün
        old?.Dispose();
    }

    protected override void OnDpiScaleChanged() => Place();

    int OpenW => Gfx.Measure(OndaStrings.Current.LinkOpen, OndaTheme.FontSemibold).Width + Dpi(36);
    Rectangle ButtonRect(int id) => RtlRect(id == CloseBtn
        ? new Rectangle(Width - Dpi(40), (Height - Dpi(30)) / 2, Dpi(30), Dpi(30))
        : new Rectangle(Width - Dpi(48) - OpenW, (Height - Dpi(34)) / 2, OpenW, Dpi(34)));

    // ---------------- Fare ----------------

    int HitAt(Point p) => ButtonRect(OpenBtn).Contains(p) ? OpenBtn : ButtonRect(CloseBtn).Contains(p) ? CloseBtn : None;

    void SetHot(int h)
    {
        if (h == _hot) return;
        _hot = h;
        Cursor = h == None ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); SetHot(HitAt(e.Location)); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); SetHot(None); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        int hit = HitAt(e.Location);
        if (hit == OpenBtn) RequestOpen();
        else if (hit == CloseBtn) CloseRequested?.Invoke();
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var accent = _warn ? c.Warning : c.Primary;
        var r = new RectangleF(0, 0, Width, Height);
        Gfx.FillRound(g, c.Surface, r, Dpi(12f));
        Gfx.DrawRound(g, accent, r, Dpi(12f), Dpi(1.4f));
        var icon = RtlRect(new Rectangle(Dpi(12), (Height - Dpi(34)) / 2, Dpi(34), Dpi(34)));
        Gfx.FillRound(g, ColorX.Alpha(accent, 36), icon, Dpi(9f));
        Gfx.Text(g, _warn ? "\uE7BA" : "\uE71B", OndaTheme.IconFont, icon, accent, Gfx.Center);
        int x = Dpi(56), w = Width - Dpi(48) - OpenW - Dpi(10) - x;
        Gfx.Text(g, _title, OndaTheme.FontSemibold, RtlRect(new Rectangle(x, Dpi(9), w, Dpi(21))), c.Text);
        Gfx.Text(g, _hint, OndaTheme.FontSmall, RtlRect(new Rectangle(x, Dpi(30), w, Dpi(18))), _warn ? c.Text : c.TextMuted);
        var open = ButtonRect(OpenBtn);
        Gfx.FillRound(g, _hot == OpenBtn ? ColorX.Shade(c.Primary, -0.12f) : c.Primary, open, Dpi(8f));
        Gfx.Text(g, OndaStrings.Current.LinkOpen, OndaTheme.FontSemibold, open, c.OnPrimary, Gfx.Center);
        var close = ButtonRect(CloseBtn);
        if (_hot == CloseBtn) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), close, Dpi(6f));
        Gfx.Text(g, "\uE711", OndaTheme.IconFontSmall, close, c.TextMuted, Gfx.Center);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _form.Layout -= OnFormLayout;
            _form.VisibleChanged -= OnFormGone;
            OpenRequested = null; CloseRequested = null;
        }
        base.Dispose(disposing);
    }
}
