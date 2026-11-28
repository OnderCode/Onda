using Xunit;

namespace Onda.Tests;

[CollectionDefinition("Motion", DisableParallelization = true)]
public class MotionCollection { }

/// <summary>Hareket dili: toast yığını, süre duraklatma, kapalı animasyon, iskelet düzeni, eğri sınırları (çizim test edilmez).</summary>
[Collection("Motion")]
public class MotionTests
{
    /// <summary>Animasyonları açıp kapatır; Windows'ta animasyon efekti kapalıysa (CI) açık varyant atlanır.</summary>
    static void With(bool animations, Action body)
    {
        bool old = OndaTheme.Animations;
        try { OndaTheme.Animations = animations; body(); }
        finally { OndaTheme.Animations = old; }
    }

    static bool CanAnimate => SystemInformation.UIEffectsEnabled;

    // ---------------- Toast ----------------

    [Fact]
    public void Toast_yigini_en_yeniyi_alta_oturtur_ve_aralik_birakir()
    {
        var tops = ToastLayout.Positions(new[] { 60, 70, 80 }, 1000, 10, 0, out int sTop);
        Assert.Equal(new[] { 770, 840, 920 }, tops);
        Assert.Equal(0, sTop);
    }

    [Fact]
    public void Toast_dortten_fazlasi_N_kartinda_toplanir()
    {
        Assert.Equal(0, ToastLayout.HiddenCount(0));
        Assert.Equal(0, ToastLayout.HiddenCount(4));
        Assert.Equal(1, ToastLayout.HiddenCount(5));
        Assert.Equal(3, ToastLayout.HiddenCount(7));
        Assert.Equal(4, ToastLayout.MaxVisible);

        // toplu kart en eski görünenin üstüne, aynı aralıkla konur
        var tops = ToastLayout.Positions(new[] { 60, 60, 60, 60 }, 1000, 10, 48, out int sTop);
        Assert.Equal(730, tops[0]);
        Assert.Equal(730 - 10 - 48, sTop);
    }

    [Fact]
    public void Toast_suresi_fare_ustundeyken_durur()
    {
        var t = new ToastTimer(1000);
        t.Advance(400, false);
        Assert.Equal(0.6f, t.Remaining, 3);
        t.Advance(5000, true); // üstünde: ilerlemez
        Assert.Equal(400, t.ElapsedMs);
        Assert.False(t.Expired);
        t.Advance(600, false);
        Assert.True(t.Expired);
        Assert.Equal(0f, t.Remaining);
    }

    [Fact]
    public void Toast_suresiz_bildirim_kapanmaz()
    {
        var t = new ToastTimer(0);
        t.Advance(100000, false);
        Assert.False(t.Expired);
        Assert.Equal(1f, t.Remaining);
    }

    // ---------------- Animasyonlar kapalı ----------------

    [Fact]
    public void Animasyon_kapaliyken_gecis_aninda_biter()
    {
        With(false, () =>
        {
            var tw = new Tween();
            tw.To(1f, 500, OndaMotion.EaseOutBack);
            Assert.Equal(1f, tw.Value);
            Assert.True(tw.Done);

            var sw = new OndaSwitch();
            sw.Checked = true;
            Assert.Equal(1f, sw.KnobPosition);

            var card = new OndaCard { Hoverable = true };
            card.SetHot(true);
            Assert.Equal(1f, card.HoverValue);
            Assert.True(card.LiftPx > 0);
            card.SetHot(false);
            Assert.Equal(0f, card.HoverValue);
            Assert.Equal(0, card.LiftPx);
        });
    }

    [Fact]
    public void Animasyon_acikken_gecis_adim_adim_ilerler()
    {
        if (!CanAnimate) return;
        With(true, () =>
        {
            var tw = new Tween();
            tw.To(1f, 200);
            Assert.Equal(0f, tw.Value);
            tw.Advance(100);
            Assert.InRange(tw.Value, 0.5f, 1f); // ease-out: yarı sürede yarıdan fazla
            tw.Advance(100);
            Assert.Equal(1f, tw.Value);
            Assert.True(tw.Done);
        });
    }

    // ---------------- Kart ----------------

    [Fact]
    public void Kart_hover_yukselir_ve_basilinca_iner()
    {
        if (!CanAnimate) return;
        With(true, () =>
        {
            var host = new Panel();
            var card = new OndaCard { Hoverable = true, Clickable = true, Dock = DockStyle.None };
            host.Controls.Add(card);
            card.SetBounds(10, 100, 200, 100);
            card.SetHot(true);
            for (int i = 0; i < 20; i++) card.StepMotion(16);
            Assert.Equal(1f, card.HoverValue, 3);
            Assert.Equal(2, card.LiftPx);
            Assert.Equal(98, card.Top);

            // yerleşim kodu mantıksal Y'yi yeniden verirse yükselme üstüne biner
            card.SetBounds(10, 120, 200, 100);
            Assert.Equal(118, card.Top);

            card.SetHot(false);
            for (int i = 0; i < 20; i++) card.StepMotion(16);
            Assert.Equal(120, card.Top);
        });
    }

    [Fact]
    public void Kart_tiklanabilirken_imlec_el_olur()
    {
        var c = new OndaCard { Clickable = true };
        Assert.Equal(Cursors.Hand, c.Cursor);
        Assert.True(c.TabStop);
        c.Clickable = false;
        Assert.False(c.TabStop);
    }

    // ---------------- İskelet ----------------

