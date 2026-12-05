using System.ComponentModel;

namespace Onda;

[System.Drawing.ToolboxBitmap(typeof(OndaCodeEditor))]
public partial class OndaCodeEditor
{
    OndaPopup? _popup;
    CodeCompletionList? _clist;
    CompletionFilter? _cfilter;
    Form? _chooked;

    /// <summary>
    /// Otomatik tamamlama sağlayıcısı. Yazarken (ya da Ctrl+Space ile) çağrılır; döndürdüğü öneriler yazılan sözcüğe göre
    /// düzenleyici tarafından süzülür ve sıralanır. null ise tamamlama kapalıdır.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<OndaCompletionContext, IEnumerable<OndaCompletionItem>>? CompletionProvider { get; set; }

    bool IsCompletionOpen => _popup != null && _popup.Visible;

    /// <summary>Öneri listesini açar (Ctrl+Space); sözcük boşsa bütün öneriler listelenir.</summary>
    public void ShowCompletion() => OpenCompletion(true);

    void OpenCompletion(bool isExplicit)
    {
        if (_readOnly || CompletionProvider == null || !IsHandleCreated || !Focused) { HideCompletion(); return; }
        var doc = _buf.Doc;
        var p = _buf.Caret;
        string line = doc[p.Line];
        int ws = CodeText.WordStart(line, p.Col);
        string word = line.Substring(ws, p.Col - ws);
        if (!isExplicit)
        {
            if (_buf.HasSelection || (p.Col > 0 && _buf.Syntax.KindAt(p.Line, p.Col - 1) == CodeTokenKind.Comment)) { HideCompletion(); return; }
            if (word.Length == 0 && !(p.Col > 0 && line[p.Col - 1] == '.')) { HideCompletion(); return; }
        }
        IEnumerable<OndaCompletionItem>? items;
        try { items = CompletionProvider(new OndaCompletionContext(this, p.Line + 1, p.Col + 1, line, word, isExplicit)); }
        catch { HideCompletion(); return; }
        var list = CodeFind.FilterCompletions(items, word);
        if (list.Count == 0 || (!isExplicit && list.Count == 1 && OndaText.Fold(list[0].Label) == OndaText.Fold(word))) { HideCompletion(); return; }

        _clist ??= CreateCompletionList();
        _clist.SetItems(list, word);
        var size = new Size(_clist.PreferredWidth(), _clist.PreferredHeight(8));
        _popup ??= new OndaPopup(_clist);
        _popup.ShowAt(this, CellRect(new CodePos(p.Line, ws)), size);
        if (!IsCompletionOpen) return;
        if (_cfilter == null)
        {
            _cfilter = new CompletionFilter(this);
            Application.AddMessageFilter(_cfilter);
            _chooked = FindForm();
            if (_chooked != null)
            {
                _chooked.Deactivate += OwnerChanged;
                _chooked.Move += OwnerChanged;
            }
        }
    }

    CodeCompletionList CreateCompletionList()
    {
        var l = new CodeCompletionList(this);
        l.RowClicked += i => { _clist!.Select(i); AcceptCompletion(); };
        return l;
    }

    void OwnerChanged(object? s, EventArgs e) => HideCompletion();

    void HideCompletion()
    {
        if (_popup == null || !_popup.Visible) return;
        _popup.Hide();
        if (_cfilter != null) { Application.RemoveMessageFilter(_cfilter); _cfilter = null; }
        if (_chooked != null)
        {
            _chooked.Deactivate -= OwnerChanged;
            _chooked.Move -= OwnerChanged;
            _chooked = null;
        }
    }

    void DisposeCompletion()
    {
        HideCompletion();
        _popup?.Dispose();
        _popup = null;
        _clist = null;
    }

    void AcceptCompletion()
    {
        var item = _clist?.Selected;
        HideCompletion();
        if (item == null || _readOnly) return;
        var p = _buf.Caret;
        int ws = CodeText.WordStart(_buf.Doc[p.Line], p.Col);
        _buf.ReplaceRange(new CodePos(p.Line, ws), p, item.InsertText ?? item.Label);
    }

