using Xunit;

namespace Onda.Tests.Visual;

/// <summary>OndaTrail listesi: uzun adlar, değersiz satır, gidilemeyen yer, kaydırma ve sağdan sola.</summary>
[Collection("Motion")]
public class TrailSnapshotTests
{
#if NET
    static bool CanRun()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Abs(g.DpiX - 96f) < 0.5f;
    }

    static List<TrailRow> Rows(int more, bool rtl)
    {
        var s = OndaStrings.Current;
        var rows = new List<TrailRow>
        {
            new(s.TrailStay, "", "", "", false),
            new("Ürün Koli 40x30", "Fiyat", "120,00 ₺  →  135,00 ₺", "şimdi", false),
            new("Müşteri Demir Makine Sanayi ve Dış Ticaret Anonim Şirketi", "Fatura adresi", "Sincan / Ankara  →  Organize Sanayi Bölgesi 4. Cadde No: 12, Sincan / Ankara, arka kapı", "3 dk önce", false),
            new("Sipariş S-2417", "Teslim notu", "", "12 dk önce", false),
            new("Müşteri Yılmaz Ltd.", "Vade", "30  →  45", "Bugün 09:14", true),
        };
        for (int i = 0; i < more; i++) rows.Add(new($"Ürün {i + 1}", "Stok", $"{i}  →  {i + 5}", "Dün 16:20", false));
        // sağdan sola: eski değer sağda, ok sola bakar (TrailEngine.ValuesOf ile aynı)
        return rtl ? rows.ConvertAll(r => r with { Values = r.Values.Replace("→", "←") }) : rows;
    }

    static Control Scene(int more, int selected, int top, bool rtl) => new PictureBox
    {
        Image = TrailListWindow.Render(Rows(more, rtl), selected, top, 96, rtl, OndaStrings.Current.TrailHintHeld),
        BackColor = OndaTheme.Colors.Background,
    };

    [Fact]
    public void Liste() { if (CanRun()) Snapshot.Verify("trail", () => Scene(0, 1, 0, false), new Size(520, 370)); }

    [Fact]
    public void Liste_kaydirilmis() { if (CanRun()) Snapshot.Verify("trail-uzun", () => Scene(8, 9, 2, false), new Size(520, 520)); }

    [Fact]
    public void Liste_sagdan_sola() { if (CanRun()) Snapshot.Verify("trail-rtl", () => Scene(0, 2, 0, true), new Size(520, 370)); }
#endif
}
