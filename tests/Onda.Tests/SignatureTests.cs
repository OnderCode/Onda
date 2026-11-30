using System.Xml.Linq;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaSignaturePad mantığı: hıza göre kalınlık, yumuşatma, ölçekleme, veri biçimi, dışa aktarım, geri alma, doğrulama.</summary>
[Collection("Motion")]
public class SignatureTests
{
    // ---- yardımcılar ----

    /// <summary>Sinüs eğrisi üzerinde, her 8 ms'de bir nokta olan gerçekçi bir vuruş.</summary>
    static OndaSignatureStroke Wave(float x0 = 20f, float y0 = 60f, int count = 40, float dx = 4f, float amp = 24f, int dt = 8)
    {
        var pts = new List<OndaInkPoint>();
        for (int i = 0; i < count; i++)
            pts.Add(new OndaInkPoint(x0 + i * dx, y0 + (float)Math.Sin(i * 0.4) * amp, i * dt));
        return new OndaSignatureStroke(pts);
    }

    static OndaSignatureStroke Line(params (float X, float Y, int T)[] p)
        => new(p.Select(q => new OndaInkPoint(q.X, q.Y, q.T)));

    static OndaSignaturePad Pad(float w = 300, float h = 150)
    {
        var p = new OndaSignaturePad { Size = new Size((int)w, (int)h) };
        return p;
    }

    static OndaSignaturePad Signed()
    {
        var p = Pad();
        p.AddStroke(Wave(), 300, 150);
        p.AddStroke(Line((30, 110, 0), (120, 112, 20), (210, 108, 40)));
        return p;
    }

    // ---- kalınlık ----

    [Fact]
    public void Kalinlik_hizli_cizgi_yavastan_incedir()
    {
        var slow = new InkWidthState { Width = InkMath.InitialWidth(1f, 4f) };
        var fast = new InkWidthState { Width = InkMath.InitialWidth(1f, 4f) };
        float ws = 0, wf = 0;
        for (int i = 1; i <= 12; i++)
        {
            ws = InkMath.Advance(ref slow, new OndaInkPoint((i - 1) * 1f, 0, (i - 1) * 16), new OndaInkPoint(i * 1f, 0, i * 16), 1f, 4f);
            wf = InkMath.Advance(ref fast, new OndaInkPoint((i - 1) * 20f, 0, (i - 1) * 8), new OndaInkPoint(i * 20f, 0, i * 8), 1f, 4f);
        }
        Assert.True(wf < ws, $"hızlı {wf} < yavaş {ws} olmalı");
        Assert.True(ws > 3f);
        Assert.True(wf < 1.5f);
    }

    [Fact]
    public void Kalinlik_her_zaman_min_max_araliginda()
    {
        var st = Wave(count: 80, dx: 15f, dt: 1);
        foreach (float w in InkMath.Widths(st.Points, 1.1f, 3.4f))
            Assert.InRange(w, 1.1f, 3.4f);
        foreach (float w in InkMath.Widths(Wave(count: 80, dx: 0.9f, dt: 40).Points, 1.1f, 3.4f))
            Assert.InRange(w, 1.1f, 3.4f);
    }

    [Fact]
    public void Kalinlik_ilk_nokta_baslangic_degeri()
    {
        var w = InkMath.Widths(Wave().Points, 1f, 4f);
        Assert.Equal(InkMath.InitialWidth(1f, 4f), w[0], 3);
    }

    [Fact]
    public void Kalinlik_ayni_zaman_damgasi_sifira_bolmez()
    {
        var w = InkMath.Widths(Line((0, 0, 5), (10, 0, 5), (20, 0, 5)).Points, 1f, 4f);
        Assert.All(w, v => Assert.False(float.IsNaN(v) || float.IsInfinity(v)));
    }

