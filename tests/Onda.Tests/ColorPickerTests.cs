using Xunit;

namespace Onda.Tests;

/// <summary>OndaColorPicker: renk dönüşümleri, hex çözümleme, değer/olay davranışı, panel klavyesi, damlalık hesapları.</summary>
[Collection("Motion")]
public class ColorPickerTests
{
    // ---- Dönüşümler ----

    [Theory]
    [InlineData(255, 0, 0, 0f, 1f, 1f)]
    [InlineData(0, 255, 0, 120f, 1f, 1f)]
    [InlineData(0, 0, 255, 240f, 1f, 1f)]
    [InlineData(255, 255, 255, 0f, 0f, 1f)]
    [InlineData(0, 0, 0, 0f, 0f, 0f)]
    public void ToHsv_bilinen_renkler(int r, int g, int b, float h, float s, float v)
    {
        var (hh, ss, vv) = OndaColorMath.ToHsv(Color.FromArgb(r, g, b));
        Assert.Equal(h, hh, 1);
        Assert.Equal(s, ss, 3);
        Assert.Equal(v, vv, 3);
    }

    [Fact]
    public void Hsv_gidis_donus_her_renkte_kaybetmez()
    {
        for (int r = 0; r < 256; r += 17)
            for (int g = 0; g < 256; g += 17)
                for (int b = 0; b < 256; b += 17)
                {
                    var c = Color.FromArgb(r, g, b);
                    var (h, s, v) = OndaColorMath.ToHsv(c);
                    Assert.Equal(c.ToArgb(), OndaColorMath.FromHsv(h, s, v).ToArgb());
                }
    }

    [Fact]
    public void Hsl_gidis_donus_her_renkte_kaybetmez()
    {
        for (int r = 0; r < 256; r += 15)
            for (int g = 0; g < 256; g += 15)
                for (int b = 0; b < 256; b += 15)
                {
                    var c = Color.FromArgb(r, g, b);
                    var (h, s, l) = OndaColorMath.ToHsl(c);
                    Assert.Equal(c.ToArgb(), OndaColorMath.FromHsl(h, s, l).ToArgb());
                }
    }

    [Fact]
    public void Hsl_bilinen_degerler()
    {
        var (h, s, l) = OndaColorMath.ToHsl(Color.FromArgb(37, 99, 235)); // Onda mavisi
        Assert.Equal(221.2f, h, 0);
        Assert.Equal(0.83f, s, 2);
        Assert.Equal(0.53f, l, 2);
        Assert.Equal(Color.FromArgb(128, 128, 128).ToArgb(), OndaColorMath.FromHsl(0, 0, 0.5f).ToArgb());
    }

    [Fact]
    public void FromHsv_ton_sarilir_ve_degerler_kirpilir()
    {
        Assert.Equal(OndaColorMath.FromHsv(0, 1, 1).ToArgb(), OndaColorMath.FromHsv(360, 1, 1).ToArgb());
        Assert.Equal(OndaColorMath.FromHsv(300, 1, 1).ToArgb(), OndaColorMath.FromHsv(-60, 1, 1).ToArgb());
        Assert.Equal(Color.White.ToArgb(), OndaColorMath.FromHsv(10, -3, 5).ToArgb());
    }

    [Fact]
    public void Byte_yuvarlama_en_yakina()
    {
        Assert.Equal(128, OndaColorMath.Byte(0.5f));
        Assert.Equal(0, OndaColorMath.Byte(-1f));
        Assert.Equal(255, OndaColorMath.Byte(2f));
    }

    // ---- Hex ----

    [Theory]
    [InlineData("#2563EB", 255, 37, 99, 235)]
    [InlineData("2563eb", 255, 37, 99, 235)]
    [InlineData("#26E", 255, 34, 102, 238)]
    [InlineData("#2563EB80", 128, 37, 99, 235)]
    [InlineData("#f008", 136, 255, 0, 0)]
    [InlineData("  #000000 ", 255, 0, 0, 0)]
    public void TryParseHex_gecerli_bicimler(string text, int a, int r, int g, int b)
    {
        Assert.True(OndaColorMath.TryParseHex(text, out var c));
        Assert.Equal(Color.FromArgb(a, r, g, b).ToArgb(), c.ToArgb());
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("#1234567")]
    [InlineData("kırmızı")]
    public void TryParseHex_gecersiz_bicimler(string text) => Assert.False(OndaColorMath.TryParseHex(text, out _));

