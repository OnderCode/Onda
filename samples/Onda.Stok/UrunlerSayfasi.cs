using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace Onda.Stok;

/// <summary>Ürün listesi: asenkron yükleme, canlı bağlı grid, ekle/düzenle/sil ve CSV/Excel içe aktarma.</summary>
public partial class UrunlerSayfasi : SayfaTabani
{
    readonly Depo _depo = Depo.Varsayilan;

    /// <summary>Sayfayı kurar.</summary>
    public UrunlerSayfasi()
    {
        InitializeComponent();
        if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

        // koşullu biçim: kritik stok kırmızı, pasif ürünler soluk
        var stok = grid.Columns.First(c => c.Field == "Stok");
        grid.FormatRules.Add(new OndaFormatRule { Column = stok, WhenRow = x => ((Urun)x).Kritik, Tone = OndaFormatTone.Danger, Bold = true });
        grid.FormatRules.Add(OndaFormatRule.Row(x => !((Urun)x).Aktif, OndaFormatTone.Muted));

        grid.RowActivated += (_, e) => Duzenle((Urun)e.Item);
        grid.SelectionChanged += (_, _) => SecimDurumu();
        urunKaynak.ListChanged += (_, _) => Ozet();
        SecimDurumu();
        if (!Program.Shots) OndaPersist.Attach(grid, "urunler");
    }

    /// <summary>Ürünleri depodan yükler (yükleme sırasında grid iskelet gösterir).</summary>
    public Task YukleAsync() => grid.LoadAsync(async ct =>
    {
        var liste = await _depo.UrunleriGetirAsync(ct);
        urunKaynak.DataSource = liste;   // BindingSource: gridin canlı bağlamasıyla düzenleme anında görünür
        return (IEnumerable)urunKaynak;
    }).ContinueWith(_ => Ozet(), TaskScheduler.FromCurrentSynchronizationContext());

    void Ozet()
    {
        if (urunKaynak.List is not IList<Urun> l) return;
        int kritik = l.Count(u => u.Kritik);
        decimal deger = l.Where(u => u.Aktif).Sum(u => u.BirimFiyat * u.Stok);
        lblOzet.Text = string.Format(CultureInfo.CurrentCulture, "{0} ürün  •  {1} kritik stokta  •  stok değeri {2:C0}", l.Count, kritik, deger);
        if (FindForm() is AnaForm ana) ana.UrunSayisi(l.Count);
    }

    void SecimDurumu()
    {
        bool secili = grid.SelectedItem is Urun;
        btnDuzenle.Enabled = secili;
        btnSil.Enabled = secili;
    }

    void btnYeni_Click(object sender, EventArgs e)
    {
        var yeni = new Urun { Kod = _depo.YeniKod(), SonGiris = DateTime.Today };
        using var f = new UrunForm(yeni, true, RightToLeft == RightToLeft.Yes);
        if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
        _depo.Urunler.Add(yeni);
        grid.SelectedItem = yeni;
        OndaToast.Success($"{yeni.Ad} eklendi.", "Yeni ürün");
    }

    void btnDuzenle_Click(object sender, EventArgs e)
    {
        if (grid.SelectedItem is Urun u) Duzenle(u);
    }

    void Duzenle(Urun urun)
    {
        var kopya = urun.Kopyala();
        using var f = new UrunForm(kopya, false, RightToLeft == RightToLeft.Yes);
        if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
        urun.Yukle(kopya);   // PropertyChanged: grid satırı anında güncellenir
        OndaToast.Success($"{urun.Ad} güncellendi.", "Kaydedildi");
    }

    void btnSil_Click(object sender, EventArgs e)
    {
        if (grid.SelectedItem is not Urun u) return;
        if (!OndaMessageBox.Ask(FindForm(), $"“{u.Ad}” silinsin mi? Bu işlem geri alınamaz.", "Ürünü sil")) return;
        _depo.Urunler.Remove(u);
        OndaToast.Info("Ürün silindi.");
    }

    void btnIceAktar_Click(object sender, EventArgs e)
    {
        var liste = OndaImportDialog.Show<Urun>(FindForm(), m => m.Require("Kod").Require("Ad"));
        if (liste == null) return;
        int eklenen = 0, guncellenen = 0;
        foreach (var yeni in liste)
        {
            var mevcut = _depo.Urunler.FirstOrDefault(u => u.Kod == yeni.Kod);
            if (mevcut != null) { mevcut.Yukle(yeni); guncellenen++; }
            else { _depo.Urunler.Add(yeni); eklenen++; }
        }
        OndaToast.Success($"{eklenen} ürün eklendi, {guncellenen} ürün güncellendi.", "İçe aktarma tamam");
    }

    async void btnYenile_Click(object sender, EventArgs e) => await YukleAsync();
}
