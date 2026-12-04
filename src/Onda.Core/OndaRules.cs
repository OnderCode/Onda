using System.Linq;
using System.Text.RegularExpressions;

namespace Onda;

/// <summary>
/// Türkiye'ye özgü doğrulama ve normalleştirme kuralları: TCKN, VKN, IBAN, telefon, e-posta.
/// Arayüzden bağımsızdır; WinForms'ta <c>OndaValidate</c>, Blazor'da form alanları bunu kullanır.
/// </summary>
public static class OndaRules
{
    static readonly Regex MailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Yalnız rakamları bırakır.</summary>
    public static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    /// <summary>T.C. Kimlik No: 11 hane, ilk hane 0 olamaz, 10. ve 11. hane kontrol algoritması.</summary>
    public static bool Tckn(string? s)
    {
        s = (s ?? "").Trim();
        if (s.Length != 11 || !s.All(IsAsciiDigit) || s[0] == '0') return false;
        var d = s.Select(ch => ch - '0').ToArray();
        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        if (((odd * 7 - even) % 10 + 10) % 10 != d[9]) return false;
        return d.Take(10).Sum() % 10 == d[10];
    }

    /// <summary>Vergi Kimlik No: 10 hane, GİB kontrol algoritması.</summary>
    public static bool Vkn(string? s)
    {
        s = (s ?? "").Trim();
        if (s.Length != 10 || !s.All(IsAsciiDigit)) return false;
        var d = s.Select(ch => ch - '0').ToArray();
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int tmp = (d[i] + 9 - i) % 10;
            int v = tmp * (1 << (9 - i)) % 9;
            if (tmp != 0 && v == 0) v = 9;
            sum += v;
        }
        return (10 - sum % 10) % 10 == d[9];
    }

    /// <summary>IBAN'ı boşluksuz, büyük harfli hale getirir.</summary>
    public static string CompactIban(string? s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    /// <summary>IBAN: ISO 13616 mod-97 kontrolü (TR için 26 karakter).</summary>
    public static bool Iban(string? s)
    {
        var x = CompactIban(s);
        if (x.Length < 15 || x.Length > 34 || !IsAsciiLetter(x[0]) || !IsAsciiLetter(x[1])) return false;
        if (x.StartsWith("TR", System.StringComparison.Ordinal) && x.Length != 26) return false;
        int m = 0;
        foreach (char ch in x.Substring(4) + x.Substring(0, 4))
        {
            if (ch >= '0' && ch <= '9') m = (m * 10 + (ch - '0')) % 97;
            else if (ch >= 'A' && ch <= 'Z') m = (m * 100 + (ch - 'A' + 10)) % 97;
            else return false;
        }
        return m == 1;
    }

    /// <summary>IBAN'ı dörder karakterlik gruplara böler: TR33 0006 1005 …</summary>
    public static string FormatIban(string? s)
    {
        var x = CompactIban(s);
        return string.Join(" ", Enumerable.Range(0, (x.Length + 3) / 4).Select(i => x.Substring(i * 4, System.Math.Min(4, x.Length - i * 4))));
    }

    /// <summary>Telefonu 10 haneye indirger (başındaki 0 / 90 atılır).</summary>
    public static string PhoneDigits(string? s)
    {
        var d = Digits(s);
        if (d.Length == 12 && d.StartsWith("90", System.StringComparison.Ordinal)) d = d.Substring(2);
        if (d.Length == 11 && d[0] == '0') d = d.Substring(1);
        return d;
    }

    /// <summary>Türkiye telefon numarası: 10 hane, alan kodu 2–5 ile başlar.</summary>
    public static bool Phone(string? s)
    {
        var d = PhoneDigits(s);
        return d.Length == 10 && d[0] >= '2' && d[0] <= '5';
    }

    /// <summary>0 (532) 123 45 67 biçimi; geçersizse dokunmaz.</summary>
    public static string FormatPhone(string? s)
    {
        var d = PhoneDigits(s);
        return d.Length == 10
            ? "0 (" + d.Substring(0, 3) + ") " + d.Substring(3, 3) + " " + d.Substring(6, 2) + " " + d.Substring(8)
            : s ?? "";
    }

    /// <summary>E-posta adresi biçimini denetler (baştaki/sondaki boşluklar yok sayılır; null geçersizdir).</summary>
    public static bool Email(string? s) => MailRx.IsMatch((s ?? "").Trim());

    static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';
    static bool IsAsciiLetter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
}
