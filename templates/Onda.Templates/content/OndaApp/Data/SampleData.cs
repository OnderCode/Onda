namespace SirketApp.Data;

/// <summary>
/// Bellekteki örnek veriler. Gerçek uygulamada bu sınıfı veritabanı erişiminizle
/// (Entity Framework, Dapper, ADO.NET…) değiştirin; sayfalar yalnız listeyi ve kaydetme yöntemlerini kullanır.
/// </summary>
static class SampleData
{
    public static readonly string[] Cities = { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya", "Kocaeli", "Sakarya", "Konya" };
    public static readonly string[] Statuses = { "Aktif", "Yeni", "Riskli", "Pasif" };

    // Cities'ten sonra tanımlı olmalı: statik alanlar yazıldıkları sırayla kurulur
    public static readonly List<Customer> Customers = Create();

    public static string NextCode() => $"C-{Customers.Count + 1:0000}";

    static List<Customer> Create()
    {
        string[] names =
        {
            "Akdeniz Gıda Ltd. Şti.", "Boğaziçi Lojistik A.Ş.", "Çınar Mobilya", "Deniz Yapı Malzemeleri", "Ege Tekstil San. Tic.",
            "Fırat Elektrik", "Güneş Enerji Sistemleri", "Hisar Otomotiv", "Işık Kırtasiye", "Kale Ambalaj",
            "Lale Kozmetik", "Marmara Su Ürünleri", "Nur Medikal", "Özgür Bilişim", "Park Turizm",
            "Rota Kargo", "Sakarya Makine", "Toros Tarım", "Uğur Matbaacılık", "Vadi İnşaat",
        };
        var rnd = new Random(7);
        var list = new List<Customer>();
        for (int i = 0; i < names.Length; i++)
        {
            string status = i % 7 == 3 ? "Riskli" : i % 9 == 5 ? "Pasif" : i > 16 ? "Yeni" : "Aktif";
            list.Add(new Customer
            {
                Code = $"C-{i + 1:0000}",
                Name = names[i],
                TaxNo = "",
                City = Cities[rnd.Next(Cities.Length)],
                Phone = $"0{rnd.Next(212, 499)} {rnd.Next(200, 999)} {rnd.Next(10, 99)} {rnd.Next(10, 99)}",
                Email = "info@" + Slug(names[i]) + ".com.tr",
                Status = status,
                Balance = Math.Round((decimal)(rnd.NextDouble() * 250000 - (status == "Riskli" ? 0 : 40000)), 2),
                LastOrder = status == "Pasif" ? null : DateTime.Today.AddDays(-rnd.Next(0, 120)),
                Active = status != "Pasif",
            });
        }
        return list;
    }

    static string Slug(string name)
    {
        var word = name.Split(' ')[0].ToLowerInvariant();
        return word.Replace('ç', 'c').Replace('ğ', 'g').Replace('ı', 'i').Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u');
    }
}
