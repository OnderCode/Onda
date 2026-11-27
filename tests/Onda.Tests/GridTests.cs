using System.Data;
using System.Globalization;
using Xunit;

namespace Onda.Tests;

public sealed class Urun
{
    public string Ad { get; set; } = "";
    public string Sehir { get; set; } = "";
    public decimal Fiyat { get; set; }
    public int Stok { get; set; }
}

/// <summary>Grid'in veri tarafı: filtre satırı, arama, sıralama, toplamlar, düzenleme takibi. Çizim test edilmez.</summary>
public class GridTests
{
    public GridTests()
    {
        // Sayı biçimi (12,5 / 1.250,00) bu kültüre göre; testler hangi makinede koşarsa koşsun aynı sonuç
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static readonly List<Urun> Data =
    [
        new() { Ad = "Işıklı kalem", Sehir = "İstanbul", Fiyat = 12.5m, Stok = 40 },
        new() { Ad = "Defter", Sehir = "İzmir", Fiyat = 45m, Stok = 0 },
        new() { Ad = "Çanta", Sehir = "Ankara", Fiyat = 1250m, Stok = 7 },
        new() { Ad = "Silgi", Sehir = "Şanlıurfa", Fiyat = 3m, Stok = 120 },
        new() { Ad = "Ölçü cetveli", Sehir = "Bursa", Fiyat = 20m, Stok = 15 },
    ];

    static (OndaGrid grid, OndaGridColumn ad, OndaGridColumn sehir, OndaGridColumn fiyat, OndaGridColumn stok) Make()
    {
        var g = new OndaGrid();
        OndaGridColumn ad, sehir, fiyat, stok;
        g.Columns.Add(ad = new OndaGridColumn("Ad", "Ürün"));
        g.Columns.Add(sehir = new OndaGridColumn("Sehir", "Şehir"));
        g.Columns.Add(fiyat = new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Money) { ShowTotal = true });
        g.Columns.Add(stok = new OndaGridColumn("Stok", "Stok", 80, OndaColumnKind.Number));
        g.DataSource = Data.ToList();
        return (g, ad, sehir, fiyat, stok);
    }

    [Theory]
    [InlineData("Işık", "ışık")]
    [InlineData("İSTANBUL", "istanbul")]
    [InlineData("ŞĞÜÖÇ", "sguoc")]
    public void Fold_IsTurkishAware_AndKeepsLength(string input, string expected)
    {
        Assert.Equal(expected.Length, OndaGrid.Fold(input).Length);
        Assert.Equal(OndaGrid.Fold(expected), OndaGrid.Fold(input));
    }

    [Fact]
    public void LoadsAllRows()
    {
        var (g, _, _, _, _) = Make();
        Assert.Equal(5, g.RowCount);
        Assert.Equal(5, g.TotalCount);
    }

    [Theory]
    [InlineData(">100", 1)]
    [InlineData(">=20", 3)]
    [InlineData("<10", 1)]
    [InlineData("<>45", 4)]
    [InlineData("=12,5", 1)]
    public void NumericFilterExpressions(string filter, int expected)
    {
        var (g, _, _, fiyat, _) = Make();
        fiyat.FilterText = filter;
        g.ApplyView();
        Assert.Equal(expected, g.RowCount);
    }

    [Fact]
    public void TextFilter_IgnoresTurkishCaseAndAccents()
    {
        var (g, _, sehir, _, _) = Make();
        sehir.FilterText = "sanli";            // "Şanlıurfa"
        g.ApplyView();
        Assert.Single(g.VisibleRows);
        Assert.Equal("Silgi", ((Urun)g.VisibleRows[0]).Ad);
    }

    [Fact]
    public void Search_AllWordsMustMatch_AcrossColumns()
    {
        var (g, _, _, _, _) = Make();
        g.SearchText = "kalem istanbul";
        Assert.Single(g.VisibleRows);
        g.SearchText = "kalem ankara";
        Assert.Empty(g.VisibleRows);
    }

    [Fact]
    public void ClearFilters_RestoresEverything()
    {
        var (g, ad, _, _, _) = Make();
        ad.FilterText = "defter";
        g.SearchText = "izmir";
        g.ApplyView();
        Assert.Equal(1, g.RowCount);
        g.ClearFilters();
        Assert.Equal(5, g.RowCount);
    }

    [Fact]
    public void Sort_ByNumberAscendingAndDescending()
    {
        var (g, _, _, fiyat, _) = Make();
        g.Sort(fiyat);
        Assert.Equal(new[] { 3m, 12.5m, 20m, 45m, 1250m }, g.VisibleRows.Cast<Urun>().Select(u => u.Fiyat));
        g.Sort(fiyat, descending: true);
        Assert.Equal(1250m, ((Urun)g.VisibleRows[0]).Fiyat);
    }

    [Fact]
    public void Sum_UsesOnlyVisibleRows()
    {
        var (g, _, _, fiyat, stok) = Make();
        Assert.Equal(1330.5, g.Sum(fiyat), 3);
        stok.FilterText = ">0";
        g.ApplyView();
        Assert.Equal(1285.5, g.Sum(fiyat), 3);
    }

    [Fact]
    public void WorksWithDataTable()
    {
        var t = new DataTable();
        t.Columns.Add("Ad", typeof(string));
        t.Columns.Add("Stok", typeof(int));
        t.Rows.Add("Kalem", 5);
        t.Rows.Add("Defter", 0);
        var g = new OndaGrid();
        var stok = new OndaGridColumn("Stok", "Stok", 80, OndaColumnKind.Number);
        g.Columns.Add(new OndaGridColumn("Ad", "Ad"));
        g.Columns.Add(stok);
        g.DataSource = t;
        Assert.Equal(2, g.RowCount);
        stok.FilterText = ">0";
        g.ApplyView();
        Assert.Equal(1, g.RowCount);
    }

    [Fact]
    public void GetText_FormatsMoney()
    {
        var (g, _, _, fiyat, _) = Make();
        Assert.Contains("1.250,00", g.GetText(fiyat, Data[2]));
    }

    [Fact]
    public void NewGrid_HasNoChanges()
    {
        var (g, _, _, _, _) = Make();
        Assert.False(g.HasChanges);
        Assert.Equal(0, g.ChangeCount);
    }
}
