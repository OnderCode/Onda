using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Pencerede arama: çubuk, alan ve hücre işaretleri, sekme ve bölüm sayıları; sağdan sola da.</summary>
[Collection("Motion")]
public class FindSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    public sealed class Satir
    {
        public string Belge { get; set; } = "";
        public string Not { get; set; } = "";
    }

    static Control Scene(bool rtl)
    {
        var p = new OndaPanel { Size = new Size(620, 470), UseSurface = true, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        T At<T>(T c, int x, int y, int w, int h) where T : Control { p.Controls.Add(c); c.SetBounds(x, y, w, h); return c; }

        var bar = At(new FindBar(), 16, 14, 380, 42);
        bar.SetQuery("vade"); bar.SetStatus("3 / 128", false, true);
        var none = At(new FindBar(), 16, 64, 380, 42);
        none.SetQuery("zzz"); none.SetStatus(OndaStrings.Current.FindNone, true, false);

        var tabs = At(new OndaTabs(), 16, 118, 588, 46);
        foreach (var t in new[] { "Genel", "Finans", "Vade planı" }) tabs.TabPages.Add(new OndaTabPage(t));
        tabs.TabPages[1].FindCount = 12; tabs.TabPages[1].Badge = "yeni";
        tabs.TabPages[2].FindTitle = FindMark.Current;

        At(new OndaTextBox { Label = "Vade", Text = "45", Suffix = "gün" }, 16, 176, 280, 62).FindMark = FindMark.Current;
        At(new OndaNumericUpDown { Label = "Vade farkı", Value = 3 }, 320, 176, 280, 62).FindMark = FindMark.Match;
        At(new OndaSwitch { Text = "Vadeli satış", Checked = true }, 16, 250, 180, 28).FindMark = FindMark.Match;
        At(new OndaButton { Text = "Vade kes" }, 320, 246, 130, 36).FindMark = FindMark.Current;

        var g = At(new OndaGrid { ShowFilterRow = false, ShowFooter = false }, 16, 296, 588, 156);
        g.Columns.Add(new OndaGridColumn("Belge", "Vade belgesi", 180));
        g.Columns.Add(new OndaGridColumn("Not", "Not", 300) { Fill = true });
        var rows = new List<Satir> { new() { Belge = "F-1", Not = "peşin" }, new() { Belge = "F-2", Not = "VADE 45 gün" }, new() { Belge = "F-3", Not = "vadesi geçti" } };
        g.DataSource = rows;
        g.SetFind(new OndaGrid.FindQuery(OndaText.Words("vade")), rows[1], g.Columns[1]);
        return p;
    }

    [Fact]
    public void Arama() { if (CanRun()) Snapshot.Verify("find", () => Scene(false), new Size(620, 470)); }

    [Fact]
    public void Arama_sagdan_sola() { if (CanRun()) Snapshot.Verify("find-rtl", () => Scene(true), new Size(620, 470)); }
#endif
}
