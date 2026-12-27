using Xunit;

namespace Onda.Tests.Visual;

/// <summary>OndaPeek kartı: dolu, bekleyen satır, not ve sağdan sola.</summary>
[Collection("Motion")]
public class PeekSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static Control Scene(bool rtl)
    {
        var c = new PeekContent { Title = "Demir Makine San. ve Tic. A.Ş.", Subtitle = "C-00179  ·  Ankara", Badge = "Gecikmiş", BadgeTone = OndaFormatTone.Danger, Note = OndaStrings.Current.PeekTodayNote };
        c.Lines.Add(new PeekLine { Label = "Bakiye", Text = "38.400,00 ₺" });
        c.Lines.Add(new PeekLine { Label = "Adres", Text = "Organize Sanayi Bölgesi 4. Cadde No: 12, Sincan / Ankara, arka kapı" });
        c.Lines.Add(new PeekLine { Label = "Son ödeme", Text = "Alınamadı", Failed = true });
        c.Lines.Add(new PeekLine { Label = "Son sipariş", Loading = true });
        return new PictureBox
        {
            Image = OndaPeek.Render(c, 340, 96, rtl, rtl ? OndaPeek.ArrowSide.Right : OndaPeek.ArrowSide.Left, 120, "↑ ↓ gez  ·  Esc: kapat"),
            BackColor = OndaTheme.Colors.Background,
        };
    }

    [Fact]
    public void Kart() { if (CanRun()) Snapshot.Verify("peek", () => Scene(false), new Size(376, 330)); }

    [Fact]
    public void Kart_sagdan_sola() { if (CanRun()) Snapshot.Verify("peek-rtl", () => Scene(true), new Size(376, 330)); }
#endif
}
