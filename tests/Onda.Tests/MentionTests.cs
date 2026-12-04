using Xunit;

namespace Onda.Tests;

/// <summary>OndaMentionBox: belge modeli, tetik bulma, markup, sarma yerleşimi ve kutunun düzenleme davranışı.</summary>
[Collection("Motion")]
public class MentionTests
{
    // Her karakter 10 px; etiket yazısı da 10 px/karakter (dolgu ayrıca eklenir)
    static int M(string s, bool chip) => s.Length * 10;

    static MentionSpan Span(char t, string id, string label, int start) => new() { Trigger = t, Id = id, Label = label, Start = start, Length = label.Length + 1 };

    static OndaMentionBox Box()
    {
        var b = new OndaMentionBox { Width = 400, Height = 140 };
        b.AddSource('@', new[]
        {
            new OndaMentionItem("1", "Ayşe Demir", "Satış"),
            new OndaMentionItem("2", "İbrahim Kaya", "Depo"),
            new OndaMentionItem("3", "Mehmet Aydın", "Finans"),
        });
        b.AddSource('#', new[] { new OndaMentionItem("1042", "SS-1042", "Sipariş", "\uE8A5") });
        return b;
    }

    // ---- Belge ----

    [Fact]
    public void Replace_duz_metinde_ekler_ve_siler()
    {
        var d = new MentionDoc();
        d.Set("Merhaba dünya", Array.Empty<MentionSpan>());
        int c = d.Replace(8, 5, "Onda");
        Assert.Equal("Merhaba Onda", d.Text);
        Assert.Equal(12, c);
    }

    [Fact]
    public void Replace_etiketle_cakisinca_etiketi_butunuyle_siler()
    {
        var d = new MentionDoc();
        d.Set("Selam @Ayşe Demir nasılsın", new[] { Span('@', "1", "Ayşe Demir", 6) });
        d.Replace(10, 1, ""); // etiketin ortasından bir harf
        Assert.Equal("Selam  nasılsın", d.Text);
        Assert.Empty(d.Spans);
    }

    [Fact]
    public void Replace_etiketten_sonraki_etiketlerin_konumunu_kaydirir()
    {
        var d = new MentionDoc();
        d.Set("a @Ali b @Veli", new[] { Span('@', "1", "Ali", 2), Span('@', "2", "Veli", 9) });
        d.Replace(0, 2, "");
        Assert.Equal("@Ali b @Veli", d.Text);
        Assert.Equal(0, d.Spans[0].Start);
        Assert.Equal(7, d.Spans[1].Start);
    }

    [Fact]
    public void Snap_etiketin_icindeki_konumu_kenara_ceker()
    {
        var d = new MentionDoc();
        d.Set("@Ali x", new[] { Span('@', "1", "Ali", 0) });
        Assert.Equal(4, d.Snap(2, true));
        Assert.Equal(0, d.Snap(2, false));
        Assert.Equal(4, d.Snap(4, false));
    }

    [Fact]
    public void ReplaceWithMention_etiket_ve_bosluk_ekler()
    {
        var d = new MentionDoc();
        d.Set("Merhaba @ay", Array.Empty<MentionSpan>());
        int caret = d.ReplaceWithMention(8, 3, '@', "1", "Ayşe Demir");
        Assert.Equal("Merhaba @Ayşe Demir ", d.Text);
        Assert.Equal(d.Text.Length, caret);
        Assert.Single(d.Spans);
        Assert.Equal(8, d.Spans[0].Start);
        Assert.Equal(11, d.Spans[0].Length);
    }

    // ---- Tetik ----

    [Fact]
    public void FindTrigger_yazilmakta_olan_etiketi_bulur()
    {
        var t = MentionLogic.FindTrigger("Selam @ay", 9, new[] { '@' }, Array.Empty<MentionSpan>());
        Assert.NotNull(t);
        Assert.Equal(6, t!.Value.Index);
        Assert.Equal("ay", t.Value.Query);
    }

    [Fact]
    public void FindTrigger_eposta_adresini_tetiklemez()
    {
        Assert.Null(MentionLogic.FindTrigger("ali@firma.com", 13, new[] { '@' }, Array.Empty<MentionSpan>()));
    }

    [Fact]
    public void FindTrigger_bos_sorgu_ve_satir_basi()
    {
        var t = MentionLogic.FindTrigger("Not\n#", 5, new[] { '#' }, Array.Empty<MentionSpan>());
        Assert.NotNull(t);
        Assert.Equal("", t!.Value.Query);
    }

