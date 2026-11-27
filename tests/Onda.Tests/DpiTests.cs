using Xunit;

namespace Onda.Tests;

/// <summary>DPI ölçekleme mantığı (saf yardımcılar; gerçek ekran DPI'ı gerekmez).</summary>
public class DpiTests
{
    [Theory]
    [InlineData(38, 96, 38)]
    [InlineData(38, 144, 57)]
    [InlineData(38, 192, 76)]
    [InlineData(42, 120, 53)]
    [InlineData(0, 144, 0)]
    [InlineData(1, 144, 2)]
    public void ScaleFor_RoundsLogicalPixels(int px, int dpi, int expected)
        => Assert.Equal(expected, OndaDpi.ScaleFor(px, dpi));

    [Fact]
    public void ScaleFor_Float_And_Size()
    {
        Assert.Equal(3f, OndaDpi.ScaleFor(2f, 144), 3);
        Assert.Equal(new Size(180, 54), OndaDpi.ScaleFor(new Size(120, 36), 144));
    }

    [Theory]
    [InlineData(96)]
    [InlineData(144)]
    [InlineData(192)]
    public void Unscale_IsInverseOfScale(int dpi)
    {
        foreach (int px in new[] { 10, 38, 100, 600 })
            Assert.Equal(px, OndaDpi.Unscale(OndaDpi.ScaleFor(px, dpi), dpi));
    }

    [Fact]
    public void GridRowHeight_Is1p5xAt144Dpi()
    {
        Assert.Equal(38, OndaGrid.RowHeightFor(38, 96));
        Assert.Equal(57, OndaGrid.RowHeightFor(38, 144));
        Assert.Equal(76, OndaGrid.RowHeightFor(38, 192));
    }

    [Fact]
    public void GridPreferredHeight_ScalesWithDpi()
    {
        var g = new OndaGrid { ShowFilterRow = false, ShowFooter = false, ShowBorder = false };
        g.Columns.Add(new OndaGridColumn("A", "A"));
        g.DataSource = new List<string> { "x", "y", "z" };
        int h96 = g.PreferredHeightFor(3, 96), h144 = g.PreferredHeightFor(3, 144);
        Assert.Equal(g.PreferredHeightFor(3), h96); // testte süreç DPI'ı 96
        Assert.Equal(h96 * 3 / 2, h144);
    }

    [Fact]
    public void Controls_At96Dpi_KeepLogicalSizes()
    {
        // test sürecinde DeviceDpi = 96: mantıksal değerler aynen cihaz pikseli
        Assert.Equal(96, new OndaButton().DeviceDpi);
        Assert.Equal(new Size(120, 36), new OndaButton().Size);
        Assert.Equal(36, new OndaButton { ButtonSize = OndaButtonSize.Medium }.Height);
        Assert.Equal(44, new OndaToolbar().Height);
    }
}
