using System.Globalization;
using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>Grid 1.7: çoklu seçim, koşullu biçim, kolon görünürlüğü/menü ve düzen kaydet/yükle.</summary>
public class GridSelectionLayoutTests
{
    public GridSelectionLayoutTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    static List<Urun> Data() =>
    [
        new() { Ad = "Kalem", Sehir = "İstanbul", Fiyat = 12.5m, Stok = 40 },
        new() { Ad = "Defter", Sehir = "İzmir", Fiyat = 45m, Stok = 0 },
        new() { Ad = "Çanta", Sehir = "Ankara", Fiyat = 1250m, Stok = 7 },
        new() { Ad = "Silgi", Sehir = "İstanbul", Fiyat = 3m, Stok = 120 },
        new() { Ad = "Cetvel", Sehir = "Bursa", Fiyat = 20m, Stok = 15 },
    ];

    static (OndaGrid g, OndaGridColumn ad, OndaGridColumn sehir, OndaGridColumn fiyat, OndaGridColumn stok) Make(bool multi = true)
    {
        var g = new OndaGrid { MultiSelect = multi, Size = new Size(800, 400) };
        OndaGridColumn ad, sehir, fiyat, stok;
        g.Columns.Add(ad = new OndaGridColumn("Ad", "Ürün"));
        g.Columns.Add(sehir = new OndaGridColumn("Sehir", "Şehir"));
        g.Columns.Add(fiyat = new OndaGridColumn("Fiyat", "Fiyat", 100, OndaColumnKind.Money));
        g.Columns.Add(stok = new OndaGridColumn("Stok", "Stok", 80, OndaColumnKind.Number));
        g.DataSource = Data();
        return (g, ad, sehir, fiyat, stok);
    }

    static void Key(OndaGrid g, Keys k) =>
        typeof(OndaGrid).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(g, [new KeyEventArgs(k)]);

    static string[] Names(OndaGrid g) => g.SelectedItems.Cast<Urun>().Select(u => u.Ad).ToArray();

    // ---------------- Çoklu seçim ----------------

    [Fact]
    public void SingleMode_SelectedItems_IsFocusedRow()
    {
        var (g, _, _, _, _) = Make(multi: false);
        Assert.Empty(g.SelectedItems);
        g.SelectedIndex = 2;
        Assert.Equal(new[] { "Çanta" }, Names(g));
        g.TestClickRow(4, Keys.Control); // çoklu seçim kapalıyken Ctrl etkisiz
        Assert.Equal(new[] { "Cetvel" }, Names(g));
        Assert.Equal(1, g.SelectedCount);
    }

    [Fact]
    public void CtrlClick_TogglesRows_PlainClickResets()
    {
        var (g, _, _, _, _) = Make();
        g.TestClickRow(0, Keys.None);
        g.TestClickRow(2, Keys.Control);
        g.TestClickRow(4, Keys.Control);
        Assert.Equal(new[] { "Kalem", "Çanta", "Cetvel" }, Names(g));
        Assert.Equal(4, g.SelectedIndex); // odak son tıklanan

        g.TestClickRow(2, Keys.Control); // çıkar
        Assert.Equal(new[] { "Kalem", "Cetvel" }, Names(g));

        g.TestClickRow(1, Keys.None);
        Assert.Equal(new[] { "Defter" }, Names(g));
    }

    [Fact]
    public void PlainClick_OnFocusedRow_CollapsesMarks()
    {
        var (g, _, _, _, _) = Make();
        g.TestClickRow(1, Keys.None);
        g.TestClickRow(3, Keys.Shift);
        Assert.Equal(3, g.SelectedCount);
        int events = 0;
        g.SelectionChanged += (_, _) => events++;
        g.TestClickRow(3, Keys.None);
        Assert.Equal(new[] { "Silgi" }, Names(g));
        Assert.Equal(1, events);
    }

    [Fact]
    public void ShiftClick_SelectsRangeFromAnchor_InViewOrder()
    {
        var (g, _, _, _, _) = Make();
        g.TestClickRow(3, Keys.None);
        g.TestClickRow(1, Keys.Shift);
        Assert.Equal(new[] { "Defter", "Çanta", "Silgi" }, Names(g));
        g.TestClickRow(4, Keys.Shift); // çapa yerinde kalır (3)
        Assert.Equal(new[] { "Silgi", "Cetvel" }, Names(g));
    }

