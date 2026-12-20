namespace Onda.Stok;

/// <summary>
/// Uydurma veri deposu. Gerçek bir uygulamada burası veritabanı ya da web servisidir; 600 ms bekleme,
/// OndaGrid.LoadAsync'in yükleme iskeletini gösterebilmek için konulmuştur.
/// </summary>
public sealed class Depo
{
    /// <summary>Uygulama boyunca tek depo.</summary>
    public static Depo Varsayilan { get; } = new();

    /// <summary>Sahte ağ/disk gecikmesi (ms); ekran görüntüsü kipinde 0.</summary>
    public int Gecikme { get; set; } = 600;

    /// <summary>Ürünler; düzenleme, ekleme ve silme bu listeden gridde anında görünür.</summary>
    public System.ComponentModel.BindingList<Urun> Urunler { get; } = new();

    /// <summary>Stok hareketleri.</summary>
    public List<Hareket> Hareketler { get; private set; } = new();

    bool _yuklendi;

    /// <summary>Ürünleri "veritabanından" okur (ilk çağrıda örnek verileri üretir).</summary>
    public async Task<IEnumerable<Urun>> UrunleriGetirAsync(CancellationToken ct)
    {
        if (Gecikme > 0) await Task.Delay(Gecikme, ct);
        Hazirla();
        return Urunler.ToList();
    }

    /// <summary>Hareketleri okur.</summary>
    public async Task<IEnumerable<Hareket>> HareketleriGetirAsync(CancellationToken ct)
    {
        if (Gecikme > 0) await Task.Delay(Gecikme, ct);
        Hazirla();
        return Hareketler.ToList();
    }

    /// <summary>Sonraki serbest stok kodu.</summary>
    public string YeniKod()
    {
        Hazirla();
        int en = Urunler.Select(u => int.TryParse(u.Kod.AsSpan(4), out var n) ? n : 0).DefaultIfEmpty(1000).Max();
        return $"STK-{en + 1}";
    }

