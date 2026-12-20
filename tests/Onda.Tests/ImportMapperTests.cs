using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaImportMapper ve OndaImportConvert: başlık eşleştirme, sayı/tarih/bool çevirisi, satır hataları.</summary>
public class ImportMapperTests
{
    enum Durum { Aktif, Pasif }

    sealed class Urun
    {
        [Required] public string Kod { get; set; } = "";
        [Display(Name = "Ürün Adı")] public string UrunAdi { get; set; } = "";
        [DisplayName("Birim Fiyat")] public decimal Fiyat { get; set; }
        public int Adet { get; set; }
        public DateTime? Tarih { get; set; }
        public bool Aktif { get; set; }
        public Durum Durum { get; set; }
        public string? Tckn { get; set; }
        [Browsable(false)] public string Gizli { get; set; } = "";
        public List<string> Liste { get; set; } = new();
        public string SadeceOku { get; } = "";
    }

    sealed class Sade
    {
        [Display(Name = "Ürün Adı")] public string Name { get; set; } = "";
        public decimal Price { get; set; }
    }

    static OndaTable Table(string[] headers, params object?[][] rows) => new(headers, rows);

    // ---- Başlık eşleştirme ----

    [Fact]
    public void Ozellikler_yazilabilir_basit_turler_ve_gizli_olmayanlar()
    {
        var names = new OndaImportMapper<Urun>().Properties.Select(p => p.Name).ToList();
        Assert.Contains("UrunAdi", names);
        Assert.DoesNotContain("Gizli", names);
        Assert.DoesNotContain("Liste", names);
        Assert.DoesNotContain("SadeceOku", names);
    }

    [Fact]
    public void Turkce_baslik_ozellik_adina_eslesir()
    {
        var m = new OndaImportMapper<Urun>();
        var map = m.AutoMap(new[] { "Kod", "Ürün Adı", "BİRİM FİYAT", "adet", "Tarih", "AKTİF", "Bilinmeyen" });
        Assert.Equal(new string?[] { "Kod", "UrunAdi", "Fiyat", "Adet", "Tarih", "Aktif", null }, map);
    }

    [Fact]
    public void Display_ve_DisplayName_ile_eslesir()
    {
        var m = new OndaImportMapper<Sade>();
        Assert.Equal(new string?[] { "Name", null }, m.AutoMap(new[] { "Ürün Adı", "x" }));
        Assert.Equal("Ürün Adı", m.Properties.First(p => p.Name == "Name").Caption);
        var m2 = new OndaImportMapper<Urun>();
        Assert.Equal("Fiyat", m2.AutoMap(new[] { "Birim Fiyat" })[0]);
    }

    [Fact]
    public void Bir_ozellik_tek_basliga_verilir_soldaki_kazanir()
    {
        var m = new OndaImportMapper<Urun>();
        var map = m.AutoMap(new[] { "Kod", "kod", "KOD" });
        Assert.Equal(new string?[] { "Kod", null, null }, map);
    }

    // ---- Sayı çevirisi ----

