using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaPeek: basılı tutma, gezinme, kart içeriği ve sonradan gelen değerler.</summary>
[Collection("Motion")]
public class PeekTests
{
    sealed class Musteri
    {
        public string Ad { get; set; } = "";
        public string Sehir { get; set; } = "";
        public decimal Bakiye { get; set; }
        public bool Onay { get; set; }
        public string? Not { get; set; }
    }

    static List<Musteri> Rows() => new()
    {
        new() { Ad = "Yılmaz", Sehir = "Bursa", Bakiye = 10m },
        new() { Ad = "Demir", Sehir = "Ankara", Bakiye = 20m, Not = "Acele" },
        new() { Ad = "Kaya", Sehir = "Ankara", Bakiye = 30m },
    };

    long _now;

    (OndaGrid grid, OndaPeek peek, List<Musteri> rows) Make(bool edit = false)
    {
        OndaStrings.Current = OndaStrings.Turkish();
        var rows = Rows();
        var grid = new OndaGrid { Size = new Size(600, 300), DataSource = rows, AllowEdit = edit, SelectedIndex = 0 };
        var peek = new OndaPeek(grid) { Headless = true, Clock = () => _now };
        return (grid, peek, rows);
    }

    static KeyEventArgs Key(OndaGrid g, string method, Keys k)
    {
        var e = new KeyEventArgs(k);
        typeof(OndaGrid).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(KeyEventArgs) }, null)!.Invoke(g, new object[] { e });
        return e;
    }
    static KeyEventArgs Down(OndaGrid g, Keys k) => Key(g, "OnKeyDown", k);
    static KeyEventArgs Up(OndaGrid g, Keys k) => Key(g, "OnKeyUp", k);

    static void Pump(Func<bool> until)
    {
        var sw = Stopwatch.StartNew();
        // duraklayan CI makinesinde yalnız saate güvenilmez: ileti döngüsü de yeterince dönmüş olmalı
        for (int turn = 0; !until() && (sw.ElapsedMilliseconds < 3000 || turn < 200); turn++)
        {
            Application.DoEvents();
            Thread.Sleep(2);
        }
        Assert.True(until());
    }

    static string Text(OndaPeek p, string label) => p.Content!.Lines.Single(l => l.Label == label).Text;

    // ---- Tuşlar ----

    [Fact]
    public void Basili_tutunca_acilir_birakinca_kapanir()
    {
        var (g, p, _) = Make();
        Assert.True(Down(g, Keys.Space).Handled);
        Assert.True(p.IsOpen);
        _now = 100;
        for (int i = 0; i < 5; i++) Down(g, Keys.Space); // tuş tekrarı kartı kapatmaz
        Assert.True(p.IsOpen);
        _now = OndaPeek.HoldMs;
        Up(g, Keys.Space);
        Assert.False(p.IsOpen);
    }

    [Fact]
    public void Kisa_basis_acik_birakir_ikincisi_kapatir()
    {
        var (g, p, _) = Make();
        Down(g, Keys.Space); _now = 80; Up(g, Keys.Space);
        Assert.True(p.IsOpen);
        Assert.False(p.IsHeld);
        Down(g, Keys.Space);
        Assert.False(p.IsOpen);
        Up(g, Keys.Space);
        Assert.False(p.IsOpen);
    }

    [Fact]
    public void Basiliyken_gezinir_kart_secimi_izler()
    {
        var (g, p, rows) = Make();
        Down(g, Keys.Space);
        Assert.Equal("Yılmaz", p.Content!.Title);
        Down(g, Keys.Down);
        Assert.Same(rows[1], p.Item);
        Assert.Equal("Demir", p.Content!.Title);
        _now = 900; Up(g, Keys.Space);
        Assert.False(p.IsOpen);
        Assert.Equal(1, g.SelectedIndex);
    }

    [Fact]
    public void Enter_acma_istegi_verir_dinleyen_yoksa_tabloya_kalir()
    {
        var (g, p, rows) = Make();
        var activated = new List<object>();
        g.RowActivated += (_, e) => activated.Add(e.Item);
        g.SelectedIndex = 1;
        p.Show(); Down(g, Keys.Enter);
        Assert.False(p.IsOpen);
        Assert.Same(rows[1], Assert.Single(activated));

        var asked = new List<OndaRowEventArgs>();
        p.OpenRequested += (_, e) => asked.Add(e);
        p.Show(); Down(g, Keys.Enter);
        Assert.Single(activated);
        Assert.Same(rows[1], Assert.Single(asked).Item);
        Assert.Equal(1, asked[0].Index);
        Down(g, Keys.Enter); // kart kapalıyken Enter tablonundur
        Assert.Equal(2, activated.Count);
    }

    [Fact]
    public void Esc_yalniz_kart_acikken_tablonundur()
    {
        var (g, p, _) = Make();
        bool Input() => (bool)typeof(OndaGrid).GetMethod("IsInputKey", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(g, new object[] { Keys.Escape })!;
        Assert.False(Input());
        p.Show();
        Assert.True(Input());
        Assert.True(Down(g, Keys.Escape).Handled);
        Assert.False(p.IsOpen);
        Assert.False(Input());
    }

    [Fact]
    public void Onay_kutusunda_bosluk_isaretler_shift_bosluk_kart_acar()
    {
        var (g, p, rows) = Make(edit: true);
        while (g.CurrentCell()!.Value.Column.Field != "Onay") Down(g, Keys.Right);
        Down(g, Keys.Space);
        Assert.False(p.IsOpen);
        Assert.True(rows[0].Onay);
        Down(g, Keys.Shift | Keys.Space);
        Assert.True(p.IsOpen);
        Assert.True(rows[0].Onay);
    }

    [Fact]
    public void Kapaliyken_ya_da_secim_yokken_acilmaz()
    {
        var (g, p, _) = Make();
        p.Enabled = false;
        Assert.False(Down(g, Keys.Space).Handled);
        p.Enabled = true;
        g.SelectedIndex = -1;
        p.Show();
        Assert.False(p.IsOpen);
        g.SelectedIndex = 0; p.Show(); p.Enabled = false;
        Assert.False(p.IsOpen);
    }

    [Fact]
    public void Baska_dinleyicinin_isledigi_tus_karta_gelmez()
    {
        var (g, p, _) = Make();
        g.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) e.Handled = true; };
        Down(g, Keys.Space);
        Assert.False(p.IsOpen);
    }

    [Fact]
    public void Tablo_birakilinca_baglanti_kalkar()
    {
        var (g, p, _) = Make();
        p.Show();
        p.Grid = null;
        Assert.False(p.IsOpen);
        Assert.False(Down(g, Keys.Space).Handled);
        p.Grid = g; p.Show();
        g.Dispose();
        Assert.False(p.IsOpen);
        Assert.Null(p.Grid);
        p.Dispose();
    }

    // ---- İçerik ----

    [Fact]
    public void Hazir_kart_gizli_kolonlari_da_gosterir()
    {
        var (g, p, _) = Make();
        g.Columns.First(c => c.Field == "Sehir").Visible = false;
        p.Show();
        Assert.Equal("Yılmaz", p.Content!.Title);
        Assert.Equal("Bursa", Text(p, "Sehir"));
        Assert.Equal("—", Text(p, "Not"));
        Assert.DoesNotContain(p.Content.Lines, l => l.Label == "Ad");
    }

    [Fact]
    public void Hazir_kart_cok_kolonda_kalan_sayisini_yazar()
    {
        OndaStrings.Current = OndaStrings.Turkish();
        var t = new System.Data.DataTable();
        for (int i = 0; i < 20; i++) t.Columns.Add("K" + i);
        t.Rows.Add(Enumerable.Range(0, 20).Select(i => (object)("d" + i)).ToArray());
        using var g = new OndaGrid { Size = new Size(600, 300), DataSource = t, SelectedIndex = 0 };
        using var p = new OndaPeek(g) { Headless = true };
        p.Show();
        Assert.Equal("d0", p.Content!.Title);
        Assert.Equal(OndaPeek.MaxAutoLines, p.Content.Lines.Count);
        Assert.Equal("+7 alan daha", p.Content.More);
    }

    [Fact]
    public void Ozel_kart_alanlari_ve_bicimleri_kurar()
    {
        var (g, p, _) = Make();
        var old = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        try
        {
            p.Card<Musteri>(m => m.Ad).Subtitle(m => m.Sehir).Badge(m => m.Bakiye > 15 ? "Yüksek" : null, OndaFormatTone.Danger)
                .Line("Bakiye", m => m.Bakiye * 1000).Line("Kısa", m => m.Bakiye, "N0").Line("Onay", m => m.Onay).Line("Not", m => m.Not)
                .Line("Tarih", _ => new DateTime(2026, 12, 27)).Line("Saat", _ => new DateTime(2026, 12, 27, 9, 5, 0));
            p.Show();
            Assert.Equal(("Yılmaz", "Bursa", ""), (p.Content!.Title, p.Content.Subtitle, p.Content.Badge));
            Assert.Equal(new[] { "10.000,00", "10", "Hayır", "—", "27.12.2026", "27.12.2026 09:05" }, p.Content.Lines.Select(l => l.Text));
            g.SelectedIndex = 1;
            Assert.Equal("Yüksek", p.Content!.Badge);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void Tur_uymazsa_hazir_karta_doner()
    {
        var (_, p, _) = Make();
        p.Card<string>(s => s);
        p.Show();
        Assert.Equal("Yılmaz", p.Content!.Title);
    }

    [Fact]
    public void Deger_degisince_kart_yenilenir()
    {
        OndaStrings.Current = OndaStrings.Turkish();
        var list = new System.ComponentModel.BindingList<Musteri>(Rows());
        using var g = new OndaGrid { Size = new Size(600, 300), DataSource = list, SelectedIndex = 0 };
        using var p = new OndaPeek(g) { Headless = true };
        p.Show();
        list[0].Sehir = "Sivas"; list.ResetItem(0);
        g.FlushLive();
        Assert.Equal("Sivas", Text(p, "Sehir"));
    }

    [Fact]
    public void Gecmisteyken_hazir_kart_o_ani_ozel_kart_notu_gosterir()
    {
        var (g, p, rows) = Make();
        var log = new OndaChangeLog<Musteri>(m => m.Ad);
        log.Load(new[] { new OndaChange(new DateTime(2026, 12, 20), "Yılmaz", "Sehir", "İzmir", "Bursa") });
        using var bar = new OndaRewind { Grid = g, Log = log };
        bar.GoTo(new DateTime(2026, 12, 19));
        g.SelectedIndex = 0; p.Show();
        Assert.Equal("İzmir", Text(p, "Sehir"));
        Assert.Equal("", p.Content!.Note);
        p.Card<Musteri>(m => m.Ad).Line("Sehir", m => m.Sehir);
        Assert.Equal("Bursa", Text(p, "Sehir"));
        Assert.Equal(OndaStrings.Current.PeekTodayNote, p.Content!.Note);
    }

    // ---- Sonradan gelen değerler ----

    [Fact]
    public void Gec_gelen_sonuc_baska_kaydin_kartina_yazilmaz()
    {
        var (g, p, rows) = Make();
        var jobs = new Dictionary<string, TaskCompletionSource<string>>();
        var tokens = new Dictionary<string, CancellationToken>();
        p.Card<Musteri>(m => m.Ad).LineAsync("Son", (m, ct) => { tokens[m.Ad] = ct; return (jobs[m.Ad] = new TaskCompletionSource<string>()).Task; });
        p.Show();
        Assert.True(p.Content!.Lines[0].Loading);
        g.SelectedIndex = 1;
        Assert.True(tokens["Yılmaz"].IsCancellationRequested);
        Assert.False(jobs.ContainsKey("Demir")); // hızlı gezinirken istek gönderilmez
        p.Settle();
        jobs["Yılmaz"].SetResult("eski");
        jobs["Demir"].SetResult("yeni");
        Pump(() => !p.Content!.Lines[0].Loading);
        Assert.Equal("yeni", p.Content!.Lines[0].Text);
        Assert.Contains("Son: yeni", p.LastAnnounced);
    }

    [Fact]
    public void Gelen_deger_geri_donunce_yeniden_istenmez_kapaninca_unutulur()
    {
        var (g, p, _) = Make();
        int calls = 0;
        p.Card<Musteri>(m => m.Ad).LineAsync("Son", (m, _) => { calls++; return Task.FromResult(m.Bakiye); }, "N0");
        p.Show();
        Pump(() => !p.Content!.Lines[0].Loading);
        Assert.Equal("10", p.Content!.Lines[0].Text);
        g.SelectedIndex = 1; g.SelectedIndex = 0;
        Assert.False(p.Content!.Lines[0].Loading);
        p.Settle();
        Assert.Equal(1, calls);
        p.Close(); p.Show();
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Hata_satirda_yazilir_oteki_satirlar_gelir()
    {
        var (_, p, _) = Make();
        p.Card<Musteri>(m => m.Ad)
            .LineAsync<string>("A", (_, _) => throw new InvalidOperationException())
            .LineAsync<string>("B", async (_, _) => { await Task.Yield(); throw new TimeoutException(); })
            .LineAsync("C", (_, _) => Task.FromResult("tamam"));
        p.Show();
        Pump(() => p.Content!.Lines.All(l => !l.Loading));
        Assert.Equal(new[] { "Alınamadı", "Alınamadı", "tamam" }, p.Content!.Lines.Select(l => l.Text));
        Assert.Equal(new[] { true, true, false }, p.Content.Lines.Select(l => l.Failed));
    }

    [Fact]
    public void Kapaninca_istek_iptal_edilir()
    {
        var (_, p, _) = Make();
        CancellationToken seen = default;
        p.Card<Musteri>(m => m.Ad).LineAsync("Son", async (_, ct) => { seen = ct; await Task.Delay(5000, ct); return ""; });
        p.Show();
        Assert.False(seen.IsCancellationRequested);
        p.Close();
        Assert.True(seen.IsCancellationRequested);
        Assert.Null(p.Content);
    }

    [Fact]
    public void Form_kapaninca_kart_kapanir_gec_gelen_deger_hata_vermez()
    {
        Exception? error = null;
        var th = new Thread(() =>
        {
            try
            {
                var (g, p, _) = Make();
                p.Headless = false;
                var late = new TaskCompletionSource<string>();
                p.Card<Musteri>(m => m.Ad).LineAsync("Son", (_, _) => late.Task); // iptali dinlemeyen iş
                var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(40, 40), ClientSize = new Size(600, 300) };
                f.Controls.Add(g);
                f.Show();
                p.Show();
                Assert.True(p.IsOpen);
                f.Controls.Remove(g); // tablo formdan önce çıkarılırsa kart sahipsiz kalmaz
                Assert.False(p.IsOpen);
                f.Controls.Add(g);
                p.Show();
                f.Close(); // sahibi kapanınca kart penceresi de atılır
                Assert.False(p.IsOpen);
                late.SetResult("geç");
                Application.DoEvents();

                using var f2 = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(40, 40), ClientSize = new Size(600, 300) };
                var (g2, _, rows) = Make();
                p.Grid = g2; // aynı kart başka formda yeniden açılabilir
                f2.Controls.Add(g2);
                f2.Show();
                p.Show();
                Assert.True(p.IsOpen);
                p.Dispose();
            }
            catch (Exception ex) { error = ex; }
        });
        th.SetApartmentState(ApartmentState.STA);
        th.Start();
        Assert.True(th.Join(15000));
        Assert.Null(error);
    }

    // ---- Yer ve çizim ----

    static readonly Rectangle Screen0 = new(0, 0, 1920, 1040);

    [Fact]
    public void Genis_tabloda_son_kolonlarin_ustunde_dar_tabloda_yaninda()
    {
        var card = new Size(340, 300);
        var wide = OndaPeek.Place(card, new Rectangle(100, 200, 900, 600), 500, Screen0, 14, false);
        Assert.Equal(new Rectangle(1000 - 340 - 14, 350, 340, 300), wide.Card);
        Assert.Equal((OndaPeek.ArrowSide.Left, 150), (wide.Side, wide.Arrow));

        var right = OndaPeek.Place(card, new Rectangle(100, 200, 400, 600), 500, Screen0, 14, false);
        Assert.Equal(514, right.Card.X);
        var left = OndaPeek.Place(card, new Rectangle(1500, 200, 400, 600), 500, Screen0, 14, false);
        Assert.Equal((1500 - 14 - 340, OndaPeek.ArrowSide.Right), (left.Card.X, left.Side));
    }

    [Fact]
    public void Kenardaki_satirda_kart_alanda_kalir_ok_satiri_gosterir()
    {
        var data = new Rectangle(100, 200, 900, 600);
        var top = OndaPeek.Place(new Size(340, 300), data, 215, Screen0, 14, false);
        Assert.Equal((200, 15), (top.Card.Y, top.Arrow));
        var bottom = OndaPeek.Place(new Size(340, 300), data, 790, Screen0, 14, false);
        Assert.Equal((500, 290), (bottom.Card.Y, bottom.Arrow));
        var tall = OndaPeek.Place(new Size(340, 900), data, 790, Screen0, 14, false); // tablodan uzun kart ekranda kalır
        Assert.Equal(140, tall.Card.Y);
    }

    [Fact]
    public void Sagdan_solada_yer_yansir()
    {
        var p = OndaPeek.Place(new Size(340, 300), new Rectangle(100, 200, 900, 600), 500, Screen0, 14, true);
        Assert.Equal(new Rectangle(114, 350, 340, 300), p.Card);
        Assert.Equal((OndaPeek.ArrowSide.Right, 150), (p.Side, p.Arrow));
    }

    [Theory]
    [InlineData(96)]
    [InlineData(144)]
    [InlineData(192)]
    public void Uzun_yazi_kart_disina_tasmaz(int dpi)
    {
        var c = new PeekContent { Title = string.Join(" ", Enumerable.Repeat("Uzun ünvan", 20)), Badge = string.Join(" ", Enumerable.Repeat("durum", 20)) };
        c.Lines.Add(new PeekLine { Label = string.Join(" ", Enumerable.Repeat("etiket", 20)), Text = string.Join(" ", Enumerable.Repeat("değer", 90)) });
        c.Lines.Add(new PeekLine { Label = "Bekleyen", Loading = true });
        int w = 340 * dpi / 96;
        var L = OndaPeek.Measure(c, w, dpi, "ipucu");
        var inside = new Rectangle(Point.Empty, L.Size);
        foreach (var r in new[] { L.Title, L.Badge, L.Hint }.Concat(L.Lines.Select(x => x.Label)).Concat(L.Lines.Select(x => x.Value))) Assert.True(inside.Contains(r), r.ToString());
        Assert.False(L.Title.IntersectsWith(L.Badge));
        Assert.False(L.Lines[0].Label.IntersectsWith(L.Lines[0].Value));
        Assert.True(L.Lines[0].Value.Bottom <= L.Lines[1].Value.Top);
        using var bmp = OndaPeek.Render(c, w, dpi, true, OndaPeek.ArrowSide.Right, 5, "ipucu");
        Assert.True(bmp.Width > w);
    }
}