    [Fact]
    public void CtrlShiftClick_AddsRangeToExisting()
    {
        var (g, _, _, _, _) = Make();
        g.TestClickRow(0, Keys.None);
        g.TestClickRow(3, Keys.Control);
        g.TestClickRow(4, Keys.Control | Keys.Shift);
        Assert.Equal(new[] { "Kalem", "Silgi", "Cetvel" }, Names(g));
    }

    [Fact]
    public void Keyboard_ShiftArrows_CtrlA_CtrlSpace()
    {
        var (g, _, _, _, _) = Make();
        g.SelectedIndex = 1;
        Key(g, Keys.Down | Keys.Shift);
        Key(g, Keys.Down | Keys.Shift);
        Assert.Equal(new[] { "Defter", "Çanta", "Silgi" }, Names(g));
        Key(g, Keys.Up | Keys.Shift);
        Assert.Equal(new[] { "Defter", "Çanta" }, Names(g));

        Key(g, Keys.Space | Keys.Control); // odaktaki (Çanta) çıkar
        Assert.Equal(new[] { "Defter" }, Names(g));

        Key(g, Keys.A | Keys.Control);
        Assert.Equal(5, g.SelectedCount);

        Key(g, Keys.Down); // düz gezinme işaretleri odağa indirir
        Assert.Equal(new[] { "Silgi" }, Names(g));
    }

    [Fact]
    public void Filter_DropsHiddenRowsFromSelection()
    {
        var (g, _, sehir, _, _) = Make();
        g.SelectAll();
        int events = 0;
        g.SelectionChanged += (_, _) => events++;
        sehir.FilterText = "istanbul";
        g.ApplyView();
        Assert.Equal(new[] { "Kalem", "Silgi" }, Names(g));
        Assert.True(events >= 1);
    }

    [Fact]
    public void SelectedItems_FollowSortOrder()
    {
        var (g, ad, _, _, _) = Make();
        g.TestClickRow(0, Keys.None);
        g.TestClickRow(2, Keys.Control);
        g.Sort(ad); // Çanta, Cetvel, Defter, Kalem, Silgi
        Assert.Equal(new[] { "Çanta", "Kalem" }, Names(g));
    }

    [Fact]
    public void SetSelected_ClearSelection_IsSelected()
    {
        var (g, _, _, _, _) = Make();
        var list = (List<Urun>)g.DataSource!;
        g.SetSelected(list[1], true);
        g.SetSelected(list[3], true);
        Assert.True(g.IsSelected(list[3]));
        Assert.False(g.IsSelected(list[0]));
        g.SetSelected(list[3], false);
        Assert.Equal(new[] { "Defter" }, Names(g));
        g.ClearSelection();
        Assert.Empty(g.SelectedItems);
        Assert.Equal(-1, g.SelectedIndex);
    }

    [Fact]
    public void ProgrammaticSelectedItem_ResetsMarks()
    {
        var (g, _, _, _, _) = Make();
        g.SelectAll();
        g.SelectedItem = ((List<Urun>)g.DataSource!)[4];
        Assert.Equal(new[] { "Cetvel" }, Names(g));
    }

    [Fact]
    public void CopyText_HasOneLinePerSelectedRow()
    {
        var (g, _, _, _, _) = Make();
        g.TestClickRow(0, Keys.None);
        g.TestClickRow(1, Keys.Shift);
        var lines = g.TestCopyText().Split(new[] { Environment.NewLine }, StringSplitOptions.None);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Kalem\tİstanbul\t", lines[0]);
        Assert.StartsWith("Defter\tİzmir\t", lines[1]);
    }

    [Fact]
    public void TurningMultiSelectOff_KeepsOnlyFocus()
    {
        var (g, _, _, _, _) = Make();
        g.SelectAll();
        g.MultiSelect = false;
        Assert.Single(g.SelectedItems);
    }

    // ---------------- Koşullu biçim ----------------

    [Fact]
    public void FormatRule_CellOnly_AppliesToItsColumn()
    {
        var (g, ad, _, _, stok) = Make();
        g.FormatRules.Add(OndaFormatRule.LessThan(stok, 1, OndaFormatTone.Danger));
        var list = (List<Urun>)g.DataSource!;
        var empty = g.TestCellFormat(list[1], stok);
        Assert.NotNull(empty.back);
        Assert.NotNull(empty.fore);
        Assert.Null(g.TestCellFormat(list[1], ad).back);   // başka kolon etkilenmez
        Assert.Null(g.TestCellFormat(list[0], stok).back); // koşul tutmuyor
    }

