using System.Diagnostics;

namespace Onda;

/// <summary>Bir sonuç: alanın kendisi, tablo hücresi (satır null ise kolon başlığı) ya da sekme/bölüm başlığı.</summary>
internal readonly struct FindHit
{
    public FindHit(object? item, OndaGridColumn? column) { Item = item; Column = column; }
    public object? Item { get; }
    public OndaGridColumn? Column { get; }
}

/// <summary>Bir pencerede açık arama: aranacak yerleri toplar, tabloları parça parça tarar, sonuçlar arasında gezer.</summary>
internal sealed class FindSession
{
    /// <summary>Aranan bir yer ve oradaki sonuçlar.</summary>
    internal sealed class Source
    {
        public Control Control = null!;
        /// <summary>Başlığın kendisi arandığında: <see cref="OndaTabPage"/> ya da <see cref="OndaAccordionSection"/>.</summary>
        public object? Heading;
        /// <summary>İçinde bulunduğu sekmeler ve bölümler (sayıları başlıklarında görünür).</summary>
        public List<object> Pages = new();
        public List<FindHit> Hits = new();
        public string Name = "";

        // tablo taraması
        public OndaGrid.FindQuery? Query;
        public IReadOnlyList<object>? Rows;
        public int Row;
        public bool Scanning => Rows != null && Row < Rows.Count;
    }

    /// <summary>En çok sonuç; aşılınca tarama durur ve sayı "10.000+" yazılır.</summary>
    internal const int MaxHits = 10000;
    const int SliceMs = 10;

