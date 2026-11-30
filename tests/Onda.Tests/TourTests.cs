using Xunit;

namespace Onda.Tests;

/// <summary>Ürün turu: balon yerleşimi, adım gezinmesi ve olaylar, "bir kez göster" kaydı (çizim test edilmez).</summary>
[Collection("Motion")]
public class TourTests : IDisposable
{
    // Ortak ölçüler: alan 1000x700, balon 360x200, ok 8, delik-ok boşluğu 12, kenar payı 12, okun köşeden en az uzaklığı 30.
    static readonly Rectangle Area = new(0, 0, 1000, 700);
    static readonly Size Bubble = new(360, 200);

    static TourPlacement Place(Rectangle hole, OndaTourPlacement side = OndaTourPlacement.Auto, Rectangle? area = null, Size? bubble = null)
        => TourLayout.Place(bubble ?? Bubble, hole, area ?? Area, side, gap: 12, arrow: 8, margin: 12, minArrow: 30);

    readonly string _oldStore = OndaTour.StorePath;
    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-tour-" + Guid.NewGuid().ToString("N"));

    public TourTests()
    {
        OndaTour.Headless = true;
        Directory.CreateDirectory(_dir);
        OndaTour.StorePath = Path.Combine(_dir, "tours.txt");
    }

    public void Dispose()
    {
        OndaTour.Headless = false;
        OndaTour.StorePath = _oldStore;
        try { Directory.Delete(_dir, true); } catch { }
    }

    // ---------------- Yerleşim ----------------

    [Fact]
    public void Auto_sigan_yonler_arasinda_artan_yeri_en_cok_olani_secer()
    {
        // Alt: 528-200 = 328, Sağ: 668-360 = 308
        var p = Place(new Rectangle(100, 100, 200, 40));
        Assert.Equal(OndaTourPlacement.Bottom, p.Side);
        Assert.Equal(new Rectangle(20, 160, 360, 200), p.Bubble);
        Assert.Equal(180, p.ArrowPos);
    }

    [Fact]
    public void Auto_hedef_altta_ise_ustu_secer()
    {
        var p = Place(new Rectangle(100, 600, 200, 40));
        Assert.Equal(OndaTourPlacement.Top, p.Side);
        Assert.Equal(380, p.Bubble.Y);
        Assert.Equal(600, p.Bubble.Bottom + 8 + 12);
    }

    [Fact]
    public void Auto_tam_boy_yan_menude_sagi_secer()
    {
        var p = Place(new Rectangle(0, 0, 200, 700));
        Assert.Equal(OndaTourPlacement.Right, p.Side);
        Assert.Equal(220, p.Bubble.X);
        Assert.Equal(250, p.Bubble.Y);
        Assert.Equal(100, p.ArrowPos);
    }

    [Fact]
    public void Auto_sagdaki_dar_panelde_solu_secer()
    {
        var p = Place(new Rectangle(800, 0, 200, 700));
        Assert.Equal(OndaTourPlacement.Left, p.Side);
        Assert.Equal(800 - 12 - 8 - 360, p.Bubble.X);
    }

    [Fact]
    public void Istenen_yon_sigiyorsa_kullanilir()
    {
        var left = Place(new Rectangle(600, 300, 100, 50), OndaTourPlacement.Left);
        Assert.Equal(OndaTourPlacement.Left, left.Side);
        Assert.Equal(220, left.Bubble.X);
        Assert.Equal(225, left.Bubble.Y);
        Assert.Equal(100, left.ArrowPos);

        var right = Place(new Rectangle(100, 300, 100, 50), OndaTourPlacement.Right);
        Assert.Equal(OndaTourPlacement.Right, right.Side);
        Assert.Equal(220, right.Bubble.X);

        var top = Place(new Rectangle(400, 400, 100, 50), OndaTourPlacement.Top);
        Assert.Equal(OndaTourPlacement.Top, top.Side);
        Assert.Equal(400 - 12 - 8 - 200, top.Bubble.Y);

        var bottom = Place(new Rectangle(400, 100, 100, 50), OndaTourPlacement.Bottom);
        Assert.Equal(OndaTourPlacement.Bottom, bottom.Side);
        Assert.Equal(150 + 12 + 8, bottom.Bubble.Y);
    }

