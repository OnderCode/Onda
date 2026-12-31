using System.Runtime.InteropServices;
using Xunit;

namespace Onda.Tests;

/// <summary>Bağlantı metni: yazma, sohbetin içinden bulma, bozuk ve kötü niyetli metinler.</summary>
public class LinkTextTests
{
    static LinkText? Find(string? s) => LinkText.Find(s, "stok");

    [Theory]
    [InlineData("1042", "Vade", "stok://Siparis/1042?field=Vade")]
    [InlineData("S 12/7", "Ödeme şekli", "stok://Siparis/S%2012%2F7?field=Ödeme%20şekli")]
    [InlineData("ığüşöçİ", "a&b=c?#%", "stok://Siparis/ığüşöçİ?field=a%26b%3Dc%3F%23%25")]
    [InlineData("😀", "*x*", "stok://Siparis/%F0%9F%98%80?field=%2Ax%2A")]
    public void Yazilan_bagla_aynen_okunur(string key, string field, string text)
    {
        var link = new LinkText("Siparis", key, field, "txt_Vade", "Vade", "Merkez / 2026");
        string s = link.ToString("stok");
        Assert.StartsWith(text, s);
        Assert.DoesNotContain(" ", s);
        var back = Find("Şuna bakar mısın " + s + ". Teşekkürler")!;
        Assert.Equal(("Siparis", key, field, "txt_Vade", "Vade", "Merkez / 2026"), (back.Type, back.Key, back.Field, back.Name, back.Column, back.Scope));
    }

    [Theory]
    [InlineData("stok://Siparis/7")]
    [InlineData("STOK://Siparis/7")]
    [InlineData("(stok://Siparis/7)")]
    [InlineData("*stok://Siparis/7*")]
    [InlineData("Sipariş 7 · Vade\r\nstok://Siparis/7\r\n")]
    [InlineData("<a href=\"stok://Siparis/7\">aç</a>")]
    [InlineData("stok:// stok://Siparis/ stok://Siparis/7")]
    [InlineData("stok://Siparis/7?bilinmeyen=1&field=&=x&&")]
    public void Sohbetin_icinden_bulunur(string text)
    {
        var l = Find(text)!;
        Assert.Equal(("Siparis", "7", null), (l.Type, l.Key, l.Field));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("stok")]
    [InlineData("stok://")]
    [InlineData("stok://Siparis")]
    [InlineData("stok:///7")]
    [InlineData("stok://Siparis/7/sil")]
    [InlineData("baskastok://Siparis/7")]
    [InlineData("https://ornek.com/stok/7")]
    [InlineData("stok://Siparis/a%0Ab")]
    [InlineData("stok://Siparis/a%00")]
    public void Gecersiz_metin_baglanti_sayilmaz(string? text) => Assert.Null(Find(text));

    [Fact]
    public void Asiri_uzun_metin_ve_parca_yok_sayilir()
    {
        Assert.Null(Find("stok://Siparis/" + new string('9', 201)));
        Assert.Null(Find("stok://Siparis/7?field=" + new string('a', 3000)));
        Assert.Equal("a", Find("stok://Siparis/7?field=a")!.Field);
        Assert.Null(Find("stok://Siparis/7?field=" + new string('a', 201))!.Field);
        Assert.Null(Find(new string('x', LinkText.MaxScan) + " stok://Siparis/7"));
    }

    [Fact]
    public void Ekranda_gosterilen_yazidan_gizli_isaretler_atilir()
    {
        Assert.Equal("Vadesil", LinkText.Display("Vade\u202E\u200B\r\nsil"));
        Assert.Equal(60, LinkText.Display(new string('a', 500)).Length);
        Assert.Equal("", LinkText.Display(null));
    }

