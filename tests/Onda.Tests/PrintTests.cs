using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Yazdırma: sayfalama (başlık tekrarı, bölünme, birlikte kalma), grid'den belge, ölçü dönüşümleri ve önizleme hesapları. Arayüz açılmaz.</summary>
[Collection("Motion")]
public class PrintTests
{
    static IEnumerable<PrintText> Texts(PrintPageData p) => p.Cmds.OfType<PrintText>();

    static int PageOf(PrintLayout l, Func<PrintText, bool> pred)
    {
        for (int i = 0; i < l.Pages.Count; i++)
            if (Texts(l.Pages[i]).Any(pred)) return i;
        return -1;
    }

    static OndaPrintTable Rows(int n, params string[] headers)
    {
        var t = new OndaPrintTable();
        foreach (var h in headers) t.AddColumn(h);
        for (int i = 1; i <= n; i++) t.AddRow(headers.Select((_, c) => c == 0 ? "R" + i.ToString("000") : "x" + i).Cast<object?>().ToArray());
        return t;
    }

    static OndaPrintDocument DocWith(OndaPrintTable t, string title = "Rapor") => new OndaPrintDocument { Title = title, PrintedAt = new DateTime(2026, 3, 1, 9, 30, 0) }.AddTable(t);

    // ---- Sayfalama: tablo ----

    [Fact]
    public void Tablo_birden_cok_sayfaya_bolunur_ve_baslik_her_sayfada_yinelenir()
    {
        var l = PrintPaginator.Layout(DocWith(Rows(120, "Ad", "Tutar")));
        Assert.True(l.Count > 1);
        foreach (var p in l.Pages)
            Assert.Contains(Texts(p), t => t.Text == "Ad" && t.Font == PrintFont.CellBold);
    }

    [Fact]
    public void Tablo_basligi_yinelemesi_kapatilabilir()
    {
        var t = Rows(120, "Ad", "Tutar");
        t.RepeatHeader = false;
        var l = PrintPaginator.Layout(DocWith(t));
        Assert.True(l.Count > 1);
        int headers = l.Pages.Sum(p => Texts(p).Count(x => x.Text == "Ad" && x.Font == PrintFont.CellBold));
        Assert.Equal(1, headers);
    }

    [Fact]
    public void Satirlar_eksiksiz_ve_tekrarsiz_dagilir()
    {
        var l = PrintPaginator.Layout(DocWith(Rows(250, "Ad", "Tutar")));
        var seen = l.Pages.SelectMany(Texts).Where(t => t.Text.StartsWith("R") && t.Text.Length == 4).Select(t => t.Text).ToList();
        Assert.Equal(250, seen.Count);
        Assert.Equal(250, seen.Distinct().Count());
        for (int i = 1; i <= 250; i++) Assert.Contains("R" + i.ToString("000"), seen);
    }

    [Fact]
    public void Satirlar_sirayla_sayfalara_dagilir()
    {
        var l = PrintPaginator.Layout(DocWith(Rows(200, "Ad", "Tutar")));
        var order = l.Pages.SelectMany(p => Texts(p).Where(t => t.Text.StartsWith("R") && t.Text.Length == 4).Select(t => t.Text)).ToList();
        Assert.Equal(order.OrderBy(s => s, StringComparer.Ordinal).ToList(), order);
    }

    [Fact]
    public void Hicbir_komut_icerik_alaninin_altina_tasmaz()
    {
        var doc = DocWith(Rows(150, "Ad", "Tutar"));
        var l = PrintPaginator.Layout(doc);
        var area = PrintPaginator.ContentArea(PrintPaginator.PageSize(false), doc.Margins);
        foreach (var p in l.Pages)
            foreach (var t in Texts(p).Where(t => t.Font is PrintFont.Cell or PrintFont.CellBold))
                Assert.True(t.Y + t.H <= area.Bottom + 0.05f, $"sayfa {p.Number}: {t.Text} y={t.Y + t.H}");
    }

    [Fact]
    public void Tablo_basligi_ilk_satirla_birlikte_kalir()
    {
        for (int n = 1; n <= 70; n++)
        {
            var second = new OndaPrintTable().AddColumn("H2").AddColumn("Y").AddRow("Z1", "y").AddRow("Z2", "y").AddRow("Z3", "y");
            var doc = new OndaPrintDocument().AddTable(Rows(n, "A", "B")).AddTable(second);
            var l = PrintPaginator.Layout(doc);
            Assert.Equal(PageOf(l, t => t.Text == "H2"), PageOf(l, t => t.Text == "Z1"));
        }
    }
    [Fact]
    public void Toplam_satiri_tek_basina_sayfada_kalmaz()
    {
        for (int n = 20; n <= 120; n += 3)
        {
            var t = Rows(n, "Ad", "Tutar");
            t.TotalsRow = new object?[] { "Toplam", "999" };
            var l = PrintPaginator.Layout(DocWith(t));
            var last = l.Pages.Last();
            Assert.Contains(Texts(last), x => x.Text == "Toplam");
            Assert.Contains(Texts(last), x => x.Text.StartsWith("R") && x.Text.Length == 4);
        }
    }