    [Fact]
    public void Istenen_yon_sigmazsa_karsisina_gecer()
    {
        // sağda 268 px yer var, balon 360 geniş
        var p = Place(new Rectangle(600, 300, 100, 50), OndaTourPlacement.Right);
        Assert.Equal(OndaTourPlacement.Left, p.Side);

        // üstte 68 px yer var
        var q = Place(new Rectangle(100, 100, 200, 40), OndaTourPlacement.Top);
        Assert.Equal(OndaTourPlacement.Bottom, q.Side);
    }

    [Fact]
    public void Ikisi_de_sigmazsa_istek_yok_sayilip_otomatik_secilir()
    {
        // Üst ve alt 150 px'lik dar bir alanda sığmaz; balon sağa gider
        var area = new Rectangle(0, 0, 1000, 300);
        var p = Place(new Rectangle(100, 100, 200, 100), OndaTourPlacement.Top, area);
        Assert.Equal(OndaTourPlacement.Right, p.Side);
    }

    [Fact]
    public void Sol_kenarda_balon_ekran_disina_tasmaz_ve_ok_kenarda_kalir()
    {
        var p = Place(new Rectangle(0, 100, 40, 40), OndaTourPlacement.Bottom);
        Assert.Equal(12, p.Bubble.X);
        Assert.Equal(30, p.ArrowPos); // hedef merkezine 8 px, ama ok köşeden en az 30
    }

    [Fact]
    public void Sag_kenarda_balon_ekran_disina_tasmaz_ve_ok_kenarda_kalir()
    {
        var p = Place(new Rectangle(960, 100, 40, 40), OndaTourPlacement.Bottom);
        Assert.Equal(1000 - 12 - 360, p.Bubble.X);
        Assert.Equal(330, p.ArrowPos); // 360 - 30
    }

    [Fact]
    public void Dikey_yerlesimde_ok_hedefin_merkezini_gosterir()
    {
        var p = Place(new Rectangle(400, 100, 100, 40), OndaTourPlacement.Bottom);
        // hedef merkezi 450; balon x = 270; ok 180
        Assert.Equal(270, p.Bubble.X);
        Assert.Equal(450, p.Bubble.X + p.ArrowPos);
    }

    [Fact]
    public void Yatay_yerlesimde_ok_hedefin_merkezini_gosterir()
    {
        var p = Place(new Rectangle(100, 200, 100, 40), OndaTourPlacement.Right);
        Assert.Equal(220, p.Bubble.Y + p.ArrowPos);
    }

    [Fact]
    public void Hedef_yoksa_balon_ortada_oksuzdur()
    {
        var p = Place(Rectangle.Empty);
        Assert.Equal(OndaTourPlacement.Auto, p.Side);
        Assert.Equal(new Rectangle(320, 250, 360, 200), p.Bubble);
    }

    [Fact]
    public void Calisma_alani_kucukse_ortalama_o_alana_gore_yapilir()
    {
        var p = Place(Rectangle.Empty, area: new Rectangle(100, 50, 600, 400));
        Assert.Equal(new Rectangle(220, 150, 360, 200), p.Bubble);
    }

    [Fact]
    public void Hedef_tum_alani_kapliyorsa_balon_hedefin_icine_konur()
    {
        var p = Place(new Rectangle(0, 0, 1000, 700));
        Assert.Equal(OndaTourPlacement.Auto, p.Side);
        Assert.Equal(new Rectangle(320, 250, 360, 200), p.Bubble);
    }

    [Fact]
    public void Hicbir_yone_sigmayan_hedefte_balon_alanin_icinde_kalir()
    {
        var area = new Rectangle(0, 0, 500, 300);
        var p = Place(new Rectangle(50, 50, 100, 40), area: area);
        Assert.Equal(OndaTourPlacement.Auto, p.Side);
        Assert.Equal(new Rectangle(12, 12, 360, 200), p.Bubble);
    }

