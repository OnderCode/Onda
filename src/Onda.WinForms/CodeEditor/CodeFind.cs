namespace Onda;

/// <summary>Bul'un bulduğu eşleşme (0 tabanlı, tek satır içinde).</summary>
internal readonly struct CodeMatch
{
    public readonly int Line, Col, Length;
    public CodeMatch(int line, int col, int length) { Line = line; Col = col; Length = length; }
    public CodePos Start => new(Line, Col);
    public CodePos End => new(Line, Col + Length);
}

/// <summary>Bul / değiştir, parantez eşleştirme ve tamamlama süzme mantığı (arayüzsüz).</summary>
internal static class CodeFind
{
    /// <summary>Üst sınır: bundan fazla eşleşme aranmaz.</summary>
    public const int MaxMatches = 20000;

    /// <summary>
    /// Sorgunun bütün eşleşmeleri (çakışmayan, sıralı). Büyük/küçük harf duyarsız modda Türkçe katlama uygulanır
    /// ("ısı" ile "ISI", "Isi", "İsİ" eşleşir). Sorgu '\n' içeriyorsa ya da boşsa eşleşme yoktur.
    /// </summary>
    public static List<CodeMatch> FindAll(CodeDocument doc, string? query, bool matchCase)
    {
        var result = new List<CodeMatch>();
        if (string.IsNullOrEmpty(query) || query!.IndexOf('\n') >= 0) return result;
        string q = matchCase ? query : OndaText.Fold(query);
        for (int l = 0; l < doc.LineCount && result.Count < MaxMatches; l++)
        {
            string line = doc[l];
            if (line.Length < q.Length) continue;
            string hay = matchCase ? line : OndaText.Fold(line);
            for (int i = hay.IndexOf(q, StringComparison.Ordinal); i >= 0 && result.Count < MaxMatches; i = hay.IndexOf(q, i + q.Length, StringComparison.Ordinal))
                result.Add(new CodeMatch(l, i, q.Length));
        }
        return result;
    }

    /// <summary>
    /// <paramref name="from"/> konumundan sonraki (ileri: başlangıcı &gt;= from) ya da önceki (geri: başlangıcı &lt; from) eşleşmenin sırası.
    /// <paramref name="wrap"/> ise sonda baştan devam eder; hiç yoksa -1.
    /// </summary>
    public static int Next(IReadOnlyList<CodeMatch> matches, CodePos from, bool forward, bool wrap = true)
    {
        if (matches.Count == 0) return -1;
        if (forward)
        {
            for (int i = 0; i < matches.Count; i++) if (matches[i].Start >= from) return i;
            return wrap ? 0 : -1;
        }
        for (int i = matches.Count - 1; i >= 0; i--) if (matches[i].Start < from) return i;
        return wrap ? matches.Count - 1 : -1;
    }

