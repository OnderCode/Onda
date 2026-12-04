using System.Text;

namespace Onda;

/// <summary>Metin yardımcıları: kelime sınırları, görsel sütun (sekme genişliği) dönüşümleri.</summary>
internal static class CodeText
{
    public static int CharClass(char c) => char.IsLetterOrDigit(c) || c == '_' ? 0 : char.IsWhiteSpace(c) ? 1 : 2;
    public static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    public static int LeadingWhitespace(string s)
    {
        int i = 0;
        while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
        return i;
    }

    /// <summary>Karakter sütununun görsel sütunu (sekmeler bir sonraki sekme durağına kadar uzar).</summary>
    public static int VisualCol(string line, int col, int tab)
    {
        int x = 0;
        int n = Math.Min(col, line.Length);
        for (int i = 0; i < n; i++) x += line[i] == '\t' ? tab - x % tab : 1;
        return x;
    }

    /// <summary>Görsel sütuna (kesirli olabilir) en yakın karakter sütunu.</summary>
    public static int ColFromVisual(string line, double vcol, int tab)
    {
        int x = 0;
        for (int i = 0; i < line.Length; i++)
        {
            int w = line[i] == '\t' ? tab - x % tab : 1;
            if (vcol < x + w / 2.0) return i;
            x += w;
        }
        return line.Length;
    }

    /// <summary>Sekmeleri boşluğa açılmış satır ve her karakter sütununun görsel sütunu (uzunluk = satır + 1).</summary>
    public static string Expand(string line, int tab, out int[] map)
    {
        map = new int[line.Length + 1];
        if (line.IndexOf('\t') < 0)
        {
            for (int i = 0; i <= line.Length; i++) map[i] = i;
            return line;
        }
        var sb = new StringBuilder(line.Length + 16);
        int x = 0;
        for (int i = 0; i < line.Length; i++)
        {
            map[i] = x;
            if (line[i] == '\t') { int w = tab - x % tab; sb.Append(' ', w); x += w; }
            else { sb.Append(line[i]); x++; }
        }
        map[line.Length] = x;
        return sb.ToString();
    }

    public static int WordLeft(string line, int col)
    {
        int i = Math.Min(col, line.Length);
        while (i > 0 && CharClass(line[i - 1]) == 1) i--;
        if (i == 0) return 0;
        int c = CharClass(line[i - 1]);
        while (i > 0 && CharClass(line[i - 1]) == c) i--;
        return i;
    }

    public static int WordRight(string line, int col)
    {
        int n = line.Length, i = Math.Min(col, n);
        if (i >= n) return n;
        int c = CharClass(line[i]);
        while (i < n && CharClass(line[i]) == c) i++;
        while (i < n && CharClass(line[i]) == 1) i++;
        return i;
    }

    /// <summary>Çift tıklamada seçilecek sözcük aralığı.</summary>
    public static void WordAt(string line, int col, out int start, out int end)
    {
        if (line.Length == 0) { start = end = 0; return; }
        int idx = Math.Min(col, line.Length - 1);
        if (col > 0 && col <= line.Length && col < line.Length + 1 && CharClass(line[idx]) != 0 && CharClass(line[col - 1]) == 0) idx = col - 1;
        if (col >= line.Length) idx = line.Length - 1;
        int c = CharClass(line[idx]);
        start = idx; end = idx + 1;
        while (start > 0 && CharClass(line[start - 1]) == c) start--;
        while (end < line.Length && CharClass(line[end]) == c) end++;
    }

    /// <summary>İmlecin solundaki sözcüğün (harf, rakam, alt çizgi) başlangıç sütunu.</summary>
    public static int WordStart(string line, int col)
    {
        int i = Math.Min(col, line.Length);
        while (i > 0 && IsWordChar(line[i - 1])) i--;
        return i;
    }
}

