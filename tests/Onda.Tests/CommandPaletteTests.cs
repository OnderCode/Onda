using Xunit;

namespace Onda.Tests;

/// <summary>Komut paleti arama mantığı (arayüz açılmaz).</summary>
public class CommandPaletteTests
{
    static List<OndaCommand> Sample() =>
    [
        new("Müşteriler sayfası", null, "Sayfalar"),
        new("Ürünler sayfası", null, "Sayfalar") { Keywords = "stok depo" },
        new("Işık Elektrik A.Ş.", null, "Kayıtlar"),
        new("Yeni müşteri", null, "Eylemler"),
        new("Koyu temaya geç", null, "Eylemler"),
        new("Yeni sayfa ekle", null, "Eylemler"),
    ];

    [Fact]
    public void Turkish_folding_finds_dotless_and_dotted()
    {
        var r = OndaCommandPalette.Search(Sample(), "isik");
        Assert.Single(r);
        Assert.Equal("Işık Elektrik A.Ş.", r[0].Command.Text);
    }

    [Fact]
    public void Prefix_matches_come_first_within_group_and_group_order_is_kept()
    {
        var r = OndaCommandPalette.Search(Sample(), "sayfa");
        // Sayfalar grubu önce (komut listesindeki ilk görünüş), sonra Eylemler
        Assert.Equal(new[] { "Sayfalar", "Sayfalar", "Eylemler" }, r.Select(x => x.Group));
        Assert.Equal("Yeni sayfa ekle", r[2].Command.Text);

        var r2 = OndaCommandPalette.Search(Sample(), "yeni");
        Assert.Equal("Yeni müşteri", r2[0].Command.Text);
    }

    [Fact]
    public void Starts_with_ranks_before_contains()
    {
        var list = new List<OndaCommand> { new("Toplu müşteri", null, "A"), new("Müşteri kartı", null, "A") };
        var r = OndaCommandPalette.Search(list, "müşteri");
        Assert.Equal("Müşteri kartı", r[0].Command.Text);
    }

    [Fact]
    public void Keywords_and_group_are_searched_and_all_words_must_match()
    {
        Assert.Equal("Ürünler sayfası", OndaCommandPalette.Search(Sample(), "depo")[0].Command.Text);
        Assert.Equal(3, OndaCommandPalette.Search(Sample(), "eylemler").Count);
        Assert.Single(OndaCommandPalette.Search(Sample(), "ürünler stok"));
        Assert.Empty(OndaCommandPalette.Search(Sample(), "ürünler koyu"));
    }

    [Fact]
    public void Empty_query_lists_recent_first_then_rest_without_duplicates()
    {
        var cmds = Sample();
        var recent = new[] { cmds[4], cmds[1] };
        var r = OndaCommandPalette.Search(cmds, "", recent, recentGroup: "Son kullanılanlar");
        Assert.Equal("Son kullanılanlar", r[0].Group);
        Assert.Equal(new[] { cmds[4], cmds[1] }, r.Take(2).Select(x => x.Command));
        Assert.Equal(cmds.Count, r.Count);
        Assert.Equal(cmds.Count, r.Select(x => x.Command).Distinct().Count());
    }

    [Fact]
    public void Recent_is_capped_at_five()
    {
        var cmds = Enumerable.Range(0, 10).Select(i => new OndaCommand($"Komut {i}", null, "G")).ToList();
        var r = OndaCommandPalette.Search(cmds, null, cmds, 50);
        Assert.Equal(5, r.Count(x => x.Group == "Son kullanılanlar"));
    }

    [Fact]
    public void MaxResults_limits_output()
    {
        var cmds = Enumerable.Range(0, 100).Select(i => new OndaCommand($"Kayıt {i}", null, "G")).ToList();
        Assert.Equal(50, OndaCommandPalette.Search(cmds, "kayıt").Count);
        Assert.Equal(7, OndaCommandPalette.Search(cmds, "kayıt", null, 7).Count);
        Assert.Equal(3, OndaCommandPalette.Search(cmds, "", null, 3).Count);
    }
}
