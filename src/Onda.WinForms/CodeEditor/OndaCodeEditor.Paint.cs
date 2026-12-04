using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

public partial class OndaCodeEditor
{
    sealed class Mk
    {
        public CodePos Start, End;
        public OndaMarkerSeverity Severity;
        public string Message = "";
    }

    List<Mk> _markers = new();
    List<OndaCodeMarker> _markerSource = new();
    bool _bracketDirty = true, _bracketOk;
    CodePos _bracketA, _bracketB;
    bool _barHot;
    int _barDrag; // 0 yok, 1 dikey, 2 yatay

    // ---------------- tanılar ----------------

    /// <summary>Verilen tanıları gösterir (öncekilerin yerine geçer): dalgalı alt çizgi, satır numarası yanında nokta ve üzerine gelince ipucu.</summary>
    public void SetMarkers(IEnumerable<OndaCodeMarker>? markers)
    {
        _markerSource = markers == null ? new List<OndaCodeMarker>() : markers.Where(m => m != null).ToList();
        var doc = _buf.Doc;
        var list = new List<Mk>();
        foreach (var m in _markerSource)
        {
            var s = doc.Clamp(new CodePos(m.Line - 1, m.Column - 1));
            var e = doc.Clamp(new CodePos(m.EndLine - 1, m.EndColumn - 1));
            if (e <= s) e = doc.Clamp(new CodePos(s.Line, s.Col + 1));
            list.Add(new Mk { Start = s, End = e, Severity = m.Severity, Message = m.Message });
        }
        _markers = list;
        OndaTooltip.Hide();
        Invalidate();
    }

    /// <summary>Bütün tanıları kaldırır.</summary>
    public void ClearMarkers() => SetMarkers(null);

    /// <summary>Şu anda gösterilen tanılar.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<OndaCodeMarker> Markers => _markerSource;

    Color SeverityColor(OndaMarkerSeverity s) => s switch
    {
        OndaMarkerSeverity.Error => C.Danger,
        OndaMarkerSeverity.Warning => C.Warning,
        _ => ColorX.Readable(C.Info),
    };

    // ---------------- kaydırma göstergeleri ----------------

    bool HasHBar => MaxScrollX > 0;
    bool HasVBar => MaxScrollY > 0;

    Rectangle VThumb()
    {
        if (!HasVBar) return Rectangle.Empty;
        int trackTop = Dpi(5), trackH = Height - Dpi(10) - (HasHBar ? Dpi(10) : 0);
        int thumbH = Math.Max(Dpi(28), (int)((long)trackH * Height / ContentH));
        thumbH = Math.Min(thumbH, trackH);
        int y = trackTop + (int)((long)(trackH - thumbH) * _scrollY / MaxScrollY);
        int w = _barHot || _barDrag == 1 ? Dpi(8) : Dpi(5);
        return new Rectangle(Width - Dpi(4) - w, y, w, thumbH);
    }

    Rectangle HThumb()
    {
        if (!HasHBar) return Rectangle.Empty;
        int trackL = GutterW + Dpi(5), trackW = Width - trackL - Dpi(10) - (HasVBar ? Dpi(10) : 0);
        int total = MaxVCols * _charW + _charW * 4;
        int thumbW = Math.Max(Dpi(28), (int)((long)trackW * ViewW / Math.Max(1, total)));
        thumbW = Math.Min(thumbW, trackW);
        int x = trackL + (int)((long)(trackW - thumbW) * _scrollX / MaxScrollX);
        int h = _barHot || _barDrag == 2 ? Dpi(8) : Dpi(5);
        return new Rectangle(x, Height - Dpi(4) - h, thumbW, h);
    }