/// <summary>
/// Kod düzenleyicinin arayüzsüz çekirdeği: belge + imleç/seçim + geri alma + bütün düzenleme komutları
/// (yazma, girinti, otomatik kapatma, satır taşıma, yorum…). Denetim yalnızca bunu çağırır ve çizer.
/// </summary>
internal sealed class CodeBuffer
{
    const string Openers = "([{", Closers = ")]}";

    readonly CodeHistory _hist = new();
    CodePos _anchor, _caret;
    int _wantCol = -1;
    List<CodeEdit>? _run;
    bool _textDirty, _selDirty;
    int _tabSize = 4;

    public CodeBuffer()
    {
        Doc = new CodeDocument();
        Syntax = new CodeSyntax(Doc);
    }

    public CodeDocument Doc { get; }
    public CodeSyntax Syntax { get; }

    /// <summary>Metin değişince (komut başına bir kez).</summary>
    public event EventHandler? TextChanged;
    /// <summary>İmleç ya da seçim değişince (komut başına bir kez).</summary>
    public event EventHandler? SelectionChanged;

    public int TabSize { get => _tabSize; set => _tabSize = MathX.Clamp(value, 1, 16); }
    public bool InsertSpaces { get; set; } = true;
    public bool AutoClose { get; set; } = true;
    public OndaCodeLanguage Language { get => Syntax.Language; set => Syntax.Language = value; }

    public bool CanUndo => _hist.CanUndo;
    public bool CanRedo => _hist.CanRedo;
    public CodePos Anchor => _anchor;
    public CodePos Caret => _caret;
    public bool HasSelection => _anchor != _caret;
    public CodePos SelStart => _anchor < _caret ? _anchor : _caret;
    public CodePos SelEnd => _anchor < _caret ? _caret : _anchor;
    public string SelectedText => Doc.GetText(SelStart, SelEnd);
    public string IndentUnit => InsertSpaces ? new string(' ', _tabSize) : "\t";

    // ---------------- altyapı ----------------

    void SetSel(CodePos anchor, CodePos caret, bool keepWant = false)
    {
        anchor = Doc.Clamp(anchor); caret = Doc.Clamp(caret);
        if (!keepWant) _wantCol = -1;
        if (anchor == _anchor && caret == _caret) return;
        _anchor = anchor; _caret = caret;
        _selDirty = true;
    }

    CodeEdit Apply(CodePos a, CodePos b, string text)
    {
        var e = Doc.Replace(a, b, text);
        _run?.Add(e);
        _textDirty = true;
        return e;
    }

    void Flush()
    {
        if (_textDirty) { _textDirty = false; TextChanged?.Invoke(this, EventArgs.Empty); }
        if (_selDirty) { _selDirty = false; SelectionChanged?.Invoke(this, EventArgs.Empty); }
    }

    /// <summary>Düzenleme komutu: yapılan değişiklikler tek geri alma grubu olur.</summary>
    void Do(CodeEditKind kind, Action body)
    {
        if (_run != null) { body(); return; }
        var ba = _anchor; var bc = _caret;
        _run = new List<CodeEdit>();
        List<CodeEdit> edits;
        try { body(); }
        finally { edits = _run; _run = null; }
        if (edits.Count > 0) _hist.Commit(edits, kind, ba, bc, _anchor, _caret);
        Flush();
    }

    /// <summary>İmleç hareketi: birleşen yazma serisini böler.</summary>
    void Nav(Action body, bool breakUndo = true)
    {
        body();
        if (breakUndo) _hist.Break();
        Flush();
    }

    // ---------------- metin ----------------

    /// <summary>Bütün metni değiştirir; geri alma geçmişi sıfırlanır, imleç başa gider.</summary>
    public void SetText(string? text)
    {
        Doc.SetText(text);
        _hist.Clear();
        _anchor = _caret = new CodePos(0, 0);
        _wantCol = -1;
        _textDirty = true; _selDirty = true;
        Flush();
    }

