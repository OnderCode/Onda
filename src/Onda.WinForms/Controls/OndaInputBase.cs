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
    bool _required, _compact, _showClear, _clearHover, _dropHover, _errHover;

    // Hareket: odak halkası, hata satırı girişi, "sallanma" (kendi zamanlayıcısı: türeyenlerin OnAnimate'ine bağlı değil)
    readonly Tween _focusT = new(), _errT = new(), _shakeT = new();
    System.Windows.Forms.Timer? _motionClock;
    bool _hadError;

    /// <summary>0..1 odak halkası değeri.</summary>
    internal float FocusValue => _focusT.Value;
    internal float ErrorValue => _errT.Value;
    internal float ShakeOffset => _shakeT.Done ? 0f : OndaMotion.Shake(_shakeT.Value, Dpi(5f));

    /// <summary>Kutuyu kısa süre yatay sallar (hatalı gönderimde dikkat çekmek için).</summary>
    public void Shake()
    {
        if (!OndaMotion.On || !IsHandleCreated || !Visible) return;
        _shakeT.Snap(0f);
        _shakeT.To(1f, 300, OndaMotion.Linear);
        StartMotion();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _motionClock?.Dispose(); _motionClock = null; }
        base.Dispose(disposing);
    }

    void StartMotion()
    {
        if (!IsHandleCreated) return;
        _motionClock ??= NewClock();
        if (!_motionClock.Enabled) _motionClock.Start();
    }

    System.Windows.Forms.Timer NewClock()
    {
        var t = new System.Windows.Forms.Timer { Interval = 15 };
        t.Tick += (_, _) => StepMotion(OndaMotion.FrameMs);
        return t;
    }

    /// <summary>Bir hareket karesi (zamanlayıcı çağırır; testler doğrudan çağırabilir).</summary>
    internal void StepMotion(int ms)
    {
        if (IsDisposed) { _motionClock?.Stop(); return; }
        SyncMotionTargets();
        bool more = _focusT.Advance(ms);
        more |= _errT.Advance(ms);
        more |= _shakeT.Advance(ms);
        Invalidate();
        if (!more) _motionClock?.Stop();
    }

    /// <summary>Odak ve hata durumuna göre geçişlerin hedeflerini günceller.</summary>
    internal void SyncMotionTargets()
    {
        float ft = IsActive ? 1f : 0f;
        if (_focusT.Target != ft) _focusT.To(ft, 170, OndaMotion.EaseOut);
        if (HasError != _hadError)
        {
            _hadError = HasError;
            if (_hadError) { _errT.Snap(0f); _errT.To(1f, 190, OndaMotion.EaseOut); }
            else _errT.Snap(0f);
        }
    }

    Color Backdrop()
    {
        for (Control? p = Parent; p != null; p = p.Parent)
        {
            if (p is OndaCard) return C.Surface;
            if (p.BackColor.A == 255) return p.BackColor;
        }
        return C.Background;
    }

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
        Input.GotFocus += (_, _) => { OnInputEnter(); SyncMotionTargets(); StartMotion(); Invalidate(); };
        Input.LostFocus += (_, _) => { OnInputLeave(); SyncMotionTargets(); StartMotion(); Invalidate(); };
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

        // EM_SETCUEBANNER çok satırlı kutuda çalışmaz: ipucunu kendimiz sol üste çizeriz
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0xF && Multiline && TextLength == 0 && Cue.Length > 0)
            {
                using var g = Graphics.FromHwnd(Handle);
                TextRenderer.DrawText(g, Cue, Font, new Rectangle(0, 0, Width, Height), OndaTheme.Colors.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }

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

    /// <summary>Kutunun üstündeki başlık.</summary>
    [Category("Onda"), DefaultValue(""), Description("Kutunun üstündeki başlık.")]
    public string Label { get => _label; set { Refit(() => _label = value ?? ""); SyncA11y(); LayoutInput(); Invalidate(); } }

    /// <summary>Kutu boşken görünen silik ipucu yazısı.</summary>
    [Category("Onda"), Description("Kutu boşken görünen silik yazı.")]
    public string Placeholder { get => GetPlaceholder(Input); set { SetPlaceholder(Input, value ?? ""); SyncA11y(); } }

    /// <summary>Bu kontrolün kendi varsayılan ipucu (tarih biçimi, "Seçin" gibi; dil metinlerinden gelir).</summary>
    private protected virtual string DefaultPlaceholder => "";

    // Varsayılan ipucu dil metninden gelir: tasarımcı yazarsa uygulama İngilizceye geçince Türkçe kalırdı
    bool ShouldSerializePlaceholder() => Placeholder != DefaultPlaceholder;
    void ResetPlaceholder() => Placeholder = DefaultPlaceholder;

    /// <summary>Kutunun altındaki açıklama; hata yokken görünür.</summary>
    [Category("Onda"), DefaultValue(""), Description("Kutunun altındaki açıklama (hata yoksa görünür).")]
    public string HelperText { get => _helper; set { Refit(() => _helper = value ?? ""); SyncA11y(); LayoutInput(); Invalidate(); } }

    /// <summary>
    /// Kutunun altındaki açıklama/hata satırı için yer ayrılsın mı. <see cref="OndaHelpLine.Auto"/> (varsayılan):
    /// <see cref="HelperText"/> doluysa ya da alan bir <see cref="OndaFormLayout"/> içindeyse ayrılır; yoksa kontrol yalnız kutu kadardır
    /// ve hata kutunun sağında bir ikonla (üstüne gelince mesajı) gösterilir.
    /// </summary>
    [Category("Onda"), DefaultValue(OndaHelpLine.Auto), Description("Açıklama/hata satırı için yer: Auto (açıklama varsa ya da form düzeni içindeyse), Always, Never.")]
    public OndaHelpLine HelpLine { get => _helpLine; set { Refit(() => _helpLine = value); LayoutInput(); Invalidate(); } }
    OndaHelpLine _helpLine;

    /// <summary>Altta açıklama/hata satırı var mı (yer ayrılmış mı).</summary>
    bool HasHelpLine => !_compact && (_helpLine == OndaHelpLine.Always || (_helpLine == OndaHelpLine.Auto && (_helper.Length > 0 || Parent is OndaFormLayout)));
    /// <summary>Hata satırı yokken hata kutunun içinde ikonla gösterilir.</summary>
    bool InlineError => HasError && !HasHelpLine;
    int ErrW => InlineError ? Dpi(28) : 0;
    Rectangle ErrRect => RtlRect(new(Width - DropButtonWidth - SuffixW - (ClearVisible ? ClearW : 0) - ErrW, BoxTop, ErrW, BoxH));

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        Refit(() => { });
        LayoutInput();
    }

    /// <summary>Kutunun sağındaki sabit yazı (örn. ₺, kg, gün).</summary>
    [Category("Onda"), DefaultValue(""), Description("Kutunun sağındaki sabit yazı. Örn: ₺, kg, gün")]
    public string Suffix { get => _suffix; set { _suffix = value ?? ""; LayoutInput(); Invalidate(); } }

    /// <summary>Kutunun solundaki ikon glifi (örn. \uE721).</summary>
    [Category("Onda"), DefaultValue(""), Description("Kutunun solundaki ikon glifi. Örn: \\uE721 (ara)")]
    public string Icon { get => _icon; set { _icon = value ?? ""; LayoutInput(); Invalidate(); } }

    /// <summary>Zorunlu alan: boş bırakılırsa <see cref="ValidateInput"/> hata verir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Required { get => _required; set { _required = value; Invalidate(); } }

    /// <summary>Başlık ve ipucu satırı olmadan ince görünüm (araç çubukları için).</summary>
    [Category("Onda"), DefaultValue(false), Description("Başlık ve ipucu satırı olmadan ince görünüm (araç çubukları için).")]
    public bool Compact { get => _compact; set { Refit(() => _compact = value); LayoutInput(); Invalidate(); } }

    /// <summary>Yazı varken sağda temizle (x) düğmesi gösterir.</summary>
    [Category("Onda"), DefaultValue(false), Description("Yazı varken sağda temizle (x) düğmesi.")]
    public bool ShowClearButton { get => _showClear; set { _showClear = value; LayoutInput(); Invalidate(); } }

    /// <summary>Enter'a basınca odağı sonraki alana taşır (ERP alışkanlığı).</summary>
    [Category("Onda"), DefaultValue(true), Description("Enter'a basınca sonraki alana geçer (ERP alışkanlığı).")]
    public bool EnterMovesNext { get; set; } = true;

    /// <summary>Salt okunur: kullanıcı yazamaz, değer yine kopyalanabilir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public virtual bool ReadOnly { get => Input.ReadOnly; set { Input.ReadOnly = value; ApplyColors(); LayoutInput(); Invalidate(); } }

    /// <summary>Yazılabilecek en çok karakter sayısı.</summary>
    [Category("Onda"), DefaultValue(32767)]
    public int MaxLength { get => Input.MaxLength; set => Input.MaxLength = value; }

    /// <summary>Gösterilen hata metni; hata yoksa boş.</summary>
    [Browsable(false)] public string ErrorText => _error;
    /// <summary>Alanda şu an bir hata gösteriliyor mu.</summary>
    [Browsable(false)] public bool HasError => _error.Length > 0;

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [AllowNull]
    public override string Text { get => Input.Text; set => Input.Text = value ?? ""; }

    /// <summary>Odağı kutuya verir ve içindeki yazıyı seçer.</summary>
    public void FocusInput() { Input.Focus(); Input.SelectAll(); }

    /// <summary>Hata mesajını elle göstermek için (örn. sunucudan gelen hata).</summary>
    public void SetError(string? message) { _error = message ?? ""; SyncA11y(); SyncMotionTargets(); StartMotion(); LayoutInput(); Invalidate(); }

    /// <summary>Yazıyı ve gösterilen hatayı temizler.</summary>
    public virtual void Clear() { Input.Text = ""; _error = ""; SyncA11y(); LayoutInput(); Invalidate(); }

    // ---------------- Doğrulama ----------------

    /// <summary>Alanı doğrular (zorunluluk, türe özgü kural, <c>ValidateValue</c> olayı); hata varsa gösterir. Geçerliyse true döner.</summary>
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
        SyncMotionTargets();
        StartMotion();
        LayoutInput();
        Invalidate();
        if (err.Length > 0 && _required && IsEmpty) Shake();
        return err.Length == 0;
    }

    /// <summary>Alan boş mu? (Lookup'ta "seçim yok" demek.)</summary>
    protected virtual bool IsEmpty => Text.Trim().Length == 0;

    /// <summary>Türe özgü hata mesajı; geçerliyse null.</summary>
    protected virtual string? GetError(string text) => null;

    // ---------------- Türeyenler için kancalar ----------------

    protected virtual void OnInputTextChanged() { }
    /// <summary>Gövde çizildikten sonra ek çizim (örn. yazı sayacı).</summary>
    private protected virtual void PaintExtras(Graphics g) { }
    /// <summary>Yardım/hata satırının sağından ayrılan genişlik (sayaç için).</summary>
    private protected virtual int HelpRightReserve => 0;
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
    int StdBoxH => Dpi(_compact ? 34 : 36);
    /// <summary>Çok satırlı kipte kutunun en az yüksekliği (0: tek satır, yükseklik sabit).</summary>
    private protected virtual int MultilineBoxH => 0;
    /// <summary>Çok satırlı kipte kutu yüksekliği kontrol yüksekliğinden çıkar (serbest ayarlanır).</summary>
    protected int BoxH => MultilineBoxH > 0 ? Math.Max(StdBoxH, Height - BoxTop - HelpBlockH) : StdBoxH;
    int HelpBlockH => HasHelpLine ? HelpH : 0;
    int PreferredH => BoxTop + (MultilineBoxH > 0 ? MultilineBoxH : StdBoxH) + HelpBlockH;

    /// <summary>Başlık/kompakt değişince yüksekliği korur: tek satırda tercih edilene, çok satırda kutu yüksekliğini koruyarak ayarlar.</summary>
    private protected void Refit(Action change)
    {
        int box = MultilineBoxH > 0 ? BoxH : 0;
        change();
        Height = box > 0 ? BoxTop + box + HelpBlockH : PreferredH;
    }
    /// <summary>Kutunun ilk satırının alt kenarı (başlık + tek satır kutu): OndaFormLayout etiketi buna göre dikey ortalar.</summary>
    internal int LayoutBoxBottom => BoxTop + StdBoxH;
    /// <summary>Kutunun altındaki yardım/hata şeridinin yüksekliği: OndaFormLayout bunu satır aralığı yerine sayar.</summary>
    internal int LayoutHelpStrip => HelpBlockH;
    protected Rectangle BoxRect => new(0, BoxTop, Width, BoxH);
    internal override Rectangle MarkArea => BoxRect;
    Rectangle DropRect => RtlRect(new(Width - DropButtonWidth, BoxTop, DropButtonWidth, BoxH));
    int SuffixW => _suffix.Length > 0 ? Gfx.Measure(_suffix, Font).Width + Dpi(12) : 0;
    bool ClearVisible => _showClear && Input.Text.Length > 0 && !Input.ReadOnly && Enabled;
    Rectangle ClearRect => RtlRect(new(Width - DropButtonWidth - SuffixW - ClearW, BoxTop, ClearW, BoxH));

    private protected override bool SupportsRtl => true;

    protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); LayoutInput(); }

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        => base.SetBoundsCore(x, y, width, MultilineBoxH > 0 ? Math.Max(height, BoxTop + StdBoxH + HelpBlockH) : PreferredH, specified);

    protected override void OnFontChanged(EventArgs e) { Input.Font = Font; LayoutInput(); base.OnFontChanged(e); }
    protected override void OnResize(EventArgs e) { LayoutInput(); base.OnResize(e); }
    protected override void OnEnabledChanged(EventArgs e) { Input.Enabled = Enabled; ApplyColors(); base.OnEnabledChanged(e); }
    protected override void OnThemeChanged() => ApplyColors();
    protected override void OnDpiScaleChanged() { Height = PreferredH; LayoutInput(); }

    protected void LayoutInput()
    {
        int left = PadX + (_icon.Length > 0 ? IconW - Dpi(2) : 0);
        int right = DropButtonWidth + SuffixW + (ClearVisible ? ClearW : 0) + ErrW;
        if (right == 0) right = PadX;
        int w = Math.Max(Dpi(10), Width - left - right);
        // sağdan sola: ikon, ek ve düğmeler yansıdığı için iç kutu da yansır
        Rectangle ib = MultilineBoxH > 0
            ? new Rectangle(left, BoxTop + Dpi(8), w, Math.Max(Dpi(10), BoxH - Dpi(16)))
            : new Rectangle(left, BoxTop + (BoxH - Input.Height) / 2 + Dpi(1), w, Input.Height);
        ib = RtlRect(ib);
        Input.SetBounds(ib.X, ib.Y, ib.Width, ib.Height);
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
        bool eh = InlineError && ErrRect.Contains(e.Location);
        if (eh && !_errHover) OndaTooltip.Show(this, ErrRect, _error, delayMs: 150);
        else if (!eh && _errHover) OndaTooltip.Hide();
        _errHover = eh;
        Cursor = ch || dh || LooksEditableWhenReadOnly ? Cursors.Hand : Cursors.IBeam;
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _clearHover = _dropHover = false;
        if (_errHover) { _errHover = false; OndaTooltip.Hide(); }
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
        SyncMotionTargets();
        if (!_focusT.Done || !_errT.Done || !_shakeT.Done) StartMotion();
        float dx = ShakeOffset;
        if (Math.Abs(dx) < 0.01f) { PaintBody(e.Graphics); PaintFindMark(e.Graphics, BoxRect); return; }
        var st = e.Graphics.Save();
        e.Graphics.TranslateTransform(dx, 0);
        PaintBody(e.Graphics);
        e.Graphics.Restore(st);
    }

    void PaintBody(Graphics g)
    {
        g.Smooth();
        var c = C;
        bool active = IsActive;
        float ft = _focusT.Value;

        if (_label.Length > 0)
        {
            var lr = new Rectangle(0, 0, Width, LabelH - Dpi(4));
            Gfx.Text(g, _label, OndaTheme.FontSemibold, lr, c.Text);
            if (_required)
            {
                int w = Gfx.Measure(_label, OndaTheme.FontSemibold).Width;
                Gfx.Text(g, " *", OndaTheme.FontSemibold, RtlRect(new Rectangle(w, 0, Dpi(20), LabelH - Dpi(4))), c.Danger);
            }
        }

        var box = new RectangleF(0, BoxTop, Width, BoxH);
        float rad = Dpi((float)OndaTheme.Radius);
        Gfx.FillRound(g, BoxFill, box, rad);
        var border = HasError ? c.Danger : ColorX.Blend(ColorX.Blend(c.Border, c.BorderStrong, HoverT), c.Primary, ft);
        Gfx.DrawRound(g, border, box, rad, Dpi(HasError ? 1.6f : 1f + 0.6f * ft));
        if (ft > 0.01f)
        {
            // odak halkası: kenarlığın hemen içinde yumuşakça büyüyen yarı saydam bant
            var halo = RectangleF.Inflate(box, -Dpi(1.2f), -Dpi(1.2f));
            Gfx.DrawRound(g, ColorX.Alpha(HasError ? c.Danger : c.Primary, (int)(60 * ft)), halo, Math.Max(1f, rad - Dpi(1.2f)), Dpi(3f * ft));
        }

        if (_icon.Length > 0)
            Gfx.Text(g, _icon, OndaTheme.IconFont, RtlRect(new Rectangle(PadX - Dpi(4), BoxTop, IconW, BoxH)), active ? c.Primary : c.TextMuted, Gfx.Center);

        int sw = SuffixW;
        if (sw > 0)
            Gfx.Text(g, _suffix, Font, RtlRect(new Rectangle(Width - DropButtonWidth - sw, BoxTop, sw - Dpi(6), BoxH)), c.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (ClearVisible)
        {
            var cr = ClearRect;
            if (_clearHover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), new RectangleF(cr.X + Dpi(3), cr.Y + Dpi(7), cr.Width - Dpi(6), cr.Height - Dpi(14)), Dpi(5f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, cr, _clearHover ? c.Text : c.TextMuted, Gfx.Center);
        }

        if (DropButtonWidth > 0)
        {
            var dr = DropRect;
            int divX = IsRtl ? dr.Right - 1 : dr.X;
            using (var p = new Pen(ColorX.Alpha(c.Border, 200))) g.DrawLine(p, divX, dr.Y + Dpi(8), divX, dr.Bottom - Dpi(8));
            if (_dropHover) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 22), new RectangleF(dr.X + Dpi(3), dr.Y + Dpi(4), dr.Width - Dpi(7), dr.Height - Dpi(8)), rad - Dpi(2f));
            Gfx.Text(g, DropGlyph, OndaTheme.IconFontSmall, dr, active || _dropHover ? c.Primary : c.TextMuted, Gfx.Center);
        }

        if (InlineError)
        {
            float et = _errT.Value;
            Gfx.Text(g, "", OndaTheme.IconFontSmall, ErrRect, ColorX.Blend(BoxFill, c.Danger, et), Gfx.Center);
        }
        if (HasHelpLine)
        {
            string help = HasError ? _error : _helper;
            if (help.Length > 0)
            {
                if (HasError)
                {
                    // hata satırı aşağı kayarak + belirerek girer (kutunun altından çıkıyormuş gibi kırpılır)
                    float et = _errT.Value;
                    int ey = (int)Math.Round(-(1f - et) * Dpi(8f));
                    var errColor = ColorX.Blend(Backdrop(), c.Danger, et);
                    var saved = g.Save();
                    g.SetClip(new Rectangle(0, BoxTop + BoxH, Width, HelpH));
                    Gfx.Text(g, "", OndaTheme.IconFontSmall, RtlRect(new Rectangle(Dpi(1), BoxTop + BoxH + ey, Dpi(14), HelpH)), errColor, Gfx.Center);
                    Gfx.Text(g, help, OndaTheme.FontSmall, RtlRect(new Rectangle(Dpi(18), BoxTop + BoxH + ey, Width - Dpi(18) - HelpRightReserve, HelpH)), errColor);
                    g.Restore(saved);
                }
                else Gfx.Text(g, help, OndaTheme.FontSmall, RtlRect(new Rectangle(Dpi(2), BoxTop + BoxH, Width - Dpi(2) - HelpRightReserve, HelpH)), c.TextMuted);
            }
        }
        PaintExtras(g);
    }
}

public sealed class OndaValidateEventArgs(string value) : EventArgs
{
    public string Value { get; } = value;
    /// <summary>Boş bırakılırsa geçerli sayılır.</summary>
    public string? Error { get; set; }
}

/// <summary>Giriş alanının altındaki açıklama/hata satırı için yer ayırma biçimi.</summary>
public enum OndaHelpLine
{
    /// <summary>Açıklama (HelperText) varsa ya da alan bir OndaFormLayout içindeyse yer ayrılır; yoksa hata kutunun içinde ikonla gösterilir.</summary>
    Auto,
    /// <summary>Her zaman yer ayrılır (hata metni kutunun altında görünür).</summary>
    Always,
    /// <summary>Hiç yer ayrılmaz; hata kutunun içinde ikonla gösterilir.</summary>
    Never,
}