    // ---------------- çizim ----------------

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        EnsureMetrics();
        var c = C;
        float rad = Dpi((float)OndaTheme.Radius);
        var full = new RectangleF(0, 0, Width, Height);
        using (var frame = Gfx.Round(full, rad))
        {
            using (var br = new SolidBrush(c.Surface)) g.FillPath(br, frame);
            var st = g.Save();
            g.SetClip(frame, CombineMode.Intersect);
            PaintBody(g);
            g.Restore(st);
        }
        bool active = Active;
        Gfx.DrawRound(g, active ? ColorX.Alpha(c.Primary, 170) : c.Border, full, rad, active ? 1.5f : 1f);
    }

    bool Active => Focused || (_bar != null && _bar.Visible && _bar.ContainsFocus);

    void PaintBody(Graphics g)
    {
        var c = C;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var doc = _buf.Doc;
        int gw = GutterW, tab = _tabSize;
        int first = Math.Max(0, (_scrollY - PadTop) / _lineH);
        int last = Math.Min(doc.LineCount - 1, (_scrollY + Height - PadTop) / _lineH);
        int Y(int l) => PadTop + l * _lineH - _scrollY;
        int X(int vcol) => TextX0 + vcol * _charW - _scrollX;
        var selS = _buf.SelStart; var selE = _buf.SelEnd;
        bool hasSel = _buf.HasSelection, active = Active;

        // ---- metin alanı (gutter'ın sağı) ----
        var state = g.Save();
        g.SetClip(new Rectangle(gw, 1, Math.Max(0, Width - gw - 1), Math.Max(0, Height - 2)), CombineMode.Intersect);
        int visFirst = Math.Max(0, _scrollX / _charW - 1), visLast = (_scrollX + Width) / _charW + 2;
        int rightEdge = Width - 1;

        // geçerli satır
        if (!hasSel || selS.Line == selE.Line)
        {
            int l = _buf.Caret.Line;
            if (l >= first && l <= last)
                using (var br = new SolidBrush(ColorX.Alpha(c.Primary, dark ? 22 : 12)))
                    g.FillRectangle(br, gw, Y(l), rightEdge - gw, _lineH);
        }

        // seçim
        if (hasSel)
        {
            using var br = new SolidBrush(ColorX.Alpha(c.Primary, active ? (dark ? 100 : 64) : (dark ? 55 : 36)));
            for (int l = Math.Max(first, selS.Line); l <= Math.Min(last, selE.Line); l++)
            {
                string s = doc[l];
                int c0 = l == selS.Line ? selS.Col : 0, c1 = l == selE.Line ? selE.Col : s.Length;
                int x0 = X(CodeText.VisualCol(s, c0, tab)), x1 = X(CodeText.VisualCol(s, c1, tab));
                if (l < selE.Line) x1 += Dpi(6);
                if (x1 > x0) g.FillRectangle(br, x0, Y(l), x1 - x0, _lineH);
            }
        }

        // bul eşleşmeleri
        if (_bar != null && _bar.Visible && _matches.Count > 0)
        {
            int curIdx = CodeFind.IndexOf(_matches, selS, selE);
            int i = LowerBound(first);
            using var br = new SolidBrush(ColorX.Alpha(c.Warning, dark ? 70 : 80));
            using var brCur = new SolidBrush(ColorX.Alpha(c.Warning, dark ? 150 : 150));
            for (; i < _matches.Count && _matches[i].Line <= last; i++)
            {
                var m = _matches[i];
                string s = doc[m.Line];
                int x0 = X(CodeText.VisualCol(s, m.Col, tab)), x1 = X(CodeText.VisualCol(s, m.Col + m.Length, tab));
                g.FillRectangle(i == curIdx ? brCur : br, x0, Y(m.Line), Math.Max(1, x1 - x0), _lineH);
            }
        }

        // eşleşen parantez
        EnsureBracket();
        if (_bracketOk)
        {
            using var br = new SolidBrush(ColorX.Alpha(c.Primary, dark ? 70 : 44));
            using var pen = new Pen(ColorX.Alpha(c.Primary, 150), 1f);
            foreach (var p in new[] { _bracketA, _bracketB })
            {
                if (p.Line < first || p.Line > last) continue;
                var r = CellRect(p);
                g.FillRectangle(br, r);
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }

        // girinti kılavuzları
        using (var pen = new Pen(ColorX.Alpha(c.Border, dark ? 190 : 230), 1f))
        {
            for (int l = first; l <= last; l++)
            {
                string s = doc[l];
                int lead = CodeText.LeadingWhitespace(s);
                if (lead == 0 || lead == s.Length) continue;
                int vlead = CodeText.VisualCol(s, lead, tab);
                for (int v = tab; v < vlead; v += tab)
                {
                    int x = X(v);
                    if (x >= gw) g.DrawLine(pen, x, Y(l), x, Y(l) + _lineH);
                }
            }
        }

        // metin
        for (int l = first; l <= last; l++) PaintLine(g, l, Y(l), visFirst, visLast);

        // tanılar
        foreach (var m in _markers)
        {
            if (m.End.Line < first || m.Start.Line > last) continue;
            using var pen = new Pen(SeverityColor(m.Severity), Math.Max(1f, Dpi(1.2f))) { LineJoin = LineJoin.Round };
            for (int l = Math.Max(first, m.Start.Line); l <= Math.Min(last, m.End.Line); l++)
            {
                string s = doc[l];
                int c0 = l == m.Start.Line ? m.Start.Col : 0, c1 = l == m.End.Line ? m.End.Col : s.Length;
                int x0 = X(CodeText.VisualCol(s, c0, tab)), x1 = X(CodeText.VisualCol(s, c1, tab));
                if (x1 - x0 < _charW) x1 = x0 + _charW;
                Squiggle(g, pen, x0, x1, Y(l) + _lineH - Dpi(4));
            }
        }

        // imleç
        if (Focused && _caretOn)
        {
            var r = CellRect(_buf.Caret);
            if (r.Right >= gw && r.X < Width)
                using (var br = new SolidBrush(c.Text))
                    g.FillRectangle(br, r.X, r.Y + Dpi(2), Math.Max(1, Dpi(2)), _lineH - Dpi(4));
        }
        g.Restore(state);

        // ---- gutter ----
        using (var br = new SolidBrush(c.Surface)) g.FillRectangle(br, 1, 1, gw - 1, Height - 2);
        if (_showLineNumbers)
        {
            var sev = new Dictionary<int, OndaMarkerSeverity>();
            foreach (var m in _markers)
                for (int l = m.Start.Line; l <= m.End.Line; l++)
                    if (!sev.TryGetValue(l, out var cur) || m.Severity < cur) sev[l] = m.Severity;
            int cl = _buf.Caret.Line;
            const TextFormatFlags right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            for (int l = first; l <= last; l++)
            {
                int y = Y(l);
                bool cur = l == cl;
                var rect = new Rectangle(Dpi(18), y, gw - Dpi(18) - Dpi(10), _lineH);
                Gfx.Text(g, (l + 1).ToString(), Font, rect, cur ? c.Text : ColorX.Alpha(c.TextMuted, dark ? 190 : 210), right);
                if (sev.TryGetValue(l, out var sv))
                {
                    float d = Dpi(6f);
                    using var br = new SolidBrush(SeverityColor(sv));
                    g.FillEllipse(br, Dpi(7), y + (_lineH - d) / 2f, d, d);
                }
            }
        }

        // ---- kaydırma göstergeleri ----
        var vt = VThumb();
        if (!vt.IsEmpty) Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, _barHot || _barDrag == 1 ? 150 : 90), vt, vt.Width / 2f);
        var ht = HThumb();
        if (!ht.IsEmpty) Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, _barHot || _barDrag == 2 ? 150 : 90), ht, ht.Height / 2f);
    }

    int LowerBound(int line)
    {
        int lo = 0, hi = _matches.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (_matches[mid].Line < line) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    void PaintLine(Graphics g, int line, int y, int visFirst, int visLast)
    {
        string s = _buf.Doc[line];
        if (s.Length == 0) return;
        string ex = CodeText.Expand(s, _tabSize, out int[] map);
        var toks = _buf.Syntax.Tokens(line);
        int pos = 0;
        foreach (var t in toks)
        {
            if (t.Start > pos) Run(g, ex, map, pos, t.Start, CodeTokenKind.Plain, y, visFirst, visLast);
            Run(g, ex, map, t.Start, t.End, t.Kind, y, visFirst, visLast);
            pos = t.End;
        }
        if (pos < s.Length) Run(g, ex, map, pos, s.Length, CodeTokenKind.Plain, y, visFirst, visLast);
    }

    const TextFormatFlags CodeFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    void Run(Graphics g, string ex, int[] map, int c0, int c1, CodeTokenKind kind, int y, int visFirst, int visLast)
    {
        int v0 = map[c0], v1 = map[c1];
        if (v1 <= visFirst || v0 >= visLast) return;
        int a = Math.Max(v0, visFirst), b = Math.Min(v1, visLast);
        if (b <= a) return;
        string text = ex.Substring(a, b - a);
        if (text.Trim().Length == 0) return;
        var rect = new Rectangle(TextX0 + a * _charW - _scrollX, y, (b - a) * _charW + _charW, _lineH);
        Gfx.Text(g, text, Font, rect, TokenColor(kind), CodeFlags);
    }

    void Squiggle(Graphics g, Pen pen, int x0, int x1, int y)
    {
        float step = Dpi(2.5f), amp = Dpi(1.6f);
        var pts = new List<PointF>();
        int i = 0;
        for (float x = x0; x < x1; x += step, i++) pts.Add(new PointF(x, y + (i % 2 == 0 ? 0 : amp)));
        pts.Add(new PointF(x1, y + (i % 2 == 0 ? 0 : amp)));
        if (pts.Count >= 2) g.DrawLines(pen, pts.ToArray());
    }

    void EnsureBracket()
    {
        if (!_bracketDirty) return;
        _bracketDirty = false;
        _bracketOk = !_buf.HasSelection && CodeFind.FindBracket(_buf.Doc, _buf.Syntax, _buf.Caret, out _bracketA, out _bracketB);
    }
}