    public void ClearUndo() => _hist.Clear();

    // ---------------- seçim ve imleç ----------------

    public void Select(CodePos anchor, CodePos caret) => Nav(() => SetSel(anchor, caret));
    public void SelectAll() => Nav(() => SetSel(new CodePos(0, 0), Doc.End));
    public void SetCaret(CodePos p, bool extend) => Nav(() => { p = Doc.Clamp(p); SetSel(extend ? _anchor : p, p); });

    CodePos CharLeft(CodePos p)
    {
        if (p.Col > 0)
        {
            string s = Doc[p.Line];
            int step = p.Col >= 2 && char.IsLowSurrogate(s[p.Col - 1]) && char.IsHighSurrogate(s[p.Col - 2]) ? 2 : 1;
            return new CodePos(p.Line, p.Col - step);
        }
        return p.Line > 0 ? new CodePos(p.Line - 1, Doc[p.Line - 1].Length) : p;
    }

    CodePos CharRight(CodePos p)
    {
        string s = Doc[p.Line];
        if (p.Col < s.Length)
        {
            int step = p.Col + 1 < s.Length && char.IsHighSurrogate(s[p.Col]) && char.IsLowSurrogate(s[p.Col + 1]) ? 2 : 1;
            return new CodePos(p.Line, p.Col + step);
        }
        return p.Line + 1 < Doc.LineCount ? new CodePos(p.Line + 1, 0) : p;
    }

    CodePos WordLeftPos(CodePos p)
    {
        if (p.Col == 0) return CharLeft(p);
        return new CodePos(p.Line, CodeText.WordLeft(Doc[p.Line], p.Col));
    }

    CodePos WordRightPos(CodePos p)
    {
        string s = Doc[p.Line];
        if (p.Col >= s.Length) return CharRight(p);
        return new CodePos(p.Line, CodeText.WordRight(s, p.Col));
    }

    public void MoveLeft(bool extend, bool word) => Nav(() =>
    {
        var t = !extend && HasSelection ? SelStart : word ? WordLeftPos(_caret) : CharLeft(_caret);
        SetSel(extend ? _anchor : t, t);
    });

    public void MoveRight(bool extend, bool word) => Nav(() =>
    {
        var t = !extend && HasSelection ? SelEnd : word ? WordRightPos(_caret) : CharRight(_caret);
        SetSel(extend ? _anchor : t, t);
    });

    /// <summary>Yukarı/aşağı (satır sayısı işaretli); istenen sütun korunur.</summary>
    public void MoveVertical(int lines, bool extend) => Nav(() =>
    {
        int vcol = _wantCol >= 0 ? _wantCol : CodeText.VisualCol(Doc[_caret.Line], _caret.Col, _tabSize);
        int nl = _caret.Line + lines;
        CodePos t = nl < 0 ? new CodePos(0, 0) : nl >= Doc.LineCount ? Doc.End : new CodePos(nl, CodeText.ColFromVisual(Doc[nl], vcol, _tabSize));
        SetSel(extend ? _anchor : t, t, keepWant: true);
        _wantCol = vcol;
    });

    /// <summary>Akıllı Home: ilk karakterle satır başı arasında gider gelir.</summary>
    public void Home(bool extend) => Nav(() =>
    {
        string s = Doc[_caret.Line];
        int first = CodeText.LeadingWhitespace(s);
        int col = _caret.Col == first ? 0 : first;
        var t = new CodePos(_caret.Line, col);
        SetSel(extend ? _anchor : t, t);
    });

    public void End(bool extend) => Nav(() =>
    {
        var t = new CodePos(_caret.Line, Doc[_caret.Line].Length);
        SetSel(extend ? _anchor : t, t);
    });

    public void DocStart(bool extend) => Nav(() => { var t = new CodePos(0, 0); SetSel(extend ? _anchor : t, t); });
    public void DocEnd(bool extend) => Nav(() => { var t = Doc.End; SetSel(extend ? _anchor : t, t); });