    [Fact]
    public void Iskelet_satir_duzeni_sabit_aralikli_ve_son_satir_kisa()
    {
        var rects = OndaSkeleton.LineRects(new Rectangle(10, 20, 200, 100), 3, 10, 8);
        Assert.Equal(3, rects.Length);
        Assert.Equal(20, rects[0].Y);
        Assert.Equal(38, rects[1].Y);
        Assert.Equal(56, rects[2].Y);
        Assert.All(rects, r => { Assert.Equal(10, r.X); Assert.Equal(10, r.Height); });
        Assert.Equal(200, rects[0].Width);
        Assert.Equal(120, rects[2].Width); // son satır %60
        Assert.True(rects[1].Width < rects[0].Width);

        var one = OndaSkeleton.LineRects(new Rectangle(0, 0, 100, 50), 1, 10, 8);
        Assert.Equal(100, one[0].Width);
    }

    [Fact]
    public void Iskelet_metin_yuksekligi_satira_gore_ayarlanir()
    {
        var s = new OndaSkeleton { Shape = OndaSkeletonShape.Text, Lines = 2 };
        int h2 = s.Height;
        s.Lines = 4;
        Assert.True(s.Height > h2);
        s.Lines = 99;
        Assert.Equal(20, s.Lines);
    }

    [Fact]
    public void Iskelet_parlamasi_donguyle_ilerler()
    {
        var s = new OndaSkeleton();
        s.StepShimmer(750);
        Assert.Equal(0.5f, s.ShimmerPhase, 3);
        s.StepShimmer(800);
        Assert.InRange(s.ShimmerPhase, 0f, 0.1f);
    }

    // ---------------- Eğriler ----------------

    [Fact]
    public void Esnek_egri_hedefi_asar_ama_sinirlidir_ve_tam_oturur()
    {
        float max = 0;
        for (int i = 0; i <= 100; i++) max = Math.Max(max, OndaMotion.EaseOutBack(i / 100f));
        Assert.InRange(max, 1.05f, 1.25f);
        Assert.Equal(0f, OndaMotion.EaseOutBack(0f), 4);
        Assert.Equal(1f, OndaMotion.EaseOutBack(1f), 4);
    }

    [Fact]
    public void Sallanma_egrisi_genlikle_sinirli_ve_uclarda_sifir()
    {
        Assert.Equal(0f, OndaMotion.Shake(0f, 5f), 4);
        Assert.Equal(0f, OndaMotion.Shake(1f, 5f), 4);
        float peak = 0;
        for (int i = 0; i <= 300; i++) peak = Math.Max(peak, Math.Abs(OndaMotion.Shake(i / 300f, 5f)));
        Assert.InRange(peak, 2f, 5f);
        // sönümlenir: ilk salınım sonuncudan büyük
        float early = 0, late = 0;
        for (int i = 0; i <= 100; i++) early = Math.Max(early, Math.Abs(OndaMotion.Shake(i / 300f, 5f)));
        for (int i = 200; i <= 300; i++) late = Math.Max(late, Math.Abs(OndaMotion.Shake(i / 300f, 5f)));
        Assert.True(early > late);
    }

    [Fact]
    public void Diyalog_acilis_olcegi_96dan_100e_gider()
    {
        Assert.Equal(0.96f, OndaDialogMotion.Scale(0f), 4);
        Assert.Equal(1f, OndaDialogMotion.Scale(1f), 4);
        Assert.InRange(OndaDialogMotion.Scale(0.5f), 0.96f, 1f);
        Assert.True(OndaDialogMotion.DimOpacity(OndaThemeMode.Dark) > OndaDialogMotion.DimOpacity(OndaThemeMode.Light));
    }

    [Fact]
    public void Onay_isareti_cizildikce_uzar()
    {
        var a = new PointF(0, 0); var b = new PointF(10, 0); var c = new PointF(10, 30);
        Assert.Empty(OndaCheckBox.PartialTick(a, b, c, 0f));
        var half = OndaCheckBox.PartialTick(a, b, c, 0.125f); // 5 / 40: ilk kolun yarısı
        Assert.Equal(2, half.Length);
        Assert.Equal(5f, half[1].X, 3);
        var most = OndaCheckBox.PartialTick(a, b, c, 0.5f);   // 20 / 40: ikinci kolda
        Assert.Equal(3, most.Length);
        Assert.Equal(10f, most[2].X, 3);
        Assert.Equal(10f, most[2].Y, 3);
        var full = OndaCheckBox.PartialTick(a, b, c, 1f);
        Assert.Equal(c, full[2]);
    }

    [Fact]
    public void Anahtar_acilirken_topuz_hedefi_asip_oturur()
    {
        if (!CanAnimate) return;
        With(true, () =>
        {
            var host = new Form();
            var sw = new OndaSwitch();
            host.Controls.Add(sw);
            host.Show();
            try
            {
                sw.Checked = true;
                float max = 0;
                for (int i = 0; i < 40; i++) { sw.StepMotion(16); max = Math.Max(max, sw.KnobPosition); }
                Assert.InRange(max, 1.02f, 1.25f);
                Assert.Equal(1f, sw.KnobPosition, 3);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Zorunlu_alan_bos_gecilince_hata_gelir()
    {
        With(false, () =>
        {
            var t = new OndaTextBox { Required = true };
            Assert.False(t.ValidateInput());
            Assert.True(t.HasError);
            Assert.Equal(0f, t.ShakeOffset); // animasyon kapalı: sallanma yok
        });
    }
}
