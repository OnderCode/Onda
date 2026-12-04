namespace Onda;

/// <summary>Etiket öneri listesinin bir satırı.</summary>
internal sealed class MentionRow
{
    public OndaMentionItem Item = new();
    public IReadOnlyList<(int Start, int Length)> Highlights = Array.Empty<(int, int)>();
}

/// <summary>
/// <see cref="OndaMentionBox"/> öneri listesi: avatar ya da ikon, vurgulu ad ve alt yazı. Odak almaz; seçimi sahibi kutu klavyeyle yürütür.
/// </summary>
internal sealed class OndaMentionSuggestList : Control
{
    readonly Control _dpiOwner;
    List<MentionRow> _rows = new();
    int _sel, _hover = -1, _scroll;
    bool _twoLine;
    string? _empty;

    public event Action<int>? RowClicked;

    public OndaMentionSuggestList(Control dpiOwner)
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
    int RowH => Dpi(_twoLine ? 46 : 36);
    int Pad => Dpi(4);

    public int SelectedIndex => _sel;
    public int Count => _rows.Count;

    public void SetRows(List<MentionRow> rows, string? emptyText)
    {
        _rows = rows;
        _empty = emptyText;
        _twoLine = rows.Any(r => r.Item.Subtitle.Length > 0);
        _sel = 0;
        _hover = -1;
        _scroll = 0;
        BackColor = C.Surface;
        Invalidate();
    }

    /// <summary>En çok <paramref name="maxRows"/> satır görünecek yükseklik.</summary>
    public int PreferredHeight(int maxRows)
    {
        if (_rows.Count == 0) return Dpi(72);
        return Math.Min(_rows.Count, Math.Max(1, maxRows)) * RowH + Pad * 2 + Dpi(2);
    }

    int Total => _rows.Count * RowH + Pad * 2;
    int MaxScroll => Math.Max(0, Total - Math.Max(0, Height - Dpi(2)));

    public void MoveSel(int dir)
    {
        if (_rows.Count == 0) return;
        _sel = (_sel + dir + _rows.Count) % _rows.Count;
        int top = Pad + _sel * RowH, bottom = top + RowH, view = Math.Max(1, Height - Dpi(2));
        if (top < _scroll + Pad) _scroll = Math.Max(0, top - Pad);
        else if (bottom + Pad > _scroll + view) _scroll = bottom + Pad - view;
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
        Invalidate();
    }

    int RowAt(Point p)
    {
        int i = (p.Y + _scroll - Pad) / RowH;
        return p.Y + _scroll >= Pad && i >= 0 && i < _rows.Count ? i : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = RowAt(e.Location);
        if (h == _hover) return;
        _hover = h;
        if (h >= 0) _sel = h;
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = RowAt(e.Location);
        if (e.Button == MouseButtons.Left && i >= 0) RowClicked?.Invoke(i);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _scroll = MathX.Clamp(_scroll + (e.Delta > 0 ? -RowH : RowH), 0, MaxScroll);
        Invalidate();
    }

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
                Gfx.Text(g, "", OndaTheme.IconFontLarge, new Rectangle(0, Dpi(10), Width, Dpi(28)), ColorX.Alpha(c.TextMuted, 170), Gfx.Center);
                Gfx.Text(g, _empty, OndaTheme.Font, new Rectangle(0, Dpi(40), Width, Dpi(22)), c.TextMuted, Gfx.Center);
            }
            return;
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            int y = Pad + i * RowH - _scroll;
            if (y + RowH < 0 || y > Height) continue;
            PaintRow(g, _rows[i], new Rectangle(Pad, y, Width - Pad * 2 - Dpi(4), RowH), i == _sel);
        }

        if (MaxScroll > 0)
        {
            float trackH = Height - Dpi(12f), thumb = Math.Max(Dpi(24f), trackH * Height / Total);
            float ty = Dpi(6f) + (trackH - thumb) * (_scroll / (float)MaxScroll);
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 110), new RectangleF(Width - Dpi(6f), ty, Dpi(3f), thumb), Dpi(1.5f));
        }
    }

    void PaintRow(Graphics g, MentionRow row, Rectangle r, bool selected)
    {
        var c = C;
        var it = row.Item;
        if (selected) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 26), r, Dpi(6f));

        int s = Dpi(26);
        var ab = new RectangleF(r.X + Dpi(8), r.Y + (r.Height - s) / 2f, s, s);
        if (it.Icon.Length > 0)
        {
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 30), ab, Dpi(7f));
            Gfx.Text(g, it.Icon, OndaTheme.IconFont, Rectangle.Round(ab), c.Primary, Gfx.Center);
        }
        else AvatarPainter.Draw(g, ab, it.Text, it.Image, OndaAvatarShape.Circle);

        int tx = r.X + Dpi(8) + s + Dpi(10);
        int tw = r.Right - tx - Dpi(8);
        var nameR = _twoLine && it.Subtitle.Length > 0
            ? new Rectangle(tx, r.Y + Dpi(4), tw, Dpi(20))
            : new Rectangle(tx, r.Y, tw, r.Height);

        if (row.Highlights.Count > 0)
        {
            int dotW = Gfx.Measure(".", OndaTheme.FontSemibold).Width;
            int W(string str) => str.Length == 0 ? 0 : Gfx.Measure(str + ".", OndaTheme.FontSemibold).Width - dotW;
            foreach (var (start, len) in row.Highlights)
            {
                int x1 = nameR.X + W(it.Text.Substring(0, start));
                int x2 = Math.Min(nameR.X + W(it.Text.Substring(0, start + len)), nameR.Right);
                if (x2 > x1)
                    Gfx.FillRound(g, ColorX.Alpha(c.Primary, OndaTheme.Mode == OndaThemeMode.Dark ? 80 : 46),
                        new RectangleF(x1 - Dpi(1), nameR.Y + (nameR.Height - Dpi(18)) / 2f, x2 - x1 + Dpi(2), Dpi(18)), Dpi(4f));
            }
        }
        Gfx.Text(g, it.Text, OndaTheme.FontSemibold, nameR, c.Text);
        if (_twoLine && it.Subtitle.Length > 0)
            Gfx.Text(g, it.Subtitle, OndaTheme.FontSmall, new Rectangle(tx, r.Y + Dpi(23), tw, Dpi(18)), c.TextMuted);
    }
}
