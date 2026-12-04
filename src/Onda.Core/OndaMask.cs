using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Onda;

/// <summary>
/// Giriş maskesi motoru (arayüzden bağımsız). Söz dizimi: <c>0</c> rakam (zorunlu), <c>9</c> rakam (isteğe bağlı),
/// <c>L</c> harf (Türkçe harfler dahil, büyük harfe çevrilir), <c>A</c> harf veya rakam (harf büyütülür),
/// <c>\</c> sonraki karakteri sabit yapar; diğer her karakter sabittir (boşluk, -, /, ( ) ...).
/// Örnekler: <c>00000</c> (posta kodu), <c>LLL-0000000</c> (fatura no), <c>00.00.0000</c> (tarih).
/// </summary>
public sealed class OndaMask
{
    enum Kind { Literal, Digit, OptDigit, Letter, Alnum }

    readonly struct Token
    {
        public Token(Kind kind, char ch) { Kind = kind; Char = ch; }
        public Kind Kind { get; }
        public char Char { get; }
        public bool IsSlot => Kind != Kind.Literal;
    }

    static readonly CultureInfo Tr = new("tr-TR");
    readonly Token[] _tokens;

    /// <summary>Maskeyi çözümler. Boş ya da null desen "maske yok" demektir.</summary>
    /// <param name="pattern">Maske deseni.</param>
    public OndaMask(string? pattern)
    {
        Pattern = pattern ?? "";
        var list = new List<Token>();
        for (int i = 0; i < Pattern.Length; i++)
        {
            char c = Pattern[i];
            if (c == '\\') { list.Add(new Token(Kind.Literal, i + 1 < Pattern.Length ? Pattern[++i] : '\\')); continue; }
            list.Add(c switch
            {
                '0' => new Token(Kind.Digit, c),
                '9' => new Token(Kind.OptDigit, c),
                'L' => new Token(Kind.Letter, c),
                'A' => new Token(Kind.Alnum, c),
                _ => new Token(Kind.Literal, c),
            });
        }
        _tokens = list.ToArray();
        foreach (var t in _tokens)
        {
            if (!t.IsSlot) continue;
            SlotCount++;
            if (t.Kind != Kind.OptDigit) RequiredCount++;
        }
    }

    /// <summary>Maske deseni (verildiği gibi).</summary>
    public string Pattern { get; }
    /// <summary>Maske boş mu (hiçbir şey yapmaz).</summary>
    public bool IsEmpty => Pattern.Length == 0;
    /// <summary>Yazılabilen (sabit olmayan) karakter yeri sayısı.</summary>
    public int SlotCount { get; }
    /// <summary>Doldurulması zorunlu yer sayısı.</summary>
    public int RequiredCount { get; }

    static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';

    static bool Fits(Token t, char c) => t.Kind switch
    {
        Kind.Digit or Kind.OptDigit => IsAsciiDigit(c),
        Kind.Letter => char.IsLetter(c),
        Kind.Alnum => char.IsLetter(c) || IsAsciiDigit(c),
        _ => false,
    };

    static char Convert(Token t, char c) => t.Kind is Kind.Letter or Kind.Alnum ? char.ToUpper(c, Tr) : c;

    /// <summary>
    /// Girdiyi maskeye süzer: uymayan karakterler atılır, sabitler eklenir, harfler büyür.
    /// Girdi daha önce maskelenmiş metin de olabilir (sabitler tanınır). Son yazılandan sonraki sabitler de eklenir.
    /// </summary>
    /// <param name="input">Ham ya da maskeli metin.</param>
    /// <returns>Maskeli metin; maske boşsa girdi aynen.</returns>
    public string Apply(string? input) => Build(input ?? "", -1, out _);

    /// <summary>
    /// <see cref="Apply(string?)"/> ile aynı, ek olarak girdinin ilk <paramref name="caretInInput"/> karakteri işlendikten
    /// sonra imlecin çıktıdaki yerini verir.
    /// </summary>
    /// <param name="input">Ham ya da maskeli metin.</param>
    /// <param name="caretInInput">Girdideki imleç konumu.</param>
    /// <param name="caret">Maskeli metindeki imleç konumu.</param>
    /// <returns>Maskeli metin.</returns>
    public string Apply(string? input, int caretInInput, out int caret) => Build(input ?? "", caretInInput, out caret);

    string Build(string input, int mark, out int markPos)
    {
        markPos = 0;
        if (IsEmpty) { markPos = mark < 0 ? input.Length : Math.Min(mark, input.Length); return input; }
        var sb = new StringBuilder();
        int ti = 0;
        for (int k = 0; k <= input.Length; k++)
        {
            if (k == mark) markPos = sb.Length;
            if (k == input.Length) break;
            char c = input[k];
            int j = ti;
            bool done = false;
            while (j < _tokens.Length && !_tokens[j].IsSlot)
            {
                if (_tokens[j].Char == c)
                {
                    // yazılan karakter sıradaki sabitle aynı: aradaki sabitlerle birlikte yut
                    for (int q = ti; q <= j; q++) sb.Append(_tokens[q].Char);
                    ti = j + 1; done = true; break;
                }
                j++;
            }
            if (done || j >= _tokens.Length) continue;
            if (!Fits(_tokens[j], c)) continue;
            for (int q = ti; q < j; q++) sb.Append(_tokens[q].Char);
            sb.Append(Convert(_tokens[j], c));
            ti = j + 1;
        }
        if (sb.Length > 0) // yazılan varsa, sıradaki yere kadar olan sabitleri ekle
        {
            int add = ti;
            while (add < _tokens.Length && !_tokens[add].IsSlot) sb.Append(_tokens[add++].Char);
            if (mark < 0 || mark >= input.Length) markPos = sb.Length;
        }
        return sb.ToString();
    }