    [Fact]
    public void Balon_her_konumda_alanin_icinde_kalir_ve_oksuz_degilse_hedefi_ortmez()
    {
        var sizes = new[] { new Size(40, 40), new Size(300, 60), new Size(80, 500), new Size(1000, 50) };
        var inner = Rectangle.Inflate(Area, -12, -12);
        foreach (var sz in sizes)
        for (int x = 0; x <= 900; x += 150)
        for (int y = 0; y <= 600; y += 150)
        foreach (OndaTourPlacement req in Enum.GetValues(typeof(OndaTourPlacement)))
        {
            var hole = Rectangle.Intersect(new Rectangle(x, y, sz.Width, sz.Height), Area);
            if (hole.IsEmpty) continue;
            var p = Place(hole, req);
            Assert.True(inner.Contains(p.Bubble), $"hole={hole} req={req} bubble={p.Bubble}");
            if (p.Side != OndaTourPlacement.Auto)
            {
                Assert.False(p.Bubble.IntersectsWith(hole), $"hole={hole} req={req} bubble={p.Bubble}");
                Assert.InRange(p.ArrowPos, 30, (p.Side is OndaTourPlacement.Top or OndaTourPlacement.Bottom ? Bubble.Width : Bubble.Height) - 30);
            }
        }
    }

    [Fact]
    public void Space_yonlere_gore_kalan_yeri_verir()
    {
        var hole = new Rectangle(300, 200, 100, 50);
        Assert.Equal(200 - 12 - 8 - 12, TourLayout.Space(OndaTourPlacement.Top, hole, Area, 12, 8, 12));
        Assert.Equal(700 - 12 - (250 + 12 + 8), TourLayout.Space(OndaTourPlacement.Bottom, hole, Area, 12, 8, 12));
        Assert.Equal(300 - 12 - 8 - 12, TourLayout.Space(OndaTourPlacement.Left, hole, Area, 12, 8, 12));
        Assert.Equal(1000 - 12 - (400 + 12 + 8), TourLayout.Space(OndaTourPlacement.Right, hole, Area, 12, 8, 12));
    }

    [Fact]
    public void Opposite_yonun_karsisini_verir()
    {
        Assert.Equal(OndaTourPlacement.Bottom, TourLayout.Opposite(OndaTourPlacement.Top));
        Assert.Equal(OndaTourPlacement.Top, TourLayout.Opposite(OndaTourPlacement.Bottom));
        Assert.Equal(OndaTourPlacement.Right, TourLayout.Opposite(OndaTourPlacement.Left));
        Assert.Equal(OndaTourPlacement.Left, TourLayout.Opposite(OndaTourPlacement.Right));
        Assert.Equal(OndaTourPlacement.Auto, TourLayout.Opposite(OndaTourPlacement.Auto));
    }

    [Fact]
    public void Spot_hedefi_genisletir_ve_alana_kirpar()
    {
        var bounds = new Rectangle(0, 0, 500, 400);
        Assert.Equal(new Rectangle(4, 4, 112, 62), TourLayout.Spot(new Rectangle(10, 10, 100, 50), 6, bounds));
        Assert.Equal(new Rectangle(0, 0, 46, 46), TourLayout.Spot(new Rectangle(-20, -20, 60, 60), 6, bounds));
        Assert.Equal(Rectangle.Empty, TourLayout.Spot(new Rectangle(600, 10, 50, 50), 6, bounds));
    }

    // ---------------- Gezinme ve olaylar ----------------

    static OndaTour Make(int n, out List<string> log)
    {
        var l = new List<string>();
        log = l;
        var t = new OndaTour();
        for (int i = 0; i < n; i++)
        {
            int k = i;
            t.Steps.Add(new OndaTourStep(null, "Adım " + (k + 1), "Metin") { BeforeShow = () => l.Add("before" + k) });
        }
        t.StepChanged += (_, e) => l.Add($"step{e.Index}<{e.PreviousIndex}");
        t.Finished += (_, e) => l.Add(e.Completed ? "done" : e.OwnerClosed ? "owner" : "skipped");
        return t;
    }

