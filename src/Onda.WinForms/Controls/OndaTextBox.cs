using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>OndaTextBox'ın giriş türü.</summary>
public enum OndaInputKind
{
    /// <summary>Serbest metin.</summary>
    Text,
    /// <summary>Parola: yazı gizlenir, göster/gizle düğmesi çıkar.</summary>
    Password,
    /// <summary>Tam sayı.</summary>
    Integer,
    /// <summary>Ondalıklı sayı.</summary>
    Decimal,
    /// <summary>Tutar: sağa yaslı, ₺ eki, iki ondalık.</summary>
    Money,
    /// <summary>T.C. Kimlik No (11 hane, algoritma kontrolü).</summary>
    Tckn,
    /// <summary>Vergi Kimlik No (10 hane, algoritma kontrolü).</summary>
    Vkn,
    /// <summary>IBAN (büyük harf, mod-97 kontrolü).</summary>
    Iban,
    /// <summary>Türkiye telefon numarası.</summary>
    Phone,
    /// <summary>E-posta adresi.</summary>
    Email,
}

/// <summary>
/// Akıllı giriş kutusu: türe göre (TCKN, VKN, IBAN, telefon, e-posta, tutar…)
/// tuş filtresi, otomatik biçimlendirme ve doğrulama. Parolada göster/gizle düğmesi.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaTextBox))]
public class OndaTextBox : OndaInputBase
{
    OndaInputKind _kind = OndaInputKind.Text;
    bool _reveal, _multiline, _showCounter;
    int _minLines = 3, _appliedMax = 32767;
    string _maskText = "";
    OndaMask _mask = new("");
    bool _maskBusy;

    /// <summary>Metin kutusu oluşturur.</summary>
    public OndaTextBox()
    {
        Input.HandleCreated += (_, _) => ApplyScrollBarTheme();
    }

    /// <summary>Giriş türü; tuş filtresini, biçimlendirmeyi ve doğrulamayı belirler.</summary>
    [Category("Onda"), DefaultValue(OndaInputKind.Text)]
    public OndaInputKind Kind { get => _kind; set { _kind = value; ApplyKind(); } }

    /// <summary>
    /// Çok satırlı metin (açıklama, not). Yalnız <see cref="OndaInputKind.Text"/> türünde etkilidir; açıkken Enter yeni satır ekler,
    /// Ctrl+Enter formun AcceptButton'ını tıklar, yükseklik serbestçe ayarlanır.
    /// </summary>
    [Category("Onda"), DefaultValue(false), Description("Çok satırlı metin; yalnız Text türünde etkilidir.")]
    public bool Multiline { get => _multiline; set { if (_multiline == value) return; _multiline = value; ApplyMultiline(); } }

    /// <summary>Çok satırlı kipte etkin mi (<see cref="Multiline"/> açık ve tür Text).</summary>
    [Browsable(false)]
    public bool IsMultiline => _multiline && _kind == OndaInputKind.Text;

    /// <summary>Çok satırlı kipte tercih edilen (en az) görünür satır sayısı; yükseklik buradan hesaplanır.</summary>
    [Category("Onda"), DefaultValue(3), Description("Çok satırlı kipte tercih edilen satır sayısı.")]
    public int MinLines
    {
        get => _minLines;
        set { value = Math.Max(1, value); if (_minLines == value) return; _minLines = value; if (IsMultiline) { FitHeight(); LayoutInput(); Invalidate(); } }
    }

    /// <summary>Sağ altta "12/200" gibi yazı sayacı gösterir (<see cref="OndaInputBase.MaxLength"/> sınırlıysa).</summary>
    [Category("Onda"), DefaultValue(false), Description("Sağ altta yazı sayacı (MaxLength verilmişse).")]
    public bool ShowCounter { get => _showCounter; set { _showCounter = value; Invalidate(); } }

    /// <summary>
    /// Giriş maskesi: <c>0</c> rakam, <c>9</c> isteğe bağlı rakam, <c>L</c> harf, <c>A</c> harf/rakam, <c>\</c> sonrakini sabit yapar,
    /// diğerleri sabittir. Yalnız <see cref="OndaInputKind.Text"/> türünde etkilidir. Bkz. <see cref="OndaMask"/>.
    /// </summary>
    [Category("Onda"), DefaultValue(""), Description("Giriş maskesi. 0 rakam, 9 isteğe bağlı rakam, L harf, A harf/rakam. Örn: 00.00.0000")]
    public string Mask
    {
        get => _maskText;
        set
        {
            _maskText = value ?? "";
            _mask = new OndaMask(_maskText);
            if (MaskActive) ReapplyMask();
            Invalidate();
        }
    }