    [Fact]
    public void ToHex_buyuk_harf_ve_saydamlik()
    {
        Assert.Equal("#2563EB", OndaColorMath.ToHex(Color.FromArgb(37, 99, 235)));
        Assert.Equal("#2563EB", OndaColorMath.ToHex(Color.FromArgb(128, 37, 99, 235)));
        Assert.Equal("#2563EB80", OndaColorMath.ToHex(Color.FromArgb(128, 37, 99, 235), true));
        Assert.Equal("#2563EB", OndaColorMath.ToHex(Color.FromArgb(37, 99, 235), true));
    }

    // ---- Seçici ----

    [Fact]
    public void Value_atanir_metin_hex_olur_ve_olay_gelir()
    {
        using var p = new OndaColorPicker();
        int n = 0;
        p.ValueChanged += (_, _) => n++;
        p.Value = Color.FromArgb(37, 99, 235);
        Assert.Equal("#2563EB", p.Text);
        Assert.Equal(1, n);
        p.Value = Color.FromArgb(37, 99, 235);
        Assert.Equal(1, n);
        p.Value = Color.Empty;
        Assert.Equal("", p.Text);
        Assert.Equal(2, n);
    }

    [Fact]
    public void AllowAlpha_kapaliyken_saydamlik_atilir_acikken_8_hane_yazilir()
    {
        using var p = new OndaColorPicker();
        p.Value = Color.FromArgb(128, 10, 20, 30);
        Assert.Equal(255, p.Value.A);
        Assert.Equal("#0A141E", p.Text);
        p.AllowAlpha = true;
        p.Value = Color.FromArgb(128, 10, 20, 30);
        Assert.Equal("#0A141E80", p.Text);
        p.AllowAlpha = false;
        Assert.Equal(255, p.Value.A);
    }

    [Fact]
    public void Gecersiz_hex_hata_verir_gecerlisi_vermez()
    {
        using var p = new OndaColorPicker();
        p.Text = "zzz";
        Assert.False(p.ValidateInput());
        p.Text = "#abc";
        Assert.True(p.ValidateInput());
    }

    [Fact]
    public void Son_kullanilanlar_tekrarsiz_en_yeni_basta_ve_sinirli()
    {
        OndaColorPicker.ClearRecentColors();
        for (int i = 0; i < 12; i++) OndaColorPicker.Remember(Color.FromArgb(i * 10, 0, 0));
        Assert.Equal(8, OndaColorPicker.RecentColors.Count);
        Assert.Equal(Color.FromArgb(110, 0, 0).ToArgb(), OndaColorPicker.RecentColors[0].ToArgb());
        OndaColorPicker.Remember(Color.FromArgb(50, 0, 0));
        Assert.Equal(8, OndaColorPicker.RecentColors.Count);
        Assert.Equal(Color.FromArgb(50, 0, 0).ToArgb(), OndaColorPicker.RecentColors[0].ToArgb());
        OndaColorPicker.ClearRecentColors();
        Assert.Empty(OndaColorPicker.RecentColors);
    }

