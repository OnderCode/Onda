using Xunit;

namespace Onda.Tests;

[Collection("Motion")]
public class ThemeFileTests
{
    // ---- JSON ----

    [Fact]
    public void Varsayilan_tema_gidis_donus_ayni_kalir()
    {
        var t = OndaThemeTokens.Default();
        var back = OndaThemeTokens.FromJson(t.ToJson());
        Assert.True(t.SameAs(back));
    }

    [Fact]
    public void Ozellestirilmis_tema_gidis_donus_ayni_kalir()
    {
        var t = OndaThemeTokens.Default();
        t.Name = "Kurumsal \"gri\"";
        t.IsDark = true; t.Radius = 3; t.FontFamily = "Segoe UI"; t.FontSize = 10.5f; t.Density = OndaDensity.Compact;
        t.Light.Primary = 0x123456; t.Dark.Danger = 0xABCDEF; t.Dark.Background = 0x000001;
        var back = OndaThemeTokens.FromJson(t.ToJson());
        Assert.True(t.SameAs(back));
        Assert.Equal("Kurumsal \"gri\"", back.Name);
        Assert.Equal(0x123456, back.Light.Primary);
        Assert.Equal(OndaDensity.Compact, back.Density);
    }

    [Fact]
    public void Renkler_RRGGBB_olarak_yazilir()
    {
        var json = OndaThemeTokens.Default().ToJson();
        Assert.Contains("\"background\": \"#F3F5F9\"", json);
        Assert.Contains("\"primary\": \"#2563EB\"", json);
        Assert.Contains("\"mode\": \"light\"", json);
    }

