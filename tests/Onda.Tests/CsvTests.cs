using System.Text;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaCsv: ayraç algılama, tırnak kuralları, BOM ve Windows-1254 kodlaması, yazma.</summary>
public class CsvTests
{
    [Theory]
    [InlineData("a;b;c\n1;2;3\n4;5;6", ';')]
    [InlineData("a,b,c\n1,2,3", ',')]
    [InlineData("a\tb\tc\n1\t2\t3", '\t')]
    [InlineData("a|b\n1|2", '|')]
    [InlineData("ad;fiyat\nx;1,5\ny;2,5", ';')]     // ondalık virgül ayraç sanılmamalı
    [InlineData("tek sütun\nsatır", ',')]
    public void Ayrac_algilanir(string text, char expected) => Assert.Equal(expected, OndaCsv.DetectDelimiter(text));

    [Fact]
    public void Tirnak_kacis_ve_satir_ici_yeni_satir()
    {
        var rows = OndaCsv.ParseRows("a;\"b;c\";\"he said \"\"hi\"\"\";\"x\r\ny\"\r\nlast;1;2;3", ';');
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { "a", "b;c", "he said \"hi\"", "x\r\ny" }, rows[0]);
        Assert.Equal(new[] { "last", "1", "2", "3" }, rows[1]);
    }

    [Fact]
    public void Bos_satirlar_ve_sep_ipucu_atlanir()
    {
        var rows = OndaCsv.ParseRows("sep=;\n\nA;B\n\n1;2\n\n", ';');
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { "A", "B" }, rows[0]);
    }

    [Fact]
    public void Sondaki_ayrac_bos_alan_uretir()
    {
        var rows = OndaCsv.ParseRows("a;b;\n1;2;", ';');
        Assert.Equal(3, rows[0].Length);
        Assert.Equal("", rows[1][2]);
    }

    [Fact]
    public void Tablo_baslik_ve_satirlar_bos_hucre_null()
    {
        var t = OndaCsv.Parse("Ad;Fiyat\nÇay;12,5\nŞeker;\n");
        Assert.Equal(new[] { "Ad", "Fiyat" }, t.Headers);
        Assert.Equal(2, t.Rows.Count);
        Assert.Equal("Çay", t.Rows[0][0]);
        Assert.Null(t.Rows[1][1]);
    }

    [Fact]
    public void Baslik_olmayan_dosyada_sutun_adlari_uretilir()
    {
        var t = OndaCsv.Parse("1;2\n3;4", ';', hasHeader: false);
        Assert.Equal(2, t.Rows.Count);
        Assert.Equal(2, t.Headers.Count);
        Assert.Contains("1", t.Headers[0]);
    }

    [Fact]
    public void Kisa_satirlar_baslik_sayisina_tamamlanir()
    {
        var t = OndaCsv.Parse("a;b;c\n1;2");
        Assert.Equal(3, t.Rows[0].Length);
        Assert.Null(t.Rows[0][2]);
    }

    [Fact]
    public void Utf8_bom_metne_karismaz()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("Ürün;Fiyat\nA;1")).ToArray();
        var t = OndaCsv.ParseBytes(bytes);
        Assert.Equal("Ürün", t.Headers[0]);
        var text = OndaCsv.Decode(bytes, out var enc);
        Assert.StartsWith("Ürün", text);
        Assert.Equal(Encoding.UTF8.CodePage, enc.CodePage);
    }

    [Fact]
    public void Utf16_bom_tanınır()
    {
        var bytes = new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes("Şirket;No\nA;1")).ToArray();
        Assert.Equal("Şirket", OndaCsv.ParseBytes(bytes).Headers[0]);
    }

    [Fact]
    public void Bomsuz_utf8_tanınır()
    {
        var t = OndaCsv.ParseBytes(Encoding.UTF8.GetBytes("Çağrı;Şirket\nİş;Öğün"));
        Assert.Equal(new[] { "Çağrı", "Şirket" }, t.Headers);
        Assert.Equal("İş", t.Rows[0][0]);
    }

    [Fact]
    public void Windows1254_tanınır()
    {
        var tr = OndaCsv.Turkish1254;
        if (tr.CodePage != 1254) return; // bu ortamda kod sayfası yok: UTF-8'e düşer
        var bytes = tr.GetBytes("Çağrı;Şirket\nİş;Öğün;ığ");
        var t = OndaCsv.ParseBytes(bytes);
        Assert.Equal(new[] { "Çağrı", "Şirket" }, t.Headers.Take(2));
        Assert.Equal("İş", t.Rows[0][0]);
        Assert.Equal("ığ", t.Rows[0][2]);
    }

    [Fact]
    public void Yazma_ve_okuma_gidis_donus()
    {
        var table = new OndaTable(new[] { "Ad", "Not" }, new List<object?[]>
        {
            new object?[] { "A;B", "satır1\nsatır2" },
            new object?[] { "\"tırnak\"", null },
            new object?[] { 12.5, new DateTime(2026, 3, 4) },
        });
        string csv = OndaCsv.Write(table, ';');
        var back = OndaCsv.Parse(csv, ';');
        Assert.Equal("A;B", back.Rows[0][0]);
        Assert.Equal("satır1\nsatır2", back.Rows[0][1]);
        Assert.Equal("\"tırnak\"", back.Rows[1][0]);
        Assert.Null(back.Rows[1][1]);
        Assert.Equal("12.5", back.Rows[2][0]);
        Assert.Equal("2026-03-04", back.Rows[2][1]);
    }

    [Fact]
    public void Dosya_okunur_bomlu_yazilir()
    {
        var path = Path.Combine(Path.GetTempPath(), "onda-csv-" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            OndaCsv.WriteFile(path, new OndaTable(new[] { "Şehir" }, new List<object?[]> { new object?[] { "İzmir" } }));
            var raw = File.ReadAllBytes(path);
            Assert.Equal(0xEF, raw[0]);
            var t = OndaCsv.ReadFile(path);
            Assert.Equal("Şehir", t.Headers[0]);
            Assert.Equal("İzmir", t.Rows[0][0]);
        }
        finally { File.Delete(path); }
    }
}