    [Theory]
    [InlineData("stoktakip", true)]
    [InlineData("a1+b-c.d", true)]
    [InlineData("Stok", false)]
    [InlineData("1stok", false)]
    [InlineData("stok takip", false)]
    [InlineData("şube", false)]
    [InlineData("s", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Sema_adi(string? s, bool ok) => Assert.Equal(ok, LinkText.ValidScheme(s));

    [Fact]
    public void Anahtar_turleri_kulturden_bagimsiz_gidip_gelir()
    {
        var id = Guid.NewGuid();
        foreach (var key in new object[] { "K 1", 1042, -5, 9_000_000_000L, (short)7, 12.5m, id, uint.MaxValue })
        {
            Assert.True(LinkText.TryKey(LinkText.KeyText(key)!, key.GetType(), out var back));
            Assert.Equal(key, back);
        }
        Assert.True(LinkText.TryKey("5", typeof(int?), out var n));
        Assert.Equal(5, n);
        foreach (var none in new object?[] { null, "", "  ", 0, 0L, Guid.Empty, DateTime.Today, new object(), "a\nb" }) Assert.Null(LinkText.KeyText(none));
        foreach (var (text, type) in new[] { ("12x", typeof(int)), ("99999999999", typeof(int)), ("1.5", typeof(int)), ("x", typeof(Guid)), ("1", typeof(DateTime)), ("-1", typeof(uint)) })
            Assert.False(LinkText.TryKey(text, type, out _));
    }
}

/// <summary>OndaLink: kopyalama, şerit, kayda ve alana gitme. Pencereler gerçektir; pano taklittir, kullanıcınınkine dokunulmaz.</summary>
[Collection("Motion")]
public class LinkTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    public sealed class Siparis
    {
        public int No { get; set; }
        public string Musteri { get; set; } = "";
        public string Vade { get; set; } = "";
    }

    sealed class Pano
    {
        public string? Text = "";
        public uint Seq = 1;
        public int Reads;
        public void Put(string? s) { Text = s; Seq++; }
    }

    static readonly Point Far = new(-3000, -3000);

    static void RunSta(Action<Pano> body)
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                OndaStrings.Current = OndaStrings.Turkish();
                TrailEngine.Reset().Headless = true;
                var pano = new Pano();
                var e = LinkEngine.Reset();
                e.Read = () => { pano.Reads++; return pano.Text; };
                e.Write = s => { pano.Put(s); return true; };
                e.Sequence = () => pano.Seq;
                e.Active = () => Application.OpenForms.Cast<Form>().LastOrDefault(f => f is not ToastForm);
                OndaLink.Enable("stok");
                OndaLink.Register("Sipariş", (Siparis s) => s.No);
                body(pano);
            }
            catch (Exception e) { ex = e; }
            finally { LinkEngine.Reset(); OndaToast.DismissAll(); TrailEngine.Reset(); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static T Window<T>(T f, params Control[] controls) where T : Form
    {
        f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = Far; f.Size = new Size(700, 500);
        int y = 10;
        foreach (var c in controls) { c.Location = new Point(10, y); f.Controls.Add(c); y += c.Height + 10; }
        f.Show();
        return f;
    }

    static void Pump(Func<bool> until) => Assert.True(UiPump.PumpUntil(until, 5000), "beklenen durum süresinde oluşmadı");
    static LinkBar? Bar => LinkEngine.Current.Bar;
    static List<Siparis> Rows() => new() { new() { No = 1041, Musteri = "Deneme A", Vade = "30" }, new() { No = 1042, Musteri = "Deneme B", Vade = "45" } };

    static OndaGrid Grid(object rows)
    {
        var g = new OndaGrid { Size = new Size(600, 300) };
        g.Columns.Add(new OndaGridColumn("No", "No", 100));
        g.Columns.Add(new OndaGridColumn("Musteri", "Müşteri", 200));
        g.Columns.Add(new OndaGridColumn("Vade", "Vade", 120));
        g.DataSource = rows;
        return g;
    }

    /// <summary>Kapalı sekmesinde Vade alanı olan sipariş kartı.</summary>
    sealed class Kart : Form
    {
        public readonly OndaTextBox Musteri = new() { Label = "Müşteri" }, Vade = new() { Label = "Vade:", Name = "txtVade" }, Gizli = new() { Label = "Maliyet", Visible = false };
        public readonly OndaTabs Tabs = new() { Size = new Size(600, 300) };
        public Kart(int no, bool tanit = true)
        {
            var genel = new OndaTabPage("Genel"); var finans = new OndaTabPage("Finans");
            genel.Controls.Add(Musteri); finans.Controls.Add(Vade); Gizli.Top = 80; finans.Controls.Add(Gizli);
            Tabs.TabPages.Add(genel); Tabs.TabPages.Add(finans);
            Controls.Add(Tabs);
            Text = "Sipariş " + no;
            if (tanit) OndaLink.SetRecord(this, new Siparis { No = no });
        }
    }

    // ---------------- Kopyalama ----------------

    [Fact]
    public void Alandan_kopyalanan_metin_deger_ve_kayit_adi_tasimaz() => RunSta(pano =>
    {
        OndaLink.Register("Sipariş", (Siparis s) => s.No, title: s => "Gizli Müşteri");
        using var f = Window(new Kart(1042));
        f.Tabs.SelectedIndex = 1;
        f.Vade.Text = "çok gizli değer";
        f.Vade.FocusInput();
        Assert.True(OndaLink.Copy());
        Assert.Equal("Sipariş 1042 · Vade" + Environment.NewLine + "stok://Siparis/1042?field=Vade&name=txtVade", pano.Text);
    });

    [Fact]
    public void Tablo_hucresinden_satirin_kaydi_ve_kolonu_kopyalanir() => RunSta(pano =>
    {
        var g = Grid(Rows());
        using var f = Window(new Form(), g);
        g.GoToCell(o => ((Siparis)o).No == 1042, "Vade");
        Assert.True(OndaLink.Copy());
        Assert.Equal("Sipariş 1042 · Vade" + Environment.NewLine + "stok://Siparis/1042?field=Vade&column=Vade", pano.Text);
    });

    [Fact]
    public void Kayit_yoksa_ya_da_kaydedilmemisse_pano_degismez() => RunSta(pano =>
    {
        var box = new OndaTextBox { Label = "Not" };
        using var f = Window(new Form(), box);
        box.FocusInput();
        Assert.False(OndaLink.Copy());
        OndaLink.SetRecord(f, new Siparis()); // No = 0: daha kaydedilmemiş
        Assert.False(OndaLink.Copy());
        Assert.Null(OndaLink.Create(new Siparis()));
        Assert.Null(OndaLink.Create("tanıtılmamış"));
        Assert.Equal("", pano.Text);
    });

    [Fact]
    public void Parola_alaninin_adi_baglantiya_yazilmaz() => RunSta(pano =>
    {
        var box = new OndaTextBox { Label = "Parola", Kind = OndaInputKind.Password };
        using var f = Window(new Form(), box);
        OndaLink.SetRecord(f, new Siparis { No = 5 });
        box.FocusInput();
        Assert.True(OndaLink.Copy());
        Assert.EndsWith("stok://Siparis/5", pano.Text);
    });

    [Fact]
    public void Kisayol_kopyalar_ve_acar() => RunSta(pano =>
    {
        LinkEngine.Current.Modifiers = () => Keys.Control | Keys.Shift;
        using var f = Window(new Kart(7));
        f.Musteri.FocusInput();
        PostMessage(f.Musteri.Handle, 0x100, (IntPtr)(int)Keys.L, IntPtr.Zero);
        Pump(() => pano.Text!.Contains("stok://Siparis/7"));
        pano.Put("stok://Siparis/7?field=Vade");
        PostMessage(f.Musteri.Handle, 0x100, (IntPtr)(int)Keys.O, IntPtr.Zero);
        Pump(() => f.Vade.ContainsFocus);
    });

    // ---------------- Açma ----------------

    [Fact]
    public void Acik_penceredeki_kapali_sekmeye_gider() => RunSta(_ =>
    {
        int opened = 0;
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: _ => opened++);
        using var other = Window(new Kart(1041));
        using var f = Window(new Kart(1042));
        Assert.True(OndaLink.Open("bak: stok://Siparis/1042?field=vade"));
        Assert.True(f.Vade.ContainsFocus);
        Assert.Equal(0, opened);
        Assert.Equal(0, other.Tabs.SelectedIndex);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Kapali_kayit_open_ile_acilir_ve_alan_bulunur(bool tanit) => RunSta(_ =>
    {
        Kart? k = null;
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: no => k = Window(new Kart(no, tanit)));
        using var f = Window(new Form(), new OndaTextBox { Label = "Vade" }); // ilgisiz pencerede aynı adlı alan
        Assert.True(OndaLink.Open("stok://Siparis/1042?field=Vade"));
        Pump(() => k?.Vade.ContainsFocus == true);
        Assert.Equal("Sipariş 1042", k!.Text);
        k.Dispose();
    });

    [Fact]
    public void ShowDialog_ile_acilan_kartta_alana_gidilir() => RunSta(_ =>
    {
        bool reached = false;
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: no =>
        {
            using var k = new Kart(no) { StartPosition = FormStartPosition.Manual, Location = Far, ShowInTaskbar = false };
            using var t = new System.Windows.Forms.Timer { Interval = 20 };
            int n = 0;
            t.Tick += (_, _) => { if ((reached = k.Vade.ContainsFocus) || ++n > 200) k.Close(); };
            t.Start();
            k.ShowDialog();
        });
        using var f = Window(new Form());
        OndaLink.Open("stok://Siparis/3?field=Vade");
        Assert.True(reached);
    });