    // ---------------- yazma ----------------

    static bool IsQuote(char c) => c == '"' || c == '\'' || c == '`';

    /// <summary>Yazılan karakter(ler): otomatik kapatma, üzerine yazma ve seçimi çevreleme burada.</summary>
    public void Type(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Do(CodeEditKind.Typing, () => TypeCore(text));
    }

    void TypeCore(string t)
    {
        char c = t[0];
        string line = Doc[_caret.Line];
        int col = _caret.Col;
        if (t.Length == 1 && AutoClose)
        {
            char next = col < line.Length ? line[col] : '\0';
            char prev = col > 0 ? line[col - 1] : '\0';
            bool nextOk = next == '\0' || char.IsWhiteSpace(next) || ")]},;>".IndexOf(next) >= 0;
            if (!HasSelection && (Closers.IndexOf(c) >= 0 || IsQuote(c)) && next == c)
            {
                SetSel(new CodePos(_caret.Line, col + 1), new CodePos(_caret.Line, col + 1));
                return;
            }
            int oi = Openers.IndexOf(c);
            if (oi >= 0 || (IsQuote(c) && Language != OndaCodeLanguage.PlainText))
            {
                char close = oi >= 0 ? Closers[oi] : c;
                if (HasSelection)
                {
                    var s = SelStart;
                    string sel = SelectedText;
                    Apply(s, SelEnd, c + sel + close);
                    SetSel(new CodePos(s.Line, s.Col + 1), CodeDocument.EndOf(s, c + sel));
                    return;
                }
                if (nextOk && (oi >= 0 || (!CodeText.IsWordChar(prev) && prev != c)))
                {
                    Apply(_caret, _caret, c.ToString() + close);
                    var p = new CodePos(_caret.Line, col + 1);
                    SetSel(p, p);
                    return;
                }
            }
        }
        DeleteSelectionCore();
        var e = Apply(_caret, _caret, t);
        var end = e.End;
        SetSel(end, end);
    }

    bool DeleteSelectionCore()
    {
        if (!HasSelection) return false;
        var s = SelStart;
        Apply(s, SelEnd, "");
        SetSel(s, s);
        return true;
    }

    /// <summary>Metin ekler (yapıştırma); seçim varsa yerine geçer.</summary>
    public void InsertText(string? text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Do(CodeEditKind.Other, () =>
        {
            DeleteSelectionCore();
            var e = Apply(_caret, _caret, text!);
            SetSel(e.End, e.End);
        });
    }

    /// <summary>Belirtilen aralığı değiştirir (imleç değişimin sonuna gider).</summary>
    public void ReplaceRange(CodePos a, CodePos b, string text) => Do(CodeEditKind.Other, () =>
    {
        var e = Apply(a, b, text);
        SetSel(e.End, e.End);
    });

    /// <summary>Eşleşmeleri tek geri alma adımıyla değiştirir; değiştirilen sayıyı döner.</summary>
    public int ReplaceMatches(IReadOnlyList<CodeMatch> matches, string replacement)
    {
        if (matches.Count == 0) return 0;
        Do(CodeEditKind.Other, () =>
        {
            for (int i = matches.Count - 1; i >= 0; i--) Apply(matches[i].Start, matches[i].End, replacement);
            var p = Doc.Clamp(_caret);
            SetSel(p, p);
        });
        return matches.Count;
    }

    public void DeleteSelection() => Do(CodeEditKind.Other, () => DeleteSelectionCore());

