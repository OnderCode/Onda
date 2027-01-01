using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>
/// Kenarlıksız modern pencere: kendi başlık çubuğu, küçült/büyüt/kapat düğmeleri,
/// gölge, kenardan boyutlandırma ve tema desteği. Formlarınızı Form yerine bundan türetin.
/// </summary>
public class OndaForm : Form
{
    int Grip => Dpi(6);
    int BtnW => Dpi(46);
    int _capL = 42, _hover = -1, _down = -1;
    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);

    /// <summary>Başlık çubuğu yüksekliği, cihaz pikseli (CaptionHeight mantıksaldır).</summary>
    internal int CaptionPx => Dpi(_capL);
    bool _showMin = true, _showMax = true, _resizable = true;
    string _titleIcon = "";

    public OndaForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1000, 640);
        Font = OndaTheme.Font;
        ApplyTheme();
        OndaTheme.Changed += ThemeChanged;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Başlık çubuğu yüksekliği (mantıksal piksel; en az 28).</summary>
    [Category("Onda"), DefaultValue(42)]
    public int CaptionHeight { get => _capL; set { _capL = Math.Max(28, value); PerformLayout(); Invalidate(); } }

    /// <summary>Başlık çubuğunda simge durumuna küçült düğmesi gösterilsin mi?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowMinimizeButton { get => _showMin; set { _showMin = value; Invalidate(); } }

    /// <summary>Başlık çubuğunda büyüt/geri yükle düğmesi gösterilsin mi? (<see cref="Resizable"/> kapalıysa gösterilmez.)</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowMaximizeButton { get => _showMax; set { _showMax = value; Invalidate(); } }

    /// <summary>Pencere kenarından sürüklenerek yeniden boyutlandırılabilsin mi? Kapalıysa büyüt düğmesi de gizlenir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool Resizable { get => _resizable; set { _resizable = value; UpdateFrame(); PerformLayout(); Invalidate(); } }

    /// <summary>Başlığın solundaki ikon glifi (Segoe Fluent Icons).</summary>
    [Category("Onda"), DefaultValue("")]
    public string TitleIcon { get => _titleIcon; set { _titleIcon = value ?? ""; Invalidate(); } }

    /// <summary>Esc tuşuna basılınca pencere kapatılsın mı?</summary>
    [Category("Onda"), DefaultValue(false), Description("Esc tuşu pencereyi kapatsın.")]
    public bool CloseOnEscape { get; set; }

    bool _animateOpen, _dimOwner;

    /// <summary>Modal gösterilirken sahibi pencere hafifçe kararır (perde, kapanınca kalkar).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool DimOwner { get => _dimOwner; set => _dimOwner = value; }

    /// <summary>Açılırken %96 → %100 ölçek ve belirme animasyonu (150 ms). Gösterilmeden önce ayarlanmalı.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AnimateOpen
    {
        get => _animateOpen;
        set { _animateOpen = value; if (value && !IsHandleCreated && OndaMotion.On) Opacity = 0; }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        OndaDialogMotion.Begin(this);
    }
    // ---------------- Yerleşim ----------------

    int Edge => _resizable && WindowState == FormWindowState.Normal ? Dpi(4) : 0;

    /// <summary>Dock/Anchor için kullanılabilir alan: başlık çubuğu ve kenar tutamakları hariç.</summary>
    public override Rectangle DisplayRectangle
    {
        get
        {
            var r = base.DisplayRectangle;
            int e = Edge;
            return new Rectangle(r.X + e, r.Y + CaptionPx, Math.Max(0, r.Width - e * 2), Math.Max(0, r.Height - CaptionPx - e));
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;          // CS_DROPSHADOW
            cp.Style |= 0x20000 | 0x80000;     // WS_MINIMIZEBOX | WS_SYSMENU: görev çubuğundan küçültme
            return cp;
        }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); PerformLayout(); Invalidate(); }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        PerformLayout();
        Invalidate();
    }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(new Rectangle(0, 0, Width, CaptionPx)); }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && CloseOnEscape) { Close(); return true; }
        // OndaButton.Shortcut: formun her yerinden kısayolla tıklama
        if (keyData != Keys.None)
            foreach (var b in OndaValidate.Descendants<OndaButton>(this))
                if (b.Shortcut == keyData && b.Visible && b.Enabled) { b.PerformClick(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateFrame();
        Native.RoundCorners(Handle, 2);
        Native.BorderColor(Handle, OndaTheme.Colors.Border);
        if (_themeGate.TakeDirty()) ApplyThemeAll();
    }

    // ---------------- Başlık düğmeleri ----------------

    bool IsRtl => RightToLeft == RightToLeft.Yes;

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); Invalidate(); }

    // Sağdan sola: başlık sağa, pencere düğmeleri sola geçer (kapat düğmesi en solda).
    Rectangle RtlM(Rectangle r) => IsRtl ? Gfx.Mirror(r, Width) : r;

    List<(int id, Rectangle r)> Buttons()
    {
        var list = new List<(int, Rectangle)>(3);
        int x = Width;
        void Add(int id) { x -= BtnW; list.Add((id, RtlM(new Rectangle(x, 0, BtnW, CaptionPx)))); }
        Add(0);
        if (_showMax && _resizable) Add(1);
        if (_showMin) Add(2);
        return list;
    }

    int ButtonAt(Point p)
    {
        foreach (var (id, r) in Buttons()) if (r.Contains(p)) return id;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = ButtonAt(e.Location);
        SetHover(h);
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        SetHover(-1);
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e) { _down = e.Button == MouseButtons.Left ? ButtonAt(e.Location) : -1; base.OnMouseDown(e); }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        int b = ButtonAt(e.Location);
        if (b >= 0 && b == _down)
        {
            if (b == 0) Close();
            else if (b == 1) ToggleMaximized();
            else WindowState = FormWindowState.Minimized;
        }
        _down = -1;
        base.OnMouseUp(e);
    }

    // ---------------- Win32: sürükleme, boyutlandırma, yaslama, ekranı kaplamadan büyütme ----------------

    const int WM_NCHITTEST = 0x84, WM_GETMINMAXINFO = 0x24, HTCAPTION = 2, HTMAXBUTTON = 9;
    const int WM_ACTIVATE = 0x6, WM_STYLECHANGING = 0x7C, WM_NCCALCSIZE = 0x83, WM_NCACTIVATE = 0x86;
    const int WM_NCMOUSEMOVE = 0xA0, WM_NCLBUTTONDOWN = 0xA1, WM_NCLBUTTONUP = 0xA2, WM_NCLBUTTONDBLCLK = 0xA3, WM_NCMOUSELEAVE = 0x2A2;
    const int GWL_STYLE = -16, WS_THICKFRAME = 0x40000;

    [StructLayout(LayoutKind.Sequential)] struct STYLESTRUCT { public int Old, New; }
    [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int Size, Flags; public IntPtr Hwnd; public int Hover; }

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT e);

    /// <summary>
    /// Windows yalnız WS_THICKFRAME taşıyan pencereyi yaslar (Win+ok, kenara sürükleme, yerleşim menüsü). Stil CreateParams'a
    /// yazılmaz: WinForms o zaman ClientSize'a görünmeyen bir çerçeve ekler. Çerçevenin kapladığı yer WM_NCCALCSIZE'da sıfırlanır.
    /// </summary>
    bool HasFrame => _resizable && FormBorderStyle == FormBorderStyle.None && TopLevel && !DesignMode;

    void UpdateFrame()
    {
        if (!IsHandleCreated) return;
        int old = GetWindowLong(Handle, GWL_STYLE), now = HasFrame ? old | WS_THICKFRAME : old & ~WS_THICKFRAME;
        if (old == now || FormBorderStyle != FormBorderStyle.None) return;
        SetWindowLong(Handle, GWL_STYLE, now);
        SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x1 | 0x2 | 0x4 | 0x10 | 0x20); // NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | FRAMECHANGED
    }

    bool _captionActive = true;
    /// <summary>Başlık etkin pencere renginde mi (test için).</summary>
    internal bool CaptionActive => _captionActive;

    void SetCaptionActive(bool on)
    {
        if (_captionActive == on) return;
        _captionActive = on;
        Invalidate(new Rectangle(0, 0, Width, CaptionPx));
    }

    void SetHover(int id)
    {
        if (_hover == id) return;
        _hover = id;
        Invalidate(new Rectangle(0, 0, Width, CaptionPx));
    }

    void ToggleMaximized() => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;

    /// <summary>Büyüt düğmesi Windows 11'in yerleşim menüsü için istemci dışı sayılır; fare iletileri de istemci dışı gelir.</summary>
    bool MaxButtonMessage(ref Message m)
    {
        if (m.Msg == WM_NCMOUSELEAVE) { _down = -1; SetHover(-1); return false; }
        if (m.Msg is not (WM_NCMOUSEMOVE or WM_NCLBUTTONDOWN or WM_NCLBUTTONUP or WM_NCLBUTTONDBLCLK)) return false;
        if ((int)m.WParam != HTMAXBUTTON)
        {
            if (m.Msg == WM_NCMOUSEMOVE) SetHover(-1);
            return false;
        }
        switch (m.Msg)
        {
            case WM_NCMOUSEMOVE:
                SetHover(1);
                var t = new TRACKMOUSEEVENT { Size = Marshal.SizeOf<TRACKMOUSEEVENT>(), Flags = 0x2 | 0x10, Hwnd = Handle }; // LEAVE | NONCLIENT
                TrackMouseEvent(ref t);
                return false; // yerleşim menüsünü Windows açar
            case WM_NCLBUTTONUP:
                bool click = _down == 1;
                _down = -1;
                if (click) ToggleMaximized();
                break;
            default: _down = 1; break; // Windows kendi eski düğmesini çizmesin
        }
        m.Result = IntPtr.Zero;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct MINMAXINFO { public POINT Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x000F || m.Msg == 0x0317 || m.Msg == 0x0318) // WM_PAINT, WM_PRINT, WM_PRINTCLIENT
        {
            var old = Gfx.SetAmbient(IsRtl ? RtlMode.Full : RtlMode.Off);
            try { base.WndProc(ref m); }
            finally { Gfx.SetAmbient(old); }
            return;
        }
        if (m.Msg == WM_STYLECHANGING && (int)m.WParam == GWL_STYLE)
        {
            base.WndProc(ref m);
            if (!HasFrame) return;
            // WinForms stilleri kendi CreateParams'ından yeniden yazar: çerçeve kaybolmasın
            var s = Marshal.PtrToStructure<STYLESTRUCT>(m.LParam);
            s.New |= WS_THICKFRAME;
            Marshal.StructureToPtr(s, m.LParam, false);
            return;
        }
        if (m.Msg == WM_NCCALCSIZE && HasFrame) { m.Result = IntPtr.Zero; return; } // pencerenin tamamı istemci alanı
        if (m.Msg == WM_NCACTIVATE && HasFrame) m.LParam = (IntPtr)(-1); // Windows kendi çerçevesini çizmesin
        if (m.Msg == WM_ACTIVATE)
        {
            base.WndProc(ref m);
            // kendi açılır listemiz ya da kartımız öne geçince pencere hâlâ kullanılıyordur
            SetCaptionActive(((int)(long)m.WParam & 0xFFFF) != 0 || Control.FromHandle(m.LParam) is OndaPopup or OndaLayeredWindow);
            return;
        }
        if (MaxButtonMessage(ref m)) return;
        if (m.Msg == WM_NCHITTEST)
        {
            base.WndProc(ref m);
            int lp = unchecked((int)(long)m.LParam);
            var p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            if (_resizable && WindowState == FormWindowState.Normal)
            {
                bool l = p.X < Grip, r = p.X >= Width - Grip, t = p.Y < Grip, b = p.Y >= Height - Grip;
                int ht = t && l ? 13 : t && r ? 14 : b && l ? 16 : b && r ? 17 : l ? 10 : r ? 11 : t ? 12 : b ? 15 : 0;
                if (ht != 0) { m.Result = (IntPtr)ht; return; }
            }
            if (p.Y < 0 || p.Y >= CaptionPx) return;
            int button = ButtonAt(p);
            if (button < 0) m.Result = (IntPtr)HTCAPTION;
            else if (button == 1) m.Result = (IntPtr)HTMAXBUTTON;
            return;
        }
        if (m.Msg == WM_GETMINMAXINFO)
        {
            base.WndProc(ref m);
            var mmi = Marshal.PtrToStructure<MINMAXINFO>(m.LParam);
            var scr = Screen.FromHandle(Handle);
            var wa = scr.WorkingArea; var sb = scr.Bounds;
            mmi.MaxPosition = new POINT { X = wa.Left - sb.Left, Y = wa.Top - sb.Top };
            mmi.MaxSize = new POINT { X = wa.Width, Y = wa.Height };
            Marshal.StructureToPtr(mmi, m.LParam, false);
            return;
        }
        base.WndProc(ref m);
    }

    // ---------------- Tema ve çizim ----------------

    readonly ThemeGate _themeGate = new();

    void ThemeChanged(object? s, EventArgs e)
    {
        if (_themeGate.Defer(this, ApplyThemeAll)) return;
        ApplyThemeAll();
    }

    void ApplyThemeAll()
    {
        if (IsDisposed) return;
        ApplyTheme();
        if (IsHandleCreated) Native.BorderColor(Handle, OndaTheme.Colors.Border);
        Invalidate(true);
    }

    void ApplyTheme()
    {
        BackColor = OndaTheme.Colors.Background;
        ForeColor = OndaTheme.Colors.Text;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var c = OndaTheme.Colors;

        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, 0, Width, CaptionPx);
        using (var p = new Pen(c.Border))
        {
            g.DrawLine(p, 0, CaptionPx - 1, Width, CaptionPx - 1);
            if (WindowState == FormWindowState.Normal) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        int x = Dpi(14);
        if (_titleIcon.Length > 0)
        {
            Gfx.Text(g, _titleIcon, OndaTheme.IconFont, RtlM(new Rectangle(x, 0, Dpi(20), CaptionPx)), _captionActive ? c.Primary : c.TextMuted, Gfx.Center);
            x += Dpi(30);
        }
        Gfx.Text(g, Text, OndaTheme.FontSemibold, RtlM(new Rectangle(x, 0, Math.Max(0, Width - x - BtnW * 3 - Dpi(8)), CaptionPx)), _captionActive ? c.Text : c.TextMuted);

        foreach (var (id, r) in Buttons())
        {
            bool h = id == _hover;
            if (h)
            {
                using var hb = new SolidBrush(id == 0 ? Color.FromArgb(232, 17, 35) : ColorX.Alpha(c.Text, 22));
                g.FillRectangle(hb, r);
            }
            string glyph = id == 0 ? "" : id == 1 ? (WindowState == FormWindowState.Maximized ? "" : "") : "";
            Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, h && id == 0 ? Color.White : _captionActive || h ? c.Text : c.TextMuted, Gfx.Center);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
