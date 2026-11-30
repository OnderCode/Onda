using System.Globalization;

namespace Onda;

public partial class OndaCalendarHeatmap
{
    DateTime? _rangeAnchor;

    void SetSelected(DateTime? d)
    {
        if (d == _selected) return;
        _selected = d;
        Invalidate();
        SelectedDateChanged?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.ValueChange);
    }

    void ClearRange()
    {
        if (_rangeFrom == null) return;
        _rangeFrom = _rangeTo = null;
        _rangeAnchor = null;
        Invalidate();
    }

    void HoverDay(DateTime? d, Geo geo)
    {
        if (d == _hover) return;
        _hover = d;
        if (d == null) { OndaTooltip.Hide(); Invalidate(); return; }
        _pop.Snap(0f);
        _pop.To(1f, 140);
        Animate();
        if (_dragging) { OndaTooltip.Hide(); return; }
        var r = Rectangle.Round(geo.RectOf(d.Value));
        OndaTooltip.Show(this, r, TooltipFor(d.Value), delayMs: 200);
    }

    // ---------------- Fare ----------------

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var geo = Compute(Width);
        int nav = geo.Month ? (geo.Prev.Contains(e.Location) ? 1 : geo.Next.Contains(e.Location) ? 2 : 0) : 0;
        if (nav != _navHover) { _navHover = nav; Invalidate(); }

        bool hit = geo.Hit(e.Location, out var d);

        if (_dragFrom != null && (e.Button & MouseButtons.Left) != 0 && _allowRange && hit && (_dragging || d != _dragFrom))
        {
            _dragging = true;
            OndaTooltip.Hide();
            var (a, b) = d < _dragFrom.Value ? (d, _dragFrom.Value) : (_dragFrom.Value, d);
            if (_rangeFrom != a || _rangeTo != b) { _rangeFrom = a; _rangeTo = b; Invalidate(); }
        }

        HoverDay(hit ? d : null, geo);
        var cursor = hit || nav > 0 ? Cursors.Hand : Cursors.Default;
        if (Cursor != cursor) Cursor = cursor;
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        if (!_dragging) HoverDay(null, default);
        if (_navHover != 0) { _navHover = 0; Invalidate(); }
        base.OnMouseLeave(e);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _dragFrom = null;
        _dragging = false;
        if (e.Button != MouseButtons.Left) return;
        var geo = Compute(Width);
        if (geo.Month)
        {
            if (geo.Prev.Contains(e.Location)) { ViewMonth = ViewMonth.AddMonths(-1); return; }
            if (geo.Next.Contains(e.Location)) { ViewMonth = ViewMonth.AddMonths(1); return; }
        }
        if (geo.Hit(e.Location, out var d)) _dragFrom = d;
        OndaTooltip.Hide();
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _dragFrom == null) return;
        var from = _dragFrom.Value;
        _dragFrom = null;

        if (_dragging)
        {
            _dragging = false;
            if (_rangeFrom is { } a && _rangeTo is { } b)
            {
                SetSelected(b);
                RangeSelected?.Invoke(this, new OndaHeatmapRangeEventArgs(a, b, SumRange(a, b)));
            }
            return;
        }

        var geo = Compute(Width);
        if (geo.Hit(e.Location, out var d) && d == from)
        {
            ClearRange();
            SetSelected(d);
            DayClick?.Invoke(this, new OndaHeatmapDayEventArgs(d, GetValue(d)));
        }
    }

    // ---------------- Klavye ----------------

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        return k is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Enter
            || (k == Keys.Escape && (_rangeFrom != null || _selected != null))
            || base.IsInputKey(keyData);
    }

    DateTime DefaultFocusDate()
    {
        var (s, e) = Range();
        var today = Today;
        return today >= s && today <= e ? today : (_mode == OndaHeatmapMode.Month ? s : e);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var key = e.KeyCode;
        if (key == Keys.Escape && (_rangeFrom != null || _selected != null)) { ClearSelection(); e.Handled = true; return; }
        if (key == Keys.Enter && _selected is { } sel)
        {
            DayClick?.Invoke(this, new OndaHeatmapDayEventArgs(sel, GetValue(sel)));
            e.Handled = true;
            return;
        }
        if (!(key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown)) return;
        e.Handled = true;

        if (_selected == null) { SelectAndReveal(DefaultFocusDate()); return; }

        bool month = _mode == OndaHeatmapMode.Month;
        var (min, max) = month ? (new DateTime(1900, 1, 1), new DateTime(2999, 12, 31)) : Range();
        var next = Navigate(_selected.Value, key, month, min, max, e.Control);

        if (e.Shift && _allowRange)
        {
            _rangeAnchor ??= _selected.Value;
            var anchor = _rangeAnchor.Value;
            var (a, b) = next < anchor ? (next, anchor) : (anchor, next);
            _rangeFrom = a; _rangeTo = b;
            SelectAndReveal(next);
            RangeSelected?.Invoke(this, new OndaHeatmapRangeEventArgs(a, b, SumRange(a, b)));
        }
        else
        {
            ClearRange();
            SelectAndReveal(next);
        }
    }

    void SelectAndReveal(DateTime d)
    {
        if (_mode == OndaHeatmapMode.Month && (d.Year != ViewMonth.Year || d.Month != ViewMonth.Month))
        {
            var keepRange = (_rangeFrom, _rangeTo);
            ViewMonth = d;
            (_rangeFrom, _rangeTo) = keepRange;
        }
        SetSelected(d);
        Invalidate();
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Table;
    string IOndaAccessible.A11yName => AccessibleName ?? OndaStrings.Current.HeatmapName;
    string? IOndaAccessible.A11yValue => _selected is { } d ? TooltipFor(d) : SummaryNow();
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
}
