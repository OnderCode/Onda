using System.ComponentModel;

namespace Onda.Studio;

// Tasarımcıdaki "Veri sınıfı" listesinde görünen örnek sınıflar. Gerçek projede bunlar sizin varlık/DTO sınıflarınızdır.

/// <summary>Müşteri kartı.</summary>
public class Musteri
{
    [DisplayName("No")] public int MusteriId { get; set; }
    [DisplayName("Ünvan")] public string Unvan { get; set; } = "";
    [DisplayName("Vergi no")] public string VergiNo { get; set; } = "";
    [DisplayName("Telefon")] public string Telefon { get; set; } = "";
    [DisplayName("E-posta")] public string Eposta { get; set; } = "";
    [DisplayName("Bakiye")] public decimal Bakiye { get; set; }
    [DisplayName("Kayıt tarihi")] public DateTime KayitTarihi { get; set; } = DateTime.Today;
    [DisplayName("Aktif")] public bool Aktif { get; set; } = true;
    [DisplayName("Adres")] public string Adres { get; set; } = "";
}

/// <summary>Stok kartı.</summary>
public class Urun
{
    [DisplayName("Stok kodu")] public string StokKodu { get; set; } = "";
    [DisplayName("Ürün adı")] public string UrunAdi { get; set; } = "";
    [DisplayName("Birim fiyat")] public decimal BirimFiyat { get; set; }
    [DisplayName("KDV oranı")] public double KdvOrani { get; set; } = 20;
    [DisplayName("Miktar")] public int Miktar { get; set; }
    [DisplayName("Son giriş")] public DateTime SonGiris { get; set; } = DateTime.Today;
    [DisplayName("Satışta")] public bool Satista { get; set; } = true;
}

/// <summary>Sipariş başlığı.</summary>
public class Siparis
{
    [DisplayName("Sipariş no")] public int SiparisNo { get; set; }
    [DisplayName("Müşteri")] public string Musteri { get; set; } = "";
    [DisplayName("Tarih")] public DateTime Tarih { get; set; } = DateTime.Today;
    [DisplayName("Teslim saati")] public TimeSpan TeslimSaati { get; set; }
    [DisplayName("Ara toplam")] public decimal AraToplam { get; set; }
    [DisplayName("KDV")] public decimal Kdv { get; set; }
    [DisplayName("Genel toplam")] public decimal GenelToplam { get; set; }
    [DisplayName("Onaylandı")] public bool Onaylandi { get; set; }
    [DisplayName("Açıklama")] public string Aciklama { get; set; } = "";
}
