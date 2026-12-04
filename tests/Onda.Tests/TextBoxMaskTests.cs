using Xunit;

namespace Onda.Tests;

/// <summary>OndaMask motoru (uygula, sil, yapıştır, tamamlanma, Türkçe büyütme, kaçış) ve OndaTextBox çok satır/maske kısıtları.</summary>
[Collection("Motion")]
public class TextBoxMaskTests
{
    [Theory]
    [InlineData("00000", "34", "34")]
    [InlineData("00000", "34a7b21", "34721")]
    [InlineData("00000", "3472199", "34721")]
    [InlineData("00.00.0000", "1", "1")]
    [InlineData("00.00.0000", "12", "12.")]
    [InlineData("00.00.0000", "1203", "12.03.")]
    [InlineData("00.00.0000", "12032024", "12.03.2024")]
    [InlineData("00.00.0000", "12.03.2024", "12.03.2024")]
    [InlineData("LLL-0000000", "abc1234567", "ABC-1234567")]
    [InlineData("LLL-0000000", "ab1", "AB")]
    [InlineData("(000) 000", "5551", "(555) 1")]
    public void Apply_sabitleri_ekler_ve_uymayani_atar(string mask, string input, string expected)
        => Assert.Equal(expected, new OndaMask(mask).Apply(input));

    [Fact]
    public void Bos_girdi_bos_cikar_sabit_eklenmez()
        => Assert.Equal("", new OndaMask("(000) 000").Apply(""));

    [Fact]
    public void Bos_maske_hicbir_sey_yapmaz()
    {
        var m = new OndaMask("");
        Assert.True(m.IsEmpty);
        Assert.Equal("abc 12", m.Apply("abc 12"));
        Assert.True(m.IsComplete("x"));
    }

    [Fact]
    public void Turkce_harfler_dogru_buyur()
    {
        var m = new OndaMask("LLLL");
        Assert.Equal("İĞÜŞ", m.Apply("iğüş"));
        Assert.Equal("IĞÜŞ", m.Apply("ığüş"));
        var a = new OndaMask("AAAA");
        Assert.Equal("İ1Ç2", a.Apply("i1ç2"));
    }

    [Fact]
    public void Kacis_karakteri_sonrakini_sabit_yapar()
    {
        var m = new OndaMask(@"\0 00");
        Assert.Equal("0 12", m.Apply("12"));   // baştaki 0 sabit
        Assert.Equal("12", m.Strip("0 12"));
        var l = new OndaMask(@"\L-00");
        Assert.Equal("L-12", l.Apply("12"));
        Assert.Equal("12", l.Strip("L-12"));
    }

    [Fact]
    public void Strip_yalniz_ham_karakterleri_verir()
    {
        Assert.Equal("12032024", new OndaMask("00.00.0000").Strip("12.03.2024"));
        Assert.Equal("ABC1234567", new OndaMask("LLL-0000000").Strip("ABC-1234567"));
        Assert.Equal("5551", new OndaMask("(000) 000").Strip("(555) 1"));
    }

    [Fact]
    public void Tamamlanma_zorunlu_yerlere_bakar()
    {
        var m = new OndaMask("00000");
        Assert.False(m.IsComplete("3472"));
        Assert.True(m.IsComplete("34721"));
        var opt = new OndaMask("0000-99");   // son iki hane isteğe bağlı
        Assert.False(opt.IsComplete("123"));
        Assert.True(opt.IsComplete("1234"));
        Assert.True(opt.IsComplete("1234-5"));
        Assert.Equal(4, opt.RequiredCount);
        Assert.Equal(6, opt.SlotCount);
    }

    [Fact]
    public void Yazma_imleci_sabitin_otesine_tasir()
    {
        var m = new OndaMask("00.00.0000");
        string t = m.Replace("1", 1, 0, "2", out int caret);
        Assert.Equal("12.", t);
        Assert.Equal(3, caret);
        t = m.Replace(t, caret, 0, "0", out caret);
        Assert.Equal("12.0", t);
        Assert.Equal(4, caret);
    }

    [Fact]
    public void Uymayan_tus_metni_degistirmez()
    {
        var m = new OndaMask("00000");
        Assert.Equal("12", m.Replace("12", 2, 0, "x", out int caret));
        Assert.Equal(2, caret);
    }

    [Fact]
    public void Backspace_sabitlerin_uzerinden_atlar()
    {
        var m = new OndaMask("00.00.0000");
        int caret = 3;
        string t = m.Backspace("12.", ref caret);   // '.' değil '2' silinir
        Assert.Equal("1", t);
        Assert.Equal(1, caret);
        caret = 6;
        t = m.Backspace("12.03.", ref caret);
        Assert.Equal("12.0", t);
        Assert.Equal(4, caret);
        caret = 0;
        Assert.Equal("12.", m.Backspace("12.", ref caret));
    }

