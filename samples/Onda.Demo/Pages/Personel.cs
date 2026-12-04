namespace Onda.Demo.Pages;

public enum PersonelDurum { Aktif, Izinde, Ayrildi }

// Bu sınıfa yalnız öznitelik yazıldı: kayıt formu ve tablo kolonları
// derleme anında üretilir (PersonelOndaForm). Yansıma yok, elle form kodu yok.
[OndaForm(Title = "Personel", Columns = 2)]
public sealed class Personel
{
    [OndaField("Ad soyad", Required = true, Group = "Kimlik")]
    [OndaColumn(Width = 150, Fill = true)]
    public string AdSoyad { get; set; } = "";

    [OndaField("T.C. kimlik no", Kind = OndaFieldKind.Tckn, Group = "Kimlik")]
    [OndaColumn(Hidden = true)]
    public string Tckn { get; set; } = "";

    [OndaField("Doğum tarihi", Group = "Kimlik")]
    [OndaColumn(Hidden = true)]
    public DateTime DogumTarihi { get; set; }

    [OndaField(Kind = OndaFieldKind.Choice, Group = "Görev", Required = true,
        Choices = new[] { "Muhasebe", "Satış", "Bilgi İşlem", "İnsan Kaynakları", "Lojistik" })]
    [OndaColumn(Width = 120)]
    public string Departman { get; set; } = "";

    [OndaField(Group = "Görev")]
    [OndaColumn(Hidden = true)]
    public string Unvan { get; set; } = "";

    [OndaField("İşe giriş", Group = "Görev")]
    [OndaColumn(Hidden = true)]
    public DateTime IseGiris { get; set; }

    [OndaField(Group = "Görev", Choices = new[] { "Aktif", "İzinde", "Ayrıldı" })]
    [OndaColumn(Width = 100)]
    public PersonelDurum Durum { get; set; }

    [OndaField("Brüt maaş", Group = "Ücret", Help = "Aylık, vergiler dahil")]
    [OndaColumn(Width = 120, Total = true)]
    public decimal BrutMaas { get; set; }

    [OndaField("Yıllık izin", Suffix = "gün", Group = "Ücret")]
    [OndaColumn(Hidden = true)]
    public int IzinGun { get; set; }

    [OndaField(Group = "İletişim")]
    [OndaColumn(Hidden = true)]
    public string? Telefon { get; set; }

    [OndaField("E-posta", Group = "İletişim")]
    [OndaColumn(Hidden = true)]
    public string? Eposta { get; set; }

    [OndaField("Uzaktan çalışır", Group = "İletişim")]
    [OndaColumn(Hidden = true)]
    public bool Uzaktan { get; set; }
}