    /// <summary>Maskeli metinde sabit olmayan karakterlerin konumları.</summary>
    List<int> SlotPositions(string masked)
    {
        var res = new List<int>();
        int ti = 0, pos = 0;
        while (pos < masked.Length && ti < _tokens.Length)
        {
            if (_tokens[ti].IsSlot) res.Add(pos);
            ti++; pos++;
        }
        return res;
    }

    /// <summary>Maskeli metinden sabitleri çıkarıp yalnız yazılan (ham) karakterleri verir.</summary>
    /// <param name="text">Maskeli (ya da kabaca yazılmış) metin.</param>
    /// <returns>Ham karakterler; maske boşsa metin aynen.</returns>
    public string Strip(string? text)
    {
        text ??= "";
        if (IsEmpty) return text;
        string m = Apply(text);
        var sb = new StringBuilder();
        foreach (int p in SlotPositions(m)) sb.Append(m[p]);
        return sb.ToString();
    }

    /// <summary>Zorunlu yerlerin hepsi dolu mu.</summary>
    /// <param name="text">Maskeli metin.</param>
    /// <returns>Maske boşsa true.</returns>
    public bool IsComplete(string? text) => IsEmpty || Strip(text).Length >= RequiredCount;

    /// <summary>
    /// Bir aralığı (<paramref name="length"/> karakter) <paramref name="insert"/> ile değiştirir ve sonucu maskeye süzer
    /// (yazma, seçili metni silme, yapıştırma).
    /// </summary>
    /// <param name="text">Mevcut maskeli metin.</param>
    /// <param name="start">Değişecek aralığın başı.</param>
    /// <param name="length">Aralığın uzunluğu.</param>
    /// <param name="insert">Eklenecek metin (boş olabilir).</param>
    /// <param name="caret">Yeni imleç konumu.</param>
    /// <returns>Yeni maskeli metin.</returns>
    public string Replace(string? text, int start, int length, string? insert, out int caret)
    {
        text ??= "";
        start = Math.Max(0, Math.Min(start, text.Length));
        length = Math.Max(0, Math.Min(length, text.Length - start));
        if (IsEmpty)
        {
            string r = text.Remove(start, length).Insert(start, insert ?? "");
            caret = start + (insert?.Length ?? 0);
            return r;
        }
        string head = Raw(text, 0, start), tail = Raw(text, start + length, text.Length - start - length);
        string typed = FilterTyped(head, insert ?? "");
        string result = Build(head + typed + tail, head.Length + typed.Length, out caret);
        // yalnız sabitten sonra kalan imleç: sıradaki yazılabilir yerin önüne
        if (head.Length + typed.Length == 0) caret = 0;
        return result;
    }

    // Eklenen metinden maskeye uyanları, 'head' ham karakterlerinden sonra gelecek yerlere göre ayıklar
    string FilterTyped(string head, string insert)
    {
        string both = Strip(head + insert);
        string h = Strip(head);
        return both.Length >= h.Length ? both.Substring(h.Length) : "";
    }

    string Raw(string text, int start, int length)
    {
        var sb = new StringBuilder();
        foreach (int p in SlotPositions(text))
            if (p >= start && p < start + length) sb.Append(text[p]);
        return sb.ToString();
    }

    /// <summary>Backspace: imlecin solundaki ilk yazılabilir karakteri siler (sabitlerin üzerinden atlar).</summary>
    /// <param name="text">Mevcut maskeli metin.</param>
    /// <param name="caret">İmleç konumu (silme sırasında ve sonra).</param>
    /// <returns>Yeni maskeli metin.</returns>
    public string Backspace(string? text, ref int caret)
    {
        text ??= "";
        if (IsEmpty) { if (caret > 0 && caret <= text.Length) { text = text.Remove(caret - 1, 1); caret--; } return text; }
        int idx = -1;
        foreach (int p in SlotPositions(text)) if (p < caret) idx = p;
        if (idx < 0) return text;
        string r = Replace(text, idx, 1, "", out int c);
        caret = c;
        return r;
    }

    /// <summary>Delete: imlecin sağındaki ilk yazılabilir karakteri siler (sabitlerin üzerinden atlar).</summary>
    /// <param name="text">Mevcut maskeli metin.</param>
    /// <param name="caret">İmleç konumu (silme sırasında ve sonra).</param>
    /// <returns>Yeni maskeli metin.</returns>
    public string DeleteForward(string? text, ref int caret)
    {
        text ??= "";
        if (IsEmpty) { if (caret >= 0 && caret < text.Length) text = text.Remove(caret, 1); return text; }
        int idx = -1;
        foreach (int p in SlotPositions(text)) if (p >= caret) { idx = p; break; }
        if (idx < 0) return text;
        string r = Replace(text, idx, 1, "", out int c);
        caret = Math.Max(c, 0);
        return r;
    }
}