    [Fact]
    public void Ortadan_silince_kalanlar_kayar()
    {
        var m = new OndaMask("00.00.0000");
        int caret = 2;
        string t = m.Backspace("12.03.2024", ref caret);   // '2' silinir: 1 03 2024 → 10.32.024
        Assert.Equal("10.32.024", t);
        Assert.Equal(1, caret);
        caret = 0;
        t = m.DeleteForward("12.03.2024", ref caret);
        Assert.Equal("20.32.024", t);
        Assert.Equal(0, caret);
    }

    [Fact]
    public void Yapistirma_maskeye_suzulur()
    {
        var m = new OndaMask("LLL-0000000");
        Assert.Equal("ABC-1234567", m.Replace("", 0, 0, "abc 12-34567xx", out _));
        Assert.Equal("ABC-12", m.Replace("ABC-", 4, 0, "12", out int caret));
        Assert.Equal(6, caret);
        var d = new OndaMask("00.00.0000");
        Assert.Equal("01.02.2024", d.Replace("", 0, 0, "01/02/2024", out _));
    }

    [Fact]
    public void Secili_metin_yazilanla_degisir()
    {
        var m = new OndaMask("00000");
        Assert.Equal("19995", m.Replace("12345", 1, 3, "999", out _));
        Assert.Equal("1995", m.Replace("12345", 1, 3, "99", out _));
    }

    // -------- OndaTextBox --------

    [Fact]
    public void Multiline_yuksekligi_MinLines_ile_buyur()
    {
        var tb = new OndaTextBox { Label = "Açıklama", Multiline = true };
        Assert.True(tb.IsMultiline);
        int h3 = tb.Height;
        Assert.True(h3 > new OndaTextBox { Label = "Açıklama" }.Height);
        tb.MinLines = 6;
        Assert.True(tb.Height > h3);
        tb.MinLines = 3;
        Assert.Equal(h3, tb.Height);
        tb.Multiline = false;
        Assert.Equal(new OndaTextBox { Label = "Açıklama" }.Height, tb.Height);
    }

    [Fact]
    public void Multiline_yukseklik_serbest_ayarlanir_tek_satirda_kilitli()
    {
        var tb = new OndaTextBox { Multiline = true, MinLines = 2 };
        tb.Height = 240;
        Assert.Equal(240, tb.Height);
        var single = new OndaTextBox();
        int h = single.Height;
        single.Height = 240;
        Assert.Equal(h, single.Height);
    }

    [Theory]
    [InlineData(OndaInputKind.Tckn)]
    [InlineData(OndaInputKind.Iban)]
    [InlineData(OndaInputKind.Money)]
    [InlineData(OndaInputKind.Password)]
    public void Multiline_Text_disindaki_turlerde_etkisiz(OndaInputKind kind)
    {
        var tb = new OndaTextBox { Kind = kind, Multiline = true };
        Assert.True(tb.Multiline);
        Assert.False(tb.IsMultiline);
        Assert.Equal(new OndaTextBox { Kind = kind }.Height, tb.Height);
    }

    [Fact]
    public void Kind_Text_olunca_Multiline_yeniden_etkin()
    {
        var tb = new OndaTextBox { Kind = OndaInputKind.Tckn, Multiline = true };
        tb.Kind = OndaInputKind.Text;
        Assert.True(tb.IsMultiline);
    }

    [Fact]
    public void Maske_yazilan_metni_suzer_ve_CleanText_sabitsiz_verir()
    {
        var tb = new OndaTextBox { Mask = "00.00.0000" };
        tb.Text = "12032024";
        Assert.Equal("12.03.2024", tb.Text);
        Assert.Equal("12032024", tb.CleanText);
        Assert.True(tb.MaskCompleted);
    }

    [Fact]
    public void Maske_tamamlanmamissa_gecersiz()
    {
        var tb = new OndaTextBox { Mask = "00000" };
        tb.Text = "347";
        Assert.False(tb.MaskCompleted);
        Assert.False(tb.ValidateInput());
        Assert.Equal(OndaStrings.Current.MaskIncomplete, tb.ErrorText);
        tb.Text = "34721";
        Assert.True(tb.ValidateInput());
        tb.Clear();
        Assert.True(tb.ValidateInput());   // boş + zorunlu değil
    }

    [Fact]
    public void Maske_Text_disinda_yok_sayilir()
    {
        var tb = new OndaTextBox { Kind = OndaInputKind.Tckn, Mask = "00 00" };
        tb.Text = "12345678901";
        Assert.Equal("12345678901", tb.Text);
        Assert.True(tb.MaskCompleted);
        Assert.Equal("12345678901", tb.CleanText);
    }

    [Fact]
    public void Maske_sonradan_verilince_mevcut_metin_suzulur()
    {
        var tb = new OndaTextBox { Text = "abc1234567" };
        tb.Mask = "LLL-0000000";
        Assert.Equal("ABC-1234567", tb.Text);
    }

    [Fact]
    public void Maske_hata_metni_Ingilizceye_gecer()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("Fill in the whole field.", OndaStrings.Current.MaskIncomplete);
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void MaxLength_Kind_Text_ayarlanirsa_ezilmez()
    {
        var tb = new OndaTextBox { MaxLength = 200 };
        tb.Kind = OndaInputKind.Text;
        Assert.Equal(200, tb.MaxLength);
    }
}
