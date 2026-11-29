using Xunit;

namespace Onda.Tests;

/// <summary>Avatar, rozet, ilerleme, boş durum ve puanlama: çizilmeyen mantık (baş harf, renk, yerleşim, değer, klavye).</summary>
public class PrimitivesTests
{
    // ---------------- Avatar ----------------

    [Theory]
    [InlineData("ilker şahin", "İŞ")]
    [InlineData("Abdurrahman Önder", "AÖ")]
    [InlineData("ayşe", "A")]
    [InlineData("ışık çelik özdemir", "IÖ")]
    [InlineData("", "?")]
    [InlineData(null, "?")]
    public void Avatar_bas_harfler_turkce_buyuk_harfle(string? name, string expected)
        => Assert.Equal(expected, OndaAvatar.InitialsOf(name));

    [Fact]
    public void Avatar_rengi_addan_kararli_ve_buyuk_kucuk_harften_bagimsiz()
    {
        int a = AvatarPainter.PaletteIndex("Ayşe Yılmaz");
        Assert.Equal(a, AvatarPainter.PaletteIndex("Ayşe Yılmaz"));
        Assert.Equal(a, AvatarPainter.PaletteIndex("  ayşe yılmaz "));
        Assert.InRange(a, 0, 7);
        Assert.Equal(-1, AvatarPainter.PaletteIndex(""));
        // farklı adlar paletin birden çok rengine dağılır
        var set = new HashSet<int>();
        foreach (var n in new[] { "Ali", "Veli", "Ayşe", "Fatma", "Mehmet", "Zeynep", "Burak", "Elif", "Can", "Deniz" })
            set.Add(AvatarPainter.PaletteIndex(n));
        Assert.True(set.Count >= 4);
    }

    [Fact]
    public void Avatar_boyutu_kontrol_boyutunu_belirler_ve_durum_adi_erisilebilirlige_yazilir()
    {
        using var a = new OndaAvatar { FullName = "Ayşe Yılmaz", AvatarSize = 56, Presence = OndaPresence.Busy };
        Assert.Equal(a.Width, a.Height);
        Assert.Equal("Ayşe Yılmaz, Meşgul", a.AccessibleName);
    }

    [Fact]
    public void Avatar_grubu_sigmayanlari_artiya_toplar()
    {
        Assert.Equal((3, 0), OndaAvatarGroup.Split(3, 0, 4));
        Assert.Equal((4, 2), OndaAvatarGroup.Split(6, 0, 4));
        Assert.Equal((3, 12), OndaAvatarGroup.Split(3, 12, 4));
        Assert.Equal((4, 13), OndaAvatarGroup.Split(4, 13, 4));
        Assert.Equal((0, 0), OndaAvatarGroup.Split(0, 0, 4));
    }

    [Fact]
    public void Avatar_grubu_genisligi_binmeye_gore_hesaplanir()
    {
        // 3 yuvarlak, çap 32, %25 binme → adım 24: 2*24 + 32
        Assert.Equal(80, OndaAvatarGroup.TotalWidth(3, 32, 0.25f));
        Assert.Equal(0, OndaAvatarGroup.TotalWidth(0, 32, 0.25f));
        Assert.Equal(32, OndaAvatarGroup.TotalWidth(1, 32, 0.25f));
        using var g = new OndaAvatarGroup { Names = new[] { "A", "B", "C", "D", "E", "F" }, MaxVisible = 4, AvatarSize = 32 };
        // 4 avatar + "+2" = 5 yuvarlak
        Assert.True(g.Width >= OndaAvatarGroup.TotalWidth(5, 32, g.Overlap));
    }

    // ---------------- Rozet ----------------

    [Theory]
    [InlineData(3, 99, "3")]
    [InlineData(99, 99, "99")]
    [InlineData(100, 99, "99+")]
    [InlineData(120, 9, "9+")]
    public void Rozet_sayisi_ust_sinirda_arti_alir(int count, int max, string expected)
        => Assert.Equal(expected, OndaBadge.CountText(count, max, "x"));

    [Fact]
    public void Rozet_sayisiz_metni_aynen_gosterir_ve_metne_gore_boyutlanir()
    {
        Assert.Equal("Aktif", OndaBadge.CountText(-1, 99, "Aktif"));
        using var kisa = new OndaBadge { Text = "Yeni" };
        using var uzun = new OndaBadge { Text = "Onay bekliyor" };
        Assert.True(uzun.Width > kisa.Width);
        Assert.Equal(kisa.Height, uzun.Height);
        using var nokta = new OndaBadge { Text = "Canlı", ShowDot = true };
        using var duz = new OndaBadge { Text = "Canlı" };
        Assert.True(nokta.Width > duz.Width);
    }