    [Fact]
    public void Dil_metinleri_ingilizceye_gecer()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            using var p = new OndaColorPicker();
            Assert.Equal("Choose a color", p.Placeholder);
        }
        finally { OndaStrings.Current = old; }
    }

    // ---- Panel ----

    [Fact]
    public void Panel_oklar_karede_doygunluk_ve_parlakligi_degistirir()
    {
        using var panel = new OndaColorPanel();
        panel.SetColor(Color.FromArgb(37, 99, 235));
        float s = panel.Sat, v = panel.Val;
        panel.HandleKey(new KeyEventArgs(Keys.Right));
        Assert.True(panel.Sat > s);
        panel.HandleKey(new KeyEventArgs(Keys.Down));
        Assert.True(panel.Val < v);
        float s2 = panel.Sat;
        panel.HandleKey(new KeyEventArgs(Keys.Left | Keys.Shift));
        Assert.Equal(s2 - 0.10f, panel.Sat, 2);
    }

    [Fact]
    public void Panel_Ctrl_oklari_tonu_degistirir_ton_sarilir()
    {
        using var panel = new OndaColorPanel();
        panel.SetColor(Color.FromArgb(255, 0, 0));
        panel.HandleKey(new KeyEventArgs(Keys.Left | Keys.Control));
        Assert.Equal(359f, panel.Hue, 1);
        panel.HandleKey(new KeyEventArgs(Keys.Right | Keys.Control));
        Assert.Equal(0f, panel.Hue, 1);
    }

    [Fact]
    public void Panel_gri_renkte_ton_korunur()
    {
        using var panel = new OndaColorPanel();
        panel.SetColor(Color.FromArgb(37, 99, 235));
        float h = panel.Hue;
        panel.SetColor(Color.FromArgb(128, 128, 128));
        Assert.Equal(h, panel.Hue, 3);
    }

    [Fact]
    public void Panel_alan_degerleri_RGB_ve_HSL_arasinda_tutarli()
    {
        using var panel = new OndaColorPanel();
        panel.SetColor(Color.FromArgb(37, 99, 235));
        Assert.Equal(37, panel.FieldValue(ColorField.R));
        Assert.Equal(99, panel.FieldValue(ColorField.G));
        Assert.Equal(235, panel.FieldValue(ColorField.B));
        Assert.Equal(221, panel.FieldValue(ColorField.H));
        Assert.Equal(83, panel.FieldValue(ColorField.S));
        Assert.Equal(53, panel.FieldValue(ColorField.L));
        panel.SetField(ColorField.R, 300);
        Assert.Equal(255, panel.FieldValue(ColorField.R));
        panel.SetField(ColorField.L, 0);
        Assert.Equal(0, panel.Color.R + panel.Color.G + panel.Color.B);
    }

    [Fact]
    public void Panel_olay_yalniz_kullanici_degisikliginde_tetiklenir()
    {
        using var panel = new OndaColorPanel();
        int n = 0;
        panel.ColorChanged += _ => n++;
        panel.SetColor(Color.Red);
        Assert.Equal(0, n);
        panel.HandleKey(new KeyEventArgs(Keys.Up));
        Assert.Equal(1, n);
    }

    [Fact]
    public void Panel_alan_listesi_moda_ve_saydamliga_gore()
    {
        Assert.Equal(new[] { ColorField.Hex }, OndaColorPanel.FieldsOf(ColorMode.Hex, false));
        Assert.Equal(new[] { ColorField.R, ColorField.G, ColorField.B, ColorField.A }, OndaColorPanel.FieldsOf(ColorMode.Rgb, true));
        Assert.Equal(new[] { ColorField.H, ColorField.S, ColorField.L }, OndaColorPanel.FieldsOf(ColorMode.Hsl, false));
    }

    [Fact]
    public void Panel_yuksekligi_saydamlik_ve_listelere_gore_buyur()
    {
        using var panel = new OndaColorPanel();
        int h0 = panel.PreferredHeight;
        panel.SetLists(null, new[] { Color.Red });
        Assert.True(panel.PreferredHeight > h0);
        int h1 = panel.PreferredHeight;
        panel.SetLists(Enumerable.Repeat(Color.Blue, 10).ToArray(), new[] { Color.Red });
        Assert.True(panel.PreferredHeight > h1);
    }

    [Theory]
    [InlineData(Keys.D5, true, '5')]
    [InlineData(Keys.NumPad7, false, '7')]
    [InlineData(Keys.C, true, 'C')]
    public void Panel_tus_karakter_cevirimi(Keys k, bool hex, char expected) => Assert.Equal(expected, OndaColorPanel.KeyChar(k, hex));

    [Fact]
    public void Panel_harf_tuslari_onaltilik_degilse_yok_sayilir()
    {
        Assert.Null(OndaColorPanel.KeyChar(Keys.C, false));
        Assert.Null(OndaColorPanel.KeyChar(Keys.G, true));
    }

    // ---- Damlalık ----

    [Fact]
    public void Dropper_kaynak_dikdortgeni_imlece_ortalidir()
    {
        var r = OndaEyeDropper.SourceRect(new Point(100, 50));
        Assert.Equal(OndaEyeDropper.Cells, r.Width);
        Assert.Equal(100, r.X + r.Width / 2);
        Assert.Equal(50, r.Y + r.Height / 2);
    }

    [Fact]
    public void Dropper_buyutec_tasinca_cevrilir()
    {
        var bounds = new Rectangle(0, 0, 1000, 800);
        Assert.Equal(new Point(122, 122), OndaEyeDropper.MagnifierOrigin(new Point(100, 100), new Size(150, 180), bounds, 22));
        var o = OndaEyeDropper.MagnifierOrigin(new Point(950, 780), new Size(150, 180), bounds, 22);
        Assert.True(o.X + 150 <= 1000 && o.Y + 180 <= 800);
        Assert.True(o.X < 950 && o.Y < 780);
    }
}
