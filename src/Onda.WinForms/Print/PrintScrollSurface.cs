namespace Onda;

/// <summary>
/// Önizleme yüzeylerinin ortak tabanı: yumuşak dikey kaydırma (tekerlek, sürüklenen ince kaydırma çubuğu), klavye ve erişilebilirlik.
/// </summary>
internal abstract class PrintScrollSurface : OndaControl, IOndaAccessible
{
    /// <summary>Şu anki ve hedef dikey kaydırma (piksel).</summary>
    protected float ScrollY, TargetY;
    bool _dragBar;
    float _dragOffset;

    protected PrintScrollSurface() { TabStop = true; }

    /// <summary>İçeriğin toplam yüksekliği (piksel).</summary>
    protected abstract float ContentHeight { get; }

    /// <summary>Erişilebilirlik adı.</summary>
    protected abstract string SurfaceName { get; }

    /// <summary>Kaydırılabilecek en büyük konum.</summary>
    protected float MaxScroll => Math.Max(0f, ContentHeight - Height);

    /// <summary>Tekerlek adımı (piksel).</summary>
    protected virtual float WheelStep => Dpi(90);

    /// <summary>Kullanıcı kaydırınca (tekerlek, çubuk, sürükleme, klavye) çağrılır; programla gezinme bayraklarını sıfırlar.</summary>
    protected virtual void OnUserScroll() { }

    /// <summary>Kaydırma konumu değiştiğinde (her karede) çağrılır.</summary>
    protected virtual void OnScrolled() { }

    /// <summary>Hedefe gider; hareket açıksa yumuşakça.</summary>
    protected void SetScroll(float y, bool smooth)
    {
        TargetY = MathX.Clamp(y, 0f, MaxScroll);
        if (!smooth || !OndaMotion.On || !IsHandleCreated || !Visible)
        {
            ScrollY = TargetY;
            OnScrolled();
        }
        else Animate();
        Invalidate();
    }

    /// <summary>İçerik ya da boyut değişince konumu geçerli aralığa çeker.</summary>
    protected void ClampScroll()
    {
        float max = MaxScroll;
        TargetY = MathX.Clamp(TargetY, 0f, max);
        ScrollY = MathX.Clamp(ScrollY, 0f, max);
    }

    protected override bool OnAnimate()
    {
        float d = TargetY - ScrollY;
        if (Math.Abs(d) < 0.5f) { ScrollY = TargetY; OnScrolled(); return false; }
        ScrollY += d * 0.3f;
        OnScrolled();
        return true;
    }

    // ---------------- Kaydırma çubuğu ----------------

    int BarW => Dpi(12);

    /// <summary>İnce dikey çubuğun sürüklenen parçası; kaydırma gerekmiyorsa boş.</summary>
    protected Rectangle ThumbRect()
    {
        float max = MaxScroll;
        if (max <= 0f) return Rectangle.Empty;
        int track = Height - Dpi(8);
        int th = Math.Max(Dpi(30), (int)(track * (Height / ContentHeight)));
        int ty = Dpi(4) + (int)((track - th) * (ScrollY / max));
        return new Rectangle(Width - BarW + Dpi(3), ty, Dpi(5), th);
    }

    /// <summary>Çubuğu çizer (üst katmanda, içerikten sonra çağrılır).</summary>
    protected void PaintScrollbar(Graphics g)
    {
        var t = ThumbRect();
        if (t.IsEmpty) return;
        bool moving = Math.Abs(TargetY - ScrollY) >= 0.5f;
        int alpha = _dragBar ? 170 : moving ? 120 : 50 + (int)(90 * HoverT);
        Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, alpha), t, t.Width / 2f);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || e.X < Width - BarW) return;
        var t = ThumbRect();
        if (t.IsEmpty) return;
        OnUserScroll();
        if (e.Y >= t.Y && e.Y <= t.Bottom) { _dragBar = true; _dragOffset = e.Y - t.Y; Capture = true; }
        else SetScroll(TargetY + (e.Y < t.Y ? -Height : Height) * 0.9f, true); // çubuk yoluna tıklama: bir ekran
    }

    /// <summary>Çubuk sürüklenirken true döner (alt sınıf sürüklemeyi kaydırmaya çevirmesin).</summary>
    protected bool DraggingBar => _dragBar;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragBar) return;
        int track = Height - Dpi(8);
        var t = ThumbRect();
        float room = Math.Max(1f, track - t.Height);
        float frac = (e.Y - _dragOffset - Dpi(4)) / room;
        SetScroll(frac * MaxScroll, false);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragBar) { _dragBar = false; Capture = false; Invalidate(); }
        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (HandleWheel(e)) return;
        OnUserScroll();
        SetScroll(TargetY - e.Delta / 120f * WheelStep, true);
    }

    /// <summary>Alt sınıf tekerleği (ör. Ctrl + tekerlek yakınlaştırma) işlediyse true döner.</summary>
    protected virtual bool HandleWheel(MouseEventArgs e) => false;

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        ClampScroll();
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Client;
    string IOndaAccessible.A11yName => AccessibleName ?? SurfaceName;
}