    [Theory]
    [InlineData("1.234,56", "1234.56")]
    [InlineData("1,234.56", "1234.56")]
    [InlineData("1234,5", "1234.5")]
    [InlineData("1234.5", "1234.5")]
    [InlineData("1.234", "1234")]          // tr: nokta binlik
    [InlineData("1,5", "1.5")]
    [InlineData("0.123", "0.123")]
    [InlineData("0,123", "0.123")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("1,234,567.8", "1234567.8")]
    [InlineData("12,5 ₺", "12.5")]
    [InlineData("₺ 1.000,00", "1000")]
    [InlineData("-5", "-5")]
    [InlineData("(5,25)", "-5.25")]
    [InlineData("5-", "-5")]
    [InlineData(" 7 ", "7")]
    [InlineData("1 234,5", "1234.5")]
    public void Sayi_yazimlari(string text, string expected)
    {
        Assert.True(OndaImportConvert.TryParseDecimal(text, null, out var d));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), d);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.2345,6")]
    [InlineData("12,34,56")]
    [InlineData("")]
    [InlineData("1,2,3.4")]
    [InlineData("--5")]
    public void Gecersiz_sayilar(string text) => Assert.False(OndaImportConvert.TryParseDecimal(text, null, out _));

    [Fact]
    public void Belirsiz_binlik_kulturle_cozulur()
    {
        Assert.True(OndaImportConvert.TryParseDecimal("1.234", new CultureInfo("en-US"), out var en));
        Assert.Equal(1.234m, en);
        Assert.True(OndaImportConvert.TryParseDecimal("1,234", new CultureInfo("en-US"), out var en2));
        Assert.Equal(1234m, en2);
        Assert.True(OndaImportConvert.TryParseDecimal("1,234", null, out var tr));
        Assert.Equal(1.234m, tr);
    }

    // ---- Tarih, bool ----

    [Theory]
    [InlineData("15.03.2023", 2023, 3, 15)]
    [InlineData("5.3.2023", 2023, 3, 5)]
    [InlineData("15/03/2023", 2023, 3, 15)]
    [InlineData("2023-03-15", 2023, 3, 15)]
    [InlineData("2023-03-15T00:00:00", 2023, 3, 15)]
    [InlineData("03/25/2023", 2023, 3, 25)]     // gün-önce olamaz → ay-önce
    public void Tarih_yazimlari(string text, int y, int m, int d)
    {
        Assert.True(OndaImportConvert.TryParseDate(text, null, out var dt));
        Assert.Equal(new DateTime(y, m, d), dt.Date);
    }

    [Fact]
    public void Tarih_saatli_ve_kulturlu()
    {
        Assert.True(OndaImportConvert.TryParseDate("15.03.2023 14:30", null, out var dt));
        Assert.Equal(new DateTime(2023, 3, 15, 14, 30, 0), dt);
        Assert.True(OndaImportConvert.TryParseDate("03/04/2023", new CultureInfo("en-US"), out var us));
        Assert.Equal(new DateTime(2023, 3, 4), us);
        Assert.True(OndaImportConvert.TryParseDate("03/04/2023", null, out var tr));
        Assert.Equal(new DateTime(2023, 4, 3), tr);
        Assert.False(OndaImportConvert.TryParseDate("31.02.2023", null, out _));
        Assert.False(OndaImportConvert.TryParseDate("yarın", null, out _));
    }

    [Theory]
    [InlineData("evet", true)] [InlineData("Evet", true)] [InlineData("E", true)] [InlineData("DOĞRU", true)] [InlineData("true", true)]
    [InlineData("1", true)] [InlineData("yes", true)] [InlineData("hayır", false)] [InlineData("HAYIR", false)] [InlineData("h", false)]
    [InlineData("yanlış", false)] [InlineData("false", false)] [InlineData("0", false)] [InlineData("no", false)]
    public void Bool_sozcukleri(string text, bool expected)
    {
        Assert.True(OndaImportConvert.TryParseBool(text, out var b));
        Assert.Equal(expected, b);
    }

    [Fact]
    public void Bool_sayi_ve_gecersiz()
    {
        Assert.True(OndaImportConvert.TryParseBool(1.0, out var t)); Assert.True(t);
        Assert.True(OndaImportConvert.TryParseBool(0.0, out var f)); Assert.False(f);
        Assert.False(OndaImportConvert.TryParseBool(2.0, out _));
        Assert.False(OndaImportConvert.TryParseBool("belki", out _));
    }

    // ---- Satır eşleme ----

    [Fact]
    public void Satirlar_nesneye_cevrilir()
    {
        var t = Table(new[] { "Kod", "Ürün Adı", "Birim Fiyat", "Adet", "Tarih", "Aktif", "Durum" },
            new object?[] { "A1", "Çay", "1.234,56", "5", "15.03.2023", "Evet", "pasif" },
            new object?[] { "A2", "Şeker", 12.5, 3.0, new DateTime(2024, 1, 2), true, "AKTİF" });
        var r = new OndaImportMapper<Urun>().Map(t);
        Assert.Empty(r.Errors);
        Assert.Equal(2, r.Items.Count);
        var a = r.Items[0];
        Assert.Equal("Çay", a.UrunAdi);
        Assert.Equal(1234.56m, a.Fiyat);
        Assert.Equal(5, a.Adet);
        Assert.Equal(new DateTime(2023, 3, 15), a.Tarih);
        Assert.True(a.Aktif);
        Assert.Equal(Durum.Pasif, a.Durum);
        var b = r.Items[1];
        Assert.Equal(12.5m, b.Fiyat);
        Assert.Equal(3, b.Adet);
        Assert.Equal(new DateTime(2024, 1, 2), b.Tarih);
        Assert.Equal(Durum.Aktif, b.Durum);
        Assert.Equal(new[] { 2, 3 }, r.ItemRows);
    }

    [Fact]
    public void Hatali_satirlar_listelenir_ve_atlanir()
    {
        var t = Table(new[] { "Kod", "Ürün Adı", "Birim Fiyat", "Adet", "Tarih" },
            new object?[] { "A1", "İyi", "10", "1", "01.01.2024" },
            new object?[] { "A2", "Kötü fiyat", "abc", "1", "01.01.2024" },
            new object?[] { "", "Kodsuz", "10", "1.5", "31.02.2024" },
            new object?[] { "A4", "İyi 2", "20", "2", null });
        var r = new OndaImportMapper<Urun>().Map(t);
        Assert.Equal(new[] { "İyi", "İyi 2" }, r.Items.Select(i => i.UrunAdi));
        Assert.Equal(new[] { 2, 5 }, r.ItemRows);

        Assert.Equal(new[] { 3, 4 }, r.ErrorRows.OrderBy(x => x));
        var e3 = r.Errors.Where(e => e.Row == 3).ToList();
        Assert.Single(e3);
        Assert.Equal("Birim Fiyat", e3[0].Column);
        Assert.Contains("abc", e3[0].Message);
        var e4 = r.Errors.Where(e => e.Row == 4).Select(e => e.Column).ToList();
        Assert.Equal(new[] { "Kod", "Adet", "Tarih" }, e4);   // zorunlu boş, tam sayıya ondalık, geçersiz tarih
    }

    [Fact]
    public void Eslesmeyen_sutun_atlanir_ve_elle_eslestirme_kullanilir()
    {
        var t = Table(new[] { "X", "Y" }, new object?[] { "Mal", "9,5" });
        var m = new OndaImportMapper<Urun>();
        Assert.All(m.Map(t).Items, i => Assert.True(i.UrunAdi == "" && i.Fiyat == 0));
        var r = m.Map(t, new string?[] { "UrunAdi", "Fiyat" });
        Assert.Equal("Mal", r.Items[0].UrunAdi);
        Assert.Equal(9.5m, r.Items[0].Fiyat);
        Assert.Throws<ArgumentException>(() => m.Map(t, new string?[] { "Yok", null }));
    }

    [Fact]
    public void Dogrulama_kurali_ve_zorunlu_alan()
    {
        var t = Table(new[] { "Kod", "Ürün Adı", "Tckn" },
            new object?[] { "A", "x", "10000000146" },
            new object?[] { "B", "y", "12345678901" },
            new object?[] { "C", "z", null });
        var m = new OndaImportMapper<Urun>().Validate("Tckn", OndaRules.Tckn, "TCKN geçersiz").Require("UrunAdi");
        var r = m.Map(t);
        Assert.Equal(new[] { "A", "C" }, r.Items.Select(i => i.Kod));
        var err = Assert.Single(r.Errors);
        Assert.Equal(3, err.Row);
        Assert.Equal("Tckn", err.Column);
        Assert.Equal("TCKN geçersiz", err.Message);
    }

    [Fact]
    public void Check_kuraliyla_cevrilmis_deger_denetlenir()
    {
        var t = Table(new[] { "Kod", "Birim Fiyat" }, new object?[] { "A", "-3" }, new object?[] { "B", "3" });
        var m = new OndaImportMapper<Urun>().Check("Fiyat", v => v is decimal d && d < 0 ? "Negatif olamaz" : null);
        var r = m.Map(t);
        Assert.Single(r.Items);
        Assert.Equal("Negatif olamaz", r.Errors[0].Message);
    }

    [Fact]
    public void Sayi_tam_sayiya_ondalikliysa_hata_buyukse_tasma()
    {
        Assert.False(OndaImportConvert.TryConvert(3.5, typeof(int), null, out _));
        Assert.False(OndaImportConvert.TryConvert("99999999999", typeof(int), null, out _));
        Assert.False(OndaImportConvert.TryConvert("-1", typeof(byte), null, out _));
        Assert.True(OndaImportConvert.TryConvert("2", typeof(long), null, out var l)); Assert.Equal(2L, l);
        Assert.True(OndaImportConvert.TryConvert("1,5", typeof(double), null, out var d)); Assert.Equal(1.5, d);
        Assert.True(OndaImportConvert.TryConvert(null, typeof(int?), null, out var n)); Assert.Null(n);
        Assert.True(OndaImportConvert.TryConvert(42.0, typeof(string), null, out var s)); Assert.Equal("42", s);
    }
}
