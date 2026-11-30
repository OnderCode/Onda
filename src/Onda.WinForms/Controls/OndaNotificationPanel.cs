using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Bildirim panelinin içeriği: başlık + "Tümünü okundu say", Tümü/Okunmamış sekmeleri, gruplanmış sanal liste,
/// satır üstü mini düğmeler, ince kaydırma göstergesi ve tam klavye kullanımı. Açılır pencere (<see cref="NotificationPopup"/>) içinde çalışır.
/// </summary>
internal sealed class NotificationPanelView : OndaControl, IOndaAccessible
{
    enum Target { None, Row, Read, Remove, Action, TabAll, TabUnread, MarkAll, Bar }

    readonly OndaNotificationCenter _center;

    OndaNotification[] _items = Array.Empty<OndaNotification>();   // görünen bildirimler (sıralı)
    List<NotificationRow> _rows = new();
    int[] _top = Array.Empty<int>(), _h = Array.Empty<int>();
    int[] _rowItem = Array.Empty<int>();                            // satır → bildirim dizini (başlıkta -1)
    int[] _itemRow = Array.Empty<int>();                            // bildirim dizini → satır
    int _total, _layW = -1, _lineH;
    bool _dirty = true, _unreadOnly;
    string _tabAllText = "", _tabUnreadText = "", _markAllText = "";
    int _tabAllW, _tabUnreadW, _markAllW;

    int _sel = -1, _hot = -1;
    OndaNotification? _selItem;
    bool _selByMouse;
    Target _hotTarget;

    int _scroll, _scrollTarget;
    float _scrollF;
    bool _barDrag;
    float _barGrab;

    readonly Tween _indX = new(0f), _indW = new(0f);
    bool _indInit;

    /// <summary>Panelin kapanmasını ister (true: bir bildirime tıklandı).</summary>
    public event Action<bool>? CloseRequested;

    public NotificationPanelView(OndaNotificationCenter center)
    {
        _center = center;
        TabStop = true;
        center.Changed += OnCenterChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _center.Changed -= OnCenterChanged;
        base.Dispose(disposing);
    }

    void OnCenterChanged(object? s, EventArgs e)
    {
        if (IsDisposed) return;
        _dirty = true;
        Invalidate();
        A11yNotify(AccessibleEvents.NameChange);
    }

    // ---------------- Ölçüler (mantıksal px → Dpi) ----------------

    int PadX => Dpi(16);
    int IconD => Dpi(36);
    int TextX => PadX + IconD + Dpi(12);
    int HeaderH => Dpi(52);
    int TabsH => Dpi(38);
    int ListTop => HeaderH + TabsH;
    int ViewH => Math.Max(0, Height - ListTop);
    int TitleH => Dpi(20);
    int GroupH => Dpi(34);
    int BtnD => Dpi(24);
    int TextW => Math.Max(Dpi(40), Width - TextX - PadX);

    /// <summary>Okunmamış sekmesi seçili mi.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool UnreadOnly
    {
        get => _unreadOnly;
        set
        {
            if (_unreadOnly == value) return;
            _unreadOnly = value;
            _dirty = true; _scroll = _scrollTarget = 0; _scrollF = 0;
            MoveIndicator(true);
            Invalidate();
        }
    }

    /// <summary>Görünen bildirim sayısı (test).</summary>
    internal int ItemCount { get { Measure(); return _items.Length; } }

    /// <summary>Çizilen (görünen aralıktaki) satır sayısı: sanal çizimin ölçüsü (test).</summary>
    internal int VisibleRowCount { get { Measure(); return OndaNotificationLogic.VisibleCount(_top, _h, _scroll, ViewH); } }

    internal int ContentHeight { get { Measure(); return _total; } }
    internal int Selected => _sel;

    // ---------------- Yerleşim ----------------

    int ItemHeight(OndaNotification n, int lines)
    {
        int h = Dpi(12) + TitleH + (lines > 0 ? lines * _lineH + Dpi(2) : 0)
              + (n.Sender.Length > 0 ? Dpi(24) : 0) + (n.ActionText.Length > 0 ? Dpi(34) : 0) + Dpi(12);
        return Math.Max(h, IconD + Dpi(24));
    }