    void Hazirla()
    {
        if (_yuklendi) return;
        _yuklendi = true;
        var veri = new (string Ad, string Kat, decimal Fiyat, int Stok, int Kritik)[]
        {
            ("A4 fotokopi kâğıdı 80 g (500 yaprak)", "Kırtasiye", 189.90m, 420, 100),
            ("Tükenmez kalem mavi (50'li kutu)", "Kırtasiye", 124.50m, 64, 40),
            ("Mekanik kurşun kalem 0,7 mm", "Kırtasiye", 38.75m, 210, 60),
            ("Telli dosya (100'lü)", "Kırtasiye", 96.00m, 18, 25),
            ("Yapışkanlı not kâğıdı 76x76", "Kırtasiye", 42.30m, 150, 50),
            ("Zımba teli No:10 (20 kutu)", "Kırtasiye", 54.00m, 95, 30),
            ("Çalışma masası 140x70", "Ofis mobilyası", 3890.00m, 12, 5),
            ("Ergonomik ofis koltuğu", "Ofis mobilyası", 4725.00m, 7, 8),
            ("Dosya dolabı 4 çekmeceli", "Ofis mobilyası", 5340.00m, 9, 4),
            ("Toplantı sandalyesi (4'lü set)", "Ofis mobilyası", 6120.00m, 14, 6),
            ("Kablosuz klavye ve fare seti", "Bilgisayar aksesuarı", 749.00m, 38, 15),
            ("USB-C çoklu bağlantı istasyonu", "Bilgisayar aksesuarı", 1385.00m, 22, 10),
            ("27 inç monitör 75 Hz", "Bilgisayar aksesuarı", 5890.00m, 6, 8),
            ("HDMI kablo 2 m", "Bilgisayar aksesuarı", 119.90m, 180, 60),
            ("Taşınabilir SSD 1 TB", "Bilgisayar aksesuarı", 2975.00m, 16, 10),
            ("Dizüstü bilgisayar standı", "Bilgisayar aksesuarı", 459.00m, 41, 12),
            ("Çok amaçlı yüzey temizleyici 5 L", "Temizlik", 212.00m, 53, 20),
            ("Sıvı el sabunu 3,6 L", "Temizlik", 148.50m, 27, 30),
            ("Çöp torbası büyük boy (10 rulo)", "Temizlik", 79.00m, 330, 80),
            ("Mikrofiber temizlik bezi (10'lu)", "Temizlik", 66.50m, 112, 40),
            ("Kâğıt havlu (12 rulo)", "Temizlik", 134.00m, 8, 30),
            ("Dezenfektan sprey 750 ml", "Temizlik", 58.90m, 96, 35),
            ("Koli bandı şeffaf 48 mm", "Ambalaj", 21.40m, 640, 200),
            ("Balonlu naylon 1 m x 100 m", "Ambalaj", 485.00m, 31, 12),
            ("Oluklu mukavva kutu 40x30x30 (25'li)", "Ambalaj", 362.00m, 44, 20),
            ("Streç film 50 cm", "Ambalaj", 164.00m, 58, 25),
            ("Paketleme çemberi seti", "Ambalaj", 226.00m, 0, 10),
            ("Çelik termos 1 L", "Mutfak", 389.00m, 36, 15),
            ("Cam su sürahisi 1,5 L", "Mutfak", 114.90m, 70, 20),
            ("Çay bardağı seti (6'lı)", "Mutfak", 93.50m, 85, 25),
            ("Filtre kahve makinesi", "Mutfak", 1640.00m, 11, 6),
            ("Su ısıtıcı 1,7 L", "Mutfak", 875.00m, 19, 8),
            ("Şerit LED ampul 12 W (4'lü)", "Elektrik", 176.00m, 125, 40),
            ("Topraklı uzatma kablosu 5 m", "Elektrik", 259.00m, 47, 20),
            ("Akıllı priz Wi-Fi", "Elektrik", 318.00m, 5, 15),
            ("Kablo kanalı 16x16 (2 m)", "Elektrik", 32.50m, 260, 80),
            ("Tornavida seti 32 parça", "El aletleri", 342.00m, 24, 10),
            ("Şarjlı matkap 18 V", "El aletleri", 2490.00m, 9, 5),
            ("Çelik metre 5 m", "El aletleri", 87.00m, 63, 20),
            ("İş eldiveni (12 çift)", "El aletleri", 198.00m, 2, 15),
        };
        var rnd = new Random(2026);
        int no = 1001;
        foreach (var v in veri)
        {
            Urunler.Add(new Urun
            {
                Kod = $"STK-{no++}",
                Ad = v.Ad, Kategori = v.Kat, BirimFiyat = v.Fiyat, Stok = v.Stok, KritikStok = v.Kritik,
                SonGiris = DateTime.Today.AddDays(-rnd.Next(2, 75)),
                Aktif = v.Ad != "Paketleme çemberi seti" && v.Ad != "Kablo kanalı 16x16 (2 m)",
            });
        }
        var cariler = new[] { "Mavi Kırtasiye Toptan", "Yıldız Ambalaj Ltd.", "Ege Ofis Sistemleri", "Doğuş Temizlik Gereçleri", "Kuzey Elektrik Dağıtım", "Başak Hırdavat" };
        var musteriler = new[] { "Lale Eczanesi", "Çınar Eğitim Kurumları", "Deniz Muhasebe Bürosu", "Kardelen Sigorta Acentesi", "Arı Mimarlık Atölyesi", "Meşe Kafe" };
        var liste = new List<Hareket>();
        for (int i = 0; i < 64; i++)
        {
            var u = Urunler[rnd.Next(Urunler.Count)];
            bool giris = rnd.Next(100) < 38;
            int adet = giris ? rnd.Next(10, 120) : rnd.Next(1, 30);
            liste.Add(new Hareket
            {
                Tarih = DateTime.Today.AddDays(-rnd.Next(0, 45)).AddMinutes(-rnd.Next(0, 600)),
                Belge = giris ? $"GRS-{1000 + i}" : $"CKS-{1000 + i}",
                UrunKodu = u.Kod, UrunAdi = u.Ad,
                Tur = giris ? "Giriş" : "Çıkış",
                Miktar = giris ? adet : -adet,
                Tutar = (giris ? 1 : -1) * adet * u.BirimFiyat * (giris ? 0.72m : 1m),
                Cari = giris ? cariler[rnd.Next(cariler.Length)] : musteriler[rnd.Next(musteriler.Length)],
            });
        }
        Hareketler = liste.OrderByDescending(h => h.Tarih).ToList();
    }
}
