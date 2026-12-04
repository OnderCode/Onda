namespace Onda;

public partial class OndaCodeEditor
{
    CodeFindBar? _bar;
    List<CodeMatch> _matches = new();
    bool _matchesDirty = true;
    string _findQuery = "";
    bool _findCase;

    // ---------------- açık API ----------------

    /// <summary>
    /// İmlecin (seçimin) ötesindeki sonraki ya da önceki eşleşmeyi seçer; sonda baştan devam eder. Büyük/küçük harf duyarsız
    /// aramada Türkçe katlama uygulanır ("isi" ile "ISI", "ısı", "İSİ" eşleşir). Bulunursa true.
    /// </summary>
    public bool Find(string text, bool matchCase = false, bool forward = true)
    {
        var m = CodeFind.FindAll(_buf.Doc, text, matchCase);
        int i = CodeFind.Next(m, forward ? _buf.SelEnd : _buf.SelStart, forward);
        if (i < 0) return false;
        _buf.Select(m[i].Start, m[i].End);
        return true;
    }

    /// <summary>Metindeki eşleşme sayısı.</summary>
    public int FindCount(string text, bool matchCase = false) => CodeFind.FindAll(_buf.Doc, text, matchCase).Count;

    /// <summary>
    /// Seçili metin aranan metinle eşleşiyorsa onu <paramref name="replacement"/> ile değiştirir ve sonrakine geçer (true döner);
    /// eşleşmiyorsa yalnız sonraki eşleşmeyi seçer (false döner).
    /// </summary>
    public bool Replace(string find, string replacement, bool matchCase = false)
    {
        if (_readOnly) return false;
        bool replaced = false;
        if (_buf.HasSelection && CodeFind.Matches(_buf.SelectedText, find, matchCase))
        {
            _buf.ReplaceRange(_buf.SelStart, _buf.SelEnd, replacement ?? "");
            replaced = true;
        }
        Find(find, matchCase, true);
        return replaced;
    }

    /// <summary>Bütün eşleşmeleri tek geri alma adımıyla değiştirir; değiştirilen sayıyı döner.</summary>
    public int ReplaceAll(string find, string replacement, bool matchCase = false)
    {
        if (_readOnly) return 0;
        return _buf.ReplaceMatches(CodeFind.FindAll(_buf.Doc, find, matchCase), replacement ?? "");
    }

    /// <summary>Üstte Bul çubuğunu açar (Ctrl+F); <paramref name="replace"/> true ise değiştirme satırıyla (Ctrl+H).</summary>
    public void ShowFind(bool replace = false)
    {
        var bar = EnsureBar();
        bar.Mode = replace && !_readOnly ? CodeFindBar.BarMode.Replace : CodeFindBar.BarMode.Find;
        if (_buf.HasSelection && _buf.SelStart.Line == _buf.SelEnd.Line && _buf.SelectedText.Length <= 200)
        {
            _findQuery = _buf.SelectedText;
            bar.SetQuery(_findQuery);
        }
        bar.Visible = true;
        bar.BringToFront();
        PositionBar();
        RefreshFind(false);
        bar.FocusField(true);
        Invalidate();
    }

    /// <summary>Satıra git çubuğunu açar (Ctrl+G).</summary>
    public void ShowGoTo()
    {
        var bar = EnsureBar();
        bar.GoToMax = LineCount;
        bar.Mode = CodeFindBar.BarMode.GoTo;
        bar.Visible = true;
        bar.BringToFront();
        PositionBar();
        bar.FocusField(true);
        Invalidate();
    }

    /// <summary>Bul / satıra git çubuğunu kapatır ve odağı düzenleyiciye verir.</summary>
    public void CloseFind()
    {
        if (_bar == null || !_bar.Visible) return;
        _bar.Visible = false;
        _matches.Clear();
        OndaTooltip.Hide();
        Focus();
        Invalidate();
    }

    // ---------------- iç ----------------

    CodeFindBar EnsureBar()
    {
        if (_bar != null) return _bar;
        var b = new CodeFindBar { Visible = false };
        b.QueryChanged += () => { _findQuery = b.Query; RefreshFind(true); };
        b.CaseChanged += () => { _findCase = b.MatchCase; RefreshFind(true); };
        b.FindRequested += fwd => FindNextFromBar(fwd);
        b.ReplaceRequested += () => ReplaceFromBar(false);
        b.ReplaceAllRequested += () => ReplaceFromBar(true);
        b.GoToRequested += line => { CloseFind(); GoToLine(line); };
        b.CloseRequested += CloseFind;
        b.ModeChanged += () => { PositionBar(); RefreshFind(false); };
        Controls.Add(b);
        _bar = b;
        return b;
    }

    void PositionBar()
    {
        if (_bar == null) return;
        _bar.FitTo(Math.Max(Dpi(160), Width - Dpi(36)));
        _bar.Location = new Point(Math.Max(Dpi(8), Width - _bar.Width - Dpi(18)), Dpi(8));
    }

    void RefreshFind(bool select)
    {
        if (_bar == null || !_bar.Visible || _bar.Mode == CodeFindBar.BarMode.GoTo) { _matches.Clear(); return; }
        _matches = CodeFind.FindAll(_buf.Doc, _findQuery, _findCase);
        _matchesDirty = false;
        if (select && _matches.Count > 0)
        {
            int i = CodeFind.Next(_matches, _buf.SelStart, true);
            if (i >= 0) _buf.Select(_matches[i].Start, _matches[i].End);
        }
        UpdateFindStatus();
        Invalidate();
    }

    void UpdateFindStatus()
    {
        if (_bar == null || !_bar.Visible || _bar.Mode == CodeFindBar.BarMode.GoTo) return;
        if (_findQuery.Length == 0) { _bar.SetStatus("", false); return; }
        if (_matches.Count == 0) { _bar.SetStatus(OndaStrings.Current.CodeNoResults, true); return; }
        int i = CodeFind.IndexOf(_matches, _buf.SelStart, _buf.SelEnd);
        string total = _matches.Count >= CodeFind.MaxMatches ? CodeFind.MaxMatches + "+" : _matches.Count.ToString();
        _bar.SetStatus((i >= 0 ? (i + 1).ToString() : "–") + " / " + total, false);
    }

    void FindNextFromBar(bool forward)
    {
        if (_bar != null && _bar.Visible && _bar.Mode != CodeFindBar.BarMode.GoTo)
        {
            if (_matchesDirty) RefreshFind(false);
            int i = CodeFind.Next(_matches, forward ? _buf.SelEnd : _buf.SelStart, forward);
            if (i >= 0) _buf.Select(_matches[i].Start, _matches[i].End);
        }
        else if (_findQuery.Length > 0) Find(_findQuery, _findCase, forward);
    }

    void ReplaceFromBar(bool all)
    {
        if (_readOnly || _findQuery.Length == 0 || _bar == null) return;
        string repl = _bar.Replacement;
        if (all) ReplaceAll(_findQuery, repl, _findCase);
        else Replace(_findQuery, repl, _findCase);
        RefreshFind(false);
    }
}
