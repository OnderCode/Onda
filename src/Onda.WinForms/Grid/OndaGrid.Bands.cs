namespace Onda;

// Bant başlıkları (OndaGridColumn.Band) ve birleşik hücreler (OndaGridColumn.MergeCells).
public partial class OndaGrid
{
    const int BandPx = 30;

    bool HasBands
    {
        get
        {
            foreach (var c in Columns) if (c.Visible && !string.IsNullOrEmpty(c.Band)) return true;
            return false;
        }
    }

    int BandH => HasBands ? Dpi(BandPx) : 0;

    // Bantlı kolonun kendi başlığı bandın altından başlar; bantsız kolon başlığın tamamını kullanır.
    int BandTop(OndaGridColumn col) => string.IsNullOrEmpty(col.Band) ? 0 : BandH;

    /// <summary>Nokta bir bant başlığının üstünde mi.</summary>
    internal bool InBand(Point p) => ShowHeader && p.Y >= 0 && p.Y < BandH && ColumnAt(p.X) is { } c && !string.IsNullOrEmpty(c.Band);

    /// <summary>Bant hücreleri: yan yana aynı bandı taşıyan kolonlar (sabit ve kayan alan ayrı parçadır).</summary>
    internal List<(string text, Rectangle r, bool frozen)> BandRects()
    {
        var list = new List<(string text, Rectangle r, bool frozen)>();
        int h = BandH;
        if (h == 0) return list;
        bool open = false;
        foreach (var (col, r, frozen) in ColumnRectsEx(0, h))
        {
            if (string.IsNullOrEmpty(col.Band)) { open = false; continue; }
            if (open && list[list.Count - 1] is var last && last.text == col.Band && last.frozen == frozen)
                list[list.Count - 1] = (last.text, Rectangle.FromLTRB(last.r.Left, 0, r.Right, h), frozen);
            else list.Add((col.Band, r, frozen));
            open = true;
        }
        return list;
    }

