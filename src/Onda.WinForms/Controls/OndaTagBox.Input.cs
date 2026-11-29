namespace Onda;

// Fare, klavye, yazı alanı ve öneri listesi
public partial class OndaTagBox
{
    static readonly char[] Separators = { ',', ';', '\n', '\r' };

    OndaPopup? _popup;
    OndaTagSuggestList? _list;
    Form? _hookedForm;
    OutsideFilter? _filter;
    readonly List<OndaTagSuggestRow> _rows = new();

    internal bool IsPopupOpen => _popup is { Visible: true };

    void WireInput()
    {
        _input.TextChanged += (_, _) => OnInputChanged();
        _input.GotFocus += (_, _) => { UpdateInput(); Animate(); Invalidate(); };
        _input.LostFocus += (_, _) => OnInputLost();
        _input.KeyDown += (_, e) => OnInputKeyDown(e);
        _input.MouseEnter += (_, _) => { SetHover(true); ClearHover(); };
        _input.MouseLeave += (_, _) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        _input.MouseWheel += (_, e) => { if (IsPopupOpen && _list != null) _list.ScrollRows(e.Delta > 0 ? -2 : 2); else WheelScroll(e.Delta); };
    }

    void OnInputLost()
    {
        if (_items == null) return;
        if (!IsDisposed)
        {
            string pending = _input.Text.Trim();
            if (pending.Length > 0 && !_readOnly) CommitText(pending);
        }
        _hi = -1;
        ClosePopup();
        UpdateInput();
        Animate();
        Invalidate();
    }

    void ClearHover()
    {
        if (_hoverIdx < 0 && _hoverClose < 0) return;
        _hoverIdx = _hoverClose = -1;
        OndaTooltip.Hide();
        Invalidate();
    }

    void OnInputChanged()
    {
        if (_syncing) return;
        if (_hi >= 0) { _hi = -1; Invalidate(); }
        string t = _input.Text;
        if (t.IndexOfAny(Separators) >= 0) { SplitCommit(t); return; }
        if (_items.Count == 0) { UpdateInput(); Invalidate(); }
        RefreshSuggestions(_input.Focused);
    }

    void SetInputText(string s)
    {
        _syncing = true;
        _input.Text = s;
        _input.SelectionStart = s.Length;
        _syncing = false;
    }

    /// <summary>Virgül, noktalı virgül ya da yeni satır içeren metni (yazma ya da yapıştırma) parça parça etiket yapar.</summary>
    void SplitCommit(string text)
    {
        var parts = text.Split(Separators, StringSplitOptions.None);
        for (int i = 0; i < parts.Length - 1; i++) CommitText(parts[i]);
        SetInputText(parts[parts.Length - 1].TrimStart());
        if (_items.Count == 0) Invalidate();
        RefreshSuggestions(_input.Focused);
    }

    OndaTag? FindSuggestion(string text)
    {
        string f = OndaText.Fold(text);
        foreach (var s in _suggestions)
            if (string.Equals(OndaText.Fold(s.Text), f, StringComparison.Ordinal)) return s;
        return null;
    }

    /// <summary>
    /// Yazılan metni etikete çevirir: listede aynısı varsa onun metni ve rengiyle, yoksa <see cref="AllowCustom"/> açıksa yeni.
    /// Başarısızsa false. Alan her durumda temizlenir.
    /// </summary>
    bool CommitText(string raw)
    {
        string s = (raw ?? "").Trim();
        if (s.Length == 0) return false;
        var m = FindSuggestion(s);
        bool ok;
        if (m != null) ok = AddTag(m.Text, m.Color);
        else if (_allowCustom) ok = AddTag(s, AutoColorFor(s));
        else ok = false;
        return ok;
    }

    void CommitPending()
    {
        string t = _input.Text;
        SetInputText("");
        if (t.Trim().Length > 0) CommitText(t);
        if (_items.Count == 0) Invalidate();
        RefreshSuggestions(_input.Focused);
    }

    // ---------------- Klavye ----------------