    bool MaskActive => _kind == OndaInputKind.Text && !_mask.IsEmpty;

    /// <summary>Maske etkinse zorunlu yerlerin hepsi dolu mu (maske yoksa true).</summary>
    [Browsable(false)]
    public bool MaskCompleted => !MaskActive || _mask.IsComplete(Text);

    /// <summary>Sayısal türlerde değer (Money, Decimal, Integer). Geçersizse null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? Number
    {
        get => decimal.TryParse(Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v) ? v : null;
        set => Text = value is null ? "" : _kind == OndaInputKind.Money ? value.Value.ToString("N2") : value.Value.ToString(CultureInfo.CurrentCulture);
    }

    /// <summary>Kaydetmeye hazır sade değer: IBAN boşluksuz, telefon 10 hane, diğerleri kırpılmış.</summary>
    [Browsable(false)]
    public string CleanText => _kind switch
    {
        OndaInputKind.Iban => OndaValidate.CompactIban(Text),
        OndaInputKind.Phone => OndaValidate.PhoneDigits(Text),
        OndaInputKind.Text when MaskActive => _mask.Strip(Text),
        _ => Text.Trim(),
    };

    protected override string? GetError(string t) => _kind switch
    {
        OndaInputKind.Tckn => OndaValidate.Tckn(t) ? null : OndaStrings.Current.InvalidTckn,
        OndaInputKind.Vkn => OndaValidate.Vkn(t) ? null : OndaStrings.Current.InvalidVkn,
        OndaInputKind.Iban => OndaValidate.Iban(t) ? null : OndaStrings.Current.InvalidIban,
        OndaInputKind.Phone => OndaValidate.Phone(t) ? null : OndaStrings.Current.InvalidPhone,
        OndaInputKind.Email => OndaValidate.Email(t) ? null : OndaStrings.Current.InvalidEmail,
        OndaInputKind.Text when MaskActive => _mask.IsComplete(Text) ? null : OndaStrings.Current.MaskIncomplete,
        OndaInputKind.Integer => long.TryParse(t, out _) ? null : OndaStrings.Current.InvalidInteger,
        OndaInputKind.Decimal or OndaInputKind.Money => Number is null ? OndaStrings.Current.InvalidNumber : null,
        _ => null,
    };

    // Parolada göz düğmesi
    protected override int DropButtonWidth => _kind == OndaInputKind.Password ? Dpi(36) : 0;
    protected override string DropGlyph => _reveal ? "" : "";
    protected override void OnDropButtonClick()
    {
        _reveal = !_reveal;
        Input.UseSystemPasswordChar = !_reveal;
        Invalidate();
    }

    void ApplyKind()
    {
        _reveal = false;
        Input.UseSystemPasswordChar = _kind == OndaInputKind.Password;
        int kindMax = _kind switch
        {
            OndaInputKind.Tckn => 11,
            OndaInputKind.Vkn => 10,
            OndaInputKind.Iban => 42,
            OndaInputKind.Phone => 20,
            _ => 32767,
        };
        // Metin türünde kullanıcının verdiği MaxLength ezilmesin
        if (kindMax != 32767 || Input.MaxLength == _appliedMax) Input.MaxLength = kindMax;
        _appliedMax = kindMax;
        Input.TextAlign = _kind is OndaInputKind.Integer or OndaInputKind.Decimal or OndaInputKind.Money ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        Input.CharacterCasing = _kind == OndaInputKind.Iban ? CharacterCasing.Upper : CharacterCasing.Normal;
        if (_kind == OndaInputKind.Money && Suffix.Length == 0) Suffix = "₺";
        if (_kind == OndaInputKind.Iban && Placeholder.Length == 0) Placeholder = "TR00 0000 0000 0000 0000 0000 00";
        if (_kind == OndaInputKind.Phone && Placeholder.Length == 0) Placeholder = "0 (5xx) xxx xx xx";
        if (_kind == OndaInputKind.Email && Icon.Length == 0) Icon = "";
        if (_kind == OndaInputKind.Phone && Icon.Length == 0) Icon = "";
        ApplyMultiline();
        if (MaskActive) ReapplyMask();
    }