    int LinesOf(OndaNotification n)
    {
        if (n.Text.Length == 0) return 0;
        int w = TextW;
        if (n.MeasuredW != w)
        {
            n.MeasuredW = w;
            var sz = TextRenderer.MeasureText(n.Text, OndaTheme.Font, new Size(w, int.MaxValue),
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            n.MeasuredLines = MathX.Clamp((int)Math.Ceiling(sz.Height / (double)Math.Max(1, _lineH) - 0.1), 1, 2);
        }
        return n.MeasuredLines;
    }

    /// <summary>Sıralar, gruplar ve satır yüksekliklerini ölçer (yalnız veri/genişlik değişince).</summary>
    void Measure()
    {
        if (!_dirty && Width == _layW) return;
        _dirty = false;
        _layW = Width;
        _lineH = Math.Max(Dpi(14), Gfx.Measure("Ag", OndaTheme.Font).Height);
        var s = OndaStrings.Current;
        var now = _center.Now;
        var sorted = OndaNotificationLogic.Sort(_center.Items);
        _rows = OndaNotificationLogic.BuildRows(sorted, now, _unreadOnly);

        var list = new List<OndaNotification>();
        var heights = new int[_rows.Count];
        _rowItem = new int[_rows.Count];
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r.IsHeader) { heights[i] = GroupH; _rowItem[i] = -1; continue; }
            _rowItem[i] = list.Count;
            list.Add(r.Item!);
            heights[i] = ItemHeight(r.Item!, LinesOf(r.Item!));
        }
        var oldItems = _items;
        _items = list.ToArray();
        _itemRow = new int[_items.Length];
        for (int i = 0; i < _rows.Count; i++) if (_rowItem[i] >= 0) _itemRow[_rowItem[i]] = i;
        _h = heights;
        _total = OndaNotificationLogic.Stack(heights, Dpi(4), Dpi(8), out _top);

        // seçim: aynı bildirimde kal; silindiyse yakın sıraya
        if (_selItem != null)
        {
            int idx = Array.IndexOf(_items, _selItem);
            if (idx < 0)
            {
                int old = Array.IndexOf(oldItems, _selItem);
                _sel = OndaNotificationLogic.SelectionAfterRemove(old < 0 ? _sel : old, _items.Length);
                _selItem = _sel >= 0 ? _items[_sel] : null;
            }
            else _sel = idx;
        }
        else _sel = -1;
        if (_hot >= _items.Length) _hot = -1;

        // sekme ve bağlantı metinleri
        _tabAllText = s.NotifTabAll;
        _tabUnreadText = string.Format(System.Globalization.CultureInfo.CurrentCulture, s.NotifTabUnreadFormat, _center.UnreadCount);
        _markAllText = s.NotifMarkAllRead;
        _tabAllW = Gfx.Measure(_tabAllText, OndaTheme.FontSemibold).Width + Dpi(2);
        _tabUnreadW = Gfx.Measure(_tabUnreadText, OndaTheme.FontSemibold).Width + Dpi(2);
        _markAllW = Gfx.Measure(_markAllText, OndaTheme.FontSemiboldSmall).Width + Dpi(2);

