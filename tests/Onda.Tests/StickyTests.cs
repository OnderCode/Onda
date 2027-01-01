using System.Runtime.InteropServices;
using System.Xml.Linq;
using Xunit;

namespace Onda.Tests;

/// <summary>Notların bellekte tutulması ve alana eşlenmesi.</summary>
public class StickyBookTests
{
    static OndaStickyNote Note(string id, string key = "1", string field = "Telefon", string label = "Telefon", string text = "not", DateTime? until = null, int min = 0) => new()
    {
        Id = id, RecordType = "Cari", RecordKey = key, Field = field, Label = label, Text = text, Until = until, CreatedAt = new DateTime(2027, 1, 1, 9, 0, 0).AddMinutes(min),
    };

    [Fact]
    public void Kayda_gore_bulunur_yenisi_onde()
    {
        var b = new StickyBook();
        b.Set(new[] { Note("a"), Note("b", min: 5), Note("c", key: "2") });
        Assert.Equal(new[] { "b", "a" }, b.For("Cari", "1", new DateTime(2027, 1, 1)).Select(n => n.Id));
        Assert.Empty(b.For("Siparis", "1", DateTime.Today));
        b.Remove("b");
        Assert.Single(b.For("Cari", "1", DateTime.Today));
    }

    [Fact]
    public void Son_gunun_ertesinde_gorunmez()
    {
        var b = new StickyBook();
        b.Set(new[] { Note("a", until: new DateTime(2027, 1, 5)) });
        Assert.Single(b.For("Cari", "1", new DateTime(2027, 1, 5, 23, 59, 0)));
        Assert.Empty(b.For("Cari", "1", new DateTime(2027, 1, 6)));
    }

    [Fact]
    public void Degismeyen_liste_ve_bozuk_notlar_degisiklik_sayilmaz()
    {
        var b = new StickyBook();
        Assert.True(b.Set(new[] { Note("a") }));
        Assert.False(b.Set(new[] { Note("a"), Note(""), Note("x", key: ""), Note("y", text: "  "), null! }));
        Assert.True(b.Set(new[] { Note("a", text: "değişti") }));
    }

    [Fact]
    public void Once_koddaki_ad_sonra_baslik()
    {
        var fields = new (string?[], string)[] { (new[] { null, "txtTel2" }, "Telefon"), (new[] { "Telefon", "txtTel" }, "Phone"), (new[] { "" }, "Vade") };
        Assert.Equal(1, StickyBook.Find(Note("a"), fields));
        Assert.Equal(0, StickyBook.Find(Note("a", field: "eski"), fields));
        Assert.Equal(2, StickyBook.Find(Note("a", field: "", label: "Vade"), fields));
        Assert.Equal(-1, StickyBook.Find(Note("a", field: "yok", label: "yok"), fields));
        Assert.Equal(-1, StickyBook.Find(Note("a", field: "", label: ""), fields));
    }
}

