using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda;

public partial class OndaCalendarHeatmap
{
    /// <summary>Bir genişlik için hesaplanmış yerleşim (piksel; paint, fare ve ölçü aynı hesabı kullanır).</summary>
    struct Geo
    {
        public bool Month;
        public int Cols, Rows, Cell, Gap, GridX, GridY, LabelW, Pad, TitleH, TextH, FooterY, FooterH, TotalH, ViewW;
        public DateTime Start, End, GridStart;
        public Rectangle Prev, Next;

        public int Pitch => Cell + Gap;

        public RectangleF RectOf(int col, int row) => new(GridX + col * Pitch, GridY + row * Pitch, Cell, Cell);

        public (int Col, int Row) CellOf(DateTime d) => Month ? MonthCell(GridStart, d) : YearCell(GridStart, d);

        public RectangleF RectOf(DateTime d) { var (c, r) = CellOf(d); return RectOf(c, r); }

        public DateTime DateAt(int col, int row) => Month ? MonthDate(GridStart, col, row) : YearDate(GridStart, col, row);

        /// <summary>Noktanın altındaki gün (boşluklar en yakın hücreye sayılır; aralık dışı günler yok sayılır).</summary>
        public bool Hit(Point p, out DateTime date)
        {
            date = default;
            int x = p.X - GridX, y = p.Y - GridY;
            if (x < 0 || y < 0 || Pitch <= 0) return false;
            if (!Month && p.X < Pad + LabelW) return false;
            int col = x / Pitch, row = y / Pitch;
            if (Month ? (col >= 7 || row >= Rows) : (col >= Cols || row >= 7)) return false;
            if (x - col * Pitch > Cell + Gap || y - row * Pitch > Cell + Gap) return false;
            var d = DateAt(col, row);
            if (d < Start || d > End) return false;
            date = d;
            return true;
        }
    }

    void EnsureLabelMetrics()
    {
        var s = OndaStrings.Current;
        if (_labelStrings == s && _labelWKey == DeviceDpi) return;
        _labelStrings = s;
        _labelWKey = DeviceDpi;
        var f = OndaTheme.FontSmall;
        _labelHCache = Gfx.Measure("Ag", f).Height;
        int w = 0;
        foreach (int i in new[] { 0, 2, 4 }) w = Math.Max(w, Gfx.Measure(s.DayNamesShort[i], f).Width);
        _labelWCache = w;
    }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged() { _labelWKey = -1; base.OnDpiScaleChanged(); }

    Geo Compute(int width)
    {
        EnsureLabelMetrics();
        var (s, e) = Range();
        bool month = _mode == OndaHeatmapMode.Month;
        var g = new Geo { Month = month, Start = s, End = e, Pad = Dpi(2), Gap = Dpi(_cellGap), TextH = _labelHCache, ViewW = width };
        g.GridStart = WeekStart(s);
        g.FooterH = _showFooter ? Math.Max(_labelHCache + Dpi(6), Dpi(22)) : 0;
        int footerGap = _showFooter ? Dpi(14) : 0;

        if (!month)
        {
            g.Cols = YearColumns(s, e);
            g.Rows = 7;
            g.LabelW = _labelWCache + Dpi(10);
            int avail = Math.Max(1, width - g.Pad * 2 - g.LabelW);
            g.Cell = _autoFit ? AutoCell(avail, g.Cols, g.Gap, Dpi(8), Dpi(18)) : Dpi(_cellSize);
            int gridW = g.Cols * g.Cell + (g.Cols - 1) * g.Gap;
            // Sığmıyorsa en yeni haftalar görünsün (sol taraf kırpılır)
            g.GridX = g.Pad + g.LabelW + (gridW > avail ? avail - gridW : 0);
            g.GridY = g.Pad + g.TextH + Dpi(8);
        }
        else
        {
            g.Cols = 7;
            g.Rows = MonthRows(s);
            g.TitleH = Dpi(28);
            int avail = Math.Max(1, width - g.Pad * 2);
            g.Cell = _autoFit ? MathX.Clamp((avail - 6 * g.Gap) / 7, Dpi(28), Dpi(56)) : Math.Max(Dpi(_cellSize), Dpi(28));
            int gridW = 7 * g.Cell + 6 * g.Gap;
            g.GridX = g.Pad;
            g.GridY = g.Pad + g.TitleH + g.TextH + Dpi(8);
            int b = Dpi(26);
            int right = Math.Min(width - g.Pad, g.GridX + gridW);
            g.Next = new Rectangle(right - b, g.Pad, b, b);
            g.Prev = new Rectangle(right - 2 * b - Dpi(2), g.Pad, b, b);
        }

        int gridH = g.Rows * g.Cell + (g.Rows - 1) * g.Gap;
        g.FooterY = g.GridY + gridH + footerGap;
        g.TotalH = g.FooterY + g.FooterH + g.Pad;
        return g;
    }

