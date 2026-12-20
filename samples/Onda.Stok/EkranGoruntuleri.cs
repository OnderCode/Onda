using System.Drawing.Imaging;

namespace Onda.Stok;

/// <summary>"--shots klasör": pencere ekranın dışında (-4000) açılır; her sayfa açık ve koyu temada DrawToBitmap ile PNG olur.</summary>
static class EkranGoruntuleri
{
    /// <summary>Bütün ekranları çekip uygulamayı kapatır; hata olursa klasöre hata.txt yazar.</summary>
    public static async Task Calistir(AnaForm f, string klasor)
    {
        try
        {
            Directory.CreateDirectory(klasor);
            f.Size = new Size(1240, 780);
            await f.Sayfa<UrunlerSayfasi>("urunler").YukleAsync();
            await Task.Delay(400);

            foreach (var koyu in new[] { false, true })
            {
                OndaTheme.Apply(koyu ? OndaThemeMode.Dark : OndaThemeMode.Light);
                string t = koyu ? "koyu" : "acik";

                f.Git("urunler");
                await Task.Delay(500);
                Kaydet(f, klasor, $"1-urunler-{t}");

                await UrunFormu(f, klasor, $"2-urun-formu-{t}");

                f.Git("hareketler");
                await f.Sayfa<HareketlerSayfasi>("hareketler").YukleAsync();
                await Task.Delay(500);
                Kaydet(f, klasor, $"3-hareketler-{t}");

                f.Git("ayarlar");
                await Task.Delay(500);
                Kaydet(f, klasor, $"4-ayarlar-{t}");

                // sağdan sola: Ürünler ve Hareketler
                f.YonUygula(true);
                f.Git("urunler");
                await Task.Delay(600);
                Kaydet(f, klasor, $"5-urunler-rtl-{t}");
                await UrunFormu(f, klasor, $"7-urun-formu-rtl-{t}");
                f.Git("hareketler");
                await Task.Delay(600);
                Kaydet(f, klasor, $"6-hareketler-rtl-{t}");
                f.YonUygula(false);
                await Task.Delay(300);
            }
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(klasor, "hata.txt"), ex.ToString());
        }
        f.Close();
    }

    static async Task UrunFormu(AnaForm f, string klasor, string ad)
    {
        var urun = Depo.Varsayilan.Urunler[3].Kopyala();
        using var form = new UrunForm(urun, false, f.RightToLeft == RightToLeft.Yes)
        {
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3500, 100),
            ShowInTaskbar = false,
        };
        form.DimOwner = false;
        form.AnimateOpen = false;
        form.Show(f);
        await Task.Delay(500);
        Kaydet(form, klasor, ad);
        form.Close();
    }

    static void Kaydet(Form form, string klasor, string ad)
    {
        using var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
        bmp.Save(Path.Combine(klasor, ad + ".png"), ImageFormat.Png);
    }
}