    bool HandleCompletionKey(KeyEventArgs e)
    {
        if (!IsCompletionOpen || _clist == null) return false;
        if (e.Control || e.Alt) { if (e.KeyCode != Keys.Space) HideCompletion(); return false; }
        switch (e.KeyCode)
        {
            case Keys.Up: _clist.Step(-1); return true;
            case Keys.Down: _clist.Step(1); return true;
            case Keys.PageUp: _clist.Step(-8); return true;
            case Keys.PageDown: _clist.Step(8); return true;
            case Keys.Enter:
            case Keys.Tab: AcceptCompletion(); return true;
            case Keys.Escape: HideCompletion(); return true;
            case Keys.Left: case Keys.Right: case Keys.Home: case Keys.End: HideCompletion(); return false;
            default: return false;
        }
    }

    void AfterTyping(string s)
    {
        char c = s[0];
        bool word = CodeText.IsWordChar(c);
        if (IsCompletionOpen)
        {
            if (word || c == '.') OpenCompletion(false); else HideCompletion();
            return;
        }
        if (_autoComplete && CompletionProvider != null && (word || c == '.')) OpenCompletion(false);
    }

    void AfterDelete() { if (IsCompletionOpen) OpenCompletion(false); }

    void AfterEnter() => HideCompletion();

    /// <summary>Düzenleyicinin ve listenin dışına tıklanınca listeyi kapatır.</summary>
    sealed class CompletionFilter : IMessageFilter
    {
        readonly OndaCodeEditor _o;
        public CompletionFilter(OndaCodeEditor o) { _o = o; }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
            {
                var c = Control.FromHandle(m.HWnd);
                var pop = _o._popup;
                bool inside = c != null && (c == _o || _o.Contains(c) || c == pop || (pop != null && pop.Contains(c)));
                if (!inside && _o.IsHandleCreated) _o.BeginInvoke(new Action(_o.HideCompletion));
            }
            return false;
        }
    }
}

/// <summary>Otomatik tamamlama listesi: tür rozeti, eşleşen harfleri vurgulu etiket, sağda soluk ayrıntı.</summary>
[ToolboxItem(false)]
internal sealed class CodeCompletionList : Control
{
    readonly Control _owner;
    List<OndaCompletionItem> _items = new();
    IReadOnlyList<(int Start, int Length)>[] _hl = Array.Empty<IReadOnlyList<(int, int)>>();
    int _sel, _scroll, _hover = -1;

    public event Action<int>? RowClicked;

    public CodeCompletionList(Control owner)
    {
        _owner = owner;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        BackColor = OndaTheme.Colors.Surface;
    }

    static OndaPalette C => OndaTheme.Colors;
    int Dpi(int px) => OndaDpi.ScaleFor(px, _owner.DeviceDpi);
    float Dpi(float px) => OndaDpi.ScaleFor(px, _owner.DeviceDpi);
    int RowH => Dpi(26);
    int Pad => Dpi(4);

    public OndaCompletionItem? Selected => _sel >= 0 && _sel < _items.Count ? _items[_sel] : null;

    public void SetItems(List<OndaCompletionItem> items, string word)
    {
        _items = items;
        var words = OndaText.Words(word);
        _hl = new IReadOnlyList<(int, int)>[items.Count];
        for (int i = 0; i < items.Count; i++) _hl[i] = OndaText.Highlights(items[i].Label, words);
        _sel = 0; _scroll = 0; _hover = -1;
        BackColor = C.Surface;
        Invalidate();
    }

    public int PreferredWidth()
    {
        int w = 0;
        for (int i = 0; i < Math.Min(_items.Count, 60); i++)
        {
            int lw = Gfx.Measure(_items[i].Label, OndaTheme.Font).Width;
            int dw = _items[i].Detail.Length > 0 ? Gfx.Measure(_items[i].Detail, OndaTheme.FontSmall).Width + Dpi(24) : 0;
            w = Math.Max(w, lw + dw);
        }
        return MathX.Clamp(w + Dpi(60), Dpi(260), Dpi(520));
    }

    public int PreferredHeight(int maxRows) => Math.Min(_items.Count, maxRows) * RowH + Pad * 2 + Dpi(2);

    int Total => _items.Count * RowH + Pad * 2;
    int MaxScroll => Math.Max(0, Total - (Height - Dpi(2)));

    public void Select(int i) { _sel = MathX.Clamp(i, 0, Math.Max(0, _items.Count - 1)); Invalidate(); }