    [Fact]
    public void Kalinlik_artimli_hesap_toplu_hesapla_ayni()
    {
        var pts = Wave().Points;
        var all = InkMath.Widths(pts, 1.1f, 3.4f);
        var st = new InkWidthState { Width = InkMath.InitialWidth(1.1f, 3.4f) };
        for (int i = 1; i < pts.Count; i++)
            Assert.Equal(all[i], InkMath.Advance(ref st, pts[i - 1], pts[i], 1.1f, 3.4f), 5);
    }

    // ---- yumuşatma ----

    [Fact]
    public void Yumusatma_tek_nokta_tek_ornek()
    {
        var s = Line((10, 20, 0));
        var smp = InkMath.Smooth(s.Points, InkMath.Widths(s.Points, 1f, 3f));
        Assert.Single(smp);
        Assert.Equal(10f, smp[0].X);
        Assert.Equal(20f, smp[0].Y);
    }

    [Fact]
    public void Yumusatma_ilk_ve_son_noktadan_gecer()
    {
        var s = Wave();
        var smp = InkMath.Smooth(s.Points, InkMath.Widths(s.Points, 1f, 3f));
        var p = s.Points;
        Assert.Equal(p[0].X, smp[0].X, 3);
        Assert.Equal(p[0].Y, smp[0].Y, 3);
        Assert.Equal(p[p.Count - 1].X, smp[smp.Count - 1].X, 3);
        Assert.Equal(p[p.Count - 1].Y, smp[smp.Count - 1].Y, 3);
    }

    [Fact]
    public void Yumusatma_ornekler_sik_aralikli()
    {
        var s = Wave();
        var smp = InkMath.Smooth(s.Points, InkMath.Widths(s.Points, 1f, 3f));
        for (int i = 1; i < smp.Count; i++)
        {
            float d = (float)Math.Sqrt(Math.Pow(smp[i].X - smp[i - 1].X, 2) + Math.Pow(smp[i].Y - smp[i - 1].Y, 2));
            Assert.True(d <= InkMath.Step * 1.5f, $"{i}. aralık {d}");
        }
    }

    [Fact]
    public void Yumusatma_kose_noktalari_kesmez_ama_yakin_kalir()
    {
        // dik köşe: yumuşatılmış eğri köşe noktasının iç tarafından geçer, ama çok uzaklaşmaz
        var s = Line((0, 0, 0), (50, 0, 20), (50, 50, 40));
        var smp = InkMath.Smooth(s.Points, InkMath.Widths(s.Points, 1f, 3f));
        float best = smp.Min(q => (float)Math.Sqrt(Math.Pow(q.X - 50, 2) + Math.Pow(q.Y - 0, 2)));
        Assert.InRange(best, 5f, 20f);
    }

    [Fact]
    public void Yumusatma_artimli_parcalar_butunle_ayni()
    {
        var pts = Wave(count: 12).Points;
        var w = InkMath.Widths(pts, 1.1f, 3.4f);
        var whole = InkMath.Smooth(pts, w);

        var joined = new List<InkSample>();
        for (int k = 2; k <= pts.Count; k++)
        {
            var piece = InkMath.CommittedPiece(pts.Take(k).ToList(), w.Take(k).ToList());
            joined.AddRange(joined.Count == 0 ? piece : piece.Skip(1));
        }
        var tail = InkMath.Tail(pts, w);
        joined.AddRange(tail.Skip(1));

        Assert.Equal(whole.Count, joined.Count);
        for (int i = 0; i < whole.Count; i++)
        {
            Assert.Equal(whole[i].X, joined[i].X, 3);
            Assert.Equal(whole[i].Y, joined[i].Y, 3);
            Assert.Equal(whole[i].W, joined[i].W, 3);
        }
    }

    [Fact]
    public void Kuyruk_ve_parca_bos_girdide_bos()
    {
        Assert.Empty(InkMath.CommittedPiece(new List<OndaInkPoint>(), new List<float>()));
        Assert.Empty(InkMath.Tail(new List<OndaInkPoint>(), new List<float>()));
        Assert.Empty(InkMath.Smooth(new List<OndaInkPoint>(), new List<float>()));
    }

