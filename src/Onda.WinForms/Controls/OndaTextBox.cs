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
public class OndaTextBox : OndaInputBase
{
    OndaInputKind _kind = OndaInputKind.Text;
    bool _reveal;

    /// <summary>Giriş türü; tuş filtresini, biçimlendirmeyi ve doğrulamayı belirler.</summary>
    [Category("Onda"), DefaultValue(OndaInputKind.Text)]
    public OndaInputKind Kind { get => _kind; set { _kind = value; ApplyKind(); } }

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
        _ => Text.Trim(),
    };

    protected override string? GetError(string t) => _kind switch
    {
        OndaInputKind.Tckn => OndaValidate.Tckn(t) ? null : OndaStrings.Current.InvalidTckn,
        OndaInputKind.Vkn => OndaValidate.Vkn(t) ? null : OndaStrings.Current.InvalidVkn,
        OndaInputKind.Iban => OndaValidate.Iban(t) ? null : OndaStrings.Current.InvalidIban,
        OndaInputKind.Phone => OndaValidate.Phone(t) ? null : OndaStrings.Current.InvalidPhone,
        OndaInputKind.Email => OndaValidate.Email(t) ? null : OndaStrings.Current.InvalidEmail,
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
        Input.MaxLength = _kind switch
        {
            OndaInputKind.Tckn => 11,
            OndaInputKind.Vkn => 10,
            OndaInputKind.Iban => 42,
            OndaInputKind.Phone => 20,
            _ => 32767,
        };
        Input.TextAlign = _kind is OndaInputKind.Integer or OndaInputKind.Decimal or OndaInputKind.Money ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        Input.CharacterCasing = _kind == OndaInputKind.Iban ? CharacterCasing.Upper : CharacterCasing.Normal;
        if (_kind == OndaInputKind.Money && Suffix.Length == 0) Suffix = "₺";
        if (_kind == OndaInputKind.Iban && Placeholder.Length == 0) Placeholder = "TR00 0000 0000 0000 0000 0000 00";
        if (_kind == OndaInputKind.Phone && Placeholder.Length == 0) Placeholder = "0 (5xx) xxx xx xx";
        if (_kind == OndaInputKind.Email && Icon.Length == 0) Icon = "";
        if (_kind == OndaInputKind.Phone && Icon.Length == 0) Icon = "";
        LayoutInput();
        Invalidate();
    }

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char ch = e.KeyChar;
        if (char.IsControl(ch)) return;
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
            default: if (t != Text && _kind != OndaInputKind.Password) Input.Text = t; break;
        }
    }
}