    [Theory]
    [InlineData("#FF8800", 0xFF8800)]
    [InlineData("ff8800", 0xFF8800)]
    [InlineData("#f80", 0xFF8800)]
    [InlineData("  #00112233 ", 0x001122)]
    public void Renk_bicimleri_okunur(string text, int expected)
    {
        Assert.True(OndaThemeColor.TryParse(text, out var rgb));
        Assert.Equal(expected, rgb);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    [InlineData("kırmızı")]
    [InlineData("#1234567")]
    public void Gecersiz_renk_reddedilir(string text)
    {
        Assert.False(OndaThemeColor.TryParse(text, out _));
    }

    [Fact]
    public void Bozuk_sozdizimi_varsayilan_doner_ve_ozel_durum_atmaz()
    {
        foreach (var bad in new[] { "", "   ", "{", "[1,2", "{\"radius\": }", "abc", "{\"light\": {\"text\": \"#12", null })
        {
            var t = OndaThemeTokens.FromJson(bad);
            Assert.True(t.SameAs(OndaThemeTokens.Default()), bad ?? "null");
            Assert.False(OndaThemeTokens.TryFromJson(bad, out _), bad ?? "null");
        }
    }

    [Fact]
    public void Kok_nesne_degilse_reddedilir()
    {
        Assert.False(OndaThemeTokens.TryFromJson("[1, 2]", out _));
        Assert.False(OndaThemeTokens.TryFromJson("42", out _));
    }

    [Fact]
    public void Eksik_ve_gecersiz_degerler_varsayilanda_kalir()
    {
        const string json = "{ \"radius\": \"x\", \"density\": \"çok\", \"light\": { \"primary\": \"#00FF00\", \"text\": \"bozuk\", \"yok\": \"#111111\" } }";
        Assert.True(OndaThemeTokens.TryFromJson(json, out var t));
        Assert.Equal(0x00FF00, t.Light.Primary);
        Assert.Equal(OndaThemePalette.DefaultLight().Text, t.Light.Text);
        Assert.Equal(8, t.Radius);
        Assert.Equal(OndaDensity.Normal, t.Density);
        Assert.True(t.Dark.SameAs(OndaThemePalette.DefaultDark()));
    }

    [Fact]
    public void Yorum_sondaki_virgul_tek_tirnak_ve_buyuk_kucuk_harf_kabul_edilir()
    {
        const string json = @"// tema
{
  /* ad */ 'Name': 'Deneme',
  'MODE': 'Dark',
  'radius': 12,
  'fontSize': '11.5',
  'light': { 'Primary': '#112233', },
}";
        Assert.True(OndaThemeTokens.TryFromJson(json, out var t));
        Assert.Equal("Deneme", t.Name);
        Assert.True(t.IsDark);
        Assert.Equal(12, t.Radius);
        Assert.Equal(11.5f, t.FontSize);
        Assert.Equal(0x112233, t.Light.Primary);
    }

    [Fact]
    public void Sinirlar_kisilir()
    {
        Assert.True(OndaThemeTokens.TryFromJson("{\"radius\": 999, \"fontSize\": 2}", out var t));
        Assert.Equal(20, t.Radius);
        Assert.Equal(6f, t.FontSize);
        Assert.Equal("Segoe UI", new OndaThemeTokens { FontFamily = "  " }.FontFamily);
    }

    [Fact]
    public void BOM_ve_unicode_kacisi_okunur()
    {
        Assert.True(OndaThemeTokens.TryFromJson("﻿{\"name\": \"G\\u00f6k\"}", out var t));
        Assert.Equal("Gök", t.Name);
    }

    [Fact]
    public void Palet_adla_okunur_ve_yazilir()
    {
        var p = OndaThemePalette.DefaultLight();
        p["TextMuted"] = 0x010203;
        Assert.Equal(0x010203, p.TextMuted);
        Assert.Equal(p.Primary, p["primary"]);
        Assert.Throws<ArgumentException>(() => p["yok"]);
        Assert.Equal(13, OndaThemePalette.TokenNames.Count);
    }

    [Fact]
    public void Clone_bagimsizdir()
    {
        var a = OndaThemeTokens.Default();
        var b = a.Clone();
        b.Light.Primary = 0x111111; b.Radius = 1;
        Assert.NotEqual(a.Light.Primary, b.Light.Primary);
        Assert.Equal(8, a.Radius);
    }

    // ---- Kontrast ----

    [Fact]
    public void Siyah_beyaz_kontrasti_21dir()
    {
        Assert.Equal(21.0, OndaThemeColor.Contrast(0x000000, 0xFFFFFF), 3);
        Assert.Equal(1.0, OndaThemeColor.Contrast(0x777777, 0x777777), 3);
    }

    [Fact]
    public void Kontrast_simetriktir()
    {
        Assert.Equal(OndaThemeColor.Contrast(0x2563EB, 0xFFFFFF), OndaThemeColor.Contrast(0xFFFFFF, 0x2563EB), 6);
    }

    [Fact]
    public void Bilinen_kontrast_degerleri()
    {
        // #767676 beyaz üzerinde WCAG AA sınırında (4.54)
        Assert.Equal(4.54, OndaThemeColor.Contrast(0x767676, 0xFFFFFF), 2);
        Assert.True(OndaThemeColor.IsReadable(0x767676, 0xFFFFFF));
        Assert.False(OndaThemeColor.IsReadable(0x808080, 0xFFFFFF));
    }

    [Fact]
    public void Varsayilan_paletlerde_kontrast_uyarisi_yoktur()
    {
        Assert.Empty(OndaThemePalette.DefaultLight().ContrastIssues());
        // koyu varsayılanda yalnız vurgu üstü beyaz yazı 4,5:1 sınırının hemen altındadır (4,4)
        Assert.All(OndaThemePalette.DefaultDark().ContrastIssues(), i => Assert.Equal("onPrimary", i.ForegroundToken));
    }

    [Fact]
    public void Dusuk_kontrastli_metin_uyari_verir()
    {
        var p = OndaThemePalette.DefaultLight();
        p.Text = 0xCCCCCC;
        var issues = p.ContrastIssues();
        Assert.Contains(issues, i => i.ForegroundToken == "text" && i.BackgroundToken == "background");
        Assert.All(issues, i => Assert.True(i.Ratio < 4.5));
    }

    [Fact]
    public void Vurgu_ustu_yazi_denetlenir()
    {
        var p = OndaThemePalette.DefaultLight();
        p.Primary = 0xFFFF00; p.OnPrimary = 0xFFFFFF;
        Assert.Contains(p.ContrastIssues(), i => i.ForegroundToken == "onPrimary");
    }

    // ---- OndaTheme entegrasyonu ----

    static void Restore(OndaThemeTokens original) => OndaTheme.Apply(original);

    [Fact]
    public void Export_Apply_gidis_donus()
    {
        var original = OndaTheme.Export();
        try
        {
            var t = OndaTheme.Export();
            t.IsDark = true; t.Radius = 14; t.Dark.Primary = 0x00AA55; t.Dark.Background = 0x010203;
            OndaTheme.Apply(t);
            Assert.Equal(OndaThemeMode.Dark, OndaTheme.Mode);
            Assert.Equal(14, OndaTheme.Radius);
            Assert.Equal(Color.FromArgb(255, 0x01, 0x02, 0x03), OndaTheme.Colors.Background);
            Assert.Equal(Color.FromArgb(255, 0x00, 0xAA, 0x55), OndaTheme.Colors.Primary);
            var back = OndaTheme.Export();
            Assert.True(t.SameAs(back));
            OndaTheme.Toggle();            // özel belirteçlerin açık paletine geçer
            Assert.Equal(OndaThemeMode.Light, OndaTheme.Mode);
            Assert.Equal(Color.FromArgb(255, (t.Light.Background >> 16) & 255, (t.Light.Background >> 8) & 255, t.Light.Background & 255), OndaTheme.Colors.Background);
        }
        finally { Restore(original); }
    }

    [Fact]
    public void Apply_yogunlugu_saklar()
    {
        var original = OndaTheme.Export();
        try
        {
            var t = OndaTheme.Export();
            t.Density = OndaDensity.Comfortable;
            OndaTheme.Apply(t);
            Assert.Equal(OndaDensity.Comfortable, OndaTheme.Density);
            Assert.Equal(1.15f, OndaTheme.DensityScale);
            Assert.Equal(OndaDensity.Comfortable, OndaTheme.Export().Density);
        }
        finally { Restore(original); }
    }

    [Fact]
    public void Apply_Changed_olayini_tetikler()
    {
        var original = OndaTheme.Export();
        int n = 0;
        void H(object? s, EventArgs e) => n++;
        OndaTheme.Changed += H;
        try { OndaTheme.Apply(OndaTheme.Export()); }
        finally { OndaTheme.Changed -= H; Restore(original); }
        Assert.Equal(1, n);
    }

    [Fact]
    public void Yeni_vurgu_rengi_ozel_paleti_birakir()
    {
        var original = OndaTheme.Export();
        try
        {
            var t = OndaTheme.Export();
            t.Light.Background = 0x112233;
            OndaTheme.Apply(t);
            OndaTheme.Apply(OndaThemeMode.Light, Color.Purple);
            Assert.NotEqual(Color.FromArgb(255, 0x11, 0x22, 0x33), OndaTheme.Colors.Background);
            Assert.Equal(Color.Purple.ToArgb(), OndaTheme.Colors.Primary.ToArgb());
        }
        finally { Restore(original); }
    }

    [Fact]
    public void SaveFile_ve_LoadFile_gidis_donus()
    {
        var original = OndaTheme.Export();
        var path = Path.Combine(Path.GetTempPath(), "onda-tema-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var t = OndaTheme.Export();
            t.Radius = 5; t.Light.Primary = 0x336699;
            OndaTheme.Apply(t);
            OndaTheme.SaveFile(path);
            OndaTheme.Apply(OndaThemeTokens.Default());
            Assert.True(OndaTheme.LoadFile(path));
            Assert.Equal(5, OndaTheme.Radius);
            Assert.Equal(0x336699, OndaTheme.Export().Light.Primary);
        }
        finally { if (File.Exists(path)) File.Delete(path); Restore(original); }
    }

    [Fact]
    public void LoadFile_bozuk_ya_da_olmayan_dosyada_false_doner_ve_tema_degismez()
    {
        var original = OndaTheme.Export();
        var path = Path.Combine(Path.GetTempPath(), "onda-bozuk-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            Assert.False(OndaTheme.LoadFile(path));
            File.WriteAllText(path, "{ bozuk");
            int radius = OndaTheme.Radius;
            Assert.False(OndaTheme.LoadFile(path));
            Assert.Equal(radius, OndaTheme.Radius);
        }
        finally { if (File.Exists(path)) File.Delete(path); Restore(original); }
    }

    [Fact]
    public void Yazi_boyutu_degisince_tema_yazi_tipi_yenilenir()
    {
        var original = OndaTheme.Export();
        try
        {
            var before = OndaTheme.Font.SizeInPoints;
            var t = OndaTheme.Export();
            t.FontSize = 12f;
            OndaTheme.Apply(t);
            Assert.Equal(12f, OndaTheme.Font.SizeInPoints, 1);
            Assert.True(OndaTheme.FontHeader.SizeInPoints > 18f);
            Assert.Equal(12f, OndaTheme.Export().FontSize, 2);
            Assert.NotEqual(before, OndaTheme.Font.SizeInPoints);
        }
        finally { Restore(original); }
        Assert.Equal(original.FontSize, OndaTheme.Font.SizeInPoints, 2);
    }
}
