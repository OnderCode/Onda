#if ONDA_PRO
using System.Globalization;

namespace Onda.Demo.Pages;

/// <summary>
/// Yönetici panosu (OndaDashboard): kutucukları başlıklarından tutup sürükleyin, sağ alt köşeden boyutlandırın,
/// ⋯ menüsünden yenileyin / tam ekran yapın / kaldırın. Seçili kutucukta Ctrl+oklar taşır, Ctrl+Shift+oklar boyutlandırır.
/// </summary>
sealed class TileDashboardPage : PageBase
{
    /// <summary>Ekran görüntüsü/test için kapatılabilir.</summary>
    internal static bool PersistLayout = true;

    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    static string Percent(string number) => OndaStrings.Format(OndaStrings.Current.PercentFormat, number);

    readonly OndaDashboard _dash = new() { Columns = 12, RowHeight = 72 };
    readonly OndaButton _reset = new() { Text = "Düzeni sıfırla", Icon = "", Kind = OndaButtonKind.Secondary, Width = 150 };
    readonly OndaButton _lock = new() { Text = "Kilitle", Icon = "", Kind = OndaButtonKind.Secondary, Width = 120 };
    readonly OndaButton _add = new() { Text = "Kutucuk ekle", Icon = "", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly string _defaultLayout;

    static string LayoutFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onda", "dashboard.txt");

    public TileDashboardPage() : base("Yönetici panosu", "Kutucukları başlıklarından tutup taşıyın, köşeden boyutlandırın. Düzen bir sonraki açılışta hatırlanır.")
    {
        Tile("sales", "Bugünkü satış", "", 0, 0, 3, 2, 2, 2, new KpiContent(184_250, "₺", 0, 12.4, false, new double[] { 12, 15, 13, 18, 17, 21, 19, 24, 23, 28 }));
        Tile("orders", "Açık siparişler", "", 3, 0, 3, 2, 2, 2, new KpiContent(128, "", 0, 4.1, false, new double[] { 90, 96, 94, 101, 110, 108, 115, 121, 119, 128 }));
        Tile("collect", "Aylık tahsilat", "", 6, 0, 3, 2, 2, 2, new KpiContent(2_481_300, "₺", 0, 8.7, false, new double[] { 1.1, 1.3, 1.2, 1.6, 1.7, 1.9, 2.0, 2.2, 2.3, 2.48 }));
        Tile("returns", "İade oranı", "", 9, 0, 3, 2, 2, 2, new KpiContent(2.1, "%", 1, -0.6, true, new double[] { 3.1, 2.9, 3.0, 2.7, 2.8, 2.5, 2.4, 2.3, 2.2, 2.1 }));
        Tile("sales-chart", "Aylık satış", "", 0, 2, 8, 4, 4, 3, new MonthlyBars());
        Tile("depot", "Depo doluluğu", "", 8, 2, 4, 4, 3, 3, new DepotBars());
        Tile("invoices", "Son faturalar", "", 0, 6, 7, 4, 4, 3, MakeInvoiceGrid());
        Tile("overdue", "Geciken tahsilatlar", "", 7, 6, 5, 4, 3, 3, new OverdueList());

        _dash.Tiles["overdue"]!.RefreshRequested += (_, _) => OndaToast.Info("Geciken tahsilat listesi güncellendi.");
        _dash.TileRefreshRequested += (_, e) =>
        {
            if (e.Tile.Content is KpiContent k) { k.Jitter(); OndaToast.Success(e.Tile.Title + " yenilendi."); }
            else if (e.Tile.Content is MonthlyBars) OndaToast.Success("Aylık satış verisi yenilendi.");
        };
        _dash.TileRemoved += (_, e) => OndaToast.Info($"“{e.Tile.Title}” kaldırıldı. “Kutucuk ekle” ile geri getirebilirsiniz.");

        _defaultLayout = _dash.SaveLayout();
        if (PersistLayout)
        {
            try { if (File.Exists(LayoutFile)) _dash.LoadLayout(File.ReadAllText(LayoutFile)); } catch (Exception) { }
            _dash.LayoutChanged += (_, _) => Save();
        }

        _reset.Click += (_, _) => { _dash.Locked = false; SyncLock(); _dash.LoadLayout(_defaultLayout); if (PersistLayout) Save(); };
        _lock.Click += (_, _) => { _dash.Locked = !_dash.Locked; SyncLock(); };
        _add.Click += (_, _) => ShowAddMenu();

        Controls.AddRange(new Control[] { _reset, _lock, _add, _dash });
        SyncLock();
    }

    void Tile(string id, string title, string icon, int col, int row, int cs, int rs, int minCs, int minRs, Control content)
        => _dash.Tiles.Add(new OndaDashboardTile(id, title, icon)
        {
            Col = col, Row = row, ColSpan = cs, RowSpan = rs, MinColSpan = minCs, MinRowSpan = minRs, Content = content,
        });

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LayoutFile)!);
            File.WriteAllText(LayoutFile, _dash.SaveLayout());
        }
        catch (Exception) { }
    }

    void SyncLock()
    {
        _lock.Text = _dash.Locked ? "Kilidi aç" : "Kilitle";
        _lock.Icon = _dash.Locked ? "" : "";
        _lock.Kind = _dash.Locked ? OndaButtonKind.Primary : OndaButtonKind.Secondary;
    }

    void ShowAddMenu()
    {
        var hidden = _dash.HiddenTiles.ToList();
        if (hidden.Count == 0) { OndaToast.Info("Kaldırılmış kutucuk yok."); return; }
        var menu = new OndaContextMenu();
        menu.AddHeader("Geri getir");
        foreach (var t in hidden)
        {
            var tile = t;
            menu.Add(tile.Title, tile.Icon, () => _dash.ShowTile(tile));
        }
        menu.ShowBelow(this, new Rectangle(_add.Left, _add.Bottom, _add.Width, 4));
    }

    static OndaGrid MakeInvoiceGrid()
    {
        var g = new OndaGrid { ShowFilterRow = false, RowHeight = 34 };
        g.Columns.Add(new OndaGridColumn("No", "Fatura no", 140));
        g.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 140) { Fill = true });
        g.Columns.Add(new OndaGridColumn("Date", "Tarih", 100, OndaColumnKind.Date) { Format = "dd.MM.yyyy" });
        g.Columns.Add(new OndaGridColumn("Amount", "Tutar", 120, OndaColumnKind.Money));
        g.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
        // Kısa fatura no: "FTR-2026-0421" (sütunda kesilmesin)
        g.DataSource = DemoData.Invoices.Take(14)
            .Select(x => new Invoice { No = "FTR-2026-" + x.No.Substring(x.No.Length - 4), Customer = x.Customer, Date = x.Date, Amount = x.Amount, Status = x.Status })
            .ToList();
        // Müşteri kolonu Fill: kalan genişliği alır. Dar kutucukta önce durum, sonra tarih gizlenir; tutar hiç kesilmez.
        g.SizeChanged += (_, _) =>
        {
            int avail = (int)(g.Width * 96f / g.DeviceDpi) - 12;
            g.Columns[4].Visible = avail >= 140 + 100 + 120 + 110 + 160;
            g.Columns[2].Visible = avail >= 140 + 100 + 120 + 160;
            g.Invalidate();
        };
        return g;
    }

    protected override void LayoutPage(Rectangle r)
    {
        RightAlign(r.Right, 26, _add, _lock, _reset);
        int top = r.Y - 8;
        _dash.SetBounds(r.X - 8, top, r.Width + 16, Math.Max(100, ClientSize.Height - top - 8));
    }

    // =====================================================================
    // Kutucuk içerikleri (hepsi saydam zeminli; kart zemini pano çizer)
    // =====================================================================

    abstract class TileContent : OndaControl
    {
        protected TileContent() { TabStop = false; }
    }

    /// <summary>Büyük sayı, değişim rozeti ve küçük eğilim çizgisi.</summary>
    sealed class KpiContent : TileContent
    {
        readonly string _prefix;
        readonly int _decimals;
        readonly bool _inverse;
        double _value, _delta;
        readonly double[] _trend;
        readonly Random _rnd = new();

        public KpiContent(double value, string prefix, int decimals, double delta, bool inverse, double[] trend)
        {
            _value = value; _prefix = prefix; _decimals = decimals; _delta = delta; _inverse = inverse; _trend = trend;
        }

        public void Jitter()
        {
            _value *= 1 + (_rnd.NextDouble() - 0.4) * 0.03;
            _delta += (_rnd.NextDouble() - 0.5) * 1.2;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            int w = Width, h = Height;
            if (w < Dpi(60) || h < Dpi(40)) return;

            bool good = _inverse ? _delta <= 0 : _delta >= 0;
            var tone = good ? c.Success : c.Danger;

            string val = _prefix == "%"
                ? Percent(_value.ToString("N" + _decimals, Tr))
                : _prefix + _value.ToString("N" + _decimals, Tr);
            bool compact = h < Dpi(86);
            var font = compact ? OndaTheme.FontSemiboldLarge : OndaTheme.FontValue;
            int vh = Gfx.Measure("0", font).Height + Dpi(4);
            Gfx.Text(g, val, font, new Rectangle(0, 0, w, vh), c.Text, Gfx.Left);

            // değişim rozeti + açıklama
            string chip = (_delta >= 0 ? "▲ " : "▼ ") + Percent(Math.Abs(_delta).ToString("0.0", Tr));
            var cs = Gfx.Measure(chip, OndaTheme.FontSemiboldSmall);
            int ch = Dpi(22), cw = cs.Width + Dpi(16);
            int cy = h - ch;
            var chipR = new Rectangle(0, Math.Max(vh, cy), cw, ch);
            Gfx.FillRound(g, ColorX.Alpha(tone, OndaTheme.Mode == OndaThemeMode.Light ? 26 : 44), chipR, ch / 2f);
            Gfx.Text(g, chip, OndaTheme.FontSemiboldSmall, chipR, tone, Gfx.Center);
            if (w > chipR.Right + Dpi(150))
                Gfx.Text(g, "geçen aya göre", OndaTheme.FontSmall, new Rectangle(chipR.Right + Dpi(8), chipR.Y, Dpi(110), ch), c.TextMuted, Gfx.Left);

            // eğilim çizgisi (sağ üst)
            int valW = Gfx.Measure(val, font).Width;
            int sw = Math.Min(Dpi(110), w - valW - Dpi(20));
            if (sw >= Dpi(48) && _trend.Length > 1)
            {
                var sr = new Rectangle(w - sw, Dpi(6), sw, Math.Max(Dpi(20), vh - Dpi(8)));
                double min = _trend.Min(), max = _trend.Max();
                if (max - min < 1e-9) max = min + 1;
                var pts = new PointF[_trend.Length];
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = new PointF(sr.X + i * (sr.Width / (float)(pts.Length - 1)), sr.Bottom - (float)((_trend[i] - min) / (max - min)) * sr.Height);
                var line = c.Primary;
                var area = new PointF[pts.Length + 2];
                Array.Copy(pts, area, pts.Length);
                area[pts.Length] = new PointF(sr.Right, sr.Bottom + Dpi(4));
                area[pts.Length + 1] = new PointF(sr.X, sr.Bottom + Dpi(4));
                using (var br = new SolidBrush(ColorX.Alpha(line, 28))) g.FillPolygon(br, area);
                using var pen = new Pen(line, Math.Max(1.6f, Dpi(2f))) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
                g.DrawLines(pen, pts);
                var last = pts[^1];
                float rr = Dpi(3.5f);
                using (var br = new SolidBrush(c.Surface)) g.FillEllipse(br, last.X - rr - 1.5f, last.Y - rr - 1.5f, 2 * rr + 3, 2 * rr + 3);
                using (var br = new SolidBrush(line)) g.FillEllipse(br, last.X - rr, last.Y - rr, 2 * rr, 2 * rr);
            }
        }
    }

    /// <summary>Aylık satış: 2025 (soluk) ve 2026 (vurgu) gruplu çubuklar; üzerine gelince değerler.</summary>
    sealed class MonthlyBars : TileContent
    {
        int _hover = -1;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = SlotAt(e.X);
            if (i != _hover) { _hover = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        Rectangle Plot => new(Dpi(34), Dpi(24), Math.Max(10, Width - Dpi(34)), Math.Max(10, Height - Dpi(24) - Dpi(22)));

        int SlotAt(int x)
        {
            var p = Plot;
            if (x < p.X || x >= p.Right) return -1;
            return Math.Min(11, (x - p.X) * 12 / p.Width);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            var p = Plot;
            if (p.Width < Dpi(120) || p.Height < Dpi(50)) return;
            double max = 4.0;

            // lejant
            int lx = Width;
            lx = Legend(g, "2026", c.Primary, lx);
            Legend(g, "2025", ColorX.Blend(c.TextMuted, c.Surface, 0.45f), lx - Dpi(10));

            // yatay çizgiler + değer etiketleri
            for (int i = 0; i <= 4; i++)
            {
                int y = p.Bottom - (int)(p.Height * i / 4.0);
                using (var br = new SolidBrush(ColorX.Alpha(c.Border, i == 0 ? 255 : 150))) g.FillRectangle(br, p.X, y, p.Width, 1);
                Gfx.Text(g, i == 0 ? "0" : i + " M", OndaTheme.FontSmall, new Rectangle(0, y - Dpi(9), Dpi(30), Dpi(18)), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
            }

            int slot = p.Width / 12;
            int bw = Math.Max(Dpi(5), (int)(slot * 0.30));
            int gap = Dpi(3);
            for (int i = 0; i < 12; i++)
            {
                int sx = p.X + i * slot + (slot - (2 * bw + gap)) / 2;
                bool hot = i == _hover;
                Bar(g, sx, p, DemoData.Sales2025[i] / 1e6 / max, bw, hot ? ColorX.Blend(c.TextMuted, c.Surface, 0.15f) : ColorX.Blend(c.TextMuted, c.Surface, 0.45f));
                Bar(g, sx + bw + gap, p, DemoData.Sales2026[i] / 1e6 / max, bw, hot ? ColorX.Shade(c.Primary, 0.12f) : c.Primary);
                Gfx.Text(g, DemoData.Months[i], OndaTheme.FontSmall, new Rectangle(p.X + i * slot, p.Bottom + Dpi(4), slot, Dpi(16)), hot ? c.Text : c.TextMuted, Gfx.Center);
            }

            if (_hover >= 0) Tip(g, p, slot);
        }

        int Legend(Graphics g, string text, Color col, int right)
        {
            int tw = Gfx.Measure(text, OndaTheme.FontSmall).Width + Dpi(2);
            Gfx.Text(g, text, OndaTheme.FontSmall, new Rectangle(right - tw, 0, tw, Dpi(18)), C.TextMuted, Gfx.Left);
            int d = Dpi(8);
            Gfx.FillRound(g, col, new Rectangle(right - tw - d - Dpi(5), Dpi(5), d, d), d / 2f);
            return right - tw - d - Dpi(5);
        }

        void Bar(Graphics g, int x, Rectangle p, double frac, int w, Color col)
        {
            int h = Math.Max(Dpi(2), (int)(p.Height * Math.Min(1.0, frac)));
            var r = new RectangleF(x, p.Bottom - h, w, h);
            float rad = Math.Min(Dpi(4f), w / 2f);
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
            path.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            using var br = new SolidBrush(col);
            g.FillPath(br, path);
        }

        void Tip(Graphics g, Rectangle p, int slot)
        {
            var c = C;
            string l1 = DemoData.Months[_hover] + " 2026: ₺" + (DemoData.Sales2026[_hover] / 1e6).ToString("0.00", Tr) + " M";
            string l2 = "2025: ₺" + (DemoData.Sales2025[_hover] / 1e6).ToString("0.00", Tr) + " M";
            int w = Math.Max(Gfx.Measure(l1, OndaTheme.FontSemiboldSmall).Width, Gfx.Measure(l2, OndaTheme.FontSmall).Width) + Dpi(20);
            int h = Dpi(46);
            int x = Math.Clamp(p.X + _hover * slot + slot / 2 - w / 2, 0, Math.Max(0, Width - w));
            int y = Math.Max(Dpi(20), p.Bottom - (int)(p.Height * DemoData.Sales2026[_hover] / 1e6 / 4.0) - h - Dpi(8));
            var r = new Rectangle(x, y, w, h);
            Gfx.FillRound(g, ColorX.Alpha(Color.Black, 28), new Rectangle(r.X, r.Y + Dpi(2), r.Width, r.Height), Dpi(8f));
            Gfx.FillRound(g, c.SurfaceAlt, r, Dpi(8f));
            Gfx.DrawRound(g, c.Border, r, Dpi(8f));
            Gfx.Text(g, l1, OndaTheme.FontSemiboldSmall, new Rectangle(r.X + Dpi(10), r.Y + Dpi(5), r.Width - Dpi(14), Dpi(18)), c.Text, Gfx.Left);
            Gfx.Text(g, l2, OndaTheme.FontSmall, new Rectangle(r.X + Dpi(10), r.Y + Dpi(23), r.Width - Dpi(14), Dpi(18)), c.TextMuted, Gfx.Left);
        }
    }

    /// <summary>Depo doluluğu: yüzdeye göre renkli ilerleme çubukları.</summary>
    sealed class DepotBars : TileContent
    {
        static readonly (string Name, int Used, int Cap)[] Depots =
        {
            ("Gebze merkez depo", 1640, 2000),
            ("İzmir bölge depo", 890, 1500),
            ("Ankara bölge depo", 1210, 1400),
            ("Bursa transfer noktası", 310, 800),
            ("Antalya soğuk hava", 560, 600),
        };

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            // Her satır en az 56 px (başlık + çubuk + alt yazı + 12 px boşluk); fazla yükseklik satırlara eşit dağıtılır
            int minRow = Dpi(56);
            int n = Math.Min(Depots.Length, Math.Max(1, Height / minRow));
            int rowH = Math.Min(Dpi(68), Math.Max(minRow, Height / n));
            for (int i = 0; i < n; i++)
            {
                var (name, used, cap) = Depots[i];
                double pct = used * 100.0 / cap;
                var col = pct >= 90 ? c.Danger : pct >= 70 ? c.Warning : c.Success;
                int y = i * rowH;
                Gfx.Text(g, name, OndaTheme.FontSemiboldSmall, new Rectangle(0, y, Width - Dpi(52), Dpi(20)), c.Text, Gfx.Left);
                Gfx.Text(g, Percent(pct.ToString("0", Tr)), OndaTheme.FontSemiboldSmall, new Rectangle(Width - Dpi(50), y, Dpi(50), Dpi(20)), col, Gfx.Left & ~TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
                int bh = Dpi(8);
                var track = new Rectangle(0, y + Dpi(26), Width, bh);
                Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 36), track, bh / 2f);
                int fw = Math.Max(bh, (int)(track.Width * pct / 100.0));
                Gfx.FillRound(g, col, new Rectangle(track.X, track.Y, fw, bh), bh / 2f);
                Gfx.Text(g, $"{used.ToString("N0", Tr)} / {cap.ToString("N0", Tr)} palet", OndaTheme.FontSmall, new Rectangle(0, y + Dpi(36), Width, Dpi(16)), c.TextMuted, Gfx.Left);
            }
        }
    }

    /// <summary>Geciken tahsilatlar: müşteri, gecikme gün sayısı ve tutar.</summary>
    sealed class OverdueList : TileContent
    {
        static readonly (string Customer, string Invoice, int Days, decimal Amount)[] Rows =
        {
            ("Anadolu Gıda San. A.Ş.", "F-2026-0412", 18, 148_250m),
            ("Egemen Yapı Market", "F-2026-0377", 34, 96_400m),
            ("Karadeniz Tekstil", "F-2026-0431", 9, 212_800m),
            ("Marmara Lojistik Ltd.", "F-2026-0319", 47, 54_900m),
            ("Toros Otomotiv", "F-2026-0398", 22, 132_150m),
            ("Bora Kimya", "F-2026-0440", 12, 38_700m),
        };

        int _hover = -1;
        const int RowH = 52;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = e.Y / Dpi(RowH);
            if (i >= Rows.Length) i = -1;
            if (i != _hover) { _hover = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            int rh = Dpi(RowH);
            int n = Math.Min(Rows.Length, Math.Max(1, Height / rh));
            for (int i = 0; i < n; i++)
            {
                var (cust, inv, days, amt) = Rows[i];
                int y = i * rh;
                if (i == _hover) Gfx.FillRound(g, c.SurfaceAlt, new Rectangle(-Dpi(6), y, Width + Dpi(12), rh - Dpi(2)), Dpi(8f));
                var tone = days >= 30 ? c.Danger : days >= 15 ? c.Warning : c.Info;
                int dot = Dpi(34);
                var av = new Rectangle(0, y + (rh - dot) / 2, dot, dot);
                Gfx.FillRound(g, ColorX.Alpha(tone, OndaTheme.Mode == OndaThemeMode.Light ? 26 : 44), av, dot / 2f);
                Gfx.Text(g, days.ToString(), OndaTheme.FontSemibold, av, tone, Gfx.Center);
                int tx = av.Right + Dpi(10), aw = Dpi(92);
                Gfx.Text(g, cust, OndaTheme.FontSemiboldSmall, new Rectangle(tx, y + Dpi(8), Width - tx - aw - Dpi(6), Dpi(18)), c.Text, Gfx.Left);
                Gfx.Text(g, inv + " · " + days + " gün gecikti", OndaTheme.FontSmall, new Rectangle(tx, y + Dpi(26), Width - tx - aw - Dpi(6), Dpi(16)), c.TextMuted, Gfx.Left);
                Gfx.Text(g, "₺" + amt.ToString("N0", Tr), OndaTheme.FontSemiboldSmall, new Rectangle(Width - aw, y, aw, rh - Dpi(2)), c.Text, Gfx.Left & ~TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
                if (i < n - 1)
                    using (var br = new SolidBrush(ColorX.Alpha(c.Border, 170))) g.FillRectangle(br, tx, y + rh - 1, Width - tx, 1);
            }
        }
    }
}
#endif
