using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Onda;

/// <summary>
/// Tüm giriş kontrollerinin ortak gövdesi: başlık, kutu, ikon, temizle düğmesi,
/// sağ ek (₺, gün…), açılır düğme yeri, ipucu/hata satırı ve doğrulama.
/// OndaTextBox, OndaLookup, OndaComboBox ve OndaDatePicker bundan türer.
/// </summary>
[ToolboxItem(false), DefaultEvent("TextChanged"), DefaultProperty("Text")]
public abstract class OndaInputBase : OndaControl
{
    protected int PadX => Dpi(12);
    int LabelH => Dpi(24);
    int HelpH => Dpi(20);
    int IconW => Dpi(26);
    int ClearW => Dpi(26);

    protected readonly TextBox Input = new InputTextBox { BorderStyle = BorderStyle.None };
    string _label = "", _helper = "", _error = "", _suffix = "", _icon = "";
    bool _required, _compact, _showClear, _clearHover, _dropHover;

    /// <summary>Özel doğrulama. Hata varsa e.Error'a mesaj yazın.</summary>
    public event EventHandler<OndaValidateEventArgs>? ValidateValue;

    protected OndaInputBase()
    {
        ((InputTextBox)Input).ExtraState = () => A11yExtraState;
        Input.AccessibleRole = A11yInputRole;
        TabStop = false;
        Controls.Add(Input);
        Input.TextChanged += (_, _) =>
        {
            if (_error.Length > 0) { _error = ""; SyncA11y(); Invalidate(); }
            OnInputTextChanged();
            OnTextChanged(EventArgs.Empty);
            if (_showClear) { LayoutInput(); Invalidate(); }
        };
        Input.GotFocus += (_, _) => { OnInputEnter(); Invalidate(); };
        Input.LostFocus += (_, _) => { OnInputLeave(); Invalidate(); };
        Input.KeyDown += (_, e) => { OnInputKeyDown(e); if (!e.Handled) OnKeyDown(e); };
        Input.KeyPress += (_, e) => OnInputKeyPress(e);
        Input.MouseWheel += (_, e) => OnInputMouseWheel(e);
        Input.MouseEnter += (_, _) => SetHover(true);
        Input.MouseLeave += (_, _) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        Size = new Size(Dpi(240), PreferredH);
        ApplyColors();
    }

    // ---------------- Erişilebilirlik ----------------

    /// <summary>İç metin kutusunun ekran okuyucu rolü (açılır kutularda ComboBox).</summary>
    protected virtual AccessibleRole A11yInputRole => AccessibleRole.Default;
    /// <summary>İç metin kutusunun ek durumu (örn. Expanded/Collapsed).</summary>
    protected virtual AccessibleStates A11yExtraState => AccessibleStates.None;

    /// <summary>İç TextBox: Name = başlık, Description = hata ya da ipucu.</summary>
    void SyncA11y()
    {
        Input.AccessibleName = _label.Length > 0 ? _label : GetPlaceholder(Input);
        Input.AccessibleDescription = _error.Length > 0 ? _error : _helper;
    }

    static string GetPlaceholder(TextBox t)
#if NETFRAMEWORK
        => ((InputTextBox)t).Cue;
#else
        => t.PlaceholderText;
#endif

    static void SetPlaceholder(TextBox t, string value)
    {
#if NETFRAMEWORK
        ((InputTextBox)t).SetCue(value);
#else
        t.PlaceholderText = value;
#endif
    }

    sealed class InputTextBox : TextBox
    {
#if NETFRAMEWORK
        // .NET Framework'te PlaceholderText yok: Windows'un EM_SETCUEBANNER ipucu kullanılır
        public string Cue { get; private set; } = "";
        public void SetCue(string value) { Cue = value; ApplyCue(); }
        void ApplyCue() { if (IsHandleCreated) SendMessage(Handle, 0x1501, (IntPtr)1, Cue); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyCue(); }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
#endif
        public Func<AccessibleStates>? ExtraState;
        protected override AccessibleObject CreateAccessibilityInstance() => new Acc(this);

