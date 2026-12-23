using Xunit;

namespace Onda.Tests.Visual;

/// <summary>OndaPage: başlık, sağ üst düğmeler, içerik alanı ve boş görünüm.</summary>
[Collection("Motion")]
public class PageSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static OndaPage Page()
    {
        var p = new OndaPage { Title = "Siparişler", Subtitle = "12 sipariş", HasUnsavedChanges = true };
        p.AddHeaderActions(new OndaButton { Text = "Yazdır", Kind = OndaButtonKind.Outline, Width = 90 }, new OndaButton { Text = "Yeni", Width = 80 });
        return p;
    }

    [Fact]
    public void Sayfa_icerik()
    {
        if (!CanRun()) return;
        Snapshot.Verify("page-content", () =>
        {
            var p = Page();
            p.Content.Controls.Add(new OndaCard { Title = "Özet", Dock = DockStyle.Fill });
            return p;
        }, new Size(640, 320));
    }

    [Fact]
    public void Sayfa_bos()
    {
        if (!CanRun()) return;
        Snapshot.Verify("page-empty", () =>
        {
            var p = Page();
            p.ShowEmpty("Henüz sipariş yok", "İlk siparişi ekleyin.", "Yeni sipariş", () => { });
            return p;
        }, new Size(640, 360));
    }
#endif
}
