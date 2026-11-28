#if ONDA_PRO
namespace Onda.Demo.Pages;

/// <summary>Satış satırı (demo için uydurma).</summary>
sealed class SalesLine
{
    public DateTime Date { get; set; }
    public string Region { get; set; } = "";
    public string City { get; set; } = "";
    public string Category { get; set; } = "";
    public string Product { get; set; } = "";
    public string Rep { get; set; } = "";
    public int Qty { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Pivot (çapraz tablo) vitrini: "Satış analizi". Alan paneli, ısı haritası, aç/kapa düğümleri ve hücreye çift tıkla kaynak satırlar.</summary>
sealed class PivotPage : PageBase
{
    static readonly (string Region, string[] Cities)[] Geo =
    {
        ("Marmara", new[] { "İstanbul", "Bursa", "Kocaeli", "Tekirdağ", "Sakarya" }),
        ("İç Anadolu", new[] { "Ankara", "Konya", "Kayseri", "Eskişehir" }),
        ("Ege", new[] { "İzmir", "Denizli", "Manisa" }),
        ("Akdeniz", new[] { "Antalya", "Adana", "Mersin" }),
        ("Karadeniz", new[] { "Samsun", "Trabzon" }),
        ("Güneydoğu", new[] { "Gaziantep" }),
    };

    static readonly (string Category, (string Name, decimal Price)[] Items)[] Catalog =
    {
        ("Yapı malzemesi", new[] { ("Çimento 50 kg", 185m), ("Tuğla (palet)", 4200m), ("Alçı 25 kg", 96m) }),
        ("Elektrik", new[] { ("Kablo 3x2,5 (100 m)", 1850m), ("Priz seti", 64m), ("LED panel 60x60", 410m) }),
        ("Hırdavat", new[] { ("Vida seti", 120m), ("Zincir 10 m", 340m), ("Kilit takımı", 275m) }),
        ("Boya", new[] { ("İç cephe 15 L", 1450m), ("Dış cephe 15 L", 1980m), ("Astar 10 L", 760m) }),
        ("El aletleri", new[] { ("Matkap 750 W", 2150m), ("Çekiç", 145m), ("Metre 5 m", 52m) }),
    };

    static readonly List<SalesLine> Sales = MakeSales();

    readonly OndaSegmented _views = new() { Items = new[] { "Bölge × Çeyrek", "Kategori × Ay", "Temsilci performansı" }, Width = 480 };
    readonly OndaButton _panelBtn = new() { Text = "Alan paneli", Icon = "", Kind = OndaButtonKind.Outline, Width = 150 };
    readonly OndaButton _expand = new() { Text = "Tümünü aç", Kind = OndaButtonKind.Ghost, Width = 120 };
    readonly OndaButton _collapse = new() { Text = "Tümünü kapat", Kind = OndaButtonKind.Ghost, Width = 130 };
    readonly OndaSwitch _heat = new() { Text = "Isı haritası", Checked = true, Width = 150 };
    readonly OndaLabel _info = new() { Style = OndaLabelStyle.Muted };
    readonly OndaPivotGrid _pivot = new() { HeatMap = true };

    readonly OndaPivotField _region, _city, _category, _product, _rep, _year, _quarter, _month, _qty, _amount, _band;

    public PivotPage() : base("Satış analizi", "Excel PivotTable gibi: alanları sağdaki panelden sürükleyin, başlıktaki ▸ ile düğümleri açın, hücreye çift tıklayarak kaynak satırları görün.")
    {
        OndaPivotField F(string name, string caption, Func<SalesLine, object?> sel) => new OndaPivotField<SalesLine>(name, caption, sel);
        _region = F("Region", "Bölge", s => s.Region);
        _city = F("City", "Şehir", s => s.City);
        _category = F("Category", "Kategori", s => s.Category);
        _product = F("Product", "Ürün", s => s.Product);
        _rep = F("Rep", "Temsilci", s => s.Rep);
        _year = F("Year", "Tarih (Yıl)", s => s.Date); _year.Group = OndaPivotGroup.Year;
        _quarter = F("Quarter", "Tarih (Çeyrek)", s => s.Date); _quarter.Group = OndaPivotGroup.Quarter;
        _month = F("Month", "Tarih (Ay)", s => s.Date); _month.Group = OndaPivotGroup.Month;
        _band = F("Band", "Tutar aralığı", s => s.Amount); _band.Group = OndaPivotGroup.Range; _band.RangeSize = 10000;
        _qty = F("Qty", "Adet", s => s.Qty);
        _amount = F("Amount", "Tutar", s => s.Amount); _amount.Unit = OndaPivotUnit.Money;

        _pivot.SetSource(Sales, new[] { _region, _city, _category, _product, _rep, _year, _quarter, _month, _band, _qty, _amount });
        _pivot.AccessibleName = "Satış analizi";
        _pivot.CellActivated += (_, e) => ShowRows(e);

        _views.SelectedIndexChanged += (_, _) => Apply(_views.SelectedIndex);
        _panelBtn.Click += (_, _) => _pivot.ShowFieldPanel = !_pivot.ShowFieldPanel;
        _expand.Click += (_, _) => _pivot.ExpandAll();
        _collapse.Click += (_, _) => _pivot.CollapseAll();
        _heat.CheckedChanged += (_, _) => _pivot.HeatMap = _heat.Checked;
        _pivot.DefinitionChanged += (_, _) => UpdateInfo();

        Controls.AddRange(new Control[] { _views, _panelBtn, _expand, _collapse, _heat, _info, _pivot });
        Apply(0);
    }

    void Apply(int view)
    {
        var d = _pivot.Definition;
        d.Rows.Clear(); d.Columns.Clear(); d.Values.Clear(); d.Filters.Clear(); d.Collapsed.Clear();
        foreach (var f in new[] { _region, _city, _category, _product, _rep, _year, _quarter, _month, _band })
        { f.SortBy = OndaPivotSortBy.Key; f.SortDescending = false; }
        switch (view)
        {
            case 0:
                d.Rows.Add(_region); d.Rows.Add(_city);
                d.Columns.Add(_quarter);
                d.Values.Add(new OndaPivotValue(_amount));
                d.Values.Add(new OndaPivotValue(_qty));
                break;
            case 1:
                d.Rows.Add(_category); d.Rows.Add(_product);
                d.Columns.Add(_month);
                d.Values.Add(new OndaPivotValue(_amount));
                break;
            default:
                _rep.SortBy = OndaPivotSortBy.Value; _rep.SortDescending = true;
                d.Rows.Add(_rep);
                d.Columns.Add(_category);
                d.Values.Add(new OndaPivotValue(_amount));
                d.Values.Add(new OndaPivotValue(_amount, OndaPivotAggregate.Average) { Caption = "Ortalama satış" });
                break;
        }
        _pivot.Recompute();
        UpdateInfo();
    }

    void UpdateInfo()
    {
        var r = _pivot.Result;
        _info.Text = r == null ? "" : $"{r.IncludedCount:N0} / {r.SourceCount:N0} satış satırı";
    }

    void ShowRows(OndaPivotCellEventArgs e)
    {
        var rows = e.SourceRows.Cast<SalesLine>().OrderByDescending(x => x.Date).ToList();
        var title = new List<string>();
        if (!e.Column.IsGrand) title.Add(e.Column.Text);
        if (!e.Row.IsGrand) title.Add(e.Row.Text);
        string head = title.Count == 0 ? "Tüm satışlar" : string.Join(" · ", title);

        var form = new OndaForm
        {
            Text = head,
            TitleIcon = "",
            ShowMinimizeButton = false,
            ShowMaximizeButton = false,
            CloseOnEscape = true,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(1060, 640),
        };
        var panel = new OndaPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 20) };
        var grid = new OndaGrid { Dock = DockStyle.Fill, ShowFilterRow = false, RowHeight = 34, AccessibleName = "Kaynak satırlar" };
        grid.Columns.Add(new OndaGridColumn("Date", "Tarih", 100, OndaColumnKind.Date) { Format = "dd.MM.yyyy" });
        grid.Columns.Add(new OndaGridColumn("Region", "Bölge", 110));
        grid.Columns.Add(new OndaGridColumn("City", "Şehir", 100));
        grid.Columns.Add(new OndaGridColumn("Category", "Kategori", 130));
        grid.Columns.Add(new OndaGridColumn("Product", "Ürün", 170));
        grid.Columns.Add(new OndaGridColumn("Rep", "Temsilci", 120));
        grid.Columns.Add(new OndaGridColumn("Qty", "Adet", 70, OndaColumnKind.Number) { ShowTotal = true });
        grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 130, OndaColumnKind.Money) { ShowTotal = true });
        grid.DataSource = rows;
        var info = new OndaLabel { Style = OndaLabelStyle.Muted, Dock = DockStyle.Top, Height = 34, Text = $"{e.Text}  •  {rows.Count:N0} satış satırı" };
        panel.Controls.Add(grid);
        panel.Controls.Add(info);
        form.Controls.Add(panel);
        form.Show(FindForm());
    }

    static List<SalesLine> MakeSales()
    {
        var r = new Random(2026);
        var list = new List<SalesLine>(4200);
        var start = new DateTime(2025, 1, 1);
        int days = (new DateTime(2026, 11, 28) - start).Days;
        for (int i = 0; i < 4200; i++)
        {
            var (region, cities) = Geo[WeightedRegion(r)];
            var (cat, items) = Catalog[r.Next(Catalog.Length)];
            var (name, price) = items[r.Next(items.Length)];
            int qty = r.Next(1, 36);
            var date = start.AddDays(r.Next(days + 1));
            // mevsim: yaz aylarında inşaat ve boya satışı artar
            if ((cat == "Boya" || cat == "Yapı malzemesi") && r.NextDouble() < 0.5 && date.Month is >= 4 and <= 9) qty += r.Next(3, 14);
            var rep = DemoData.Reps.FirstOrDefault(x => x.Region == region) ?? DemoData.Reps[r.Next(DemoData.Reps.Count)];
            list.Add(new SalesLine
            {
                Date = date, Region = region, City = cities[r.Next(cities.Length)], Category = cat, Product = name, Rep = rep.Name,
                Qty = qty, Amount = Math.Round(price * qty * (decimal)(0.92 + r.NextDouble() * 0.16), 2),
            });
        }
        return list;
    }

    static int WeightedRegion(Random r)
    {
        // Marmara en büyük pay
        double x = r.NextDouble();
        return x < 0.34 ? 0 : x < 0.52 ? 1 : x < 0.68 ? 2 : x < 0.82 ? 3 : x < 0.92 ? 4 : 5;
    }

    protected override void LayoutPage(Rectangle r)
    {
        _views.Location = new Point(r.X, r.Y);
        int x = r.X + _views.Width + 20;
        _expand.Location = new Point(x, r.Y + 2); x += _expand.Width + 4;
        _collapse.Location = new Point(x, r.Y + 2); x += _collapse.Width + 12;
        _heat.Location = new Point(x, r.Y + 6);
        _panelBtn.Location = new Point(r.Right - _panelBtn.Width, r.Y);
        // Satır sayısı yalnız ısı haritası anahtarıyla alan paneli düğmesi arasına sığıyorsa görünür
        int infoLeft = r.Right - _panelBtn.Width - 16 - 230;
        _info.Location = new Point(infoLeft, r.Y + 9);
        _info.Width = 230;
        _info.TextAlign = ContentAlignment.MiddleRight;
        _info.Visible = infoLeft >= _heat.Right + 16;
        _pivot.SetBounds(r.X, r.Y + 52, r.Width, Math.Max(240, r.Height - 52));
    }
}
#endif
