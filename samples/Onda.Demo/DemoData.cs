namespace Onda.Demo;

public sealed class Representative
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Region { get; set; } = "";
    public decimal Target { get; set; }
    public override string ToString() => Name;
}

public sealed class Customer
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public string Group { get; set; } = "";
    public Representative? Rep { get; set; }
    public string RepName => Rep?.Name ?? "";
    public decimal Balance { get; set; }
    public decimal Limit { get; set; }
    public double Risk => Limit <= 0 ? 0 : Math.Clamp((double)(Balance / Limit) * 100, 0, 100);
    public string Status { get; set; } = "Aktif";
    public bool EInvoice { get; set; }
    public DateTime Created { get; set; }
    public string TaxNo { get; set; } = "";
    public string Email { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Iban { get; set; } = "";
    public int DueDays { get; set; } = 30;
    public bool SmsOk { get; set; } = true;
    public bool MailOk { get; set; }
}

public sealed class Product
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Depot { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int Critical { get; set; }
    public bool Active { get; set; } = true;
    public decimal StockValue => Price * Stock;
    public string StockState => Stock == 0 ? "Tükendi" : Stock <= Critical ? "Kritik" : "Yeterli";
}

public sealed class Invoice
{
    public string No { get; set; } = "";
    public string Customer { get; set; } = "";
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
}

/// <summary>Demo için tutarlı (her açılışta aynı) örnek veri.</summary>
public static class DemoData
{
    /// <summary>Durum rozetlerinin rengi (fatura ve müşteri).</summary>
    public static Color StatusColor(object? v) => (v as string) switch
    {
        "Ödendi" or "Aktif" => OndaTheme.Colors.Success,
        "Bekliyor" => OndaTheme.Colors.Warning,
        "Gecikti" or "Riskli" => OndaTheme.Colors.Danger,
        _ => OndaTheme.Colors.TextMuted,
    };

    static readonly Random R = new(42);