        sealed class Acc(InputTextBox owner) : ControlAccessibleObject(owner)
        {
            public override AccessibleStates State => base.State | (owner.ExtraState?.Invoke() ?? AccessibleStates.None);
        }
    }

    // ---------------- Özellikler ----------------

    [Category("Onda"), DefaultValue(""), Description("Kutunun üstündeki başlık.")]
    public string Label { get => _label; set { _label = value ?? ""; Height = PreferredH; SyncA11y(); LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(""), Description("Kutu boşken görünen silik yazı.")]
    public string Placeholder { get => GetPlaceholder(Input); set { SetPlaceholder(Input, value ?? ""); SyncA11y(); } }

    [Category("Onda"), DefaultValue(""), Description("Kutunun altındaki açıklama (hata yoksa görünür).")]
    public string HelperText { get => _helper; set { _helper = value ?? ""; SyncA11y(); Invalidate(); } }

    [Category("Onda"), DefaultValue(""), Description("Kutunun sağındaki sabit yazı. Örn: ₺, kg, gün")]
    public string Suffix { get => _suffix; set { _suffix = value ?? ""; LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(""), Description("Kutunun solundaki ikon glifi. Örn: \\uE721 (ara)")]
    public string Icon { get => _icon; set { _icon = value ?? ""; LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(false)]
    public bool Required { get => _required; set { _required = value; Invalidate(); } }

    [Category("Onda"), DefaultValue(false), Description("Başlık ve ipucu satırı olmadan ince görünüm (araç çubukları için).")]
    public bool Compact { get => _compact; set { _compact = value; Height = PreferredH; LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(false), Description("Yazı varken sağda temizle (x) düğmesi.")]
    public bool ShowClearButton { get => _showClear; set { _showClear = value; LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(true), Description("Enter'a basınca sonraki alana geçer (ERP alışkanlığı).")]
    public bool EnterMovesNext { get; set; } = true;

    [Category("Onda"), DefaultValue(false)]
    public virtual bool ReadOnly { get => Input.ReadOnly; set { Input.ReadOnly = value; ApplyColors(); LayoutInput(); Invalidate(); } }

    [Category("Onda"), DefaultValue(32767)]
    public int MaxLength { get => Input.MaxLength; set => Input.MaxLength = value; }

    [Browsable(false)] public string ErrorText => _error;
    [Browsable(false)] public bool HasError => _error.Length > 0;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [AllowNull]
    public override string Text { get => Input.Text; set => Input.Text = value ?? ""; }

    public void FocusInput() { Input.Focus(); Input.SelectAll(); }

    /// <summary>Hata mesajını elle göstermek için (örn. sunucudan gelen hata).</summary>
    public void SetError(string? message) { _error = message ?? ""; SyncA11y(); Invalidate(); }

    public virtual void Clear() { Input.Text = ""; _error = ""; SyncA11y(); Invalidate(); }

    // ---------------- Doğrulama ----------------

    public bool ValidateInput()
    {
        string t = Text.Trim();
        string err = IsEmpty ? (_required ? OndaStrings.Current.Required : "") : (GetError(t) ?? "");
        if (err.Length == 0 && ValidateValue != null)
        {
            var args = new OndaValidateEventArgs(t);
            ValidateValue(this, args);
            err = args.Error ?? "";
        }
        _error = err;
        SyncA11y();
        Invalidate();
        return err.Length == 0;
    }

    /// <summary>Alan boş mu? (Lookup'ta "seçim yok" demek.)</summary>
    protected virtual bool IsEmpty => Text.Trim().Length == 0;

    /// <summary>Türe özgü hata mesajı; geçerliyse null.</summary>
    protected virtual string? GetError(string text) => null;

    // ---------------- Türeyenler için kancalar ----------------

    protected virtual void OnInputTextChanged() { }
    protected virtual void OnInputEnter() => Input.SelectAll();
    protected virtual void OnInputLeave() => ValidateInput();
    protected virtual void OnInputKeyPress(KeyPressEventArgs e) { }
    protected virtual void OnInputMouseWheel(MouseEventArgs e) { }

    protected virtual void OnInputKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt && !e.Shift && EnterMovesNext)
        {
            e.SuppressKeyPress = e.Handled = true;
            MoveNext();
        }
    }

    /// <summary>Sıradaki alana geçer.</summary>
    protected void MoveNext() => FindForm()?.SelectNextControl(Input, true, true, true, true);

    /// <summary>Sağdaki açılır düğmenin genişliği (0: yok).</summary>
    protected virtual int DropButtonWidth => 0;
    protected virtual string DropGlyph => "";
    protected virtual void OnDropButtonClick() { }
    /// <summary>Kutunun boş bir yerine tıklanınca.</summary>
    protected virtual void OnBoxClick() => Input.Focus();
    /// <summary>Kutu "odakta" gibi çizilsin mi (açık popup dahil).</summary>
    protected virtual bool IsActive => Input.Focused;

    // ---------------- Yerleşim ----------------

    protected int BoxTop => _label.Length > 0 ? LabelH : 0;
    protected int BoxH => Dpi(_compact ? 34 : 36);
    int PreferredH => BoxTop + BoxH + (_compact ? 0 : HelpH);
    protected Rectangle BoxRect => new(0, BoxTop, Width, BoxH);
    Rectangle DropRect => new(Width - DropButtonWidth, BoxTop, DropButtonWidth, BoxH);
    int SuffixW => _suffix.Length > 0 ? Gfx.Measure(_suffix, Font).Width + Dpi(12) : 0;
    bool ClearVisible => _showClear && Input.Text.Length > 0 && !Input.ReadOnly && Enabled;
    Rectangle ClearRect => new(Width - DropButtonWidth - SuffixW - ClearW, BoxTop, ClearW, BoxH);

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        => base.SetBoundsCore(x, y, width, PreferredH, specified);

    protected override void OnFontChanged(EventArgs e) { Input.Font = Font; LayoutInput(); base.OnFontChanged(e); }
    protected override void OnResize(EventArgs e) { LayoutInput(); base.OnResize(e); }
    protected override void OnEnabledChanged(EventArgs e) { Input.Enabled = Enabled; ApplyColors(); base.OnEnabledChanged(e); }
    protected override void OnThemeChanged() => ApplyColors();
    protected override void OnDpiScaleChanged() { Height = PreferredH; LayoutInput(); }

    protected void LayoutInput()
    {
        int left = PadX + (_icon.Length > 0 ? IconW - Dpi(2) : 0);
        int right = DropButtonWidth + SuffixW + (ClearVisible ? ClearW : 0);
        if (right == 0) right = PadX;
        Input.SetBounds(left, BoxTop + (BoxH - Input.Height) / 2 + Dpi(1), Math.Max(Dpi(10), Width - left - right), Input.Height);
    }

    protected void ApplyColors()
    {
        var c = OndaTheme.Colors;
        Input.BackColor = BoxFill;
        Input.ForeColor = Enabled ? c.Text : c.TextMuted;
    }

    /// <summary>Kutu dolgu rengi (salt okunurda gri).</summary>
    protected virtual Color BoxFill => (Input.ReadOnly && !LooksEditableWhenReadOnly) || !Enabled ? OndaTheme.Colors.SurfaceAlt : OndaTheme.Colors.Surface;
    /// <summary>ComboBox gibi yazılamayan ama seçilebilen kontroller true döner.</summary>
    protected virtual bool LooksEditableWhenReadOnly => false;

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool ch = ClearVisible && ClearRect.Contains(e.Location);
        bool dh = DropButtonWidth > 0 && DropRect.Contains(e.Location);
        if (ch != _clearHover || dh != _dropHover) { _clearHover = ch; _dropHover = dh; Invalidate(); }
        Cursor = ch || dh || LooksEditableWhenReadOnly ? Cursors.Hand : Cursors.IBeam;
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _clearHover = _dropHover = false;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;
        if (ClearVisible && ClearRect.Contains(e.Location)) { Clear(); Input.Focus(); return; }
        if (DropButtonWidth > 0 && DropRect.Contains(e.Location)) { Input.Focus(); OnDropButtonClick(); return; }
        if (BoxRect.Contains(e.Location)) OnBoxClick();
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        bool active = IsActive;

        if (_label.Length > 0)
        {
            var lr = new Rectangle(0, 0, Width, LabelH - Dpi(4));
            Gfx.Text(g, _label, OndaTheme.FontSemibold, lr, c.Text);
            if (_required)
            {
                int w = Gfx.Measure(_label, OndaTheme.FontSemibold).Width;
                Gfx.Text(g, " *", OndaTheme.FontSemibold, new Rectangle(w, 0, Dpi(20), LabelH - Dpi(4)), c.Danger);
            }
        }

        var box = new RectangleF(0, BoxTop, Width, BoxH);
        float rad = Dpi((float)OndaTheme.Radius);
        Gfx.FillRound(g, BoxFill, box, rad);
        var border = HasError ? c.Danger : active ? c.Primary : ColorX.Blend(c.Border, c.BorderStrong, HoverT);
        Gfx.DrawRound(g, border, box, rad, Dpi(active || HasError ? 1.6f : 1f));

        if (_icon.Length > 0)
            Gfx.Text(g, _icon, OndaTheme.IconFont, new Rectangle(PadX - Dpi(4), BoxTop, IconW, BoxH), active ? c.Primary : c.TextMuted, Gfx.Center);

        int sw = SuffixW;
        if (sw > 0)
            Gfx.Text(g, _suffix, Font, new Rectangle(Width - DropButtonWidth - sw, BoxTop, sw - Dpi(6), BoxH), c.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (ClearVisible)
        {
            var cr = ClearRect;
            if (_clearHover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), new RectangleF(cr.X + Dpi(3), cr.Y + Dpi(7), cr.Width - Dpi(6), cr.Height - Dpi(14)), Dpi(5f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, cr, _clearHover ? c.Text : c.TextMuted, Gfx.Center);
        }

        if (DropButtonWidth > 0)
        {
            var dr = DropRect;
            using (var p = new Pen(ColorX.Alpha(c.Border, 200))) g.DrawLine(p, dr.X, dr.Y + Dpi(8), dr.X, dr.Bottom - Dpi(8));
            if (_dropHover) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 22), new RectangleF(dr.X + Dpi(3), dr.Y + Dpi(4), dr.Width - Dpi(7), dr.Height - Dpi(8)), rad - Dpi(2f));
            Gfx.Text(g, DropGlyph, OndaTheme.IconFontSmall, dr, active || _dropHover ? c.Primary : c.TextMuted, Gfx.Center);
        }

        if (!_compact)
        {
            string help = HasError ? _error : _helper;
            if (help.Length > 0)
            {
                if (HasError)
                {
                    Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(Dpi(1), BoxTop + BoxH, Dpi(14), HelpH), c.Danger, Gfx.Center);
                    Gfx.Text(g, help, OndaTheme.FontSmall, new Rectangle(Dpi(18), BoxTop + BoxH, Width - Dpi(18), HelpH), c.Danger);
                }
                else Gfx.Text(g, help, OndaTheme.FontSmall, new Rectangle(Dpi(2), BoxTop + BoxH, Width - Dpi(2), HelpH), c.TextMuted);
            }
        }
    }
}

public sealed class OndaValidateEventArgs(string value) : EventArgs
{
    public string Value { get; } = value;
    /// <summary>Boş bırakılırsa geçerli sayılır.</summary>
    public string? Error { get; set; }
}