    void PaintBands(Graphics g, OndaPalette c)
    {
        if (BandH == 0) return;
        int fw = FrozenWidth;
        using var line = new Pen(c.Border);
        foreach (var (text, r, frozen) in BandRects())
        {
            if (r.Right <= 0 || r.Left >= Width || (!frozen && r.Right <= fw)) continue;
            var st = ClipScrolling(g, frozen, r, fw, 0, r.Height);
            using (var b = new SolidBrush(ColorX.Alpha(c.Text, 8))) g.FillRectangle(b, r);
            // yazı bandın görünen kısmında ortalanır: yatay kaydırmada bant adı kaybolmaz
            int left = Math.Max(r.Left, frozen ? 0 : fw), right = Math.Min(r.Right, Width);
            var tr = new Rectangle(left + Dpi(6), r.Y, right - left - Dpi(12), r.Height);
            if (tr.Width > Dpi(8)) Gfx.Text(g, text, OndaTheme.FontSemiboldSmall, tr, c.Text, Gfx.Center);
            g.DrawLine(line, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
            if (r.Left > 0) g.DrawLine(line, r.Left - 1, 0, r.Left - 1, HeaderH - 1);
            g.DrawLine(line, r.Right - 1, 0, r.Right - 1, HeaderH - 1);
            if (st != null) g.Restore(st);
        }
    }

    // ---------------- Birleşik hücreler ----------------

    bool Mergeable(OndaGridColumn col) => col.MergeCells && Lead(col) == 0
        && col.Kind is not (OndaColumnKind.Check or OndaColumnKind.Progress);

    // Düzenlenen ya da değiştirilmiş hücre kendi satırında görünür kalsın.
    bool MergeBreaker(object item, OndaGridColumn col) => (_editCol == col && ReferenceEquals(_editItem, item)) || _changed.Contains((item, col));

    /// <summary>
    /// [first, end) aralığındaki satırlarda birleşen hücre öbekleri (iki satırdan kısa olanlar yok).
    /// Yalnız verilen aralık taranır: büyük listede maliyet görünen satır sayısı kadardır.
    /// </summary>
    internal List<(OndaGridColumn col, int first, int count)> MergeRuns(int first, int end)
    {
        var runs = new List<(OndaGridColumn col, int first, int count)>();
        first = Math.Max(0, first);
        end = Math.Min(end, _rows.Count);
        if (ServerMode || end - first < 2) return runs;
        bool[]? breaks = null; // [i]: i. satır, soldaki birleşik kolonlardan birinde yeni öbek başlatıyor
        foreach (var col in VisibleColumns)
        {
            if (!Mergeable(col)) continue;
            breaks ??= new bool[end - first];
            int start = first;
            string? prev = null;
            for (int i = first; i < end; i++)
            {
                var item = _rows[i].Group == null && _rows[i].Detail == null ? _rows[i].Item : null;
                string? text = item == null || MergeBreaker(item, col) ? null : GetText(col, item);
                bool same = i > first && !breaks[i - first] && !string.IsNullOrEmpty(text) && text == prev;
                if (!same)
                {
                    if (i - start > 1) runs.Add((col, start, i - start));
                    start = i;
                    breaks[i - first] = true;
                }
                prev = text;
            }
            if (end - start > 1) runs.Add((col, start, end - start));
        }
        return runs;
    }

    // Satırlar normal çizildikten sonra öbeklerin üstüne tek hücre çizilir; yazı öbeğin görünen kısmında ortalanır.
    void PaintMergedCells(Graphics g, OndaPalette c, List<(OndaGridColumn col, Rectangle r)> cols, int fn, int fw, Pen rowLine)
    {
        if (_rdActive || RowDragPainting) return; // satırlar yer değiştirirken hücreler ayrı görünür
        int first = (int)(_scrollY / RowPx);
        int end = Math.Min(_rows.Count, first + DataHeight / Math.Max(1, RowPx) + 2);
        foreach (var (col, start, count) in MergeRuns(first, end))
        {
            int ci = cols.FindIndex(x => x.col == col);
            var cr = cols[ci].r;
            bool frozen = ci < fn;
            if (cr.Right <= 0 || cr.Left >= Width || (!frozen && cr.Right <= fw)) continue;
            int top = DataTop + start * RowPx - (int)_scrollY;
            var r = new Rectangle(cr.X, top, cr.Width, count * RowPx);
            var item = _rows[start].Item!;
            var st = ClipScrolling(g, frozen, r, fw, r.Y, r.Height);

            var fmt = HasFormatting ? CellFormat(item, col, start, RowFormat(item, c), c) : default;
            using (var back = new SolidBrush(c.Surface)) g.FillRectangle(back, r);
            if (fmt.Back is { } fb)
                using (var b = new SolidBrush(fb)) g.FillRectangle(b, r);

            bool hasSel = _sel >= start && _sel < start + count;
            bool marked = MultiSelectActive ? Enumerable.Range(start, count).Any(i => _marked.Contains(_rows[i].Item!)) : hasSel;
            if (marked)
                using (var b = new SolidBrush(ColorX.Alpha(c.Primary, Focused || HoverSelect ? 38 : 24))) g.FillRectangle(b, r);

            int vt = Math.Max(r.Top, DataTop), vb = Math.Min(r.Bottom, DataBottom);
            if (vb > vt)
            {
                int h = Math.Min(RowPx, r.Height);
                // bir satırdan azı görünüyorsa normal satır gibi kenardan kesilir
                int y = vb - vt >= h ? (vt + vb - h) / 2 : r.Top >= DataTop ? r.Top : r.Bottom - h;
                PaintCell(g, c, col, item, new Rectangle(r.X, y, r.Width, h), marked, fmt.Fore, fmt.Bold);
            }
            if (hasSel && ci == 0)
                using (var bar = new SolidBrush(c.Primary)) g.FillRectangle(bar, 0, DataTop + _sel * RowPx - (int)_scrollY, Dpi(3), RowPx);
            if (AllowEdit && hasSel && ci == _curCol && _editCol == null && Focused)
                Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 200), new RectangleF(r.X + Dpi(2), r.Y + Dpi(3), r.Width - Dpi(4), r.Height - Dpi(6)), Dpi(5f), Dpi(1.5f));
            g.DrawLine(rowLine, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
            g.DrawLine(rowLine, r.Right - 1, r.Top, r.Right - 1, r.Bottom - 1);
            if (st != null) g.Restore(st);
        }
    }
}
