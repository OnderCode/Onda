using Xunit;

namespace Onda.Tests;

/// <summary>OndaTagBox mantığı: sarma yerleşimi, sürükleme sırası, ekleme kuralları (çizim test edilmez).</summary>
public class TagBoxTests
{
    static OndaTagBox Make(params string[] tags)
    {
        var t = new OndaTagBox { Width = 400 };
        foreach (var s in tags) t.AddTag(s);
        return t;
    }

    // ---- Sarma yerleşimi ----

    [Fact]
    public void Flow_bos_listede_yazi_alani_tum_satiri_kaplar()
    {
        var f = OndaTagBox.Flow(Array.Empty<int>(), 300, 8, 6, 26, 6, 6, 80);
        Assert.Equal(new Rectangle(8, 6, 284, 26), f.Input);
        Assert.Equal(1, f.Rows);
        Assert.Equal(38, f.ContentH);
    }

    [Fact]
    public void Flow_sigmayan_cip_alt_satira_gecer()
    {
        var f = OndaTagBox.Flow(new[] { 100, 100, 100 }, 260, 8, 6, 26, 6, 6, 40);
        Assert.Equal(8, f.Chips[0].X);
        Assert.Equal(114, f.Chips[1].X);
        Assert.Equal(f.Chips[0].Y, f.Chips[1].Y);
        Assert.Equal(8, f.Chips[2].X);
        Assert.Equal(6 + 26 + 6, f.Chips[2].Y);
    }

    [Fact]
    public void Flow_yazi_alanina_yer_kalmazsa_yeni_satira_gecer()
    {
        // 8 + 100 + 6 + 100 = 214; kalan 252 - 220 = 32 < 80
        var f = OndaTagBox.Flow(new[] { 100, 100 }, 260, 8, 6, 26, 6, 6, 80);
        Assert.Equal(2, f.Rows);
        Assert.Equal(8, f.Input.X);
        Assert.Equal(38, f.Input.Y);
        Assert.Equal(6 * 2 + 2 * 26 + 6, f.ContentH);
    }

    [Fact]
    public void Flow_yazi_alani_son_cipin_yanina_konur()
    {
        var f = OndaTagBox.Flow(new[] { 60 }, 400, 8, 6, 26, 6, 6, 80);
        Assert.Equal(1, f.Rows);
        Assert.Equal(74, f.Input.X);
        Assert.Equal(392 - 74, f.Input.Width);
    }

    [Fact]
    public void Flow_cok_genis_cip_satira_sigdirilir()
    {
        var f = OndaTagBox.Flow(new[] { 900 }, 200, 8, 6, 26, 6, 6, 80);
        Assert.Equal(184, f.Chips[0].Width);
    }

    [Fact]
    public void Kutu_yuksekligi_icerige_gore_buyur_ve_MaxLines_ile_sinirlanir()
    {
        var t = new OndaTagBox { Width = 200, MaxLines = 2 };
        int h1 = t.Height;
        for (int i = 0; i < 20; i++) t.AddTag("Etiket numara " + i);
        Assert.True(t.Height > h1);
        int two = 6 * 2 + 2 * 26 + 6;
        Assert.Equal(two, t.Height);
    }

    // ---- Sürükleme sırası ----

    static Rectangle[] Row(int n, int y = 6) => Enumerable.Range(0, n).Select(i => new Rectangle(8 + i * 106, y, 100, 26)).ToArray();

    [Fact]
    public void Birakma_indeksi_ayni_satirda_merkeze_gore()
    {
        var rs = Row(4);
        Assert.Equal(0, OndaTagBox.DropIndexFor(rs, 2, new Point(20, 19), 6));
        Assert.Equal(1, OndaTagBox.DropIndexFor(rs, 2, new Point(130, 19), 6));
        Assert.Equal(3, OndaTagBox.DropIndexFor(rs, 0, new Point(400, 19), 6));
        Assert.Equal(2, OndaTagBox.DropIndexFor(rs, 2, new Point(235, 19), 6)); // kendi yerinde
    }

    [Fact]
    public void Birakma_indeksi_ust_satirdakileri_sayar()
    {
        var rs = new[]
        {
            new Rectangle(8, 6, 100, 26), new Rectangle(114, 6, 100, 26),
            new Rectangle(8, 38, 100, 26), new Rectangle(114, 38, 100, 26),
        };
        // 0. çip, ikinci satırın başına sürüklendi: ilk satırdan başkası yok, ikinci satırda sola düşen yok
        Assert.Equal(1, OndaTagBox.DropIndexFor(rs, 0, new Point(20, 51), 6));
        // ikinci satırın sonuna
        Assert.Equal(3, OndaTagBox.DropIndexFor(rs, 0, new Point(300, 51), 6));
        // 3. çip en başa
        Assert.Equal(0, OndaTagBox.DropIndexFor(rs, 3, new Point(10, 10), 6));
    }