    [Fact]
    public void Rozet_yalniz_nokta_kare_olur_ve_sayili_en_az_yuvarlak()
    {
        using var dot = new OndaBadge { ShowDot = true };
        Assert.True(dot.DotOnly);
        Assert.Equal(dot.Width, dot.Height);
        using var one = new OndaBadge { Count = 1 };
        Assert.True(one.Width >= one.Height);
    }

    // ---------------- İlerleme ----------------

    [Theory]
    [InlineData(50f, 0f, 100f, 0.5f)]
    [InlineData(-5f, 0f, 100f, 0f)]
    [InlineData(150f, 0f, 100f, 1f)]
    [InlineData(15f, 10f, 20f, 0.5f)]
    [InlineData(1f, 5f, 5f, 0f)]
    public void Ilerleme_orani_sinirlanir(float v, float min, float max, float expected)
        => Assert.Equal(expected, OndaProgress.Fraction(v, min, max), 3);

    [Fact]
    public void Ilerleme_auto_rengi_doluluga_gore_secilir()
    {
        Assert.Equal(OndaProgressKind.Success, OndaProgress.ResolveKind(OndaProgressKind.Auto, 40, 75, 90));
        Assert.Equal(OndaProgressKind.Warning, OndaProgress.ResolveKind(OndaProgressKind.Auto, 75, 75, 90));
        Assert.Equal(OndaProgressKind.Danger, OndaProgress.ResolveKind(OndaProgressKind.Auto, 95, 75, 90));
        Assert.Equal(OndaProgressKind.Info, OndaProgress.ResolveKind(OndaProgressKind.Info, 99, 75, 90));
    }

    [Fact]
    public void Ilerleme_degeri_sinirlar_olay_atar_ve_yuzde_metni_yazar()
    {
        using var p = new OndaProgress();
        int n = 0;
        p.ValueChanged += (_, _) => n++;
        p.Value = 150;
        Assert.Equal(100f, p.Value);
        p.Value = 100;   // değişmedi
        p.Value = 40;
        Assert.Equal(2, n);
        Assert.Equal(40f, p.Percent);
        Assert.Equal("40%", OndaProgress.PercentText(40.2f));
        Assert.Equal("65%", OndaProgress.PercentText(64.6f));
    }

    [Fact]
    public void Ilerleme_gorunmezken_animasyonsuz_hedefe_oturur()
    {
        using var p = new OndaProgress { Value = 70 };
        Assert.Equal(0.7f, p.ShownFraction, 3);
    }

    [Fact]
    public void Ilerleme_halka_turu_kare_boyut_alir()
    {
        using var p = new OndaProgress { ProgressStyle = OndaProgressStyle.Ring };
        Assert.Equal(p.Width, p.Height);
    }

    // ---------------- Boş durum ----------------

    [Fact]
    public void BosDurum_icerigi_ortalar_ve_dar_alanda_metni_sarar()
    {
        using var e = new OndaEmptyState
        {
            Title = "Henüz kayıt yok",
            Description = "Bu liste şu an boş. İlk kaydı ekleyerek başlayabilirsiniz, sonra burada görünür.",
            PrimaryText = "Yeni kayıt",
            Size = new Size(460, 320),
        };
        e.PerformLayout();
        Assert.False(e.IconRect.IsEmpty);
        Assert.False(e.ButtonsRect.IsEmpty);
        // yatayda ortalı
        Assert.InRange(Math.Abs(e.Width / 2 - (e.TitleRect.X + e.TitleRect.Width / 2)), 0, 2);
        // yukarıdan aşağıya sıra: ikon, başlık, açıklama, düğme
        Assert.True(e.IconRect.Bottom <= e.TitleRect.Top);
        Assert.True(e.TitleRect.Bottom <= e.DescRect.Top);
        Assert.True(e.DescRect.Bottom <= e.ButtonsRect.Top);
        Assert.True(e.ButtonsRect.Bottom <= e.Height);
        int wideH = e.DescRect.Height;

        e.Width = 200;
        e.PerformLayout();
        Assert.True(e.DescRect.Height > wideH);   // dar alanda daha çok satır
        Assert.True(e.DescRect.Width <= 200);
    }

