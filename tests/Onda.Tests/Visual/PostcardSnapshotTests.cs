using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Paylaşılan resim (tablo, alt alta, tek kayıt, sağdan sola) ve önizleme penceresi.</summary>
[Collection("Motion")]
public class PostcardSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static (OndaGrid, OndaPostcard) Make(int select, bool wide = false, bool rtl = false)
    {
        var rows = PostcardTests.Rows(8);
        rows[1].Musteri = "Xalan Gıda Sanayi ve Dış Ticaret Limited Şirketi Bursa Şubesi";
        rows[2].Kalan = -1250.75m;
        rows[4].Kalan = 1284500m;
        var g = PostcardTests.MakeGrid(rows);
        g.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        if (wide)
        {
            g.Columns.Insert(2, new OndaGridColumn("Bolge", "Bölge", 100));
            g.Columns.Insert(4, new OndaGridColumn("Vade", "Sevk", 100, OndaColumnKind.Date));
            g.Columns.Insert(4, new OndaGridColumn("Kalan", "Fatura tutarı", 100, OndaColumnKind.Money));
        }
        foreach (var it in rows.Take(select)) g.SetSelected(it, true);
        var logo = new Bitmap(96, 96);
        using (var x = Graphics.FromImage(logo)) { x.Clear(Color.FromArgb(13, 148, 136)); x.FillEllipse(Brushes.White, 24, 24, 48, 48); }
        var card = new OndaPostcard(g) { Title = () => "Açık faturalar", Footer = "Örnek Ticaret  ·  0224 000 00 00", Clock = () => new DateTime(2027, 1, 2), MaxRows = 6, Logo = logo };
        card.NeverShow("Maliyet");
        return (g, card);
    }

    // Tek kat ölçekte: gerçek resim iki kat büyüktür ama yerleşimi aynıdır ve test penceresine sığmaz
    static Bitmap Draw(OndaGrid g, OndaPostcard card)
        => new PostcardCard(card.Read(g, g.SelectedItems, g.ShownColumns.Where(c => !card.IsLocked(c)).ToArray(), card.Title!()!)).Render(1f);

    static Control Picture(int select, bool wide = false, bool rtl = false)
    {
        var (g, card) = Make(select, wide, rtl);
        using (g) using (card) return new PictureBox { Image = Draw(g, card), SizeMode = PictureBoxSizeMode.Normal };
    }

    static Size SizeOf(int select, bool wide = false, bool rtl = false)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        var (g, card) = Make(select, wide, rtl);
        using (g) using (card) using (var b = Draw(g, card)) return b.Size;
    }

    static Control Window(bool rtl, bool mixed)
    {
        var (g, card) = Make(4, rtl: rtl);
        if (mixed) card.WarnWhenMixed("Musteri");
        return new PostcardForm(card, g, g.SelectedItems.ToArray(), mixed ? "" : "Açık faturalar") { TopLevel = false, Visible = true };
    }

    [Fact]
    public void Tablo() { if (CanRun()) Snapshot.Verify("postcard-table", () => Picture(8), SizeOf(8)); }

    [Fact]
    public void Alt_alta() { if (CanRun()) Snapshot.Verify("postcard-stack", () => Picture(3, wide: true), SizeOf(3, wide: true)); }

    [Fact]
    public void Tek_kayit() { if (CanRun()) Snapshot.Verify("postcard-single", () => Picture(1), SizeOf(1)); }

    [Fact]
    public void Tablo_sagdan_sola() { if (CanRun()) Snapshot.Verify("postcard-table-rtl", () => Picture(4, rtl: true), SizeOf(4, rtl: true)); }

    [Fact]
    public void Pencere() { if (CanRun()) Snapshot.Verify("postcard-window", () => Window(false, false), new Size(680, 560)); }

    [Fact]
    public void Pencere_uyari_ve_sagdan_sola() { if (CanRun()) Snapshot.Verify("postcard-window-rtl", () => Window(true, true), new Size(680, 640)); }
#endif
}