    // ---- sınır kutusu ve ölçek ----

    [Fact]
    public void Sinir_kutusu_kalem_kalinligini_icerir()
    {
        var s = Line((10, 10, 0), (60, 10, 30));
        var smp = InkMath.Smooth(s.Points, new[] { 4f, 4f });
        var b = InkMath.Bounds(new[] { smp });
        Assert.Equal(8f, b.Left, 2);
        Assert.Equal(62f, b.Right, 2);
        Assert.Equal(8f, b.Top, 2);
        Assert.Equal(12f, b.Bottom, 2);
    }

    [Fact]
    public void Sinir_kutusu_bos_girdide_bos()
        => Assert.True(InkMath.Bounds(new List<List<InkSample>>()).IsEmpty);

    [Fact]
    public void Olcek_oran_korunur_ve_ortalanir()
    {
        var f = InkMath.Fit(360, 170, 720, 340);
        Assert.Equal(2f, f.S, 4);
        Assert.Equal(0f, f.X, 3);
        Assert.Equal(0f, f.Y, 3);

        var wide = InkMath.Fit(360, 170, 720, 170);
        Assert.Equal(1f, wide.S, 4);
        Assert.Equal(180f, wide.X, 3);
        Assert.Equal(0f, wide.Y, 3);

        var tall = InkMath.Fit(360, 170, 360, 340);
        Assert.Equal(1f, tall.S, 4);
        Assert.Equal(0f, tall.X, 3);
        Assert.Equal(85f, tall.Y, 3);
    }

    [Fact]
    public void Olcek_gecersiz_girdide_birim_donusum()
        => Assert.Equal((1f, 0f, 0f), InkMath.Fit(0, 0, 100, 100));

    [Fact]
    public void KenarBosluklu_sigdirma_merkezi_hedefin_ortasina_koyar()
    {
        var box = new RectangleF(40, 30, 100, 40);
        var f = InkMath.FitBox(box, 400, 200, 20);
        float cx = (box.X + box.Width / 2) * f.S + f.X, cy = (box.Y + box.Height / 2) * f.S + f.Y;
        Assert.Equal(200f, cx, 2);
        Assert.Equal(100f, cy, 2);
        Assert.True(box.Width * f.S <= 400 - 40 + 0.01f);
        Assert.True(box.Height * f.S <= 200 - 40 + 0.01f);
    }

    [Fact]
    public void Kontrol_boyutu_degisince_imza_orantili_olceklenir()
    {
        var p = Pad(300, 150);
        p.AddStroke(Wave(), 300, 150);
        Assert.Equal(1f, p.InkTransform().S, 3);
        p.Size = new Size(600, 300);
        Assert.Equal(2f, p.InkTransform().S, 3);
        p.Size = new Size(150, 300);
        Assert.Equal(0.5f, p.InkTransform().S, 3);
        Assert.Equal(0f, p.InkTransform().X, 3);
        Assert.Equal(112.5f, p.InkTransform().Y, 3);
    }

    // ---- veri biçimi ----

    [Fact]
    public void Veri_gidis_donus_noktalari_korur()
    {
        var strokes = new List<OndaSignatureStroke> { Wave(), Line((5.04f, 7.26f, 0), (9.5f, 120.12f, 33), (300.4f, 2.2f, 90)) };
        string data = InkMath.Encode(strokes, 300f, 150.5f);
        Assert.StartsWith("OSG1.", data);

        var back = InkMath.Decode(data);
        Assert.Equal(300f, back.W, 2);
        Assert.Equal(150.5f, back.H, 2);
        Assert.Equal(strokes.Count, back.Strokes.Count);
        for (int s = 0; s < strokes.Count; s++)
        {
            Assert.Equal(strokes[s].Points.Count, back.Strokes[s].Points.Count);
            for (int i = 0; i < strokes[s].Points.Count; i++)
            {
                Assert.Equal(strokes[s].Points[i].X, back.Strokes[s].Points[i].X, 1);
                Assert.Equal(strokes[s].Points[i].Y, back.Strokes[s].Points[i].Y, 1);
                Assert.Equal(strokes[s].Points[i].T, back.Strokes[s].Points[i].T);
            }
        }
        // ikinci tur birebir aynı metni üretir
        Assert.Equal(data, InkMath.Encode(back.Strokes, back.W, back.H));
    }