    /// <summary>Noktanın altındaki gün (test ve fare için).</summary>
    internal bool TryDateAt(Point p, out DateTime date) => Compute(Width).Hit(p, out date);

    /// <summary>Günün hücresinin sınırları (piksel).</summary>
    internal Rectangle CellBounds(DateTime d) => Rectangle.Round(Compute(Width).RectOf(d.Date));

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
    {
        EnsureLabelMetrics();
        int w = proposedSize.Width;
        if (w <= 0)
        {
            var (s, e) = Range();
            if (_mode == OndaHeatmapMode.Year)
                w = Dpi(2) * 2 + _labelWCache + Dpi(10) + YearColumns(s, e) * (Dpi(_cellSize) + Dpi(_cellGap)) - Dpi(_cellGap);
            else
            {
                int cell = _autoFit ? Dpi(40) : Math.Max(Dpi(_cellSize), Dpi(28));
                w = Dpi(2) * 2 + 7 * cell + 6 * Dpi(_cellGap);
            }
        }
        return new Size(w, Compute(w).TotalH);
    }

    // ---------------- Çizim ----------------

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var geo = Compute(Width);
        if (!_reveal.Done) Animate();

        var scale = Scale();
        var thr = EffectiveThresholds();
        var s = OndaStrings.Current;
        var small = OndaTheme.FontSmall;

        if (!geo.Month) PaintYearHeader(g, geo, s, small, c);
        else PaintMonthHeader(g, geo, s, small, c);

        var state = g.Save();
        if (!geo.Month) g.SetClip(new Rectangle(geo.Pad + geo.LabelW, 0, Math.Max(1, Width - geo.Pad * 2 - geo.LabelW), geo.FooterY), CombineMode.Intersect);
        if (!geo.Month) PaintYearMonthLabels(g, geo, s, small, c);
        PaintCells(g, geo, scale, thr, c);
        g.Restore(state);

        if (_showFooter) PaintFooter(g, geo, scale, s, small, c);