    public void Step(int dir)
    {
        if (_items.Count == 0) return;
        _sel = MathX.Clamp(_sel + dir, 0, _items.Count - 1);
        int top = Pad + _sel * RowH, bottom = top + RowH, view = Height - Dpi(2);
        if (top < _scroll + Pad) _scroll = Math.Max(0, top - Pad);
        else if (bottom + Pad > _scroll + view) _scroll = bottom + Pad - view;
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
        Invalidate();
    }

    int RowAt(int y)
    {
        int i = (y + _scroll - Pad) / RowH;
        return y + _scroll < Pad || i < 0 || i >= _items.Count ? -1 : i;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = RowAt(e.Y);
        if (h != _hover) { _hover = h; if (h >= 0) _sel = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = RowAt(e.Y);
        if (e.Button == MouseButtons.Left && i >= 0) RowClicked?.Invoke(i);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _scroll = MathX.Clamp(_scroll + (e.Delta > 0 ? -2 : 2) * RowH, 0, MaxScroll);
        Invalidate();
    }

    static (string Letter, Color Color) Badge(OndaCompletionKind k)
    {
        var c = C;
        return k switch
        {
            OndaCompletionKind.Keyword => ("K", ColorX.Readable(c.Primary)),
            OndaCompletionKind.Table => ("T", c.Warning),
            OndaCompletionKind.Column => ("C", c.Success),
            OndaCompletionKind.Function => ("ƒ", ColorX.Blend(c.Danger, c.Primary, 0.5f)),
            OndaCompletionKind.Variable => ("x", ColorX.Blend(c.Warning, c.Danger, 0.6f)),
            OndaCompletionKind.Snippet => ("S", c.TextMuted),
            OndaCompletionKind.Property => ("P", ColorX.Readable(c.Info)),
            _ => ("A", c.TextMuted),
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);
        int dotW = Gfx.Measure(".", OndaTheme.Font).Width;
        int W(string s) => s.Length == 0 ? 0 : Gfx.Measure(s + ".", OndaTheme.Font).Width - dotW;
        const TextFormatFlags rightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        for (int i = 0; i < _items.Count; i++)
        {
            int y = Pad + i * RowH - _scroll;
            if (y + RowH < 0 || y > Height) continue;
            var it = _items[i];
            var row = new Rectangle(Pad, y, Width - Pad * 2 - Dpi(4), RowH);
            if (i == _sel) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 30), row, Dpi(6f));
            var (letter, col) = Badge(it.Kind);
            var badge = new RectangleF(row.X + Dpi(6), row.Y + (row.Height - Dpi(18)) / 2f, Dpi(18), Dpi(18));
            Gfx.FillRound(g, ColorX.Alpha(col, 38), badge, Dpi(5f));
            Gfx.Text(g, letter, OndaTheme.FontSemiboldSmall, Rectangle.Round(badge), col, Gfx.Center);

            int tx = row.X + Dpi(32);
            int detailW = it.Detail.Length > 0 ? Math.Min(Gfx.Measure(it.Detail, OndaTheme.FontSmall).Width, row.Width / 2) : 0;
            var labelRect = new Rectangle(tx, row.Y, row.Width - (tx - row.X) - detailW - Dpi(16), row.Height);
            foreach (var (start, len) in _hl[i])
            {
                int x1 = tx + W(it.Label.Substring(0, start));
                int x2 = Math.Min(tx + W(it.Label.Substring(0, start + len)), labelRect.Right);
                if (x2 > x1)
                    Gfx.FillRound(g, ColorX.Alpha(c.Primary, OndaTheme.Mode == OndaThemeMode.Dark ? 80 : 46),
                        new RectangleF(x1 - Dpi(1), row.Y + (row.Height - Dpi(18)) / 2f, x2 - x1 + Dpi(2), Dpi(18)), Dpi(4f));
            }
            Gfx.Text(g, it.Label, OndaTheme.Font, labelRect, c.Text);
            if (detailW > 0)
                Gfx.Text(g, it.Detail, OndaTheme.FontSmall, new Rectangle(row.Right - detailW - Dpi(10), row.Y, detailW, row.Height), c.TextMuted, rightFlags);
        }
        if (MaxScroll > 0)
        {
            float trackH = Height - Dpi(12f), thumb = Math.Max(Dpi(24f), trackH * Height / Total);
            float ty = Dpi(6f) + (trackH - thumb) * (_scroll / (float)MaxScroll);
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 110), new RectangleF(Width - Dpi(6f), ty, Dpi(3f), thumb), Dpi(1.5f));
        }
    }
}
