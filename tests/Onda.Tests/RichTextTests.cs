using Xunit;

namespace Onda.Tests;

/// <summary>OndaRichTextEditor: RTF → HTML çevirisi ve biçim uygulama (RichTextBox tek iş parçacıklı STA gerektirir).</summary>
public class RichTextTests
{
    /// <summary>İşi STA iş parçacığında çalıştırır (RichTextBox OLE gerektirir); istisnayı çağırana taşır.</summary>
    static void Sta(Action body)
    {
        Exception? error = null;
        var t = new Thread(() => { try { body(); } catch (Exception ex) { error = ex; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }

    static OndaRichTextEditor Make()
    {
        var e = new OndaRichTextEditor { Size = new Size(500, 300) };
        _ = e.Box.Handle;           // yazı alanının sapını oluştur
        return e;
    }

    // ---- RTF → HTML (saf) ----

    [Fact]
    public void Html_kalin_italik_ve_paragraf()
    {
        const string rtf = @"{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}\fs20 Merhaba \b d\u252?nya\b0  \i eğ\i0\par ikinci\par}";
        // \u252 = ü ; "eğ" doğrudan Unicode
        Assert.Equal("<p>Merhaba <strong>dünya</strong> <em>eğ</em></p><p>ikinci</p>", OndaRichTextEditor.RtfToHtml(rtf));
    }

    [Fact]
    public void Html_renk_altcizili_ustcizili_ve_boyut()
    {
        const string rtf = @"{\rtf1\ansi{\colortbl ;\red255\green0\blue0;\red0\green128\blue0;}\fs20 a \cf1 kırmızı\cf0  \ul alt\ulnone  \strike üst\strike0  \fs40 büyük\fs20\par}";
        var html = OndaRichTextEditor.RtfToHtml(rtf);
        Assert.Contains("<span style=\"color:#ff0000;\">k", html);
        Assert.Contains("<u>alt</u>", html);
        Assert.Contains("<s>üst</s>", html);
        Assert.Contains("<span style=\"font-size:20pt;\">büyük</span>", html);
        Assert.DoesNotContain("font-size:10", html);    // varsayılan boyut yazılmaz
    }

    [Fact]
    public void Html_ozel_karakterler_kacirilir_ve_satir_sonu()
    {
        const string rtf = @"{\rtf1\ansi a<b>&""q"" \line sonra\par}";
        Assert.Equal("<p>a&lt;b&gt;&amp;&quot;q&quot; <br>sonra</p>", OndaRichTextEditor.RtfToHtml(rtf));
    }

    [Fact]
    public void Html_madde_isareti_liste_olur()
    {
        const string rtf = @"{\rtf1\ansi{\fonttbl{\f0 Arial;}{\f1 Symbol;}}normal\par" +
                           @"\pard{\pntext\f1\'B7\tab}{\*\pn\pnlvlblt\pnf1\pnindent0{\pntxtb\'B7}}\fi-720\li720 bir\par" +
                           @"{\pntext\f1\'B7\tab}{\*\pn\pnlvlblt\pnf1\pnindent0{\pntxtb\'B7}}\fi-720\li720 iki\par" +
                           @"\pard sonra\par}";
        Assert.Equal("<p>normal</p><ul><li>bir</li><li>iki</li></ul><p>sonra</p>", OndaRichTextEditor.RtfToHtml(rtf));
    }

    [Fact]
    public void Html_hizalama_ve_bos_paragraf()
    {
        const string rtf = @"{\rtf1\ansi\qc orta\par\pard\qr sağ\par\pard\par}";
        var html = OndaRichTextEditor.RtfToHtml(rtf);
        Assert.StartsWith("<p style=\"text-align:center\">orta</p><p style=\"text-align:right\">sağ</p>", html);
        Assert.EndsWith("<p><br></p>", html);
    }

    [Fact]
    public void Html_kod_sayfasi_karakterleri()
    {
        const string rtf = @"{\rtf1\ansi\ansicpg1254 \'dd\'fe\'f0\'e7 \'d0\par}";   // İşğç Ğ (1254)
        var text = OndaRichTextEditor.RtfToHtml(rtf);
        if (OndaCsv.Turkish1254.CodePage == 1254) Assert.Equal("<p>İşğç Ğ</p>", text);
    }

    [Fact]
    public void Html_gecersiz_girdi_bos_doner()
    {
        Assert.Equal("", OndaRichTextEditor.RtfToHtml(null));
        Assert.Equal("", OndaRichTextEditor.RtfToHtml(""));
        Assert.Equal("", OndaRichTextEditor.RtfToHtml("düz metin"));
    }

    [Fact]
    public void Html_fonttbl_ve_bilinmeyen_hedefler_atlanir()
    {
        const string rtf = @"{\rtf1\ansi{\fonttbl{\f0\fnil Arial;}}{\*\generator Riched20 10.0;}{\info{\title gizli}}\viewkind4 görünen\par}";
        Assert.Equal("<p>görünen</p>", OndaRichTextEditor.RtfToHtml(rtf));
    }

    // ---- Düzenleyici ----

    [Fact]
    public void Kalin_uygulanir_html_ve_olay()
    {
        Sta(() =>
        {
            using var e = Make();
            int changed = 0;
            e.ContentChanged += (_, _) => changed++;
            e.Text = "merhaba dünya";
            Assert.Equal("merhaba dünya", e.Text);
            e.Select(0, 7);
            e.ToggleStyle(FontStyle.Bold);
            Assert.True(e.SelectionBold);
            Assert.Contains("<strong>merhaba</strong>", e.Html);
            Assert.DoesNotContain("<strong>dünya", e.Html);
            Assert.True(changed >= 1);
            e.ToggleStyle(FontStyle.Bold);              // ikinci basış kapatır
            Assert.False(e.SelectionBold);
            Assert.DoesNotContain("<strong>", e.Html);
        });
    }

    [Fact]
    public void Italik_altcizili_ve_ustcizili()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "abc";
            e.SelectAll();
            e.ToggleStyle(FontStyle.Italic);
            e.ToggleStyle(FontStyle.Underline);
            e.ToggleStyle(FontStyle.Strikeout);
            var html = e.Html;
            Assert.Contains("<em>", html);
            Assert.Contains("<u>", html);
            Assert.Contains("<s>", html);
            Assert.Contains("abc", html);
            Assert.True(e.SelectionItalic);
            Assert.True(e.SelectionUnderline);
        });
    }