    [Fact]
    public void Koddaki_ad_farkli_dilde_de_bulur() => RunSta(_ =>
    {
        using var f = Window(new Kart(9));
        OndaLink.Open("stok://Siparis/9?field=Due%20date&name=txtVade");
        Assert.True(f.Vade.ContainsFocus);
    });

    [Fact]
    public void Programin_gizledigi_alan_acilmaz() => RunSta(_ =>
    {
        int asked = 0;
        OndaLink.RevealRequested += (_, _) => asked++;
        using var f = Window(new Kart(9));
        OndaLink.Open("stok://Siparis/9?field=Maliyet");
        Assert.False(f.Gizli.Visible);
        Assert.Equal(0, asked);
        Assert.Equal(0, f.Tabs.SelectedIndex);
        Assert.Equal(1, OndaToast.LiveCount);
    });

    [Fact]
    public void Alan_yoksa_kayit_yine_acilir_ve_soylenir() => RunSta(_ =>
    {
        using var f = Window(new Kart(9));
        using var other = Window(new Form());
        OndaLink.Open("stok://Siparis/9?field=Olmayan");
        Assert.Equal(1, OndaToast.LiveCount);
        OndaLink.Open("stok://Siparis/9"); // yalnız kayıt: söylenecek bir şey yok
        Assert.Equal(1, OndaToast.LiveCount);
    });