    [Fact]
    public void Veri_negatif_ve_buyuk_koordinatlar()
    {
        var st = Line((-12.3f, -4.5f, 0), (900.7f, 1200.1f, 5), (-0.1f, 0f, 5));
        var back = InkMath.Decode(InkMath.Encode(new[] { st }, 10f, 10f));
        Assert.Equal(-12.3f, back.Strokes[0].Points[0].X, 1);
        Assert.Equal(900.7f, back.Strokes[0].Points[1].X, 1);
        Assert.Equal(1200.1f, back.Strokes[0].Points[1].Y, 1);
        Assert.Equal(-0.1f, back.Strokes[0].Points[2].X, 1);
    }

    [Fact]
    public void Veri_kompakt()
    {
        // 40 noktalık bir vuruş, noktaların çıplak metin karşılığından (~15 bayt/nokta) çok daha küçük olmalı
        string data = InkMath.Encode(new[] { Wave() }, 300f, 150f);
        Assert.True(data.Length < 40 * 8, $"{data.Length} karakter");
    }

    [Fact]
    public void Veri_bos_imza_bos_metin()
        => Assert.Equal("", InkMath.Encode(new List<OndaSignatureStroke>(), 300f, 150f));

    [Theory]
    [InlineData("merhaba")]
    [InlineData("OSG1.")]
    [InlineData("OSG1.%%%")]
    [InlineData("OSG1.AQ==")]
    [InlineData("OSG2.AQEB")]
    public void Veri_bozuk_metin_FormatException(string bad)
        => Assert.Throws<FormatException>(() => InkMath.Decode(bad));

    [Fact]
    public void Veri_kesik_metin_FormatException()
    {
        string data = InkMath.Encode(new[] { Wave() }, 300f, 150f);
        string cut = data.Substring(0, data.Length / 2);
        cut = cut.Substring(0, cut.Length - cut.Length % 4);
        Assert.Throws<FormatException>(() => InkMath.Decode(cut));
    }

    [Fact]
    public void Kontrol_ToData_LoadData_gidis_donus()
    {
        var a = Signed();
        string data = a.ToData();
        var b = Pad();
        int changed = 0;
        b.SignatureChanged += (_, _) => changed++;
        b.LoadData(data);

        Assert.Equal(1, changed);
        Assert.Equal(a.Strokes.Count, b.Strokes.Count);
        Assert.Equal(data, b.ToData());
        Assert.False(b.IsEmpty);
        Assert.Equal(a.InkSize, b.InkSize);
        // 0,1 birim hassasiyetle yuvarlandığı için ilk turdan sonra çıktı sabitlenir; a ile fark yalnız yuvarlama kadar
        var c = Pad();
        c.LoadData(b.ToData());
        Assert.Equal(b.ToSvg(), c.ToSvg());
        Assert.InRange(Math.Abs(a.InkBounds().Width - b.InkBounds().Width), 0f, 0.3f);
    }

    [Fact]
    public void Kontrol_LoadData_bos_metin_temizler_bozuk_metin_dokunmaz()
    {
        var p = Signed();
        Assert.Throws<FormatException>(() => p.LoadData("OSG1.zzz"));
        Assert.Equal(2, p.Strokes.Count);
        p.LoadData("");
        Assert.True(p.IsEmpty);
        Assert.Equal("", p.ToData());
        p.LoadData(null);
        Assert.True(p.IsEmpty);
    }