/// <summary>Klasörde saklama: gidip gelme, bozuk dosya, klasör dışına çıkma.</summary>
public class StickyFolderTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-sticky-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Yazilan_not_aynen_okunur()
    {
        var s = new OndaStickyFolder(_dir);
        Assert.Empty(s.Load());
        var n = new OndaStickyNote
        {
            RecordType = "Cari", RecordKey = "S \"12\"/7 <ığüşöçİ>", Field = "Tel&Fax", Label = "Ödeme şekli", Author = "Xayşe",
            Text = "birinci" + Environment.NewLine + "  <b>ikinci</b> 😀\u0001", CreatedAt = new DateTime(2027, 1, 2, 3, 4, 5).AddTicks(1234567), Until = new DateTime(2027, 2, 3),
        };
        s.Save(n);
        var back = Assert.Single(s.Load());
        Assert.Equal((n.Id, n.RecordType, n.RecordKey, n.Field, n.Label, n.Author, n.CreatedAt, n.Until), (back.Id, back.RecordType, back.RecordKey, back.Field, back.Label, back.Author, back.CreatedAt, back.Until));
        Assert.Equal("birinci" + Environment.NewLine + "  <b>ikinci</b> 😀", back.Text);
        n.Text = "yeni"; n.Until = null;
        s.Save(n);
        back = Assert.Single(s.Load());
        Assert.Equal(("yeni", null), (back.Text, back.Until));
        Assert.Single(Directory.GetFiles(_dir)); // geçici dosya kalmaz
        s.Remove(n); s.Remove(n);
        Assert.Empty(s.Load());
    }

    [Fact]
    public void Bozuk_ve_zararli_dosya_otekileri_engellemez()
    {
        var s = new OndaStickyFolder(_dir);
        s.Save(new OndaStickyNote { RecordType = "Cari", RecordKey = "1", Text = "iyi" });
        File.WriteAllText(Path.Combine(_dir, "yarim.xml"), "<note type=\"Cari\"");
        File.WriteAllText(Path.Combine(_dir, "tarihsiz.xml"), "<note type=\"Cari\" key=\"1\">x</note>");
        File.WriteAllText(Path.Combine(_dir, "baska.xml"), "<ayar/>");
        File.WriteAllText(Path.Combine(_dir, "buyuk.xml"), "<note>" + new string('x', 70_000) + "</note>");
        File.WriteAllText(Path.Combine(_dir, "dtd.xml"), "<!DOCTYPE note [<!ENTITY a \"aaaa\">]><note type=\"Cari\" key=\"1\" created=\"2027-01-01T00:00:00Z\">&a;</note>");
        Assert.Equal("iyi", Assert.Single(s.Load()).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("..\\disari")]
    [InlineData("a/b")]
    [InlineData("C:x")]
    [InlineData("ş")]
    public void Kimlik_klasorun_disina_cikamaz(string id)
    {
        var n = new OndaStickyNote { Id = id, RecordType = "Cari", RecordKey = "1", Text = "x" };
        Assert.Throws<ArgumentException>(() => new OndaStickyFolder(_dir).Save(n));
        Assert.Throws<ArgumentException>(() => new OndaStickyFolder(_dir).Remove(n));
    }
}