    [Fact]
    public void Satir_yuksekligi_metin_sarmayla_hesaplanir()
    {
        var shortT = new OndaPrintTable().AddColumn("A", 1).AddRow("kısa");
        var longT = new OndaPrintTable().AddColumn("A", 1).AddRow(string.Join(" ", Enumerable.Repeat("uzun metin satırı", 30)));
        var a = new List<PrintAtom>(); new TableBlock(shortT).Build(new PrintContext(60, 250), a);
        var b = new List<PrintAtom>(); new TableBlock(longT).Build(new PrintContext(60, 250), b);
        Assert.True(b[1].Height > a[1].Height * 3);
        Assert.True(b[1].Cmds.OfType<PrintText>().Count() > 3);
    }

    // ---- Sayfalama: akış blokları ----

    [Fact]
    public void Baslik_sonraki_bloktan_ayrilmaz()
    {
        for (int n = 1; n <= 70; n++)
        {
            var doc = new OndaPrintDocument().AddTable(Rows(n, "A", "B")).AddHeading("BASLIK").AddParagraph("PARA kısa metin");
            var l = PrintPaginator.Layout(doc);
            Assert.Equal(PageOf(l, t => t.Text == "BASLIK"), PageOf(l, t => t.Text.StartsWith("PARA")));
        }
    }

    [Fact]
    public void Cok_uzun_paragraf_sayfalara_bolunur_ve_satirlari_eksiksizdir()
    {
        string text = string.Join(" ", Enumerable.Range(1, 1500).Select(i => "kelime" + i));
        var l = PrintPaginator.Layout(new OndaPrintDocument().AddParagraph(text));
        Assert.True(l.Count > 1);
        var words = l.Pages.SelectMany(Texts).Where(t => t.Font == PrintFont.Body).SelectMany(t => t.Text.Split(' ')).ToList();
        Assert.Equal(1500, words.Count);
        Assert.Equal("kelime1", words[0]);
        Assert.Equal("kelime1500", words.Last());
    }

    [Fact]
    public void Paragraf_satir_sonlarini_korur()
    {
        var lines = PrintMetrics.Wrap("bir\niki\n\nüç", PrintFont.Body, 100);
        Assert.Equal(new[] { "bir", "iki", "", "üç" }, lines);
    }

