#nullable enable
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>Satır sürükleyerek sıralama ve yükleniyor iskeleti: mantık testleri (çizim test edilmez).</summary>
public class RowDragTests
{
    public RowDragTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static List<Urun> Items() =>
    [
        new() { Ad = "A", Sehir = "Ankara", Fiyat = 1m },
        new() { Ad = "B", Sehir = "Bursa", Fiyat = 2m },
        new() { Ad = "C", Sehir = "Çorum", Fiyat = 3m },
        new() { Ad = "D", Sehir = "Denizli", Fiyat = 4m },
    ];

    static OndaGrid Make(object source)
    {
        var g = new OndaGrid { AllowRowReorder = true };
        g.Columns.Add(new OndaGridColumn("Ad", "Ad"));
        g.Columns.Add(new OndaGridColumn("Sehir", "Şehir"));
        g.DataSource = source;
        return g;
    }

    static string Order(IEnumerable<Urun> l) => string.Concat(l.Select(u => u.Ad));

    static void Key(OndaGrid g, Keys k)
        => typeof(OndaGrid).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(g, [new KeyEventArgs(k)]);

    [Fact]
    public void MoveRow_List_ReordersSourceAndRaisesEvents()
    {
        var data = Items();
        var g = Make(data);
        var log = new List<string>();
        g.RowsReordering += (_, e) => log.Add($"ing {e.OldIndex}>{e.NewIndex}");
        g.RowsReordered += (_, e) => log.Add($"ed {((Urun)e.Item).Ad} {e.OldIndex}>{e.NewIndex}");
        Assert.True(g.MoveRow(0, 2));
        Assert.Equal("BCAD", Order(data));
        Assert.Equal("BCAD", Order(g.VisibleRows.Cast<Urun>()));
        Assert.Equal(["ing 0>2", "ed A 0>2"], log);
        Assert.Same(data[2], g.SelectedItem);
    }

    [Fact]
    public void MoveRow_BindingList_Moves()
    {
        var data = new BindingList<Urun>(Items());
        var g = Make(data);
        Assert.True(g.MoveRow(3, 0));
        Assert.Equal("DABC", Order(data));
    }

    [Fact]
    public void MoveRow_DataTable_RaisesEventButKeepsSource()
    {
        var dt = new DataTable();
        dt.Columns.Add("Ad", typeof(string));
        foreach (var s in new[] { "A", "B", "C" }) dt.Rows.Add(s);
        var g = Make(dt);
        int fired = 0;
        g.RowsReordered += (_, _) => fired++;
        Assert.True(g.MoveRow(0, 2));
        Assert.Equal(1, fired);
        Assert.Equal("A", dt.Rows[0]["Ad"]);
        Assert.Equal("B", ((DataRowView)g.VisibleRows[0]).Row["Ad"]);
    }

    [Fact]
    public void Cancel_LeavesOrderAndSkipsReordered()
    {
        var data = Items();
        var g = Make(data);
        bool reordered = false;
        g.RowsReordering += (_, e) => e.Cancel = true;
        g.RowsReordered += (_, _) => reordered = true;
        Assert.False(g.MoveRow(0, 3));
        Assert.Equal("ABCD", Order(data));
        Assert.False(reordered);
    }

    [Fact]
    public void Blocked_WhenSortFilterOrSearchActive()
    {
        var data = Items();
        var g = Make(data);
        Assert.False(g.RowReorderBlocked);
        g.Sort(g.Columns[0], true);
        Assert.True(g.RowReorderBlocked);
        Assert.NotNull(g.RowReorderBlockedReason);
        Assert.False(g.MoveRow(0, 1));
        g.Sort(null);
        g.SearchText = "a";
        Assert.True(g.RowReorderBlocked);
        g.SearchText = "";
        g.Columns[1].FilterText = "an";
        g.ApplyView();
        Assert.True(g.RowReorderBlocked);
        Assert.False(g.MoveRow(0, 0));
        g.ClearFilters();
        Assert.False(g.RowReorderBlocked);
        Assert.True(g.MoveRow(0, 1));
        Assert.Equal("BACD", Order(data));
    }

    [Fact]
    public void Disabled_ByDefault()
    {
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Ad", "Ad"));
        g.DataSource = Items();
        Assert.False(g.AllowRowReorder);
        Assert.False(g.MoveRow(0, 1));
    }