    [Fact]
    public void Adim_yoksa_baslatma_bir_sey_yapmaz()
    {
        using var t = new OndaTour();
        using var f = new Form();
        t.Start(f);
        Assert.False(t.IsRunning);
        Assert.Equal(-1, t.CurrentIndex);
    }

    [Fact]
    public void Start_ilk_adimi_gosterir_ve_StepChanged_tetikler()
    {
        using var t = Make(3, out var log);
        using var f = new Form();
        t.Start(f);
        Assert.True(t.IsRunning);
        Assert.Equal(0, t.CurrentIndex);
        Assert.Equal(new[] { "before0", "step0<-1" }, log);
    }

    [Fact]
    public void BeforeShow_adim_olayindan_once_calisir()
    {
        using var t = Make(3, out var log);
        using var f = new Form();
        t.Start(f);
        t.Next();
        Assert.Equal(new[] { "before0", "step0<-1", "before1", "step1<0" }, log);
    }

    [Fact]
    public void Next_ve_Back_adimlar_arasinda_gezer()
    {
        using var t = Make(3, out var log);
        using var f = new Form();
        t.Start(f);
        t.Next(); t.Next();
        Assert.Equal(2, t.CurrentIndex);
        t.Back();
        Assert.Equal(1, t.CurrentIndex);
        Assert.Equal("step1<2", log[log.Count - 1]);
    }

    [Fact]
    public void Ilk_adimda_Back_hicbir_sey_yapmaz()
    {
        using var t = Make(3, out var log);
        using var f = new Form();
        t.Start(f);
        int n = log.Count;
        t.Back();
        Assert.Equal(0, t.CurrentIndex);
        Assert.Equal(n, log.Count);
    }

    [Fact]
    public void GoTo_gecerli_adima_atlar_gecersizi_yok_sayar()
    {
        using var t = Make(4, out var log);
        using var f = new Form();
        t.Start(f);
        t.GoTo(3);
        Assert.Equal(3, t.CurrentIndex);
        int n = log.Count;
        t.GoTo(3); t.GoTo(-1); t.GoTo(4);
        Assert.Equal(3, t.CurrentIndex);
        Assert.Equal(n, log.Count);
    }

    [Fact]
    public void Son_adimda_Next_turu_tamamlandi_diye_bitirir()
    {
        using var t = Make(2, out var log);
        using var f = new Form();
        t.Start(f);
        t.Next();
        t.Next();
        Assert.False(t.IsRunning);
        Assert.Equal(-1, t.CurrentIndex);
        Assert.Equal("done", log[log.Count - 1]);
    }

    [Fact]
    public void Stop_turu_atlandi_diye_bitirir()
    {
        OndaTourFinishedEventArgs? args = null;
        using var t = Make(3, out _);
        t.Finished += (_, e) => args = e;
        using var f = new Form();
        t.Start(f);
        t.Next();
        t.Stop();
        Assert.NotNull(args);
        Assert.False(args!.Completed);
        Assert.True(args.Skipped);
        Assert.False(args.OwnerClosed);
        Assert.Equal(1, args.LastIndex);
        Assert.False(t.IsRunning);
    }

    [Fact]
    public void Calismazken_gezinme_ve_Stop_olay_uretmez()
    {
        using var t = Make(3, out var log);
        t.Next(); t.Back(); t.GoTo(1); t.Stop();
        Assert.Empty(log);
    }

    [Fact]
    public void BeforeShow_turu_durdurursa_adim_gosterilmez()
    {
        using var t = new OndaTour();
        var log = new List<string>();
        t.Steps.Add(new OndaTourStep(null, "A") { BeforeShow = () => t.Stop() });
        t.StepChanged += (_, _) => log.Add("step");
        t.Finished += (_, _) => log.Add("finished");
        using var f = new Form();
        t.Start(f);
        Assert.Equal(new[] { "finished" }, log);
        Assert.False(t.IsRunning);
    }

