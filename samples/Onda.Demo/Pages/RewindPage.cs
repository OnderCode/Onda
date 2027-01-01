namespace Onda.Demo.Pages;

/// <summary>Tablo geçmişi: fiyat ve stok listesini son üç haftanın herhangi bir anına sarma (uydurma veri).</summary>
sealed class RewindPage : PageBase
{
    sealed class Item
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Group { get; set; } = "";
        public string Status { get; set; } = "";
        public int Stock { get; set; }
        public decimal Price { get; set; }
        public decimal Total => Stock * Price;
    }

    readonly OndaTextBox _search = new() { Placeholder = "Ürün ara", Width = 220, Icon = OndaIcons.Search };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly OndaGrid _grid = new() { AllowEdit = true, ShowFooter = true };
    readonly OndaRewind _rewind = new() { RecordEdits = true, TabIndex = 9 };

    public RewindPage() : base("Tablo geçmişi", "Çubuğu geri çekin: liste o andaki hâline döner. Değişen hücreler sarı, sonradan silinen satırlar kırmızı görünür; sıralama ve toplamlar da o ana göredir.")
    {
        _grid.Columns.Add(new OndaGridColumn("Name", "Ürün", 220) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Group", "Grup", 130));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 120, OndaColumnKind.Badge) { BadgeColor = v => (string?)v == "Satışta" ? OndaTheme.Colors.Success : OndaTheme.Colors.Warning });
        _grid.Columns.Add(new OndaGridColumn("Stock", "Stok", 100, OndaColumnKind.Number) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Price", "Fiyat", 130, OndaColumnKind.Money));

        var log = new OndaChangeLog<Item>(x => x.Id) { User = "Siz" };
        _grid.DataSource = Simulate(log);
        _rewind.Grid = _grid;
        _rewind.Log = log;

        _hint.Text = "Alt+PgUp / Alt+PgDn: değişikliklerde gez  ·  Sağ tık: değeri geri getir  ·  Tekerlek: yakınlaştır  ·  Esc: şimdi";
        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        Controls.AddRange(new Control[] { _search, _hint, _grid, _rewind });
    }

    // Üç hafta önceki listeden başlayıp bugüne kadar iş saatlerinde değişiklik yapar.
    static List<Item> Simulate(OndaChangeLog<Item> log)
    {
        var rnd = new Random(5);
        var users = new[] { "Ayşe", "Can", "Elif" };
        var names = new (string Group, string[] Names)[]
        {
            ("Bağlantı", new[] { "Vida M4", "Vida M6", "Vida M8", "Somun M6", "Somun M8", "Pul 6 mm", "Dübel 8 mm", "Perçin 4 mm" }),
            ("El aleti", new[] { "Pense", "Yıldız tornavida", "Düz tornavida", "Çekiç 500 g", "Maket bıçağı", "Şerit metre 5 m" }),
            ("Elektrik", new[] { "Klemens 12'li", "İzole bant", "Kablo 2,5 mm", "Priz", "Anahtar", "LED ampul 9 W" }),
            ("Boya", new[] { "İç cephe boya 15 L", "Astar 2,5 L", "Rulo", "Fırça 2 inç", "Tiner 1 L" }),
        };
        var items = new List<Item>();
        int id = 1;
        foreach (var (group, list) in names)
            foreach (var n in list)
                items.Add(new Item { Id = id++, Name = n, Group = group, Stock = rnd.Next(20, 400), Price = Math.Round((decimal)(rnd.NextDouble() * 180 + 2), 2), Status = "Satışta" });

        var changes = new List<OndaChange>();
        var start = DateTime.Today.AddDays(-21);
        for (int d = 0; d < 21; d++)
        {
            var day = start.AddDays(d);
            if (day.DayOfWeek == DayOfWeek.Sunday) continue;
            int count = day.DayOfWeek == DayOfWeek.Monday ? 26 : rnd.Next(4, 16);
            foreach (int minute in Enumerable.Range(0, count).Select(_ => rnd.Next(9 * 60, 18 * 60)).OrderBy(m => m))
            {
                var t = day.AddMinutes(minute);
                var x = items[rnd.Next(items.Count)];
                string user = users[rnd.Next(users.Length)];
                if (rnd.Next(3) == 0)
                {
                    decimal price = Math.Round(x.Price * (decimal)(1.02 + rnd.NextDouble() * 0.1), 2);
                    changes.Add(new OndaChange(t, x.Id, nameof(Item.Price), x.Price, price, user));
                    x.Price = price;
                }
                else
                {
                    int stock = x.Stock < 40 ? x.Stock + rnd.Next(100, 300) : Math.Max(0, x.Stock - rnd.Next(5, 60));
                    changes.Add(new OndaChange(t, x.Id, nameof(Item.Stock), x.Stock, stock, user));
                    x.Stock = stock;
                    string status = stock < 30 ? "Kritik" : "Satışta";
                    if (status != x.Status) { changes.Add(new OndaChange(t, x.Id, nameof(Item.Status), x.Status, status, user)); x.Status = status; }
                }
            }
            if (d is 8 or 15)
            {
                var gone = items[d];
                items.Remove(gone);
                changes.Add(OndaChange.Removed(day.AddHours(18.5), gone.Id, gone, "Can"));
            }
            if (d is 10 or 17)
            {
                var added = new Item { Id = id++, Name = d == 10 ? "Akülü matkap" : "Silikon tabancası", Group = "El aleti", Stock = 25 + d, Price = d == 10 ? 2450m : 185m, Status = "Satışta" };
                items.Add(added);
                changes.Add(OndaChange.Added(day.AddHours(18.6), added.Id, "Elif"));
            }
        }
        log.Load(changes);
        return items;
    }

    /// <summary>Ekran turu: geçmişte bir an, adım adım gezinme ve şimdi.</summary>
    public void DemoState(string state)
    {
        if (state == "gecmis") _rewind.GoTo(DateTime.Today.AddDays(-8).AddHours(12));
        else if (state == "adim") { _rewind.GoToNow(); for (int i = 0; i < 6; i++) _rewind.GoToPrevious(); }
        else _rewind.GoToNow();
    }

    protected override void LayoutPage(Rectangle r)
    {
        _search.Location = new Point(r.X, r.Y);
        _hint.Location = new Point(r.X + _search.Width + 20, r.Y + 12);
        _grid.SetBounds(r.X, r.Y + 54, r.Width, Math.Max(160, r.Height - 54 - 96));
        _rewind.SetBounds(r.X, _grid.Bottom + 12, r.Width, 84);
    }
}