    [Fact]
    public void FindTrigger_bir_bosluga_kadar_izin_verir_ikincide_keser()
    {
        var one = MentionLogic.FindTrigger("@ayşe d", 7, new[] { '@' }, Array.Empty<MentionSpan>());
        Assert.NotNull(one);
        Assert.Null(MentionLogic.FindTrigger("@ayşe de mi", 11, new[] { '@' }, Array.Empty<MentionSpan>()));
    }

    [Fact]
    public void FindTrigger_etiketin_icinde_calismaz()
    {
        var spans = new[] { Span('@', "1", "Ali", 0) };
        Assert.Null(MentionLogic.FindTrigger("@Ali", 4, new[] { '@' }, spans));
    }

    // ---- Markup ----

    [Fact]
    public void ToMarkup_etiketi_kimligiyle_yazar()
    {
        string m = MentionLogic.ToMarkup("Selam @Ayşe Demir, #SS-1042 hazır", new[] { Span('@', "42", "Ayşe Demir", 6), Span('#', "1042", "SS-1042", 19) });
        Assert.Equal("Selam @[Ayşe Demir](u:42), #[SS-1042](r:1042) hazır", m);
    }

    [Fact]
    public void Markup_gidis_donus_ayni_kalir()
    {
        string text = "Merhaba @Ayşe Demir ve #SS-1042 ok";
        var spans = new[] { Span('@', "42", "Ayşe Demir", 8), Span('#', "1042", "SS-1042", 23) };
        var (t, s) = MentionLogic.ParseMarkup(MentionLogic.ToMarkup(text, spans));
        Assert.Equal(text, t);
        Assert.Equal(2, s.Count);
        Assert.Equal(("@", "42", "Ayşe Demir", 8), (s[0].Trigger.ToString(), s[0].Id, s[0].Label, s[0].Start));
        Assert.Equal('#', s[1].Trigger);
        Assert.Equal(23, s[1].Start);
    }

    [Fact]
    public void Markup_ozel_karakterleri_kacirir()
    {
        string text = @"yol C:\x ve a[1](u:2) metni";
        var spans = new[] { Span('@', "a)b", "Ali]", 0) };
        string full = "@Ali] " + text;
        spans[0].Start = 0;
        var (t, s) = MentionLogic.ParseMarkup(MentionLogic.ToMarkup(full, spans));
        Assert.Equal(full, t);
        Assert.Single(s);
        Assert.Equal("a)b", s[0].Id);
        Assert.Equal("Ali]", s[0].Label);
    }

    [Fact]
    public void ParseMarkup_bozuk_kalibi_duz_metin_sayar()
    {
        var (t, s) = MentionLogic.ParseMarkup("@[Ali](x) merhaba");
        Assert.Equal("@[Ali](x) merhaba", t);
        Assert.Empty(s);
    }

    // ---- Kelimeler ----

    [Fact]
    public void Kelime_sinirlari()
    {
        Assert.Equal(8, MentionLogic.PrevWord("merhaba dünya", 13));
        Assert.Equal(0, MentionLogic.PrevWord("merhaba dünya", 7));
        Assert.Equal(8, MentionLogic.NextWord("merhaba dünya", 0));
        Assert.Equal(13, MentionLogic.NextWord("merhaba dünya", 8));
    }

    // ---- Yerleşim ----

    [Fact]
    public void Layout_kisa_metin_tek_satir()
    {
        var l = MentionLogic.Layout("merhaba", Array.Empty<MentionSpan>(), 300, M, 6, 2);
        Assert.Single(l);
        Assert.Equal(0, l[0].Start);
        Assert.Equal(7, l[0].End);
    }

    [Fact]
    public void Layout_uzun_metin_kelime_sinirinda_sarar()
    {
        // 8 karakterlik kelimeler (80 px) + boşluk; satır 200 px
        var l = MentionLogic.Layout("aaaaaaa bbbbbbb ccccccc ddddddd", Array.Empty<MentionSpan>(), 200, M, 6, 2);
        Assert.True(l.Count >= 2);
        Assert.All(l, x => Assert.True(x.Pieces.Sum(p => p.W) <= 200 + 10));
        Assert.Equal(31, l[l.Count - 1].End);
    }

    [Fact]
    public void Layout_yeni_satir_sert_kirilma_olusturur()
    {
        var l = MentionLogic.Layout("ab\ncd\n", Array.Empty<MentionSpan>(), 300, M, 6, 2);
        Assert.Equal(3, l.Count);
        Assert.True(l[0].Hard);
        Assert.Equal(3, l[1].Start);
        Assert.Equal(6, l[2].Start);
    }

