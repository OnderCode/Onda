namespace Onda.Demo.Pages;

/// <summary>Ana-detay vitrini: fatura satırının okuna tıklayınca kalemleri iç grid olarak açılır.</summary>
sealed class InvoicesPage : PageBase
{
    /// <summary>Fatura kalemi.</summary>
    sealed class InvoiceLine
    {
        public string Product { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total => Quantity * UnitPrice;
    }

    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Fatura, müşteri ara…" };
    readonly OndaButton _expand = new() { Icon = "", Text = "", Kind = OndaButtonKind.Secondary, Width = 40 };
    readonly OndaButton _collapse = new() { Icon = "", Text = "", Kind = OndaButtonKind.Secondary, Width = 40 };
    readonly OndaLabel _hint = new()
    {
        Style = OndaLabelStyle.Caption,
        Text = "Oka tıklayın ya da satır seçiliyken + / Ctrl+→ ile kalemleri açın  •  - / Ctrl+← kapatır  •  Filtre ve sıralama açık detayları korur",
    };
    readonly OndaGrid _grid = new();
    readonly List<Invoice> _invoices = new();
    readonly Dictionary<Invoice, List<InvoiceLine>> _lines = new();

    public InvoicesPage() : base("Faturalar", "")
    {
        BuildData();

        _grid.Columns.Add(new OndaGridColumn("No", "Fatura no", 150));
        _grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 280));
        _grid.Columns.Add(new OndaGridColumn("Date", "Tarih", 140, OndaColumnKind.Date));
        _grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 120, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });

        _grid.DetailSource = o => _lines[(Invoice)o];
        _grid.DetailGridSetup = d =>
        {
            d.Columns.Add(new OndaGridColumn("Product", "Ürün", 300));
            d.Columns.Add(new OndaGridColumn("Quantity", "Miktar", 90, OndaColumnKind.Number));
            d.Columns.Add(new OndaGridColumn("UnitPrice", "Birim fiyat", 130, OndaColumnKind.Money));
            d.Columns.Add(new OndaGridColumn("Total", "Tutar", 140, OndaColumnKind.Money) { ShowTotal = true });
        };
        _grid.DataSource = _invoices;
        _grid.ViewChanged += (_, _) => UpdateState();

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _expand.Click += (_, _) => { foreach (var it in _grid.VisibleRows.Take(5)) _grid.ExpandRow(it); };
        _collapse.Click += (_, _) => _grid.CollapseAllDetails();

        Controls.AddRange(new Control[] { _search, _expand, _collapse, _hint, _grid });
        UpdateState();
    }

    // Deterministik, uydurma faturalar: her birinde 2-7 kalem; fatura tutarı kalemlerin toplamı.
    void BuildData()
    {
        var rnd = new Random(7);
        var products = DemoData.Products;
        var customers = DemoData.Customers;
        for (int i = 0; i < 36; i++)
        {
            var date = DateTime.Today.AddDays(-rnd.Next(0, 40));
            var lines = new List<InvoiceLine>();
            foreach (var idx in Enumerable.Range(0, products.Count).OrderBy(_ => rnd.Next()).Take(rnd.Next(2, 8)))
                lines.Add(new InvoiceLine { Product = products[idx].Name, Quantity = rnd.Next(1, 25), UnitPrice = products[idx].Price });
            var inv = new Invoice
            {
                No = $"FTR2026{104200 + i * 7}",
                Customer = customers[rnd.Next(customers.Count)].Name,
                Date = date,
                Amount = lines.Sum(l => l.Total),
                Status = date < DateTime.Today.AddDays(-25) ? (rnd.Next(4) == 0 ? "Gecikti" : "Ödendi") : (rnd.Next(3) == 0 ? "Ödendi" : "Bekliyor"),
            };
            _lines[inv] = lines;
            _invoices.Add(inv);
        }
        _invoices.Sort((a, b) => b.Date.CompareTo(a.Date));
    }

    void UpdateState() =>
        Subtitle = $"{_grid.RowCount:N0} fatura  •  Ana-detay: faturanın kalemleri satırın altında iç tablo olarak açılır";

    /// <summary>Site görüntüsü: ikinci faturanın kalemlerini aç.</summary>
    internal void DemoExpand()
    {
        var rows = _grid.VisibleRows.Cast<object>().ToList();
        if (rows.Count > 1) { _grid.ExpandRow(rows[1]); _grid.SelectedIndex = 1; }
        _grid.Focus();
    }

    public override void OnShown()
    {
        base.OnShown();
        _grid.Focus();
        if (_grid.SelectedIndex < 0) _grid.SelectedIndex = 0;
    }

    protected override void LayoutPage(Rectangle r)
    {
        RightAlign(r.Right, r.Y - 1, _expand, _collapse);
        int searchW = Math.Clamp(_expand.Left - r.X - 14, 180, 360);
        _search.SetBounds(r.X, r.Y, searchW, 0);
        _hint.Location = new Point(r.X, r.Y + 44);
        int y = r.Y + 70;
        _grid.SetBounds(r.X, y, r.Width, r.Bottom - y);
    }
}
