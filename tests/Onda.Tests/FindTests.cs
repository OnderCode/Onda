using System.Runtime.InteropServices;
using Xunit;

namespace Onda.Tests;

/// <summary>Pencerede aramanın arayüzsüz kısmı.</summary>
public class FindOrderTests
{
    static bool Match(string query, params string?[] texts) => FindOrder.Matches(OndaText.Words(query), texts);

    [Theory]
    [InlineData("isik", "IŞIK", true)]
    [InlineData("IŞIK", "ışık", true)]
    [InlineData("İZMİR", "izmir", true)]
    [InlineData("vade 45", "Vade", true, "45")]
    [InlineData("45 vade", "Vade", true, "45")]
    [InlineData("vade 60", "Vade", false, "45")]
    [InlineData("", "Vade", false)]
    [InlineData("   ", "Vade", false)]
    [InlineData("x", null, false)]
    public void Eslesme(string query, string? label, bool found, string? value = null) => Assert.Equal(found, Match(query, label, value));

    [Fact]
    public void Kopyasiz_arama_katlanmis_aramayla_ayni_sonucu_verir()
    {
        string[] texts = { "", "a", "IĞDIR", "Iğdır İli", "çÇşŞğĞüÜöÖıIiİ", "Âlâ", "ÉCOLE", "100.250,75 ₺", "aaab", "Köln ß" };
        string[] words = { "", "a", "i", "igdir", "ili", "cc", "uu", "ala", "ecole", "250", "aab", "₺", "ß", "uzunuzunuzunuzun" };
        foreach (var t in texts)
            foreach (var w in words)
                if (t.Length > 0) Assert.Equal(OndaText.Fold(t).IndexOf(w, StringComparison.Ordinal) >= 0, OndaText.Contains(t, w));
    }

    static string Read(bool rtl, params (string Name, int X, int Y, int W, int H)[] items) =>
        string.Join(" ", FindOrder.Reading(items, i => (i.X, i.Y, i.W, i.H), rtl).Select(i => i.Name));

    [Fact]
    public void Okuma_sirasi()
    {
        (string, int, int, int, int)[] form = { ("d", 200, 80, 100, 60), ("b", 200, 6, 100, 30), ("a", 0, 0, 100, 60), ("c", 0, 80, 100, 60) };
        Assert.Equal("a b c d", Read(false, form));
        Assert.Equal("b a d c", Read(true, form));
        Assert.Equal("", Read(false));
    }
}

/// <summary>OndaFind: ne aranır, ne aranmaz, sonuçlar arasında gezinme, kapanış. Pencereler gerçektir.</summary>
[Collection("Motion")]
public class FindTests
{
    static readonly Point Far = new(-3000, -3000);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    public sealed class Urun
    {
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public int Stok { get; set; }
        public bool Aktif { get; set; } = true;
    }

