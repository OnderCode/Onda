using System.Runtime.InteropServices;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaTrail: neyin hatırlandığı, geri gitme, kapanan pencerenin yeniden açılması ve liste. Pencereler ve iletiler gerçektir.</summary>
[Collection("Motion")]
public class TrailTests
{
    const int WmKeyDown = 0x100, WmChar = 0x102;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    public sealed class Urun
    {
        public string Kod { get; set; } = "";
        public string Ad { get; set; } = "";
        public decimal? Fiyat { get; set; }
        public string Not { get; set; } = "";
        public bool Aktif { get; set; }
    }

    sealed class UrunForm : OndaEditForm<Urun>
    {
        public readonly OndaTextBox Kod = new() { Label = "Kod" }, Ad = new() { Label = "Ad" }, Not = new() { Label = "Not" };
        public readonly OndaTextBox Parola = new() { Label = "Parola", Kind = OndaInputKind.Password };
        public readonly OndaCheckBox Aktif = new() { Text = "Satışta" };

        protected override bool ConfirmDiscard() => true;

        public UrunForm(Urun u, bool yeni = false) : base(u, yeni)
        {
            Title = "Ürün";
            StartPosition = FormStartPosition.Manual; Location = Far;
            Bind(Kod, x => x.Kod, (x, v) => x.Kod = v ?? "");
            Bind(Ad, x => x.Ad, (x, v) => x.Ad = v ?? "");
            Bind(Not, x => x.Not, (x, v) => x.Not = v ?? "");
            Bind(Aktif, x => x.Aktif, (x, v) => x.Aktif = v);
            AddRow(Kod, Ad); AddRow(Not, Parola); AddRow(Aktif);
        }
    }

    static readonly Point Far = new(-3000, -3000);