    [Fact]
    public void Ekrani_olmayan_kayit_acik_listede_gosterilir() => RunSta(_ =>
    {
        var g = Grid(Rows());
        using var f = Window(new Form(), Grid(new List<Siparis>()), g);
        OndaLink.Open("stok://Siparis/1042?field=Vade&column=Vade");
        Assert.Equal(1042, ((Siparis)g.SelectedItem!).No);
        Assert.Equal("Vade", g.CurrentCell()!.Value.Column.Field);
        Assert.Equal(0, OndaToast.LiveCount);
        OndaLink.Open("stok://Siparis/5000");
        Assert.Equal(1, OndaToast.LiveCount);
    });

    [Fact]
    public void Kayit_bulunamazsa_soylenir() => RunSta(_ =>
    {
        int old = TrailEngine.ReopenWaitMs;
        TrailEngine.ReopenWaitMs = 100;
        try
        {
            OndaLink.Register("Sipariş", (Siparis s) => s.No, open: _ => { });
            using var f = Window(new Form());
            OndaLink.Open("stok://Siparis/5000?field=Vade");
            Pump(() => OndaToast.LiveCount == 1);
        }
        finally { TrailEngine.ReopenWaitMs = old; }
    });

    [Fact]
    public void Baska_firmanin_baglantisi_acilmaz() => RunSta(pano =>
    {
        int opened = 0;
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: _ => opened++);
        using var f = Window(new Form());
        OndaLink.Scope = "Merkez 2026";
        string mine = OndaLink.Create(new Siparis { No = 1 })!;
        Assert.Equal("stok://Siparis/1?scope=Merkez%202026", mine);
        Assert.False(OndaLink.Open("stok://Siparis/1"));
        Assert.False(OndaLink.Open("stok://Siparis/1?scope=Ankara"));
        Assert.True(OndaLink.Open(mine));
        OndaLink.Scope = null;
        Assert.False(OndaLink.Open(mine));
        Assert.Equal(1, opened);
    });

    [Fact]
    public void Yetki_olayla_denetlenir() => RunSta(_ =>
    {
        int opened = 0;
        OndaLinkOpeningEventArgs? seen = null;
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: _ => opened++);
        OndaLink.Opening += (_, e) => { seen = e; e.Cancel = true; };
        using var f = Window(new Form());
        Assert.False(OndaLink.Open("stok://Siparis/12?field=Vade%0A%E2%80%AE"));
        Assert.Equal((typeof(Siparis), "Sipariş", (object)12, "Vade"), (seen!.RecordType, seen.TypeName, seen.Key, seen.Field));
        Assert.Equal(0, opened);
    });

    [Theory]
    [InlineData("merhaba")]
    [InlineData("stok://Urun/1")]
    [InlineData("stok://Siparis/abc")]
    [InlineData("baska://Siparis/1")]
    public void Taninmayan_metin_acilmaz(string text) => RunSta(_ =>
    {
        using var f = Window(new Form());
        Assert.False(OndaLink.Open(text));
        Assert.False(OndaLink.Offer(text));
        Assert.Null(Bar);
    });

    [Fact]
    public void Ayni_adli_iki_tur_karismaz() => RunSta(_ =>
    {
        OndaLink.Register("Başka", (Ic.Siparis s) => s.No);
        string a = OndaLink.Create(new Siparis { No = 1 })!, b = OndaLink.Create(new Ic.Siparis { No = 1 })!;
        Assert.NotEqual(a, b);
        string? opened = null;
        OndaLink.Opening += (_, e) => { opened = e.TypeName; e.Cancel = true; };
        using var f = Window(new Form());
        OndaLink.Open(a); Assert.Equal("Sipariş", opened);
        OndaLink.Open(b); Assert.Equal("Başka", opened);
        Assert.False(OndaLink.Open("stok://Siparis/1")); // hangisi olduğu belirsiz
    });

    static class Ic { public sealed class Siparis { public int No { get; set; } } }

    [Fact]
    public void Trail_ile_tanitilan_kaydin_acani_korunur() => RunSta(_ =>
    {
        int opened = 0;
        OndaTrail.Register("Sipariş", (Siparis s) => s.No, open: _ => opened++);
        OndaLink.Register("Sipariş", (Siparis s) => s.No);
        using var f = Window(new Form());
        OndaLink.Open("stok://Siparis/1");
        Assert.Equal(1, opened);
    });

    // ---------------- Şerit ve pano ----------------

    [Fact]
    public void One_gelince_panodaki_baglanti_bir_kez_onerilir() => RunSta(pano =>
    {
        var e = LinkEngine.Current;
        using var f = Window(new Kart(1042));
        pano.Put("Sipariş 1042 · Vade\r\nstok://Siparis/1042?field=Vade");
        e.Activated(); e.Check();
        Assert.Equal("Sipariş 1042 · Vade", Bar!.Title);
        Assert.Contains("Ctrl+Shift+O", Bar.Hint);
        Assert.False(f.Vade.ContainsFocus); // yalnız önerir
        Bar.RequestOpen();
        Pump(() => f.Vade.ContainsFocus);
        Assert.Null(Bar);
        int reads = pano.Reads;
        e.Activated(); e.Check(); // aynı içerik yeniden okunmaz
        Assert.Equal(reads, pano.Reads);
        Assert.Null(Bar);
    });

    [Fact]
    public void Kendi_kopyaladigimiz_ve_ilgisiz_metin_onerilmez() => RunSta(pano =>
    {
        var e = LinkEngine.Current;
        using var f = Window(new Kart(1042));
        f.Musteri.FocusInput();
        OndaLink.Copy();
        int reads = pano.Reads;
        e.Activated(); e.Check();
        Assert.Equal(reads, pano.Reads);
        Assert.Null(Bar);
        foreach (var s in new[] { "alışveriş listesi", "https://ornek.com", "stok://Urun/3", "" })
        {
            pano.Put(s);
            e.Activated(); e.Check();
            Assert.Null(Bar);
        }
    });

    [Fact]
    public void Izleme_kapaliyken_pano_okunmaz() => RunSta(pano =>
    {
        var e = LinkEngine.Current;
        OndaLink.WatchClipboard = false;
        using var f = Window(new Kart(1042));
        pano.Put("stok://Siparis/1042");
        e.Activated(); e.Check();
        Assert.Equal(0, pano.Reads);
        Assert.True(OndaLink.OpenClipboard()); // elle istenince açar
    });

    [Fact]
    public void Pano_mesgulse_yeniden_denenir() => RunSta(pano =>
    {
        var e = LinkEngine.Current;
        using var f = Window(new Kart(1042));
        pano.Put(null);
        e.Activated(); e.Check();
        Assert.Null(Bar);
        pano.Text = "stok://Siparis/1042";
        e.Check();
        Assert.NotNull(Bar);
    });

    [Fact]
    public void Onde_pencere_varken_beklenir_kapaninca_onerilir() => RunSta(pano =>
    {
        var e = LinkEngine.Current;
        using var f = Window(new Kart(1042));
        using var d = new Form { StartPosition = FormStartPosition.Manual, Location = Far, ShowInTaskbar = false };
        d.Shown += (_, _) =>
        {
            pano.Put("stok://Siparis/1042");
            e.Activated();
            for (int i = 0; i < 100; i++) e.Check();
            d.Close();
        };
        d.ShowDialog();
        Assert.Equal(0, pano.Reads);
        Assert.Null(Bar);
        e.Check();
        Assert.NotNull(Bar);
    });

    [Fact]
    public void Baska_firmanin_baglantisinda_serit_uyarir() => RunSta(_ =>
    {
        using var f = Window(new Form());
        OndaLink.Scope = "Merkez";
        Assert.True(OndaLink.Offer("stok://Siparis/1?scope=Ankara"));
        Assert.Equal("Bağlantı “Ankara” için, açık olan “Merkez”.", Bar!.Hint);
    });

    [Fact]
    public void Serit_odagi_almaz_suresi_dolunca_ve_pencere_kapaninca_gider() => RunSta(_ =>
    {
        var f = Window(new Kart(1042));
        f.Musteri.FocusInput();
        OndaLink.Offer("stok://Siparis/1042");
        Assert.True(f.Musteri.ContainsFocus);
        Assert.True(f.ClientRectangle.IntersectsWith(Bar!.Bounds));
        var bar = Bar;
        for (int i = 0; i < 2000 && Bar != null; i++) bar.Tick(60);
        Assert.Null(Bar);
        OndaLink.Offer("stok://Siparis/1042");
        f.Close();
        Assert.Null(Bar);
    });

    [Fact]
    public void Program_arkadayken_onerilen_kullanici_donene_kadar_bekler() => RunSta(_ =>
    {
        using var f = Window(new Kart(1042));
        var active = LinkEngine.Current.Active;
        LinkEngine.Current.Active = () => null;
        Assert.True(OndaLink.Offer("stok://Siparis/1042"));
        var bar = Bar!;
        for (int i = 0; i < 2000; i++) bar.Tick(60);
        Assert.Same(bar, Bar);
        LinkEngine.Current.Active = active;
        for (int i = 0; i < 2000 && Bar != null; i++) bar.Tick(60);
        Assert.Null(Bar);
    });

    [Fact]
    public void Kapatinca_kisayol_ve_serit_gider_gecersiz_ad_reddedilir() => RunSta(_ =>
    {
        using var f = Window(new Kart(1042));
        OndaLink.Offer("stok://Siparis/1042");
        OndaLink.Disable();
        Assert.Null(Bar);
        Assert.False(OndaLink.IsEnabled);
        Assert.Throws<ArgumentException>(() => OndaLink.Enable("Stok Takip"));
        LinkEngine.Reset();
        Assert.Throws<InvalidOperationException>(() => OndaLink.Open("x"));
    });
}
