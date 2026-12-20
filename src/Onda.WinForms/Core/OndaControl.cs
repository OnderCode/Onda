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

    void HandleThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        OnThemeChanged();
        Invalidate();
    }

    /// <summary>Tema değiştiğinde çağrılır.</summary>
    protected virtual void OnThemeChanged() { }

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