    static void RunSta(Action body)
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                OndaStrings.Current = OndaStrings.Turkish();
                TrailEngine.Reset().Headless = true;
                OndaTrail.Enable();
                body();
            }
            catch (Exception e) { ex = e; }
            finally { OndaToast.DismissAll(); TrailEngine.Reset(); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static Form Window(string title, params Control[] controls)
    {
        var f = new Form { Text = title, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = Far, Size = new Size(700, 500) };
        int y = 10;
        foreach (var c in controls) { c.Location = new Point(10, y); f.Controls.Add(c); y += c.Height + 10; }
        f.Show();
        return f;
    }

    static void Pump(Func<bool> until) => Assert.True(UiPump.PumpUntil(until, 5000), "beklenen durum süresinde oluşmadı");

    static bool Has(Control c) => c.ContainsFocus;

    /// <summary>Alana odaklanıp gerçek tuş iletileriyle yazar.</summary>
    static void Type(OndaInputBase box, string text)
    {
        box.FocusInput();
        var inner = Inner(box);
        string want = inner.Text + text;
        inner.SelectionStart = inner.TextLength;
        foreach (char ch in text) PostMessage(inner.Handle, WmChar, (IntPtr)ch, IntPtr.Zero);
        Pump(() => inner.Text == want);
    }

    static TextBox Inner(Control c) => c.Controls.OfType<TextBox>().First();

    static string[] Places() => OndaTrail.Places.Select(p => p.ToString()).ToArray();

    static List<Urun> Rows() => new()
    {
        new() { Kod = "K1", Ad = "Koli", Fiyat = 10 }, new() { Kod = "K2", Ad = "Bant", Fiyat = 20 }, new() { Kod = "K3", Ad = "Etiket", Fiyat = 30 },
    };

    static OndaGrid Grid(object rows)
    {
        var g = new OndaGrid { Size = new Size(600, 300), AllowEdit = true };
        g.Columns.Add(new OndaGridColumn("Kod", "Kod", 100));
        g.Columns.Add(new OndaGridColumn("Ad", "Ad", 200));
        g.Columns.Add(new OndaGridColumn("Fiyat", "Fiyat", 120, OndaColumnKind.Money));
        g.DataSource = rows;
        return g;
    }

    static bool Edit(OndaGrid g, int row, decimal price) => g.TestSetCell(g.VisibleRows[row], g.Columns.First(c => c.Field == "Fiyat"), price);

    // ---------------- Neyi hatırlar ----------------

    [Fact]
    public void Elle_yazilan_hatirlanir_koddan_yuklenen_hatirlanmaz() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "Adres:", Text = "Ankara" };
        var b = new OndaTextBox { Label = "Not" };
        using var f = Window("Cari", a, b);
        b.Text = "koddan";
        Application.DoEvents();
        Assert.Empty(OndaTrail.Places);
        Type(a, " 06");
        var p = Assert.Single(OndaTrail.Places);
        Assert.Equal(("Cari", "Adres", "Ankara", "Ankara 06"), (p.Record, p.Field, p.OldText, p.NewText));
        // başka alana yazarken koddan değişen alan da sayılmaz
        b.TextChanged += (_, _) => a.Text = "hesaplandı";
        Type(b, "!");
        Assert.Equal(new[] { "Cari · Not", "Cari · Adres" }, Places());
        Assert.Equal("Ankara 06", OndaTrail.Places[1].NewText);
    });

    [Fact]
    public void Ayni_alan_bir_kez_durur_ve_basa_gelir() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        var b = new OndaTextBox { Label = "B" };
        using var f = Window("Form", a, b);
        Type(a, "bir"); Type(b, "iki"); Type(a, "!");
        Assert.Equal(new[] { "Form · A", "Form · B" }, Places());
        Assert.Equal(("bir", "bir!"), (OndaTrail.Places[0].OldText, OndaTrail.Places[0].NewText));
        Assert.Equal("", OndaTrail.Places[1].OldText);
    });

    [Fact]
    public void Parola_adsiz_kutu_ve_disarida_birakilan_hatirlanmaz() => RunSta(() =>
    {
        var pw = new OndaTextBox { Label = "Parola", Kind = OndaInputKind.Password };
        var search = new OndaTextBox();
        var skip = new OndaTextBox { Label = "Gizli" };
        OndaTrail.Ignore(skip);
        using var f = Window("Form", pw, search, skip);
        Type(pw, "x"); Type(search, "x"); Type(skip, "x");
        Assert.Empty(OndaTrail.Places);
    });

    [Fact]
    public void Onay_kutusu_boslukla_degisince_hatirlanir() => RunSta(() =>
    {
        var c = new OndaCheckBox { Text = "Satışta" };
        using var f = Window("Form", c);
        c.Focus();
        PostMessage(c.Handle, WmKeyDown, (IntPtr)(int)Keys.Space, IntPtr.Zero);
        PostMessage(c.Handle, 0x101, (IntPtr)(int)Keys.Space, IntPtr.Zero);
        Pump(() => c.Checked);
        var p = Assert.Single(OndaTrail.Places);
        Assert.Equal(("Satışta", "Kapalı", "Açık"), (p.Field, p.OldText, p.NewText));
    });

    static void Post(Control c, int msg, int w = 0, int l = 0) { PostMessage(c.Handle, msg, (IntPtr)w, (IntPtr)l); Application.DoEvents(); }

    [Fact]
    public void Komut_tusuyla_yuklenen_kayit_kullanicinin_degisikligi_sayilmaz() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "Ad", Text = "Koli" };
        using var f = Window("Form", a);
        Inner(a).KeyDown += (_, e) => { if (e.KeyCode == Keys.F8) a.Text = "Bant"; };
        a.FocusInput();
        Post(Inner(a), WmKeyDown, (int)Keys.F8);
        Assert.Equal("Bant", a.Text);
        Assert.Empty(OndaTrail.Places);
    });

    [Fact]
    public void Baska_satira_tiklayinca_yazilan_sayilir_yuklenen_sayilmaz() => RunSta(() =>
    {
        // ana-detay ekranı: tabloda satıra tıklayınca aynı alanlara başka kayıt yüklenir
        var rows = Rows();
        var g = Grid(rows);
        var ad = new OndaTextBox { Label = "Ad" };
        var tarih = new OndaDatePicker { Label = "Tarih", Value = new DateTime(2026, 5, 4) };
        using var f = Window("Ürünler", ad, tarih, g);
        g.SelectionChanged += (_, _) => { ad.Text = ((Urun)g.SelectedItem!).Ad; tarih.Value = new DateTime(2020, 1, 1); };
        void ClickRow(int y) { int at = y << 16 | 30; Post(g, 0x201, 1, at); Post(g, 0x202, 0, at); }

        g.SelectedIndex = -1;
        ad.Text = "eski"; ad.FocusInput();
        ClickRow(120);
        Assert.NotEqual("eski", ad.Text);
        Assert.Empty(OndaTrail.Places);

        // yazılıp Enter'a basılmamış tarih: odak giderken değere döner, bu kullanıcının değişikliğidir
        tarih.FocusInput();
        Inner(tarih).SelectAll();
        foreach (char ch in "7") PostMessage(Inner(tarih).Handle, WmChar, (IntPtr)ch, IntPtr.Zero);
        Application.DoEvents();
        ClickRow(160);
        var p = Assert.Single(OndaTrail.Places);
        Assert.Equal("Tarih", p.Field);
        Assert.StartsWith("07.", p.NewText);
        Assert.Equal(new DateTime(2020, 1, 1), tarih.Value);
    });

    [Fact]
    public void Kapatinca_izlemez_ve_gecmis_silinir() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        using var f = Window("Form", a);
        Type(a, "x");
        OndaTrail.Disable();
        Assert.False(OndaTrail.IsEnabled);
        Assert.Empty(OndaTrail.Places);
        Type(a, "y");
        Assert.Empty(OndaTrail.Places);
    });

    [Fact]
    public void Kapanan_ve_acilamayan_pencerenin_yeri_listede_durmaz() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        var f = Window("Form", a);
        Type(a, "x");
        f.Close(); f.Dispose();
        Assert.Empty(OndaTrail.Places);
        Assert.False(OndaTrail.GoBack());
    });

    [Fact]
    public void Duz_yazi_bolumun_adi_olur() => RunSta(() =>
    {
        var panel = new Panel { Size = new Size(400, 100) };
        var box = new OndaTextBox { Label = "Klasör" };
        panel.Controls.Add(box);
        OndaTrail.SetRecord(panel, "Yedekleme");
        using var f = Window("Ayarlar", panel);
        Type(box, "x");
        Assert.Equal("Yedekleme · Klasör", Assert.Single(Places()));
        OndaTrail.SetRecord(panel, "Başka"); // aynı kutu artık başka bir şeyi gösteriyor
        Assert.Empty(OndaTrail.Places);
    });

    // ---------------- Geri gitme ----------------

    [Fact]
    public void Son_yere_doner_oradaysa_bir_onceki() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        var b = new OndaTextBox { Label = "B" };
        var other = new OndaTextBox { Label = "C" };
        using var f1 = Window("Bir", a, b);
        using var f2 = Window("İki", other);
        Type(a, "1"); Type(b, "2");
        other.FocusInput();
        Assert.True(OndaTrail.GoBack());
        Assert.True(Has(b));
        Assert.True(OndaTrail.GoBack());
        Assert.True(Has(a));
        Assert.False(OndaTrail.GoBack()); // en eskisi
        Assert.True(Has(a));
    });

    [Fact]
    public void Eski_alana_kendisi_tiklayan_son_degistirdigi_yere_doner() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        var b = new OndaTextBox { Label = "B" };
        using var f = Window("Form", a, b);
        Type(a, "1"); Type(b, "2");
        a.FocusInput();
        Assert.True(OndaTrail.GoBack());
        Assert.True(Has(b));
        Assert.True(OndaTrail.GoBack());
        Assert.True(Has(a)); // buraya geri giderek geldi: burası en eskisi
        Assert.False(OndaTrail.GoBack());
    });

    [Fact]
    public void Kucultulmus_pencere_geri_gelir() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        using var f = Window("Form", a);
        Type(a, "1");
        f.WindowState = FormWindowState.Minimized;
        Assert.True(OndaTrail.GoBack());
        Assert.Equal(FormWindowState.Normal, f.WindowState);
        Assert.True(Has(a));
    });

    [Fact]
    public void Gizli_sekme_ve_kapali_bolum_acilir() => RunSta(() =>
    {
        var tabs = new OndaTabs { Size = new Size(500, 200) };
        var t1 = new OndaTabPage { Text = "Genel" }; var t2 = new OndaTabPage { Text = "Adres" };
        var box = new OndaTextBox { Label = "İl" };
        t2.Controls.Add(box);
        tabs.TabPages.Add(t1); tabs.TabPages.Add(t2);
        using var f = Window("Cari", tabs);
        tabs.SelectedTab = t2;
        Type(box, "Bursa");
        tabs.SelectedTab = t1;
        Assert.True(OndaTrail.GoBack());
        Assert.Same(t2, tabs.SelectedTab);
        Assert.True(Has(box));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Kapali_acilir_bolumdeki_alana_donulur(bool motion) => RunSta(() =>
    {
        bool old = OndaTheme.Animations;
        OndaTheme.Animations = motion;
        try
        {
            var icerik = new OndaPanel { Size = new Size(400, 90) };
            var box = new OndaTextBox { Label = "IBAN" };
            icerik.Controls.Add(box);
            var acc = new OndaAccordion { Size = new Size(500, 300) };
            acc.Sections.Add(new OndaAccordionSection("Banka", icerik, true));
            using var f = Window("Cari", acc);
            Type(box, "x");
            acc.Sections[0].Expanded = false;
            Pump(() => !box.Visible);
            Assert.True(OndaTrail.GoBack());
            Assert.True(acc.Sections[0].Expanded);
            Assert.True(Has(box));
        }
        finally { OndaTheme.Animations = old; }
    });

    [Fact]
    public void Uygulamanin_kendi_sayfa_gecisi_olayla_acilir() => RunSta(() =>
    {
        var page = new Panel { Size = new Size(400, 100) };
        var box = new OndaTextBox { Label = "İl" };
        page.Controls.Add(box);
        using var f = Window("Cari", page);
        Type(box, "x");
        page.Visible = false;
        OndaTrail.GoBack();
        Assert.False(page.Visible); // kimse açmadı: bildirim
        Assert.Equal(1, OndaToast.LiveCount);
        Control? asked = null;
        OndaTrail.RevealRequested += (_, e) => { asked = e.Control; page.Visible = true; };
        OndaTrail.GoBack();
        Assert.Same(box, asked);
        Assert.True(Has(box));
    });

    // ---------------- Kapanan pencere ----------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Kapanan_kayit_penceresi_acilir_ve_alana_odaklanir(bool modal) => RunSta(() =>
    {
        var u = Rows()[0];
        UrunForm? open = null; string? key = null;
        bool focused = false;
        void Open(string kod)
        {
            key = kod;
            open = new UrunForm(u);
            if (!modal) { open.Show(); return; }
            // ShowDialog kapanana kadar döner: alanın odağı o sırada gelmeli
            var watch = new System.Windows.Forms.Timer { Interval = 20 };
            int ticks = 0;
            watch.Tick += (_, _) => { if (Has(open!.Not) || ++ticks > 200) { focused = Has(open!.Not); watch.Stop(); open.DialogResult = DialogResult.Cancel; } };
            watch.Start();
            open.ShowDialog();
        }
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, Open);
        using (var first = new UrunForm(u))
        {
            first.Show();
            Type(first.Not, "acele");
            first.DialogResult = DialogResult.OK;
            first.Close();
        }
        var p = Assert.Single(OndaTrail.Places);
        Assert.Equal(("Ürün Koli · Not", "acele"), (p.ToString(), p.NewText));

        Assert.True(OndaTrail.GoBack());
        Assert.Equal("K1", key);
        if (!modal) { Pump(() => Has(open!.Not)); focused = true; }
        Assert.True(focused);
        Pump(() => !TrailEngine.Current.IsWaiting);
        Assert.Equal(0, OndaToast.LiveCount);
        open!.Dispose();
    });

    [Fact]
    public void Vazgecilen_degisiklik_yeri_tutar_degeri_gostermez() => RunSta(() =>
    {
        var u = Rows()[0];
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, _ => { });
        using var f = new UrunForm(u);
        f.Show();
        Type(f.Not, "x");
        f.Close();
        var p = Assert.Single(OndaTrail.Places);
        Assert.Null(p.NewText);
        Assert.Null(p.OldText);
    });

    [Fact]
    public void Yeni_kayit_vazgecilirse_duser_kaydedilirse_anahtari_alir() => RunSta(() =>
    {
        string? key = null;
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, k => key = k);
        using (var f = new UrunForm(new Urun(), true))
        {
            f.Show(); Type(f.Ad, "Palet"); f.Close();
        }
        Assert.Empty(OndaTrail.Places);
        var u = new Urun();
        using (var f = new UrunForm(u, true))
        {
            f.Show(); Type(f.Ad, "Palet");
            u.Kod = "K9"; u.Ad = "Palet"; // kaydederken verildi
            f.DialogResult = DialogResult.OK; f.Close();
        }
        Assert.Equal("Ürün Palet · Ad", Assert.Single(Places()));
        OndaTrail.GoBack();
        Assert.Equal("K9", key);
    });

    [Fact]
    public void Kayit_acilmazsa_soyler_ve_listeden_duser() => RunSta(() =>
    {
        int wait = TrailEngine.ReopenWaitMs;
        TrailEngine.ReopenWaitMs = 100;
        try
        {
            OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, _ => { });
            using (var f = new UrunForm(Rows()[0])) { f.Show(); Type(f.Not, "x"); f.DialogResult = DialogResult.OK; f.Close(); }
            OndaTrail.GoBack();
            Pump(() => OndaToast.LiveCount == 1);
            Assert.Empty(OndaTrail.Places);
        }
        finally { TrailEngine.ReopenWaitMs = wait; }
    });

    [Fact]
    public void Acarken_hata_olursa_program_dusmez() => RunSta(() =>
    {
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, _ => throw new InvalidOperationException("silinmiş"));
        using (var f = new UrunForm(Rows()[0])) { f.Show(); Type(f.Not, "x"); f.DialogResult = DialogResult.OK; f.Close(); }
        OndaTrail.GoBack();
        Assert.False(TrailEngine.Current.IsWaiting);
        Assert.Equal(1, OndaToast.LiveCount);
        Assert.Empty(OndaTrail.Places);
    });

    [Fact]
    public void Ayni_kaydin_yeniden_acilan_penceresindeki_alan_ayni_yerdir() => RunSta(() =>
    {
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad, _ => { });
        var u = Rows()[0];
        for (int i = 0; i < 2; i++)
            using (var f = new UrunForm(u)) { f.Show(); Type(f.Not, "x"); f.DialogResult = DialogResult.OK; f.Close(); }
        using (var f = new UrunForm(Rows()[1])) { f.Show(); Type(f.Not, "x"); f.DialogResult = DialogResult.OK; f.Close(); }
        Assert.Equal(new[] { "Ürün Bant · Not", "Ürün Koli · Not" }, Places());
    });

    [Fact]
    public void Ondeki_modal_pencerenin_arkasina_gidilmez() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        using var f = Window("Arka", a);
        Type(a, "1");
        using var dlg = new Form { StartPosition = FormStartPosition.Manual, Location = Far, ShowInTaskbar = false };
        bool went = true;
        dlg.Shown += (_, _) => { went = OndaTrail.GoBack(); OndaTrail.ShowList(); dlg.Close(); };
        dlg.ShowDialog(f);
        Assert.False(went);
        Assert.Equal(0, TrailEngine.Current.Selected);
    });

    // ---------------- Tablo ----------------

    [Fact]
    public void Hucreye_doner_liste_yenilense_de() => RunSta(() =>
    {
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad);
        var g = Grid(Rows());
        var other = new OndaTextBox { Label = "Başka" };
        using var f = Window("Ürünler", g, other);
        Assert.True(Edit(g, 1, 25m));
        var p = Assert.Single(OndaTrail.Places);
        Assert.Equal("Ürün Bant · Fiyat", p.ToString());
        Assert.NotEqual(p.OldText, p.NewText);
        g.DataSource = Rows(); // nesneler yeni, anahtarlar aynı
        other.FocusInput();
        Assert.True(OndaTrail.GoBack());
        Assert.True(Has(g));
        var cell = g.CurrentCell()!.Value;
        Assert.Equal(("K2", "Fiyat"), (((Urun)cell.Item).Kod, cell.Column.Field));
    });

    [Fact]
    public void Filtrede_gizli_satir_icin_filtreye_dokunmaz_sorar() => RunSta(() =>
    {
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad);
        var g = Grid(Rows());
        using var f = Window("Ürünler", g);
        Edit(g, 1, 25m);
        g.SearchText = "Koli";
        Assert.Single(g.VisibleRows);
        OndaTrail.GoBack();
        Assert.Equal("Koli", g.SearchText);
        Assert.Equal(1, OndaToast.LiveCount);
        Assert.Single(OndaTrail.Places);
        g.ClearFilters(); // bildirimdeki düğmenin yaptığı
        OndaTrail.GoBack();
        Assert.Equal("K2", ((Urun)g.CurrentCell()!.Value.Item).Kod);
    });

    [Fact]
    public void Silinen_satir_listeden_duser() => RunSta(() =>
    {
        var rows = Rows();
        var g = Grid(rows);
        using var f = Window("Ürünler", g);
        Edit(g, 1, 25m);
        Assert.Equal("K2 · Fiyat", Assert.Single(Places())); // tanıtılmamış tür: ilk kolonun yazısı
        rows.RemoveAt(1);
        g.DataSource = rows.ToList();
        OndaTrail.GoBack();
        Assert.Equal(1, OndaToast.LiveCount);
        Assert.Empty(OndaTrail.Places);
    });

    // ---------------- Kabuk ----------------

    sealed class UrunSayfa : OndaPage
    {
        public readonly OndaTextBox Not = new() { Label = "Not", Width = 200 };
        public TaskCompletionSource<bool>? Gate;
        public UrunSayfa() { Title = "Ürün"; Controls.Add(Not); }
        protected override async Task LoadAsync(CancellationToken ct) { if (Gate != null) await Gate.Task; }
    }
    sealed class BosSayfa : OndaPage { public BosSayfa() => Title = "Boş"; }

    [Fact]
    public void Kabukta_sayfayi_parametresiyle_acar_yuklenmesini_bekler() => RunSta(() =>
    {
        var rows = Rows();
        OndaTrail.Register("Ürün", (Urun x) => x.Kod, x => x.Ad);
        using var shell = new OndaShell { Text = "Stok", ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = Far, Size = new Size(900, 600) };
        shell.AddPage("urun", "Ürün", OndaIcons.Search, () => new UrunSayfa());
        shell.AddPage("bos", "Boş", OndaIcons.Search, () => new BosSayfa());
        shell.Show();
        shell.Navigate("urun", rows[0]);
        var page = (UrunSayfa)shell.CurrentPage!;
        Pump(() => page.State == OndaPageState.Ready);
        Type(page.Not, "ilk");
        shell.Navigate("urun", rows[1]);
        Pump(() => page.State == OndaPageState.Ready);
        shell.Navigate("bos", null);
        Assert.Equal("Ürün Koli · Not", Assert.Single(Places()));
        page.Gate = new TaskCompletionSource<bool>();
        Assert.True(OndaTrail.GoBack());
        Assert.Same(rows[0], page.Parameter);
        page.Gate.SetResult(true);
        Pump(() => !TrailEngine.Current.IsWaiting);
        Assert.True(Has(page.Not));
    });

    // ---------------- Kısayol ve liste ----------------

    static (Form f, OndaTextBox[] boxes) Three()
    {
        var boxes = new[] { "A", "B", "C" }.Select(s => new OndaTextBox { Label = s }).ToArray();
        var f = Window("Form", boxes);
        foreach (var b in boxes) Type(b, "1");
        return (f, boxes);
    }

    const Keys Mods = Keys.Control | Keys.Shift;

    [Fact]
    public void Kisa_basis_bir_onceki_yere_gider() => RunSta(() =>
    {
        var (f, b) = Three();
        using (f)
        {
            var e = TrailEngine.Current;
            var down = Mods;
            e.Modifiers = () => down;
            Assert.False(e.KeyDown(Keys.Back, Keys.Control)); // sözcük silme kısayolu bizim değil
            Assert.True(e.KeyDown(Keys.Back, Mods));
            Assert.False(e.ListVisible);
            down = Keys.Shift;
            e.ModifiersChanged();
            Assert.False(e.ListOpen);
            Assert.True(Has(b[1])); // imleç C'deydi
        }
    });

    [Fact]
    public void Basili_tutarken_her_basis_bir_alta_iner_sonda_basa_doner() => RunSta(() =>
    {
        var (f, b) = Three();
        using (f)
        {
            var e = TrailEngine.Current;
            var down = Mods;
            e.Modifiers = () => down;
            e.KeyDown(Keys.Back, Mods);
            Assert.Equal(2, e.Selected);
            e.KeyDown(Keys.Back, Mods, repeat: true); // basılı kalan tuş ilerletmez
            Assert.Equal(2, e.Selected);
            e.KeyDown(Keys.Back, Mods);
            Assert.True(e.ListVisible);
            Assert.Equal(3, e.Selected);
            e.KeyDown(Keys.Back, Mods);
            Assert.Equal(0, e.Selected);
            Assert.Equal("Burada kal", e.LastAnnounced);
            down = Keys.None; e.ModifiersChanged();
            Assert.True(Has(b[2])); // burada kal
            down = Mods;
            e.KeyDown(Keys.Back, Mods); e.KeyDown(Keys.Down, Mods);
            Assert.Contains("A", e.LastAnnounced);
            down = Keys.None; e.ModifiersChanged();
            Assert.True(Has(b[0]));
        }
    });

    [Fact]
    public void Acik_listede_Esc_kapatir_Enter_gider_baska_tus_yerine_ulasir() => RunSta(() =>
    {
        var (f, b) = Three();
        using (f)
        {
            var e = TrailEngine.Current;
            OndaTrail.ShowList();
            Assert.True(e.ListVisible);
            e.ModifiersChanged(); // tuş basılı değil: kapanmaz
            Assert.True(e.ListOpen);
            Assert.True(e.KeyDown(Keys.Escape, Keys.None));
            Assert.True(Has(b[2]));
            OndaTrail.ShowList();
            Assert.False(e.KeyDown(Keys.X, Keys.None));
            Assert.False(e.ListOpen);
            OndaTrail.ShowList();
            e.KeyDown(Keys.End, Keys.None);
            e.KeyDown(Keys.Enter, Keys.None);
            Assert.True(Has(b[0]));
        }
    });

    [Fact]
    public void Degistirici_icermeyen_kisayol_hemen_gider() => RunSta(() =>
    {
        var (f, b) = Three();
        using (f)
        {
            OndaTrail.Shortcut = Keys.F6;
            Assert.True(TrailEngine.Current.KeyDown(Keys.F6, Keys.None));
            Assert.False(TrailEngine.Current.ListOpen);
            Assert.True(Has(b[1]));
        }
    });

    [Fact]
    public void Bos_listede_bildirim_gelir() => RunSta(() =>
    {
        OndaTrail.ShowList();
        Assert.False(TrailEngine.Current.ListOpen);
        Assert.Equal(1, OndaToast.LiveCount);
    });

    [Fact]
    public void Degerler_gizlenince_okunmaz() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "Maaş" };
        using var f = Window("Form", a);
        Type(a, "90000");
        OndaTrail.ShowValues = false;
        OndaTrail.ShowList();
        TrailEngine.Current.KeyDown(Keys.Down, Keys.None);
        TrailEngine.Current.KeyDown(Keys.Up, Keys.None);
        Assert.DoesNotContain("90000", TrailEngine.Current.LastAnnounced);
    });

    [Fact]
    public void Her_is_parcaciginin_gecmisi_ayridir() => RunSta(() =>
    {
        var a = new OndaTextBox { Label = "A" };
        using var f = Window("Bir", a);
        Type(a, "1");
        var mine = TrailEngine.Current;
        int others = -1; bool enabled = true;
        var th = new Thread(() => { others = OndaTrail.Places.Count; enabled = OndaTrail.IsEnabled; TrailEngine.Reset(); });
        th.SetApartmentState(ApartmentState.STA); th.Start();
        Assert.True(th.Join(10000));
        Assert.Equal(0, others);
        Assert.False(enabled);
        Assert.Same(mine, TrailEngine.Current);
        Assert.Single(OndaTrail.Places);
    });

    // ---------------- Geçmiş (arayüzsüz) ----------------

    [Fact]
    public void Gecmis_sinirli_ve_tekrarsiz()
    {
        var h = new TrailHistory<string>((a, b) => a[0] == b[0], 3);
        foreach (var s in new[] { "a1", "b1", "c1", "d1" }) h.Push(s);
        Assert.Equal(new[] { "d1", "c1", "b1" }, h.Items);
        string? old = null; bool last = true;
        h.Push("c2", (x, l) => { old = x; last = l; });
        Assert.Equal(new[] { "c2", "d1", "b1" }, h.Items);
        Assert.Equal(("c1", false), (old, last));
        h.Capacity = 1;
        Assert.Equal(new[] { "c2" }, h.Items);
        h.Capacity = 0;
        Assert.Equal(1, h.Capacity);
    }

    [Theory]
    [InlineData("", "", 0)]
    [InlineData("a", "", 1)]
    [InlineData("b", "", 2)]
    [InlineData("a", "b", 2)]
    [InlineData("c", "", -1)]
    [InlineData("", "abc", -1)]
    public void Sonraki_yer(string here, string blocked, int expected) =>
        Assert.Equal(expected, TrailHistory<string>.Next(new[] { "a", "b", "c" }, x => x == here, x => !blocked.Contains(x)));
}