    // ---------------- Çok satır ----------------

    private protected override int MultilineBoxH => IsMultiline ? Math.Max(Dpi(36), Input.Font.Height * _minLines + Dpi(18)) : 0;

    /// <summary>Yüksekliği tercih edilen değere getirir (çok satırda MinLines'a göre).</summary>
    void FitHeight() => Height = BoxTop + (IsMultiline ? MultilineBoxH : Dpi(Compact ? 34 : 36)) + (Compact ? 0 : Dpi(20));

    void ApplyMultiline()
    {
        bool on = IsMultiline;
        if (Input.Multiline != on)
        {
            Input.Multiline = on;
            Input.AcceptsReturn = on;
            Input.WordWrap = on;
            Input.ScrollBars = ScrollBars.None; // çubuk yalnız metin taşınca çıkar (UpdateScrollNeed)
        }
        FitHeight();
        LayoutInput();
        UpdateScrollNeed();
        ApplyScrollBarTheme();
        Invalidate();
    }

    // Dikey kaydırma çubuğu yalnız metin kutuya sığmadığında görünür (boş kutuda devre dışı çubuk durmasın)
    void UpdateScrollNeed()
    {
        if (!IsMultiline || !Input.IsHandleCreated) return;
        // pencereye eşzamanlı mesaj gönderir: başka iş parçacığından (ör. tema olayı) çağrılırsa kilitlenebilir
        if (Input.InvokeRequired) { try { Input.BeginInvoke(new Action(UpdateScrollNeed)); } catch (InvalidOperationException) { } return; }
        int lines = Input.TextLength == 0 ? 1 : Input.GetLineFromCharIndex(Input.TextLength) + 1;
        bool need = lines * Input.Font.Height > Input.ClientSize.Height - 2;
        var want = need ? ScrollBars.Vertical : ScrollBars.None;
        if (Input.ScrollBars == want) return;
        int start = Input.SelectionStart, len = Input.SelectionLength;
        Input.ScrollBars = want;
        Input.Select(start, len);
        Input.ScrollToCaret();
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateScrollNeed(); }

    protected override void OnThemeChanged() { base.OnThemeChanged(); ApplyScrollBarTheme(); }

