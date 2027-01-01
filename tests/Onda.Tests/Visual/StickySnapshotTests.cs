using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Yapışkan notun köşeleri (alan, sekme, tablo) ve kartı: okuma, yazma, sağdan sola.</summary>
[Collection("Motion")]
public class StickySnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static readonly DateTime Now = new(2027, 1, 15, 14, 0, 0);

    static StickyEngine Engine(params OndaStickyNote[] notes)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        TrailEngine.Reset().Headless = true;
        var e = StickyEngine.Reset();
        e.Now = () => Now;
        e.Run = f => Task.FromResult(f());
        OndaSticky.Register("Cari", (StickyTests.Cari c) => c.Id);
        var depo = new StickyTests.Depo();
        foreach (var n in notes) depo.Save(n);
        OndaSticky.Enable(depo, () => "Xayşe");
        return e;
    }

    static OndaStickyNote Note(int id, string field, string text, string author = "Xayşe", int hours = 3, int? until = null) => new()
    {
        Id = field + id + hours, RecordType = "Cari", RecordKey = id.ToString(), Field = field, Label = field, Text = text, Author = author,
        CreatedAt = Now.AddHours(-hours), Until = until is { } u ? Now.Date.AddDays(u) : null,
    };

    static readonly StickyTests.Cari[] Rows =
    {
        new() { Id = 1, Unvan = "Örnek Yapı", Telefon = "0500 000 00 01" }, new() { Id = 2, Unvan = "Deneme Gıda", Telefon = "0500 000 00 02" }, new() { Id = 3, Unvan = "Numune Tekstil", Telefon = "0500 000 00 03" },
    };

    static Control Screen(bool rtl)
    {
        Engine(Note(1, "Telefon", "a"), Note(1, "Vade", "b"), Note(2, "Ünvan", "c"), Note(3, "Telefon", "d"));
        var p = new Panel { BackColor = OndaTheme.Colors.Surface, RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        var tabs = new OndaTabs { Bounds = new Rectangle(10, 10, 330, 220) };
        var genel = new OndaTabPage("Genel") { UseSurface = true };
        genel.Controls.Add(new OndaTextBox { Label = "Ünvan", Text = Rows[0].Unvan, Bounds = new Rectangle(0, 10, 300, 62) });
        genel.Controls.Add(new OndaTextBox { Label = "Telefon", Text = Rows[0].Telefon, Bounds = new Rectangle(0, 86, 300, 62) });
        var odeme = new OndaTabPage("Ödeme") { UseSurface = true };
        odeme.Controls.Add(new OndaTextBox { Label = "Vade" });
        tabs.TabPages.Add(genel); tabs.TabPages.Add(odeme); tabs.TabPages.Add(new OndaTabPage("Sevkiyat"));
        var g = new OndaGrid { Bounds = new Rectangle(360, 10, 360, 220), ShowFilterRow = false, ShowFooter = false };
        g.Columns.Add(new OndaGridColumn("Unvan", "Ünvan", 170));
        g.Columns.Add(new OndaGridColumn("Telefon", "Telefon", 160));
        g.DataSource = Rows;
        p.Controls.Add(tabs); p.Controls.Add(g);
        OndaSticky.SetRecord(p, Rows[0]);
        return p;
    }

    static StickyCard Card(bool edit, bool rtl, params OndaStickyNote[] notes)
    {
        var e = Engine(notes);
        var tel = new OndaTextBox { Label = "Telefon" };
        var f = new Form { RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No, Controls = { tel } };
        OndaSticky.SetRecord(f, Rows[0]);
        var spot = new StickySpot { Host = tel, Type = "Cari", Key = "1", Field = "Telefon", Label = "Telefon" };
        var card = new StickyCard(e, spot, active: edit, edit) { TopLevel = false, Visible = true };
        card.Disposed += (_, _) => f.Dispose();
        return card;
    }

    static readonly OndaStickyNote[] Notes =
    {
        Note(1, "Telefon", "Öğleden önce arama, telefonu depoda bırakıyor. Acilse Xcan Bey'i ara.", until: 12),
        Note(1, "Telefon", "Numara değişti diyorlar, doğrulayalım.", "Xmehmet", 50),
        Note(1, "Faks", "Bu alan kalktı ama notu duruyor.", "Xmehmet", 400),
    };

    static void Verify(string name, Func<Control> make)
    {
        if (!CanRun()) return;
        Size size = default;
        Exception? ex = null;
        var t = new Thread(() => { try { using var c = make(); size = c.Size; } catch (Exception e) { ex = e; } finally { StickyEngine.Reset(); } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start(); t.Join();
        if (ex != null) throw new Exception(ex.Message, ex);
        Snapshot.Verify(name, make, size);
    }

    [Fact]
    public void Ekran() { if (CanRun()) Snapshot.Verify("sticky-screen", () => Screen(false), new Size(730, 240)); }

    [Fact]
    public void Ekran_sagdan_sola() { if (CanRun()) Snapshot.Verify("sticky-screen-rtl", () => Screen(true), new Size(730, 240)); }

    [Fact]
    public void Kart() => Verify("sticky-card", () => Card(false, false, Notes));

    [Fact]
    public void Kart_sagdan_sola() => Verify("sticky-card-rtl", () => Card(false, true, Notes));

    [Fact]
    public void Kart_cok_not() => Verify("sticky-card-many", () => Card(false, false, Enumerable.Range(1, 6).Select(i => Note(1, "Telefon", i == 2 ? string.Concat(Enumerable.Repeat("uzun ", 60)) : "Not " + i, i % 2 == 0 ? "Xayşe" : "Xmehmet", i)).ToArray()));

    [Fact]
    public void Yazma() => Verify("sticky-edit", () => Card(true, false));
#endif
}
