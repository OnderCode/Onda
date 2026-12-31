using Xunit;

namespace Onda.Tests.Visual;

/// <summary>Kayıt bağlantısı şeridi: olağan, uzun yazı, başka firma uyarısı; sağdan sola da.</summary>
[Collection("Motion")]
public class LinkSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static Control Scene(bool rtl)
    {
        var p = new OndaPanel { Size = new Size(560, 250), RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No };
        int y = 14;
        foreach (var (title, hint, warn) in new[]
        {
            ("Sipariş 1042 · Vade", string.Format(OndaStrings.Current.LinkHintFormat, "Ctrl+Shift+O"), false),
            ("Sipariş 2026/ANK-000418-B · Sevkiyat adresindeki yetkili kişinin telefonu", string.Format(OndaStrings.Current.LinkHintFormat, "Ctrl+Shift+O"), false),
            ("Sipariş 1042 · Vade", string.Format(OndaStrings.Current.LinkScopeFormat, "Ankara 2025", "Merkez 2026"), true),
        })
        {
            var bar = new LinkBar(new Form { ClientSize = new Size(520, 300) }, title, hint, warn);
            var size = bar.Size;
            p.Controls.Add(bar);
            bar.Bounds = new Rectangle(new Point(16, y), size);
            y += size.Height + 16;
        }
        return p;
    }

    [Fact]
    public void Serit() { if (CanRun()) Snapshot.Verify("link", () => Scene(false), new Size(560, 250)); }

    [Fact]
    public void Serit_sagdan_sola() { if (CanRun()) Snapshot.Verify("link-rtl", () => Scene(true), new Size(560, 250)); }
#endif
}