    // ---- geri al / temizle ----

    [Fact]
    public void Undo_son_vurusu_geri_alir()
    {
        var p = Signed();
        Assert.True(p.Undo());
        Assert.Single(p.Strokes);
        Assert.True(p.Undo());
        Assert.True(p.IsEmpty);
        Assert.False(p.Undo());
    }

    [Fact]
    public void Clear_sonrasi_Undo_imzayi_geri_getirir()
    {
        var p = Signed();
        string before = p.ToData();
        p.Clear();
        Assert.True(p.IsEmpty);
        Assert.True(p.CanUndo);
        Assert.True(p.Undo());
        Assert.Equal(before, p.ToData());
        Assert.Equal(2, p.Strokes.Count);
    }

    [Fact]
    public void Clear_sonrasi_yeni_vurus_gelince_geri_getirme_kalkar()
    {
        var p = Signed();
        p.Clear();
        p.AddStroke(Wave(), 300, 150);
        Assert.Single(p.Strokes);
        Assert.True(p.Undo());
        Assert.True(p.IsEmpty);
        Assert.False(p.CanUndo);
        Assert.False(p.Undo());
    }

    [Fact]
    public void Clear_bos_imzada_bir_sey_yapmaz_ve_olay_yok()
    {
        var p = Pad();
        int n = 0;
        p.SignatureChanged += (_, _) => n++;
        p.Clear();
        Assert.Equal(0, n);
        Assert.False(p.CanUndo);
    }

    [Fact]
    public void SignatureChanged_her_degisimde_bir_kez()
    {
        var p = Pad();
        int n = 0;
        p.SignatureChanged += (_, _) => n++;
        p.AddStroke(Wave(), 300, 150);   // 1
        p.AddStroke(Wave());             // 2
        p.Undo();                        // 3
        p.Clear();                       // 4
        p.Undo();                        // 5 (temizlenen geri geldi)
        Assert.Equal(5, n);
    }

    [Fact]
    public void Strokes_salt_okunur()
    {
        var p = Signed();
        var list = (IList<OndaSignatureStroke>)p.Strokes;
        Assert.True(list.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => list.Add(Wave()));
    }

    // ---- dışa aktarım ----

    [Fact]
    public void Svg_gecerli_xml_ve_path_icerir()
    {
        var doc = XDocument.Parse(Signed().ToSvg());
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert.Equal(ns + "svg", doc.Root!.Name);
        Assert.NotNull(doc.Root.Attribute("viewBox"));
        var paths = doc.Descendants(ns + "path").ToList();
        Assert.Equal(2, paths.Count);
        Assert.All(paths, x => Assert.StartsWith("M", x.Attribute("d")!.Value));
        Assert.Equal("#141e46", doc.Descendants(ns + "g").First().Attribute("fill")!.Value);
    }

    [Fact]
    public void Svg_bos_imza_ve_tek_nokta_gecerli()
    {
        XNamespace ns = "http://www.w3.org/2000/svg";
        var empty = XDocument.Parse(Pad().ToSvg());
        Assert.Empty(empty.Descendants(ns + "path"));

        var dot = Pad();
        dot.AddStroke(Line((50, 50, 0)), 300, 150);
        var d = XDocument.Parse(dot.ToSvg());
        Assert.Single(d.Descendants(ns + "circle"));
    }

    [Fact]
    public void Svg_kalem_rengi_ExportPenColor()
    {
        var p = Signed();
        p.ExportPenColor = Color.FromArgb(200, 16, 46);
        Assert.Contains("#c8102e", p.ToSvg());
    }

