using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Bildirim zili: sağ üstte okunmamış sayısı rozeti ("9+"), yeni bildirim gelince sallanan zil, tıklayınca (ya da Enter/Boşluk/↓ ile)
/// açılan bildirim paneli. <see cref="Center"/> ile bir <see cref="OndaNotificationCenter"/>'a bağlanır.
/// Panel: Tümü/Okunmamış sekmeleri, Bugün/Dün/Bu hafta/Daha önce grupları, satır üstü "okundu"/"kaldır" düğmeleri,
/// ↑/↓ seçim, Enter tıkla, Delete kaldır, Boşluk okundu/okunmadı, Esc kapat.
/// </summary>
[ToolboxItem(true), DefaultEvent("PanelOpened")]
[System.Drawing.ToolboxBitmap(typeof(OndaNotificationBell))]
public class OndaNotificationBell : OndaControl, IOndaAccessible
{
    OndaNotificationCenter? _center;
    NotificationPopup? _popup;
    Size _panelSize = new(380, 480);
    bool _closeOnClick = true;
    int _lastClosedTick;
    bool _lastClosedByDeactivate;
    readonly Tween _pulse = new(1f);
    int _lastUnread;

    /// <summary>Panel açılınca.</summary>
    public event EventHandler? PanelOpened;

    /// <summary>Panel kapanınca.</summary>
    public event EventHandler? PanelClosed;

    /// <summary>Zili oluşturur (40×40).</summary>
    public OndaNotificationBell()
    {
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(Dpi(40), Dpi(40));
    }

    /// <summary>Bağlı bildirim merkezi; rozet ve panel buradan beslenir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaNotificationCenter? Center
    {
        get => _center;
        set
        {
            if (ReferenceEquals(_center, value)) return;
            HidePanel();
            if (_center != null) { _center.Changed -= OnCenterChanged; _center.Added -= OnCenterAdded; }
            _center = value;
            if (_center != null) { _center.Changed += OnCenterChanged; _center.Added += OnCenterAdded; }
            _lastUnread = _center?.UnreadCount ?? 0;
            Invalidate();
            A11yNotify(AccessibleEvents.NameChange);
        }
    }

    /// <summary>Panel boyutu (mantıksal piksel; ekrana sığmazsa küçülür).</summary>
    [Category("Onda"), DefaultValue(typeof(Size), "380, 480")]
    public Size PanelSize
    {
        get => _panelSize;
        set { _panelSize = new Size(Math.Max(280, value.Width), Math.Max(220, value.Height)); }
    }

    /// <summary>true ise bir bildirime tıklayınca panel kapanır (varsayılan). Eylem düğmesi paneli kapatmaz.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool CloseOnItemClick { get => _closeOnClick; set => _closeOnClick = value; }

    /// <summary>Panel açık mı.</summary>
    [Browsable(false)]
    public bool IsOpen => _popup is { IsDisposed: false };

    /// <summary>Zilin üzerindeki rozet metni: 0 → boş, 1..9 → sayı, 10+ → "9+".</summary>
    [Browsable(false)]
    public string BadgeText => OndaNotificationLogic.BadgeText(_center?.UnreadCount ?? 0);

    // ---------------- Merkez olayları ----------------

    void OnCenterChanged(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        int n = _center?.UnreadCount ?? 0;
        if (n != _lastUnread) { _lastUnread = n; A11yNotify(AccessibleEvents.NameChange); }
        Invalidate();
    }

    void OnCenterAdded(object? sender, OndaNotificationEventArgs e)
    {
        if (IsDisposed || e.Notification.IsRead) return;
        if (OndaMotion.On && IsHandleCreated && Visible && !IsOpen)
        {
            _pulse.Snap(0f);
            _pulse.To(1f, 900, OndaMotion.Linear);
            Animate();
        }
    }

    protected override bool OnAnimate() => _pulse.Advance();

    // ---------------- Açma / kapama ----------------

    /// <summary>Paneli açar (zaten açıksa dokunmaz). Merkez bağlı değilse bir şey yapmaz.</summary>
    public void ShowPanel() => Open(false);

