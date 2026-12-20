using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Başlıktaki küçük simge düğmesi (kapat, sabitle).</summary>
internal sealed class DrawerHeaderButton : OndaControl, IOndaAccessible
{
    string _glyph = "";
    string _name = "";

    public DrawerHeaderButton()
    {
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(32, 32);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph { get => _glyph; set { _glyph = value; Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ButtonName
    {
        get => _name;
        set { _name = value; OndaTooltip.Set(this, value); }
    }

    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Return || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); }
        base.OnKeyDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool hit = IsPressed && ClientRectangle.Contains(e.Location) && e.Button == MouseButtons.Left;
        base.OnMouseUp(e);
        if (hit) OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var r = new RectangleF(0, 0, Width - 1, Height - 1);
        int a = IsPressed ? 46 : (int)(26 * HoverT);
        if (a > 0) Gfx.FillRound(g, ColorX.Alpha(C.Text, a), r, Dpi(8f));
        var fg = ColorX.Blend(C.TextMuted, C.Text, IsPressed ? 1f : HoverT);
        Gfx.Text(g, _glyph, OndaTheme.IconFont, ClientRectangle, fg, Gfx.Center);
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(C.Primary, 190), RectangleF.Inflate(r, -Dpi(1f), -Dpi(1f)), Dpi(7f), Dpi(1.5f));
    }

    // ---- Erişilebilirlik ----
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PushButton;
    string IOndaAccessible.A11yName => _name;
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => _name;
    void IOndaAccessible.A11yDoDefaultAction() => OnClick(EventArgs.Empty);
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
}

/// <summary>Panelin iç kenarındaki boyutlandırma tutamacı.</summary>
internal sealed class DrawerGrip : Control
{
    readonly OndaDrawerSide _side;
    bool _hover, _drag;

    public event EventHandler<Point>? Dragged;

    public DrawerGrip(OndaDrawerSide side)
    {
        _side = side;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = side == OndaDrawerSide.Bottom ? Cursors.SizeNS : Cursors.SizeWE;
        TabStop = false;
        AccessibleRole = AccessibleRole.Grip;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _drag = true; Capture = true; Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_drag) Dragged?.Invoke(this, Cursor.Position);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_drag) { _drag = false; Capture = false; Invalidate(); }
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var c = OndaTheme.Colors;
        var g = e.Graphics;
        g.Clear(c.Surface);
        int w = OndaDpi.ScaleFor(1, DeviceDpi), thick = OndaDpi.ScaleFor(3, DeviceDpi);
        Rectangle line, edge;
        switch (_side)
        {
            case OndaDrawerSide.Left: edge = new Rectangle(Width - w, 0, w, Height); line = new Rectangle(Width - thick, 0, thick, Height); break;
            case OndaDrawerSide.Bottom: edge = new Rectangle(0, 0, Width, w); line = new Rectangle(0, 0, Width, thick); break;
            default: edge = new Rectangle(0, 0, w, Height); line = new Rectangle(0, 0, thick, Height); break;
        }
        using (var b = new SolidBrush(c.Border)) g.FillRectangle(b, edge);
        if (_hover || _drag)
            using (var b = new SolidBrush(ColorX.Alpha(c.Primary, _drag ? 230 : 150))) g.FillRectangle(b, line);
    }
}

/// <summary>Çekmece içerik paneli: kaydırma çubuğu temaya uyar (koyuda koyu).</summary>
internal sealed class DrawerContentPanel : OndaPanel
{
    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hWnd, string? subAppName, string? subIdList);

    public DrawerContentPanel() { OndaTheme.Changed += OnTheme; }

    readonly ThemeGate _themeGate = new();

    void OnTheme(object? s, EventArgs e)
    {
        if (_themeGate.Defer(this, ApplyScrollThemeIfReady)) return;
        ApplyScrollThemeIfReady();
    }

    void ApplyScrollThemeIfReady() { if (IsHandleCreated) ApplyScrollTheme(); }

    void ApplyScrollTheme()
    {
        // uxtheme yoksa ya da pencere tema kabul etmiyorsa kaydırma çubuğu açık temada kalır; önemsiz
        try { SetWindowTheme(Handle, OndaTheme.Mode == OndaThemeMode.Dark ? "DarkMode_Explorer" : "Explorer", null); }
        catch (EntryPointNotFoundException) { }
        catch (DllNotFoundException) { }
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyScrollTheme(); _themeGate.TakeDirty(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= OnTheme;
        base.Dispose(disposing);
    }
}
/// <summary>Çekmecenin yüzeyi: başlık, kaydırılabilir içerik, alt düğme şeridi ve boyutlandırma tutamacı.</summary>
internal sealed class DrawerSurface : OndaControl
{
    readonly DrawerHeaderButton _close = new() { Glyph = "" };
    readonly DrawerHeaderButton _pin = new() { Glyph = "", Visible = false };
    readonly List<OndaButton> _buttons = new();
    OndaDrawerSide _side = OndaDrawerSide.Right;
    DrawerGrip _grip;
    string _title = "", _subtitle = "";
    bool _resizable = true, _showClose = true, _showPin, _pinned;