    [Fact]
    public void Svg_ondalik_ayirac_nokta()
    {
        // Türkçe bölgesel ayarda bile virgül çıkmamalı
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            string svg = Signed().ToSvg();
            Assert.DoesNotContain(",", svg);
            XDocument.Parse(svg);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void Gorsel_kirpar_ortalar_kenar_birakir()
    {
        var p = Signed();
        using var bmp = p.ToImage(400, 200, transparent: true, trim: true);
        Assert.Equal(new Size(400, 200), bmp.Size);
        var box = AlphaBox(bmp);
        Assert.False(box.IsEmpty);
        Assert.True(box.Left >= 2 && box.Top >= 2, $"kenar boşluğu yok: {box}");
        Assert.True(box.Right <= 398 && box.Bottom <= 198, $"taşıyor: {box}");
        // imza ortada: sol/sağ ve üst/alt boşluk neredeyse eşit
        Assert.InRange(Math.Abs(box.Left - (400 - box.Right)), 0, 3);
        Assert.InRange(Math.Abs(box.Top - (200 - box.Bottom)), 0, 3);
        // yeterince büyük: hedef alanın büyük kısmını kullanır
        Assert.True(box.Width > 400 * 0.8 || box.Height > 200 * 0.8);
    }

    [Fact]
    public void Gorsel_sag_alta_cizilmis_kucuk_imza_yine_ortalanir()
    {
        var p = Pad(300, 150);
        p.AddStroke(Line((220, 120, 0), (250, 125, 20), (280, 118, 40)), 300, 150);
        using var bmp = p.ToImage(300, 100, true, true);
        var box = AlphaBox(bmp);
        Assert.InRange(Math.Abs(box.Left - (300 - box.Right)), 0, 3);
        Assert.InRange(Math.Abs(box.Top - (100 - box.Bottom)), 0, 3);
    }

    [Fact]
    public void Gorsel_saydam_kose_ve_opak_zemin()
    {
        var p = Signed();
        using var t = p.ToImage(200, 100, true, true);
        Assert.Equal(0, t.GetPixel(0, 0).A);
        using var o = p.ToImage(200, 100, false, true);
        Assert.Equal(Color.White.ToArgb(), o.GetPixel(0, 0).ToArgb());
    }

    [Fact]
    public void Gorsel_kalem_rengi_ExportPenColor()
    {
        var p = Pad();
        p.ExportPenColor = Color.FromArgb(200, 16, 46);
        p.AddStroke(Line((10, 75.5f, 0), (290, 75.5f, 300)), 300, 150);
        using var bmp = p.ToImage(300, 150, true, false);
        Color mid = bmp.GetPixel(150, 75);
        Assert.InRange(mid.A, 250, 255);
        Assert.InRange(mid.R, 197, 203);
        Assert.InRange(mid.G, 13, 19);
        Assert.InRange(mid.B, 43, 49);
    }

    [Fact]
    public void Gorsel_kirpmadan_butun_alan_sigdirilir()
    {
        var p = Pad(300, 150);
        p.AddStroke(Line((10, 75, 0), (290, 75, 300)), 300, 150);
        using var bmp = p.ToImage(600, 300, true, false);
        var box = AlphaBox(bmp);
        // çizgi tam genişlikte: 10..290 mantıksal → ×2 ölçekle ~20..580
        Assert.InRange(box.Left, 15, 25);
        Assert.InRange(box.Right, 575, 585);
        Assert.InRange((box.Top + box.Bottom) / 2, 148, 152);
    }

    [Fact]
    public void Gorsel_bos_imza_saydam_bitmap_ve_gecersiz_boyut_hata()
    {
        var p = Pad();
        using var bmp = p.ToImage(50, 20);
        Assert.True(AlphaBox(bmp).IsEmpty);
        Assert.Throws<ArgumentOutOfRangeException>(() => p.ToImage(0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => p.ToImage(10, 0));
    }

    [Fact]
    public void SavePng_gecerli_png_yazar()
    {
        string path = Path.Combine(Path.GetTempPath(), "onda-sig-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            Signed().SavePng(path, 300, 120);
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 100);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes.Take(4).ToArray());
            using var img = System.Drawing.Image.FromFile(path);
            Assert.Equal(new Size(300, 120), img.Size);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void InkBounds_imzayi_sarar()
    {
        var p = Pad();
        p.AddStroke(Line((10, 20, 0), (110, 70, 30)), 300, 150);
        var b = p.InkBounds();
        Assert.True(b.Left <= 10 && b.Top <= 20 && b.Right >= 110 && b.Bottom >= 70);
        Assert.True(b.Left > 5 && b.Right < 115);
    }

    /// <summary>Saydam olmayan piksellerin kutusu (yoksa boş).</summary>
    static Rectangle AlphaBox(Bitmap bmp)
    {
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
                if (bmp.GetPixel(x, y).A > 20)
                {
                    x0 = Math.Min(x0, x); y0 = Math.Min(y0, y);
                    x1 = Math.Max(x1, x + 1); y1 = Math.Max(y1, y + 1);
                }
        return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1, y1);
    }

    // ---- doğrulama ve özellikler ----

    [Fact]
    public void Dogrulama_zorunlu_bos_imza_hata_verir_imza_atilinca_kalkar()
    {
        var p = Pad();
        p.Required = true;
        Assert.False(p.ValidateInput());
        Assert.True(p.HasError);
        Assert.Equal(OndaStrings.Current.SignatureRequired, p.ErrorText);
        p.AddStroke(Wave(), 300, 150);
        Assert.True(p.ValidateInput());
        Assert.False(p.HasError);
    }

    [Fact]
    public void Dogrulama_zorunlu_degilse_gecerli()
    {
        var p = Pad();
        Assert.True(p.ValidateInput());
        Assert.False(p.HasError);
    }

    [Fact]
    public void OndaValidate_All_imza_alanini_da_dogrular()
    {
        var host = new Panel();
        var pad = Pad();
        pad.Required = true;
        host.Controls.Add(pad);
        Assert.False(OndaValidate.All(host));
        Assert.True(pad.HasError);
        pad.AddStroke(Wave(), 300, 150);
        Assert.True(OndaValidate.All(host));
        Assert.False(pad.HasError);
    }

    [Fact]
    public void OndaValidate_All_salt_okunur_imza_atlanir()
    {
        var host = new Panel();
        var pad = Pad();
        pad.Required = true;
        pad.ReadOnly = true;
        host.Controls.Add(pad);
        Assert.True(OndaValidate.All(host));
    }

    [Fact]
    public void SetError_elle_hata_gosterir_ve_kaldirir()
    {
        var p = Pad();
        p.SetError("Sunucu reddetti");
        Assert.Equal("Sunucu reddetti", p.ErrorText);
        p.SetError(null);
        Assert.False(p.HasError);
    }

    [Fact]
    public void Kalem_kalinligi_sinirlanir_ve_min_max_tutarli_kalir()
    {
        var p = Pad();
        p.MaxPenWidth = 0.1f;
        Assert.True(p.MaxPenWidth >= 0.3f);
        Assert.True(p.MinPenWidth <= p.MaxPenWidth);
        p.MinPenWidth = 5f;
        Assert.True(p.MaxPenWidth >= p.MinPenWidth);
        p.MaxPenWidth = 2f;
        Assert.True(p.MinPenWidth <= 2f);
    }

    [Fact]
    public void Kalem_kalinligi_degisince_ornekler_yenilenir()
    {
        var p = Pad();
        p.AddStroke(Wave(), 300, 150);
        float thin = p.InkBounds().Height;
        p.MinPenWidth = 6f;
        p.MaxPenWidth = 9f;
        Assert.True(p.InkBounds().Height > thin);
    }

    [Fact]
    public void ExportPenColor_bos_verilirse_varsayilana_doner()
    {
        var p = Pad();
        p.ExportPenColor = Color.Empty;
        Assert.Equal(Color.FromArgb(20, 30, 70).ToArgb(), p.ExportPenColor.ToArgb());
    }

    [Fact]
    public void Vurus_noktasiz_olusturulamaz()
    {
        Assert.Throws<ArgumentException>(() => new OndaSignatureStroke(Array.Empty<OndaInkPoint>()));
        Assert.Throws<ArgumentNullException>(() => new OndaSignatureStroke(null!));
    }

    // ---- çizim (OnPaint hatasız çalışır) ----

    static Bitmap Render(OndaSignaturePad p)
    {
        var bmp = new Bitmap(p.Width, p.Height);
        p.DrawToBitmap(bmp, new Rectangle(0, 0, p.Width, p.Height));
        return bmp;
    }

    static int DarkPixels(Bitmap b, Rectangle area)
    {
        int n = 0;
        for (int y = area.Top; y < area.Bottom; y++)
            for (int x = area.Left; x < area.Right; x++)
            {
                var c = b.GetPixel(x, y);
                if (c.R < 90 && c.G < 90 && c.B < 120) n++;
            }
        return n;
    }

    [Fact]
    public void Cizim_imza_mureekkebi_ve_bos_ipucu_cizilir_hata_vermez()
    {
        var empty = Pad(360, 170);
        using (var b0 = Render(empty)) Assert.Equal(new Size(360, 170), b0.Size);

        var p = Pad(360, 170);
        p.PenColor = Color.FromArgb(10, 10, 10);
        p.AddStroke(Line((40, 60, 0), (120, 50, 30), (200, 80, 60), (300, 55, 90)), 360, 170);
        p.Caption = "Mehmet Demir • 01.12.2026 14:20";
        using var b1 = Render(p);
        Assert.True(DarkPixels(b1, new Rectangle(30, 40, 290, 60)) > 100);

        p.PenColor = Color.FromArgb(240, 240, 240);   // açık kalem: koyu piksel kalmaz (önbellek rengi izler)
        using var b2 = Render(p);
        Assert.True(DarkPixels(b2, new Rectangle(30, 40, 290, 60)) < 20);
    }

    [Fact]
    public void Cizim_hata_ve_salt_okunur_durumlari_hata_vermez()
    {
        var p = Pad(360, 170);
        p.Required = true;
        p.ValidateInput();
        using (Render(p)) { }
        p.AddStroke(Wave(), 360, 170);
        p.ReadOnly = true;
        using (Render(p)) { }
        p.Enabled = false;
        using (Render(p)) { }
    }

    // ---- erişilebilirlik ----

    [Fact]
    public void Erisilebilirlik_cocuklar_gorunen_dugmeler()
    {
        var p = Pad();
        var a = (IOndaAccessible)p;
        Assert.Equal(0, a.A11yChildCount);
        Assert.Equal(OndaStrings.Current.SignatureEmptyState, a.A11yValue);

        p.AddStroke(Wave(), 300, 150);
        Assert.Equal(2, a.A11yChildCount);                       // geri al + temizle
        Assert.Equal(OndaStrings.Current.SignatureSignedState, a.A11yValue);

        p.Clear();
        Assert.Equal(1, a.A11yChildCount);                       // yalnız geri al (temizlenen geri gelsin)
        a.A11yChildAction(0);
        Assert.False(p.IsEmpty);
    }

    [Fact]
    public void Salt_okunur_dugme_gostermez()
    {
        var p = Signed();
        p.ReadOnly = true;
        Assert.Equal(0, ((IOndaAccessible)p).A11yChildCount);
        Assert.False(p.TabStop);
    }

    [Fact]
    public void Ingilizce_metinler_dolu()
    {
        var s = OndaStrings.English();
        Assert.Equal("Sign here", s.SignatureHint);
        Assert.NotEqual(new OndaStrings().SignatureRequired, s.SignatureRequired);
    }
}