    [Fact]
    public void Layout_etiket_tek_parca_ve_dolgulu()
    {
        var spans = new[] { Span('@', "1", "Ali", 2) };
        var l = MentionLogic.Layout("a @Ali b", spans, 300, M, 6, 2);
        var chip = l[0].Pieces.Single(p => p.Chip);
        Assert.Equal(2, chip.Start);
        Assert.Equal(6, chip.End);
        Assert.Equal(40 + 12, chip.W);
    }

    [Fact]
    public void Layout_cok_uzun_kelimeyi_karakterden_boler()
    {
        var l = MentionLogic.Layout(new string('x', 50), Array.Empty<MentionSpan>(), 100, M, 6, 2);
        Assert.True(l.Count >= 5);
        Assert.All(l, x => Assert.True(x.Pieces.Sum(p => p.W) <= 100));
    }

    [Fact]
    public void CaretX_ve_IndexAt_birbirinin_tersi()
    {
        string text = "merhaba dünya";
        var l = MentionLogic.Layout(text, Array.Empty<MentionSpan>(), 500, M, 6, 2);
        for (int i = 0; i <= text.Length; i++)
        {
            int x = MentionLogic.CaretX(l[0], i, text, M);
            Assert.Equal(i, MentionLogic.IndexAt(l[0], x, text, M));
        }
    }

    [Fact]
    public void IndexAt_etiketin_ortasina_tiklayinca_kenara_yapisir()
    {
        var spans = new[] { Span('@', "1", "Ali", 0) };
        var l = MentionLogic.Layout("@Ali x", spans, 300, M, 6, 2);
        Assert.Equal(0, MentionLogic.IndexAt(l[0], 10, "@Ali x", M));
        Assert.Equal(4, MentionLogic.IndexAt(l[0], 40, "@Ali x", M));
    }

    [Fact]
    public void LineOf_sarma_sinirinda_sonraki_satiri_secer()
    {
        var l = MentionLogic.Layout("aaaaaaa bbbbbbb", Array.Empty<MentionSpan>(), 90, M, 6, 2);
        Assert.Equal(2, l.Count);
        int boundary = l[0].End;
        Assert.Equal(1, MentionLogic.LineOf(l, boundary));
        Assert.Equal(0, MentionLogic.LineOf(l, boundary, preferPrev: true));
    }

    // ---- Arama ----

    [Fact]
    public void Arama_turkce_katlama_ile_eslesir()
    {
        var all = new[] { new OndaMentionItem("1", "İbrahim Kaya"), new OndaMentionItem("2", "Ayşe Demir"), new OndaMentionItem("3", "Işıl Yıldız") };
        Assert.Equal("1", OndaMentionBox.SearchItems(all, "ibra").Single().Id);
        Assert.Equal("2", OndaMentionBox.SearchItems(all, "ayse").Single().Id);
        Assert.Equal("3", OndaMentionBox.SearchItems(all, "isil").Single().Id);
        Assert.Equal(3, OndaMentionBox.SearchItems(all, "").Count());
    }

    [Fact]
    public void Arama_bastan_eslesenler_once_gelir()
    {
        var all = new[] { new OndaMentionItem("1", "Mehmet Ali"), new OndaMentionItem("2", "Ali Veli") };
        Assert.Equal("2", OndaMentionBox.SearchItems(all, "ali").First().Id);
    }

    // ---- Kutu ----

    [Fact]
    public void PlainText_atanir_ve_etiket_yoktur()
    {
        using var b = Box();
        b.PlainText = "Selam\tdünya";
        Assert.Equal("Selam dünya", b.PlainText);
        Assert.Empty(b.Mentions);
    }

    [Fact]
    public void FromMarkup_etiketleri_yukler_ve_ToMarkup_geri_verir()
    {
        using var b = Box();
        b.FromMarkup("Selam @[Ayşe Demir](u:1), #[SS-1042](r:1042) için bakar mısın?");
        Assert.Equal("Selam @Ayşe Demir, #SS-1042 için bakar mısın?", b.PlainText);
        Assert.Equal(2, b.Mentions.Count);
        Assert.Equal("1042", b.Mentions[1].Id);
        Assert.Equal("Selam @[Ayşe Demir](u:1), #[SS-1042](r:1042) için bakar mısın?", b.ToMarkup());
    }