    [Fact]
    public void FormatRule_ApplyToRow_ColorsEveryCell_AndBold()
    {
        var (g, ad, _, fiyat, _) = Make();
        g.FormatRules.Add(new OndaFormatRule { Column = fiyat, When = v => (decimal)v! > 1000m, Tone = OndaFormatTone.Warning, Bold = true, ApplyToRow = true });
        var canta = ((List<Urun>)g.DataSource!)[2];
        var f = g.TestCellFormat(canta, ad);
        Assert.NotNull(f.back);
        Assert.True(f.bold);
    }

    [Fact]
    public void FormatRule_RowPredicate_Muted_HasNoBackground()
    {
        var (g, ad, _, _, _) = Make();
        g.FormatRules.Add(OndaFormatRule.Row(x => ((Urun)x).Sehir == "Bursa", OndaFormatTone.Muted));
        var cetvel = ((List<Urun>)g.DataSource!)[4];
        var f = g.TestCellFormat(cetvel, ad);
        Assert.Null(f.back);
        Assert.Equal(OndaTheme.Colors.TextMuted, f.fore);
    }

    [Fact]
    public void FormatRules_LaterOverridesEarlier_ExplicitColorBeatsTone()
    {
        var (g, _, _, _, stok) = Make();
        g.FormatRules.Add(OndaFormatRule.LessThan(stok, 100, OndaFormatTone.Warning));
        g.FormatRules.Add(new OndaFormatRule { Column = stok, When = _ => true, Tone = OndaFormatTone.Success, ForeColor = Color.Purple });
        var f = g.TestCellFormat(((List<Urun>)g.DataSource!)[0], stok);
        Assert.Equal(Color.Purple, f.fore);
        Assert.Equal(OndaGrid.ToneColors(OndaFormatTone.Success, OndaTheme.Colors).back, f.back);
    }

    [Fact]
    public void CellFormatting_Event_SeesRuleResult_AndCanOverride()
    {
        var (g, ad, _, _, stok) = Make();
        g.FormatRules.Add(OndaFormatRule.EqualTo(ad, "defter", OndaFormatTone.Info));
        OndaCellFormatEventArgs? seen = null;
        g.CellFormatting += (_, e) =>
        {
            if (e.Column == ad && e.Value is "Defter") { seen = e; e.Bold = true; e.BackColor = null; }
        };
        var f = g.TestCellFormat(((List<Urun>)g.DataSource!)[1], ad);
        Assert.NotNull(seen);
        Assert.Equal(1, seen!.RowIndex);
        Assert.True(f.bold);
        Assert.Null(f.back);
    }

    [Fact]
    public void FormatRule_ThrowingPredicate_IsIgnored()
    {
        var (g, ad, _, _, _) = Make();
        g.FormatRules.Add(OndaFormatRule.Row(_ => throw new InvalidOperationException(), OndaFormatTone.Danger));
        Assert.Null(g.TestCellFormat(((List<Urun>)g.DataSource!)[0], ad).back);
    }

    // ---------------- Kolon görünürlüğü ve menü ----------------

    [Fact]
    public void SetColumnVisible_CannotHideLastColumn_AndClearsFilter()
    {
        var (g, ad, sehir, fiyat, stok) = Make();
        sehir.FilterText = "istanbul";
        g.ApplyView();
        Assert.Equal(2, g.RowCount);
        Assert.True(g.SetColumnVisible(sehir, false));
        Assert.Equal(5, g.RowCount); // gizlenen kolonun filtresi kalkar
        Assert.True(g.SetColumnVisible(fiyat, false));
        Assert.True(g.SetColumnVisible(stok, false));
        Assert.False(g.SetColumnVisible(ad, false));
        Assert.True(ad.Visible);
    }

    [Fact]
    public void ColumnMenu_HasExpectedCommands()
    {
        var (g, ad, _, _, _) = Make();
        var s = OndaStrings.Current;
        var texts = g.BuildColumnMenu(ad).Items.Select(i => i.Text).ToList();
        Assert.Contains(s.GridSortAscending, texts);
        Assert.Contains(s.GridHideColumn, texts);
        Assert.Contains(s.GridFreezeColumn, texts);
        Assert.Contains(s.GridColumns + "…", texts);
        var reset = g.BuildColumnMenu(ad).Items.First(i => i.Text == s.GridResetLayout);
        Assert.False(reset.Enabled); // düzen değişmedi
        ad.Width = 333;
        Assert.True(g.BuildColumnMenu(ad).Items.First(i => i.Text == s.GridResetLayout).Enabled);
    }

