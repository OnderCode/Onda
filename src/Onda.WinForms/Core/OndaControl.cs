using System.ComponentModel;

namespace Onda;

/// <summary>
/// Tüm Onda kontrollerinin tabanı: çift tamponlu çizim, saydam arka plan,
/// yumuşak hover animasyonu ve tema değişikliğini otomatik dinleme.
/// </summary>
[ToolboxItem(false)]
[Designer(typeof(Onda.Design.OndaControlDesigner))]
public abstract class OndaControl : Control
{
    float _hoverT;

    protected bool IsHover { get; private set; }
    protected bool IsPressed { get; private set; }
    /// <summary>0..1 arası yumuşak hover değeri (renk geçişleri için).</summary>
    protected float HoverT => _hoverT;
    protected static OndaPalette C => OndaTheme.Colors;

    protected OndaControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        base.Font = OndaTheme.Font;
        OndaTheme.Changed += HandleThemeChanged;
    }

    readonly ThemeGate _themeGate = new();

    void HandleThemeChanged(object? sender, EventArgs e)
    {
        // olay statik: temayı değiştiren iş parçacığından gelebilir, kontrolün kendi iş parçacığına taşınır
        if (_themeGate.Defer(this, ApplyThemeChange)) return;
        ApplyThemeChange();
    }

    void ApplyThemeChange()
    {
        if (IsDisposed) return;
        OnThemeChanged();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_themeGate.TakeDirty()) ApplyThemeChange(); // tutamak yokken kaçan tema değişikliği
    }

    /// <summary>Tema değiştiğinde çağrılır.</summary>
    protected virtual void OnThemeChanged() { }

    // ---------------- Sağdan sola ----------------

    /// <summary>Kontrol sağdan sola çalışıyor mu (<see cref="Control.RightToLeft"/> Yes; ebeveynden miras gelir).</summary>
    protected bool IsRtl => RightToLeft == RightToLeft.Yes;

    /// <summary>Dikdörtgeni kontrolün istemci alanında yatay olarak yansıtır (sağdan sola yerleşim için).</summary>
    protected Rectangle Mirror(Rectangle r) => Gfx.Mirror(r, ClientRectangle.Width);

    /// <summary>Bir piksel sütununu istemci alanında yansıtır (0 ile Width-1 yer değiştirir).</summary>
    protected int MirrorX(int x) => ClientRectangle.Width - 1 - x;

    /// <summary>Sol kenarı <paramref name="x"/>, genişliği <paramref name="width"/> olan bir parçanın yansıyan sol kenarı.</summary>
    protected int MirrorX(int x, int width) => Gfx.MirrorX(x, width, ClientRectangle.Width);

    /// <summary>Sağdan sola kipinde yansıtılmış, değilse aynı dikdörtgen: yerleşim hesaplarının son adımı.</summary>
    private protected Rectangle RtlRect(Rectangle r) => IsRtl ? Mirror(r) : r;

    /// <summary>Kesirli dikdörtgen için <see cref="RtlRect(Rectangle)"/>.</summary>
    private protected RectangleF RtlRect(RectangleF r) => IsRtl ? new RectangleF(ClientRectangle.Width - r.Right, r.Y, r.Width, r.Height) : r;

    /// <summary>Kontrol yerleşimini yansıtıyorsa true: çizimde metin hizası da çevrilir. Yansıtmayanlarda yalnız okuma yönü değişir.</summary>
    private protected virtual bool SupportsRtl => false;

    /// <summary>
    /// true: kontrol soldan sağa hesaplayıp çizer; sağdan sola kipinde Graphics yatay yansıtılır (şekiller kendiliğinden döner),
    /// metinler <see cref="Gfx.Text(Graphics, string, Font, Rectangle, Color, TextFormatFlags)"/> içinde yansıtılır, fare konumu ise <see cref="LogicalMouse"/> ile çevrilir.
    /// </summary>
    private protected virtual bool MirrorByTransform => false;

    /// <summary>Sağdan sola kipinde fare olayını mantıksal (soldan sağa) koordinata çevirir (<see cref="MirrorByTransform"/> kullananlar için).</summary>
    private protected MouseEventArgs LogicalMouse(MouseEventArgs e)
        => IsRtl ? new MouseEventArgs(e.Button, e.Clicks, ClientRectangle.Width - 1 - e.X, e.Y, e.Delta) : e;

    /// <summary>Sağdan sola kipinde bir noktayı yatay yansıtır (mantıksal ile ekran koordinatı arasında).</summary>
    private protected Point RtlPoint(Point p) => IsRtl ? new Point(ClientRectangle.Width - 1 - p.X, p.Y) : p;

    /// <summary>Paint başında çağrılır: sağdan sola kipinde Graphics'i yatay yansıtır (<see cref="MirrorByTransform"/>).</summary>
    private protected void BeginMirror(Graphics g)
    {
        if (!IsRtl || !MirrorByTransform) return;
        g.TranslateTransform(ClientRectangle.Width, 0);
        g.ScaleTransform(-1, 1);
    }

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        PerformLayout();
        Invalidate();
    }

    const int WM_PAINT = 0x000F, WM_PRINT = 0x0317, WM_PRINTCLIENT = 0x0318;

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        // çizim sırasında Gfx.Text'in hangi kipte yazacağını bildir (başka iş parçacığını etkilemez: ThreadStatic)
        if (m.Msg == WM_PAINT || m.Msg == WM_PRINT || m.Msg == WM_PRINTCLIENT)
        {
            var old = !IsRtl ? Gfx.SetAmbient(RtlMode.Off)
                : SupportsRtl && MirrorByTransform ? Gfx.SetAmbient(RtlMode.Transform, ClientRectangle.Width)
                : Gfx.SetAmbient(SupportsRtl ? RtlMode.Full : RtlMode.Reading);
            try { base.WndProc(ref m); }
            finally { Gfx.SetAmbient(old); }
            return;
        }
        base.WndProc(ref m);
    }

    // ---------------- Tasarımcı ----------------
    // Saydam arka plan ve temanın yazı tipi varsayılandır: Visual Studio bunları InitializeComponent'e yazmasın
    // (yazarsa yazı tipi o değere sabitlenir ve kod gereksiz satırlarla dolar).

    /// <inheritdoc />
    public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

    bool ShouldSerializeBackColor() => base.BackColor != Color.Transparent;

    /// <inheritdoc />
    public override void ResetBackColor() => base.BackColor = Color.Transparent;

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override Font Font { get => base.Font; set => base.Font = value; }

    /// <summary>Bu kontrolün temadan gelen varsayılan yazı tipi.</summary>
    private protected virtual Font DefaultThemeFont => OndaTheme.Font;

    bool ShouldSerializeFont() => !OndaDesign.SameFont(base.Font, DefaultThemeFont);

    /// <inheritdoc />
    public override void ResetFont() => base.Font = DefaultThemeFont;

    // ---------------- Animasyon ----------------

    /// <summary>Animasyonu başlatır; OnAnimate true döndükçe her karede çağrılır.</summary>
    protected void Animate() => Animator.Run(this);

    /// <summary>Kendi animasyonu olan kontroller ezer. Devam edecekse true döner.</summary>
    protected virtual bool OnAnimate() => false;

    internal bool StepAnimation()
    {
        bool more = false;
        float target = IsHover && Enabled ? 1f : 0f;
        if (_hoverT != target)
        {
            _hoverT = Animator.Approach(_hoverT, target, 0.16f);
            more = _hoverT != target;
        }
        if (OnAnimate()) more = true;
        Invalidate();
        return more;
    }

    /// <summary>İç çocuk kontrolü olanlar (TextBox vb.) hover durumunu buradan bildirir.</summary>
    protected void SetHover(bool value)
    {
        if (IsHover == value) return;
        IsHover = value;
        if (!value) IsPressed = false;
        Animate();
    }

    // ---------------- Fare / odak ----------------

    protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            IsPressed = true;
            if (TabStop && CanFocus) Focus();
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { IsPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Animate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    /// <summary>Klavyeyle gelindiğinde gösterilecek odak halkası.</summary>
    protected bool ShowFocusRing => Focused && ShowFocusCues;

    // ---------------- Pencerede arama (OndaFind) ----------------

    FindMark _findMark;

    /// <summary>Pencerede aramanın bu kontroldeki işareti.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal FindMark FindMark
    {
        get => _findMark;
        set { if (_findMark != value) { _findMark = value; Invalidate(); } }
    }

    /// <summary>Aranan metin bu kontroldeyse çevresini işaretler; çizimin sonunda çağrılır.</summary>
    private protected void PaintFindMark(Graphics g) => PaintFindMark(g, new RectangleF(0, 0, Width, Height));

    /// <summary>İşareti kontrolün bir parçasına çizer (giriş kutusunun başlığı dışında kalan yeri gibi).</summary>
    private protected void PaintFindMark(Graphics g, RectangleF r)
    {
        PaintStickyFold(g, r);
        FindPaint.Mark(g, r, _findMark, Dpi((float)OndaTheme.Radius), DpiScale, false);
    }

    /// <summary>Alanda yapışkan not varsa köşesini kıvırır (<see cref="OndaSticky"/>).</summary>
    private protected void PaintStickyFold(Graphics g, RectangleF r)
    {
        if (StickyEngine.HasNotes(this)) StickyPaint.Fold(g, r, Dpi(13f), Dpi((float)OndaTheme.Radius), IsRtl);
    }

    /// <summary>Kontrolün not ve kart için sayılan yeri: giriş kutusunda başlığın altındaki kutu.</summary>
    internal virtual Rectangle MarkArea => ClientRectangle;

    // ---------------- Yüksek DPI ----------------

    /// <summary>Geçerli ölçek (1.0 = 96 DPI, 1.5 = 144 DPI).</summary>
    protected float DpiScale => DeviceDpi / 96f;

    /// <summary>Mantıksal (96 DPI) pikseli bu kontrolün DPI'ına göre ölçekler.</summary>
    protected int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);

    /// <summary>Kesirli mantıksal değeri ölçekler (köşe yarıçapı, çizgi kalınlığı).</summary>
    protected float Dpi(float px) => OndaDpi.ScaleFor(px, DeviceDpi);

    /// <summary>DPI değişince çağrılır: DPI'a bağlı önbellekleri burada sıfırlayın.</summary>
    protected virtual void OnDpiScaleChanged() { }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        OnDpiScaleChanged();
        PerformLayout();
        Invalidate();
    }

    /// <summary>Ekran okuyucuya olay bildirir (child: 0 tabanlı çocuk sırası, -1 = kontrolün kendisi).</summary>
    protected void A11yNotify(AccessibleEvents ev, int child = -1)
    {
        if (IsHandleCreated) AccessibilityNotifyClients(ev, child + 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= HandleThemeChanged;
        base.Dispose(disposing);
    }
}
