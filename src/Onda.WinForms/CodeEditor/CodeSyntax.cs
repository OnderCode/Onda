namespace Onda;

/// <summary>
/// Belgenin renklendirme durumu: her satırın başındaki belirteç durumunu ve görünen satırların belirteçlerini tembel hesaplar.
/// Bir satır değişince yalnız o satırdan sonrakilerin durumu geçersiz olur.
/// </summary>
internal sealed class CodeSyntax
{
    readonly CodeDocument _doc;
    readonly List<int> _states = new() { 0 };      // _states[i] = i. satırın başındaki durum
    readonly Dictionary<int, List<CodeToken>> _cache = new();
    OndaCodeLanguage _language;

    public CodeSyntax(CodeDocument doc)
    {
        _doc = doc;
        doc.Edited += (start, _, _) => Invalidate(start.Line);
    }

    public OndaCodeLanguage Language
    {
        get => _language;
        set { _language = value; Invalidate(0); }
    }

    void Invalidate(int line)
    {
        if (line < 0) line = 0;
        if (_states.Count > line + 1) _states.RemoveRange(line + 1, _states.Count - line - 1);
        if (_states.Count == 0) _states.Add(0);
        _cache.Clear();
    }

    /// <summary>Satırın başındaki durum.</summary>
    public int StateAt(int line)
    {
        line = MathX.Clamp(line, 0, _doc.LineCount - 1);
        while (_states.Count <= line)
        {
            int i = _states.Count - 1;
            _states.Add(CodeTokenizer.Tokenize(_language, _doc[i], _states[i], null));
        }
        return _states[line];
    }

    /// <summary>Satırın renklendirilecek belirteçleri (sıralı, çakışmaz; kalan yerler düz metindir).</summary>
    public IReadOnlyList<CodeToken> Tokens(int line)
    {
        if (_language == OndaCodeLanguage.PlainText || line < 0 || line >= _doc.LineCount) return Array.Empty<CodeToken>();
        if (_cache.TryGetValue(line, out var list)) return list;
        if (_cache.Count > 4000) _cache.Clear();
        list = new List<CodeToken>();
        CodeTokenizer.Tokenize(_language, _doc[line], StateAt(line), list);
        _cache[line] = list;
        return list;
    }

    /// <summary>Verilen konumdaki karakterin belirteç türü (düz metin = Plain).</summary>
    public CodeTokenKind KindAt(int line, int col)
    {
        foreach (var t in Tokens(line))
        {
            if (col < t.Start) break;
            if (col < t.End) return t.Kind;
        }
        return CodeTokenKind.Plain;
    }
}
