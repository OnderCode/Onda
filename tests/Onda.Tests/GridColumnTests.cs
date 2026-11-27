using Xunit;

namespace Onda.Tests;

/// <summary>Sabit kolonlar ve kolon sürükleyerek sıralama: geometri ve sıra mantığı.</summary>
public class GridColumnTests
{
    static (OndaGrid g, OndaGridColumn a, OndaGridColumn b, OndaGridColumn c, OndaGridColumn d) Make(int frozen)
    {
        var g = new OndaGrid { ShowFooter = false };
        OndaGridColumn a, b, c, d;
        g.Columns.Add(a = new OndaGridColumn("Ad", "Ürün", 100));
        g.Columns.Add(b = new OndaGridColumn("Sehir", "Şehir", 100));
        g.Columns.Add(c = new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Money));
        g.Columns.Add(d = new OndaGridColumn("Stok", "Stok", 100, OndaColumnKind.Number));
        g.FrozenColumnCount = frozen;
        g.DataSource = new List<Urun> { new() { Ad = "Defter", Sehir = "İzmir", Fiyat = 45m, Stok = 3 } };
        g.SetBounds(0, 0, 250, 300); // toplam 400 > 250: yatay kaydırma var
        return (g, a, b, c, d);
    }

    [Fact]
    public void FrozenColumn_StaysPut_WhenScrolled()
    {
        var (g, a, b, _, _) = Make(1);
        Assert.Equal(1, g.FrozenCount);
        Assert.Equal(100, g.FrozenWidth);
        g.SetScrollX(60);
        Assert.Equal(0, g.ColumnRect(a).X);
        Assert.Equal(40, g.ColumnRect(b).X); // 100 - 60
        Assert.Same(a, g.ColumnAt(10));
        Assert.Same(a, g.ColumnAt(99));
        Assert.Same(b, g.ColumnAt(100));
    }

    [Fact]
    public void ScrollingColumn_UnderFrozenArea_IsNotHit()
    {
        var (g, a, b, c, _) = Make(1);
        g.SetScrollX(150); // b: x=-50..50 (sabit alanın altında), c: 50..150
        Assert.Same(a, g.ColumnAt(60));  // sabit kolon
        Assert.Same(c, g.ColumnAt(120)); // b'nin görünen kısmı 100'den başlar -> c
        Assert.NotSame(b, g.ColumnAt(30));
    }

    [Fact]
    public void FrozenWidth_IsCapped_ToHalfOfGrid()
    {
        var (g, _, _, _, _) = Make(3); // 300 > 125
        Assert.Equal(1, g.FrozenCount);
        Assert.Equal(100, g.FrozenWidth);
    }

    [Fact]
    public void NoFrozen_BehavesLikeBefore()
    {
        var (g, a, b, _, _) = Make(0);
        g.SetScrollX(30);
        Assert.Equal(-30, g.ColumnRect(a).X);
        Assert.Equal(70, g.ColumnRect(b).X);
        Assert.Same(a, g.ColumnAt(10));
    }

    [Fact]
    public void MoveColumn_ReordersColumnsList_AndRaisesEvent()
    {
        var (g, a, b, c, d) = Make(0);
        int raised = 0;
        g.ColumnsReordered += (_, _) => raised++;
        Assert.True(g.MoveColumn(0, 2));
        Assert.Equal(new[] { b, c, a, d }, g.Columns);
        Assert.True(g.MoveColumn(3, 0));
        Assert.Equal(new[] { d, b, c, a }, g.Columns);
        Assert.False(g.MoveColumn(1, 1));
        Assert.Equal(2, raised);
    }

    [Fact]
    public void MoveColumn_SkipsHiddenColumns()
    {
        var (g, a, b, c, d) = Make(0);
        b.Visible = false;
        Assert.True(g.MoveColumn(0, 1)); // görünür: a,c,d -> c,a,d
        Assert.Equal(new[] { c, a, d }, g.Columns.Where(x => x.Visible).ToArray());
    }

    [Fact]
    public void MoveColumn_AcrossFrozenBoundary_IsRejected()
    {
        var (g, a, b, c, d) = Make(1);
        Assert.False(g.MoveColumn(0, 2));
        Assert.False(g.MoveColumn(2, 0));
        Assert.Equal(new[] { a, b, c, d }, g.Columns);
        Assert.True(g.MoveColumn(1, 3)); // kayan kolonlar kendi aralarında
        Assert.Equal(new[] { a, c, d, b }, g.Columns);
    }

    [Fact]
    public void DropIndex_IsClampedToSameZone()
    {
        var (g, _, _, _, _) = Make(1);
        Assert.Equal(1, g.DropIndexAt(10, 2));  // kayan kolon sabit alana bırakılamaz
        Assert.Equal(0, g.DropIndexAt(200, 0)); // sabit kolon kayan alana geçemez
        Assert.Equal(2, g.DropIndexAt(240, 1)); // x=240 üçüncü kolonun üstünde
    }
}

