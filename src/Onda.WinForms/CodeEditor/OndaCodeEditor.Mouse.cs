namespace Onda;

public partial class OndaCodeEditor
{
    int _lastClickTick, _clickCount;
    Point _lastClickPt;
    int _dragUnit;          // 0 karakter, 1 sözcük, 2 satır
    CodePos _unitA, _unitB;
    bool _selecting;
    int _barGrab;
    System.Windows.Forms.Timer? _dragTimer;
    bool _tipActive;

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        HideCompletion();
        OndaTooltip.Hide();
        if (e.Button != MouseButtons.Left) return;

        // kaydırma göstergeleri
        var vt = VThumb(); var ht = HThumb();
        if (!vt.IsEmpty && Rectangle.Inflate(vt, Dpi(6), 0).Contains(e.Location)) { _barDrag = 1; _barGrab = e.Y - vt.Y; Invalidate(); return; }
        if (!ht.IsEmpty && Rectangle.Inflate(ht, 0, Dpi(6)).Contains(e.Location)) { _barDrag = 2; _barGrab = e.X - ht.X; Invalidate(); return; }
        if (HasVBar && e.X >= Width - Dpi(12) && e.Y < Height - Dpi(10)) { ScrollTo(_scrollX, _scrollY + (e.Y < vt.Y ? -ViewH : ViewH)); return; }
        if (HasHBar && e.Y >= Height - Dpi(12) && e.X > GutterW) { ScrollTo(_scrollX + (e.X < ht.X ? -ViewW : ViewW), _scrollY); return; }

        int now = Environment.TickCount;
        var dbl = SystemInformation.DoubleClickSize;
        bool again = now - _lastClickTick <= SystemInformation.DoubleClickTime &&
                     Math.Abs(e.X - _lastClickPt.X) <= dbl.Width && Math.Abs(e.Y - _lastClickPt.Y) <= dbl.Height;
        _clickCount = again ? _clickCount % 3 + 1 : 1;
        _lastClickTick = now; _lastClickPt = e.Location;

