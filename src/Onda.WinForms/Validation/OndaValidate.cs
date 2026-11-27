using System.Text.RegularExpressions;

namespace Onda;

/// <summary>Türkiye'ye özgü doğrulamalar (TCKN, VKN, IBAN, telefon) ve form geneli doğrulama.</summary>
public static class OndaValidate
{
    static readonly Regex MailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);

    public static string Digits(string s) => new(s.Where(char.IsDigit).ToArray());

    /// <summary>T.C. Kimlik No: 11 hane, 10. ve 11. hane kontrol algoritması.</summary>
    public static bool Tckn(string s)
    {
        s = s.Trim();
        if (s.Length != 11 || !s.All(char.IsDigit) || s[0] == '0') return false;
        var d = s.Select(ch => ch - '0').ToArray();
        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        if (((odd * 7 - even) % 10 + 10) % 10 != d[9]) return false;
        return d.Take(10).Sum() % 10 == d[10];
    }

    /// <summary>Vergi Kimlik No: 10 hane, GİB kontrol algoritması.</summary>
    public static bool Vkn(string s)
    {
        s = s.Trim();
        if (s.Length != 10 || !s.All(char.IsDigit)) return false;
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

    public static string CompactIban(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    /// <summary>IBAN: ISO 13616 mod-97 kontrolü (TR için 26 karakter).</summary>
    public static bool Iban(string s)
    {
        var x = CompactIban(s);
        if (x.Length < 15 || x.Length > 34 || !char.IsLetter(x[0]) || !char.IsLetter(x[1])) return false;
        if (x.StartsWith("TR") && x.Length != 26) return false;
        int m = 0;
        foreach (char ch in x[4..] + x[..4])
        {
            if (ch is >= '0' and <= '9') m = (m * 10 + (ch - '0')) % 97;
            else if (ch is >= 'A' and <= 'Z') m = (m * 100 + (ch - 'A' + 10)) % 97;
            else return false;
        }
        return m == 1;
    }

    public static string FormatIban(string s)
    {
        var x = CompactIban(s);
        return string.Join(" ", Enumerable.Range(0, (x.Length + 3) / 4).Select(i => x.Substring(i * 4, Math.Min(4, x.Length - i * 4))));
    }

    /// <summary>Telefonu 10 haneye indirger (başındaki 0 / 90 atılır).</summary>
    public static string PhoneDigits(string s)
    {
        var d = Digits(s);
        if (d.Length == 12 && d.StartsWith("90")) d = d[2..];
        if (d.Length == 11 && d.StartsWith('0')) d = d[1..];
        return d;
    }

    public static bool Phone(string s)
    {
        var d = PhoneDigits(s);
        return d.Length == 10 && d[0] is >= '2' and <= '5';
    }

    public static string FormatPhone(string s)
    {
        var d = PhoneDigits(s);
        return d.Length == 10 ? $"0 ({d[..3]}) {d[3..6]} {d[6..8]} {d[8..]}" : s;
    }

    public static bool Email(string s) => MailRx.IsMatch(s.Trim());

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
        firstInvalid?.FocusInput();
        return firstInvalid is null;
    }

    public static IEnumerable<T> Descendants<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var inner in Descendants<T>(c)) yield return inner;
        }
    }
}