    public readonly OndaPanel Content = new DrawerContentPanel { UseSurface = true, AutoScroll = true, TabStop = false };

    public event EventHandler? CloseRequested;
    public event EventHandler? PinRequested;
    public event EventHandler<Point>? SizeRequested;
    public event EventHandler<int>? SizeStepRequested;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Modal { get; set; }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool EscapeCloses { get; set; } = true;

    public DrawerSurface()
    {
        TabStop = false;
        SetStyle(ControlStyles.Selectable, true);
        AccessibleRole = AccessibleRole.Dialog;
        _pin.TabIndex = 0; _close.TabIndex = 1; Content.TabIndex = 2;
        _close.Click += (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty);
        _pin.Click += (_, _) => PinRequested?.Invoke(this, EventArgs.Empty);
        _close.ButtonName = CloseText;
        _pin.ButtonName = PinText;
        _grip = NewGrip();
        Controls.Add(Content);
        Controls.Add(_pin);
        Controls.Add(_close);
        Controls.Add(_grip);
    }

    DrawerGrip NewGrip()
    {
        var gr = new DrawerGrip(_side) { Visible = _resizable, AccessibleName = ResizeText };
        gr.Dragged += (_, p) => SizeRequested?.Invoke(this, p);
        return gr;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaDrawerSide Side
    {
        get => _side;
        set
        {
            if (_side == value) return;
            _side = value;
            Controls.Remove(_grip); _grip.Dispose();
            _grip = NewGrip();
            Controls.Add(_grip);
            PerformLayout(); Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get => _title; set { _title = value ?? ""; AccessibleName = _title; PerformLayout(); Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Subtitle { get => _subtitle; set { _subtitle = value ?? ""; PerformLayout(); Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Resizable { get => _resizable; set { _resizable = value; _grip.Visible = value; Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowClose { get => _showClose; set { _showClose = value; _close.Visible = value; PerformLayout(); Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowPin { get => _showPin; set { _showPin = value; _pin.Visible = value; PerformLayout(); Invalidate(); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Pinned
    {
        get => _pinned;
        set { _pinned = value; _pin.Glyph = value ? "" : ""; _pin.ButtonName = value ? UnpinText : PinText; }
    }

    string? _closeText, _pinText, _unpinText, _resizeText;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CloseText { get => _closeText ?? OndaStrings.Current.DrawerClose; set { _closeText = value; _close.ButtonName = value; } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string PinText { get => _pinText ?? OndaStrings.Current.DrawerPin; set { _pinText = value; if (!_pinned) _pin.ButtonName = value; } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string UnpinText { get => _unpinText ?? OndaStrings.Current.DrawerUnpin; set { _unpinText = value; if (_pinned) _pin.ButtonName = value; } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ResizeText { get => _resizeText ?? OndaStrings.Current.DrawerResize; set { _resizeText = value; _grip.AccessibleName = value; } }

    public IReadOnlyList<OndaButton> Buttons => _buttons;

    public void AddButton(OndaButton b)
    {
        b.TabIndex = 3 + _buttons.Count;
        _buttons.Add(b);
        Controls.Add(b);
        PerformLayout(); Invalidate();
    }

    public void ClearButtons()
    {
        foreach (var b in _buttons) { Controls.Remove(b); b.Dispose(); }
        _buttons.Clear();
        PerformLayout(); Invalidate();
    }

    /// <summary>İlk uygun öğeye odaklanır (içerik, yoksa alt düğmeler, yoksa panelin kendisi).</summary>
    public void FocusFirst()
    {
        if (Content.SelectNextControl(null, true, true, true, false)) return;
        foreach (var b in _buttons) if (b.CanFocus) { b.Focus(); return; }
        Focus();
    }

    // ---------------- Yerleşim ----------------

    /// <summary>Tutamaç şeridi hariç alan.</summary>
    Rectangle Body()
    {
        int gw = Dpi(4);
        return _side switch
        {
            OndaDrawerSide.Left => new Rectangle(0, 0, Math.Max(0, Width - gw), Height),
            OndaDrawerSide.Bottom => new Rectangle(0, gw, Width, Math.Max(0, Height - gw)),
            _ => new Rectangle(gw, 0, Math.Max(0, Width - gw), Height),
        };
    }

    int HeaderHeight => Dpi(_subtitle.Length > 0 ? 76 : 60);
    int FooterHeight => _buttons.Count > 0 ? Dpi(64) : 0;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Width <= 0 || Height <= 0) return;
        var b = Body();
        int gw = Dpi(4), hh = HeaderHeight, fh = FooterHeight;
        _grip.Bounds = _side switch
        {
            OndaDrawerSide.Left => new Rectangle(Width - gw, 0, gw, Height),
            OndaDrawerSide.Bottom => new Rectangle(0, 0, Width, gw),
            _ => new Rectangle(0, 0, gw, Height),
        };

        int bs = Dpi(32), bx = b.Right - Dpi(16) - bs, by = b.Top + (hh - bs) / 2;
        if (_showClose) { _close.SetBounds(bx, by, bs, bs); bx -= bs + Dpi(4); }
        if (_showPin) _pin.SetBounds(bx, by, bs, bs);

        Content.Padding = new Padding(Dpi(24), Dpi(20), Dpi(24), Dpi(20));
        Content.SetBounds(b.Left, b.Top + hh, b.Width, Math.Max(0, b.Height - hh - fh));

        int x = b.Right - Dpi(24), top = b.Bottom - fh;
        for (int i = _buttons.Count - 1; i >= 0; i--)
        {
            var btn = _buttons[i];
            x -= btn.Width;
            btn.SetBounds(x, top + (fh - btn.Height) / 2, btn.Width, btn.Height);
            x -= Dpi(8);
        }
        _grip.BringToFront();
    }

    protected override void OnThemeChanged() => Invalidate(true);

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(C.Surface);
        var b = Body();
        int hh = HeaderHeight, fh = FooterHeight;

        // başlık
        int pad = Dpi(24);
        int right = b.Right - Dpi(16);
        if (_showClose) right -= Dpi(32) + Dpi(4);
        if (_showPin) right -= Dpi(32) + Dpi(4);
        int tw = Math.Max(0, right - (b.Left + pad) - Dpi(8));
        if (_subtitle.Length > 0)
        {
            Gfx.Text(g, _title, OndaTheme.FontTitle, new Rectangle(b.Left + pad, b.Top + Dpi(12), tw, Dpi(26)), C.Text);
            Gfx.Text(g, _subtitle, OndaTheme.FontSmall, new Rectangle(b.Left + pad, b.Top + Dpi(38), tw, Dpi(20)), C.TextMuted);
        }
        else
            Gfx.Text(g, _title, OndaTheme.FontTitle, new Rectangle(b.Left + pad, b.Top, tw, hh), C.Text);

        using var line = new SolidBrush(C.Border);
        int w1 = Math.Max(1, Dpi(1));
        g.FillRectangle(line, b.Left, b.Top + hh - w1, b.Width, w1);

        // alt şerit
        if (fh > 0)
        {
            using var back = new SolidBrush(ColorX.Blend(C.Surface, C.Background, 0.55f));
            g.FillRectangle(back, b.Left, b.Bottom - fh, b.Width, fh);
            g.FillRectangle(line, b.Left, b.Bottom - fh, b.Width, w1);
        }

        // iç kenar çizgisi (tutamaç gizliyken de görünsün)
        switch (_side)
        {
            case OndaDrawerSide.Left: g.FillRectangle(line, Width - w1, 0, w1, Height); break;
            case OndaDrawerSide.Bottom: g.FillRectangle(line, 0, 0, Width, w1); break;
            default: g.FillRectangle(line, 0, 0, w1, Height); break;
        }
    }

    // ---------------- Klavye ----------------

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && EscapeCloses)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
            return true;
        }
        if (_resizable && (keyData & Keys.Control) != 0)
        {
            int step = DrawerLayout.KeyStep;
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left when _side != OndaDrawerSide.Bottom: SizeStepRequested?.Invoke(this, _side == OndaDrawerSide.Right ? step : -step); return true;
                case Keys.Right when _side != OndaDrawerSide.Bottom: SizeStepRequested?.Invoke(this, _side == OndaDrawerSide.Right ? -step : step); return true;
                case Keys.Up when _side == OndaDrawerSide.Bottom: SizeStepRequested?.Invoke(this, step); return true;
                case Keys.Down when _side == OndaDrawerSide.Bottom: SizeStepRequested?.Invoke(this, -step); return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Kipli (karartmalı) kipte Tab, panelin dışına çıkmaz.</summary>
    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (Modal && (keyData & Keys.KeyCode) == Keys.Tab && (keyData & (Keys.Control | Keys.Alt)) == 0)
        {
            bool forward = (keyData & Keys.Shift) == 0;
            SelectNextControl(FocusedChild(), forward, true, true, true);
            return true;
        }
        return base.ProcessDialogKey(keyData);
    }

    Control? FocusedChild()
    {
        Control? f = this;
        while (f is ContainerControl cc && cc.ActiveControl != null) f = cc.ActiveControl;
        if (f == this || f == null || !Contains(f)) return null;
        return f;
    }
}

/// <summary>Sahip formun üstünü örten perde: form görüntüsü + karartma + panel gölgesi.</summary>
internal sealed class DrawerHost : Control
{
    readonly DrawerSurface _surface;
    readonly System.Windows.Forms.Timer _snapTimer = new() { Interval = 140 };
    Bitmap? _snap;
    float _open;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaDrawerSide Side { get; set; }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Size, int> SizePx { get; set; } = _ => 400;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Bitmap?>? CaptureFunc { get; set; }
    public event EventHandler? OutsideClick;

    public DrawerHost(DrawerSurface surface)
    {
        _surface = surface;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        TabStop = false;
        Controls.Add(surface);
        _snapTimer.Tick += (_, _) => { _snapTimer.Stop(); Refresh_(); };
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Open
    {
        get => _open;
        set { _open = value; Place(); Invalidate(); }
    }

    public void SetSnapshot(Bitmap? bmp) { _snap?.Dispose(); _snap = bmp; Invalidate(); }

    public void Place()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        int px = SizePx(ClientSize);
        var r = DrawerLayout.PanelRect(Side, ClientSize, px, _open);
        _surface.Bounds = r;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Place();
        if (Visible && CaptureFunc != null) { _snapTimer.Stop(); _snapTimer.Start(); }
    }

    /// <summary>Sahip yeniden boyutlanınca perdenin arkasındaki görüntüyü tazeler.</summary>
    void Refresh_()
    {
        if (CaptureFunc == null || IsDisposed || Parent == null) return;
        var form = FindForm();
        Control? focus = form?.ActiveControl;
        while (focus is ContainerControl cc && cc.ActiveControl != null) focus = cc.ActiveControl;
        Visible = false;
        var bmp = CaptureFunc!();
        Visible = true;
        SetSnapshot(bmp);
        if (focus != null && !focus.IsDisposed && focus.CanFocus) focus.Focus();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) OutsideClick?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var c = OndaTheme.Colors;
        g.Clear(c.Background);
        if (_snap != null) g.DrawImageUnscaled(_snap, 0, 0);

        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        using (var dim = new SolidBrush(Color.FromArgb(DrawerLayout.ScrimAlpha(_open, dark), 0, 0, 0)))
            g.FillRectangle(dim, ClientRectangle);

        // panelin yanındaki yumuşak gölge
        var p = _surface.Bounds;
        int sh = OndaDpi.ScaleFor(28, DeviceDpi);
        Rectangle sr; float angle;
        switch (Side)
        {
            case OndaDrawerSide.Left: sr = new Rectangle(p.Right, 0, sh, Height); angle = 0f; break;
            case OndaDrawerSide.Bottom: sr = new Rectangle(0, p.Top - sh, Width, sh); angle = 90f; break;
            default: sr = new Rectangle(p.Left - sh, 0, sh, Height); angle = 0f; break;
        }
        if (sr.Width > 0 && sr.Height > 0)
        {
            int peak = (int)((dark ? 90 : 46) * MathX.Clamp(_open, 0f, 1f));
            var near = Color.FromArgb(peak, 0, 0, 0);
            var far = Color.FromArgb(0, 0, 0, 0);
            Color a = far, b = near;
            if (Side == OndaDrawerSide.Left) { a = near; b = far; }
            using var br = new LinearGradientBrush(sr, a, b, angle);
            g.FillRectangle(br, sr);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _snapTimer.Dispose(); _snap?.Dispose(); }
        base.Dispose(disposing);
    }
}