    [Fact]
    public void Zorunlu_sayfa_sonu_yeni_sayfa_acar_ve_sondaki_bos_sayfa_uretmez()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument().AddParagraph("bir").AddPageBreak().AddParagraph("iki").AddPageBreak().AddPageBreak().AddParagraph("üç").AddPageBreak());
        Assert.Equal(3, l.Count);
        Assert.Equal(0, PageOf(l, t => t.Text == "bir"));
        Assert.Equal(1, PageOf(l, t => t.Text == "iki"));
        Assert.Equal(2, PageOf(l, t => t.Text == "üç"));
    }

    [Fact]
    public void Sayfa_basina_dusen_bosluk_yok_sayilir()
    {
        var doc = new OndaPrintDocument().AddParagraph("bir").AddPageBreak().AddSpacer(40).AddParagraph("iki");
        var l = PrintPaginator.Layout(doc);
        var area = PrintPaginator.ContentArea(PrintPaginator.PageSize(false), doc.Margins);
        var iki = Texts(l.Pages[1]).First(t => t.Text == "iki");
        Assert.Equal(area.Top, iki.Y, 2);
    }

    [Fact]
    public void Bosluk_sayfa_ortasinda_yer_acar()
    {
        var doc = new OndaPrintDocument().AddParagraph("bir").AddSpacer(30).AddParagraph("iki");
        var l = PrintPaginator.Layout(doc);
        float a = Texts(l.Pages[0]).First(t => t.Text == "bir").Y, b = Texts(l.Pages[0]).First(t => t.Text == "iki").Y;
        Assert.True(b - a > 30f);
    }

    [Fact]
    public void Bos_belge_tek_sayfa_uretir()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument());
        Assert.Equal(1, l.Count);
    }

    [Fact]
    public void Baslik_ve_altbaslik_ilk_sayfada_buyuk_yazilir()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument { Title = "Fatura", Subtitle = "FTR-1" }.AddParagraph("x"));
        Assert.Contains(Texts(l.Pages[0]), t => t.Text == "Fatura" && t.Font == PrintFont.Title);
        Assert.Contains(Texts(l.Pages[0]), t => t.Text == "FTR-1" && t.Font == PrintFont.Subtitle);
    }

    [Fact]
    public void Anahtar_deger_kutusu_tek_parca_ve_iki_sutunludur()
    {
        var a = new List<PrintAtom>();
        new KeyValuesBlock(new[] { ("Müşteri", "Ege Yapı"), ("Tarih", "01.03.2026"), ("Vade", "30 gün") }).Build(new PrintContext(180, 250), a);
        Assert.Single(a);
        var xs = a[0].Cmds.OfType<PrintText>().Select(t => t.X).Distinct().OrderBy(x => x).ToList();
        Assert.Equal(2, xs.Count);
        Assert.Contains(a[0].Cmds, c => c is PrintBox);
    }

    [Fact]
    public void Imza_alanlari_esit_dagilir_ve_genis_degildir()
    {
        var s2 = SignatureBlock.Slots(2, 180f);
        Assert.Equal(0f, s2[0].X, 3);
        Assert.Equal(180f, s2[1].X + s2[1].W, 3);
        Assert.True(s2[0].W <= 75f);
        var s3 = SignatureBlock.Slots(3, 180f);
        Assert.True(s3[0].X + s3[0].W < s3[1].X && s3[1].X + s3[1].W < s3[2].X);
        Assert.Empty(SignatureBlock.Slots(0, 180f));
    }

    [Fact]
    public void Imza_cizgileri_etiketleri_yazar()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument().AddSignatureLines("Teslim eden", "Teslim alan"));
        Assert.Contains(Texts(l.Pages[0]), t => t.Text == "Teslim eden");
        Assert.Contains(Texts(l.Pages[0]), t => t.Text == "Teslim alan");
        Assert.Equal(2, l.Pages[0].Cmds.OfType<PrintLine>().Count(x => x.Ink == PrintInk.RuleStrong && Math.Abs(x.Y1 - x.Y2) < 0.001f && x.Width < 0.3f));
    }

    [Fact]
    public void Resim_oranini_korur_ve_sayfaya_sigar()
    {
        var s = ImageBlock.Fit(new Size(200, 100), 100, 180, 250);
        Assert.Equal(100f, s.Width, 3);
        Assert.Equal(50f, s.Height, 3);
        var big = ImageBlock.Fit(new Size(100, 400), 500, 180, 200);
        Assert.True(big.Width <= 180f && big.Height <= 200f);
        Assert.Equal(0.25f, big.Width / big.Height, 3);
        Assert.True(ImageBlock.Fit(new Size(0, 0), 50, 180, 250).IsEmpty);
    }

    [Fact]
    public void Resim_blogu_resmi_cizer()
    {
        using var bmp = new Bitmap(40, 20);
        var l = PrintPaginator.Layout(new OndaPrintDocument().AddImage(bmp, 60));
        var pic = l.Pages[0].Cmds.OfType<PrintPicture>().Single();
        Assert.Equal(60f, pic.W, 2);
        Assert.Equal(30f, pic.H, 2);
    }

    // ---- Sayfa yönü, numara, üst/alt bilgi ----

    [Fact]
    public void Yatayda_sayfa_boyutu_yer_degistirir()
    {
        var p = PrintPaginator.PageSize(false);
        var h = PrintPaginator.PageSize(true);
        Assert.Equal(210f, p.Width); Assert.Equal(297f, p.Height);
        Assert.Equal(297f, h.Width); Assert.Equal(210f, h.Height);
    }

    [Fact]
    public void Genis_kolonlu_tablo_yatayda_daha_az_sayfa_tutar()
    {
        // Kolon metni dikeyde iki satıra sarılır, yatayda tek satıra sığar: satırlar kısalır
        bool strictlyLess = false;
        for (int rows = 100; rows <= 600; rows += 50)
        {
            var t = new OndaPrintTable();
            for (int c = 0; c < 6; c++) t.AddColumn("K" + c);
            for (int r = 0; r < rows; r++) t.AddRow(Enumerable.Repeat((object?)"Ege Yapı Malzemeleri", 6).ToArray());
            var doc = DocWith(t);
            var dikey = PrintPaginator.Layout(doc, false);
            var yatay = PrintPaginator.Layout(doc, true);
            Assert.True(yatay.Landscape);
            Assert.True(yatay.Count <= dikey.Count, $"{rows} satır: dikey {dikey.Count}, yatay {yatay.Count}");
            if (yatay.Count < dikey.Count) strictlyLess = true;
        }
        Assert.True(strictlyLess);
    }

    [Fact]
    public void Yatayda_sarilan_satir_sayisi_azalir()
    {
        var t = new OndaPrintTable();
        for (int c = 0; c < 8; c++) t.AddColumn("K" + c);
        for (int r = 0; r < 30; r++) t.AddRow(Enumerable.Repeat((object?)"Alfa Beta Gama", 8).ToArray());
        var doc = DocWith(t);
        int Lines(bool land) => PrintPaginator.Layout(doc, land).Pages.SelectMany(Texts).Count(x => x.Font == PrintFont.Cell);
        Assert.True(Lines(true) < Lines(false));
    }
    [Fact]
    public void Belgenin_yon_ayari_varsayilan_olur_ve_parametre_onu_gecer()
    {
        var doc = new OndaPrintDocument { Landscape = true }.AddParagraph("x");
        Assert.True(PrintPaginator.Layout(doc).Landscape);
        Assert.False(PrintPaginator.Layout(doc, false).Landscape);
    }

    [Fact]
    public void Sayfa_numarasi_metni_turkce_formatla_uretilir()
    {
        var doc = new OndaPrintDocument().AddParagraph("a");
        for (int i = 0; i < 6; i++) doc.AddPageBreak().AddParagraph("b" + i);
        var l = PrintPaginator.Layout(doc);
        Assert.Equal(7, l.Count);
        Assert.Equal("Sayfa 3 / 7", l.PageNumberText(3));
        Assert.Contains(Texts(l.Pages[2]), t => t.Text == "Sayfa 3 / 7" && t.Align == StringAlignment.Far);
    }

    [Fact]
    public void Sayfa_numarasi_kapatilabilir_ve_ingilizce_metin_gelir()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            var l = PrintPaginator.Layout(new OndaPrintDocument().AddParagraph("a").AddPageBreak().AddParagraph("b"));
            Assert.Equal("Page 2 / 2", l.PageNumberText(2));
            var off = PrintPaginator.Layout(new OndaPrintDocument { ShowPageNumbers = false }.AddParagraph("a"));
            Assert.DoesNotContain(Texts(off.Pages[0]), t => t.Text.StartsWith("Page"));
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void Ust_bilgi_sagda_alt_bilgi_solda_tarih_ortada_yazilir()
    {
        var doc = new OndaPrintDocument { Title = "Rapor", HeaderText = "Örnek A.Ş.", FooterText = "Gizli", ShowPrintDate = true, PrintedAt = new DateTime(2026, 3, 1, 9, 30, 0) }.AddParagraph("x");
        var l = PrintPaginator.Layout(doc);
        var t = Texts(l.Pages[0]).ToList();
        Assert.Contains(t, x => x.Text == "Örnek A.Ş." && x.Align == StringAlignment.Far);
        Assert.Contains(t, x => x.Text == "Gizli" && x.Align == StringAlignment.Near);
        Assert.Contains(t, x => x.Text.StartsWith("01.03.2026") && x.Align == StringAlignment.Center);
    }

    [Fact]
    public void Sonraki_sayfalarda_baslik_kucuk_ust_bilgi_olur()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument { Title = "Rapor" }.AddParagraph("a").AddPageBreak().AddParagraph("b"));
        Assert.DoesNotContain(Texts(l.Pages[0]), t => t.Font == PrintFont.SmallBold && t.Text == "Rapor");
        Assert.Contains(Texts(l.Pages[1]), t => t.Font == PrintFont.SmallBold && t.Text == "Rapor");
    }

    [Fact]
    public void Kenar_boslugu_icerik_alanini_belirler_ve_asiri_degerler_sinirlanir()
    {
        var page = PrintPaginator.PageSize(false);
        var a = PrintPaginator.ContentArea(page, new Padding(15, 20, 15, 20));
        Assert.Equal(new RectangleF(15, 20, 180, 257), a);
        var crazy = PrintPaginator.ContentArea(page, new Padding(200, 400, 200, 400));
        Assert.True(crazy.Width >= page.Width / 3f - 0.01f && crazy.Height >= page.Height / 3f - 0.01f);
        var neg = PrintPaginator.ContentArea(page, new Padding(-5, -5, -5, -5));
        Assert.Equal(new RectangleF(0, 0, 210, 297), neg);
    }

    // ---- Ölçüm ----

    [Fact]
    public void Milimetre_piksel_donusumu_gidip_gelir()
    {
        Assert.Equal(96f, PrintMetrics.MmToPx(25.4f, 96f), 3);
        Assert.Equal(25.4f, PrintMetrics.PxToMm(96f, 96f), 3);
        Assert.Equal(144f, PrintMetrics.MmToPx(25.4f, 144f), 3);
        Assert.Equal(12.5f, PrintMetrics.PxToMm(PrintMetrics.MmToPx(12.5f, 120f), 120f), 3);
        Assert.Equal(793.7f, PrintMetrics.MmToPx(PrintMetrics.A4W, 96f), 1);
    }

    [Fact]
    public void Metin_genisligi_yazi_buyudukce_artar()
    {
        float a = PrintMetrics.Width("Onda", PrintFont.Cell), b = PrintMetrics.Width("Onda Onda", PrintFont.Cell);
        Assert.True(a > 0 && b > a * 1.8f);
        Assert.True(PrintMetrics.Width("Onda", PrintFont.Heading) > a);
        Assert.Equal(0f, PrintMetrics.Width("", PrintFont.Cell));
    }

    [Fact]
    public void Sarma_uzun_sozcugu_harf_harf_keser_ve_genislige_uyar()
    {
        string word = new string('W', 80);
        var lines = PrintMetrics.Wrap(word, PrintFont.Cell, 30f);
        Assert.True(lines.Count > 2);
        Assert.Equal(word, string.Concat(lines));
        Assert.All(lines, l => Assert.True(PrintMetrics.Width(l, PrintFont.Cell) <= 30f));
        Assert.Equal(new[] { "" }, PrintMetrics.Wrap(null, PrintFont.Cell, 30f));
    }

    [Fact]
    public void Sarma_sozcukleri_satira_dagitir()
    {
        var lines = PrintMetrics.Wrap("bir iki üç dört beş altı yedi sekiz dokuz on", PrintFont.Body, 25f);
        Assert.True(lines.Count > 1);
        Assert.Equal("bir iki üç dört beş altı yedi sekiz dokuz on", string.Join(" ", lines));
    }

    [Fact]
    public void Satir_yuksekligi_punto_ile_orantilidir()
    {
        Assert.True(PrintMetrics.LineHeight(PrintFont.Title) > PrintMetrics.LineHeight(PrintFont.Heading));
        Assert.True(PrintMetrics.LineHeight(PrintFont.Heading) > PrintMetrics.LineHeight(PrintFont.Cell));
        Assert.Equal(9f * PrintMetrics.PtMm * 1.32f, PrintMetrics.LineHeight(PrintFont.Cell), 3);
    }

    // ---- Tablo modeli ----

    [Fact]
    public void Kolon_genislikleri_orantiliyla_toplami_doldurur()
    {
        var cols = new[] { new OndaPrintColumn("a", 1), new OndaPrintColumn("b", 3), new OndaPrintColumn("c", 0) };
        var w = TableBlock.ColumnWidths(cols, 100f);
        Assert.Equal(100f, w.Sum(), 3);
        Assert.Equal(w[0], w[2], 3);       // 0 → 1 sayılır
        Assert.Equal(w[0] * 3, w[1], 3);
    }

    [Fact]
    public void Hucre_metni_biçim_dizesini_ve_turu_dikkate_alir()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            var t = new OndaPrintTable().AddColumn("Tutar", 1, null, "N2").AddColumn("Tarih", 1, null, "dd.MM.yyyy").AddColumn("Ad").AddColumn("Evet");
            Assert.Equal("1.234,50", t.CellText(0, 1234.5m));
            Assert.Equal("05.03.2026", t.CellText(1, new DateTime(2026, 3, 5)));
            Assert.Equal("abc", t.CellText(2, "abc"));
            Assert.Equal("", t.CellText(2, null));
            Assert.Equal("Evet", t.CellText(3, true));
            Assert.Equal("1.234,5", t.CellText(2, 1234.5m));   // biçimsiz ondalık: #,0.##
            Assert.Equal("12", t.CellText(2, 12));
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void Hizalama_acik_verilmediyse_sayilar_saga_yaslanir()
    {
        var t = new OndaPrintTable().AddColumn("Ad").AddColumn("Tutar").AddColumn("Sol", 1, HorizontalAlignment.Center);
        t.AddRow("a", 5m, 7);
        Assert.Equal(HorizontalAlignment.Left, t.AlignOf(0));
        Assert.Equal(HorizontalAlignment.Right, t.AlignOf(1));
        Assert.Equal(HorizontalAlignment.Center, t.AlignOf(2));
    }

    [Fact]
    public void Zebra_tek_siralari_boyar()
    {
        var withZebra = new List<PrintAtom>();
        new TableBlock(Rows(4, "A", "B")).Build(new PrintContext(150, 250), withZebra);
        // başlık + 4 satır + boşluk; 2. ve 4. satırda dolgu
        Assert.Contains(withZebra[2].Cmds, c => c is PrintBox b && b.Fill == PrintInk.Zebra);
        Assert.DoesNotContain(withZebra[1].Cmds, c => c is PrintBox b && b.Fill == PrintInk.Zebra);
        var t = Rows(4, "A", "B"); t.Zebra = false;
        var plain = new List<PrintAtom>();
        new TableBlock(t).Build(new PrintContext(150, 250), plain);
        Assert.DoesNotContain(plain.SelectMany(a => a.Cmds), c => c is PrintBox b && b.Fill == PrintInk.Zebra);
    }

    [Fact]
    public void Akici_api_ayni_belgeyi_dondurur()
    {
        var doc = new OndaPrintDocument();
        Assert.Same(doc, doc.AddHeading("a"));
        Assert.Same(doc, doc.AddParagraph("a"));
        Assert.Same(doc, doc.AddKeyValues(("a", "b")));
        Assert.Same(doc, doc.AddTable(new OndaPrintTable()));
        Assert.Same(doc, doc.AddSpacer(3));
        Assert.Same(doc, doc.AddPageBreak());
        Assert.Same(doc, doc.AddSignatureLines("x"));
        Assert.Equal(7, doc.Blocks.Count);
        Assert.Throws<ArgumentNullException>(() => doc.AddTable(null!));
        Assert.Throws<ArgumentNullException>(() => doc.AddImage(null!, 10));
    }

    // ---- FromGrid ----

    sealed record Row(string Ad, string Sehir, decimal Tutar, DateTime Tarih, int Adet, bool Aktif, string Gizli);

    static OndaGrid MakeGrid(int count = 40, int extraCols = 0)
    {
        var data = Enumerable.Range(1, count).Select(i => new Row("Müşteri " + i.ToString("00"), i % 2 == 0 ? "İzmir" : "Ankara", i * 125.5m, new DateTime(2026, 1, 1).AddDays(i), i, i % 3 == 0, "gizli")).ToList();
        var g = new OndaGrid { Size = new Size(900, 400) };
        g.Columns.Add(new OndaGridColumn("Ad", "Ünvan", 220));
        g.Columns.Add(new OndaGridColumn("Sehir", "Şehir", 120));
        g.Columns.Add(new OndaGridColumn("Tutar", "Bakiye", 140, OndaColumnKind.Money) { ShowTotal = true });
        g.Columns.Add(new OndaGridColumn("Tarih", "Tarih", 110, OndaColumnKind.Date));
        g.Columns.Add(new OndaGridColumn("Adet", "Adet", 80, OndaColumnKind.Number) { ShowTotal = true });
        g.Columns.Add(new OndaGridColumn("Gizli", "Gizli", 80) { Visible = false });
        g.Columns.Add(new OndaGridColumn("Aktif", "Aktif", 70, OndaColumnKind.Check));
        for (int i = 0; i < extraCols; i++) g.Columns.Add(new OndaGridColumn("Ad", "Ek" + i, 90));
        g.DataSource = data;
        return g;
    }

    static OndaPrintTable TableOf(OndaPrintDocument d) => ((TableBlock)d.Blocks[0]).Table;

    [Fact]
    public void FromGrid_yalniz_gorunen_kolonlari_alir()
    {
        var doc = OndaPrintDocument.FromGrid(MakeGrid(), "Müşteri listesi");
        var t = TableOf(doc);
        Assert.Equal(new[] { "Ünvan", "Şehir", "Bakiye", "Tarih", "Adet", "Aktif" }, t.Columns.Select(c => c.Header).ToArray());
        Assert.Equal("Müşteri listesi", doc.Title);
    }

    [Fact]
    public void FromGrid_filtre_ve_arama_sonrasi_satirlari_alir()
    {
        var g = MakeGrid();
        g.SearchText = "izmir";
        Assert.Equal(20, g.RowCount);
        var doc = OndaPrintDocument.FromGrid(g, "x");
        var t = TableOf(doc);
        Assert.Equal(20, t.Rows.Count);
        Assert.All(t.Rows, r => Assert.Equal("İzmir", r[1]));
        Assert.Contains("/", doc.Subtitle);            // "20 / 40 kayıt"
    }

    [Fact]
    public void FromGrid_siralamayi_korur()
    {
        var g = MakeGrid();
        g.Sort(g.Columns[0], true);
        var t = TableOf(OndaPrintDocument.FromGrid(g, "x"));
        Assert.Equal("Müşteri 40", t.Rows[0][0]);
        Assert.Equal("Müşteri 01", t.Rows.Last()[0]);
    }

    [Fact]
    public void FromGrid_hucreler_gridin_ekran_bicimiyle_gelir()
    {
        var g = MakeGrid();
        var doc = OndaPrintDocument.FromGrid(g, "x");
        var t = TableOf(doc);
        var first = (Row)g.VisibleRows[0];
        var cols = g.Columns.Where(c => c.Visible).ToList();
        for (int i = 0; i < cols.Count; i++) Assert.Equal(g.GetText(cols[i], first), t.Rows[0][i]);
        Assert.Contains("₺", (string)t.Rows[0][2]!);                       // Money: para birimi
        Assert.Matches(@"\d{2}\.\d{2}\.\d{4}", (string)t.Rows[0][3]!);      // Date: gg.aa.yyyy
        Assert.Equal(HorizontalAlignment.Right, t.AlignOf(2));
        Assert.Equal(HorizontalAlignment.Right, t.AlignOf(4));
    }

    [Fact]
    public void FromGrid_toplam_satiri_gridin_altbilgisiyle_ayni_olur()
    {
        var g = MakeGrid();
        var t = TableOf(OndaPrintDocument.FromGrid(g, "x"));
        Assert.NotNull(t.TotalsRow);
        Assert.Equal(OndaStrings.Current.Total, t.TotalsRow![0]);
        Assert.Equal(g.FormatTotalText(g.Columns[2]), t.TotalsRow[2]);
        Assert.Equal(g.FormatTotalText(g.Columns[4]), t.TotalsRow[4]);
        Assert.Equal("", t.TotalsRow[1]);
        Assert.Contains("₺", (string)t.TotalsRow[2]!);
    }

    [Fact]
    public void FromGrid_toplam_filtrelenmis_satirlari_toplar()
    {
        var g = MakeGrid();
        decimal all = ((IEnumerable<Row>)g.AllRows.Cast<Row>()).Sum(r => r.Tutar);
        g.SearchText = "ankara";
        var t = TableOf(OndaPrintDocument.FromGrid(g, "x"));
        decimal filtered = g.VisibleRows.Cast<Row>().Sum(r => r.Tutar);
        Assert.True(filtered < all);
        Assert.Equal(g.FormatTotalText(g.Columns[2]), t.TotalsRow![2]);
        Assert.Equal(filtered, (decimal)g.Sum(g.Columns[2]));
    }

    [Fact]
    public void FromGrid_toplamsiz_gridde_toplam_satiri_yoktur()
    {
        var g = MakeGrid();
        foreach (var c in g.Columns) c.ShowTotal = false;
        Assert.Null(TableOf(OndaPrintDocument.FromGrid(g, "x")).TotalsRow);
    }

    [Fact]
    public void FromGrid_cok_kolonda_yatay_secer()
    {
        Assert.False(OndaPrintDocument.FromGrid(MakeGrid(), "x").Landscape);
        Assert.True(OndaPrintDocument.FromGrid(MakeGrid(extraCols: 2), "x").Landscape);
        Assert.False(OndaPrintDocument.FromGrid(MakeGrid(extraCols: 2), "x", landscape: false).Landscape);
        Assert.True(OndaPrintDocument.FromGrid(MakeGrid(), "x", landscape: true).Landscape);
    }

    [Fact]
    public void FromGrid_belgesi_sayfalanir_ve_kolon_orani_gridden_gelir()
    {
        var g = MakeGrid(120);
        var doc = OndaPrintDocument.FromGrid(g, "Müşteri listesi");
        var t = TableOf(doc);
        Assert.Equal(220f, t.Columns[0].Width);
        Assert.Equal(140f, t.Columns[2].Width);
        var l = PrintPaginator.Layout(doc);
        Assert.True(l.Count >= 2);
        var names = l.Pages.SelectMany(Texts).Where(x => x.Text.StartsWith("Müşteri ") && char.IsDigit(x.Text[8])).Select(x => x.Text).ToList();
        Assert.Equal(120, names.Distinct().Count());
        Assert.True(doc.ShowPrintDate);
    }

    [Fact]
    public void FromListView_listenin_gridini_ve_basligini_kullanir()
    {
        var list = new OndaListView { Title = "Müşteriler" };
        list.Grid.Columns.Add(new OndaGridColumn("Ad", "Ünvan", 200));
        list.DataSource = new[] { new Row("A", "B", 1m, DateTime.Today, 1, true, "") };
        var doc = OndaPrintDocument.FromListView(list);
        Assert.Equal("Müşteriler", doc.Title);
        Assert.Single(TableOf(doc).Rows);
    }

    [Fact]
    public void FromGrid_bos_gridden_bos_tablo_uretir()
    {
        var g = new OndaGrid();
        g.Columns.Add(new OndaGridColumn("Ad", "Ad", 100));
        g.DataSource = new List<Row>();
        var doc = OndaPrintDocument.FromGrid(g, "Boş");
        Assert.Empty(TableOf(doc).Rows);
        Assert.Equal(1, PrintPaginator.Layout(doc).Count);
        Assert.Throws<ArgumentNullException>(() => OndaPrintDocument.FromGrid(null!, "x"));
    }

    // ---- Önizleme hesapları ----

    [Fact]
    public void Genislige_sigdir_sayfa_genisligini_doldurur()
    {
        float z = PrintPreviewMath.FitWidth(1000, 210, 20);
        Assert.Equal(960f, 210 * z, 2);
    }

    [Fact]
    public void Sayfaya_sigdir_genislik_ve_yukseklikten_kucugunu_alir()
    {
        // geniş ve kısa görünüm: yükseklik sınırlar
        float z = PrintPreviewMath.FitPage(1400, 600, 210, 297, 20);
        Assert.Equal(560f, 297 * z, 2);
        // dar ve uzun görünüm: genişlik sınırlar
        float z2 = PrintPreviewMath.FitPage(400, 1200, 210, 297, 20);
        Assert.Equal(360f, 210 * z2, 2);
        // yatay sayfa
        Assert.True(PrintPreviewMath.FitPage(1000, 700, 297, 210, 20) > 0);
    }

    [Fact]
    public void Yuzde_yuz_gercek_boyuttur_ve_yakinlastirma_sinirlanir()
    {
        float a = PrintPreviewMath.ActualPxPerMm(96);
        Assert.Equal(96f / 25.4f, a, 4);
        Assert.Equal(100, PrintPreviewMath.Percent(a, 96));
        Assert.Equal(150, PrintPreviewMath.Percent(a * 1.5f, 96));
        Assert.Equal(a * 4, PrintPreviewMath.ClampZoom(a * 20, 96), 3);
        Assert.Equal(a * 0.25f, PrintPreviewMath.ClampZoom(a * 0.01f, 96), 3);
        Assert.Equal(a, PrintPreviewMath.ClampZoom(a, 96), 3);
    }

    [Fact]
    public void Tekerlekle_yakinlastirma_yonu_dogrudur()
    {
        float a = PrintPreviewMath.ActualPxPerMm(96);
        Assert.True(PrintPreviewMath.WheelZoom(a, 120, 96) > a);
        Assert.True(PrintPreviewMath.WheelZoom(a, -120, 96) < a);
        Assert.Equal(a, PrintPreviewMath.WheelZoom(a, 0, 96), 4);
        Assert.Equal(a * 4, PrintPreviewMath.WheelZoom(a * 3.9f, 1200, 96), 3);
    }

    [Fact]
    public void Sayfa_konumlari_ust_bosluk_ve_aralikla_dizilir()
    {
        var h = new[] { 100f, 100f, 100f };
        Assert.Equal(new[] { 20f, 130f, 240f }, PrintPreviewMath.PageTops(h, 20, 10));
    }
    [Fact]
    public void Icerik_yuksekligi_ust_alt_bosluk_ve_aralari_icerir()
    {
        var h = new[] { 100f, 100f, 100f };
        Assert.Equal(20 + 300 + 20 + 20f, PrintPreviewMath.ContentHeight(h, 20, 10));
        Assert.Equal(40f, PrintPreviewMath.ContentHeight(Array.Empty<float>(), 20, 10));
    }

    [Fact]
    public void Gecerli_sayfa_en_cok_gorunen_sayfadir()
    {
        var h = new[] { 100f, 100f, 100f };
        var tops = PrintPreviewMath.PageTops(h, 20, 10);   // 20, 130, 240
        Assert.Equal(0, PrintPreviewMath.CurrentPage(tops, h, 0, 100));
        Assert.Equal(1, PrintPreviewMath.CurrentPage(tops, h, 100, 100));    // 100..200: sayfa 0'dan 0 (20-120 → 20 piksel), sayfa 1'den 70
        Assert.Equal(2, PrintPreviewMath.CurrentPage(tops, h, 300, 100));
        Assert.Equal(-1, PrintPreviewMath.CurrentPage(Array.Empty<float>(), Array.Empty<float>(), 0, 100));
    }

    [Fact]
    public void Sayfaya_gitme_konumu_gecerli_araliga_cekilir()
    {
        var h = new[] { 100f, 100f, 100f };
        var tops = PrintPreviewMath.PageTops(h, 20, 10);
        float content = PrintPreviewMath.ContentHeight(h, 20, 10);   // 360
        Assert.Equal(0f, PrintPreviewMath.ScrollForPage(tops, 0, 20, content, 200));
        Assert.Equal(110f, PrintPreviewMath.ScrollForPage(tops, 1, 20, content, 200));
        Assert.Equal(160f, PrintPreviewMath.ScrollForPage(tops, 2, 20, content, 200));   // 220 → en fazla 360-200
        Assert.Equal(160f, PrintPreviewMath.ScrollForPage(tops, 99, 20, content, 200));
        Assert.Equal(0f, PrintPreviewMath.ScrollForPage(Array.Empty<float>(), 0, 20, 40, 200));
    }

    [Fact]
    public void Kucuk_resim_orani_sayfa_oranini_korur()
    {
        Assert.Equal(147, PrintPreviewMath.ThumbHeight(104, 210, 297));
        Assert.Equal(74, PrintPreviewMath.ThumbHeight(104, 297, 210));
    }

    [Fact]
    public void Kucuk_resim_seridi_secili_sayfayi_gorunur_kilar()
    {
        Assert.Equal(50f, PrintPreviewMath.EnsureVisible(50, 60, 40, 100));     // zaten görünüyor
        Assert.Equal(30f, PrintPreviewMath.EnsureVisible(50, 30, 40, 100));     // yukarıda kaldı
        Assert.Equal(60f, PrintPreviewMath.EnsureVisible(50, 120, 40, 100));   // aşağıda kaldı
    }

    // ---- Çizim ----

    [Fact]
    public void Kucuk_resim_sayfa_oraninda_beyaz_zeminle_cizilir()
    {
        var l = PrintPaginator.Layout(new OndaPrintDocument { Title = "Rapor" }.AddParagraph("Merhaba dünya"));
        using var bmp = PrintRenderer.Thumbnail(l, l.Pages[0], 210);
        Assert.Equal(210, bmp.Width);
        Assert.Equal(297, bmp.Height);
        Assert.Equal(Color.FromArgb(255, 255, 255, 255).ToArgb(), bmp.GetPixel(2, 290).ToArgb());
        bool inked = false;
        for (int y = 0; y < 100 && !inked; y++)
            for (int x = 0; x < 210; x++)
                if (bmp.GetPixel(x, y).R < 200) { inked = true; break; }
        Assert.True(inked);
    }

    [Fact]
    public void Yazi_ekran_olceginde_de_milimetre_biriminde_cizilir()
    {
        // 1 mm = 4 piksel: 10 mm'lik çizgi 40 piksel olmalı
        var page = new PrintPageData();
        page.Cmds.Add(new PrintLine(5, 5, 15, 5, 0.5f, PrintInk.Text));
        using var bmp = new Bitmap(100, 40);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            PrintRenderer.UseMillimeters(g, 4f);
            PrintRenderer.Draw(g, page);
        }
        int dark = 0, minX = int.MaxValue, maxX = -1;
        for (int x = 0; x < 100; x++)
            if (bmp.GetPixel(x, 20).R < 128) { dark++; minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
        Assert.InRange(minX, 18, 22);
        Assert.InRange(maxX, 58, 62);
        Assert.True(dark >= 38);
    }

    [Fact]
    public void Dosya_adindan_gecersiz_karakterler_atilir()
    {
        Assert.Equal("Fatura 2026", OndaPrintPreview.SafeFileName("Fatura: 2026?"));
        Assert.Equal("belge", OndaPrintPreview.SafeFileName("???"));
    }
}