    [Fact]
    public void Calisirken_Start_onceki_turu_kapatip_bastan_baslar()
    {
        using var t = Make(3, out var log);
        using var f = new Form();
        t.Start(f);
        t.Next();
        log.Clear();
        t.Start(f);
        Assert.Equal(new[] { "skipped", "before0", "step0<-1" }, log);
        Assert.Equal(0, t.CurrentIndex);
    }

    [Fact]
    public void Sahip_form_kapaninca_tur_biter()
    {
        using var t = Make(3, out var log);
        var f = new Form();
        _ = f.Handle;
        t.Start(f);
        f.Close();
        Assert.False(t.IsRunning);
        Assert.Equal("owner", log[log.Count - 1]);
    }

    [Fact]
    public void Dispose_calisan_turu_durdurur()
    {
        var t = Make(2, out var log);
        using var f = new Form();
        t.Start(f);
        t.Dispose();
        Assert.False(t.IsRunning);
        Assert.Throws<ObjectDisposedException>(() => t.Start(f));
    }

    [Fact]
    public void Start_sahip_vermezse_hata_verir()
    {
        using var t = Make(1, out _);
        Assert.Throws<ArgumentNullException>(() => t.Start(null!));
    }

    [Fact]
    public void Varsayilanlar_ve_sinirlar()
    {
        using var t = new OndaTour();
        Assert.True(t.ShowProgress);
        Assert.True(t.AllowSkip);
        Assert.False(t.CloseOnOverlayClick);
        Assert.False(t.AllowTargetInteraction);
        Assert.Equal(0.55f, t.DimOpacity);
        t.DimOpacity = 3f;
        Assert.Equal(0.95f, t.DimOpacity);
        t.DimOpacity = -1f;
        Assert.Equal(0f, t.DimOpacity);

        var s = new OndaTourStep();
        Assert.Equal(6, s.Padding);
        Assert.Equal(OndaTourPlacement.Auto, s.Placement);
        Assert.Equal("", s.Title);
        s.Title = null!; s.Text = null!; s.Icon = null!;
        Assert.Equal("", s.Title + s.Text + s.Icon);
    }

