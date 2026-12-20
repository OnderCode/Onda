using System.IO.Compression;
using System.Text;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaXlsxReader: testte ZipArchive ile üretilen küçük bir çalışma kitabı üzerinden.</summary>
public class XlsxReaderTests
{
    const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    static byte[] Build(bool date1904 = false)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Add(string name, string xml)
            {
                var e = zip.CreateEntry(name);
                using var s = e.Open();
                var b = new UTF8Encoding(false).GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
                s.Write(b, 0, b.Length);
            }

            Add("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"xml\" ContentType=\"application/xml\"/></Types>");
            Add("xl/workbook.xml",
                $"<workbook xmlns=\"{Main}\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                (date1904 ? "<workbookPr date1904=\"1\"/>" : "") +
                "<sheets><sheet name=\"Ürünler\" sheetId=\"1\" r:id=\"rId1\"/><sheet name=\"Boş\" sheetId=\"2\" r:id=\"rId2\"/></sheets></workbook>");
            Add("xl/_rels/workbook.xml.rels",
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"worksheet\" Target=\"/xl/worksheets/sheet2.xml\"/></Relationships>");
            Add("xl/sharedStrings.xml",
                $"<sst xmlns=\"{Main}\" count=\"6\" uniqueCount=\"6\">" +
                "<si><t>Ad</t></si><si><t>Fiyat</t></si><si><t>Tarih</t></si><si><t>Aktif</t></si>" +
                "<si><r><t>Çay</t></r><r><t xml:space=\"preserve\"> (kutu)</t></r></si><si><t>x</t></si></sst>");
            Add("xl/styles.xml",
                $"<styleSheet xmlns=\"{Main}\"><numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"dd/mm/yyyy\"/></numFmts>" +
                "<cellXfs count=\"3\"><xf numFmtId=\"0\"/><xf numFmtId=\"14\"/><xf numFmtId=\"164\"/></cellXfs></styleSheet>");
            Add("xl/worksheets/sheet1.xml",
                $"<worksheet xmlns=\"{Main}\"><sheetData>" +
                "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\" t=\"s\"><v>1</v></c><c r=\"C1\" t=\"s\"><v>2</v></c><c r=\"D1\" t=\"s\"><v>3</v></c></row>" +
                "<row r=\"2\"><c r=\"A2\" t=\"s\"><v>4</v></c><c r=\"B2\"><v>12.5</v></c><c r=\"C2\" s=\"1\"><v>45000</v></c><c r=\"D2\" t=\"b\"><v>1</v></c></row>" +
                "<row r=\"3\"><c r=\"A3\" t=\"inlineStr\"><is><t>Şeker</t></is></c><c r=\"C3\" s=\"2\"><v>45292</v></c><c r=\"D3\" t=\"b\"><v>0</v></c><c r=\"F3\"><v>7</v></c></row>" +
                "<row r=\"5\"><c r=\"A5\" t=\"s\"><v>5</v></c><c r=\"B5\" s=\"0\"><v>3</v></c></row>" +
                "</sheetData></worksheet>");
            Add("xl/worksheets/sheet2.xml", $"<worksheet xmlns=\"{Main}\"><sheetData/></worksheet>");
        }
        return ms.ToArray();
    }

    static OndaXlsxReader Open(bool date1904 = false) => OndaXlsxReader.Open(new MemoryStream(Build(date1904)));

    [Fact]
    public void Sayfa_adlari_okunur()
    {
        using var r = Open();
        Assert.Equal(new[] { "Ürünler", "Boş" }, r.SheetNames);
    }

    [Fact]
    public void Baslik_sayi_tarih_bool_ve_bos_hucreler()
    {
        using var r = Open();
        var t = r.ReadSheet();
        Assert.Equal("Ad", t.Headers[0]);
        Assert.Equal("Tarih", t.Headers[2]);
        Assert.Equal(4, t.Rows.Count);                  // 2, 3, boş 4 ve 5. satırlar
        Assert.Equal("Çay (kutu)", t.Rows[0][0]);       // zengin metin parçaları birleşir
        Assert.Equal(12.5, t.Rows[0][1]);
        Assert.Equal(new DateTime(2023, 3, 15), t.Rows[0][2]);   // yerleşik 14 numaralı biçim
        Assert.Equal(true, t.Rows[0][3]);
        Assert.Equal("Şeker", t.Rows[1][0]);            // satır içi metin
        Assert.Null(t.Rows[1][1]);                      // boş hücre
        Assert.Equal(new DateTime(2024, 1, 1), t.Rows[1][2]);    // özel biçim dd/mm/yyyy
        Assert.Equal(false, t.Rows[1][3]);
    }

    [Fact]
    public void Basliktan_genis_satir_sutun_ekler_bos_satir_atlanmaz()
    {
        using var r = Open();
        var t = r.ReadSheet();
        Assert.Equal(6, t.ColumnCount);                 // F3 hücresi altıncı sütun
        Assert.Equal(7.0, t.Rows[1][5]);
        Assert.All(t.Rows[2], c => Assert.Null(c));     // 4. satır yok
        Assert.Equal("x", t.Rows[3][0]);
        Assert.Equal(3.0, t.Rows[3][1]);
        Assert.StartsWith("Sütun", t.Headers[4]);
    }

    [Fact]
    public void Ad_ve_sinir_ile_okuma()
    {
        using var r = Open();
        Assert.Equal(2, r.ReadSheet("ÜRÜNLER", 2).Rows.Count);
        var empty = r.ReadSheet("Boş");
        Assert.Empty(empty.Rows);
        Assert.Throws<ArgumentException>(() => r.ReadSheet("yok"));
        Assert.Throws<ArgumentOutOfRangeException>(() => r.ReadSheet(5));
    }

    [Fact]
    public void Tarih_1904_sistemi()
    {
        using var r = Open(date1904: true);
        var t = r.ReadSheet();
        Assert.Equal(new DateTime(2023, 3, 15).AddDays(1462), t.Rows[0][2]);
    }

    [Theory]
    [InlineData("dd/mm/yyyy", true)]
    [InlineData("hh:mm:ss", true)]
    [InlineData("[$-F800]dddd, mmmm dd, yyyy", true)]
    [InlineData("General", false)]
    [InlineData("0.00", false)]
    [InlineData("0.00E+00", false)]
    [InlineData("#,##0.00 \"d\"", false)]
    [InlineData("[Red]0.00", false)]
    public void Tarih_bicimi_algilama(string code, bool expected) => Assert.Equal(expected, OndaXlsxReader.IsDateFormat(code));

    [Fact]
    public void Gecersiz_dosya_hata_verir()
    {
        Assert.ThrowsAny<Exception>(() => OndaXlsxReader.Open(new MemoryStream(new byte[] { 1, 2, 3, 4 })));
    }
}
