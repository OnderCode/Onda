using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Onda.Core veri motoru: arayüz açmadan filtre, arama, sıralama ve toplam.</summary>
public class DataViewTests
{
    sealed record Satir(string Ad, string Sehir, decimal? Tutar, int Adet);

    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    static OndaDataView<Satir, string> View()
    {
        var v = new OndaDataView<Satir, string>(
            (s, c) => c switch { "Ad" => s.Ad, "Sehir" => s.Sehir, "Tutar" => s.Tutar, _ => s.Adet },
            (s, c) => c switch { "Ad" => s.Ad, "Sehir" => s.Sehir, "Tutar" => s.Tutar?.ToString("N2", Tr) ?? "", _ => s.Adet.ToString(Tr) })
        { Culture = Tr, SearchColumns = new[] { "Ad", "Sehir" } };
        v.SetSource(new[]
        {
            new Satir("Kalem", "İstanbul", 1250.50m, 3),
            new Satir("Defter", "Ankara", 80m, 10),
            new Satir("Işıklı kalem", "İzmir", null, 1),
            new Satir("Silgi", "İstanbul", 0m, 7),
        });
        return v;
    }

    static string[] Names(IReadOnlyList<Satir> rows) => rows.Select(r => r.Ad).ToArray();

    [Fact]
    public void NoCriteria_KeepsSourceOrder()
        => Assert.Equal(new[] { "Kalem", "Defter", "Işıklı kalem", "Silgi" }, Names(View().Refresh()));

    [Fact]
    public void NumericFilter_UsesCultureAndSkipsEmpty()
    {
        var v = View();
        v.SetFilter("Tutar", ">1.000", numeric: true);
        Assert.Equal(new[] { "Kalem" }, Names(v.Refresh()));
        v.SetFilter("Tutar", "<>0", numeric: true);
        Assert.Equal(new[] { "Kalem", "Defter" }, Names(v.Refresh()));
    }

    [Fact]
    public void TextFilter_IsTurkishInsensitive_AndReplacesPrevious()
    {
        var v = View();
        v.SetFilter("Sehir", "IST");
        Assert.Equal(new[] { "Kalem", "Silgi" }, Names(v.Refresh()));
        v.SetFilter("Sehir", "");
        Assert.Equal(0, v.FilterCount);
        Assert.Equal(4, v.Refresh().Count);
    }

    [Fact]
    public void NonNumericExpression_OnNumericColumn_FallsBackToText()
    {
        var v = View();
        v.SetFilter("Tutar", "250", numeric: true);
        Assert.Equal(new[] { "Kalem" }, Names(v.Refresh()));
    }

    [Fact]
    public void Search_EveryWordInSomeColumn_NotAcrossColumns()
    {
        var v = View();
        v.SearchText = "kalem izmir";
        Assert.Equal(new[] { "Işıklı kalem" }, Names(v.Refresh()));
        v.SearchText = "kalemist";   // "Kalem" + "İstanbul" birleşimi eşleşmemeli
        Assert.Empty(v.Refresh());
    }

    [Fact]
    public void Sort_NullsFirst_StableAndDescending()
    {
        var v = View();
        v.Sort("Tutar");
        Assert.Equal(new[] { "Işıklı kalem", "Silgi", "Defter", "Kalem" }, Names(v.Refresh()));
        v.Sort("Tutar", descending: true);
        Assert.Equal(new[] { "Kalem", "Defter", "Silgi", "Işıklı kalem" }, Names(v.Refresh()));
        v.Sort("Sehir");
        Assert.Equal(new[] { "Defter", "Kalem", "Silgi", "Işıklı kalem" }, Names(v.Refresh()));   // eşitler kaynak sırasında
        v.Sort(null);
        Assert.Equal(new[] { "Kalem", "Defter", "Işıklı kalem", "Silgi" }, Names(v.Refresh()));
    }

    [Fact]
    public void Sums_FollowTheVisibleRows()
    {
        var v = View();
        v.Refresh();
        Assert.Equal(1330.50m, v.SumDecimal("Tutar"));
        Assert.Equal(21, v.Sum("Adet"));
        v.SetFilter("Sehir", "istanbul");
        v.Refresh();
        Assert.Equal(1250.50m, v.SumDecimal("Tutar"));
    }

    [Theory]
    [InlineData(5, 5.5, -1)]          // int ile double sayı olarak
    [InlineData(null, 0, -1)]         // boş önce
    [InlineData("ılık", "Ilık", 0)]   // Türkçe büyük/küçük duyarsız
    public void Compare_Rules(object? a, object? b, int expected)
        => Assert.Equal(expected, Math.Sign(OndaValues.Compare(a, b, Tr)));

    [Fact]
    public void ToNumber_RejectsNonNumbers()
    {
        Assert.Null(OndaValues.ToNumber("12"));
        Assert.Null(OndaValues.ToNumber('a'));
        Assert.Null(OndaValues.ToNumber(DayOfWeek.Monday));
        Assert.Equal(12.5, OndaValues.ToNumber(12.5m));
        Assert.Null(OndaValues.ToDecimal(double.NaN));
        Assert.Null(OndaValues.ToDecimal(float.MaxValue));
    }
}