    [Fact]
    public void AltArrow_MovesSelectedRow()
    {
        var data = Items();
        var g = Make(data);
        g.SelectedIndex = 1;
        Key(g, Keys.Alt | Keys.Down);
        Assert.Equal("ACBD", Order(data));
        Assert.Same(data[2], g.SelectedItem);
        Key(g, Keys.Alt | Keys.Up);
        Key(g, Keys.Alt | Keys.Up);
        Assert.Equal("BACD", Order(data));
        Key(g, Keys.Alt | Keys.Up); // başta: etkisiz
        Assert.Equal("BACD", Order(data));
        Assert.Same(data[0], g.SelectedItem);
    }

    [Fact]
    public void Drag_MovesRowToTarget_AndEscRestores()
    {
        var data = Items();
        var g = Make(data);
        int top = g.DataTopPx, rh = g.RowPx;
        g.RowDragArm(0, new Point(40, top + rh / 2));
        Assert.True(g.RowDragBegin(top + rh / 2));
        Assert.True(g.RowDragActive);
        g.RowDragUpdate(top + rh * 3 + rh / 2);
        Assert.Equal(3, g.RowDragTarget);
        g.RowDragEnd(true, false);
        Assert.False(g.RowDragActive);
        Assert.Equal("BCDA", Order(data));

        // iptal
        g.RowDragArm(3, new Point(40, top + rh * 3 + 5));
        Assert.True(g.RowDragBegin(top + rh * 3 + 5));
        g.RowDragUpdate(top + 5);
        g.RowDragEnd(false, false);
        Assert.Equal("BCDA", Order(data));
    }

    [Fact]
    public void Drag_BlockedWhenSorted()
    {
        var g = Make(Items());
        g.Sort(g.Columns[0]);
        g.RowDragArm(0, new Point(10, g.DataTopPx + 5));
        Assert.False(g.RowDragBegin(g.DataTopPx + 5));
    }

    [Fact]
    public void Move_ClosesOpenDetails()
    {
        var data = Items();
        var g = Make(data);
        g.DetailSource = o => new List<Urun> { new() { Ad = "x" } };
        g.DetailGridSetup = d => d.Columns.Add(new OndaGridColumn("Ad", "Kalem"));
        g.DataSource = data;
        g.ExpandRow(data[1]);
        Assert.True(g.IsExpanded(data[1]));
        Assert.True(g.MoveRow(0, 3));
        Assert.False(g.IsExpanded(data[1]));
        Assert.Equal("BCDA", Order(data));
    }

    [Fact]
    public void Flip_AnimationSettles()
    {
        var g = Make(Items());
        g.MoveRow(0, 1);
        int guard = 0;
        while (g.StepAnimation() && guard++ < 500) { }
        Assert.True(guard < 500);
    }

    [Fact]
    public void Loading_HidesRowsAccessibilityBusyAndAnimationStops()
    {
        var g = Make(Items());
        var acc = (IOndaAccessible)g;
        Assert.Equal(4, acc.A11yChildCount);
        g.IsLoading = true;
        Assert.Equal(0, acc.A11yChildCount);
        Assert.True((acc.A11yState & AccessibleStates.Busy) != 0);
        Assert.Equal("Yükleniyor…", g.LoadingText);
        Assert.InRange(g.SkeletonRowCount, 8, 12);
        Assert.True(g.StepAnimation()); // parıltı sürüyor
        Assert.False(g.MoveRow(0, 1));
        g.IsLoading = false;
        Assert.False(g.StepAnimation());
        Assert.Equal(4, acc.A11yChildCount);
        Assert.Equal(AccessibleStates.None, acc.A11yState);
    }

    [Fact]
    public void Skeleton_IsDeterministicAndInRange()
    {
        for (int r = 0; r < 12; r++)
            for (int c = 0; c < 6; c++)
            {
                float a = OndaGrid.SkeletonWidthRatio(r, c);
                Assert.Equal(a, OndaGrid.SkeletonWidthRatio(r, c));
                Assert.InRange(a, 0.35f, 0.85f);
            }
        Assert.NotEqual(OndaGrid.SkeletonWidthRatio(0, 0), OndaGrid.SkeletonWidthRatio(1, 0));
    }
}
