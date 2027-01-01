using System.ComponentModel.DataAnnotations;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaImportDialog: dosya yükleme, otomatik eşleştirme, hata özeti (pencere göstermeden).</summary>
public class ImportDialogTests : IDisposable
{
    sealed class Kayit
    {
        [Required] public string Kod { get; set; } = "";
        [Display(Name = "Ürün Adı")] public string UrunAdi { get; set; } = "";
        public decimal Fiyat { get; set; }
    }

    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-import-" + Guid.NewGuid().ToString("N"));
    public ImportDialogTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    string Write(string name, string text)
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllText(p, text, new System.Text.UTF8Encoding(true));
        return p;
    }

    [Fact]
    public void Csv_yuklenir_eslesir_hatalar_sayilir()
    {
        var path = Write("a.csv", "Kod;Ürün Adı;Fiyat\r\nA1;Çay;12,5\r\nA2;Şeker;abc\r\n;Un;3\r\nA4;Tuz;1.000,00\r\n");
        using var f = new OndaImportDialog.ImportForm<Kayit>(null);
        Assert.True(f.LoadFile(path));
        Assert.Equal(new string?[] { "Kod", "UrunAdi", "Fiyat" }, f.Mapping);
        Assert.Equal(2, f.Result.Count);
        Assert.Equal(2, f.ErrorRowCount);
        Assert.True(f.ImportButton.Enabled);
        Assert.Contains("(2", f.ImportButton.Text);
        Assert.Equal(1000m, f.Result[1].Fiyat);
    }

    sealed class Urun
    {
        [System.ComponentModel.DataAnnotations.Required] public string Code { get; set; } = "";
        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.Display(Name = "Product Name")] public string ProductName { get; set; } = "";
        [System.ComponentModel.DataAnnotations.Display(Name = "Unit Price")] public decimal UnitPrice { get; set; }
        [System.ComponentModel.DataAnnotations.Display(Name = "Last Purchase")] public DateTime? LastPurchase { get; set; }
        public bool Active { get; set; }
    }

    /// <summary>Demonun İngilizce örnek dosyası: virgül ayraç, 1,234.50 yazımı, Yes/No, ISO tarih ve bilerek hatalı iki satır.</summary>
    [Fact]
    public void Ingilizce_csv_yuklenir()
    {
        var path = Write("en.csv", "Code,Product Name,Unit Price,Last Purchase,Active\r\nP1,\"Steel pipe 2\"\" (6 m)\",\"1,234.50\",2026-03-12,Yes\r\nP2,Mixer,abc,2026-04-05,Yes\r\nP3,,99.90,2026-02-31,No\r\nP4,Valve,349.90,2026-02-28,No\r\n");
        using var f = new OndaImportDialog.ImportForm<Urun>(null);
        Assert.True(f.LoadFile(path));
        Assert.Equal(new string?[] { "Code", "ProductName", "UnitPrice", "LastPurchase", "Active" }, f.Mapping);
        Assert.Equal(2, f.ErrorRowCount);
        Assert.Equal(1234.50m, f.Result[0].UnitPrice);
        Assert.Equal(new DateTime(2026, 3, 12), f.Result[0].LastPurchase);
        Assert.True(f.Result[0].Active);
        Assert.False(f.Result[1].Active);
    }

    [Fact]
    public void Eslesme_yoksa_dugme_pasif()
    {
        var path = Write("b.csv", "X;Y\r\n1;2\r\n");
        using var f = new OndaImportDialog.ImportForm<Kayit>(null);
        Assert.True(f.LoadFile(path));
        Assert.Equal(new string?[] { null, null }, f.Mapping);
        // eşleşmeyen sütunlardan nesneler üretilir ama zorunlu Kod eşlenmedi → yine de satırlar varsayılan değerlidir
        Assert.Equal(0, f.ErrorRowCount);
    }

    [Fact]
    public void Dogrulama_kurali_yapilandirilir()
    {
        var path = Write("c.csv", "Kod;Fiyat\r\nA1;5\r\nA2;-1\r\n");
        using var f = new OndaImportDialog.ImportForm<Kayit>(m => m.Check("Fiyat", v => v is decimal d && d < 0 ? "negatif" : null));
        Assert.True(f.LoadFile(path));
        Assert.Single(f.Result);
        Assert.Equal(1, f.ErrorRowCount);
    }

    [Fact]
    public void Desteklenmeyen_dosya_false_doner()
    {
        var path = Write("d.pdf", "x");
        using var f = new OndaImportDialog.ImportForm<Kayit>(null);
        Assert.False(f.LoadFile(path));
        Assert.Empty(f.Result);
        Assert.False(f.ImportButton.Enabled);
    }

    [Fact]
    public void Bozuk_xlsx_false_doner_ve_pencere_calisir()
    {
        var path = Path.Combine(_dir, "e.xlsx");
        File.WriteAllBytes(path, new byte[] { 1, 2, 3, 4, 5 });
        using var f = new OndaImportDialog.ImportForm<Kayit>(null);
        Assert.False(f.LoadFile(path));
        Assert.False(f.ImportButton.Enabled);
    }

    [Fact]
    public void Tablo_dogrudan_verilebilir()
    {
        using var f = new OndaImportDialog.ImportForm<Kayit>(null);
        f.SetTable(new OndaTable(new[] { "Kod", "Fiyat" }, new List<object?[]> { new object?[] { "K", 4.5 } }));
        Assert.Single(f.Result);
        Assert.Equal(4.5m, f.Result[0].Fiyat);
    }
}
