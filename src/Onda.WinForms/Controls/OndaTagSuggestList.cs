namespace Onda;

/// <summary>Öneri listesindeki bir satır: öneri ya da "oluştur" satırı.</summary>
internal sealed class OndaTagSuggestRow
{
    public string Text = "";
    public Color Color;
    public bool Create;
    public IReadOnlyList<(int Start, int Length)> Highlights = Array.Empty<(int, int)>();
}

/// <summary>
/// <see cref="OndaTagBox"/> öneri listesi: renk noktalı satırlar, eşleşen harfler vurgulu, sonda
/// "“xyz” oluştur" satırı. Yalnız görünen satırlar çizilir; ok tuşlarıyla ya da fareyle seçilir.
/// </summary>
internal sealed class OndaTagSuggestList : Control
{
    readonly Control _dpiOwner;
    List<OndaTagSuggestRow> _rows = new();
    int[] _y = Array.Empty<int>();
    int _total, _sel = -1, _hover = -1, _scroll;
    string? _empty;
    string _createFormat = OndaStrings.Current.TagBoxCreateFormat;

    public event Action<int>? RowClicked;

    public OndaTagSuggestList(Control dpiOwner)
    {
        _dpiOwner = dpiOwner;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        BackColor = OndaTheme.Colors.Surface;
    }

    static OndaPalette C => OndaTheme.Colors;
    int Dpi(int px) => OndaDpi.ScaleFor(px, _dpiOwner.DeviceDpi);
    float Dpi(float px) => OndaDpi.ScaleFor(px, _dpiOwner.DeviceDpi);
    int RowH => Dpi(34);
    int Pad => Dpi(4);
    int SepH => Dpi(9);

    public int SelectedIndex => _sel;

