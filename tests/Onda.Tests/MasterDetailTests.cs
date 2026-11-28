#nullable enable
using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Ana-detay: aç/kapa, olaylar, filtrede korunma, kaynak değişimi, yer tutucu satırların isabet testi. Çizim test edilmez.</summary>
public class MasterDetailTests
{
    public MasterDetailTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static List<Urun> MakeData() =>
    [
        new() { Ad = "Defter", Sehir = "İzmir", Fiyat = 45m, Stok = 10 },
        new() { Ad = "Çanta", Sehir = "Ankara", Fiyat = 1250m, Stok = 7 },
        new() { Ad = "Silgi", Sehir = "Bursa", Fiyat = 3m, Stok = 120 },
        new() { Ad = "Kalem", Sehir = "İzmir", Fiyat = 12m, Stok = 40 },
    ];

    static (OndaGrid grid, List<Urun> data) Make(bool details = true)
    {
        var data = MakeData();
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Ad", "Ürün"));
        g.Columns.Add(new OndaGridColumn("Sehir", "Şehir"));
        g.Columns.Add(new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Money));
        if (details)
        {
            g.DetailSource = o => Enumerable.Range(1, ((Urun)o).Ad.Length % 3 + 2)
                .Select(i => new Urun { Ad = ((Urun)o).Ad + " #" + i, Fiyat = i * 10m, Stok = i }).ToList();
            g.DetailGridSetup = d =>
            {
                d.Columns.Add(new OndaGridColumn("Ad", "Kalem"));
                d.Columns.Add(new OndaGridColumn("Fiyat", "Tutar", 100, OndaColumnKind.Money) { ShowTotal = true });
            };
        }
        g.DataSource = data;
        return (g, data);
    }

    [Fact]
    public void ExpandCollapse_TogglesStateAndRaisesEvents()
    {
        var (g, data) = Make();
        var expanded = new List<object>();
        var collapsed = new List<object>();
        g.DetailExpanded += (_, e) => expanded.Add(e.Item);
        g.DetailCollapsed += (_, e) => collapsed.Add(e.Item);

        Assert.True(g.HasDetails);
        Assert.False(g.IsExpanded(data[1]));
        g.ExpandRow(data[1]);
        Assert.True(g.IsExpanded(data[1]));
        g.ExpandRow(data[1]); // ikinci çağrı etkisiz
        Assert.Single(expanded);
        Assert.Same(data[1], expanded[0]);

        g.ToggleRow(data[1]);
        Assert.False(g.IsExpanded(data[1]));
        Assert.Single(collapsed);

        g.ExpandRow(data[0]);
        g.ExpandRow(data[2]);
        g.CollapseAllDetails();
        Assert.False(g.IsExpanded(data[0]) || g.IsExpanded(data[2]));
        Assert.Equal(3, collapsed.Count);
        Assert.Equal(g.RowCount, g.RowSlotCount);
    }

    [Fact]
    public void Expand_AddsPlaceholderRowsAndInnerGrid()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);

        int owner = g.RowIndexOf(data[0]);
        int n = g.DetailRowsOf(data[0]);
        Assert.True(n >= 2);
        Assert.Equal(g.RowCount + n, g.RowSlotCount);
        for (int k = 1; k <= n; k++) Assert.True(g.IsDetailRow(owner + k));
        Assert.False(g.IsDetailRow(owner));
        Assert.False(g.IsDetailRow(owner + n + 1));
        Assert.Equal(1, g.RowIndexOf(data[1]) - owner - n); // sonraki ana satır yer tutuculardan hemen sonra

        var inner = g.DetailGridOf(data[0]);
        Assert.NotNull(inner);
        Assert.Contains(inner!, g.Controls.Cast<Control>());
        Assert.Equal(((Urun)data[0]).Ad.Length % 3 + 2, inner!.RowCount);
        Assert.Equal(2, inner.Columns.Count);            // DetailGridSetup uygulandı
        Assert.True(inner.ShowFooter);                    // toplam kolonu olduğu için alt çubuk açıldı
        Assert.True(inner.Height > 0 || inner.PreferredHeightFor(8) > 0);

        g.CollapseRow(data[0]);
        Assert.Null(g.DetailGridOf(data[0]));
        Assert.DoesNotContain(inner, g.Controls.Cast<Control>());
    }

    [Fact]
    public void ExpandedRows_SurviveFilterSortAndSearch()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);   // Defter / İzmir
        g.ExpandRow(data[1]);   // Çanta / Ankara

        g.Columns[1].FilterText = "izmir";
        g.ApplyView();
        Assert.Equal(2, g.RowCount); // Defter, Kalem
        Assert.True(g.IsExpanded(data[0]));
        Assert.True(g.IsExpanded(data[1])); // süzülmüş ama hâlâ açık
        Assert.Equal(g.RowCount + g.DetailRowsOf(data[0]), g.RowSlotCount); // Çanta görünmediği için yer tutucusu yok

        g.ClearFilters();
        Assert.Equal(g.RowCount + g.DetailRowsOf(data[0]) + g.DetailRowsOf(data[1]), g.RowSlotCount);

        g.Sort(g.Columns[0], true);
        Assert.True(g.IsExpanded(data[0]));
        int idx = g.RowIndexOf(data[0]);
        Assert.True(g.IsDetailRow(idx + 1));

        g.SearchText = "silgi";
        Assert.True(g.IsExpanded(data[0]));
        Assert.Equal(1, g.RowCount);
    }

    [Fact]
    public void DataSourceChange_CollapsesAll_AndRefreshDropsMissingItems()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);
        g.ExpandRow(data[2]);

        var removed = data[2];
        data.Remove(removed);
        g.RefreshData();
        Assert.True(g.IsExpanded(data[0]));
        Assert.False(g.IsExpanded(removed));
        Assert.Null(g.DetailGridOf(removed));

        var other = MakeData();
        g.DataSource = other;
        Assert.False(g.IsExpanded(data[0]));
        Assert.Equal(g.RowCount, g.RowSlotCount);
        Assert.Empty(g.Controls.OfType<OndaGrid>());
    }

    [Fact]
    public void HitTest_SeparatesDetailArea()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);
        int n = g.DetailRowsOf(data[0]);
        int top = g.DataTopPx, rowPx = g.RowPx;
        int owner = g.RowIndexOf(data[0]);

        Assert.Equal(owner, g.HitRow(top + owner * rowPx + 2));
        Assert.True(g.IsDetailRow(g.HitRow(top + (owner + 1) * rowPx + 2)));
        Assert.True(g.IsDetailRow(g.HitRow(top + (owner + n) * rowPx + 2)));
        Assert.False(g.IsDetailRow(g.HitRow(top + (owner + n + 1) * rowPx + 2)));
        Assert.Equal(g.RowIndexOf(data[1]), g.HitRow(top + (owner + n + 1) * rowPx + 2));
    }

    [Fact]
    public void Selection_SkipsDetailRows()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);
        g.SelectedIndex = 0;
        g.MoveSelection(1);
        Assert.Same(data[1], g.SelectedItem);
        g.MoveSelection(-1);
        Assert.Same(data[0], g.SelectedItem);

        g.SelectedIndex = g.RowIndexOf(data[0]) + 1; // yer tutucuya atama ana satıra gider
        Assert.Same(data[0], g.SelectedItem);

        g.ExpandRow(data[3]); // son satırın detayı: sondaki yer tutucular seçilemez
        g.SelectedIndex = g.RowSlotCount - 1;
        Assert.Same(data[3], g.SelectedItem);
    }

    [Fact]
    public void ArrowHit_OnlyInFirstColumnGutter()
    {
        var (g, _) = Make();
        int right = g.ArrowRight;
        Assert.True(g.ArrowHit(2));
        Assert.True(g.ArrowHit(right - 1));
        Assert.False(g.ArrowHit(right + 1));

        var (plain, _) = Make(details: false);
        Assert.False(plain.ArrowHit(2));
    }

    [Fact]
    public void Layout_PlacesInnerGridInsideDetailArea()
    {
        var (g, data) = Make();
        g.ExpandRow(data[0]);
        var inner = g.DetailGridOf(data[0])!;
        int owner = g.RowIndexOf(data[0]);
        int areaTop = g.DataTopPx + (owner + 1) * g.RowPx;
        int areaBottom = areaTop + g.DetailRowsOf(data[0]) * g.RowPx;
        Assert.True(inner.Visible);
        Assert.True(inner.Top >= areaTop && inner.Bottom <= areaBottom);
        Assert.True(inner.Left > 0 && inner.Right <= g.Width);
    }

    [Fact]
    public void WithoutDetailSource_BehavesAsBefore()
    {
        var (g, data) = Make(details: false);
        Assert.False(g.HasDetails);
        g.ExpandRow(data[0]);                       // etkisiz
        Assert.False(g.IsExpanded(data[0]));
        Assert.Equal(g.RowCount, g.RowSlotCount);
        Assert.Empty(g.Controls.OfType<OndaGrid>());
        for (int i = 0; i < g.RowSlotCount; i++) Assert.False(g.IsDetailRow(i));

        // sonradan atanıp null'a çekilince tekrar eski hâle döner
        g.DetailSource = o => new List<Urun>();
        g.ExpandRow(data[1]);
        Assert.True(g.IsExpanded(data[1]));
        g.DetailSource = null;
        Assert.False(g.HasDetails);
        Assert.False(g.IsExpanded(data[1]));
        Assert.Equal(g.RowCount, g.RowSlotCount);
        Assert.Empty(g.Controls.OfType<OndaGrid>());
    }

    [Fact]
    public void DataTableDetail_IsAccepted()
    {
        var (g, data) = Make();
        g.DetailSource = o =>
        {
            var t = new System.Data.DataTable();
            t.Columns.Add("Kalem", typeof(string));
            t.Columns.Add("Adet", typeof(int));
            t.Rows.Add(((Urun)o).Ad, 1);
            t.Rows.Add("Ek", 2);
            return t;
        };
        g.DetailGridSetup = null;
        g.ExpandRow(data[0]);
        var inner = g.DetailGridOf(data[0])!;
        Assert.Equal(2, inner.RowCount);
        Assert.Equal(2, inner.Columns.Count); // otomatik üretildi
    }
}
