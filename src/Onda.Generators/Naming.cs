using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Onda.Generators;

/// <summary>Ad tabanlı akıllı varsayılanlar: başlık üretme, alan ve kolon türü tahmini.</summary>
internal static class Naming
{
    /// <summary>PascalCase adı kelimelere böler: "DogumTarihi" → [Dogum, Tarihi], "TCKNNo" → [TCKN, No].</summary>
    public static List<string> SplitWords(string name)
    {
        var words = new List<string>();
        var sb = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == '_' || c == ' ' || c == '-')
            {
                Flush();
                continue;
            }
            if (sb.Length > 0)
            {
                char prev = name[i - 1];
                bool next = i + 1 < name.Length && char.IsLower(name[i + 1]);
                bool boundary =
                    (char.IsUpper(c) && (char.IsLower(prev) || char.IsDigit(prev))) ||      // aB, 1B
                    (char.IsUpper(c) && char.IsUpper(prev) && next) ||                     // ABc → A | Bc
                    (char.IsDigit(c) && !char.IsDigit(prev)) ||                            // a1
                    (!char.IsDigit(c) && char.IsDigit(prev) && char.IsUpper(c));           // 1A
                if (boundary) Flush();
            }
            sb.Append(c);
        }
        Flush();
        return words;

        void Flush()
        {
            if (sb.Length > 0) { words.Add(sb.ToString()); sb.Clear(); }
        }
    }

    /// <summary>Özellik adından okunur başlık: "DogumTarihi" → "Dogum tarihi", "IBAN" → "IBAN", "Il" → "Il".</summary>
    public static string Humanize(string name)
    {
        var words = SplitWords(name);
        if (words.Count == 0) return name;
        var sb = new StringBuilder(words[0]);
        for (int i = 1; i < words.Count; i++)
        {
            string w = words[i];
            bool acronym = w.Length > 1 && w.All(ch => !char.IsLetter(ch) || char.IsUpper(ch));
            // tek harfli ön ek kısa çizgiyle bağlanır: "EFatura" → "E-fatura", "EPosta" → "E-posta"
            bool joined = words[i - 1].Length == 1 && char.IsLetter(words[i - 1][0]) && char.IsLetter(w[0]);
            sb.Append(joined ? '-' : ' ');
            sb.Append(acronym ? w : char.ToLowerInvariant(w[0]) + w.Substring(1));
        }
        return sb.ToString();
    }

    static string Joined(string name) => name.Replace("_", "").ToLowerInvariant();

    static bool HasWord(string name, params string[] prefixes)
    {
        foreach (var w in SplitWords(name))
        {
            string lw = w.ToLowerInvariant();
            foreach (var p in prefixes)
                if (lw == p || (p.Length >= 5 &&lw.StartsWith(p, System.StringComparison.Ordinal))) return true;
        }
        return false;
    }

    static bool JoinedContains(string name, params string[] parts)
    {
        string j = Joined(name);
        return parts.Any(p => j.Contains(p));
    }

    /// <summary>Ad para tutarı mı söylüyor (Tutar, Bakiye, Fiyat, Ücret, Maaş, Price, Amount…)?</summary>
    public static bool IsMoneyName(string name) => JoinedContains(name,
        "tutar", "bakiye", "fiyat", "ucret", "ücret", "maas", "maaş", "bedel", "borc", "borç", "alacak",
        "price", "amount", "balance", "salary", "cost");

    /// <summary>Metin özelliğinin adından alan türü tahmini (Iban, Tckn, Vkn, telefon, e-posta, parola, uzun metin).</summary>
    public static FieldKind GuessTextKind(string name)
    {
        if (JoinedContains(name, "tckn", "tckimlik", "tcno", "kimlikno")) return FieldKind.Tckn;
        if (JoinedContains(name, "vkn", "vergino", "vergikimlik", "taxno", "taxnumber", "taxid")) return FieldKind.Vkn;
        if (JoinedContains(name, "iban")) return FieldKind.Iban;
        if (JoinedContains(name, "eposta", "email", "mail")) return FieldKind.Email;
        if (HasWord(name, "telefon", "tel", "phone", "gsm", "cep", "mobile", "faks", "fax")) return FieldKind.Phone;
        if (HasWord(name, "sifre", "şifre", "parola", "password", "pwd")) return FieldKind.Password;
        if (HasWord(name, "aciklama", "açıklama", "not", "notlar", "notu", "adres", "adresi", "description", "notes", "note", "address", "comment", "comments", "yorum"))
            return FieldKind.Multiline;
        return FieldKind.Text;
    }
}