    // Koyu temada kaydırma çubuğu da koyu olsun (OndaPanel ile aynı yol)
    void ApplyScrollBarTheme()
    {
        if (!IsMultiline || !Input.IsHandleCreated) return;
        // SetWindowTheme pencereye eşzamanlı mesaj gönderir: başka iş parçacığından çağrılırsa kilitlenebilir; yalnız kendi iş parçacığında
        if (Input.InvokeRequired) { try { Input.BeginInvoke(new Action(ApplyScrollBarTheme)); } catch (InvalidOperationException) { } return; }
        try { SetWindowTheme(Input.Handle, OndaTheme.Mode == OndaThemeMode.Dark ? "DarkMode_Explorer" : "Explorer", null); }
        catch (EntryPointNotFoundException) { }
        catch (DllNotFoundException) { }
    }

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (IsMultiline && e.KeyCode == Keys.Enter)
        {
            // Enter yeni satır; Ctrl+Enter formun varsayılan düğmesine gider
            if (e.Control && !e.Alt && FindForm()?.AcceptButton is { } btn) { e.SuppressKeyPress = e.Handled = true; btn.PerformClick(); }
            return;
        }
        if (MaskActive && !e.Control && !e.Alt && e.KeyCode is Keys.Back or Keys.Delete && Input.SelectionLength == 0)
        {
            int caret = Input.SelectionStart;
            string next = e.KeyCode == Keys.Back ? _mask.Backspace(Input.Text, ref caret) : _mask.DeleteForward(Input.Text, ref caret);
            SetMasked(next, caret);
            e.SuppressKeyPress = e.Handled = true;
            return;
        }
        base.OnInputKeyDown(e);
    }

    // ---------------- Sayaç ----------------

    bool CounterVisible => _showCounter && !Compact && Input.MaxLength < 32767;
    string CounterText => Input.TextLength + "/" + Input.MaxLength;
    private protected override int HelpRightReserve => CounterVisible ? Gfx.Measure(CounterText, OndaTheme.FontSmall).Width + Dpi(10) : 0;

    private protected override void PaintExtras(Graphics g)
    {
        if (!CounterVisible) return;
        var c = C;
        var color = Input.TextLength >= Input.MaxLength ? c.Danger : c.TextMuted;
        Gfx.Text(g, CounterText, OndaTheme.FontSmall, RtlRect(new Rectangle(0, BoxTop + BoxH, Width - Dpi(2), Dpi(20))), color,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    // ---------------- Maske ----------------

    void SetMasked(string text, int caret)
    {
        _maskBusy = true;
        try
        {
            if (Input.Text != text) Input.Text = text;
            Input.SelectionStart = Math.Min(caret, Input.TextLength);
            Input.SelectionLength = 0;
        }
        finally { _maskBusy = false; }
    }

    void ReapplyMask()
    {
        string t = Input.Text;
        string m = _mask.Apply(t, Math.Min(Input.SelectionStart, t.Length), out int caret);
        if (m != t || Input.SelectionStart != caret) SetMasked(m, caret);
    }

    protected override void OnInputTextChanged()
    {
        if (CounterVisible) Invalidate();
        UpdateScrollNeed();
        // yapıştırma, seçili metni silme vb. yollarla gelen değişiklik de maskeye süzülür
        if (MaskActive && !_maskBusy) ReapplyMask();
    }

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char ch = e.KeyChar;
        if (char.IsControl(ch)) return;
        if (MaskActive)
        {
            e.Handled = true;
            string before = Input.Text;
            string next = _mask.Replace(before, Input.SelectionStart, Input.SelectionLength, ch.ToString(), out int caret);
            if (next == before && Input.SelectionLength == 0 && Input.SelectionStart == caret) { System.Media.SystemSounds.Beep.Play(); return; }
            SetMasked(next, caret);
            return;
        }
        string sep = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        string t = Input.Text;
        bool minusOk = Input.SelectionStart == 0 && !t.Contains('-');

        if ((_kind is OndaInputKind.Decimal or OndaInputKind.Money) && (ch == '.' || ch == ','))
            e.KeyChar = ch = sep[0]; // numpad noktası da virgül de ondalık ayırıcı olsun

        bool ok = _kind switch
        {
            OndaInputKind.Integer => char.IsDigit(ch) || (ch == '-' && minusOk),
            OndaInputKind.Decimal or OndaInputKind.Money => char.IsDigit(ch) || (ch == sep[0] && !t.Contains(sep)) || (ch == '-' && minusOk),
            OndaInputKind.Tckn or OndaInputKind.Vkn => char.IsDigit(ch),
            OndaInputKind.Phone => char.IsDigit(ch) || ch is ' ' or '(' or ')' or '+' or '-',
            OndaInputKind.Iban => char.IsLetterOrDigit(ch) || ch == ' ',
            _ => true,
        };
        if (!ok) { e.Handled = true; System.Media.SystemSounds.Beep.Play(); }
    }

    protected override void OnInputEnter()
    {
        // Tutar alanına girince binlik ayırıcıları kaldır, düzenlemesi kolay olsun
        if (_kind == OndaInputKind.Money && Number is { } v) Input.Text = v.ToString("0.##", CultureInfo.CurrentCulture);
        base.OnInputEnter();
    }

    protected override void OnInputLeave()
    {
        Normalize();
        base.OnInputLeave();
    }

    void Normalize()
    {
        string t = Text.Trim();
        if (t.Length == 0) return;
        switch (_kind)
        {
            case OndaInputKind.Money when Number is { } v: Input.Text = v.ToString("N2"); break;
            case OndaInputKind.Iban: Input.Text = OndaValidate.FormatIban(t); break;
            case OndaInputKind.Phone when OndaValidate.Phone(t): Input.Text = OndaValidate.FormatPhone(t); break;
            case OndaInputKind.Email: Input.Text = t.ToLowerInvariant(); break;
            case OndaInputKind.Text when MaskActive: break;
            default: if (t != Text && _kind != OndaInputKind.Password) Input.Text = t; break;
        }
    }
}