        _scrollTarget = OndaNotificationLogic.ClampScroll(_scrollTarget, _total, ViewH);
        _scroll = OndaNotificationLogic.ClampScroll(_scroll, _total, ViewH);
        _scrollF = _scroll;
        MoveIndicator(!_indInit);
        _indInit = true;
    }

    Rectangle TabRect(bool unread)
    {
        int x = PadX + (unread ? _tabAllW + Dpi(22) : 0);
        return new Rectangle(x, HeaderH, unread ? _tabUnreadW : _tabAllW, TabsH);
    }

    Rectangle MarkAllRect() => new(Width - PadX - _markAllW, 0, _markAllW, HeaderH);

    void MoveIndicator(bool snap)
    {
        var r = TabRect(_unreadOnly);
        if (snap) { _indX.Snap(r.X); _indW.Snap(r.Width); }
        else { _indX.To(r.X, 220, OndaMotion.EaseOut); _indW.To(r.Width, 220, OndaMotion.EaseOut); Animate(); }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); _dirty = true; }

    protected override void OnDpiScaleChanged() { _dirty = true; }

    protected override void OnThemeChanged() { _dirty = true; }

    // ---------------- Satır geometrisi ----------------

    Rectangle RowRect(int row) => new(0, ListTop + _top[row] - _scroll, Width, _h[row]);

    Rectangle ItemRect(int item) => RowRect(_itemRow[item]);

    Rectangle RemoveRect(int item)
    {
        var r = ItemRect(item);
        return new Rectangle(Width - PadX - BtnD, r.Y + Dpi(10), BtnD, BtnD);
    }

    Rectangle ReadRect(int item)
    {
        var rm = RemoveRect(item);
        return new Rectangle(rm.X - Dpi(2) - BtnD, rm.Y, BtnD, BtnD);
    }

    Rectangle ActionRect(int item)
    {
        var n = _items[item];
        var r = ItemRect(item);
        int w = Gfx.Measure(n.ActionText, OndaTheme.FontSemiboldSmall).Width + Dpi(26);
        return new Rectangle(TextX, r.Bottom - Dpi(12) - Dpi(28), Math.Min(w, TextW), Dpi(28));
    }

    Rectangle ThumbRect()
    {
        int max = Math.Max(0, _total - ViewH);
        if (max <= 0) return Rectangle.Empty;
        int track = ViewH - Dpi(8);
        int th = Math.Max(Dpi(28), (int)((long)track * ViewH / Math.Max(1, _total)));
        int ty = ListTop + Dpi(4) + (int)((track - th) * (_scroll / (float)max));
        return new Rectangle(Width - Dpi(8), ty, Dpi(5), th);
    }

    (Target Kind, int Item) HitTest(Point p)
    {
        Measure();
        if (p.Y < HeaderH)
            return MarkAllRect().Contains(p) && _center.UnreadCount > 0 ? (Target.MarkAll, -1) : (Target.None, -1);
        if (p.Y < ListTop)
        {
            if (Rectangle.Inflate(TabRect(false), Dpi(8), 0).Contains(p)) return (Target.TabAll, -1);
            if (Rectangle.Inflate(TabRect(true), Dpi(8), 0).Contains(p)) return (Target.TabUnread, -1);
            return (Target.None, -1);
        }
        var th = ThumbRect();
        if (!th.IsEmpty && Rectangle.Inflate(th, Dpi(4), 0).Contains(p)) return (Target.Bar, -1);
        int y = p.Y - ListTop + _scroll;
        int row = OndaNotificationLogic.FirstVisible(_top, _h, y);
        if (row >= _rows.Count || _top[row] > y) return (Target.None, -1);
        int item = _rowItem[row];
        if (item < 0) return (Target.None, -1);
        if (_items[item].ActionText.Length > 0 && ActionRect(item).Contains(p)) return (Target.Action, item);
        if (p.X >= Width - PadX - BtnD * 2 - Dpi(8) && p.Y - ItemRect(item).Y < Dpi(40))
        {
            if (RemoveRect(item).Contains(p)) return (Target.Remove, item);
            if (ReadRect(item).Contains(p)) return (Target.Read, item);
        }
        return (Target.Row, item);
    }

    // ---------------- Seçim / kaydırma ----------------

    void SetSel(int i, bool byMouse)
    {
        _sel = i;
        _selItem = i >= 0 && i < _items.Length ? _items[i] : null;
        _selByMouse = byMouse && i >= 0;
        if (i >= 0) A11yNotify(AccessibleEvents.Focus, i);
        Invalidate();
    }

    void ScrollTo(int target, bool animate)
    {
        _scrollTarget = OndaNotificationLogic.ClampScroll(target, _total, ViewH);
        if (animate && OndaMotion.On && IsHandleCreated) Animate();
        else { _scroll = _scrollTarget; _scrollF = _scrollTarget; Invalidate(); }
    }

    void EnsureVisible(int item)
    {
        if (item < 0 || item >= _items.Length) return;
        int row = _itemRow[item];
        int top = _top[row], h = _h[row];
        if (row > 0 && _rows[row - 1].IsHeader) { top = _top[row - 1]; h += _h[row - 1]; }
        ScrollTo(OndaNotificationLogic.ScrollToReveal(_scrollTarget, top, h, ViewH, Dpi(4)), true);
    }

    /// <summary>İlk bildirimi seçer (klavyeyle açılınca).</summary>
    public void SelectFirst()
    {
        Measure();
        if (_items.Length > 0) { SetSel(0, false); EnsureVisible(0); }
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        if (_indX.Advance()) more = true;
        if (_indW.Advance()) more = true;
        if (Math.Abs(_scrollTarget - _scrollF) > 0.5f)
        {
            _scrollF += (_scrollTarget - _scrollF) * 0.3f;
            _scroll = (int)Math.Round(_scrollF);
            more = true;
        }
        else if (_scroll != _scrollTarget) { _scrollF = _scrollTarget; _scroll = _scrollTarget; }
        return more;
    }

    // ---------------- Fare ----------------

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Measure();
        ScrollTo(_scrollTarget + (e.Delta > 0 ? -Dpi(84) : Dpi(84)), true);
        RefreshHover(PointToClient(Cursor.Position));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_barDrag)
        {
            if ((e.Button & MouseButtons.Left) == 0) _barDrag = false;
            else
            {
                var th = ThumbRect();
                int track = ViewH - Dpi(8) - th.Height, max = Math.Max(0, _total - ViewH);
                if (track > 0 && max > 0)
                {
                    int target = (int)Math.Round((e.Y - ListTop - Dpi(4) - _barGrab) / track * max);
                    ScrollTo(target, false);
                }
                return;
            }
        }
        RefreshHover(e.Location);
    }

    void RefreshHover(Point p)
    {
        var (kind, item) = HitTest(p);
        int hot = item >= 0 ? item : -1;
        bool changed = hot != _hot || kind != _hotTarget;
        if (hot != _hot && hot >= 0) { SetSel(hot, true); }
        _hot = hot;
        _hotTarget = kind;
        Cursor = kind is Target.None or Target.Bar ? Cursors.Default : Cursors.Hand;
        if (!changed) return;
        Invalidate();
        switch (kind)
        {
            case Target.Read:
                OndaTooltip.Show(this, ReadRect(item), _items[item].IsRead ? OndaStrings.Current.NotifMarkUnread : OndaStrings.Current.NotifMarkRead);
                break;
            case Target.Remove:
                OndaTooltip.Show(this, RemoveRect(item), OndaStrings.Current.NotifRemove);
                break;
            default:
                OndaTooltip.Hide();
                break;
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hot = -1; _hotTarget = Target.None;
        if (_selByMouse) { _sel = -1; _selItem = null; _selByMouse = false; }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var (kind, _) = HitTest(e.Location);
        if (kind == Target.Bar) { var th = ThumbRect(); _barDrag = true; _barGrab = e.Y - th.Y; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool wasDrag = _barDrag;
        _barDrag = false;
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || wasDrag) return;
        var (kind, item) = HitTest(e.Location);
        switch (kind)
        {
            case Target.TabAll: UnreadOnly = false; break;
            case Target.TabUnread: UnreadOnly = true; break;
            case Target.MarkAll: _center.MarkAllRead(); break;
            case Target.Read: _center.MarkRead(_items[item], !_items[item].IsRead); break;
            case Target.Remove: RemoveAt(item); break;
            case Target.Action: _center.RaiseActionClick(_items[item]); break;
            case Target.Row: ActivateItem(item); break;
        }
    }

    void ActivateItem(int item)
    {
        if (item < 0 || item >= _items.Length) return;
        var n = _items[item];
        _center.RaiseItemClick(n);
        CloseRequested?.Invoke(true);
    }

    void RemoveAt(int item)
    {
        if (item < 0 || item >= _items.Length) return;
        OndaTooltip.Hide();
        var n = _items[item];
        int next = OndaNotificationLogic.SelectionAfterRemove(item, _items.Length - 1);
        bool byMouse = _selByMouse;
        _selItem = null;
        _center.Remove(n);
        Measure();
        if (next >= 0 && next < _items.Length) SetSel(next, byMouse);
        RefreshHover(PointToClient(Cursor.Position));
    }

    // ---------------- Klavye ----------------

    protected override bool IsInputKey(Keys k)
        => k is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End
            or Keys.Enter or Keys.Delete or Keys.Space or Keys.Escape || base.IsInputKey(k);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { CloseRequested?.Invoke(false); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        Measure();
        bool handled = true;
        int page = Math.Max(1, ViewH / Math.Max(1, Dpi(64)) - 1);
        switch (e.KeyCode)
        {
            case Keys.Down: MoveBy(1); break;
            case Keys.Up: MoveBy(-1); break;
            case Keys.PageDown: MoveBy(page); break;
            case Keys.PageUp: MoveBy(-page); break;
            case Keys.Home: if (_items.Length > 0) { SetSel(0, false); _hot = -1; EnsureVisible(0); ScrollTo(0, true); } break;
            case Keys.End: if (_items.Length > 0) { SetSel(_items.Length - 1, false); _hot = -1; EnsureVisible(_items.Length - 1); } break;
            case Keys.Right: UnreadOnly = true; break;
            case Keys.Left: UnreadOnly = false; break;
            case Keys.Enter: ActivateItem(_sel); break;
            case Keys.Delete: RemoveAt(_sel); break;
            case Keys.Space: if (_sel >= 0) _center.MarkRead(_items[_sel], !_items[_sel].IsRead); break;
            default: handled = false; break;
        }
        if (handled) { e.Handled = true; e.SuppressKeyPress = true; }
        base.OnKeyDown(e);
    }

    void MoveBy(int delta)
    {
        int i = OndaNotificationLogic.MoveSelection(_sel, delta, _items.Length);
        if (i < 0) return;
        _hot = -1; _hotTarget = Target.None;
        SetSel(i, false);
        EnsureVisible(i);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        Measure();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);

        int lt = ListTop;
        var listRect = new Rectangle(0, lt, Width, Math.Max(0, Height - lt));
        var state = g.Save();
        g.SetClip(listRect, CombineMode.Intersect);
        if (_items.Length == 0) PaintEmpty(g, listRect);
        else
        {
            int first = OndaNotificationLogic.FirstVisible(_top, _h, _scroll);
            for (int i = first; i < _rows.Count; i++)
            {
                int y = lt + _top[i] - _scroll;
                if (y >= Height) break;
                if (_rows[i].IsHeader) PaintGroup(g, _rows[i].Group!.Value, y);
                else PaintItem(g, _rowItem[i], y);
            }
        }
        g.Restore(state);

        var th = ThumbRect();
        if (!th.IsEmpty)
        {
            bool hv = _hotTarget == Target.Bar || _barDrag;
            var t = hv ? Rectangle.Inflate(th, Dpi(1), 0) : th;
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, hv ? 150 : 80), t, t.Width / 2f);
        }

        PaintHeader(g);
        PaintTabs(g);
    }

    void PaintHeader(Graphics g)
    {
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, 0, Width, HeaderH);
        Gfx.Text(g, OndaStrings.Current.NotifTitle, OndaTheme.FontTitle, new Rectangle(PadX, 0, Math.Max(0, Width - PadX * 2 - _markAllW - Dpi(8)), HeaderH), c.Text, Gfx.Left);
        bool can = _center.UnreadCount > 0;
        bool hover = _hotTarget == Target.MarkAll && can;
        var lc = can ? ColorX.Readable(c.Primary) : ColorX.Alpha(c.TextMuted, 150);
        if (hover) lc = ColorX.Shade(lc, 0.15f);
        var r = MarkAllRect();
        Gfx.Text(g, _markAllText, OndaTheme.FontSemiboldSmall, r, lc, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        if (hover)
            using (var pen = new Pen(ColorX.Alpha(lc, 160), 1f)) g.DrawLine(pen, r.X, HeaderH / 2 + Dpi(8), r.Right - Dpi(2), HeaderH / 2 + Dpi(8));
    }

    void PaintTabs(Graphics g)
    {
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, HeaderH, Width, TabsH);
        for (int k = 0; k < 2; k++)
        {
            bool unread = k == 1;
            bool selected = unread == _unreadOnly;
            bool hover = _hotTarget == (unread ? Target.TabUnread : Target.TabAll);
            var r = TabRect(unread);
            var col = selected ? c.Text : hover ? ColorX.Blend(c.TextMuted, c.Text, 0.5f) : c.TextMuted;
            Gfx.Text(g, unread ? _tabUnreadText : _tabAllText, OndaTheme.FontSemibold, new Rectangle(r.X, r.Y, r.Width, r.Height - Dpi(2)), col, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        }
        using (var pen = new Pen(c.Border, 1f)) g.DrawLine(pen, 0, ListTop - 1, Width, ListTop - 1);
        float ix = _indX.Value, iw = _indW.Value;
        if (iw > 0) Gfx.FillRound(g, c.Primary, new RectangleF(ix, ListTop - Dpi(2) - 1, iw, Dpi(2) + 1), Dpi(1f));
    }

    void PaintGroup(Graphics g, NotificationGroup group, int y)
    {
        var c = C;
        Gfx.Text(g, OndaNotificationLogic.GroupText(group), OndaTheme.FontSemiboldSmall,
            new Rectangle(PadX, y + Dpi(10), Width - PadX * 2, GroupH - Dpi(12)), c.TextMuted, Gfx.Left);
    }

    void PaintItem(Graphics g, int item, int y)
    {
        var c = C;
        var n = _items[item];
        int h = _h[_itemRow[item]];
        bool sel = item == _sel, hot = item == _hot;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        var now = _center.Now;

        var bg = new RectangleF(Dpi(6), y + 1, Width - Dpi(12), h - 2);
        float rad = Dpi(8f);
        if (!n.IsRead) Gfx.FillRound(g, ColorX.Alpha(c.Primary, dark ? 24 : 13), bg, rad);
        if (sel) Gfx.FillRound(g, ColorX.Alpha(c.Text, 12), bg, rad);
        if (sel && !_selByMouse && Focused) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), bg, rad, 1.5f);

        // tür ikonu
        var (glyph, kindColor) = OndaMessageBox.Visual(n.Kind);
        string icon = n.Icon.Length > 0 ? n.Icon : glyph;
        var disc = new RectangleF(PadX, y + Dpi(12), IconD, IconD);
        Gfx.FillRound(g, ColorX.Alpha(kindColor, dark ? 44 : 34), disc, IconD / 2f);
        Gfx.Text(g, icon, OndaTheme.IconFont, Rectangle.Round(disc), ColorX.Readable(kindColor), Gfx.Center);

        // sağ üst: zaman + nokta ya da mini düğmeler
        int rowY = y + Dpi(12);
        int titleRight;
        if (hot && (_hotTarget is Target.Row or Target.Read or Target.Remove or Target.Action))
        {
            var rd = ReadRect(item);
            var rm = RemoveRect(item);
            PaintMiniButton(g, rd, _hotTarget == Target.Read, n.IsRead ? MiniIcon.Unread : MiniIcon.Check);
            PaintMiniButton(g, rm, _hotTarget == Target.Remove, MiniIcon.Remove);
            titleRight = rd.X - Dpi(6);
        }
        else
        {
            string time = OndaNotificationLogic.Relative(n.Time, now);
            int tw = Gfx.Measure(time, OndaTheme.FontSmall).Width + Dpi(2);
            int timeRight = Width - PadX - Dpi(14);
            Gfx.Text(g, time, OndaTheme.FontSmall, new Rectangle(timeRight - tw, rowY, tw, TitleH), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
            if (!n.IsRead)
                Gfx.FillRound(g, c.Primary, new RectangleF(Width - PadX - Dpi(8), rowY + (TitleH - Dpi(8)) / 2f, Dpi(8), Dpi(8)), Dpi(4f));
            titleRight = timeRight - tw - Dpi(8);
        }

        // başlık
        var titleCol = n.IsRead ? ColorX.Blend(c.Text, c.TextMuted, 0.45f) : c.Text;
        Gfx.Text(g, n.Title, n.IsRead ? OndaTheme.Font : OndaTheme.FontSemibold,
            new Rectangle(TextX, rowY, Math.Max(Dpi(20), titleRight - TextX), TitleH), titleCol, Gfx.Left);

        int cy = rowY + TitleH;
        int lines = LinesOf(n);
        if (lines > 0)
        {
            var tc = n.IsRead ? c.TextMuted : ColorX.Blend(c.TextMuted, c.Text, 0.35f);
            Gfx.Text(g, n.Text, OndaTheme.Font, new Rectangle(TextX, cy, TextW, lines * _lineH), tc,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            cy += lines * _lineH + Dpi(2);
        }
        if (n.Sender.Length > 0)
        {
            int av = Dpi(16);
            var avr = new RectangleF(TextX, cy + Dpi(3), av, av);
            AvatarPainter.Draw(g, avr, n.Sender, null, OndaAvatarShape.Circle);
            Gfx.Text(g, n.Sender, OndaTheme.FontSmall, new Rectangle(TextX + av + Dpi(6), cy + Dpi(2), Math.Max(Dpi(20), TextW - av - Dpi(6)), Dpi(18)), c.TextMuted, Gfx.Left);
            cy += Dpi(24);
        }
        if (n.ActionText.Length > 0)
        {
            var ar = ActionRect(item);
            bool ah = hot && _hotTarget == Target.Action;
            var pc = ColorX.Readable(c.Primary);
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, ah ? (dark ? 70 : 44) : (dark ? 44 : 26)), ar, Dpi(7f));
            Gfx.Text(g, n.ActionText, OndaTheme.FontSemiboldSmall, ar, pc, Gfx.Center);
        }
    }

    enum MiniIcon { Check, Unread, Remove }

    void PaintMiniButton(Graphics g, Rectangle r, bool hover, MiniIcon icon)
    {
        var c = C;
        if (hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), r, Dpi(6f));
        var col = hover ? c.Text : c.TextMuted;
        if (icon == MiniIcon.Unread)
        {
            float d = Dpi(8);
            Gfx.FillRound(g, hover ? ColorX.Readable(c.Primary) : ColorX.Alpha(c.Primary, 210), new RectangleF(r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d), d / 2f);
            return;
        }
        Gfx.Text(g, icon == MiniIcon.Check ? "" : "", OndaTheme.IconFontSmall, r, col, Gfx.Center);
    }

    void PaintEmpty(Graphics g, Rectangle area)
    {
        var c = C;
        var s = OndaStrings.Current;
        bool unread = _unreadOnly && _center.Items.Count > 0;
        string title = unread ? s.NotifEmptyUnreadTitle : s.NotifEmptyTitle;
        string text = unread ? s.NotifEmptyUnreadText : s.NotifEmptyText;
        float cx = area.Width / 2f, cy = area.Y + area.Height / 2f - Dpi(14);
        int D = Dpi(56);
        var disc = new RectangleF(cx - D / 2f, cy - D - Dpi(2), D, D);
        var col = unread ? c.Success : c.Primary;
        Gfx.FillRound(g, ColorX.Alpha(col, 24), disc, D / 2f);
        if (unread) Gfx.Text(g, "", OndaTheme.IconFontLarge, Rectangle.Round(disc), ColorX.Readable(col), Gfx.Center);
        else
        {
            float s2 = D * 0.46f;
            var box = new RectangleF(disc.X + (D - s2) / 2f, disc.Y + (D - s2) / 2f, s2, s2);
            using var path = OndaNotificationBell.BellPath(box);
            using var pen = new Pen(ColorX.Readable(col), Math.Max(1.4f, s2 / 24f * 1.8f)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawPath(pen, path);
        }
        Gfx.Text(g, title, OndaTheme.FontSemibold, new Rectangle(0, (int)cy + Dpi(10), Width, Dpi(22)), c.Text, Gfx.Center);
        Gfx.Text(g, text, OndaTheme.FontSmall, new Rectangle(Dpi(24), (int)cy + Dpi(34), Width - Dpi(48), Dpi(20)), c.TextMuted, Gfx.Center);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => OndaStrings.Current.NotifListName;
    int IOndaAccessible.A11yChildCount { get { Measure(); return _items.Length; } }

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        Measure();
        if (i < 0 || i >= _items.Length) return default;
        var n = _items[i];
        string name = n.Title + ", " + OndaNotificationLogic.Relative(n.Time, _center.Now);
        if (!n.IsRead) name += ", " + OndaStrings.Current.NotifUnreadState;
        var st = AccessibleStates.Focusable | AccessibleStates.Selectable;
        if (i == _sel) st |= AccessibleStates.Selected | AccessibleStates.Focused;
        return new(name, AccessibleRole.ListItem, st, ItemRect(i), n.Text.Length > 0 ? n.Text : null, OndaStrings.Current.ActionClick);
    }

    void IOndaAccessible.A11yChildAction(int i) { Measure(); ActivateItem(i); }
}