    public void Backspace() => Do(CodeEditKind.Backspace, () =>
    {
        if (DeleteSelectionCore()) return;
        string line = Doc[_caret.Line];
        if (_caret.Col > 0 && AutoClose && _caret.Col < line.Length)
        {
            int oi = Openers.IndexOf(line[_caret.Col - 1]);
            char a = line[_caret.Col - 1], b = line[_caret.Col];
            if ((oi >= 0 && Closers[oi] == b) || (IsQuote(a) && a == b))
            {
                var s = new CodePos(_caret.Line, _caret.Col - 1);
                Apply(s, new CodePos(_caret.Line, _caret.Col + 1), "");
                SetSel(s, s);
                return;
            }
        }
        var from = CharLeft(_caret);
        if (from == _caret) return;
        Apply(from, _caret, "");
        SetSel(from, from);
    });

    public void Delete() => Do(CodeEditKind.Delete, () =>
    {
        if (DeleteSelectionCore()) return;
        var to = CharRight(_caret);
        if (to == _caret) return;
        Apply(_caret, to, "");
    });

    public void DeleteWordLeft() => Do(CodeEditKind.Other, () =>
    {
        if (DeleteSelectionCore()) return;
        var from = WordLeftPos(_caret);
        if (from == _caret) return;
        Apply(from, _caret, "");
        SetSel(from, from);
    });

    public void DeleteWordRight() => Do(CodeEditKind.Other, () =>
    {
        if (DeleteSelectionCore()) return;
        var to = WordRightPos(_caret);
        if (to == _caret) return;
        Apply(_caret, to, "");
    });

    /// <summary>Geçerli satırı siler (seçim yokken Ctrl+X gibi).</summary>
    public void DeleteLine() => Do(CodeEditKind.Other, () =>
    {
        int l = _caret.Line;
        if (Doc.LineCount == 1) { Apply(new CodePos(0, 0), Doc.End, ""); SetSel(new CodePos(0, 0), new CodePos(0, 0)); return; }
        CodePos a, b;
        if (l + 1 < Doc.LineCount) { a = new CodePos(l, 0); b = new CodePos(l + 1, 0); }
        else { a = new CodePos(l - 1, Doc[l - 1].Length); b = new CodePos(l, Doc[l].Length); }
        Apply(a, b, "");
        var p = Doc.Clamp(new CodePos(Math.Min(l, Doc.LineCount - 1), _caret.Col));
        SetSel(p, p);
    });

    public void Enter() => Do(CodeEditKind.Other, () =>
    {
        DeleteSelectionCore();
        string line = Doc[_caret.Line];
        int col = _caret.Col;
        string before = line.Substring(0, col), after = line.Substring(col);
        string indent = line.Substring(0, Math.Min(col, CodeText.LeadingWhitespace(line)));
        string trimmed = before.TrimEnd();
        char last = trimmed.Length > 0 ? trimmed[trimmed.Length - 1] : '\0';
        string unit = IndentUnit;
        bool code = Language != OndaCodeLanguage.PlainText;
        bool between = false, deeper = false;
        if (Language == OndaCodeLanguage.Xml)
            between = last == '>' && !trimmed.EndsWith("/>", StringComparison.Ordinal) && after.StartsWith("</", StringComparison.Ordinal);
        else if (code)
        {
            int oi = Openers.IndexOf(last);
            deeper = oi >= 0;
            between = deeper && after.Length > 0 && after[0] == Closers[oi];
        }
        if (between)
        {
            var e = Apply(_caret, _caret, "\n" + indent + unit + "\n" + indent);
            var p = new CodePos(_caret.Line + 1, indent.Length + unit.Length);
            SetSel(p, p);
            return;
        }
        var ed = Apply(_caret, _caret, "\n" + indent + (deeper ? unit : ""));
        SetSel(ed.End, ed.End);
    });

    // ---------------- girinti ----------------

    void SelectedLines(out int first, out int last)
    {
        first = SelStart.Line; last = SelEnd.Line;
        if (last > first && SelEnd.Col == 0) last--;
    }

