namespace Onda.Demo.Pages;

/// <summary>Hızlı bakış: sipariş listesinde formu açmadan müşterinin kartına bakma (uydurma veri).</summary>
sealed class PeekPage : PageBase
{
    sealed class Order
    {
        public string No { get; set; } = "";
        public DateTime Date { get; set; }
        public Customer Customer { get; set; } = new();
        public string CustomerName => Customer.Name;
        public string City => Customer.City;
        public decimal Total { get; set; }
        public int Items { get; set; }
        public DateTime Due { get; set; }
        public string Status { get; set; } = "";
    }

    static readonly string[] Notes =
    {
        "Teslimattan bir gün önce aranmak istiyor.", "Fatura yalnız e-posta ile gönderilecek.", "Depo girişi arka sokaktan, 17.00'den sonra teslim alınmıyor.",
        "Kısmi teslimat kabul ediyor.", "",
    };

    readonly OndaTextBox _search = new() { Placeholder = "Sipariş ya da müşteri ara", Width = 260, Icon = OndaIcons.Search };
    readonly OndaSegmented _kind = new() { Width = 250 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly OndaGrid _grid = new() { ShowFooter = true };
    readonly OndaPeek _peek;

    public PeekPage() : base("Hızlı bakış", "Bir satır seçip Boşluk'a basılı tutun: müşterinin kartı açılır, bırakınca kapanır. Kart açıkken ok tuşlarıyla gezin.")
    {
        _grid.Columns.Add(new OndaGridColumn("No", "Sipariş", 110));
        _grid.Columns.Add(new OndaGridColumn("CustomerName", "Müşteri", 220) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 110));
        _grid.Columns.Add(new OndaGridColumn("Date", "Tarih", 110, OndaColumnKind.Date));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 120, OndaColumnKind.Badge) { BadgeColor = StatusColor });
        _grid.Columns.Add(new OndaGridColumn("Total", "Tutar", 130, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Items", "Kalem", 80, OndaColumnKind.Number) { Visible = false });
        _grid.Columns.Add(new OndaGridColumn("Due", "Teslim tarihi", 110, OndaColumnKind.Date) { Visible = false });
        _grid.DataSource = MakeOrders();

        _peek = new OndaPeek(_grid);
        CustomCard();
        _peek.OpenRequested += (_, e) => OndaToast.Success($"{((Order)e.Item).No} numaralı siparişin formu burada açılır.");

        _kind.Items = new[] { "Özel kart", "Hazır kart" };
        _kind.SelectedIndex = 0;
        _kind.SelectedIndexChanged += (_, _) =>
        {
            // hazır kart: satır türü tanıma uymayınca kart kolonlardan (gizliler dahil) kurulur
            if (_kind.SelectedIndex == 0) CustomCard(); else _peek.Card<string>(s => s);
            _grid.Focus();
        };
        _hint.Text = "Kısa basış kartı açık bırakır  ·  Enter: kaydı açar  ·  Esc: kapatır";
        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        Controls.AddRange(new Control[] { _search, _kind, _hint, _grid });
    }

    void CustomCard() => _peek.Card<Order>(o => o.Customer.Name)
        .Subtitle(o => $"{o.Customer.Code}  ·  {o.Customer.City}  ·  {o.Customer.Group}")
        .Badge(o => o.Customer.Risk >= 80 ? "Limit dolmak üzere" : o.Customer.Risk >= 50 ? "Dikkat" : null,
               o => o.Customer.Risk >= 80 ? OndaFormatTone.Danger : OndaFormatTone.Warning)
        .Line("Bakiye", o => o.Customer.Balance, "#,0.00 ₺")
        .Line("Limit", o => o.Customer.Limit, "#,0.00 ₺")
        .Line("Temsilci", o => o.Customer.RepName)
        .Line("Yetkili", o => o.Customer.Contact)
        .Line("Teslim tarihi", o => o.Due)
        .LineAsync("Son ödeme", LastPaymentAsync)
        .LineAsync("Not", NoteAsync);

    // Gerçek uygulamada veritabanı sorgusu olur; burada gecikme taklit edilir.
    static async Task<string> LastPaymentAsync(Order o, CancellationToken ct)
    {
        await Task.Delay(350, ct);
        int k = Math.Abs(o.Customer.Code.Sum(c => c));
        return $"{o.Date.AddDays(-(k % 40) - 3):dd.MM.yyyy}, {1500 + k * 37 % 24000:N0} ₺";
    }

    static async Task<string> NoteAsync(Order o, CancellationToken ct)
    {
        await Task.Delay(700, ct);
        return Notes[o.Customer.Code.Sum(c => c) % Notes.Length];
    }

    static Color StatusColor(object? v) => (v as string) switch
    {
        "Teslim edildi" => OndaTheme.Colors.Success,
        "Hazırlanıyor" => OndaTheme.Colors.Info,
        "Beklemede" => OndaTheme.Colors.Warning,
        _ => OndaTheme.Colors.TextMuted,
    };

    static List<Order> MakeOrders()
    {
        var rnd = new Random(11);
        var states = new[] { "Hazırlanıyor", "Beklemede", "Yola çıktı", "Teslim edildi" };
        return Enumerable.Range(0, 400).Select(i =>
        {
            var date = DateTime.Today.AddDays(-i / 9);
            return new Order
            {
                No = $"S-{2400 - i}", Date = date, Customer = DemoData.Customers[rnd.Next(DemoData.Customers.Count)], Items = rnd.Next(1, 24),
                Total = Math.Round((decimal)(rnd.NextDouble() * 42000 + 350), 2), Due = date.AddDays(rnd.Next(2, 12)), Status = states[i < 30 ? rnd.Next(3) : 3],
            };
        }).ToList();
    }

    /// <summary>Ekran turu: kart açık (değerler gelmeden, geldikten sonra, hazır kart).</summary>
    public void DemoState(string state)
    {
        _grid.Focus();
        if (state == "") { _peek.Close(); _kind.SelectedIndex = 0; return; }
        _kind.SelectedIndex = state == "hazir" ? 1 : 0;
        _grid.SelectedIndex = state == "hazir" ? 9 : 4;
        _peek.Show();
    }

    protected override void LayoutPage(Rectangle r)
    {
        _search.Location = new Point(r.X, r.Y);
        _kind.SetBounds(_search.Right + 16, r.Y, _kind.Width, _search.Height);
        _hint.Location = new Point(_kind.Right + 20, r.Y + 12);
        _grid.SetBounds(r.X, r.Y + 54, r.Width, Math.Max(160, r.Height - 54));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _peek.Dispose();
        base.Dispose(disposing);
    }
}