    void Open(bool selectFirst)
    {
        if (_center == null || IsOpen || !IsHandleCreated) return;
        var anchor = RectangleToScreen(new Rectangle(0, 0, Width, Height));
        var wa = Screen.FromRectangle(anchor).WorkingArea;
        var want = new Size(Dpi(_panelSize.Width), Dpi(_panelSize.Height));
        var content = new Size(want.Width, want.Height);
        var placed = OndaNotificationLogic.Place(new Size(content.Width + 2, content.Height + 2), anchor, wa, Dpi(6), Dpi(240));
        bool up = placed.Bottom <= anchor.Top;

        var popup = new NotificationPopup(_center, content) { CloseOnItemClick = _closeOnClick };
        _popup = popup;
        popup.FormClosed += (_, _) => OnPopupClosed(popup);
        var owner = FindForm();
        if (owner != null) { owner.Move += OwnerChanged; owner.Resize += OwnerChanged; }
        popup.Present(placed, owner, up, selectFirst);
        Invalidate();
        PanelOpened?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.StateChange);
    }

    void OwnerChanged(object? sender, EventArgs e) => HidePanel();

    void OnPopupClosed(NotificationPopup popup)
    {
        if (!ReferenceEquals(_popup, popup)) return;
        _lastClosedByDeactivate = popup.ClosedByDeactivate;
        _lastClosedTick = Environment.TickCount;
        _popup = null;
        var owner = FindForm();
        if (owner != null) { owner.Move -= OwnerChanged; owner.Resize -= OwnerChanged; }
        popup.Dispose();
        if (!IsDisposed)
        {
            Invalidate();
            if (!_lastClosedByDeactivate && CanFocus) Focus();
        }
        PanelClosed?.Invoke(this, EventArgs.Empty);
        if (!IsDisposed) A11yNotify(AccessibleEvents.StateChange);
    }

    /// <summary>Paneli kapatır.</summary>
    public void HidePanel()
    {
        var p = _popup;
        if (p == null || p.IsDisposed) return;
        p.Close();
    }

    /// <summary>Paneli açar ya da kapatır.</summary>
    public void TogglePanel()
    {
        if (IsOpen) { HidePanel(); return; }
        // Panel az önce bu zile tıklanarak (odak kaybıyla) kapandıysa aynı tıklama yeniden açmasın
        if (_lastClosedByDeactivate && unchecked(Environment.TickCount - _lastClosedTick) < 300) { _lastClosedByDeactivate = false; return; }
        Open(false);
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool pressed = IsPressed;
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left && pressed && ClientRectangle.Contains(e.Location)) TogglePanel();
    }

    protected override bool IsInputKey(Keys k) => k == Keys.Down || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Down)
        {
            e.Handled = true;
            if (IsOpen) { if (e.KeyCode != Keys.Down) HidePanel(); }
            else Open(true);
        }
        else if (e.KeyCode == Keys.Escape && IsOpen) { e.Handled = true; HidePanel(); }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        HidePanel();
        base.OnHandleDestroyed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_center != null) { _center.Changed -= OnCenterChanged; _center.Added -= OnCenterAdded; }
            var p = _popup;
            _popup = null;
            if (p is { IsDisposed: false }) p.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------------- Çizim ----------------

    /// <summary>Zil yolu (stroke ile çizilir): gövde, üstte küçük çıkıntı, altta çan dili. Kutu içine sığar.</summary>
    internal static GraphicsPath BellPath(RectangleF box)
    {
        var p = new GraphicsPath();
        p.StartFigure();
        p.AddLine(12f, 2.3f, 12f, 4.2f);
        p.StartFigure();
        p.AddBezier(4.6f, 17.4f, 5.8f, 16.4f, 6.4f, 15.6f, 6.4f, 14.2f);
        p.AddLine(6.4f, 14.2f, 6.4f, 10.2f);
        p.AddBezier(6.4f, 10.2f, 6.4f, 6.2f, 9f, 4.2f, 12f, 4.2f);
        p.AddBezier(12f, 4.2f, 15f, 4.2f, 17.6f, 6.2f, 17.6f, 10.2f);
        p.AddLine(17.6f, 10.2f, 17.6f, 14.2f);
        p.AddBezier(17.6f, 14.2f, 17.6f, 15.6f, 18.2f, 16.4f, 19.4f, 17.4f);
        p.CloseFigure();
        p.StartFigure();
        p.AddArc(10f, 18.6f, 4f, 3.6f, 0f, 180f);
        using var m = new Matrix();
        float k = Math.Min(box.Width, box.Height) / 24f;
        m.Translate(box.X + (box.Width - 24f * k) / 2f, box.Y + (box.Height - 24f * k) / 2f);
        m.Scale(k, k);
        p.Transform(m);
        return p;
    }

    /// <summary>Sallanma açısı (derece): t=0 ve t=1'de 0, arada sönümlenen salınım.</summary>
    internal static float SwingAngle(float t) => OndaMotion.Shake(t, 16f);

    /// <summary>Rozetin nabız ölçeği: 1 → ~1,25 → 1.</summary>
    internal static float BadgeScale(float t) => 1f + 0.25f * (float)Math.Sin(Math.PI * MathX.Clamp(t, 0f, 1f));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        int unread = _center?.UnreadCount ?? 0;
        bool open = IsOpen;

        var bg = new RectangleF(Dpi(2), Dpi(2), Width - Dpi(4), Height - Dpi(4));
        int a = (int)(10 + 16 * HoverT) + (IsPressed ? 10 : 0) + (open ? 12 : 0);
        if (Enabled) Gfx.FillRound(g, ColorX.Alpha(c.Text, a), bg, Dpi(9f));

        // zil
        int icon = Dpi(22);
        var box = new RectangleF((Width - icon) / 2f, (Height - icon) / 2f, icon, icon);
        var col = !Enabled ? ColorX.Alpha(c.TextMuted, 130) : open || unread > 0 ? c.Text : ColorX.Blend(c.TextMuted, c.Text, HoverT);
        float angle = _pulse.Done ? 0f : SwingAngle(_pulse.Progress);
        var st = g.Save();
        if (angle != 0f)
        {
            g.TranslateTransform(box.X + box.Width / 2f, box.Y + box.Height * 0.12f);
            g.RotateTransform(angle);
            g.TranslateTransform(-(box.X + box.Width / 2f), -(box.Y + box.Height * 0.12f));
        }
        using (var path = BellPath(box))
        using (var pen = new Pen(col, Math.Max(1.4f, icon / 24f * 1.8f)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawPath(pen, path);
        g.Restore(st);

        // rozet
        string txt = BadgeText;
        if (txt.Length > 0 && Enabled)
        {
            float scale = _pulse.Done ? 1f : BadgeScale(_pulse.Progress);
            int bh = Dpi(16);
            int bw = Math.Max(bh, Gfx.Measure(txt, OndaTheme.FontSemiboldSmall).Width + Dpi(9));
            float bx = Math.Min(Width - bw - Dpi(1), Width / 2f + Dpi(1));
            float by = Dpi(2);
            var r = new RectangleF(bx, by, bw, bh);
            if (scale != 1f)
            {
                float dw = bw * (scale - 1f), dh = bh * (scale - 1f);
                r = new RectangleF(r.X - dw / 2f, r.Y - dh / 2f, r.Width + dw, r.Height + dh);
            }
            var ring = RectangleF.Inflate(r, Dpi(2), Dpi(2));
            Gfx.FillRound(g, c.Surface, ring, ring.Height / 2f);
            Gfx.FillRound(g, c.Danger, r, r.Height / 2f);
            Gfx.Text(g, txt, OndaTheme.FontSemiboldSmall, Rectangle.Round(new RectangleF(r.X, r.Y - Dpi(1), r.Width, r.Height)), Color.White, Gfx.Center);
        }

        if (ShowFocusRing)
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), new RectangleF(0, 0, Width, Height), Dpi(10f), 1.5f);
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PushButton;
    string IOndaAccessible.A11yName => OndaNotificationLogic.BellName(_center?.UnreadCount ?? 0);
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.HasPopup | (IsOpen ? AccessibleStates.Expanded : AccessibleStates.Collapsed);
    string? IOndaAccessible.A11yDefaultAction => OndaStrings.Current.ActionOpen;
    void IOndaAccessible.A11yDoDefaultAction() => TogglePanel();
}