    CodePos Shift(CodePos p, int[] delta, int firstLine, int[] at)
    {
        int i = p.Line - firstLine;
        if (i < 0 || i >= delta.Length || delta[i] == 0) return p;
        int col = p.Col <= at[i] ? p.Col : Math.Max(at[i], p.Col + delta[i]);
        return new CodePos(p.Line, col);
    }

    public void Tab(bool shift) => Do(CodeEditKind.Other, () =>
    {
        bool multi = SelStart.Line != SelEnd.Line;
        if (!shift && !multi)
        {
            DeleteSelectionCore();
            string line = Doc[_caret.Line];
            string ins = InsertSpaces ? new string(' ', _tabSize - CodeText.VisualCol(line, _caret.Col, _tabSize) % _tabSize) : "\t";
            var e = Apply(_caret, _caret, ins);
            SetSel(e.End, e.End);
            return;
        }
        SelectedLines(out int first, out int last);
        var delta = new int[last - first + 1];
        var at = new int[delta.Length];
        string unit = IndentUnit;
        for (int l = first; l <= last; l++)
        {
            string s = Doc[l];
            if (!shift)
            {
                if (s.Length == 0) continue;
                Apply(new CodePos(l, 0), new CodePos(l, 0), unit);
                delta[l - first] = unit.Length;
                at[l - first] = 0;
            }
            else
            {
                int rm = s.Length > 0 && s[0] == '\t' ? 1 : 0;
                if (rm == 0) while (rm < _tabSize && rm < s.Length && s[rm] == ' ') rm++;
                if (rm == 0) continue;
                Apply(new CodePos(l, 0), new CodePos(l, rm), "");
                delta[l - first] = -rm;
                at[l - first] = 0;
            }
        }
        // başlangıcı satır başındaki seçim satır başında kalsın
        var a = _anchor; var c = _caret;
        var na = a.Col == 0 && a.Line >= first && a.Line <= last && !shift ? a : Shift(a, delta, first, at);
        var nc = c.Col == 0 && c.Line >= first && c.Line <= last && !shift ? c : Shift(c, delta, first, at);
        SetSel(na, nc);
    });

    // ---------------- satır komutları ----------------

    public void MoveLines(int dir) => Do(CodeEditKind.Other, () =>
    {
        SelectedLines(out int first, out int last);
        if (dir < 0 && first == 0) return;
        if (dir > 0 && last >= Doc.LineCount - 1) return;
        var block = new List<string>();
        for (int l = first; l <= last; l++) block.Add(Doc[l]);
        string b = string.Join("\n", block);
        CodePos a, z;
        string text;
        if (dir < 0)
        {
            a = new CodePos(first - 1, 0); z = new CodePos(last, Doc[last].Length);
            text = b + "\n" + Doc[first - 1];
        }
        else
        {
            a = new CodePos(first, 0); z = new CodePos(last + 1, Doc[last + 1].Length);
            text = Doc[last + 1] + "\n" + b;
        }
        var an = _anchor; var ca = _caret;
        Apply(a, z, text);
        SetSel(new CodePos(an.Line + dir, an.Col), new CodePos(ca.Line + dir, ca.Col));
    });

    /// <summary>Seçili satırları altına çoğaltır; seçim kopyanın üstünde kalır.</summary>
    public void DuplicateLines() => Do(CodeEditKind.Other, () =>
    {
        SelectedLines(out int first, out int last);
        var block = new List<string>();
        for (int l = first; l <= last; l++) block.Add(Doc[l]);
        int n = last - first + 1;
        var p = new CodePos(last, Doc[last].Length);
        var an = _anchor; var ca = _caret;
        Apply(p, p, "\n" + string.Join("\n", block));
        SetSel(new CodePos(an.Line + n, an.Col), new CodePos(ca.Line + n, ca.Col));
    });