    /// <summary>Satırları ve boş durum metnini ayarlar; <paramref name="selected"/> -1 ise seçim yok.</summary>
    public void SetRows(List<OndaTagSuggestRow> rows, string? emptyText, int selected, string createFormat)
    {
        _rows = rows;
        _empty = emptyText;
        _createFormat = createFormat;
        _sel = rows.Count == 0 ? -1 : Math.Min(selected, rows.Count - 1);
        _hover = -1;
        _y = new int[rows.Count];
        int y = Pad;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Create && i > 0) y += SepH;
            _y[i] = y;
            y += RowH;
        }
        _total = y + Pad;
        _scroll = 0;
        BackColor = C.Surface;
        EnsureSelectedVisible();
        Invalidate();
    }

    /// <summary>En çok <paramref name="maxRows"/> satır görünecek yükseklik (boş durumda sabit).</summary>
    public int PreferredHeight(int maxRows)
    {
        if (_rows.Count == 0) return Dpi(96);
        int shown = Math.Min(_rows.Count, Math.Max(1, maxRows));
        int h = _y[shown - 1] + RowH + Pad;
        return Math.Min(h, _total) + Dpi(2);
    }

    int MaxScroll => Math.Max(0, _total - Math.Max(0, Height - Dpi(2)));

    public void MoveSelection(int dir)
    {
        if (_rows.Count == 0) return;
        _sel = _sel < 0 ? (dir > 0 ? 0 : _rows.Count - 1) : MathX.Clamp(_sel + dir, 0, _rows.Count - 1);
        EnsureSelectedVisible();
        Invalidate();
    }

    public void ScrollRows(int rows)
    {
        _scroll = MathX.Clamp(_scroll + rows * RowH, 0, MaxScroll);
        Invalidate();
    }

    void EnsureSelectedVisible()
    {
        if (_sel < 0 || _sel >= _rows.Count) return;
        int top = _y[_sel] - (_rows[_sel].Create && _sel > 0 ? SepH : 0), bottom = _y[_sel] + RowH;
        int view = Math.Max(1, Height - Dpi(2));
        if (Height <= 0) return;
        if (top < _scroll + Pad) _scroll = Math.Max(0, top - Pad);
        else if (bottom + Pad > _scroll + view) _scroll = bottom + Pad - view;
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
    }

    int RowAt(Point p)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            int y = _y[i] - _scroll;
            if (p.Y >= y && p.Y < y + RowH) return i;
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = RowAt(e.Location);
        if (h != _hover)
        {
            _hover = h;
            if (h >= 0) _sel = h;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int i = RowAt(e.Location);
        if (i >= 0) RowClicked?.Invoke(i);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollRows(e.Delta > 0 ? -2 : 2);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); EnsureSelectedVisible(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, ClientRectangle);

        if (_rows.Count == 0)
        {
            if (_empty != null)
            {
                Gfx.Text(g, "", OndaTheme.IconFontLarge, new Rectangle(0, Dpi(18), Width, Dpi(28)), ColorX.Alpha(c.TextMuted, 170), Gfx.Center);
                Gfx.Text(g, _empty, OndaTheme.Font, new Rectangle(0, Dpi(50), Width, Dpi(24)), c.TextMuted, Gfx.Center);
            }
            return;
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            int y = _y[i] - _scroll;
            if (y + RowH < 0 || y > Height) continue;
            var row = _rows[i];
            if (row.Create && i > 0)
                using (var pen = new Pen(ColorX.Alpha(c.Border, 220)))
                    g.DrawLine(pen, Dpi(10), y - SepH / 2, Width - Dpi(10), y - SepH / 2);
            PaintRow(g, row, new Rectangle(Pad, y, Width - Pad * 2 - Dpi(4), RowH), i == _sel);
        }

        // ince kaydırma çubuğu
        if (MaxScroll > 0)
        {
            float trackH = Height - Dpi(12f), thumb = Math.Max(Dpi(24f), trackH * Height / _total);
            float ty = Dpi(6f) + (trackH - thumb) * (_scroll / (float)MaxScroll);
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 110), new RectangleF(Width - Dpi(6f), ty, Dpi(3f), thumb), Dpi(1.5f));
        }
    }

    void PaintRow(Graphics g, OndaTagSuggestRow row, Rectangle r, bool selected)
    {
        var c = C;
        float rad = Dpi(6f);
        if (selected) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 26), r, rad);

        if (row.Create)
        {
            var icon = new RectangleF(r.X + Dpi(8), r.Y + (r.Height - Dpi(20)) / 2f, Dpi(20), Dpi(20));
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 34), icon, Dpi(6f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, Rectangle.Round(icon), c.Primary, Gfx.Center);
            int kx = r.Right - Dpi(54);
            var tr = new Rectangle(r.X + Dpi(38), r.Y, Math.Max(Dpi(20), kx - r.X - Dpi(46)), r.Height);
            Gfx.Text(g, string.Format(_createFormat, row.Text), OndaTheme.FontSemibold, tr, c.Text);
            if (selected)
            {
                var key = new RectangleF(r.Right - Dpi(50), r.Y + (r.Height - Dpi(20)) / 2f, Dpi(42), Dpi(20));
                Gfx.FillRound(g, c.SurfaceAlt, key, Dpi(5f));
                Gfx.DrawRound(g, c.Border, key, Dpi(5f), 1f);
                Gfx.Text(g, OndaStrings.Current.TagBoxEnterKey,OndaTheme.FontSmall, Rectangle.Round(key), c.TextMuted, Gfx.Center);
            }
            return;
        }

        float d = Dpi(8f);
        var dot = new RectangleF(r.X + Dpi(12), r.Y + (r.Height - d) / 2f, d, d);
        if (row.Color.A != 0)
        {
            using var br = new SolidBrush(ColorX.Readable(row.Color));
            g.FillEllipse(br, dot);
        }
        else
        {
            using var pen = new Pen(ColorX.Alpha(c.TextMuted, 150), Dpi(1.4f));
            g.DrawEllipse(pen, dot.X + 0.7f, dot.Y + 0.7f, d - 1.4f, d - 1.4f);
        }

        var text = new Rectangle(r.X + Dpi(30), r.Y, r.Width - Dpi(42), r.Height);
        if (row.Highlights.Count > 0)
        {
            // TextRenderer sondaki boşluğu ölçmez; her ölçüme sabit bir karakter ekleyip onu çıkarıyoruz
            int dotW = Gfx.Measure(".", OndaTheme.Font).Width;
            int W(string s) => s.Length == 0 ? 0 : Gfx.Measure(s + ".", OndaTheme.Font).Width - dotW;
            foreach (var (start, len) in row.Highlights)
            {
                int x1 = text.X + W(row.Text.Substring(0, start));
                int x2 = Math.Min(text.X + W(row.Text.Substring(0, start + len)), text.Right);
                if (x2 > x1)
                    Gfx.FillRound(g, ColorX.Alpha(c.Primary, OndaTheme.Mode == OndaThemeMode.Dark ? 80 : 46), new RectangleF(x1 - Dpi(1), r.Y + (r.Height - Dpi(20)) / 2f, x2 - x1 + Dpi(2), Dpi(20)), Dpi(4f));
            }
        }
        Gfx.Text(g, row.Text, OndaTheme.Font, text, c.Text);
    }
}