    [Fact]
    public void Karisik_secimde_ilk_basis_hepsini_kalin_yapar_boyutlar_korunur()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "aa bb cc";
            e.Select(3, 2);
            e.ChangeFontSize(6);                         // yalnız "bb" büyük
            e.Select(0, 2);
            e.ToggleStyle(FontStyle.Bold);               // "aa" kalın
            e.SelectAll();                               // karışık: "aa" kalın, "bb" büyük
            e.ToggleStyle(FontStyle.Bold);               // bir parça bile kalın değilse hepsi kalın olur
            var html = e.Html;
            Assert.Contains("<strong>bb</strong>", html);
            Assert.Contains("<strong>aa", html);
            Assert.Contains("font-size", html);          // "bb" büyük boyutunu korudu
            Assert.Contains("cc", html);
            e.ToggleStyle(FontStyle.Bold);               // hepsi kalınken kapanır
            html = e.Html;
            Assert.DoesNotContain("<strong>", html);
            Assert.Contains("font-size", html);
            Assert.StartsWith("<p>", html);
        });
    }

    [Fact]
    public void Renk_boyut_madde_ve_hizalama()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "satır bir\nsatır iki";
            e.Select(0, 5);
            e.SetTextColor(Color.FromArgb(255, 0, 0));
            e.Select(0, 9);
            e.ChangeFontSize(4);
            e.Select(10, 4);
            e.ToggleBullet();
            e.SetAlignment(HorizontalAlignment.Center);
            var html = e.Html;
            Assert.Contains("color:#ff0000", html);
            Assert.Contains("font-size", html);
            Assert.Contains("<ul>", html);
            Assert.Contains("<li>", html);
        });
    }

    [Fact]
    public void Yazi_boyutu_sinirlanir()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "x";
            e.SelectAll();
            e.ChangeFontSize(-100);
            Assert.True(e.Box.SelectionFont!.Size >= 6f);
            e.ChangeFontSize(500);
            Assert.True(e.Box.SelectionFont!.Size <= 96f);
        });
    }

    [Fact]
    public void Salt_okunurda_bicim_uygulanmaz()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "abc";
            e.ReadOnly = true;
            e.SelectAll();
            e.ToggleStyle(FontStyle.Bold);
            Assert.False(e.SelectionBold);
            Assert.True(e.ReadOnly);
            e.ReadOnly = false;
            e.ToggleStyle(FontStyle.Bold);
            Assert.True(e.SelectionBold);
        });
    }

    [Fact]
    public void Rtf_atama_okuma_ve_gecersiz_rtf_duz_metin_sayilir()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Rtf = @"{\rtf1\ansi \b kalın\b0  düz\par}";
            Assert.Equal("kalın düz", e.Text.Trim());
            Assert.Contains("<strong>kalın</strong>", e.Html);
            e.Rtf = "{\\rtf1 bozuk";
            e.Rtf = "sadece metin";
            Assert.Equal("sadece metin", e.Text);
            Assert.Equal("<p>sadece metin</p>", e.Html);
        });
    }

    [Fact]
    public void Rtf_icindeki_ham_turkce_harf_sistem_kod_sayfasina_birakilmaz()
    {
        const string rtf = @"{\rtf1\ansi ığüşöçİ 漢 \b x\b0\par}";
        var esc = OndaRichTextEditor.EscapeRtf(rtf);
        Assert.All(esc, ch => Assert.True(ch < 128));
        Assert.Equal(@"{\rtf1 düz}".Replace("ü", @"{\uc1\u252?}"), OndaRichTextEditor.EscapeRtf(@"{\rtf1 düz}"));
        Sta(() =>
        {
            using var e = Make();
            e.Rtf = rtf;
            Assert.Equal("ığüşöçİ 漢 x", e.Text.Trim());
        });
    }

    [Fact]
    public void Turkce_karakterler_html_de_korunur()
    {
        Sta(() =>
        {
            using var e = Make();
            e.Text = "Çağrı İşlemi, ığüşöç";
            Assert.Equal("<p>Çağrı İşlemi, ığüşöç</p>", e.Html);
        });
    }

    [Fact]
    public void Arac_cubugu_gorunurlugu_ve_geri_al()
    {
        Sta(() =>
        {
            using var e = Make();
            Assert.True(e.ToolbarVisible);
            e.ToolbarVisible = false;
            Assert.False(e.ToolbarVisible);
            e.Text = "abc";
            e.Clear();
            Assert.Equal("", e.Text);
            e.Undo();                                    // istisna vermemeli
            e.Redo();
        });
    }
}