    static void RunSta(Action body)
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                OndaStrings.Current = OndaStrings.Turkish();
                FindEngine.Reset();
                body();
            }
            catch (Exception e) { ex = e; }
            finally { OndaToast.DismissAll(); FindEngine.Reset(); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static Form Window(params Control[] controls)
    {
        var f = new Form { Text = "Kart", ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = Far, Size = new Size(800, 600) };
        Stack(f, controls);
        f.Show();
        return f;
    }

    static T Stack<T>(T parent, params Control[] controls) where T : Control
    {
        int y = 60;
        foreach (var c in controls) { c.Location = new Point(10, y); parent.Controls.Add(c); y += c.Height + 10; }
        return parent;
    }

    static OndaTextBox Box(string label, string text = "") => new() { Label = label, Text = text, Width = 240 };

    static FindSession Search(Form f, string query)
    {
        OndaFind.Show(f, query);
        var s = FindEngine.Current.Session!;
        s.ScanAll();
        return s;
    }

    /// <summary>Bulunan yerler: "Vade", "Fiyat=120" (hücre) ya da "[Finans]" (sekme başlığı).</summary>
    static string Found(FindSession s) => string.Join(" ", s.Sources.SelectMany(x => x.Hits.Select(h =>
        x.Heading != null ? "[" + x.Name + "]" : h.Column == null ? x.Name : h.Item == null ? "<" + h.Column.Caption + ">" : h.Column.Caption + "=" + ((OndaGrid)x.Control).GetText(h.Column, h.Item))));

    static OndaGrid Grid(params (string Kod, string Ad, int Stok)[] rows)
    {
        var g = new OndaGrid { Size = new Size(600, 300) };
        g.Columns.Add(new OndaGridColumn("Kod", "Kod", 100));
        g.Columns.Add(new OndaGridColumn("Ad", "Ürün adı", 200));
        g.Columns.Add(new OndaGridColumn("Stok", "Stok", 100, OndaColumnKind.Number));
        g.Columns.Add(new OndaGridColumn("Aktif", "Satışta", 80, OndaColumnKind.Check));
        g.DataSource = rows.Select(r => new Urun { Kod = r.Kod, Ad = r.Ad, Stok = r.Stok }).ToList();
        return g;
    }

    static OndaTabs Tabs(params (string Title, Control[] Controls)[] pages)
    {
        var t = new OndaTabs { Size = new Size(700, 400) };
        foreach (var (title, controls) in pages) t.TabPages.Add(Stack(new OndaTabPage(title), controls));
        return t;
    }

    // ---------------- Ne bulunur ----------------

    [Fact]
    public void Ad_deger_ve_yazilar_bulunur() => RunSta(() =>
    {
        using var f = Window(Box("Vade", "45"), new OndaCheckBox { Text = "Vadeli satış" }, new OndaButton { Text = "Vade farkı kes" },
            new OndaLabel { Text = "Vade bilgisi" }, new OndaSegmented { Items = new[] { "Peşin", "Vadeli" }, Width = 200 }, Box("Not", "vadesi geçti"), Box("Şehir", "Ankara"));
        var s = Search(f, "vade");
        Assert.Equal(6, s.Count);
        Assert.Equal("1 / 6", s.Bar.Status);
        Assert.Equal("Vade", Found(Search(f, "vade 45")));
        Assert.Equal("Şehir", Found(Search(f, "ANKARA")));
        Assert.Equal(0, Search(f, "").Count);
        Assert.Equal("", s.Bar.Status);
        Search(f, "bulunmaz");
        Assert.Equal("Sonuç yok", s.Bar.Status);
        Assert.Equal("Sonuç yok", s.Bar.LastAnnounced);
    });

    [Fact]
    public void Gizlenen_alan_bulunmaz_kapali_sekmedeki_bulunur() => RunSta(() =>
    {
        var maas = Box("Maaş", "50000"); maas.Visible = false;
        var gizliPanel = Stack(new OndaPanel { Size = new Size(300, 200), Visible = false }, Box("Maaş avansı"));
        var tabs = Tabs(("Genel", new Control[] { Box("Ad") }), ("Finans", new Control[] { Box("Maaş notu"), maas, gizliPanel }));
        using var f = Window(tabs);
        Assert.Equal("Maaş notu", Found(Search(f, "maaş")));
        Assert.False(tabs.TabPages[1].Visible); // yazmak sekmeyi değiştirmez
        Assert.Equal(1, tabs.TabPages[1].FindCount);
        Assert.Equal(0, tabs.TabPages[0].FindCount);
        // sekme bir kez açılıp kapanınca da aynı
        tabs.SelectedIndex = 1; tabs.SelectedIndex = 0;
        Assert.Equal("Maaş notu", Found(Search(f, "maa")));
    });

    [Fact]
    public void Parola_degeri_aranmaz() => RunSta(() =>
    {
        var p = Box("Parola", "gizli123"); p.Kind = OndaInputKind.Password;
        using var f = Window(p);
        Assert.Equal(0, Search(f, "gizli123").Count);
        var s = Search(f, "parola");
        Assert.Equal(1, s.Count);
        s.Step(1);
        Assert.DoesNotContain("gizli", s.Bar.LastAnnounced);
    });

    [Fact]
    public void Ignore_ve_Include() => RunSta(() =>
    {
        var ara = Box("Ara", "vade");
        var sayfa = Stack(new OndaPanel { Size = new Size(300, 200), Visible = false }, Box("Vade"));
        using var f = Window(ara, sayfa);
        OndaFind.Ignore(ara);
        Assert.Equal(0, Search(f, "vade").Count);
        OndaFind.Include(sayfa);
        var s = Search(f, "vade ");
        Assert.Equal(1, s.Count);
        s.Step(1); // kimse göstermedi
        Assert.False(sayfa.Visible);
        Control? asked = null;
        OndaFind.RevealRequested += (_, e) => { asked = e.Control; sayfa.Visible = true; };
        s.Step(1);
        Assert.Same(sayfa.Controls[0], asked);
        Assert.NotNull(s.CurrentBounds());
    });

    // ---------------- Tablo ----------------

    [Fact]
    public void Tablo_hucre_ve_baslik() => RunSta(() =>
    {
        var g = Grid(("K1", "Koli", 120), ("K2", "Bant kodlu", 45), ("K3", "Etiket", 145));
        using var f = Window(g);
        Assert.Equal("Stok=45 Stok=145", Found(Search(f, "45")));
        Assert.Equal("Stok=45 Stok=145", Found(Search(f, "stok 45")));
        Assert.Equal("<Kod> Ürün adı=Bant kodlu", Found(Search(f, "kod")));
        Assert.Equal(0, Search(f, "evet").Count); // onay kutusu kolonunda yazı yok
        g.Columns[0].FilterText = "K3"; g.ApplyView();
        Assert.Equal("Stok=145", Found(Search(f, "45")));
    });

    [Fact]
    public void Tablo_hucresine_gider_ve_secer() => RunSta(() =>
    {
        var rows = Enumerable.Range(0, 5000).Select(i => ("K" + i, "Ürün " + i, i)).ToArray();
        var g = Grid(rows);
        using var f = Window(g);
        g.SelectedIndex = 0;
        var s = Search(f, "K4999");
        Assert.Equal("1 / 1", s.Bar.Status);
        Assert.Equal(0, g.SelectedIndex); // ararken seçim değişmez
        Assert.True(f.ClientRectangle.Contains(s.CurrentBounds()!.Value));
        OndaFind.Close();
        Assert.Equal(4999, g.SelectedIndex);
        Assert.True(g.Focused);
        Assert.Null(FindEngine.Current.Session);
        Assert.Single(f.Controls);
    });

    [Fact]
    public void Cok_sonuc_sinirda_durur() => RunSta(() =>
    {
        using var f = Window(Grid(Enumerable.Range(0, 6000).Select(i => ("K" + i, "Koli", 1)).ToArray()));
        var s = Search(f, "k");
        Assert.InRange(s.Count, FindSession.MaxHits, FindSession.MaxHits + 3);
        Assert.EndsWith("+", s.Bar.Status);
        s.Step(-1);
        s.ScanAll();
        Assert.True(s.Position >= FindSession.MaxHits);
    });

    [Fact]
    public void Veri_degisince_sonuc_yenilenir_yer_korunur() => RunSta(() =>
    {
        var list = new List<Urun> { new() { Kod = "A1" }, new() { Kod = "A2" }, new() { Kod = "A3" } };
        var g = Grid(); g.DataSource = list;
        using var f = Window(g);
        var s = Search(f, "a");
        s.ScanAll();
        while (s.Current!.Value.Hit.Item != list[2]) s.Step(1);
        g.DataSource = new List<Urun> { list[1], list[2] };
        s.ScanAll();
        Assert.Same(list[2], s.Current!.Value.Hit.Item);
        g.DataSource = new List<Urun>();
        s.ScanAll();
        Assert.DoesNotContain("A", Found(s).Replace("<Ürün adı>", "").Replace("<Satışta>", ""));
        s.Step(1);
    });

    // ---------------- Gezinme ----------------

    [Fact]
    public void Enter_sekmeyi_acar_basa_doner_Esc_alanda_birakir() => RunSta(() =>
    {
        var ad = Box("Ad"); var vade = Box("Vade", "30"); var tarih = Box("Vade tarihi");
        var tabs = Tabs(("Genel", new Control[] { ad }), ("Finans", new Control[] { vade, tarih }));
        using var f = Window(tabs);
        ad.FocusInput();
        var s = Search(f, "vade");
        Assert.Equal("2 sonuç", s.Bar.Status); // görünen sonuç yok
        Assert.Equal(0, s.Position);
        s.Step(1);
        Assert.Equal(1, tabs.SelectedIndex);
        Assert.Equal((1, "1 / 2: Vade, 30"), (s.Position, s.Bar.LastAnnounced));
        Assert.Equal((FindMark.Current, FindMark.Match), (vade.FindMark, tarih.FindMark));
        Assert.True(s.Bar.ContainsFocus);
        s.Step(1); Assert.Equal(2, s.Position);
        s.Step(1); Assert.Equal(1, s.Position);
        s.Step(-1); Assert.Equal(2, s.Position);
        OndaFind.Close();
        Assert.True(tarih.ContainsFocus);
        Assert.Equal((FindMark.None, 0), (tarih.FindMark, tabs.TabPages[1].FindCount));
    });

    [Fact]
    public void Baslik_bulunur_ve_acilir() => RunSta(() =>
    {
        var tabs = Tabs(("Genel", new Control[] { Box("Ad") }), ("Adresler", new Control[] { Box("Şehir") }));
        using var f = Window(tabs);
        var s = Search(f, "adres");
        Assert.Equal("[Adresler]", Found(s));
        Assert.Equal(0, tabs.SelectedIndex);
        s.Step(1);
        Assert.Equal(1, tabs.SelectedIndex);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Kapali_bolumdeki_alan_acilir_ve_gorunur(bool motion) => RunSta(() =>
    {
        bool old = OndaTheme.Animations;
        OndaTheme.Animations = motion;
        try
        {
            var acc = new OndaAccordion { Size = new Size(500, 260) };
            var iban = Box("IBAN");
            acc.Sections.Add(new OndaAccordionSection("Genel", Stack(new OndaPanel { Size = new Size(400, 300) }, Box("Ad")), true));
            acc.Sections.Add(new OndaAccordionSection("Banka", Stack(new OndaPanel { Size = new Size(400, 400) }, Box("Şube"), Box("Hesap"), iban)));
            using var f = Window(acc);
            var s = Search(f, "iban");
            Assert.Equal(1, acc.Sections[1].FindCount);
            s.Step(1);
            Assert.True(iban.Visible);
            Assert.True(acc.RectangleToScreen(acc.ClientRectangle).Contains(iban.RectangleToScreen(iban.ClientRectangle)));
        }
        finally { OndaTheme.Animations = old; }
    });

    [Fact]
    public void Arama_imlecin_bulundugu_yerden_baslar() => RunSta(() =>
    {
        var a = Box("Not 1"); var b = Box("Not 2"); var c = Box("Not 3");
        using var f = Window(a, b, c);
        b.FocusInput();
        var s = Search(f, "not");
        Assert.Equal(2, s.Position);
        s.Step(1);
        Assert.Equal(3, s.Position);
    });

    [Fact]
    public void Sonuc_yoksa_eski_yerine_doner_yazida_sonraki_alana_gider() => RunSta(() =>
    {
        var a = Box("Ad"); var b = Box("Şehir");
        var yazi = new OndaLabel { Text = "Teslimat bilgisi" };
        using var f = Window(a, yazi, b);
        for (int i = 0; i < f.Controls.Count; i++) f.Controls[i].TabIndex = i;
        a.FocusInput();
        Search(f, "olmayan");
        OndaFind.Close();
        Assert.True(a.ContainsFocus);
        Search(f, "teslimat");
        OndaFind.Close();
        Assert.True(b.ContainsFocus);
    });

    [Fact]
    public void Cubuk_bulunan_yeri_ortmez() => RunSta(() =>
    {
        var ust = Box("Sağ üst");
        using var f = Window(ust);
        ust.Location = new Point(f.ClientSize.Width - ust.Width - 8, 4);
        var s = Search(f, "başka");
        int top = s.Bar.Top;
        Search(f, "sağ");
        Assert.True(s.Bar.Top > top + 200);
        Assert.False(s.Bar.Bounds.IntersectsWith(ust.Bounds));
        f.Width = 260;
        Assert.InRange(s.Bar.Width, 1, f.ClientSize.Width);
    });

    [Fact]
    public void Pencere_kapaninca_arama_biter() => RunSta(() =>
    {
        var f = Window(Box("Ad"));
        Search(f, "ad");
        f.Close();
        Assert.Null(FindEngine.Current.Session);
        using var f2 = Window(Box("Ad"));
        using var f3 = Window(Box("Ad"));
        Search(f2, "ad"); Search(f3, "ad");
        Assert.Single(f2.Controls); // aynı anda tek arama
        Assert.Equal(2, f3.Controls.Count);
    });

    [Fact]
    public void Kabukta_yalniz_acik_sayfa_aranir() => RunSta(() =>
    {
        using var shell = new OndaShell { StartPosition = FormStartPosition.Manual, Location = Far, Size = new Size(1000, 700), ShowInTaskbar = false };
        shell.AddPage("a", "Cariler", "", () => Stack(new OndaPanel(), Box("Vade")));
        shell.AddPage("b", "Stok", "", () => Stack(new OndaPanel(), Box("Vade günü"), Box("Raf")));
        shell.Show();
        shell.Navigate("a"); shell.Navigate("b");
        var s = Search(shell, "vade");
        Assert.Equal("Vade günü", Found(s));
        shell.Navigate("a");
        s.ScanAll();
        Assert.Equal("Vade", Found(s));
    });

    [Fact]
    public void Cekmece_acikken_altindaki_form_aranmaz() => RunSta(() =>
    {
        using var f = Window(Box("Vade günü"));
        using var d = new OndaDrawer { Title = "Detay" };
        d.Content.Controls.Add(Box("Vade"));
        d.Show(f);
        Assert.Equal("Vade", Found(Search(f, "vade")));
    });

    [Fact]
    public void Aranabilen_her_kontrol_bulununca_isaretlenir() => RunSta(() =>
    {
        var hepsi = new Control[]
        {
            Box("Vade"), new OndaNumericUpDown { Label = "Vade" }, new OndaCheckBox { Text = "Vade" }, new OndaRadio { Text = "Vade" },
            new OndaSwitch { Text = "Vade" }, new OndaButton { Text = "Vade" }, new OndaBadge { Text = "Vade" }, new OndaLabel { Text = "Vade" },
            new OndaCard { Title = "Vade", Size = new Size(200, 90) }, new OndaSegmented { Items = new[] { "Vade", "Peşin" }, Width = 200 },
        };
        using var f = Window(hepsi);
        static byte[] Pixels(Control c)
        {
            using var bmp = new Bitmap(c.Width, c.Height);
            c.DrawToBitmap(bmp, new Rectangle(Point.Empty, c.Size));
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
            return ms.ToArray();
        }
        var once = hepsi.Select(Pixels).ToList();
        Search(f, "vade");
        for (int i = 0; i < hepsi.Length; i++) Assert.False(once[i].SequenceEqual(Pixels(hepsi[i])), hepsi[i].GetType().Name + " işaretlenmedi");
    });

    // ---------------- Kısayol ----------------

    [Fact]
    public void Kisayol_tabloda_once_filtreye_gider() => RunSta(() =>
    {
        var ad = Box("Ad"); var g = Grid(("K1", "Koli", 1));
        var kod = new OndaCodeEditor { Size = new Size(200, 80) };
        using var f = Window(ad, g, kod);
        var e = FindEngine.Current;
        g.Focus();
        Assert.False(e.KeyPressed(g)); // ilk basış tablonun
        g.ShowFilterRow = false;
        Assert.True(e.KeyPressed(g));
        OndaFind.Close();
        Assert.False(e.KeyPressed(kod));
        Assert.True(e.KeyPressed(ad));
        Assert.Same(f, e.Session!.Form);
    });

    [Fact]
    public void Kisayol_gercek_tus_iletisiyle_acar_yazinca_arar() => RunSta(() =>
    {
        var ad = Box("Ad"); var sehir = Box("Şehir", "Ankara");
        using var f = Window(ad, sehir);
        OndaFind.Enable();
        FindEngine.Current.Modifiers = () => Keys.Control;
        ad.FocusInput();
        PostMessage(ad.Controls.OfType<TextBox>().First().Handle, 0x100, (IntPtr)(int)Keys.F, IntPtr.Zero);
        Assert.True(UiPump.PumpUntil(() => FindEngine.Current.Session?.Bar.Box.Focused == true, 5000));
        var box = FindEngine.Current.Session!.Bar.Box;
        foreach (char ch in "ankara") PostMessage(box.Handle, 0x102, (IntPtr)ch, IntPtr.Zero);
        Assert.True(UiPump.PumpUntil(() => FindEngine.Current.Session!.Bar.Status == "1 / 1", 5000));
        FindEngine.Current.Modifiers = () => Keys.None;
        PostMessage(box.Handle, 0x100, (IntPtr)(int)Keys.Escape, IntPtr.Zero);
        Assert.True(UiPump.PumpUntil(() => FindEngine.Current.Session == null, 5000));
        Assert.True(sehir.ContainsFocus);
        // son aranan hatırlanır
        OndaFind.Show(f);
        Assert.Equal("ankara", FindEngine.Current.Session!.Query);
        OndaFind.Disable();
        Assert.Null(FindEngine.Current.Session);
        Assert.False(OndaFind.IsEnabled);
    });

    [Fact]
    public void Secili_metin_aranir() => RunSta(() =>
    {
        var not = Box("Not", "Ankara depo"); var sehir = Box("Şehir", "Ankara");
        using var f = Window(not, sehir);
        not.FocusInput();
        not.Controls.OfType<TextBox>().First().Select(0, 6);
        OndaFind.Show(f);
        Assert.Equal("Ankara", FindEngine.Current.Session!.Query);
        Assert.Equal(2, FindEngine.Current.Session!.Count);
    });
}