/// <summary>OndaSticky: notu yazma, doğru alanda gösterme, kartın açılıp kapanması. Pencereler gerçektir, fare ve saat taklittir.</summary>
[Collection("Motion")]
public class StickyTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    public sealed class Cari
    {
        public int Id { get; set; }
        public string Unvan { get; set; } = "";
        public string Telefon { get; set; } = "";
    }

    internal sealed class Depo : IOndaStickyStore
    {
        public readonly Dictionary<string, OndaStickyNote> Notlar = new();
        public bool Bozuk;
        public int Okuma;
        public IEnumerable<OndaStickyNote> Load() { Okuma++; if (Bozuk) throw new IOException("ağ yok"); return Notlar.Values.ToList(); }
        public void Save(OndaStickyNote n) { if (Bozuk) throw new IOException("ağ yok"); Notlar[n.Id] = n; }
        public void Remove(OndaStickyNote n) { if (Bozuk) throw new IOException("ağ yok"); Notlar.Remove(n.Id); }
        public void Put(int id, string alan, string metin, string yazan = "Xayşe") =>
            Save(new OndaStickyNote { RecordType = "Cari", RecordKey = id.ToString(), Field = alan, Label = alan, Text = metin, Author = yazan });
    }

    static readonly Point Far = new(-3000, -3000);
    static StickyEngine E => StickyEngine.Current;
    static int _ms;
    static Point _mouse;

    static void RunSta(Action<Depo> body)
    {
        Exception? ex = null;
        var t = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                OndaStrings.Current = OndaStrings.Turkish();
                TrailEngine.Reset().Headless = true;
                var e = StickyEngine.Reset();
                _ms = 100_000; _mouse = new Point(9999, 9999);
                e.Ticks = () => _ms;
                e.Mouse = () => _mouse;
                e.Run = f => { try { return Task.FromResult(f()); } catch (Exception x) { return Task.FromException<List<OndaStickyNote>>(x); } };
                e.Active = () => Application.OpenForms.Cast<Form>().LastOrDefault(f => !f.InvokeRequired && f is not ToastForm); // öteki testlerin pencereleri de bu listede
                OndaSticky.Register("Cari", (Cari c) => c.Id);
                var depo = new Depo();
                OndaSticky.Enable(depo, () => "Xayşe");
                body(depo);
            }
            catch (Exception e) { ex = e; }
            finally { StickyEngine.Reset(); OndaToast.DismissAll(); TrailEngine.Reset(); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static void Pump(Func<bool> until) => Assert.True(UiPump.PumpUntil(until, 5000), "beklenen durum süresinde oluşmadı");
    static void Wait(int ms) { _ms += ms; E.Tick(); }
    static StickyCard? Card => E.Card;
    static OndaButton Button(string text) => Card!.Buttons.First(b => b.Text == text || b.AccessibleName == text);

    static T Show<T>(T f) where T : Form
    {
        f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = Far; f.Size = new Size(700, 500);
        f.Show();
        return f;
    }

    sealed class Kart : Form
    {
        public readonly OndaTextBox Unvan = new() { Label = "Ünvan", Name = "txtUnvan" }, Tel = new() { Label = "Telefon:", Name = "txtTel", Top = 80 };
        public readonly OndaTextBox Vade = new() { Label = "Vade" }, Maliyet = new() { Label = "Maliyet", Top = 80, Visible = false };
        public readonly OndaTabs Tabs = new() { Size = new Size(600, 300) };
        public readonly OndaTabPage Genel = new("Genel"), Odeme = new("Ödeme");
        public Kart(object? cari)
        {
            Genel.Controls.Add(Unvan); Genel.Controls.Add(Tel); Odeme.Controls.Add(Vade); Odeme.Controls.Add(Maliyet);
            Tabs.TabPages.Add(Genel); Tabs.TabPages.Add(Odeme);
            Controls.Add(Tabs);
            OndaSticky.SetRecord(this, cari);
        }
    }

    static OndaGrid Grid(object rows)
    {
        var g = new OndaGrid { Size = new Size(600, 300), ShowFilterRow = false };
        g.Columns.Add(new OndaGridColumn("Unvan", "Ünvan", 200));
        g.Columns.Add(new OndaGridColumn("Telefon", "Telefon", 200));
        g.DataSource = rows;
        return g;
    }

    static List<Cari> Rows() => new() { new() { Id = 1, Unvan = "Deneme A", Telefon = "1" }, new() { Id = 2, Unvan = "Deneme B", Telefon = "2" } };

    // ---------------- Yazma ----------------

    [Fact]
    public void Alana_yazilan_not_saklanir_ve_ayni_kaydin_tablosunda_gorunur() => RunSta(depo =>
    {
        var rows = Rows();
        var g = Grid(rows);
        using var liste = Show(new Form { Controls = { g } });
        using var f = Show(new Kart(rows[1]));
        Assert.True(OndaSticky.Edit(f.Tel));
        Assert.True(Card!.Editing);
        Assert.False(Button("Kaydet").Enabled);
        Card.Input!.Text = "  Öğleden önce arama\u0007 ";
        Card.UntilChoice!.SelectedIndex = 2;
        Button("Kaydet").PerformClick();
        Assert.Null(Card);
        var n = Assert.Single(depo.Notlar.Values);
        Assert.Equal(("Cari", "2", "txtTel", "Telefon", "Öğleden önce arama", "Xayşe", DateTime.Today.AddDays(7)), (n.RecordType, n.RecordKey, n.Field, n.Label, n.Text, n.Author, n.Until));
        Assert.True(StickyEngine.HasNotes(f.Tel));
        Assert.False(StickyEngine.HasNotes(f.Unvan));
        // kontrolün adı kolonda yok: başlığı aynı olan kolonda durur
        Assert.Equal("Telefon", Assert.Single(StickyEngine.RowNotes(g, rows[1])!).Key.Field);
        Assert.Null(StickyEngine.RowNotes(g, rows[0]));
    });

    [Fact]
    public void Kisayol_enter_ve_esc() => RunSta(depo =>
    {
        E.Modifiers = () => Keys.Shift;
        using var f = Show(new Kart(Rows()[0]));
        f.Tel.FocusInput();
        PostMessage(f.Tel.Controls.OfType<TextBox>().First().Handle, 0x100, (IntPtr)(int)Keys.F2, IntPtr.Zero);
        Pump(() => Card is { Editing: true });
        E.Modifiers = () => Keys.None;
        Card!.Input!.Text = "satır";
        PostMessage(Card.Input.Handle, 0x100, (IntPtr)(int)Keys.Enter, IntPtr.Zero);
        Pump(() => depo.Notlar.Count == 1);
        Assert.Null(Card);
        OndaSticky.Edit(f.Unvan);
        Card!.Input!.Text = "vazgeçilen";
        PostMessage(Card.Input.Handle, 0x100, (IntPtr)(int)Keys.Escape, IntPtr.Zero);
        Pump(() => Card == null);
        Assert.Single(depo.Notlar);
    });

    [Fact]
    public void Kayit_yoksa_kaydedilmemisse_ya_da_sifre_alanindaysa_not_birakilmaz() => RunSta(depo =>
    {
        using var bos = Show(new Kart(null));
        Assert.False(OndaSticky.Edit(bos.Tel));
        using var yeni = Show(new Kart(new Cari()));
        Assert.False(OndaSticky.Edit(yeni.Tel));
        var sifre = new OndaTextBox { Label = "Parola", Kind = OndaInputKind.Password };
        using var f = Show(new Form { Controls = { sifre } });
        OndaSticky.SetRecord(f, Rows()[0]);
        Assert.False(OndaSticky.Edit(sifre));
        Assert.Null(Card);
        Assert.Throws<ArgumentException>(() => OndaSticky.Add(new Cari(), "Telefon", "x"));
        Assert.Throws<ArgumentException>(() => OndaSticky.Add("tanıtılmamış", "Telefon", "x"));
        Assert.Throws<ArgumentException>(() => OndaSticky.Add(Rows()[0], "Telefon", " \u0001 "));
    });

    [Fact]
    public void Saklanamayan_not_ekranda_da_olusmaz_yazilan_kaybolmaz() => RunSta(depo =>
    {
        using var f = Show(new Kart(Rows()[0]));
        OndaSticky.Edit(f.Tel);
        Card!.Input!.Text = "önemli";
        depo.Bozuk = true;
        Button("Kaydet").PerformClick();
        Assert.Equal("önemli", Card!.Input!.Text);
        Assert.False(StickyEngine.HasNotes(f.Tel));
        depo.Bozuk = false;
        Button("Kaydet").PerformClick();
        Assert.Single(depo.Notlar);
    });

    [Fact]
    public void Form_kapanirken_yazilmakta_olan_not_kaydedilir() => RunSta(depo =>
    {
        var f = Show(new Kart(Rows()[0]));
        OndaSticky.Edit(f.Tel);
        Card!.Input!.Text = "form kapandı";
        f.Close();
        Assert.Equal("form kapandı", Assert.Single(depo.Notlar.Values).Text);
        Assert.Null(Card);
    });

    [Fact]
    public void Yalniz_yazan_duzenler_tamam_herkesten_kaldirir_ve_geri_alinir() => RunSta(depo =>
    {
        depo.Put(1, "Telefon", "benim"); depo.Put(1, "Telefon", "onun", "Xmehmet");
        OndaSticky.Refresh();
        using var f = Show(new Kart(Rows()[0]));
        OndaSticky.Edit(f.Tel);
        Assert.False(Card!.Editing);
        Assert.Single(Card.Buttons, b => b.Text == "Düzenle");
        Assert.Equal(2, Card.Buttons.Count(b => b.Text == "Tamam"));
        Button("Düzenle").PerformClick();
        Pump(() => Card!.Input != null);
        Assert.Equal("benim", Card!.Input!.Text);
        Card.Input.Text = "değişti";
        Button("Kaydet").PerformClick();
        Assert.Equal(new[] { "değişti", "onun" }, depo.Notlar.Values.Select(n => n.Text).OrderBy(x => x));

        OndaSticky.CanRemove = n => n.Author == "Xayşe";
        OndaSticky.Edit(f.Tel);
        Button("Tamam").PerformClick();
        Assert.Equal("onun", Assert.Single(depo.Notlar.Values).Text);
        Assert.Equal(1, OndaToast.LiveCount);
        Pump(() => Card is { } c && c.Buttons.All(b => b.Text != "Tamam"));
    });

    // ---------------- Hangi alanda ----------------

    [Fact]
    public void Alani_olmayan_not_ilk_alanda_programin_gizledigi_alanin_notu_gorunmez() => RunSta(depo =>
    {
        depo.Put(1, "Faks", "artık faks yok"); depo.Put(1, "Maliyet", "gizli"); depo.Put(1, "Vade", "uzattık");
        OndaSticky.Refresh();
        using var f = Show(new Kart(Rows()[0]));
        Assert.True(StickyEngine.HasNotes(f.Unvan));
        Assert.True(StickyEngine.HasNotes(f.Vade));
        Assert.Equal((1, 1), (StickyEngine.CountIn(f.Genel), StickyEngine.CountIn(f.Odeme)));
        OndaSticky.Edit(f.Unvan);
        Assert.Contains("Faks notu: artık faks yok", Card!.AccessibleName);
        Assert.DoesNotContain("gizli", Card.AccessibleName);
        var g = Grid(Rows());
        g.Columns[1].Visible = false;
        depo.Put(2, "Telefon", "gizli kolon"); OndaSticky.Refresh();
        Assert.Null(StickyEngine.RowNotes(g, Rows()[1]));
    });

    [Fact]
    public void SetField_kolonla_eslestirir_kayit_degisince_notlar_da_degisir() => RunSta(depo =>
    {
        depo.Put(2, "Gsm", "x"); OndaSticky.Refresh();
        using var f = Show(new Kart(Rows()[0]));
        OndaSticky.SetField(f.Tel, "gsm");
        Assert.False(StickyEngine.HasNotes(f.Tel));
        OndaSticky.SetRecord(f, Rows()[1]);
        Assert.True(StickyEngine.HasNotes(f.Tel));
        OndaSticky.SetRecord(f, null);
        Assert.False(StickyEngine.HasNotes(f.Tel));
    });

    [Fact]
    public void Kayit_penceresi_kaydini_kendisi_soyler() => RunSta(depo =>
    {
        depo.Put(1, "Telefon", "x"); OndaSticky.Refresh();
        var tel = new OndaTextBox { Label = "Telefon" };
        using var f = new OndaEditForm<Cari>(Rows()[0]) { Title = "Cari" };
        f.AddRow(f.Bind(tel, c => c.Telefon, (c, v) => c.Telefon = v ?? ""));
        Show(f);
        Assert.True(StickyEngine.HasNotes(tel));
        using var yeni = new OndaEditForm<Cari>(Rows()[0], isNew: true);
        var tel2 = new OndaTextBox { Label = "Telefon" };
        yeni.AddRow(yeni.Bind(tel2, c => c.Telefon, (c, v) => c.Telefon = v ?? ""));
        Show(yeni);
        Assert.False(OndaSticky.Edit(tel2));
    });

    // ---------------- Kartın açılıp kapanması ----------------

    [Fact]
    public void Fareyle_ustunde_durunca_acilir_cekilince_kapanir() => RunSta(depo =>
    {
        depo.Put(1, "Telefon", "x"); OndaSticky.Refresh();
        OndaSticky.ShowOnFocus = false;
        using var f = Show(new Kart(Rows()[0]));
        var r = f.Tel.RectangleToScreen(f.Tel.MarkArea);
        _mouse = new Point(r.X + 20, r.Y + 5);
        E.MouseMoved(f.Tel);
        Wait(200);
        Assert.Null(Card);
        Wait(200);
        Assert.NotNull(Card);
        Assert.False(Card!.Active);
        Assert.NotSame(Card, Form.ActiveForm);
        _mouse = new Point(Card.Left + 10, Card.Top + 10); // karta geçti: açık kalır
        Wait(1000);
        Assert.NotNull(Card);
        _mouse = new Point(9999, 9999);
        Wait(100); Assert.NotNull(Card);
        Wait(400); Assert.Null(Card);
        E.MouseMoved(f.Unvan); Wait(1000); // notsuz alan
        Assert.Null(Card);
    });

    [Fact]
    public void Alana_girince_acilir_yazmaya_baslayinca_kapanir_ve_geri_gelmez() => RunSta(depo =>
    {
        depo.Put(1, "Telefon", "x"); OndaSticky.Refresh();
        using var f = Show(new Kart(Rows()[0]));
        f.Tel.FocusInput();
        E.Focused = () => f.Tel;
        E.Idle();
        Assert.False(Card!.Active);
        Wait(5000);
        Assert.NotNull(Card);
        PostMessage(f.Tel.Controls.OfType<TextBox>().First().Handle, 0x100, (IntPtr)(int)Keys.A, IntPtr.Zero);
        Pump(() => Card == null);
        E.Idle(); Wait(1000);
        Assert.Null(Card);
        E.Focused = () => f.Unvan; E.Idle();
        E.Focused = () => f.Tel; E.Idle();
        Assert.NotNull(Card);
        f.Hide();
        Wait(10);
        Assert.Null(Card);
    });

    [Fact]
    public void Sonraki_not_kapali_sekmeyi_acar_tabloda_hucreye_gider() => RunSta(depo =>
    {
        depo.Put(1, "Telefon", "a"); depo.Put(1, "Vade", "b"); depo.Put(2, "Telefon", "c");
        OndaSticky.Refresh();
        var rows = Rows();
        var f = Show(new Kart(rows[0]));
        var g = Grid(rows);
        g.Top = 310; g.TabIndex = 99;
        f.Controls.Add(g);
        E.Active = () => f;
        Assert.True(OndaSticky.Next());
        Assert.Same(f.Tel, Card!.Spot.Host);
        Assert.True(OndaSticky.Next());
        Assert.Same(f.Vade, Card!.Spot.Host);
        Assert.Equal(1, f.Tabs.SelectedIndex);
        Assert.True(OndaSticky.Next()); Assert.Same(rows[0], Card!.Spot.Item);
        Assert.Equal("Unvan", Card.Spot.Column!.Field); // ilk satırın Vade notu da ilk kolonda durur
        f.Dispose();
    });

    [Fact]
    public void Baskasinin_notu_pencereye_donunce_gelir_ag_yoksa_bir_kez_soylenir() => RunSta(depo =>
    {
        using var f = Show(new Kart(Rows()[0]));
        E.Idle();
        depo.Put(1, "Telefon", "yeni geldi");
        int n = depo.Okuma;
        using (Show(new Form())) E.Idle();
        Assert.Equal(n, depo.Okuma); // az önce okundu
        _ms += 11_000;
        E.Idle();
        Assert.True(StickyEngine.HasNotes(f.Tel));
        depo.Bozuk = true;
        OndaSticky.Refresh(); OndaSticky.Refresh();
        Assert.Equal(1, OndaToast.LiveCount);
        Assert.True(StickyEngine.HasNotes(f.Tel)); // eldeki notlar durur
    });

    [Fact]
    public void Arka_planda_okurken_yazilan_not_kaybolmaz() => RunSta(depo =>
    {
        var bekle = new TaskCompletionSource<bool>();
        int kez = 0;
        E.Run = f => { var r = f(); return kez++ == 0 ? bekle.Task.ContinueWith(_ => r, TaskScheduler.Default) : Task.FromResult(r); };
        OndaSticky.Refresh();
        Assert.NotNull(OndaSticky.Add(Rows()[0], "Telefon", "okurken yazıldı"));
        bekle.SetResult(true);
        Pump(() => kez == 2);
        Assert.Single(OndaSticky.Notes(Rows()[0]));
    });

    [Fact]
    public void Kapatinca_isaretler_kalkar_notlar_saklanir() => RunSta(depo =>
    {
        using var f = Show(new Kart(Rows()[0]));
        OndaSticky.Add(Rows()[0], "Telefon", "x");
        Assert.True(StickyEngine.HasNotes(f.Tel));
        OndaSticky.Disable();
        Assert.False(StickyEngine.HasNotes(f.Tel));
        Assert.Single(depo.Notlar);
        Assert.Throws<InvalidOperationException>(() => OndaSticky.Edit());
    });

    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);

    [Fact]
    public void Bildirim_odagi_calmaz_ama_ustte_durur() => RunSta(depo =>
    {
        using var f = Show(new Kart(Rows()[0]));
        f.Activate();
        var once = GetActiveWindow();
        Assert.Equal(f.Handle, once);
        OndaToast.Info("merhaba");
        Assert.Equal(once, GetActiveWindow());
        var t = Application.OpenForms.OfType<ToastForm>().Single(x => !x.InvokeRequired);
        Assert.NotEqual(0, GetWindowLong(t.Handle, -20) & 0x8); // WS_EX_TOPMOST
    });

    // ---------------- Yer ----------------

    [Fact]
    public void Kart_alanin_yaninda_sigmazsa_obur_yanda_ya_da_altinda()
    {
        var wa = new Rectangle(0, 0, 1000, 800);
        var card = new Size(300, 200);
        Assert.Equal(new Point(308, 100), StickyCard.Place(card, new Rectangle(100, 100, 200, 36), wa, 8, false));
        Assert.Equal(new Point(492, 100), StickyCard.Place(card, new Rectangle(800, 100, 190, 36), wa, 8, false));
        Assert.Equal(new Point(492, 100), StickyCard.Place(card, new Rectangle(800, 100, 190, 36), wa, 8, true));
        Assert.Equal(new Point(690, 144), StickyCard.Place(card, new Rectangle(10, 100, 980, 36), wa, 8, false));
        Assert.Equal(new Point(690, 492), StickyCard.Place(card, new Rectangle(10, 700, 980, 36), wa, 8, false));
        Assert.Equal(new Point(308, 600), StickyCard.Place(card, new Rectangle(100, 760, 200, 36), wa, 8, false));
    }
}
