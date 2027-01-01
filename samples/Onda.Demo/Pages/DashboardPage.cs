#if ONDA_PRO
namespace Onda.Demo.Pages;

sealed class DashboardPage : PageBase
{
    readonly OndaStatCard _sales = new()
    {
        Title = "Bugünkü satış", Icon = "", Prefix = "₺", Value = 184_250, Delta = 12.4,
        Sparkline = new double[] { 12, 15, 13, 18, 17, 21, 19, 24, 23, 28 },
    };
    readonly OndaStatCard _orders = new()
    {
        Title = "Açık siparişler", Icon = "", Value = 128, Delta = 4.1, IconColor = Color.FromArgb(139, 92, 246),
        Sparkline = new double[] { 90, 96, 94, 101, 110, 108, 115, 121, 119, 128 },
    };
    readonly OndaStatCard _collect = new()
    {
        Title = "Bu ayki tahsilat", Icon = "", Prefix = "₺", Value = 2_481_300, Delta = 8.7, IconColor = Color.FromArgb(20, 184, 166),
        Sparkline = new double[] { 1.1, 1.3, 1.2, 1.6, 1.7, 1.9, 2.0, 2.2, 2.3, 2.48 },
    };
    readonly OndaStatCard _returns = new()
    {
        Title = "İade oranı", Icon = "", Prefix = Program.English ? "" : "%", Suffix = Program.English ? "%" : "", Value = 2.1m, Decimals = 1, Delta = -0.6, InverseDelta = true, IconColor = Color.FromArgb(245, 158, 11),
        Sparkline = new double[] { 3.1, 2.9, 3.0, 2.7, 2.8, 2.5, 2.4, 2.3, 2.2, 2.1 },
    };

    readonly OndaChart _trend = new() { Title = "Aylık satış", Subtitle = "2025 ile 2026 karşılaştırması (₺)", ChartType = OndaChartType.Area };
    readonly OndaChart _cats = new() { Title = "Kategori bazında", Subtitle = "Bu ay, bin ₺", ChartType = OndaChartType.Bar };
    readonly OndaPieChart _channels = new() { Title = "Satış kanalları", Donut = true, ValuePrefix = "₺" };
    readonly OndaPieChart _share = new() { Title = "Kategori payı", Donut = false, LegendPosition = OndaLegendPosition.Right };
    readonly OndaLabel _gridTitle = new() { Text = "Son faturalar", Style = OndaLabelStyle.Title };
    readonly OndaButton _allInvoices = new() { Text = "Tümünü gör", Kind = OndaButtonKind.Ghost, Icon = "", ButtonSize = OndaButtonSize.Small, Width = 120 };
    readonly OndaGrid _grid = new() { ShowFilterRow = false, RowHeight = 36 };

    public DashboardPage() : base("Gösterge paneli", $"Hoş geldiniz! Bugün {DateTime.Today:dd MMMM yyyy, dddd}.")
    {
        _trend.Labels = DemoData.Months;
        _trend.Series.Add(new OndaSeries("2025", DemoData.Sales2025, Color.FromArgb(148, 163, 184)));
        _trend.Series.Add(new OndaSeries("2026", DemoData.Sales2026));

        _cats.Labels = new[] { "Gıda", "Tekstil", "Yapı", "Elektronik", "Otomotiv", "Kimya" };
        _cats.Series.Add(new OndaSeries("Bu ay", new double[] { 820, 640, 710, 930, 560, 380 }));
        _cats.Series.Add(new OndaSeries("Hedef", new double[] { 750, 700, 650, 850, 600, 450 }, Color.FromArgb(20, 184, 166)));
        _cats.ValueFormat = v => v.ToString("N0");

        _channels.SetData(new[] { ("Mağaza", 1_240_000.0), ("Web", 860_000.0), ("Bayi", 540_000.0), ("Telefon", 210_000.0), ("Kurumsal", 120_000.0), ("Pazar yeri", 60_000.0), ("Diğer", 24_000.0) });
        _share.SetData(new[] { ("Gıda", 820.0), ("Tekstil", 640.0), ("Yapı", 710.0), ("Elektronik", 930.0), ("Otomotiv", 560.0) });

        _grid.Columns.Add(new OndaGridColumn("No", "Fatura no", 170));
        _grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 340));
        _grid.Columns.Add(new OndaGridColumn("Date", "Tarih", 150, OndaColumnKind.Date) { Format = "dd.MM.yyyy HH:mm" });
        _grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 160, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 130, OndaColumnKind.Badge) { BadgeColor = StatusColor });
        _grid.DataSource = DemoData.Invoices;
        _allInvoices.Click += (_, _) => OndaToast.Info("Bu demo sayfası henüz yok; ama Grid'in tamamını Müşteriler'de görebilirsiniz.");

        Controls.AddRange(new Control[] { _sales, _orders, _collect, _returns, _trend, _cats, _channels, _share, _gridTitle, _allInvoices, _grid });
    }

    static Color StatusColor(object? v) => DemoData.StatusColor(v);

    protected override void LayoutPage(Rectangle r)
    {
        int cw = (r.Width - Gap * 3) / 4;
        var cards = new[] { _sales, _orders, _collect, _returns };
        for (int i = 0; i < 4; i++) cards[i].SetBounds(r.X + i * (cw + Gap), r.Y, cw, 150);

        int y = r.Y + 150 + Gap;
        int chartH = Math.Max(240, Math.Min(320, (r.Bottom - y) / 2));
        int leftW = (int)((r.Width - Gap) * 0.6);
        _trend.SetBounds(r.X, y, leftW, chartH);
        _cats.SetBounds(r.X + leftW + Gap, y, r.Width - leftW - Gap, chartH);

        y += chartH + Gap;
        int pieH = 260;
        int halfW = (r.Width - Gap) / 2;
        _channels.SetBounds(r.X, y, halfW, pieH);
        _share.SetBounds(r.X + halfW + Gap, y, r.Width - halfW - Gap, pieH);
        y += pieH + Gap;
        _gridTitle.Location = new Point(r.X - 2, y + 4);
        _allInvoices.Location = new Point(r.Right - _allInvoices.Width, y);
        y += 40;
        _grid.SetBounds(r.X, y, r.Width, Math.Max(150, r.Bottom - y));
    }
}
#endif
