using System;
using System.Collections.Generic;
using System.Linq;

namespace Onda;

/// <summary>
/// Türkçe harf duyarsız arama: "ışık" yazınca "IŞIK", "Isik", "işık" bulunur.
/// Katlama harf harf yapıldığı için uzunluk değişmez; vurgulama konumları özgün metinde de geçerlidir.
/// </summary>
public static class OndaText
{
    /// <summary>Küçük harfe çevirir ve Türkçe/aksanlı harfleri sadeleştirir (İ, ı → i; ş → s; â → a …). Uzunluk korunur.</summary>
    public static string Fold(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var a = new char[s!.Length];
        for (int i = 0; i < s.Length; i++) a[i] = FoldChar(s[i]);
        return new string(a);
    }

    static char FoldChar(char c)
    {
        if (c < 128) return c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
        char ch = char.ToLower(c, OndaFormat.Tr);
        return ch switch
        {
            'ı' or 'i' or 'î' or 'ì' or 'í' or 'İ' => 'i',
            'ş' => 's',
            'ğ' => 'g',
            'ü' or 'û' or 'ù' or 'ú' => 'u',
            'ö' or 'ô' or 'ò' or 'ó' => 'o',
            'ç' => 'c',
            'â' or 'à' or 'á' or 'ä' => 'a',
            'é' or 'è' or 'ê' => 'e',
            _ => ch,
        };
    }

    /// <summary>Aranacak ifadeyi boşluklardan kelimelere böler ve katlar.</summary>
    public static string[] Words(string? query) =>
        Fold(query).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Katlanmış kelime metinde geçiyor mu (metin burada katlanır).</summary>
    public static bool Contains(string? text, string foldedWord)
    {
        if (string.IsNullOrEmpty(text)) return false;
        // yüz binlerce hücrede arandığı için katlanmış kopya oluşturulmaz
        for (int i = 0; i <= text!.Length - foldedWord.Length; i++)
        {
            int k = 0;
            while (k < foldedWord.Length && FoldChar(text[i + k]) == foldedWord[k]) k++;
            if (k == foldedWord.Length) return true;
        }
        return false;
    }

    /// <summary>Kelimelerin hepsi, verilen metinlerden en az birinde geçiyor mu. Grid aramasının kuralı.</summary>
    public static bool MatchesAll(IReadOnlyList<string> foldedWords, IEnumerable<string?> texts)
    {
        if (foldedWords.Count == 0) return true;
        var folded = texts.Select(Fold).ToList();
        return foldedWords.All(w => folded.Any(t => t.IndexOf(w, StringComparison.Ordinal) >= 0));
    }

    /// <summary>
    /// Vurgulanacak aralıklar (başlangıç, uzunluk), özgün metne göre; çakışanlar birleştirilmiş ve sıralı.
    /// WinForms grid'i bu aralıkları boyar, Blazor grid'i &lt;mark&gt; ile sarar.
    /// </summary>
    public static IReadOnlyList<(int Start, int Length)> Highlights(string? text, IReadOnlyList<string> foldedWords)
    {
        var result = new List<(int, int)>();
        if (string.IsNullOrEmpty(text) || foldedWords.Count == 0) return result;
        var folded = Fold(text);
        var marks = new bool[folded.Length];
        foreach (var w in foldedWords)
        {
            if (w.Length == 0) continue;
            for (int i = folded.IndexOf(w, StringComparison.Ordinal); i >= 0; i = folded.IndexOf(w, i + w.Length, StringComparison.Ordinal))
                for (int k = i; k < i + w.Length; k++) marks[k] = true;
        }
        for (int i = 0; i < marks.Length; i++)
        {
            if (!marks[i]) continue;
            int start = i;
            while (i < marks.Length && marks[i]) i++;
            result.Add((start, i - start));
        }
        return result;
    }
}
