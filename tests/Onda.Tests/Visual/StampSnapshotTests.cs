using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Kaşenin formdaki ve tablodaki görünümü: renkler, uzun ad, küçülme, taşınırken, sağdan sola.</summary>
[Collection("Motion")]
public class StampSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    sealed class Board : Panel
    {
        public readonly List<(Func<Bitmap> Make, Point At)> Stamps = new();
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            foreach (var (make, at) in Stamps) { using var b = make(); e.Graphics.DrawImage(b, new Rectangle(at, b.Size)); }
        }
    }

    static Control Forms()
    {
        var p = new Board { BackColor = OndaTheme.Colors.Surface };
        void Put(string name, string line, OndaMessageKind? kind, int x, int y, float scale = 1f, string hint = "") =>
            p.Stamps.Add((() => StampPaint.Render(name, line, StampPaint.Ink(kind), 96, scale, StampPaint.Seed(name), false, hint), new Point(x, y)));
        Put("ONAYLANDI", "Xayşe K. · 1.01.2027", OndaMessageKind.Success, 10, 5);
        Put("REDDEDİLDİ", "Xayşe K. · 1.01.2027", OndaMessageKind.Error, 230, 5);
        Put("ÖDENDİ", "1.01.2027", OndaMessageKind.Info, 470, 5);
        Put("ACELE", "Çok uzun adı olan bir kullanıcı (satın alma müdürlüğü) · 1.01.2027", OndaMessageKind.Warning, 10, 120);
        Put("GENEL MÜDÜR ONAYI GEREKLİ", "Xcan · 1.01.2027", null, 320, 115);
        Put("ONAYLANDI", "Xayşe K. · 1.01.2027", OndaMessageKind.Success, 10, 240, 0.5f);
        Put("ONAYLANDI", "Xayşe K. · 1.01.2027", OndaMessageKind.Success, 200, 230, 1f, "Tıkla ya da Enter: bas  ·  Esc: vazgeç");
        return p;
    }

    public sealed class Talep { public int No { get; set; } public string Firma { get; set; } = ""; public string Not { get; set; } = ""; }

    static Control Grid(bool rtl)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        TrailEngine.Reset().Headless = true;
        var e = StampEngine.Reset();
        e.Run = f => Task.FromResult(f());
        OndaStamp.Register("Talep", (Talep r) => r.No);
        OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success); OndaStamp.Define("REDDEDİLDİ", OndaMessageKind.Error);
        var depo = new StampTests.Depo();
        depo.Put(1, "ONAYLANDI"); depo.Put(2, "REDDEDİLDİ"); depo.Put(3, "GENEL MÜDÜR ONAYI GEREKLİ"); depo.Put(4, "ONAYLANDI"); depo.Put(4, "ONAYLANDI", "Xcan");
        OndaStamp.Enable(depo, () => "Xayşe");
        var g = new OndaGrid { ShowFilterRow = false, ShowFooter = false, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        g.Columns.Add(new OndaGridColumn("No", "No", 60)); g.Columns.Add(new OndaGridColumn("Firma", "Firma", 130)); g.Columns.Add(new OndaGridColumn("Not", "Kaşe", 190));
        g.DataSource = Enumerable.Range(1, 5).Select(i => new Talep { No = i, Firma = "Deneme " + i, Not = i == 2 ? "dolu hücre" : "" }).ToList();
        OndaStamp.ShowIn(g, "Not");
        return g;
    }

    [Fact]
    public void Kaseler() { if (CanRun()) Snapshot.Verify("stamp-forms", () => Forms(), new Size(680, 385)); }

    [Fact]
    public void Tablo() { if (CanRun()) Snapshot.Verify("stamp-grid", () => Grid(false), new Size(400, 240)); }

    [Fact]
    public void Tablo_sagdan_sola() { if (CanRun()) Snapshot.Verify("stamp-grid-rtl", () => Grid(true), new Size(400, 240)); }
#endif
}