    [Fact]
    public void Metinler_ozel_deger_yoksa_OndaStrings_den_gelir()
    {
        using var t = new OndaTour();
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("Next", t.NextLabel);
            Assert.Equal("Back", t.BackLabel);
            Assert.Equal("Finish", t.FinishLabel);
            Assert.Equal("Skip tour", t.SkipLabel);
            t.NextText = "Continue";
            Assert.Equal("Continue", t.NextLabel);
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void Turkce_ve_Ingilizce_metinler_farklidir_ve_bicim_adimlari_icerir()
    {
        var tr = OndaStrings.Turkish();
        var en = OndaStrings.English();
        Assert.Equal("İleri", tr.TourNext);
        Assert.Equal("Next", en.TourNext);
        Assert.Equal("Turu atla", tr.TourSkip);
        Assert.Equal("2 / 5", string.Format(tr.TourStepFormat, 2, 5));
        Assert.Equal("2 of 5", string.Format(en.TourStepFormat, 2, 5));
    }

    // ---------------- Bir kez göster ----------------

    [Fact]
    public void ShowOnce_ilk_seferde_baslatir_bitince_anahtari_yazar()
    {
        using var t = Make(2, out _);
        using var f = new Form();
        Assert.True(t.ShowOnce(f, "ilk-tur"));
        Assert.True(t.IsRunning);
        Assert.False(OndaTour.WasShown("ilk-tur"));
        t.Stop();
        Assert.True(OndaTour.WasShown("ilk-tur"));
        Assert.True(File.Exists(OndaTour.StorePath));
        Assert.False(t.ShowOnce(f, "ilk-tur"));
        Assert.False(t.IsRunning);
    }

    [Fact]
    public void ShowOnce_tamamlanan_turu_da_kaydeder()
    {
        using var t = Make(2, out _);
        using var f = new Form();
        t.ShowOnce(f, "tam");
        t.Next(); t.Next();
        Assert.True(OndaTour.WasShown("tam"));
    }

    [Fact]
    public void ShowOnce_anahtarlar_birbirinden_bagimsizdir()
    {
        using var t = Make(1, out _);
        using var f = new Form();
        t.ShowOnce(f, "a");
        t.Stop();
        Assert.True(t.ShowOnce(f, "b"));
    }

    [Fact]
    public void Reset_kaydi_siler_ve_tur_yeniden_gorunur()
    {
        using var t = Make(1, out _);
        using var f = new Form();
        t.ShowOnce(f, "x"); t.Stop();
        Assert.False(t.ShowOnce(f, "x"));
        OndaTour.Reset("x");
        Assert.False(OndaTour.WasShown("x"));
        Assert.True(t.ShowOnce(f, "x"));
    }

    [Fact]
    public void Reset_yalniz_verilen_anahtari_siler()
    {
        OndaTour.MarkDone("bir");
        OndaTour.MarkDone("iki");
        OndaTour.Reset("bir");
        Assert.False(OndaTour.WasShown("bir"));
        Assert.True(OndaTour.WasShown("iki"));
    }

    [Fact]
    public void Reset_dosya_yokken_ve_bos_anahtarla_hata_vermez()
    {
        OndaTour.Reset("yok");
        OndaTour.Reset("");
        OndaTour.Reset(null!);
        Assert.False(File.Exists(OndaTour.StorePath));
    }

    [Fact]
    public void ShowOnce_sahip_form_kapanirsa_anahtar_yazilmaz()
    {
        using var t = Make(2, out _);
        var f = new Form();
        _ = f.Handle;
        t.ShowOnce(f, "kapanis");
        f.Close();
        Assert.False(OndaTour.WasShown("kapanis"));
    }

    [Fact]
    public void ShowOnce_adim_yoksa_baslatmaz_ve_yazmaz()
    {
        using var t = new OndaTour();
        using var f = new Form();
        Assert.False(t.ShowOnce(f, "bos"));
        Assert.False(OndaTour.WasShown("bos"));
    }

    [Fact]
    public void ShowOnce_gecersiz_arguman_hata_verir()
    {
        using var t = Make(1, out _);
        using var f = new Form();
        Assert.Throws<ArgumentException>(() => t.ShowOnce(f, " "));
        Assert.Throws<ArgumentNullException>(() => t.ShowOnce(null!, "k"));
    }

    [Fact]
    public void Anahtar_buyuk_kucuk_harfe_duyarsiz_ve_satir_sonu_temizlenir()
    {
        OndaTour.MarkDone("Intro-Turu");
        Assert.True(OndaTour.IsDone("intro-turu"));
        OndaTour.MarkDone("a\r\nb");
        Assert.True(OndaTour.IsDone("a\r\nb"));
        Assert.Equal(2, File.ReadAllLines(OndaTour.StorePath).Length);
        Assert.Equal(2, File.ReadAllLines(OndaTour.StorePath).Length);
    }

    [Fact]
    public void MarkDone_ayni_anahtari_iki_kez_yazmaz()
    {
        OndaTour.MarkDone("tek");
        OndaTour.MarkDone("tek");
        Assert.Single(File.ReadAllLines(OndaTour.StorePath));
    }

    [Fact]
    public void Kayit_dosyasi_yazilamiyorsa_tur_her_seferinde_gosterilir()
    {
        // "dosya" aslında bir dosya olduğundan altına klasör/dosya açılamaz
        string blocker = Path.Combine(_dir, "blocker");
        File.WriteAllText(blocker, "x");
        OndaTour.StorePath = Path.Combine(blocker, "tours.txt");
        using var t = Make(1, out _);
        using var f = new Form();
        Assert.True(t.ShowOnce(f, "k"));
        t.Stop();
        Assert.True(t.ShowOnce(f, "k"));
    }

    [Fact]
    public void Kayit_dosyasi_okunamiyorsa_tur_gosterilir()
    {
        // StorePath bir klasörü gösterirse okuma hata verir; tur yine de başlar
        OndaTour.StorePath = _dir;
        using var t = Make(1, out _);
        using var f = new Form();
        Assert.True(t.ShowOnce(f, "k"));
    }
}
