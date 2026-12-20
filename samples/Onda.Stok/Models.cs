using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Onda.Stok;

/// <summary>PropertyChanged bildiren modellerin ortak tabanı: OndaGrid canlı bağlaması (LiveUpdates) bunu dinler.</summary>
public abstract class Gozlenebilir : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Alanı değiştirir, değiştiyse bildirir.</summary>
    protected bool Ata<T>(ref T alan, T deger, [CallerMemberName] string? ad = null)
    {
        if (EqualityComparer<T>.Default.Equals(alan, deger)) return false;
        alan = deger;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ad));
        return true;
    }
}

/// <summary>Stok kartı.</summary>
public sealed class Urun : Gozlenebilir
{
    string _kod = "", _ad = "", _kategori = "";
    decimal _birimFiyat;
    int _stok, _kritikStok = 10;
    DateTime _sonGiris = DateTime.Today;
    bool _aktif = true;

    /// <summary>Stok kodu.</summary>
    [DisplayName("Kod")] public string Kod { get => _kod; set => Ata(ref _kod, value ?? ""); }
    /// <summary>Ürün adı.</summary>
    [DisplayName("Ürün adı")] public string Ad { get => _ad; set => Ata(ref _ad, value ?? ""); }
    /// <summary>Kategori.</summary>
    [DisplayName("Kategori")] public string Kategori { get => _kategori; set => Ata(ref _kategori, value ?? ""); }
    /// <summary>Birim fiyat (₺).</summary>
    [DisplayName("Birim fiyat")] public decimal BirimFiyat { get => _birimFiyat; set => Ata(ref _birimFiyat, value); }
    /// <summary>Eldeki stok adedi.</summary>
    [DisplayName("Stok")] public int Stok { get => _stok; set => Ata(ref _stok, value); }
    /// <summary>Bu adedin altına inince uyarı verilir.</summary>
    [DisplayName("Kritik stok")] public int KritikStok { get => _kritikStok; set => Ata(ref _kritikStok, value); }
    /// <summary>Son mal girişi.</summary>
    [DisplayName("Son giriş")] public DateTime SonGiris { get => _sonGiris; set => Ata(ref _sonGiris, value); }
    /// <summary>Satışta mı?</summary>
    [DisplayName("Aktif")] public bool Aktif { get => _aktif; set => Ata(ref _aktif, value); }

    /// <summary>Stok kritik düzeyin altında mı?</summary>
    public bool Kritik => Aktif && Stok <= KritikStok;

    /// <summary>Kopya (düzenleme iptal edilebilsin diye).</summary>
    public Urun Kopyala() => new()
    {
        Kod = Kod, Ad = Ad, Kategori = Kategori, BirimFiyat = BirimFiyat, Stok = Stok,
        KritikStok = KritikStok, SonGiris = SonGiris, Aktif = Aktif,
    };

    /// <summary>Başka bir kartın değerlerini bu karta yazar (grid canlı güncellenir).</summary>
    public void Yukle(Urun k)
    {
        Kod = k.Kod; Ad = k.Ad; Kategori = k.Kategori; BirimFiyat = k.BirimFiyat; Stok = k.Stok;
        KritikStok = k.KritikStok; SonGiris = k.SonGiris; Aktif = k.Aktif;
    }
}


/// <summary>Stok giriş/çıkış satırı.</summary>
public sealed class Hareket
{
    /// <summary>Hareket tarihi.</summary>
    [DisplayName("Tarih")] public DateTime Tarih { get; set; }
    /// <summary>Belge numarası.</summary>
    [DisplayName("Belge no")] public string Belge { get; set; } = "";
    /// <summary>Ürün kodu.</summary>
    [DisplayName("Ürün kodu")] public string UrunKodu { get; set; } = "";
    /// <summary>Ürün adı.</summary>
    [DisplayName("Ürün")] public string UrunAdi { get; set; } = "";
    /// <summary>Giriş ya da çıkış.</summary>
    [DisplayName("Tür")] public string Tur { get; set; } = "";
    /// <summary>Adet; çıkışlarda eksi.</summary>
    [DisplayName("Miktar")] public int Miktar { get; set; }
    /// <summary>Tutar (₺); çıkışlarda eksi.</summary>
    [DisplayName("Tutar")] public decimal Tutar { get; set; }
    /// <summary>Karşı taraf (tedarikçi ya da müşteri).</summary>
    [DisplayName("Cari")] public string Cari { get; set; } = "";
}
