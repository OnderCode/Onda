using Xunit;

namespace Onda.Tests.Visual;

/// <summary>OndaRewind: geçmişteki tablo ve zaman çubuğu, sağdan sola çubuk.</summary>
[Collection("Motion")]
public class RewindSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    sealed class Urun { public int Id { get; set; } public string Ad { get; set; } = ""; public int Stok { get; set; } }

    static Control Scene(bool rtl)
    {
        var t = new DateTime(2026, 12, 14, 9, 0, 0);
        var grid = new OndaGrid { Dock = DockStyle.Fill, DataSource = new List<Urun> { new() { Id = 1, Ad = "Vida", Stok = 120 }, new() { Id = 2, Ad = "Somun", Stok = 40 } } };
        var log = new OndaChangeLog<Urun>(u => u.Id);
        log.Load(new[]
        {
            new OndaChange(t, 1, "Stok", 90, 150, "Ayşe"), new OndaChange(t.AddDays(1), 1, "Stok", 150, 135, "Can"),
            new OndaChange(t.AddDays(3), 1, "Stok", 135, 120, "Ayşe"),
            OndaChange.Removed(t.AddDays(4), 3, new Urun { Id = 3, Ad = "Pul", Stok = 7 }, "Can"),
            new OndaChange(t.AddDays(4.2), 2, "Stok", 60, 40, "Can"),
        });
        var bar = new OndaRewind { Dock = DockStyle.Bottom, Grid = grid, Log = log, Clock = () => t.AddDays(7) };
        var p = new OndaPanel { RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        p.Controls.Add(grid); p.Controls.Add(bar);
        for (int i = 0; i < 3; i++) bar.GoToPrevious();
        return p;
    }

    [Fact]
    public void Gecmis()
    {
        if (CanRun()) Snapshot.Verify("rewind", () => Scene(false), new Size(700, 320));
    }

    [Fact]
    public void Gecmis_sagdan_sola()
    {
        if (CanRun()) Snapshot.Verify("rewind-rtl", () => Scene(true), new Size(700, 320));
    }
#endif
}