    public static readonly string[] Cities = { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya", "Kocaeli", "Konya", "Gaziantep", "Kayseri", "Eskişehir", "Sakarya", "Samsun", "Trabzon", "Adana", "Mersin", "Denizli", "Manisa", "Tekirdağ" };
    public static readonly string[] Groups = { "Bayi", "Perakende", "Kurumsal", "Toptan", "İhracat" };

    public static readonly List<Representative> Reps = new()
    {
        new() { Code = "TMS-01", Name = "Elif Yılmaz", Region = "Marmara", Target = 1_250_000 },
        new() { Code = "TMS-02", Name = "Mert Kaya", Region = "İç Anadolu", Target = 980_000 },
        new() { Code = "TMS-03", Name = "Zeynep Arslan", Region = "Ege", Target = 1_100_000 },
        new() { Code = "TMS-04", Name = "Burak Demir", Region = "Akdeniz", Target = 870_000 },
        new() { Code = "TMS-05", Name = "Selin Aydın", Region = "Karadeniz", Target = 640_000 },
        new() { Code = "TMS-06", Name = "Can Öztürk", Region = "Güneydoğu", Target = 720_000 },
    };

    static readonly string[] Brands = { "Yıldız", "Demir", "Kaya", "Akın", "Öztürk", "Aydın", "Çelik", "Şahin", "Arslan", "Koç", "Kurt", "Özdemir", "Erdem", "Güneş", "Tekin", "Polat", "Aksoy", "Bulut", "Karaca", "Uçar", "Ergin", "Baysal", "Tuna", "Ilgaz", "Sezer", "Doğan", "Gürsoy", "Ateş" };
    static readonly string[] Sectors = { "Gıda", "Lojistik", "Tekstil", "Yapı", "Otomotiv", "Elektronik", "Mobilya", "Kimya", "Medikal", "Tarım", "Enerji", "Ambalaj", "Turizm", "Bilişim", "Makine", "Plastik" };
    static readonly string[] Types = { "A.Ş.", "Ltd. Şti.", "Tic. Ltd. Şti.", "San. ve Tic. A.Ş." };
    static readonly string[] FirstNames = { "Ayşe", "Mehmet", "Fatma", "Ali", "Zehra", "Emre", "Derya", "Okan", "Gizem", "Serkan", "Esra", "Kerem", "Ebru", "Tolga", "Seda", "Murat" };

    public static List<Customer> Customers { get; } = MakeCustomers(640);
    public static List<Product> Products { get; } = MakeProducts();
    public static List<Invoice> Invoices { get; } = MakeInvoices(60);

    public static string[] Months = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
    public static double[] Sales2025 = { 1.82e6, 1.95e6, 2.21e6, 2.08e6, 2.36e6, 2.52e6, 2.41e6, 2.63e6, 2.74e6, 2.69e6, 2.95e6, 3.21e6 };
    public static double[] Sales2026 = { 2.12e6, 2.31e6, 2.58e6, 2.49e6, 2.88e6, 3.04e6, 2.97e6, 3.26e6, 3.41e6, 3.38e6, 3.72e6, 3.95e6 };

    static List<Customer> MakeCustomers(int n)
    {
        var list = new List<Customer>(n);
        for (int i = 1; i <= n; i++)
        {
            bool company = R.NextDouble() < 0.85;
            decimal limit = R.Next(5, 101) * 10000m;
            double usage = R.NextDouble() < 0.1 ? 0.86 + R.NextDouble() * 0.2 : R.NextDouble() * 0.82;
            decimal balance = Math.Round(limit * (decimal)usage - R.Next(0, 4) * 2500m, 2);
            var c = new Customer
            {
                Code = $"C-{i:00000}",
                Name = company ? $"{Pick(Brands)} {Pick(Sectors)} {Pick(Types)}" : $"{Pick(Brands)} {Pick(Sectors)} Ticaret",
                City = Pick(Cities),
                Group = Pick(Groups),
                Rep = Reps[R.Next(Reps.Count)],
                Limit = limit,
                Balance = balance,
                EInvoice = R.NextDouble() < 0.7,
                Created = DateTime.Today.AddDays(-R.Next(10, 1500)),
                // Gerçek kişi/kurumlarla karışmasın diye vergi no, IBAN ve telefon verisi YOK
                Contact = $"{Pick(FirstNames)} {Pick(Brands)[0]}.",
                DueDays = new[] { 0, 15, 30, 45, 60, 90 }[R.Next(6)],
                SmsOk = R.NextDouble() < 0.6,
                MailOk = R.NextDouble() < 0.4,
            };
            c.Email = Ascii(c.Name.Split(' ')[0]).ToLowerInvariant() + "." + Ascii(c.Name.Split(' ')[1]).ToLowerInvariant() + "@ornek.test";
            c.Status = R.NextDouble() < 0.09 ? "Pasif" : c.Risk >= 85 ? "Riskli" : "Aktif";
            list.Add(c);
        }
        return list;
    }

    static List<Invoice> MakeInvoices(int n)
    {
        var list = new List<Invoice>(n);
        for (int i = 0; i < n; i++)
        {
            var d = DateTime.Today.AddDays(-R.Next(0, 25)).AddHours(R.Next(9, 18)).AddMinutes(R.Next(60));
            list.Add(new Invoice
            {
                No = $"FTR2026{R.Next(100000, 999999)}",
                Customer = Customers[R.Next(Customers.Count)].Name,
                Date = d,
                Amount = Math.Round(R.Next(1500, 180000) + (decimal)R.NextDouble(), 2),
                Status = (d < DateTime.Today.AddDays(-15) ? new[] { "Ödendi", "Gecikti" } : new[] { "Ödendi", "Bekliyor", "Bekliyor" })[R.Next(2)],
            });
        }
        return list.OrderByDescending(x => x.Date).ToList();
    }

    static string Pick(string[] a) => a[R.Next(a.Length)];

    static List<Product> MakeProducts()
    {
        var cat = new (string cat, string[] items, int min, int max)[]
        {
            ("Kırtasiye", new[] { "A4 Fotokopi Kağıdı 80 gr (500'lü)", "Tükenmez Kalem Mavi (50'li)", "Zımba Makinesi No:10", "Geniş Klasör Lacivert", "Yapışkanlı Not Kağıdı 76x76", "Dosya Ayracı 12 Renk", "Kurşun Kalem HB (12'li)", "Silgi Beyaz (20'li)" }, 25, 450),
            ("Temizlik", new[] { "Sıvı El Sabunu 5 L", "Kağıt Havlu 6'lı", "Çamaşır Suyu 4 L", "Yüzey Temizleyici 2,5 L", "Çöp Poşeti Büyük (10 rulo)", "Bulaşık Deterjanı 4 L", "Islak Mendil (24 paket)" }, 30, 380),
            ("Gıda", new[] { "Türk Kahvesi 1 kg", "Filtre Kahve 1 kg", "Siyah Çay 1 kg", "Küp Şeker 1 kg", "Kraker Paketi (24'lü)", "Su 0,5 L (24'lü)", "Bitki Çayı Karışık (100'lü)" }, 40, 900),
            ("Elektronik", new[] { "USB Bellek 64 GB", "Kablosuz Mouse", "Türkçe Q Klavye", "HDMI Kablo 2 m", "Laptop Çantası 15,6\"", "USB-C Şarj Adaptörü 65 W", "Web Kamerası 1080p" }, 150, 2400),
            ("Ambalaj", new[] { "Koli 40x30x30 (25'li)", "Streç Film 17 mikron", "Koli Bandı Şeffaf (36'lı)", "Balonlu Naylon 1 m", "Kraft Zarf A4 (100'lü)" }, 60, 1200),
        };
        string[] depots = { "Merkez", "Ankara", "İzmir" };
        var list = new List<Product>();
        int n = 1;
        foreach (var (c, items, min, max) in cat)
            foreach (var name in items)
                foreach (var d in depots)
                {
                    if (R.NextDouble() < 0.25) continue;
                    var p = new Product
                    {
                        Code = $"P-{n++:0000}", Name = name, Category = c, Depot = d,
                        Price = Math.Round(R.Next(min, max) + (decimal)R.NextDouble(), 2),
                        Stock = R.Next(0, 260), Critical = new[] { 10, 20, 25, 40, 50 }[R.Next(5)], Active = R.NextDouble() < 0.9,
                    };
                    list.Add(p);
                }
        return list;
    }

    static string Ascii(string s) => s.Replace('ç', 'c').Replace('Ç', 'C').Replace('ğ', 'g').Replace('ı', 'i').Replace('İ', 'I')
        .Replace('ö', 'o').Replace('Ö', 'O').Replace('ş', 's').Replace('Ş', 'S').Replace('ü', 'u').Replace('Ü', 'U');
}