    [Fact]
    public void OrderFor_surukleneni_hedef_siraya_koyar()
    {
        Assert.Equal(new[] { 0, 1, 2, 3 }, OndaTagBox.OrderFor(4, 2, 2));
        Assert.Equal(new[] { 2, 0, 1, 3 }, OndaTagBox.OrderFor(4, 2, 0));
        Assert.Equal(new[] { 1, 2, 3, 0 }, OndaTagBox.OrderFor(4, 0, 3));
    }

    [Fact]
    public void Surukleme_komsulari_kaydirir_ve_birakinca_sirayi_degistirir()
    {
        var t = Make("A", "B", "C", "D");
        _ = t.Handle; // tutamak yoksa animasyon anında biter, sürükleme yine de çalışır
        var r1 = t.Items.Select(x => x.Text).ToArray();
        Assert.Equal(new[] { "A", "B", "C", "D" }, r1);
        int moved = 0;
        t.TagsChanged += (_, _) => moved++;
        Assert.True(t.DragBegin(0, new Point(30, 19)));
        t.DragMove(new Point(260, 19));
        Assert.True(t.IsDragging);
        Assert.True(t.DragDropIndex > 0);
        t.DragEnd(true);
        Assert.False(t.IsDragging);
        Assert.NotEqual("A", t.Items[0].Text);
        Assert.Equal(1, moved);
        Assert.Equal(4, t.Items.Count);
    }

    [Fact]
    public void Esc_iptali_sirayi_degistirmez()
    {
        var t = Make("A", "B", "C");
        int moved = 0;
        t.TagsChanged += (_, _) => moved++;
        Assert.True(t.DragBegin(0, new Point(30, 19)));
        t.DragMove(new Point(300, 19));
        t.DragEnd(false);
        Assert.Equal(new[] { "A", "B", "C" }, t.Tags.ToArray());
        Assert.Equal(0, moved);
    }

    [Fact]
    public void Salt_okunur_ya_da_izinsizse_surukleme_baslamaz()
    {
        var t = Make("A", "B");
        t.AllowReorder = false;
        Assert.False(t.DragBegin(0, new Point(20, 19)));
        t.AllowReorder = true;
        t.ReadOnly = true;
        Assert.False(t.DragBegin(0, new Point(20, 19)));
        Assert.False(Make("A").DragBegin(0, new Point(20, 19))); // tek çip
    }

    [Fact]
    public void MoveTag_taşır_ve_olay_tetikler()
    {
        var t = Make("A", "B", "C");
        int n = 0;
        t.TagsChanged += (_, _) => n++;
        Assert.True(t.MoveTag(0, 2));
        Assert.Equal(new[] { "B", "C", "A" }, t.Tags.ToArray());
        Assert.Equal(1, n);
        Assert.False(t.MoveTag(1, 1));
        Assert.False(t.MoveTag(9, 0));
    }

    // ---- Ekleme kuralları ----

    [Fact]
    public void Ekleme_kirpar_ve_bos_metni_reddeder()
    {
        var t = new OndaTagBox();
        Assert.True(t.AddTag("  VIP  "));
        Assert.Equal("VIP", t.Items[0].Text);
        Assert.False(t.AddTag("   "));
        Assert.False(t.AddTag(""));
        Assert.Single(t.Items);
    }

    [Fact]
    public void Yinelenen_etiket_turkce_harf_ve_buyuk_kucuk_duyarsiz_engellenir()
    {
        var t = new OndaTagBox();
        Assert.True(t.AddTag("İzmir"));
        Assert.False(t.AddTag("izmir"));
        Assert.False(t.AddTag("IZMIR"));
        Assert.True(t.AddTag("Ankara"));
        Assert.Equal(2, t.Items.Count);
    }

    [Fact]
    public void MaxTags_asilamaz()
    {
        var t = new OndaTagBox { MaxTags = 2 };
        Assert.True(t.AddTag("a"));
        Assert.True(t.AddTag("b"));
        Assert.False(t.AddTag("c"));
        Assert.Equal(2, t.Items.Count);
    }

    [Fact]
    public void TagAdding_iptal_edebilir_ve_metni_degistirebilir()
    {
        var t = new OndaTagBox();
        t.TagAdding += (_, e) =>
        {
            if (e.Text == "yasak") e.Cancel = true;
            else e.Text = e.Text.ToUpperInvariant();
        };
        Assert.False(t.AddTag("yasak"));
        Assert.True(t.AddTag("vip"));
        Assert.Equal("VIP", t.Items[0].Text);
    }