    [Fact]
    public void BosDurum_dugmeler_yalniz_metin_varsa_gorunur_ve_olay_atar()
    {
        using var e = new OndaEmptyState { Size = new Size(400, 260) };
        e.PerformLayout();
        Assert.True(e.ButtonsRect.IsEmpty);
        e.PrimaryText = "Ekle";
        e.SecondaryText = "İçe aktar";
        e.PerformLayout();
        Assert.False(e.ButtonsRect.IsEmpty);
        // ikincil solda, birincil sağda
        var btns = e.Controls.OfType<OndaButton>().Where(b => b.Text.Length > 0).OrderBy(b => b.Left).ToArray();
        Assert.Equal(new[] { "İçe aktar", "Ekle" }, btns.Select(b => b.Text).ToArray());

        int p = 0, s = 0;
        e.PrimaryClick += (_, _) => p++;
        e.SecondaryClick += (_, _) => s++;
        btns[1].PerformClick();
        btns[0].PerformClick();
        Assert.Equal((1, 1), (p, s));
    }

    [Fact]
    public void BosDurum_alcak_alanda_ikon_kuculur()
    {
        using var tall = new OndaEmptyState { Size = new Size(400, 300) };
        using var low = new OndaEmptyState { Size = new Size(400, 150) };
        tall.PerformLayout();
        low.PerformLayout();
        Assert.True(low.IconRect.Width < tall.IconRect.Width);
    }

    // ---------------- Puanlama ----------------

    [Theory]
    [InlineData(3.4f, 5, false, 3f)]
    [InlineData(3.5f, 5, false, 4f)]
    [InlineData(3.3f, 5, true, 3.5f)]
    [InlineData(3.2f, 5, true, 3f)]
    [InlineData(9f, 5, true, 5f)]
    [InlineData(-2f, 5, false, 0f)]
    public void Puan_adima_yuvarlanir_ve_sinirlanir(float v, int max, bool half, float expected)
        => Assert.Equal(expected, OndaRating.Snap(v, max, half));

    [Fact]
    public void Puan_konumdan_tam_ve_yarim_yildiza_cevrilir()
    {
        // yıldız 20, aralık 4 → adım 24
        Assert.Equal(1f, OndaRating.ValueAt(5, 20, 4, 5, false));
        Assert.Equal(1f, OndaRating.ValueAt(15, 20, 4, 5, false));
        Assert.Equal(2f, OndaRating.ValueAt(30, 20, 4, 5, false));
        Assert.Equal(0.5f, OndaRating.ValueAt(5, 20, 4, 5, true));
        Assert.Equal(1f, OndaRating.ValueAt(15, 20, 4, 5, true));
        Assert.Equal(1.5f, OndaRating.ValueAt(24 + 4, 20, 4, 5, true));
        Assert.Equal(5f, OndaRating.ValueAt(500, 20, 4, 5, true));
        Assert.Equal(1f, OndaRating.ValueAt(-3, 20, 4, 5, false));
    }

    [Fact]
    public void Puan_degeri_yuvarlar_olay_atar()
    {
        using var r = new OndaRating { AllowHalf = true };
        int n = 0;
        r.ValueChanged += (_, _) => n++;
        r.Value = 3.7f;
        Assert.Equal(3.5f, r.Value);
        r.Value = 3.5f;   // değişmedi
        Assert.Equal(1, n);
        r.AllowHalf = false;
        Assert.Equal(4f, r.Value);   // tam sayıya yuvarlandı (3.5 → 4)
        r.MaxStars = 3;
        Assert.Equal(3f, r.Value);
    }

    [Fact]
    public void Puan_metni_turkce_virgulle_yazilir()
    {
        Assert.Equal("4,5", OndaRating.ValueText(4.5f));
        Assert.Equal("4", OndaRating.ValueText(4f));
        Assert.Equal("0", OndaRating.ValueText(0f));
    }

    [Fact]
    public void Puan_klavyeyle_degisir_salt_okunurda_degismez()
    {
        using var r = new OndaRating { AllowHalf = true, Value = 2f };
        Key(r, Keys.Right);
        Assert.Equal(2.5f, r.Value);
        Key(r, Keys.Up);
        Assert.Equal(3f, r.Value);
        Key(r, Keys.Left);
        Assert.Equal(2.5f, r.Value);
        Key(r, Keys.End);
        Assert.Equal(5f, r.Value);
        Key(r, Keys.Right);
        Assert.Equal(5f, r.Value);
        Key(r, Keys.Home);
        Assert.Equal(0f, r.Value);
        Key(r, Keys.D4);
        Assert.Equal(4f, r.Value);

        r.ReadOnly = true;
        Key(r, Keys.Home);
        Assert.Equal(4f, r.Value);
        Assert.False(r.TabStop);
    }

    static void Key(OndaRating r, Keys k)
    {
        // OnKeyDown korumalı: gerçek mesaj hattı yerine ProcessCmdKey/OnKeyDown yerine yansıtma
        var m = typeof(Control).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        m.Invoke(r, new object[] { new KeyEventArgs(k) });
    }
}
