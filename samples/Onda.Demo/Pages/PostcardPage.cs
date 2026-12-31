namespace Onda.Demo.Pages;

/// <summary>Resim olarak paylaş: açık faturaları seçip müşteriye telefonda okunabilen bir resim olarak gönderme (uydurma veri).</summary>
sealed class PostcardPage : PageBase
{
    sealed class Invoice
    {
        public string No { get; set; } = "";
        public string Customer { get; set; } = "";
        public DateTime Due { get; set; }
        public string Status { get; set; } = "";
        public decimal Total { get; set; }
        public decimal Remaining { get; set; }
        public decimal Profit { get; set; }
    }

    readonly OndaButton _share = new() { Text = "Resim olarak paylaş", Icon = "\uE72D", Kind = OndaButtonKind.Primary, Width = 200 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Ctrl ya da Shift ile birden çok fatura seçin, sonra Ctrl+Shift+C" };
    readonly OndaGrid _grid = new() { MultiSelect = true, ShowFooter = true, ShowFilterRow = false };
    readonly OndaCard _phone = new() { Title = "Müşterinin telefonunda", Icon = "\uE8EA" };
    readonly PictureBox _image = new() { SizeMode = PictureBoxSizeMode.Zoom };
    readonly OndaLabel _note = new() { AutoSize = false, Style = OndaLabelStyle.Caption, Text = "Kâr kolonu paylaşıma kapalıdır, resme girmez. İki müşterinin faturası birlikte seçiliyse kopyalamadan önce sorulur." };
    readonly OndaPostcard _postcard;
    readonly List<Invoice> _rows;

    public PostcardPage() : base("Resim olarak paylaş", "Tablodan seçtiğiniz kayıtlar telefonda okunabilen bir resim olur: Ctrl+Shift+C ile açın, Enter ile kopyalayın, mesaja yapıştırın.")
    {
        string[] customers = { "Örnek Yapı", "Deneme Gıda", "Numune Tekstil", "Taslak Mobilya" };
        _rows = Enumerable.Range(0, 60).Select(i =>
        {
            decimal total = 1850m + i * 1731.5m % 24000m;
            var due = DateTime.Today.AddDays(i * 3 % 50 - 25);
            return new Invoice
            {
                No = "F-" + (2060 - i), Customer = customers[i / 5 % 4], Due = due, Status = due < DateTime.Today ? "Gecikti" : i % 3 == 0 ? "Kısmi ödendi" : "Bekliyor",
                Total = total, Remaining = i % 3 == 0 ? Math.Round(total * 0.4m, 2) : total, Profit = Math.Round(total * 0.18m, 2),
            };
        }).ToList();

        _grid.Columns.Add(new OndaGridColumn("No", "Fatura", 78));
        _grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 112) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Due", "Vade", 92, OndaColumnKind.Date));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 116, OndaColumnKind.Badge) { BadgeColor = StatusColor });
        _grid.Columns.Add(new OndaGridColumn("Remaining", "Kalan", 106, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Profit", "Kâr", 92, OndaColumnKind.Money));
        _grid.DataSource = _rows;

        _postcard = new OndaPostcard(_grid) { Title = Heading, Footer = "Örnek Ticaret  ·  0224 000 00 00" };
        _postcard.NeverShow("Profit");
        _postcard.WarnWhenMixed("Customer");
        _share.Click += (_, _) => _postcard.Show();
        _grid.SelectionChanged += (_, _) => RefreshPhone();

        _phone.Controls.Add(_image);
        _phone.Controls.Add(_note);
        Controls.AddRange(new Control[] { _share, _hint, _grid, _phone });
        Select(0, 5);
    }

    // Tek müşteri seçiliyse adı başlığa yazılır
    string Heading()
    {
        var names = _grid.SelectedItems.OfType<Invoice>().Select(x => x.Customer).Distinct().ToList();
        return names.Count == 1 ? names[0] + ": açık faturalar" : "Açık faturalar";
    }

    static Color StatusColor(object? v) => (v as string) switch
    {
        "Gecikti" => OndaTheme.Colors.Danger,
        "Kısmi ödendi" => OndaTheme.Colors.Warning,
        _ => OndaTheme.Colors.Info,
    };

    void Select(int first, int count)
    {
        _grid.SelectedIndex = first;
        for (int i = first; i < first + count; i++) _grid.SetSelected(_rows[i], true);
        RefreshPhone();
    }

    void RefreshPhone()
    {
        var old = _image.Image;
        _image.Image = _postcard.Render(); // aynı resim önizleme açmadan da alınabilir
        old?.Dispose();
    }

    /// <summary>Ekran turu: önizleme penceresi (tek müşteri, karışık seçim).</summary>
    public void DemoShow(string state)
    {
        if (state == "karisik") Select(2, 6); else Select(0, 5);
        BeginInvoke(new Action(_postcard.Show));
    }

    protected override void LayoutPage(Rectangle r)
    {
        int side = Math.Min(380, r.Width / 3);
        _share.Location = new Point(r.X, r.Y);
        _hint.Location = new Point(_share.Right + 16, r.Y + (_share.Height - _hint.Height) / 2);
        int top = r.Y + _share.Height + 16, h = Math.Max(200, r.Bottom - top);
        _grid.SetBounds(r.X, top, r.Width - side - 16, h);
        _phone.SetBounds(r.Right - side, top, side, h);
        var c = _phone.DisplayRectangle;
        _image.SetBounds(c.X + 12, c.Y + 8, c.Width - 24, Math.Max(40, c.Height - 76));
        _note.SetBounds(c.X + 16, c.Bottom - 60, c.Width - 32, 52);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _postcard.Dispose(); _image.Image?.Dispose(); }
        base.Dispose(disposing);
    }
}