    /// <summary>Dilin satır yorumu öneki (Xml için null: &lt;!-- --&gt; sarmalanır).</summary>
    public static string? CommentPrefix(OndaCodeLanguage lang) => lang switch
    {
        OndaCodeLanguage.Sql => "--",
        OndaCodeLanguage.CSharp => "//",
        OndaCodeLanguage.Json => "//",
        _ => null,
    };

    /// <summary>Seçili satırların yorumunu aç/kapa (hepsi yorumluysa kaldırır, değilse ekler).</summary>
    public void ToggleComment()
    {
        if (Language == OndaCodeLanguage.PlainText) return;
        Do(CodeEditKind.Other, () =>
        {
            SelectedLines(out int first, out int last);
            string? prefix = CommentPrefix(Language);
            bool all = true, any = false;
            int minIndent = int.MaxValue;
            for (int l = first; l <= last; l++)
            {
                string s = Doc[l];
                if (s.Trim().Length == 0) continue;
                any = true;
                string t = s.TrimStart(' ', '\t');
                minIndent = Math.Min(minIndent, s.Length - t.Length);
                bool commented = prefix != null ? t.StartsWith(prefix, StringComparison.Ordinal)
                    : t.StartsWith("<!--", StringComparison.Ordinal) && t.TrimEnd().EndsWith("-->", StringComparison.Ordinal);
                if (!commented) all = false;
            }
            if (!any) return;
            var delta = new int[last - first + 1];
            var at = new int[delta.Length];
            for (int l = first; l <= last; l++)
            {
                string s = Doc[l];
                if (s.Trim().Length == 0) continue;
                int i = l - first;
                int ind = s.Length - s.TrimStart(' ', '\t').Length;
                if (prefix != null)
                {
                    if (!all) { Apply(new CodePos(l, minIndent), new CodePos(l, minIndent), prefix + " "); delta[i] = prefix.Length + 1; at[i] = minIndent; }
                    else
                    {
                        int len = prefix.Length + (ind + prefix.Length < s.Length && s[ind + prefix.Length] == ' ' ? 1 : 0);
                        Apply(new CodePos(l, ind), new CodePos(l, ind + len), "");
                        delta[i] = -len; at[i] = ind;
                    }
                }
                else if (!all)
                {
                    Apply(new CodePos(l, s.Length), new CodePos(l, s.Length), " -->");
                    Apply(new CodePos(l, minIndent), new CodePos(l, minIndent), "<!-- ");
                    delta[i] = 5; at[i] = minIndent;
                }
                else
                {
                    string cur = Doc[l];
                    int endTrim = cur.TrimEnd().Length;
                    int endLen = endTrim >= 4 && cur[endTrim - 4] == ' ' ? 4 : 3;
                    Apply(new CodePos(l, endTrim - endLen), new CodePos(l, endTrim), "");
                    cur = Doc[l];
                    int len = cur.Length > ind + 4 && cur[ind + 4] == ' ' ? 5 : 4;
                    Apply(new CodePos(l, ind), new CodePos(l, ind + len), "");
                    delta[i] = -len; at[i] = ind;
                }
            }
            SetSel(Shift(_anchor, delta, first, at), Shift(_caret, delta, first, at));
        });
    }

    // ---------------- geri al / yinele ----------------

    public void Undo()
    {
        var g = _hist.PopUndo();
        if (g == null) return;
        for (int i = g.Edits.Count - 1; i >= 0; i--)
        {
            var e = g.Edits[i];
            Doc.Replace(e.Start, e.End, e.Removed);
        }
        _textDirty = true;
        SetSel(g.BeforeAnchor, g.BeforeCaret);
        _hist.Break();
        Flush();
    }

    public void Redo()
    {
        var g = _hist.PopRedo();
        if (g == null) return;
        foreach (var e in g.Edits) Doc.Replace(e.Start, CodeDocument.EndOf(e.Start, e.Removed), e.Inserted);
        _textDirty = true;
        SetSel(g.AfterAnchor, g.AfterCaret);
        _hist.Break();
        Flush();
    }
}
