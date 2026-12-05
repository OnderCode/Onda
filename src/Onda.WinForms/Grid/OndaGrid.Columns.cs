using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace Onda;

// Kolon menüsü (başlığa sağ tık), kolon seçici ve düzen kaydet/yükle.
[System.Drawing.ToolboxBitmap(typeof(OndaGrid))]
public partial class OndaGrid
{
    const string LayoutHeader = "onda-grid 1";
    string? _defaultLayout;
    int _resizeStartLogical;
    bool _loadingLayout;
    OndaPopup? _chooserPopup;
    ColumnChooserMessageFilter? _chooserFilter;

    /// <summary>
    /// Kolon başlığına sağ tıklayınca menü açılır: sıralama, genişliği sığdır, kolonu gizle, sabitle,
    /// kolon seçici, filtreleri temizle ve varsayılan düzene dönüş.
    /// </summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowColumnMenu { get; set; } = true;

    /// <summary>
    /// Kullanıcı düzeni değiştirdiğinde (kolon sırası, genişlik, görünürlük, sıralama, sabitleme): <see cref="SaveLayout"/> ile
    /// saklamak için. <see cref="LoadLayout"/> tetiklemez. Kolonun Visible/Width özelliğini koddan değiştirmek de tetiklemez.
    /// </summary>
    public event EventHandler? LayoutChanged;

