namespace Onda;

/// <summary>
/// Türkiye'ye özgü doğrulamalar (TCKN, VKN, IBAN, telefon) ve form geneli doğrulama.
/// Kuralların kendisi arayüzden bağımsız <see cref="OndaRules"/>'dadır (Onda.Core); bu sınıf WinForms tarafıdır.
/// </summary>
public static class OndaValidate
{
    /// <summary>Yalnız rakamları bırakır.</summary>
    public static string Digits(string s) => OndaRules.Digits(s);

    /// <summary>T.C. Kimlik No: 11 hane, 10. ve 11. hane kontrol algoritması.</summary>
    public static bool Tckn(string s) => OndaRules.Tckn(s);

    /// <summary>Vergi Kimlik No: 10 hane, GİB kontrol algoritması.</summary>
    public static bool Vkn(string s) => OndaRules.Vkn(s);

    /// <summary>IBAN'ı boşluksuz, büyük harfli hale getirir.</summary>
    public static string CompactIban(string s) => OndaRules.CompactIban(s);

    /// <summary>IBAN: ISO 13616 mod-97 kontrolü (TR için 26 karakter).</summary>
    public static bool Iban(string s) => OndaRules.Iban(s);

    /// <summary>IBAN'ı dörder karakterlik gruplara böler.</summary>
    public static string FormatIban(string s) => OndaRules.FormatIban(s);

    /// <summary>Telefonu 10 haneye indirger (başındaki 0 / 90 atılır).</summary>
    public static string PhoneDigits(string s) => OndaRules.PhoneDigits(s);

    /// <summary>Türkiye telefon numarası: 10 hane, alan kodu 2–5 ile başlar.</summary>
    public static bool Phone(string s) => OndaRules.Phone(s);

    /// <summary>Telefonu 0 (532) 123 45 67 biçimine getirir; 10 hane değilse dokunmaz.</summary>
    public static string FormatPhone(string s) => OndaRules.FormatPhone(s);

    /// <summary>E-posta adresi biçimini denetler (kullanıcı@alan.uzantı).</summary>
    public static bool Email(string s) => OndaRules.Email(s);

    /// <summary>
    /// Kapsayıcının içindeki bütün Onda giriş alanlarını doğrular, ilk hatalı alana odaklanır.
    /// Kaydet butonunda: <c>if (!OndaValidate.All(this)) return;</c>
    /// </summary>
    public static bool All(Control root) => All(root, out _);

    /// <summary>Gizli sekmelerdeki alanlar da doğrulanır; ilk hatalı alan <paramref name="firstInvalid"/>'de döner.</summary>
    public static bool All(Control root, out OndaInputBase? firstInvalid)
    {
        firstInvalid = null;
        foreach (var input in Descendants<OndaInputBase>(root))
        {
            if (!input.Enabled) continue;
            if (!input.ValidateInput()) firstInvalid ??= input;
        }
        OndaSignaturePad? firstPad = null;
        OndaMentionBox? firstMention = null;
        foreach (var mb in Descendants<OndaMentionBox>(root))
        {
            if (!mb.Enabled || mb.ReadOnly) continue;
            if (!mb.ValidateInput()) firstMention ??= mb;
        }
        foreach (var pad in Descendants<OndaSignaturePad>(root))
        {
            if (!pad.Enabled || pad.ReadOnly) continue;
            if (!pad.ValidateInput()) firstPad ??= pad;
        }
        if (firstInvalid is not null) firstInvalid.FocusInput();
        else if (firstMention is not null) firstMention.FocusInput();
        else firstPad?.Focus();
        return firstInvalid is null && firstPad is null && firstMention is null;
    }

    /// <summary>Kapsayıcının iç içe bütün alt kontrollerinden <typeparamref name="T"/> türünde olanları sırayla döndürür.</summary>
    public static IEnumerable<T> Descendants<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var inner in Descendants<T>(c)) yield return inner;
        }
    }
}