    [Fact]
    public void TagsChanged_ekleme_silme_ve_temizlemede_gelir()
    {
        var t = new OndaTagBox();
        int n = 0;
        t.TagsChanged += (_, _) => n++;
        t.AddTag("a");
        t.AddTag("b");
        Assert.Equal(2, n);
        Assert.True(t.RemoveTag("A"));
        Assert.Equal(3, n);
        t.ClearTags();
        Assert.Equal(4, n);
        Assert.Empty(t.Items);
    }

    [Fact]
    public void Tags_canli_gorunum_ve_SetTags_yinelenenleri_atlar()
    {
        var t = new OndaTagBox();
        t.SetTags(new[] { "a", "b", "A", "c" });
        Assert.Equal(new[] { "a", "b", "c" }, t.Tags.ToArray());
        t.Tags.Add("d");
        t.Tags.Remove("b");
        Assert.Equal(new[] { "a", "c", "d" }, t.Tags.ToArray());
        Assert.True(t.Tags.Contains("C"));
    }

    [Fact]
    public void Renk_ve_Tag_verisi_korunur()
    {
        var t = new OndaTagBox();
        var tag = t.Items.Add("VIP", Color.Crimson);
        tag.Tag = 42;
        Assert.True(t.Items[0].HasColor);
        Assert.Equal(42, t.Items[0].Tag);
        Assert.False(new OndaTag("x").HasColor);
    }

    [Fact]
    public void AutoColor_ayni_metne_hep_ayni_rengi_verir()
    {
        var t = new OndaTagBox { AutoColor = true };
        t.InputText = "Toptan,";
        var u = new OndaTagBox { AutoColor = true };
        u.InputText = "toptan,";
        Assert.True(t.Items[0].HasColor);
        Assert.Equal(t.Items[0].Color, u.Items[0].Color);
        var a = OndaTag.PaletteColor(3);
        Assert.Equal(a, OndaTag.PaletteColor(3 + OndaTag.Palette.Count));
        Assert.Equal(a, OndaTag.PaletteColor(3 - OndaTag.Palette.Count));
    }

    [Fact]
    public void TagValidator_gecersiz_cipi_isaretler()
    {
        var t = new OndaTagBox { TagValidator = OndaRules.Email };
        t.AddTag("a@b.com");
        Assert.False(t.HasInvalidTags);
        t.AddTag("yanlis");
        Assert.True(t.HasInvalidTags);
        t.RemoveTag("yanlis");
        Assert.False(t.HasInvalidTags);
    }

    [Fact]
    public void Yazi_alani_virgul_ve_yapistirmayi_etikete_cevirir()
    {
        var t = new OndaTagBox();
        t.Suggestions.Add(new OndaTag("VIP", Color.Gold));
        t.InputText = "toptan, bayi; vip\nkalan";
        Assert.Equal(new[] { "toptan", "bayi", "VIP" }, t.Tags.ToArray());
        Assert.Equal("kalan", t.InputText);
        Assert.True(t.Items[2].HasColor); // öneriden rengi aldı
    }

    [Fact]
    public void AllowCustom_kapaliyken_yalniz_listedekiler_eklenir()
    {
        var t = new OndaTagBox { AllowCustom = false };
        t.Suggestions.Add(new OndaTag("Toptan"));
        t.InputText = "xyz, toptan,";
        Assert.Equal(new[] { "Toptan" }, t.Tags.ToArray());
    }

    [Fact]
    public void Silme_ve_ekleme_cokluklarinda_yuksek_kutu_dogru_kalir()
    {
        var t = new OndaTagBox { Width = 160, MaxLines = 5 };
        for (int i = 0; i < 12; i++) t.AddTag("etiket " + i);
        int tall = t.Height;
        t.ClearTags();
        Assert.True(t.Height < tall);
        Assert.Equal(38, t.Height);
    }

    [Fact]
    public void Erisilebilirlik_liste_ve_ogeler()
    {
        var t = Make("a", "b");
        var acc = t.AccessibilityObject;
        Assert.Equal(AccessibleRole.List, acc.Role);
        Assert.Equal(2, acc.GetChildCount());
        Assert.Equal("a", acc.GetChild(0)!.Name);
        Assert.Equal(AccessibleRole.ListItem, acc.GetChild(1)!.Role);
        acc.GetChild(0)!.DoDefaultAction();
        Assert.Equal(new[] { "b" }, t.Tags.ToArray());
    }
}