    void OnInputKeyDown(KeyEventArgs e)
    {
        if (_readOnly) return;
        bool plain = !e.Control && !e.Alt && !e.Shift;
        bool popup = IsPopupOpen && _list != null;
        int n = _items.Count;
        switch (e.KeyCode)
        {
            case Keys.Enter when plain:
                e.SuppressKeyPress = e.Handled = true;
                if (popup && _list!.SelectedIndex >= 0) CommitRow(_list.SelectedIndex);
                else if (_input.Text.Trim().Length > 0) CommitPending();
                break;
            case Keys.Down when !e.Alt:
                e.SuppressKeyPress = e.Handled = true;
                if (!popup) RefreshSuggestions(true, true);
                else _list!.MoveSelection(1);
                break;
            case Keys.Up when popup:
                e.SuppressKeyPress = e.Handled = true;
                _list!.MoveSelection(-1);
                break;
            case Keys.PageDown when popup:
                e.SuppressKeyPress = e.Handled = true;
                _list!.MoveSelection(_maxSuggestionRows - 1);
                break;
            case Keys.PageUp when popup:
                e.SuppressKeyPress = e.Handled = true;
                _list!.MoveSelection(-(_maxSuggestionRows - 1));
                break;
            case Keys.Back when plain && _input.Text.Length == 0 && n > 0:
                e.SuppressKeyPress = e.Handled = true;
                if (_hi < 0) { _hi = n - 1; EnsureVisible(GetLay(Width).Chips[_hi]); Invalidate(); }
                else _items.RemoveAt(_hi);
                break;
            case Keys.Delete when plain && _hi >= 0:
                e.SuppressKeyPress = e.Handled = true;
                _items.RemoveAt(_hi);
                break;
            case Keys.Left when plain && n > 0 && (_hi >= 0 || (_input.SelectionStart == 0 && _input.SelectionLength == 0)):
                e.SuppressKeyPress = e.Handled = true;
                _hi = _hi < 0 ? n - 1 : Math.Max(0, _hi - 1);
                EnsureVisible(GetLay(Width).Chips[_hi]);
                Invalidate();
                break;
            case Keys.Right when plain && _hi >= 0:
                e.SuppressKeyPress = e.Handled = true;
                _hi = _hi + 1 >= n ? -1 : _hi + 1;
                if (_hi >= 0) EnsureVisible(GetLay(Width).Chips[_hi]);
                Invalidate();
                break;
            case Keys.Left when e.Control && e.Shift && _hi >= 0 && _allowReorder:
                e.SuppressKeyPress = e.Handled = true;
                MoveTag(_hi, _hi - 1);
                break;
            case Keys.Right when e.Control && e.Shift && _hi >= 0 && _allowReorder:
                e.SuppressKeyPress = e.Handled = true;
                MoveTag(_hi, _hi + 1);
                break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (_drag != null) { DragEnd(false); return true; }
            if (IsPopupOpen) { ClosePopup(); return true; }
            if (_hi >= 0) { _hi = -1; Invalidate(); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------- Fare ----------------

    int HitChip(Point p, out bool onClose)
    {
        onClose = false;
        if (p.Y < 0 || p.Y >= Height) return -1;
        for (int i = 0; i < _items.Count; i++)
        {
            var r = RectOf(i);
            if (!r.Contains(p)) continue;
            if (!_readOnly) onClose = CloseRectOf(r).Contains(p);
            return i;
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag != null)
        {
            if ((e.Button & MouseButtons.Left) == 0) DragEnd(false);
            else { DragMove(e.Location); return; }
        }
        if (_pressIdx >= 0 && (e.Button & MouseButtons.Left) != 0 && Math.Abs(e.X - _pressPt.X) + Math.Abs(e.Y - _pressPt.Y) >= Dpi(5))
        {
            int pi = _pressIdx;
            _pressIdx = -1;
            if (DragBegin(pi, _pressPt)) { DragMove(e.Location); return; }
        }
        int h = HitChip(e.Location, out bool oc);
        int hc = oc ? h : -1;
        if (h != _hoverIdx || hc != _hoverClose)
        {
            _hoverIdx = h; _hoverClose = hc;
            Cursor = _readOnly ? Cursors.Default : h >= 0 ? Cursors.Hand : Cursors.IBeam;
            Invalidate();
            UpdateChipTip(h, oc);
        }
    }

    // Kısaltılan çipin tam adı, × düğmesinde "Kaldır"
    void UpdateChipTip(int h, bool onClose)
    {
        if (h >= 0)
        {
            var r = RectOf(h);
            if (onClose) { OndaTooltip.Show(this, Rectangle.Round(CloseRectOf(r)), RemoveText); return; }
            if (Gfx.Measure(_items[h].Text, OndaTheme.Font).Width > MaxChipText || r.Width < ChipWidth(_items[h]))
            { OndaTooltip.Show(this, r, _items[h].Text); return; }
        }
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        ClearHover();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;
        int i = HitChip(e.Location, out bool oc);
        if (!_readOnly) _input.Focus();
        if (i >= 0)
        {
            if (_readOnly) return;
            if (oc) { _items.RemoveAt(i); return; }
            _hi = -1;
            _pressIdx = i;
            _pressPt = e.Location;
            return;
        }
        if (!_readOnly) { _input.Focus(); RefreshSuggestions(true, true); }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag != null && e.Button == MouseButtons.Left) DragEnd(true);
        _pressIdx = -1;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        WheelScroll(e.Delta);
    }

    void WheelScroll(int delta)
    {
        if (MaxScroll <= 0) return;
        _scroll = MathX.Clamp(_scroll + (delta > 0 ? -Dpi(26) : Dpi(26)), 0, MaxScroll);
        UpdateInput();
        Invalidate();
    }

    // ---------------- Öneri listesi ----------------

    void BuildRows(string query)
    {
        _rows.Clear();
        var words = OndaText.Words(query);
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in _items) used.Add(OndaText.Fold(t.Text));

        var hits = new List<OndaTagSuggestRow>();
        string qf = OndaText.Fold(query.Trim());
        foreach (var s in _suggestions)
        {
            string f = OndaText.Fold(s.Text);
            if (used.Contains(f) || !OndaText.MatchesAll(words, new[] { s.Text })) continue;
            hits.Add(new OndaTagSuggestRow { Text = s.Text, Color = s.Color, Highlights = OndaText.Highlights(s.Text, words) });
        }
        // baştan eşleşenler önce (kararlı sıra)
        if (qf.Length > 0)
        {
            var first = hits.Where(h => OndaText.Fold(h.Text).StartsWith(qf, StringComparison.Ordinal)).ToList();
            hits = first.Concat(hits.Where(h => !first.Contains(h))).ToList();
        }
        _rows.AddRange(hits);

        if (_allowCustom && qf.Length > 0 && !used.Contains(qf) && FindSuggestion(query) == null)
            _rows.Add(new OndaTagSuggestRow { Text = query.Trim(), Create = true });
    }

    /// <summary>Satırları yeniden kurar; liste açıksa günceller, <paramref name="open"/> ise açar.</summary>
    void RefreshSuggestions(bool open, bool forceOpen = false)
    {
        if (_items == null) return;
        if (!(open || IsPopupOpen)) return;
        if (!_input.Focused || _readOnly || !IsHandleCreated) { ClosePopup(); return; }
        string q = _input.Text;
        if (q.Trim().Length == 0 && !forceOpen && !IsPopupOpen) return;
        BuildRows(q);
        bool typed = q.Trim().Length > 0;
        string? empty = null;
        if (_rows.Count == 0)
        {
            if (typed && _suggestions.Count > 0) empty = NoMatchText;
            else { ClosePopup(); return; }
        }
        _list ??= CreateList();
        _list.SetRows(_rows, empty, typed ? 0 : -1, CreateText);
        var size = new Size(Math.Max(Width, Dpi(220)), _list.PreferredHeight(_maxSuggestionRows));
        _popup ??= new OndaPopup(_list);
        _popup.ShowAt(this, ClientRectangle, size);
        if (!IsPopupOpen) return;
        if (_filter == null)
        {
            _filter = new OutsideFilter(this);
            Application.AddMessageFilter(_filter);
            _hookedForm = FindForm();
            if (_hookedForm != null)
            {
                _hookedForm.Deactivate += OwnerChanged;
                _hookedForm.Move += OwnerChanged;
                _hookedForm.Resize += OwnerChanged;
            }
        }
        Animate();
        Invalidate();
    }

    OndaTagSuggestList CreateList()
    {
        var l = new OndaTagSuggestList(this);
        l.RowClicked += i => CommitRow(i);
        return l;
    }

    void CommitRow(int index)
    {
        if (index < 0 || index >= _rows.Count) return;
        var row = _rows[index];
        SetInputText("");
        if (row.Create) AddTag(row.Text, AutoColorFor(row.Text));
        else AddTag(row.Text, row.Color);
        if (_items.Count == 0) Invalidate();
        RefreshSuggestions(_input.Focused);
        if (IsPopupOpen && _rows.Count == 0) ClosePopup();
    }

    void OwnerChanged(object? s, EventArgs e) => ClosePopup();

    void ClosePopup()
    {
        if (_popup == null || !_popup.Visible) return;
        _popup.Hide();
        if (_filter != null) { Application.RemoveMessageFilter(_filter); _filter = null; }
        if (_hookedForm != null)
        {
            _hookedForm.Deactivate -= OwnerChanged;
            _hookedForm.Move -= OwnerChanged;
            _hookedForm.Resize -= OwnerChanged;
            _hookedForm = null;
        }
        Animate();
        Invalidate();
    }

    void DisposePopup()
    {
        _popup?.Dispose();
        _popup = null;
        _list = null;
    }

    /// <summary>Kutunun ve listenin dışına tıklanınca listeyi kapatır.</summary>
    sealed class OutsideFilter(OndaTagBox o) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
            {
                var c = Control.FromHandle(m.HWnd);
                var pop = o._popup;
                bool inside = c != null && (c == o || o.Contains(c) || c == pop || (pop != null && pop.Contains(c)));
                if (!inside && o.IsHandleCreated) o.BeginInvoke(new Action(o.ClosePopup));
            }
            return false;
        }
    }
}