/// <summary>Tema değişince açık temada yazılmış metin yeni temanın yazı rengine geçer (koyu temada okunur kalır).</summary>
[Collection("Motion")]
public class RichTextThemeTests
{
    [Fact]
    public void Koyu_temaya_gecince_varsayilan_yazi_rengi_tasinir_ozel_renk_kalir()
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                OndaTheme.Apply(OndaThemeMode.Light);
                using var e = new OndaRichTextEditor { Size = new Size(500, 300) };
                _ = e.Handle; _ = e.Box.Handle;
                e.Box.Text = "siyah kırmızı";
                e.Box.SelectAll(); e.Box.SelectionColor = OndaTheme.Colors.Text;
                e.Box.Select(6, 7); e.Box.SelectionColor = Color.FromArgb(200, 30, 30);
                OndaTheme.Apply(OndaThemeMode.Dark);
                Application.DoEvents();
                e.Box.Select(0, 5);
                Assert.Equal(OndaTheme.Colors.Text.ToArgb(), e.Box.SelectionColor.ToArgb());
                e.Box.Select(6, 7);
                Assert.Equal(Color.FromArgb(200, 30, 30).ToArgb(), e.Box.SelectionColor.ToArgb());
            }
            catch (Exception ex) { error = ex; }
            finally { OndaTheme.Apply(OndaThemeMode.Light); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(error);
    }
}