    readonly FindEngine _engine;
    readonly Control? _origin;
    readonly FindBar _bar;
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 1 };
    readonly List<OndaGrid> _watched = new();
    readonly List<Control> _painted = new();
    List<Source> _sources = new();
    List<object> _pages = new();
    string[] _words = Array.Empty<string>();
    Source? _cur;
    int _curHit;
    Control? _anchor;
    int _pendingStep;
    bool _rebuild, _moved, _closed, _going;

    public FindSession(FindEngine engine, Form form, Control? origin)
    {
        _engine = engine;
        Form = form;
        _origin = origin != null && form.Contains(origin) ? origin : null;
        _anchor = _origin;
        _bar = new FindBar { RightToLeft = form.RightToLeft };
        _bar.QueryChanged += Search;
        _bar.StepRequested += Step;
        _bar.CloseRequested += () => _engine.Close(true);
        _bar.Entered += Rebuild;
        _timer.Tick += (_, _) => Tick();
        form.Disposed += OnFormGone;
        form.VisibleChanged += OnFormGone;
        form.Layout += OnFormLayout;
        if (form is OndaShell shell) shell.Navigated += OnNavigated;
        form.Controls.Add(_bar);
        _bar.BringToFront();
        Place();
    }

    public Form Form { get; }
    public string Query => _bar.Query;
    public bool IsNew { get; private set; } = true;
    public bool Owns(Control c) => _bar.Contains(c);

    // ---- testler
    internal FindBar Bar => _bar;
    internal IReadOnlyList<Source> Sources => _sources;
    internal int Count => _sources.Sum(s => s.Hits.Count);
    internal int Position => _cur == null ? 0 : _sources.TakeWhile(s => s != _cur).Sum(s => s.Hits.Count) + _curHit + 1;
    internal (Control Control, FindHit Hit, object? Heading)? Current => _cur == null ? null : (_cur.Control, _cur.Hits[_curHit], _cur.Heading);
    internal bool Scanning => _sources.Any(s => s.Scanning);
    internal void ScanAll() { while (Scanning || _rebuild) Tick(); }

    public void Focus(string query)
    {
        IsNew = false;
        _bar.SetQuery(query);
        _bar.FocusField();
    }

    // ---------------- Arama ----------------

    void Search()
    {
        _moved = false;
        _pendingStep = 0;
        _restore = null;
        Build();
        Tick();
    }

    /// <summary>Veri ya da sayfa değişti: üstünde durulan sonuç korunarak yeniden aranır.</summary>
    void Rebuild()
    {
        if (_closed || _going) return;
        _rebuild = true;
        _timer.Start();
    }

    void Build()
    {
        _rebuild = false;
        var was = Current;
        _words = OndaText.Words(_bar.Query);
        foreach (var g in _watched) g.ViewChanged -= OnGridChanged;
        _watched.Clear();
        _cur = null;
        var old = _pages;
        _sources = new List<Source>();
        _pages = new List<object>();
        if (_words.Length > 0)
        {
            // çekmece açıkken altındaki form perdelidir
            Control root = Form.Controls.OfType<DrawerHost>().FirstOrDefault(d => d.Visible) is { } drawer ? drawer : Form;
            Collect(root, new List<object>());
        }
        foreach (var p in old) if (!_pages.Contains(p)) ClearPage(p);
        if (_moved && was is { } w)
            foreach (var s in _sources)
                if (s.Control == w.Control && s.Heading == w.Heading)
                {
                    int i = s.Query == null ? 0 : s.Hits.FindIndex(h => h.Item == null && w.Hit.Item == null && h.Column == w.Hit.Column);
                    if (i >= 0) { _cur = s; _curHit = i; }
                    else if (w.Hit.Item != null) _restore = w.Hit;
                }
        PaintMarks();
        _timer.Start();
    }

    // Yeniden aranınca üstünde durulan hücre taramada yeniden bulunana kadar burada bekler
    FindHit? _restore;

    void Collect(Control parent, List<object> pages)
    {
        bool rtl = parent.RightToLeft == RightToLeft.Yes;
        if (parent is OndaTabs tabs)
        {
            foreach (var p in tabs.TabPages) AddHeading(tabs, p, p.Text, pages);
            foreach (var p in tabs.TabPages) if (!_engine.IsIgnored(p)) Collect(p, Inside(pages, p));
            return;
        }
        if (parent is OndaAccordion acc)
        {
            foreach (var s in acc.Sections)
            {
                AddHeading(acc, s, s.Title + "\n" + s.Subtitle, pages);
                if (s.Body != null) Collect(s.Body, Inside(pages, s));
            }
            return;
        }
        foreach (var c in FindOrder.Reading(parent.Controls.Cast<Control>().Where(Searchable), c => (c.Left, c.Top, c.Width, c.Height), rtl))
        {
            if (c is OndaGrid grid) AddGrid(grid, pages);
            else if (TextsOf(c) is { } texts)
            {
                if (FindOrder.Matches(_words, texts)) Add(c, null, texts[0], pages);
                if (c is OndaCard) Collect(c, pages);
            }
            // kendi iç kutusu olan kontrollerin içine girilmez; adres seçici gibi birleşik olanlara girilir
            else if (c is not (OndaCodeEditor or OndaRichTextEditor or OndaMentionBox or OndaListView or OndaTreeView or OndaSideMenu)) Collect(c, pages);
        }
    }

    List<object> Inside(List<object> pages, object page)
    {
        _pages.Add(page);
        return new List<object>(pages) { page };
    }

    // Program gizlediyse aranmaz: yetkisi olmadığı için gizlenmiş bir alan aramayla ortaya çıkmamalı
    bool Searchable(Control c) => c != _bar && !_engine.IsIgnored(c) && (FieldAccess.ShownItself(c) || _engine.IsIncluded(c));

    /// <summary>Kontrolün ekranda okunan yazıları (ilki adı); aranacak yazısı olan bir kontrol değilse null.</summary>
    static string?[]? TextsOf(Control c) => c switch
    {
        OndaTextBox { Kind: OndaInputKind.Password } p => new[] { p.Label },
        OndaInputBase i => new[] { i.Label, i.Text },
        OndaCheckableControl or OndaButton or OndaLabel => new[] { c.Text },
        OndaBadge b => new[] { b.Shown },
        OndaCard k => new[] { k.Title },
        OndaSegmented s => new[] { string.Join("\n", s.Items) },
        OndaTagBox t => new[] { string.Join("\n", t.Tags) },
        _ => null,
    };

    Source Add(Control c, object? heading, string? name, List<object> pages)
    {
        var s = new Source { Control = c, Heading = heading, Pages = pages, Name = (name ?? "").Split('\n')[0] };
        s.Hits.Add(default);
        _sources.Add(s);
        return s;
    }

    void AddHeading(Control owner, object page, string text, List<object> pages)
    {
        if (FindOrder.Matches(_words, text)) Add(owner, page, text, pages);
    }

    void AddGrid(OndaGrid g, List<object> pages)
    {
        var s = new Source { Control = g, Pages = pages, Name = FieldAccess.LabelOf(g), Query = new OndaGrid.FindQuery(_words) };
        if (g.ShowHeader) foreach (var col in g.FindColumns) if (s.Query.MatchesHeader(col)) s.Hits.Add(new FindHit(null, col));
        s.Rows = g.FindRows();
        _sources.Add(s);
        g.ViewChanged += OnGridChanged;
        _watched.Add(g);
    }

    void OnGridChanged(object? sender, EventArgs e) => Rebuild();
    void OnNavigated(object? sender, OndaNavigatedEventArgs e) { Place(); Rebuild(); }

    // ---------------- Tablo taraması ----------------

    // Yazarken pencere takılmasın: her seferinde birkaç milisaniye taranır, kalanı sıradaki zamanlayıcı vuruşuna bırakılır
    void Tick()
    {
        if (_closed) return;
        if (_rebuild) Build();
        var clock = Stopwatch.StartNew();
        int total = Count;
        foreach (var s in _sources)
        {
            if (!s.Scanning) continue;
            var g = (OndaGrid)s.Control;
            if (g.IsDisposed) { s.Rows = null; continue; }
            var cols = g.FindColumns;
            while (s.Scanning && total < MaxHits)
            {
                var item = s.Rows![s.Row++];
                foreach (var col in cols)
                    if (s.Query!.MatchesCell(g, col, item))
                    {
                        s.Hits.Add(new FindHit(item, col));
                        total++;
                        if (_restore is { } r && ReferenceEquals(r.Item, item) && r.Column == col) { _cur = s; _curHit = s.Hits.Count - 1; _restore = null; }
                    }
                if (clock.ElapsedMilliseconds >= SliceMs) goto pause;
            }
            if (total >= MaxHits) { foreach (var x in _sources) x.Rows = null; Full = true; break; }
        }
        _timer.Stop();
        _restore = null;
    pause:
        if (total < MaxHits) Full = false;
        Settle();
        if (_pendingStep != 0 && (Count > 0 || !Scanning)) { int d = _pendingStep; _pendingStep = 0; if (Count > 0) Step(d); }
        PaintMarks();
    }

    internal bool Full { get; private set; }

    // Yazarken: imlecin bulunduğu yerden sonraki ilk görünen sonuç seçilir. Sekme değiştirilmez, bunun için Enter gerekir.
    void Settle()
    {
        if (_moved || _restore != null) return;
        int from = _anchor == null ? 0 : Math.Max(0, _sources.FindIndex(s => s.Control == _anchor || s.Control.Contains(_anchor)));
        if (_cur != null && (_sources.IndexOf(_cur) >= from || Scanning)) return;
        for (int pass = 0; pass < 2; pass++)
            for (int i = pass == 0 ? from : 0; i < (pass == 0 ? _sources.Count : from); i++)
            {
                var s = _sources[i];
                if (s.Hits.Count == 0 || !s.Control.Visible) continue;
                if (s.Heading == null && s.Query == null) FieldAccess.ScrollIntoView(s.Control);
                (_cur, _curHit) = (s, 0);
                if (s.Query != null) Quiet(() => ((OndaGrid)s.Control).FindReveal(s.Hits[0].Item, s.Hits[0].Column!));
                Place();
                return;
            }
    }

    // Gruplu satırı açmak görünümü yeniler: bu bizim işimizdir, yeniden aratmaz
    bool Quiet(Func<bool> action)
    {
        bool was = _going;
        _going = true;
        try { return action(); } finally { _going = was; }
    }

    // ---------------- Gezinme ----------------

    public void Step(int dir)
    {
        if (_rebuild) Tick();
        if (_words.Length == 0) return;
        if (Count == 0)
        {
            if (Scanning) _pendingStep = dir; else System.Media.SystemSounds.Beep.Play();
            return;
        }
        if (!_moved && _cur == null)
        {
            // görünen sonuç yoktu: ilk Enter imlecin bulunduğu yerden sonraki ilk sonuca gider
            int from = _anchor == null ? 0 : Math.Max(0, _sources.FindIndex(s => s.Control == _anchor || s.Control.Contains(_anchor)));
            var first = _sources.Skip(from).Concat(_sources.Take(from)).First(s => s.Hits.Count > 0);
            (_cur, _curHit) = (first, 0);
        }
        else Move(dir);
        _moved = true;
        Go();
        PaintMarks();
        _bar.Announce(Describe());
    }

    void Move(int dir)
    {
        int i = _cur == null ? -1 : _sources.IndexOf(_cur), h = _curHit + dir;
        while (i < 0 || h < 0 || h >= _sources[i].Hits.Count)
        {
            i = (i + dir + _sources.Count) % _sources.Count;
            h = dir > 0 ? 0 : _sources[i].Hits.Count - 1;
        }
        (_cur, _curHit) = (_sources[i], h);
    }

    /// <summary>Üstünde durulan sonucu ekrana getirir: sekmesini ve bölümünü açar, kaydırır. Odak çubukta kalır.</summary>
    void Go()
    {
        if (_cur is not { } s || s.Control.IsDisposed) { Rebuild(); return; }
        var c = s.Control;
        var hit = s.Hits[_curHit];
        _anchor = c;
        bool shown = Quiet(() =>
        {
            FieldAccess.ShowParents(c);
            if (!c.Visible) _engine.Reveal(c);
            if (!c.Visible) return false;
            if (s.Heading is OndaTabPage page) ((OndaTabs)c).SelectedTab = page;
            else if (s.Heading is OndaAccordionSection sec) ((OndaAccordion)c).ExpandNow(sec);
            FieldAccess.ScrollIntoView(c);
            if (s.Heading is OndaAccordionSection sc) ((OndaAccordion)c).ScrollIntoView(((OndaAccordion)c).SectionHeader(((OndaAccordion)c).Sections.IndexOf(sc)));
            if (s.Query != null && !((OndaGrid)c).FindReveal(hit.Item, hit.Column!)) { _rebuild = true; _timer.Start(); }
            return true;
        });
        if (!shown) OndaToast.Info(string.Format(OndaStrings.Current.FindHiddenFormat, NameOf(s, hit)));
        _bar.BringToFront();
        Place();
    }

    static string NameOf(Source s, FindHit hit) => hit.Column != null ? hit.Column.Caption : s.Name;

    string Describe()
    {
        if (_cur == null) return "";
        var hit = _cur.Hits[_curHit];
        string value = _cur.Heading != null ? "" : hit.Item != null ? ((OndaGrid)_cur.Control).GetText(hit.Column!, hit.Item)
            : _cur.Control is OndaInputBase i and not OndaTextBox { Kind: OndaInputKind.Password } ? i.Text : "";
        return _bar.Status + ": " + NameOf(_cur, hit) + (value.Length > 0 ? ", " + value : "");
    }

    // ---------------- İşaretler ----------------

    void PaintMarks()
    {
        var keep = new HashSet<Control>();
        foreach (var s in _sources)
        {
            var c = s.Control;
            if (s.Heading != null || s.Hits.Count == 0 || c.IsDisposed) continue;
            var mark = s == _cur ? FindMark.Current : FindMark.Match;
            keep.Add(c);
            if (!_painted.Contains(c)) { _painted.Add(c); if (c is not OndaControl) c.Paint += OnOtherPaint; }
            if (c is OndaGrid g) g.SetFind(s.Query, s == _cur ? s.Hits[_curHit].Item : null, s == _cur ? s.Hits[_curHit].Column : null);
            else if (c is OndaControl o) o.FindMark = mark;
            else c.Invalidate();
        }
        foreach (var c in _painted.ToArray()) if (!keep.Contains(c)) { _painted.Remove(c); ClearMark(c); }

        foreach (var p in _pages)
        {
            int n = 0;
            var title = FindMark.None;
            foreach (var s in _sources)
            {
                if (s.Pages.Contains(p)) n += s.Hits.Count;
                if (s.Heading == p) title = s == _cur ? FindMark.Current : FindMark.Match;
            }
            if (p is OndaTabPage t) { t.FindCount = n; t.FindTitle = title; }
            else if (p is OndaAccordionSection a) { a.FindCount = n; a.FindTitle = title; }
        }

        int total = Count, at = Position;
        string count = total.ToString("N0") + (Full ? "+" : "");
        _bar.SetStatus(_words.Length == 0 ? "" : total == 0 ? Scanning ? "…" : OndaStrings.Current.FindNone
            : (at > 0 ? at.ToString("N0") + " / " + count : OndaStrings.Format(OndaStrings.Current.FindCountFormat, count)) + (Scanning ? "…" : ""),
            _words.Length > 0 && total == 0 && !Scanning, total > 0);
    }

    static void ClearPage(object p)
    {
        if (p is OndaTabPage t) { t.FindCount = 0; t.FindTitle = FindMark.None; }
        else if (p is OndaAccordionSection a) { a.FindCount = 0; a.FindTitle = FindMark.None; }
    }

    void ClearMark(Control c)
    {
        if (c is OndaGrid g) g.SetFind(null);
        else if (c is OndaControl o) o.FindMark = FindMark.None;
        else { c.Paint -= OnOtherPaint; if (!c.IsDisposed) c.Invalidate(); }
    }

    // OndaControl olmayanlar (etiket, kart) kendi çizimlerinden sonra buradan işaretlenir
    void OnOtherPaint(object? sender, PaintEventArgs e)
    {
        var c = (Control)sender!;
        float k = c.DeviceDpi / 96f;
        var r = c is OndaCard card ? Rectangle.Inflate(card.TitleBar, -(int)(6 * k), -(int)(7 * k)) : c.ClientRectangle;
        FindPaint.Mark(e.Graphics, r, _cur?.Control == c ? FindMark.Current : FindMark.Match, 5 * k, k, true);
    }

    // ---------------- Çubuğun yeri ----------------

    void OnFormLayout(object? sender, LayoutEventArgs e) => Place();

    void Place()
    {
        if (_closed || Form.IsDisposed) return;
        int Px(int n) => OndaDpi.ScaleFor(n, Form.DeviceDpi);
        var area = Form is OndaShell { CurrentPage: { Visible: true, Parent: not null } page }
            ? Form.RectangleToClient(page.Parent.RectangleToScreen(page.Bounds)) : Rectangle.Intersect(Form.ClientRectangle, Form.DisplayRectangle);
        if (area.Width <= 0 || area.Height <= 0) return;
        var size = new Size(Math.Min(Px(380), Math.Max(Px(200), area.Width - Px(24))), Px(42));
        int x = Form.RightToLeft == RightToLeft.Yes ? area.X + Px(12) : area.Right - size.Width - Px(12);
        var r = new Rectangle(new Point(x, area.Y + Px(10)), size);
        // bulunan yerin üstünü örtmesin
        if (CurrentBounds() is { } hit && hit.IntersectsWith(Rectangle.Inflate(r, Px(4), Px(4)))) r.Y = Math.Max(area.Y, area.Bottom - size.Height - Px(12));
        if (_bar.Bounds != r) _bar.Bounds = r;
    }

    /// <summary>Üstünde durulan sonucun formdaki yeri.</summary>
    internal Rectangle? CurrentBounds()
    {
        if (_cur is not { } s || !s.Control.Visible || !s.Control.IsHandleCreated) return null;
        var c = s.Control;
        var hit = s.Hits[_curHit];
        var r = c switch
        {
            OndaGrid g => g.FindBounds(hit.Item, hit.Column!),
            OndaTabs t when s.Heading is OndaTabPage p => t.TabRect(t.TabPages.IndexOf(p)),
            OndaAccordion a when s.Heading is OndaAccordionSection sec => a.SectionHeader(a.Sections.IndexOf(sec)),
            OndaCard k => k.TitleBar,
            _ => c.ClientRectangle,
        };
        return Form.RectangleToClient(c.RectangleToScreen(r));
    }

    // ---------------- Kapanış ----------------

    void OnFormGone(object? sender, EventArgs e)
    {
        if (Form.Visible && !Form.IsDisposed) return;
        _engine.Closed(this);
        Close(false);
    }

    public void Close(bool focusResult)
    {
        if (_closed) return;
        bool hadFocus = _bar.ContainsFocus;
        var target = _cur;
        var hit = target != null ? target.Hits[_curHit] : default;
        _closed = true;
        _timer.Dispose();
        foreach (var g in _watched) g.ViewChanged -= OnGridChanged;
        foreach (var c in _painted) ClearMark(c);
        foreach (var p in _pages) ClearPage(p);
        _painted.Clear();
        Form.Disposed -= OnFormGone;
        Form.VisibleChanged -= OnFormGone;
        Form.Layout -= OnFormLayout;
        if (Form is OndaShell shell) shell.Navigated -= OnNavigated;
        if (focusResult && hadFocus && !Form.IsDisposed && !Land(target, hit)) Land(_origin);
        if (!Form.IsDisposed) Form.Controls.Remove(_bar);
        _bar.Dispose();
    }

    // İmleç sonuçta kalır: alana odaklanılır, hücre seçilir; düz yazıysa ardından gelen ilk alana gidilir
    bool Land(Source? s, FindHit hit)
    {
        if (s == null || s.Control is not { IsDisposed: false, Visible: true } c) return false;
        if (s.Heading is OndaTabPage page) ((OndaTabs)c).SelectedTab = page;
        else if (s.Heading is OndaAccordionSection sec) ((OndaAccordion)c).Sections[((OndaAccordion)c).Sections.IndexOf(sec)].Expanded = true;
        if (c is OndaGrid g)
        {
            if (!g.CanFocus) return false;
            g.FindSelect(hit.Item, hit.Column!);
            UndoFlash.Show(g, g.FindBounds(hit.Item, hit.Column!));
            return true;
        }
        if (c is not (OndaLabel or OndaCard or OndaBadge))
        {
            if (!Land(c)) return false;
            if (s.Heading == null) UndoFlash.Show(c);
            return true;
        }
        for (var n = Form.GetNextControl(c, true); n != null; n = Form.GetNextControl(n, true))
            if (n != _bar && !_bar.Contains(n) && n.Visible && (n is OndaInputBase || (n.CanSelect && n.TabStop))) return Land(n);
        return false;
    }

    static bool Land(Control? c)
    {
        if (c is not { IsDisposed: false, CanFocus: true, Visible: true }) return false;
        if (c is OndaInputBase i) i.FocusInput(); else c.Focus();
        return c.ContainsFocus;
    }
}
