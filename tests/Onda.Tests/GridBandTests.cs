using Xunit;

namespace Onda.Tests;

/// <summary>Bant başlıkları ve birleşik hücreler.</summary>
public class GridBandTests
{
    sealed class Kayit { public string Il { get; set; } = ""; public string Ilce { get; set; } = ""; public int Adet { get; set; } }

    static OndaGrid Make(string band = "Adres", bool merge = true, int frozen = 0)
    {
        var g = new OndaGrid { ShowFooter = false, ShowFilterRow = false, FrozenColumnCount = frozen };
        g.Columns.Add(new OndaGridColumn("Il", "İl", 100) { Band = band, MergeCells = merge });
        g.Columns.Add(new OndaGridColumn("Ilce", "İlçe", 100) { Band = band, MergeCells = merge });
        g.Columns.Add(new OndaGridColumn("Adet", "Adet", 100, OndaColumnKind.Number));
        g.DataSource = new List<Kayit>
        {
            new() { Il = "Bolu", Ilce = "Gerede", Adet = 1 },
            new() { Il = "Bolu", Ilce = "Merkez", Adet = 1 },
            new() { Il = "Bolu", Ilce = "Merkez", Adet = 1 },
            new() { Il = "Düzce", Ilce = "Merkez", Adet = 1 },
            new() { Il = "Düzce", Ilce = "Merkez", Adet = 1 },
        };
        g.SetBounds(0, 0, 400, 400);
        return g;
    }

    [Fact]
    public void Band_BasligiYukseltir_VeYanYanaKolonlariKaplar()
    {
        using var plain = Make(band: "");
        using var g = Make();
        Assert.Equal(plain.DataTopPx + 30, g.DataTopPx);
        Assert.Equal(plain.PreferredHeightFor(3) + 30, g.PreferredHeightFor(3));
        var b = Assert.Single(g.BandRects());
        Assert.Equal(("Adres", new Rectangle(0, 0, 200, 30)), (b.text, b.r));
        Assert.True(g.InBand(new Point(50, 10)));
        Assert.False(g.InBand(new Point(50, 40)));   // kolonun kendi başlığı
        Assert.False(g.InBand(new Point(250, 10)));  // bantsız kolon
    }

    [Fact]
    public void Band_AradaKolonVarsa_VeSabitSinirdaBolunur()
    {
        using var g = Make();
        g.MoveColumn(2, 1);
        Assert.Equal(2, g.BandRects().Count);
        using var f = Make(frozen: 1);
        Assert.Equal(new[] { true, false }, f.BandRects().Select(x => x.frozen));
    }

    [Fact]
    public void Birlesik_SoldakiKolonunSiniriniAsmaz()
    {
        using var g = Make();
        var runs = g.MergeRuns(0, 5).Select(r => (r.col.Field, r.first, r.count));
        Assert.Equal(new[] { ("Il", 0, 3), ("Il", 3, 2), ("Ilce", 1, 2), ("Ilce", 3, 2) }, runs);
    }

    [Fact]
    public void Birlesik_KapaliykenYok_VeYalnizIstenenAralikTaranir()
    {
        using var off = Make(merge: false);
        Assert.Empty(off.MergeRuns(0, 5));
        using var g = Make();
        Assert.Equal(("Il", 1, 2), g.MergeRuns(1, 3).Select(r => (r.col.Field, r.first, r.count)).First());
    }

    [Fact]
    public void Birlesik_DegistirilenHucreAyriKalir()
    {
        using var g = Make();
        g.AllowEdit = true;
        var item = ((List<Kayit>)g.DataSource!)[1];
        g.TestSetCell(item, g.Columns[0], "Ankara");
        Assert.DoesNotContain(g.MergeRuns(0, 5), r => r.col.Field == "Il" && r.first <= 1 && r.first + r.count > 1);
    }

    [Theory]
    [InlineData(RightToLeft.No)]
    [InlineData(RightToLeft.Yes)]
    public void Cizim_HataVermez(RightToLeft rtl)
    {
        using var g = Make(frozen: 1);
        g.RightToLeft = rtl;
        g.SelectedIndex = 1;
        using var bmp = new Bitmap(400, 400);
        g.DrawToBitmap(bmp, new Rectangle(0, 0, 400, 400));
        // birleşik "Bolu" hücresinin içindeki satır çizgisi örtülmüş, yandaki kolonda duruyor olmalı
        int y = g.DataTopPx + g.RowPx - 1, x = rtl == RightToLeft.Yes ? 400 - 92 : 92;
        Assert.Equal(bmp.GetPixel(x, y - 3).ToArgb(), bmp.GetPixel(x, y).ToArgb());
    }
}
