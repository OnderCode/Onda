namespace Onda.Demo.Pages;

/// <summary>Bant başlıkları ve birleşik hücreler: bölge/il kırılımında çeyrek satışları (uydurma veri).</summary>
sealed class BandsPage : PageBase
{
    sealed class Sale
    {
        public string Region { get; set; } = "";
        public string City { get; set; } = "";
        public string Category { get; set; } = "";
        public int Q1Count { get; set; }
        public decimal Q1Amount { get; set; }
        public int Q2Count { get; set; }
        public decimal Q2Amount { get; set; }
        public decimal Change => Q1Amount == 0 ? 0 : (Q2Amount - Q1Amount) / Q1Amount;
    }

    readonly OndaCheckBox _bands = new() { Text = "Bant başlıkları", Checked = true };
    readonly OndaCheckBox _merge = new() { Text = "Birleşik hücreler", Checked = true };
    readonly OndaCheckBox _frozen = new() { Text = "İlk iki kolonu sabitle", Checked = true };
    readonly OndaGrid _grid = new();

    public BandsPage() : base("Bant ve birleşik hücre", "Çeyrek başlıkları kolonları toplar; aynı bölge ve il tek hücrede görünür. Seçim ve sıralama satır satır çalışmaya devam eder.")
    {
        _grid.Columns.Add(new OndaGridColumn("Region", "Bölge", 130));
        _grid.Columns.Add(new OndaGridColumn("City", "İl", 130));
        _grid.Columns.Add(new OndaGridColumn("Category", "Kategori", 170) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Q1Count", "Adet", 90, OndaColumnKind.Number) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Q1Amount", "Tutar", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Q2Count", "Adet", 90, OndaColumnKind.Number) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Q2Amount", "Tutar", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Change", "Değişim", 110, OndaColumnKind.Number) { Format = "P1" });
        _grid.DataSource = Make();

        foreach (var box in new[] { _bands, _merge, _frozen }) box.CheckedChanged += (_, _) => Apply();
        Controls.AddRange(new Control[] { _bands, _merge, _frozen, _grid });
        Apply();
    }

    void Apply()
    {
        foreach (var c in _grid.Columns)
        {
            c.Band = !_bands.Checked ? "" : c.Field.StartsWith("Q1", StringComparison.Ordinal) ? "1. çeyrek" : c.Field.StartsWith("Q2", StringComparison.Ordinal) ? "2. çeyrek" : "";
            c.MergeCells = _merge.Checked && (c.Field is "Region" or "City");
        }
        _grid.FrozenColumnCount = _frozen.Checked ? 2 : 0;
        _grid.PerformLayout();
        _grid.Invalidate();
    }

    static List<Sale> Make()
    {
        var rnd = new Random(11);
        var map = new (string Region, string[] Cities)[]
        {
            ("Marmara", new[] { "İstanbul", "Bursa", "Sakarya" }),
            ("Ege", new[] { "İzmir", "Muğla" }),
            ("İç Anadolu", new[] { "Ankara", "Eskişehir", "Konya" }),
            ("Karadeniz", new[] { "Trabzon", "Rize" }),
        };
        var categories = new[] { "Kırtasiye", "Ofis mobilyası", "Baskı malzemesi", "Elektronik" };
        var list = new List<Sale>();
        foreach (var (region, cities) in map)
            foreach (var city in cities)
                foreach (var cat in categories.Take(rnd.Next(2, 5)))
                {
                    int a = rnd.Next(20, 400), b = Math.Max(5, (int)(a * (0.7 + rnd.NextDouble() * 0.8)));
                    decimal price = rnd.Next(40, 900);
                    list.Add(new Sale { Region = region, City = city, Category = cat, Q1Count = a, Q1Amount = a * price, Q2Count = b, Q2Amount = b * price });
                }
        return list;
    }

    protected override void LayoutPage(Rectangle r)
    {
        int x = r.X;
        foreach (var box in new[] { _bands, _merge, _frozen }) { box.Location = new Point(x, r.Y + 4); x += box.Width + 20; }
        _grid.SetBounds(r.X, r.Y + 46, r.Width, Math.Max(200, r.Height - 46));
    }
}
