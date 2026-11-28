using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Onda.Core: arama, filtre ifadesi ve biçimler. WinForms ve Web grid'i aynı kuralları kullanır.</summary>
public class TextTests
{
    [Theory]
    [InlineData("IŞIK", "isik")]
    [InlineData("İstanbul", "istanbul")]
    [InlineData("ÇAĞLAYAN", "caglayan")]
    [InlineData("Gözlükçü", "gozlukcu")]
    [InlineData("kâğıt", "kagit")]
    [InlineData("", "")]
    public void Fold(string input, string expected)
    {
        Assert.Equal(expected, OndaText.Fold(input));
        Assert.Equal(input.Length, OndaText.Fold(input).Length);   // vurgulama konumları için şart
    }

    [Fact]
    public void Fold_Null_IsEmpty() => Assert.Equal("", OndaText.Fold(null));

    [Fact]
    public void Words_SplitsAndFolds() =>
        Assert.Equal(new[] { "isik", "kalem" }, OndaText.Words("  IŞIK   Kalem "));

    [Fact]
    public void MatchesAll_EachWordInSomeColumn()
    {
        var cols = new[] { "Işıklı kalem", "İstanbul" };
        Assert.True(OndaText.MatchesAll(OndaText.Words("kalem istanbul"), cols));
        Assert.False(OndaText.MatchesAll(OndaText.Words("kalem ankara"), cols));
        Assert.True(OndaText.MatchesAll(OndaText.Words(""), cols));
    }

    [Fact]
    public void MatchesAll_DoesNotMatchAcrossColumnBoundary()
    {
        // "kalem" + "istanbul" yan yana yazılınca oluşan "m i" kelimesi eşleşme sayılmaz
        Assert.False(OndaText.MatchesAll(new[] { "mi" }, new[] { "kalem", "istanbul" }));
    }

    [Fact]
    public void Highlights_MergesOverlapsAndKeepsOriginalPositions()
    {
        var h = OndaText.Highlights("Işıklı ışık", OndaText.Words("ışık şık"));
        Assert.Equal(new[] { (0, 4), (7, 4) }, h);
    }

    [Fact]
    public void Highlights_NoWords_IsEmpty() => Assert.Empty(OndaText.Highlights("metin", new string[0]));
}

public class FilterTests
{
    static readonly CultureInfo Tr = new("tr-TR");

    [Theory]
    [InlineData(">1000", OndaCompare.Greater, 1000)]
    [InlineData(" >= 20 ", OndaCompare.GreaterOrEqual, 20)]
    [InlineData("<0", OndaCompare.Less, 0)]
    [InlineData("<=-5", OndaCompare.LessOrEqual, -5)]
    [InlineData("<>0", OndaCompare.NotEqual, 0)]
    [InlineData("=12,5", OndaCompare.Equal, 12.5)]
    [InlineData("=1.250,75", OndaCompare.Equal, 1250.75)]
    public void Parses(string text, OndaCompare op, double value)
    {
        Assert.True(OndaFilter.TryParseNumber(text, Tr, out var f));
        Assert.Equal(op, f.Op);
        Assert.Equal(value, f.Value, 6);
    }

    [Theory]
    [InlineData("1000")]      // işaretsiz sayı metin araması olarak kalır
    [InlineData(">abc")]
    [InlineData("")]
    [InlineData(null)]
    public void NotANumberFilter(string? text) => Assert.False(OndaFilter.TryParseNumber(text, Tr, out _));

    [Fact]
    public void Matches()
    {
        OndaFilter.TryParseNumber(">100", Tr, out var gt);
        Assert.True(gt.Matches(100.5));
        Assert.False(gt.Matches(100));
        Assert.False(gt.Matches(null));   // boş değer hiçbir sayısal filtreye uymaz

        OndaFilter.TryParseNumber("<>0", Tr, out var ne);
        Assert.True(ne.Matches(3));
        Assert.False(ne.Matches(0));
    }

    [Fact]
    public void ToString_IsReadable()
    {
        OndaFilter.TryParseNumber(">=1.000", Tr, out var f);
        Assert.Equal(">=1000", f.ToString());
    }
}

public class FormatTests
{
    [Fact] public void Money() => Assert.Equal("1.250,50 ₺", OndaFormat.Money(1250.5m));
    [Fact] public void MoneyShort_Millions() => Assert.Equal("1,25 Mn ₺", OndaFormat.MoneyShort(1_250_000m));
    [Fact] public void MoneyShort_Thousands() => Assert.Equal("45,3 B ₺", OndaFormat.MoneyShort(45_300m));
    [Fact] public void MoneyShort_Small() => Assert.Equal("9.500 ₺", OndaFormat.MoneyShort(9_500m));
    [Fact] public void Percent() => Assert.Equal("%16", OndaFormat.Percent(0.162));
    [Fact] public void Date() => Assert.Equal("05.03.2026", OndaFormat.Date(new DateTime(2026, 3, 5)));
#if NET6_0_OR_GREATER
    [Fact] public void DayLong() => Assert.Equal("5 Mart Perşembe", OndaFormat.DayLong(new DateOnly(2026, 3, 5)));
#endif

    [Theory]
    [InlineData("Abdurrahman Önder", "AÖ")]
    [InlineData("ilker", "İ")]
    [InlineData("  ", "?")]
    [InlineData(null, "?")]
    public void Initials(string? name, string expected) => Assert.Equal(expected, OndaFormat.Initials(name));
}