    /// <summary>Verilen aralığa tam oturan eşleşmenin sırası (yoksa -1).</summary>
    public static int IndexOf(IReadOnlyList<CodeMatch> matches, CodePos start, CodePos end)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            if (matches[i].Start == start && matches[i].End == end) return i;
            if (matches[i].Start > start) break;
        }
        return -1;
    }

    /// <summary>Verilen metnin sorguyla eşleşip eşleşmediği (seçili metin "geçerli eşleşme" mi?).</summary>
    public static bool Matches(string text, string query, bool matchCase)
        => query.Length > 0 && text.Length == query.Length &&
           (matchCase ? string.Equals(text, query, StringComparison.Ordinal) : OndaText.Fold(text) == OndaText.Fold(query));

    // ---------------- parantez eşleştirme ----------------

    const string Openers = "([{", Closers = ")]}";

    /// <summary>
    /// İmlecin yanındaki parantezin eşini bulur (yalnız kodda; dize ve yorum içindekiler sayılmaz). Önce imlecin sağındaki,
    /// sonra solundaki karaktere bakılır. Bulunamazsa false.
    /// </summary>
    public static bool FindBracket(CodeDocument doc, CodeSyntax syntax, CodePos caret, out CodePos a, out CodePos b)
    {
        a = b = default;
        if (syntax.Language == OndaCodeLanguage.Xml) return false;
        caret = doc.Clamp(caret);
        string line = doc[caret.Line];
        var cand = new[] { caret.Col, caret.Col - 1 };
        foreach (int col in cand)
        {
            if (col < 0 || col >= line.Length) continue;
            char ch = line[col];
            int oi = Openers.IndexOf(ch), ci = Closers.IndexOf(ch);
            if (oi < 0 && ci < 0) continue;
            if (syntax.KindAt(caret.Line, col) is CodeTokenKind.String or CodeTokenKind.Comment) continue;
            var pos = new CodePos(caret.Line, col);
            if (oi >= 0 ? ScanForward(doc, syntax, pos, Openers[oi], Closers[oi], out b) : ScanBackward(doc, syntax, pos, Openers[ci], Closers[ci], out b))
            {
                a = pos;
                return true;
            }
        }
        return false;
    }

    static bool ScanForward(CodeDocument doc, CodeSyntax syntax, CodePos from, char open, char close, out CodePos found)
    {
        found = default;
        int depth = 0, budget = 60000;
        for (int l = from.Line; l < doc.LineCount && budget > 0; l++)
        {
            string s = doc[l];
            for (int c = l == from.Line ? from.Col : 0; c < s.Length; c++)
            {
                budget--;
                char ch = s[c];
                if (ch != open && ch != close) continue;
                if (syntax.KindAt(l, c) is CodeTokenKind.String or CodeTokenKind.Comment) continue;
                if (ch == open) depth++;
                else if (--depth == 0) { found = new CodePos(l, c); return true; }
            }
        }
        return false;
    }

    static bool ScanBackward(CodeDocument doc, CodeSyntax syntax, CodePos from, char open, char close, out CodePos found)
    {
        found = default;
        int depth = 0, budget = 60000;
        for (int l = from.Line; l >= 0 && budget > 0; l--)
        {
            string s = doc[l];
            for (int c = l == from.Line ? from.Col : s.Length - 1; c >= 0; c--)
            {
                budget--;
                char ch = s[c];
                if (ch != open && ch != close) continue;
                if (syntax.KindAt(l, c) is CodeTokenKind.String or CodeTokenKind.Comment) continue;
                if (ch == close) depth++;
                else if (--depth == 0) { found = new CodePos(l, c); return true; }
            }
        }
        return false;
    }

    // ---------------- tamamlama süzme ----------------

    /// <summary>
    /// Önerileri yazılan sözcüğe göre süzer ve sıralar: baştan eşleşenler, içinde geçenler, harf sırası uyanlar (bulanık).
    /// Sözcük boşsa hepsi sağlayıcının sırasıyla gelir. Türkçe katlama uygulanır; aynı etiketli öneriler tek sayılır.
    /// </summary>
    public static List<OndaCompletionItem> FilterCompletions(IEnumerable<OndaCompletionItem>? items, string word, int max = 200)
    {
        var result = new List<OndaCompletionItem>();
        if (items == null) return result;
        string w = OndaText.Fold(word);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var buckets = new List<OndaCompletionItem>[] { new(), new(), new() };
        foreach (var it in items)
        {
            if (it == null || string.IsNullOrEmpty(it.Label)) continue;
            string f = OndaText.Fold(it.Label);
            if (!seen.Add(f + "|" + it.Kind)) continue;
            if (w.Length == 0) { buckets[0].Add(it); continue; }
            if (f.StartsWith(w, StringComparison.Ordinal)) buckets[0].Add(it);
            else if (f.IndexOf(w, StringComparison.Ordinal) >= 0) buckets[1].Add(it);
            else if (IsSubsequence(w, f)) buckets[2].Add(it);
        }
        foreach (var b in buckets)
            foreach (var it in b)
            {
                if (result.Count >= max) return result;
                result.Add(it);
            }
        return result;
    }

    static bool IsSubsequence(string needle, string hay)
    {
        int k = 0;
        for (int i = 0; i < hay.Length && k < needle.Length; i++)
            if (hay[i] == needle[k]) k++;
        return k == needle.Length;
    }
}