    void RaiseLayoutChanged()
    {
        if (_loadingLayout) return;
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    static string ColumnKey(OndaGridColumn c) => Clean(c.Field.Length > 0 ? c.Field : c.Caption);
    static string Clean(string s) => s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

    // ---------------- Kolon görünürlüğü ----------------

    /// <summary>Kolonu gösterir ya da gizler; son görünen kolon gizlenmez (false döner).</summary>
    public bool SetColumnVisible(OndaGridColumn column, bool visible)
    {
        if (column == null) throw new ArgumentNullException(nameof(column));
        if (column.Visible == visible) return true;
        if (!visible && Columns.Count(c => c.Visible) <= 1) return false;
        EndFilterEdit();
        EndEdit();
        if (!visible && column.FilterText.Length > 0) column.FilterText = "";
        column.Visible = visible;
        _curCol = MathX.Clamp(_curCol, 0, Math.Max(0, VisCols.Count - 1));
        ApplyView();
        ClampScroll();
        Invalidate();
        RaiseLayoutChanged();
        return true;
    }

    // ---------------- Menü ----------------

    /// <summary>Kolon menüsünü verilen noktada açar (<paramref name="column"/> null ise yalnız genel komutlar).</summary>
    public void ShowColumnMenu(OndaGridColumn? column, Point clientPoint)
    {
        EndFilterEdit();
        EndEdit();
        OndaTooltip.Hide();
        BuildColumnMenu(column).Show(this, clientPoint);
    }

    internal OndaContextMenu BuildColumnMenu(OndaGridColumn? col)
    {
        var s = OndaStrings.Current;
        var m = new OndaContextMenu();
        if (col != null)
        {
            m.AddHeader(col.Caption);
            if (col.Sortable)
            {
                var asc = m.Add(s.GridSortAscending, "", () => Sort(col, false));
                asc.Checked = _sortCol == col && !_sortDesc;
                var desc = m.Add(s.GridSortDescending, "", () => Sort(col, true));
                desc.Checked = _sortCol == col && _sortDesc;
                if (_sortCol != null) m.Add(s.GridClearSort, "", () => Sort(null));
                m.AddSeparator();
            }
            m.Add(s.GridAutoFit, "", () => { AutoFit(col); RaiseLayoutChanged(); });
            var hide = m.Add(s.GridHideColumn, "", () => SetColumnVisible(col, false));
            hide.Enabled = Columns.Count(c => c.Visible) > 1;
            int visIndex = VisCols.IndexOf(col);
            if (visIndex >= 0)
            {
                if (FrozenCount > 0 && visIndex < FrozenCount) m.Add(s.GridUnfreeze, "", () => FrozenColumnCount = 0);
                else m.Add(s.GridFreezeColumn, "", () => FrozenColumnCount = visIndex + 1);
            }
            m.AddSeparator();
        }
        m.Add(s.GridColumns + "…", "", () => ShowColumnChooser());
        if (Columns.Any(c => c.FilterText.Length > 0) || _search.Length > 0) m.Add(s.GridClearFilters, "", ClearFilters);
        var reset = m.Add(s.GridResetLayout, "", ResetLayout);
        reset.Enabled = _defaultLayout != null && _defaultLayout != SaveLayout();
        return m;
    }

    // ---------------- Kolon seçici ----------------

    /// <summary>Kolon seçiciyi açar: işaretli kolonlar görünür; tıklayınca anında uygulanır. Konum verilmezse gridin sağ üstü.</summary>
    public void ShowColumnChooser(Point? clientPoint = null)
    {
        CloseColumnChooser();
        var list = new ColumnChooserList(this);
        _chooserPopup = new OndaPopup(list);
        var size = list.PreferredPopupSize();
        var at = clientPoint ?? new Point(Math.Max(0, Width - size.Width - Dpi(8)), 0);
        _chooserPopup.ShowAt(this, new Rectangle(at.X, at.Y, 1, clientPoint == null ? HeaderH : 1), size);
        _chooserFilter = new ColumnChooserMessageFilter(this);
        Application.AddMessageFilter(_chooserFilter);
        if (FindForm() is { } f) { f.Deactivate += ChooserOwnerChanged; f.Move += ChooserOwnerChanged; f.Resize += ChooserOwnerChanged; }
    }

    /// <summary>Kolon seçici açık mı.</summary>
    [Browsable(false)] public bool IsColumnChooserOpen => _chooserPopup is { Visible: true };

    /// <summary>Kolon seçiciyi kapatır.</summary>
    public void CloseColumnChooser()
    {
        if (_chooserFilter != null) { Application.RemoveMessageFilter(_chooserFilter); _chooserFilter = null; }
        if (FindForm() is { } f) { f.Deactivate -= ChooserOwnerChanged; f.Move -= ChooserOwnerChanged; f.Resize -= ChooserOwnerChanged; }
        if (_chooserPopup == null) return;
        var p = _chooserPopup;
        _chooserPopup = null;
        p.Hide();
        p.Dispose();
    }

    void ChooserOwnerChanged(object? s, EventArgs e) => CloseColumnChooser();

    sealed class ColumnChooserMessageFilter(OndaGrid grid) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            var popup = grid._chooserPopup;
            if (popup == null) return false;
            if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
            {
                var c = FromHandle(m.HWnd);
                bool inside = c != null && (c == popup || popup.Contains(c));
                if (!inside && grid.IsHandleCreated) grid.BeginInvoke(new Action(grid.CloseColumnChooser));
            }
            else if (m.Msg == 0x100 && (Keys)(int)m.WParam == Keys.Escape)
            {
                grid.CloseColumnChooser();
                return true;
            }
            return false;
        }
    }

    // ---------------- Düzen kaydet / yükle ----------------

    /// <summary>
    /// Kolon sırası, genişlikleri, görünürlüğü, sıralama ve sabit kolon sayısını metne yazar (ayarlara kaydetmek için).
    /// Kolonlar alan adıyla (yoksa başlığıyla) tanınır.
    /// </summary>
    public string SaveLayout()
    {
        var sb = new StringBuilder();
        sb.Append(LayoutHeader).Append('\n');
        if (_sortCol != null) sb.Append("sort\t").Append(ColumnKey(_sortCol)).Append('\t').Append(_sortDesc ? "desc" : "asc").Append('\n');
        if (_frozenCount > 0) sb.Append("frozen\t").Append(_frozenCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
        foreach (var c in Columns)
            sb.Append("col\t").Append(ColumnKey(c)).Append('\t').Append(c.Width.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(c.Visible ? '1' : '0').Append('\n');
        return sb.ToString();
    }

    /// <summary>
    /// <see cref="SaveLayout"/> metnini uygular. Kayıtta olmayan kolonlar sona eklenir ve görünürlüğünü korur; tanınmayanlar yok sayılır.
    /// Metin geçersizse hiçbir şey değişmez ve false döner. <see cref="LayoutChanged"/> tetiklenmez.
    /// </summary>
    public bool LoadLayout(string? layout)
    {
        if (string.IsNullOrWhiteSpace(layout)) return false;
        var lines = layout!.Replace("\r", "").Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != LayoutHeader) return false;

        var byKey = new Dictionary<string, OndaGridColumn>(StringComparer.Ordinal);
        foreach (var c in Columns) { var k = ColumnKey(c); if (!byKey.ContainsKey(k)) byKey[k] = c; }

        var order = new List<OndaGridColumn>();
        var widths = new Dictionary<OndaGridColumn, (int w, bool vis)>();
        OndaGridColumn? sortCol = null; bool sortDesc = false; int frozen = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            var p = lines[i].Split('\t');
            if (p.Length == 0 || p[0].Length == 0) continue;
            switch (p[0])
            {
                case "col" when p.Length >= 4:
                    if (!byKey.TryGetValue(p[1], out var col) || widths.ContainsKey(col)) break;
                    if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int w)) return false;
                    widths[col] = (Math.Max(col.MinWidth, Math.Min(w, 4000)), p[3] != "0");
                    order.Add(col);
                    break;
                case "sort" when p.Length >= 3:
                    if (byKey.TryGetValue(p[1], out var sc)) { sortCol = sc; sortDesc = p[2] == "desc"; }
                    break;
                case "frozen" when p.Length >= 2:
                    int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out frozen);
                    break;
            }
        }
        // en az bir kolon görünür kalmalı
        bool anyVisible = Columns.Any(c => widths.TryGetValue(c, out var v) ? v.vis : c.Visible);
        if (!anyVisible) return false;

        EndFilterEdit();
        EndEdit();
        _loadingLayout = true;
        try
        {
            foreach (var kv in widths) { kv.Key.Width = kv.Value.w; kv.Key.Visible = kv.Value.vis; if (!kv.Value.vis) kv.Key.FilterText = ""; }
            var rest = Columns.Where(c => !widths.ContainsKey(c)).ToList();
            Columns.Clear();
            Columns.AddRange(order);
            Columns.AddRange(rest);
            _frozenCount = Math.Max(0, frozen);
            _sortCol = sortCol != null && sortCol.Visible ? sortCol : null;
            _sortDesc = sortDesc;
            _curCol = MathX.Clamp(_curCol, 0, Math.Max(0, VisCols.Count - 1));
            ApplyView();
            ClampScroll();
            Invalidate();
            ColumnsReordered?.Invoke(this, EventArgs.Empty);
        }
        finally { _loadingLayout = false; }
        return true;
    }

    /// <summary>Kolonların veri ilk bağlandığındaki düzenine (sıra, genişlik, görünürlük, sıralama, sabitleme) döner.</summary>
    public void ResetLayout()
    {
        if (_defaultLayout == null) return;
        if (LoadLayout(_defaultLayout)) RaiseLayoutChanged();
    }

    /// <summary>
    /// Şimdiki düzeni "varsayılan" olarak işaretler (<see cref="ResetLayout"/> buna döner). Kolonlar veri bağlanmadan
    /// sonra koddan değiştirildiyse çağırın; normalde ilk veri bağlanışında kendiliğinden alınır.
    /// </summary>
    public void MarkDefaultLayout() => _defaultLayout = SaveLayout();

    // ---------------- Kolon seçici listesi ----------------

    sealed class ColumnChooserList : OndaControl
    {
        readonly OndaGrid _grid;
        int _hover = -1;
        int _scroll;

        public ColumnChooserList(OndaGrid grid)
        {
            _grid = grid;
            Font = grid.Font;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = OndaStrings.Current.GridColumns;
        }

        int RowH => Dpi(32);
        int TitleH => Dpi(34);
        int FootH => Dpi(36);
        int Rows => _grid.Columns.Count;
        int ListH => Height - TitleH - FootH;
        int MaxScroll => Math.Max(0, Rows * RowH - ListH);

        public Size PreferredPopupSize()
        {
            int w = Gfx.Measure(OndaStrings.Current.GridColumns, OndaTheme.FontSemibold).Width + Dpi(40);
            foreach (var c in _grid.Columns) w = Math.Max(w, Gfx.Measure(c.Caption, Font).Width + Dpi(64));
            w = MathX.Clamp(w, Dpi(200), Dpi(360));
            int h = TitleH + FootH + Math.Min(Rows, 12) * RowH + Dpi(4);
            return new Size(w, h);
        }

        int RowAt(Point p)
        {
            if (p.Y < TitleH || p.Y >= Height - FootH) return -1;
            int i = (p.Y - TitleH + _scroll) / RowH;
            return i >= 0 && i < Rows ? i : -1;
        }

        bool OverFooter(Point p) => p.Y >= Height - FootH;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = OverFooter(e.Location) ? -2 : RowAt(e.Location);
            if (h != _hover) { _hover = h; Invalidate(); }
            Cursor = h != -1 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll = MathX.Clamp(_scroll - e.Delta / 120 * RowH, 0, MaxScroll);
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (OverFooter(e.Location))
            {
                foreach (var c in _grid.Columns.ToList()) if (!c.Visible) _grid.SetColumnVisible(c, true);
                Invalidate();
                return;
            }
            int i = RowAt(e.Location);
            if (i < 0) return;
            var col = _grid.Columns[i];
            if (!_grid.SetColumnVisible(col, !col.Visible)) System.Media.SystemSounds.Beep.Play();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            g.Clear(c.Surface);
            Gfx.Text(g, OndaStrings.Current.GridColumns, OndaTheme.FontSemibold, new Rectangle(Dpi(14), 0, Width - Dpi(28), TitleH), c.Text);
            using (var line = new Pen(c.Border)) g.DrawLine(line, 0, TitleH - 1, Width, TitleH - 1);

            var st = g.Save();
            g.IntersectClip(new Rectangle(0, TitleH, Width, ListH));
            int visibleCount = _grid.Columns.Count(x => x.Visible);
            for (int i = 0; i < Rows; i++)
            {
                int y = TitleH + i * RowH - _scroll;
                if (y + RowH < TitleH || y > Height - FootH) continue;
                var col = _grid.Columns[i];
                var rr = new Rectangle(0, y, Width, RowH);
                if (i == _hover) using (var hb = new SolidBrush(ColorX.Alpha(c.Text, 12))) g.FillRectangle(hb, rr);
                bool locked = col.Visible && visibleCount <= 1;
                var box = new RectangleF(Dpi(14), y + (RowH - Dpi(16)) / 2f, Dpi(16), Dpi(16));
                if (col.Visible)
                {
                    Gfx.FillRound(g, locked ? ColorX.Alpha(c.Primary, 120) : c.Primary, box, Dpi(4f));
                    float k = DpiScale;
                    using var pen = new Pen(Color.White, 1.8f * k);
                    g.DrawLines(pen, new[] { new PointF(box.X + 4 * k, box.Y + 8.5f * k), new PointF(box.X + 7 * k, box.Y + 11.5f * k), new PointF(box.X + 12 * k, box.Y + 5.5f * k) });
                }
                else Gfx.DrawRound(g, c.BorderStrong, box, Dpi(4f), Dpi(1.4f));
                Gfx.Text(g, col.Caption.Length > 0 ? col.Caption : col.Field, Font, new Rectangle(Dpi(42), y, Width - Dpi(54), RowH), col.Visible ? c.Text : c.TextMuted);
            }
            g.Restore(st);

            if (MaxScroll > 0)
            {
                int track = ListH - Dpi(8);
                int th = Math.Max(Dpi(24), track * ListH / Math.Max(1, Rows * RowH));
                int ty = TitleH + Dpi(4) + (track - th) * _scroll / MaxScroll;
                Gfx.FillRound(g, ColorX.Alpha(c.Text, 60), new RectangleF(Width - Dpi(7), ty, Dpi(4), th), Dpi(2f));
            }

            int fy = Height - FootH;
            using (var line = new Pen(c.Border)) g.DrawLine(line, 0, fy, Width, fy);
            bool anyHidden = _grid.Columns.Any(x => !x.Visible);
            if (_hover == -2 && anyHidden) using (var hb = new SolidBrush(ColorX.Alpha(c.Text, 12))) g.FillRectangle(hb, 0, fy + 1, Width, FootH - 1);
            Gfx.Text(g, OndaStrings.Current.GridShowAllColumns, OndaTheme.FontSemiboldSmall, new Rectangle(Dpi(14), fy, Width - Dpi(28), FootH), anyHidden ? c.Primary : c.TextMuted);
        }
    }
}