        if (ShowFocusRing)
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), new RectangleF(0, 0, Width, Height), Dpi(6f), 1.5f);
    }

    void PaintYearHeader(Graphics g, Geo geo, OndaStrings s, Font small, OndaPalette c)
    {
        foreach (int row in new[] { 0, 2, 4 })
        {
            var r = new Rectangle(geo.Pad, (int)geo.RectOf(0, row).Y - Dpi(2), geo.LabelW, geo.Cell + Dpi(4));
            Gfx.Text(g, s.DayNamesShort[row], small, r, c.TextMuted, Gfx.Left);
        }
    }

    void PaintYearMonthLabels(Graphics g, Geo geo, OndaStrings s, Font small, OndaPalette c)
    {
        int prevEnd = int.MinValue;
        int gridRight = geo.GridX + geo.Cols * geo.Pitch - geo.Gap;
        foreach (var (col, m) in MonthLabels(geo.Start, geo.End))
        {
            int x = geo.GridX + col * geo.Pitch;
            string t = s.MonthNamesShort[m - 1];
            int w = Gfx.Measure(t, small).Width;
            if (x < prevEnd + Dpi(4)) continue;
            if (x + w > gridRight) continue;   // son ayın etiketi ızgaranın sağına taşacaksa yazılmaz (yarım görünmesin)
            Gfx.Text(g, t, small, new Rectangle(x, geo.Pad, w + Dpi(6), geo.TextH + Dpi(2)), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
            prevEnd = x + w;
        }
    }

    void PaintMonthHeader(Graphics g, Geo geo, OndaStrings s, Font small, OndaPalette c)
    {
        var title = new Rectangle(geo.Pad + Dpi(2), geo.Pad, Math.Max(1, geo.Prev.Left - geo.Pad - Dpi(8)), geo.Next.Height);
        Gfx.Text(g, MonthTitle(geo.Start, s), OndaTheme.FontSemibold, title, c.Text, Gfx.Left);

        var icon = OndaTheme.IconFontSmall;
        for (int i = 1; i <= 2; i++)
        {
            var r = i == 1 ? geo.Prev : geo.Next;
            bool hot = _navHover == i;
            if (hot) Gfx.FillRound(g, ColorX.Alpha(c.Text, 20), r, Dpi(6f));
            Gfx.Text(g, i == 1 ? "" : "", icon, r, hot ? c.Text : c.TextMuted, Gfx.Center);
        }

        for (int col = 0; col < 7; col++)
        {
            var cell = geo.RectOf(col, 0);
            var r = new Rectangle((int)cell.X, geo.Pad + geo.TitleH, geo.Cell, geo.TextH + Dpi(2));
            Gfx.Text(g, s.DayNamesShort[col], small, r, c.TextMuted, Gfx.Center);
        }
    }

    void PaintCells(Graphics g, Geo geo, Color[] scale, double[] thr, OndaPalette c)
    {
        bool waving = !_reveal.Done;
        bool dimOthers = _rangeFrom != null;
        float radius = Math.Max(Dpi(2f), geo.Cell * (geo.Month ? 0.22f : 0.24f));
        int major = geo.Month ? geo.Rows : geo.Cols, minor = geo.Month ? 7 : 7;
        var numberFont = OndaTheme.FontSemiboldSmall;
        var today = Today;

        for (int a = 0; a < major; a++)
            for (int b = 0; b < minor; b++)
            {
                // Ay görünümünde a = satır (hafta), b = sütun (gün); yıl görünümünde a = sütun (hafta), b = satır (gün)
                int col = geo.Month ? b : a, row = geo.Month ? a : b;
                var d = geo.DateAt(col, row);
                if (d < geo.Start || d > geo.End) continue;

                double v = GetValue(d);
                int lvl = LevelOf(v, thr);
                var fill = scale[lvl];
                var r = geo.RectOf(col, row);
                float alpha = 1f;

                if (waving)
                {
                    float w = WaveProgress(_reveal.Value, a, major);
                    alpha = w;
                    float shrink = (1f - w) * r.Width * 0.45f / 2f;
                    r.Inflate(-shrink, -shrink);
                }

                bool inRange = _rangeFrom != null && d >= _rangeFrom && d <= _rangeTo;
                bool sel = inRange || d == _selected;
                if (dimOthers && !inRange) alpha *= 0.4f;

                float pop = _hover == d ? _pop.Value : 0f;
                if (pop > 0f) r.Inflate(geo.Cell * 0.10f * pop, geo.Cell * 0.10f * pop);

                if (alpha < 1f) fill = Color.FromArgb((int)(fill.A * MathX.Clamp(alpha, 0f, 1f)), fill);
                Gfx.FillRound(g, fill, r, radius);

                if (geo.Month)
                {
                    var tc = lvl == 0 ? c.Text : (Luma(fill) < 0.58f ? c.OnPrimary : c.Text);
                    if (alpha < 1f) tc = Color.FromArgb((int)(tc.A * MathX.Clamp(alpha, 0f, 1f)), tc);
                    Gfx.Text(g, d.Day.ToString(CultureInfo.InvariantCulture), numberFont, Rectangle.Round(r), tc, Gfx.Center);
                    if (d == today)
                    {
                        float dot = Dpi(4f);
                        var dr = new RectangleF(r.X + (r.Width - dot) / 2f, r.Bottom - dot - Dpi(4f), dot, dot);
                        using var br = new SolidBrush(ColorX.Alpha(tc, (int)(tc.A * MathX.Clamp(alpha, 0f, 1f))));
                        g.FillEllipse(br, dr);
                    }
                }

                if (sel) Gfx.DrawRound(g, ColorX.Alpha(c.Text, 235), r, radius, Dpi(1.6f));
                else if (pop > 0f) Gfx.DrawRound(g, ColorX.Alpha(c.Text, (int)(120 * pop)), r, radius, Dpi(1.2f));
            }
    }

    /// <summary>Rengin algısal parlaklığı 0..1.</summary>
    internal static float Luma(Color c) => (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;

    void PaintFooter(Graphics g, Geo geo, Color[] scale, OndaStrings s, Font small, OndaPalette c)
    {
        int sw = MathX.Clamp(geo.Cell, Dpi(10), Dpi(12)), gap = Dpi(3), tg = Dpi(6);
        int lessW = Gfx.Measure(s.HeatmapLess, small).Width, moreW = Gfx.Measure(s.HeatmapMore, small).Width;
        int legendW = lessW + tg + 5 * sw + 4 * gap + tg + moreW;
        int x = Width - geo.Pad - legendW;
        int y = geo.FooterY, h = geo.FooterH;

        var summary = new Rectangle(geo.Pad + Dpi(2), y, Math.Max(1, x - geo.Pad - Dpi(16)), h);
        Gfx.Text(g, SummaryNow(), small, summary, c.TextMuted, Gfx.Left);

        if (x < geo.Pad + Dpi(120)) return;
        Gfx.Text(g, s.HeatmapLess, small, new Rectangle(x, y, lessW + 2, h), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        x += lessW + tg;
        float rad = Math.Max(Dpi(2f), sw * 0.24f);
        for (int i = 0; i < 5; i++)
        {
            Gfx.FillRound(g, scale[i], new RectangleF(x, y + (h - sw) / 2f, sw, sw), rad);
            x += sw + gap;
        }
        x += tg - gap;
        Gfx.Text(g, s.HeatmapMore, small, new Rectangle(x, y, moreW + 2, h), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
    }
}