/// <summary>
/// Bildirim panelinin açılır penceresi: odak alan, gölgeli, yuvarlak köşeli; dışarı tıklayınca ya da Esc ile kapanır.
/// </summary>
internal sealed class NotificationPopup : Form
{
    const int AnimMs = 140;
    readonly Stopwatch _clock = new();
    System.Windows.Forms.Timer? _timer;
    Point _end;
    int _offsetY;
    bool _closing;

    /// <summary>İçerik kontrolü.</summary>
    public NotificationPanelView View { get; }

    /// <summary>Pencere odak kaybıyla (dışarı tıklama) mı kapandı.</summary>
    public bool ClosedByDeactivate { get; private set; }

    /// <summary>Bildirime tıklanınca pencere kapansın mı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CloseOnItemClick { get; set; } = true;

    public NotificationPopup(OndaNotificationCenter center, Size contentSize)
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = false;
        Padding = new Padding(1);
        BackColor = OndaTheme.Colors.Border;
        View = new NotificationPanelView(center) { Dock = DockStyle.Fill };
        View.CloseRequested += byItem => { if (!byItem || CloseOnItemClick) CloseSoon(); };
        Controls.Add(View);
        ClientSize = new Size(contentSize.Width + 2, contentSize.Height + 2);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80;        // TOOLWINDOW
            cp.ClassStyle |= 0x20000;  // gölge
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 2); }

    /// <summary>Verilen ekran dikdörtgenine açar; hareket açıksa yumuşakça belirir.</summary>
    public void Present(Rectangle bounds, Form? owner, bool openedUpwards, bool selectFirst)
    {
        BackColor = OndaTheme.Colors.Border;
        _end = bounds.Location;
        _offsetY = openedUpwards ? Lift : -Lift;
        bool animate = OndaMotion.On;
        if (animate) { Opacity = 0; Bounds = new Rectangle(bounds.X, bounds.Y + _offsetY, bounds.Width, bounds.Height); }
        else Bounds = bounds;
        if (owner != null && owner.Visible && !owner.IsDisposed) Show(owner); else { TopMost = true; Show(); }
        if (Size != bounds.Size) Size = bounds.Size;
        Activate();
        View.Focus();
        if (selectFirst) View.SelectFirst();
        if (animate)
        {
            Location = new Point(_end.X, _end.Y + _offsetY);
            _clock.Restart();
            _timer = new System.Windows.Forms.Timer { Interval = 15 };
            _timer.Tick += (_, _) => Tick();
            _timer.Start();
        }
    }

    int Lift => OndaDpi.ScaleFor(6, DeviceDpi);

    void Tick()
    {
        if (IsDisposed) return;
        float t = Math.Min(1f, _clock.ElapsedMilliseconds / (float)AnimMs);
        float k = OndaMotion.EaseOut(t);
        Opacity = k;
        Location = new Point(_end.X, _end.Y + (int)Math.Round(_offsetY * (1 - k)));
        if (t >= 1f) { _timer?.Stop(); Opacity = 1; Location = _end; }
    }

    void CloseSoon()
    {
        if (_closing || !IsHandleCreated) return;
        _closing = true;
        BeginInvoke(new Action(Close));
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_closing || !IsHandleCreated) return;
        ClosedByDeactivate = true;
        CloseSoon();
    }

    protected override void OnFormClosing(FormClosingEventArgs e) { _closing = true; base.OnFormClosing(e); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer?.Dispose();
        base.Dispose(disposing);
    }
}