        var p = PosAt(e.Location);
        bool gutter = _showLineNumbers && e.X < GutterW;
        var doc = _buf.Doc;
        if (gutter || _clickCount == 3)
        {
            _dragUnit = 2;
            _unitA = new CodePos(p.Line, 0);
            _unitB = p.Line + 1 < doc.LineCount ? new CodePos(p.Line + 1, 0) : new CodePos(p.Line, doc[p.Line].Length);
            _buf.Select(_unitA, _unitB);
        }
        else if (_clickCount == 2)
        {
            CodeText.WordAt(doc[p.Line], p.Col, out int ws, out int we);
            _dragUnit = 1;
            _unitA = new CodePos(p.Line, ws); _unitB = new CodePos(p.Line, we);
            _buf.Select(_unitA, _unitB);
        }
        else
        {
            _dragUnit = 0;
            _buf.SetCaret(p, (ModifierKeys & Keys.Shift) != 0);
        }
        _selecting = true;
        _dragTimer ??= new System.Windows.Forms.Timer { Interval = 45 };
        _dragTimer.Tick -= DragTick;
        _dragTimer.Tick += DragTick;
        _dragTimer.Start();
    }

    void DragTick(object? s, EventArgs e)
    {
        if (!_selecting || (MouseButtons & MouseButtons.Left) == 0) { StopDrag(); return; }
        ExtendSelection(PointToClient(Cursor.Position));
    }

    void StopDrag()
    {
        _selecting = false;
        _dragTimer?.Stop();
        if (_barDrag != 0) { _barDrag = 0; Invalidate(); }
    }

    void ExtendSelection(Point pt)
    {
        var p = PosAt(pt);
        var doc = _buf.Doc;
        switch (_dragUnit)
        {
            case 1:
            {
                CodeText.WordAt(doc[p.Line], p.Col, out int ws, out int we);
                if (p < _unitA) _buf.Select(_unitB, new CodePos(p.Line, ws));
                else _buf.Select(_unitA, new CodePos(p.Line, we));
                break;
            }
            case 2:
            {
                var ls = new CodePos(p.Line, 0);
                var le = p.Line + 1 < doc.LineCount ? new CodePos(p.Line + 1, 0) : new CodePos(p.Line, doc[p.Line].Length);
                if (p.Line < _unitA.Line) _buf.Select(_unitB, ls);
                else _buf.Select(_unitA, le);
                break;
            }
            default:
                _buf.Select(_buf.Anchor, p);
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_barDrag == 1)
        {
            var vt = VThumb();
            int trackTop = Dpi(5), trackH = Height - Dpi(10) - (HasHBar ? Dpi(10) : 0);
            int range = Math.Max(1, trackH - vt.Height);
            ScrollTo(_scrollX, (int)((long)(e.Y - _barGrab - trackTop) * MaxScrollY / range));
            return;
        }
        if (_barDrag == 2)
        {
            var ht = HThumb();
            int trackL = GutterW + Dpi(5), trackW = Width - trackL - Dpi(10) - (HasVBar ? Dpi(10) : 0);
            int range = Math.Max(1, trackW - ht.Width);
            ScrollTo((int)((long)(e.X - _barGrab - trackL) * MaxScrollX / range), _scrollY);
            return;
        }
        if (_selecting && (e.Button & MouseButtons.Left) != 0) { ExtendSelection(e.Location); return; }

        bool hot = (HasVBar && e.X >= Width - Dpi(16)) || (HasHBar && e.Y >= Height - Dpi(16));
        if (hot != _barHot) { _barHot = hot; Invalidate(); }
        bool gutter = e.X < GutterW;
        Cursor = gutter || hot ? Cursors.Default : Cursors.IBeam;
        UpdateMarkerTip(e.Location, gutter);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) StopDrag();
        else if (e.Button == MouseButtons.Right && ClientRectangle.Contains(e.Location)) ShowContextMenu(e.Location);
    }

    /// <inheritdoc />
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && (MouseButtons & MouseButtons.Left) == 0) StopDrag();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_barHot) { _barHot = false; Invalidate(); }
        if (_tipActive) { _tipActive = false; OndaTooltip.Hide(); }
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        EnsureMetrics();
        int lines = SystemInformation.MouseWheelScrollLines;
        if (lines <= 0) lines = PageRows;
        OndaTooltip.Hide();
        if ((ModifierKeys & Keys.Shift) != 0) ScrollTo(_scrollX - e.Delta * lines * _charW / 120, _scrollY);
        else ScrollTo(_scrollX, _scrollY - e.Delta * lines * _lineH / 120);
    }

    // ---------------- tanı ipucu ----------------

    void UpdateMarkerTip(Point pt, bool gutter)
    {
        if (_markers.Count == 0) { if (_tipActive) { _tipActive = false; OndaTooltip.Hide(); } return; }
        var p = PosAt(pt);
        Mk? hit = null;
        Rectangle area = Rectangle.Empty;
        string text = "";
        if (gutter)
        {
            var onLine = _markers.Where(m => m.Start.Line <= p.Line && m.End.Line >= p.Line).OrderBy(m => m.Severity).ToList();
            if (onLine.Count > 0 && pt.X < GutterW)
            {
                hit = onLine[0];
                text = string.Join("\n", onLine.Select(m => m.Message));
                area = new Rectangle(0, PadTop + p.Line * _lineH - _scrollY, GutterW, _lineH);
            }
        }
        else
        {
            string s = _buf.Doc[p.Line];
            int vcol = CodeText.VisualCol(s, p.Col, _tabSize);
            foreach (var m in _markers.OrderBy(m => m.Severity))
            {
                if (p.Line < m.Start.Line || p.Line > m.End.Line) continue;
                int c0 = p.Line == m.Start.Line ? m.Start.Col : 0, c1 = p.Line == m.End.Line ? m.End.Col : s.Length;
                int v0 = CodeText.VisualCol(s, c0, _tabSize), v1 = Math.Max(CodeText.VisualCol(s, c1, _tabSize), v0 + 1);
                // fare hücresi (yarım hücre toleransıyla) aralığın içinde mi
                double cell = (pt.X - TextX0 + _scrollX) / (double)_charW;
                if (cell < v0 || cell >= v1) continue;
                hit = m; text = m.Message;
                area = new Rectangle(TextX0 + v0 * _charW - _scrollX, PadTop + p.Line * _lineH - _scrollY, (v1 - v0) * _charW, _lineH);
                break;
            }
        }
        if (hit == null || text.Length == 0)
        {
            if (_tipActive) { _tipActive = false; OndaTooltip.Hide(); }
            return;
        }
        string title = hit.Severity == OndaMarkerSeverity.Error ? OndaStrings.Current.Error
            : hit.Severity == OndaMarkerSeverity.Warning ? OndaStrings.Current.Warning : OndaStrings.Current.Info;
        _tipActive = true;
        OndaTooltip.Show(this, area, text, title, 280);
    }

    // ---------------- sağ tık menüsü ----------------

    void ShowContextMenu(Point pt)
    {
        var s = OndaStrings.Current;
        bool sel = _buf.HasSelection;
        var menu = new OndaContextMenu();
        menu.Items.Add(new OndaContextMenuItem(s.Undo, "", Undo, "Ctrl+Z") { Enabled = !_readOnly && CanUndo });
        menu.Items.Add(new OndaContextMenuItem(s.CodeRedo, "", Redo, "Ctrl+Y") { Enabled = !_readOnly && CanRedo });
        menu.Items.Add(OndaContextMenuItem.Separator());
        menu.Items.Add(new OndaContextMenuItem(s.CodeCut, "", Cut, "Ctrl+X") { Enabled = !_readOnly && sel });
        menu.Items.Add(new OndaContextMenuItem(s.Copy, "", Copy, "Ctrl+C") { Enabled = sel });
        menu.Items.Add(new OndaContextMenuItem(s.CodePaste, "", Paste, "Ctrl+V") { Enabled = !_readOnly });
        menu.Items.Add(OndaContextMenuItem.Separator());
        menu.Items.Add(new OndaContextMenuItem(s.CodeSelectAll, "", SelectAll, "Ctrl+A"));
        menu.Show(this, pt);
    }
}