    [Fact]
    public void Oneriden_secilen_etiket_metne_cip_olarak_girer()
    {
        using var b = Box();
        OndaMention? added = null;
        b.MentionAdded += (_, e) => added = e.Mention;
        b.PlainText = "Selam @ay";
        b.RefreshSuggestionsForTest();
        Assert.Equal("1", b.CurrentRows[0].Item.Id);
        b.AcceptForTest(0);
        Assert.Equal("Selam @Ayşe Demir ", b.PlainText);
        Assert.Single(b.Mentions);
        Assert.Equal("1", b.Mentions[0].Id);
        Assert.NotNull(added);
        Assert.Equal('@', added!.Trigger);
        Assert.Equal(b.PlainText.Length, b.CaretIndex);
    }

    [Fact]
    public void Backspace_etiketi_tek_parca_siler()
    {
        using var b = Box();
        b.FromMarkup("Selam @[Ayşe Demir](u:1) ");
        b.CaretIndex = 17; // etiketin hemen sonu
        b.KeyForTest(Keys.Back);
        Assert.Equal("Selam  ", b.PlainText);
        Assert.Empty(b.Mentions);
    }

    [Fact]
    public void Delete_etiketi_tek_parca_siler()
    {
        using var b = Box();
        b.FromMarkup("Selam @[Ali](u:1) x");
        b.CaretIndex = 6;
        b.KeyForTest(Keys.Delete);
        Assert.Equal("Selam  x", b.PlainText);
    }

    [Fact]
    public void Sol_ok_etiketin_uzerinden_atlar()
    {
        using var b = Box();
        b.FromMarkup("a @[Ali](u:1) b");
        b.CaretIndex = 6;
        b.KeyForTest(Keys.Left);
        Assert.Equal(2, b.CaretIndex);
    }

    [Fact]
    public void MaxLength_asilmaz()
    {
        using var b = Box();
        b.MaxLength = 10;
        b.InsertText("Merhaba dünya, nasılsınız");
        Assert.Equal(10, b.PlainText.Length);
        b.InsertText("x");
        Assert.Equal(10, b.PlainText.Length);
    }

    [Fact]
    public void CtrlEnter_Submit_tetikler_bos_metin_gondermez()
    {
        using var b = Box();
        OndaMentionSubmitEventArgs? got = null;
        b.Submit += (_, e) => got = e;
        b.KeyForTest(Keys.Enter, ctrl: true);
        Assert.Null(got);
        b.FromMarkup("Tamam @[Ali](u:7)");
        b.KeyForTest(Keys.Enter, ctrl: true);
        Assert.NotNull(got);
        Assert.Equal("Tamam @Ali", got!.PlainText);
        Assert.Equal("Tamam @[Ali](u:7)", got.Markup);
        Assert.Single(got.Mentions);
    }

    [Fact]
    public void Enter_yeni_satir_ekler()
    {
        using var b = Box();
        b.InsertText("a");
        b.KeyForTest(Keys.Enter);
        b.InsertText("b");
        Assert.Equal("a\nb", b.PlainText);
    }

    [Fact]
    public void Geri_al_ve_yinele()
    {
        using var b = Box();
        b.InsertText("bir");
        b.KeyForTest(Keys.Enter);
        b.KeyForTest(Keys.Z, ctrl: true);
        Assert.Equal("bir", b.PlainText);
        b.KeyForTest(Keys.Y, ctrl: true);
        Assert.Equal("bir\n", b.PlainText);
    }

    [Fact]
    public void Required_bos_metni_reddeder()
    {
        using var b = new OndaMentionBox { Required = true };
        Assert.False(b.ValidateInput());
        Assert.True(b.HasError);
        b.InsertText("yorum");
        Assert.True(b.ValidateInput());
    }

    [Fact]
    public void OndaValidate_All_etiketleme_kutusunu_da_dogrular()
    {
        using var f = new Form();
        var b = new OndaMentionBox { Required = true };
        f.Controls.Add(b);
        Assert.False(OndaValidate.All(f));
        b.InsertText("x");
        Assert.True(OndaValidate.All(f));
    }

    [Fact]
    public void Salt_okunur_kutu_yazilmaz()
    {
        using var b = Box();
        b.ReadOnly = true;
        b.InsertText("x");
        Assert.Equal("", b.PlainText);
    }

    [Fact]
    public void Clear_etiketleri_de_siler()
    {
        using var b = Box();
        b.FromMarkup("@[Ali](u:1) selam");
        b.Clear();
        Assert.Equal("", b.PlainText);
        Assert.Empty(b.Mentions);
    }
}
