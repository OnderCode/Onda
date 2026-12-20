using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace Onda.Stok;

/// <summary>Stok giriş/çıkış hareketleri: özet kartları ve koşullu biçimli grid (çıkışlar kırmızı tonda).</summary>
public partial class HareketlerSayfasi : SayfaTabani
{
    bool _yuklendi;

    /// <summary>Sayfayı kurar.</summary>
    public HareketlerSayfasi()
    {
        InitializeComponent();
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

        var miktar = grid.Columns.First(c => c.Field == "Miktar");
        var tutar = grid.Columns.First(c => c.Field == "Tutar");
        var tur = grid.Columns.First(c => c.Field == "Tur");
        // çıkışlar (eksi miktar/tutar) tehlike tonunda; girişler başarı tonunda
        grid.FormatRules.Add(OndaFormatRule.LessThan(miktar, 0, OndaFormatTone.Danger));
        grid.FormatRules.Add(OndaFormatRule.LessThan(tutar, 0, OndaFormatTone.Danger));
        grid.FormatRules.Add(OndaFormatRule.GreaterThan(miktar, 0, OndaFormatTone.Success));
        tur.BadgeColor = v => v as string == "Çıkış" ? OndaTheme.Colors.Danger : OndaTheme.Colors.Success;

        txtAra.TextChanged += (_, _) => grid.SearchText = txtAra.Text;
        Resize += (_, _) => KartlariDagit();
        KartlariDagit();
        if (!Program.Shots) OndaPersist.Attach(grid, "hareketler");
    }

    /// <summary>Sayfa ilk gösterilince hareketleri yükler.</summary>
    public override async void Gosterildi()
    {
        if (_yuklendi) return;
        _yuklendi = true;
        await YukleAsync();
    }

    /// <summary>Hareketleri yükler ve kartları günceller.</summary>
    public async Task YukleAsync()
    {
        _yuklendi = true;
        IReadOnlyList<Hareket> liste = Array.Empty<Hareket>();
        await grid.LoadAsync(async ct =>
        {
            liste = (await Depo.Varsayilan.HareketleriGetirAsync(ct)).ToList();
            hareketKaynak.DataSource = liste;
            return (IEnumerable)hareketKaynak;
        });
        var tr = CultureInfo.CurrentCulture;
        int giris = liste.Where(h => h.Miktar > 0).Sum(h => h.Miktar);
        int cikis = liste.Where(h => h.Miktar < 0).Sum(h => -h.Miktar);
        lblGirisDeger.Text = "+" + giris.ToString("N0", tr);
        lblCikisDeger.Text = "-" + cikis.ToString("N0", tr);
        int net = giris - cikis;
        lblNetDeger.Text = (net > 0 ? "+" : "") + net.ToString("N0", tr);
        lblAdetDeger.Text = liste.Count.ToString("N0", tr);
        lblGirisDeger.ForeColor = OndaTheme.Colors.Success;
        lblCikisDeger.ForeColor = OndaTheme.Colors.Danger;
        lblNetDeger.ForeColor = net >= 0 ? OndaTheme.Colors.Success : OndaTheme.Colors.Danger;
    }

    // dört kartı sayfa genişliğine eşit paylaştırır
    void KartlariDagit()
    {
        const int kenar = 24, bosluk = 16;
        int w = (ClientSize.Width - kenar * 2 - bosluk * 3) / 4;
        if (w < 80) return;
        int i = 0;
        foreach (var k in new[] { kartGiris, kartCikis, kartNet, kartAdet })
        {
            int sira = RightToLeft == RightToLeft.Yes ? 3 - i : i;   // RTL: ilk kart sağda
            k.SetBounds(kenar + sira * (w + bosluk), k.Top, w, k.Height);
            i++;
        }
    }
}