    [Fact]
    public void ColumnMenu_FreezeUpToColumn()
    {
        var (g, _, sehir, _, _) = Make();
        int changes = 0;
        g.LayoutChanged += (_, _) => changes++;
        var freeze = g.BuildColumnMenu(sehir).Items.First(i => i.Text == OndaStrings.Current.GridFreezeColumn);
        freeze.RaiseClick();
        Assert.Equal(2, g.FrozenColumnCount);
        Assert.Equal(1, changes);
    }

    // ---------------- Düzen kaydet / yükle ----------------

    [Fact]
    public void SaveLoadLayout_RoundTrips_OrderWidthVisibilitySortFrozen()
    {
        var (g, ad, sehir, fiyat, stok) = Make();
        string original = g.SaveLayout();

        g.Columns.Remove(stok); g.Columns.Insert(0, stok);
        fiyat.Width = 222;
        g.SetColumnVisible(sehir, false);
        g.Sort(fiyat, true);
        g.FrozenColumnCount = 1;
        string edited = g.SaveLayout();

        var (g2, ad2, sehir2, fiyat2, stok2) = Make();
        int changes = 0;
        g2.LayoutChanged += (_, _) => changes++;
        Assert.True(g2.LoadLayout(edited));
        Assert.Equal(0, changes);
        Assert.Same(stok2, g2.Columns[0]);
        Assert.Equal(222, fiyat2.Width);
        Assert.False(sehir2.Visible);
        Assert.Equal(1, g2.FrozenColumnCount);
        Assert.Equal("Çanta", ((Urun)g2.VisibleRows[0]).Ad); // fiyata göre azalan
        Assert.Equal(edited, g2.SaveLayout());

        Assert.True(g2.LoadLayout(original));
        Assert.Equal(original, g2.SaveLayout());
        Assert.True(sehir2.Visible);
        _ = ad; _ = ad2;
    }

    [Fact]
    public void LoadLayout_IgnoresUnknownColumns_AppendsMissing()
    {
        var (g, ad, sehir, fiyat, stok) = Make();
        string layout = "onda-grid 1\ncol\tStok\t90\t1\ncol\tYok\t50\t1\ncol\tAd\t150\t0\n";
        Assert.True(g.LoadLayout(layout));
        Assert.Equal(new[] { stok, ad, sehir, fiyat }, g.Columns.ToArray());
        Assert.Equal(90, stok.Width);
        Assert.False(ad.Visible);
        Assert.True(sehir.Visible);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("bozuk")]
    [InlineData("onda-grid 1\ncol\tAd\tgeniş\t1\n")]
    [InlineData("onda-grid 1\ncol\tAd\t100\t0\ncol\tSehir\t100\t0\ncol\tFiyat\t100\t0\ncol\tStok\t100\t0\n")] // hepsi gizli
    public void LoadLayout_Invalid_ChangesNothing(string? layout)
    {
        var (g, _, _, _, _) = Make();
        string before = g.SaveLayout();
        Assert.False(g.LoadLayout(layout));
        Assert.Equal(before, g.SaveLayout());
    }

    [Fact]
    public void ResetLayout_ReturnsToFirstBinding_AndRaisesLayoutChanged()
    {
        var (g, ad, sehir, _, _) = Make();
        string first = g.SaveLayout();
        ad.Width = 400;
        g.SetColumnVisible(sehir, false);
        int changes = 0;
        g.LayoutChanged += (_, _) => changes++;
        g.ResetLayout();
        Assert.Equal(first, g.SaveLayout());
        Assert.Equal(1, changes);
    }

    [Fact]
    public void LayoutChanged_FiresForSortFrozenVisibility_NotForNoOps()
    {
        var (g, ad, sehir, _, _) = Make();
        int changes = 0;
        g.LayoutChanged += (_, _) => changes++;
        g.Sort(ad);
        g.Sort(ad); // aynı
        g.FrozenColumnCount = 1;
        g.FrozenColumnCount = 1; // aynı
        g.SetColumnVisible(sehir, false);
        g.SetColumnVisible(sehir, false); // aynı
        Assert.Equal(3, changes);
    }
}
