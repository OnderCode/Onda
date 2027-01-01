using System.Runtime.InteropServices;
using Xunit;

namespace Onda.Tests;

/// <summary>Kaşelerin bellekte tutulması ve boş yer seçme.</summary>
public class StampBookTests
{
    static OndaStampMark Mark(string id, string key = "1", string name = "ONAYLANDI", int min = 0, double x = 0.5, double y = 0.5) => new()
    {
        Id = id, RecordType = "Talep", RecordKey = key, Name = name, X = x, Y = y, CreatedAt = new DateTime(2027, 1, 1, 9, 0, 0).AddMinutes(min),
    };

    [Fact]
    public void Kayda_gore_bulunur_yenisi_onde()
    {
        var b = new StampBook();
        Assert.True(b.Set(new[] { Mark("a"), Mark("b", min: 5), Mark("c", key: "2") }));
        Assert.Equal(new[] { "b", "a" }, b.For("Talep", "1").Select(m => m.Id));
        Assert.Empty(b.For("Siparis", "1"));
        b.Remove("b");
        Assert.Single(b.For("Talep", "1"));
        Assert.False(b.Has("b"));
    }

    [Fact]
    public void Degismeyen_liste_ve_eksik_kaseler_degisiklik_sayilmaz()
    {
        var b = new StampBook();
        Assert.True(b.Set(new[] { Mark("a") }));
        Assert.False(b.Set(new[] { Mark("a"), Mark(""), Mark("x", key: ""), Mark("y", name: " "), null! }));
        Assert.True(b.Set(new[] { Mark("a", x: 0.6) }));
    }

    [Fact]
    public void Yeni_kase_bos_yere_gider()
    {
        var there = new List<OndaStampMark>();
        for (int i = 0; i < 9; i++)
        {
            var (x, y) = StampBook.Free(there);
            Assert.DoesNotContain(there, m => Math.Abs(m.X - x) < 0.25 && Math.Abs(m.Y - y) < 0.2);
            there.Add(Mark("m" + i, x: x, y: y));
        }
        var (ox, oy) = StampBook.Free(there); // yer kalmadı: yine de form içinde
        Assert.InRange(ox, 0.1, 0.9); Assert.InRange(oy, 0.1, 0.9);
        Assert.Equal(0.5, StampBook.Unit(double.NaN)); Assert.Equal(1, StampBook.Unit(9)); Assert.Equal(0, StampBook.Unit(-9));
    }
}

/// <summary>Kaşelerin klasörde saklanması.</summary>
public class StampFolderTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-stamp-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Yazilan_kase_aynen_okunur()
    {
        var s = new OndaStampFolder(_dir);
        Assert.Empty(s.Load());
        var m = new OndaStampMark { RecordType = "Talep", RecordKey = "S \"1\"/<ığ>", Name = "REDDEDİLDİ", Author = "Xayşe & Xcan\u0001", CreatedAt = new DateTime(2027, 1, 2, 3, 4, 5), X = 0.25, Y = 0.3333 };
        s.Save(m);
        var back = Assert.Single(s.Load());
        Assert.Equal((m.Id, m.RecordType, m.RecordKey, m.Name, "Xayşe & Xcan", m.CreatedAt, 0.25, 0.3333), (back.Id, back.RecordType, back.RecordKey, back.Name, back.Author, back.CreatedAt, back.X, back.Y));
        s.Remove(m); s.Remove(m);
        Assert.Empty(s.Load());
    }

    [Fact]
    public void Bozuk_dosya_otekileri_engellemez_kimlik_disari_cikamaz()
    {
        var s = new OndaStampFolder(_dir);
        s.Save(new OndaStampMark { RecordType = "Talep", RecordKey = "1", Name = "İYİ" });
        File.WriteAllText(Path.Combine(_dir, "yarim.xml"), "<stamp type=\"Talep\"");
        File.WriteAllText(Path.Combine(_dir, "yersiz.xml"), "<stamp type=\"Talep\" key=\"1\" name=\"a\" created=\"2027-01-01T00:00:00Z\" x=\"abc\" y=\"1\"/>");
        File.WriteAllText(Path.Combine(_dir, "not.xml"), "<note type=\"Talep\" key=\"1\"/>");
        Assert.Equal("İYİ", Assert.Single(s.Load()).Name);
        foreach (var id in new[] { "", "..\\x", "a/b", "C:x" })
            Assert.Throws<ArgumentException>(() => s.Save(new OndaStampMark { Id = id }));
    }
}

/// <summary>OndaStamp: menü, yer seçme, izinler, geri alma ve kaşenin formu izlemesi. Pencereler gerçektir, fare ve saat taklittir.</summary>
[Collection("Motion")]
public class StampTests
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

    public sealed class Talep
    {
        public int No { get; set; }
        public string Firma { get; set; } = "";
    }

    internal sealed class Depo : IOndaStampStore
    {
        public readonly Dictionary<string, OndaStampMark> Kaseler = new();
        public bool Bozuk;
        public int Okuma;
        public IEnumerable<OndaStampMark> Load() { Okuma++; if (Bozuk) throw new IOException("ağ yok"); return Kaseler.Values.ToList(); }
        public void Save(OndaStampMark m) { if (Bozuk) throw new IOException("ağ yok"); Kaseler[m.Id] = m; }
        public void Remove(OndaStampMark m) { if (Bozuk) throw new IOException("ağ yok"); Kaseler.Remove(m.Id); }
        public void Put(int no, string ad, string basan = "Xayşe", double x = 0.5, double y = 0.5) =>
            Save(new OndaStampMark { RecordType = "Talep", RecordKey = no.ToString(), Name = ad, Author = basan, X = x, Y = y });
    }

    static StampEngine E => StampEngine.Current;
    static int _ms;
    static Point _mouse;
    static string _user = "";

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
                var e = StampEngine.Reset();
                _ms = 100_000; _mouse = new Point(9999, 9999); _user = "Xayşe";
                e.Ticks = () => _ms;
                e.Mouse = () => _mouse;
                e.Modifiers = () => Keys.None;
                e.Run = f => { try { return Task.FromResult(f()); } catch (Exception x) { return Task.FromException<List<OndaStampMark>>(x); } };
                e.Active = () => Application.OpenForms.Cast<Form>().LastOrDefault(f => !f.InvokeRequired && f is not (ToastForm or OndaLayeredWindow or OndaPopup));
                OndaStamp.Register("Talep", (Talep r) => r.No);
                OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success);
                OndaStamp.Define("İPTAL", OndaMessageKind.Error);
                var depo = new Depo();
                OndaStamp.Enable(depo, () => _user);
                body(depo);
            }
            catch (Exception e) { ex = e; }
            finally { StampEngine.Reset(); OndaToast.DismissAll(); TrailEngine.Reset(); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static void Pump(Func<bool> until) => Assert.True(UiPump.PumpUntil(until, 5000), "beklenen durum süresinde oluşmadı");
    static void Wait(int ms) { _ms += ms; E.Tick(); }
    static void Key(Control c, Keys k) => PostMessage(c.Handle, 0x100, (IntPtr)(int)k, IntPtr.Zero);
    static StampEngine.View View => Assert.Single(E.Views);
    static Point Center(Rectangle r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);

    static T Show<T>(T f, int w = 700, int h = 500) where T : Form
    {
        f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, -3000); f.Size = new Size(w, h);
        f.Show();
        return f;
    }

    sealed class Kart : Form
    {
        public readonly OndaTextBox Firma = new() { Label = "Firma", Width = 400 };
        public Kart(object? talep) { Controls.Add(Firma); OndaStamp.SetRecord(this, talep); }
    }

    static Talep T(int no = 1) => new() { No = no, Firma = "Örnek Yapı" };

    static StampTarget Target(Control c) => new() { Root = c, Anchor = c, Record = new Talep { No = 1 }, Type = "Talep", Key = "1" };

    static OndaContextMenuItem Item(string text) => E.Menu!.Items.First(i => i.Text.StartsWith(text, StringComparison.Ordinal));

    static void Run(string text) { var i = Item(text); E.Menu!.Close(); i.RaiseClick(); }

    // ---------------- Basma ----------------

    [Fact]
    public void Menuden_secilir_oklarla_tasinir_enter_basar() => RunSta(depo =>
    {
        object? kayit = null; string? olay = null;
        OndaStamp.Stamped += (_, e) => (kayit, olay) = (e.Record, e.Stamp.Name);
        var talep = T();
        using var f = Show(new Kart(talep));
        Assert.True(OndaStamp.Show(f.Firma));
        Assert.Equal("Kaşe: Talep 1", E.Menu!.Items[0].Text);
        Key(f, Keys.D1); // 1: ilk kaşe
        Pump(() => E.Pending != null);
        Assert.Null(E.Menu);
        var (x, y) = (E.Pending!.X, E.Pending.Y);
        Assert.Equal("ONAYLANDI. Tıkla ya da Enter: bas  ·  Esc: vazgeç", E.LastSaid);
        Key(f, Keys.Left); Key(f, Keys.Down);
        Pump(() => E.Pending!.Y > y && E.Pending.X < x);
        (x, y) = (E.Pending.X, E.Pending.Y);
        Assert.Empty(depo.Kaseler);
        Key(f, Keys.Enter);
        Pump(() => depo.Kaseler.Count == 1);
        Assert.Null(E.Pending);
        var m = depo.Kaseler.Values.Single();
        Assert.Equal(("Talep", "1", "ONAYLANDI", "Xayşe", x, y), (m.RecordType, m.RecordKey, m.Name, m.Author, m.X, m.Y));
        Assert.Same(talep, kayit); Assert.Equal("ONAYLANDI", olay);
        Assert.Equal("ONAYLANDI kaşesi basıldı.", E.LastSaid);
        Assert.False(View.Shown.IsEmpty);
    });

    [Fact]
    public void Kase_fareyi_izler_tiklanan_yere_basilir_altindaki_alan_tiklanmaz() => RunSta(depo =>
    {
        int tik = 0;
        using var f = Show(new Kart(T()));
        f.MouseDown += (_, _) => tik++; f.MouseUp += (_, _) => tik++;
        E.Choose(Target(f), "İPTAL");
        _mouse = f.PointToScreen(new Point(f.ClientSize.Width / 2, f.ClientSize.Height / 2));
        PostMessage(f.Handle, 0x200, IntPtr.Zero, IntPtr.Zero);
        Pump(() => Math.Abs(E.Pending!.X - 0.5) < 0.01 && Math.Abs(E.Pending.Y - 0.5) < 0.01);
        PostMessage(f.Handle, 0x201, (IntPtr)1, IntPtr.Zero);
        PostMessage(f.Handle, 0x202, IntPtr.Zero, IntPtr.Zero);
        Pump(() => depo.Kaseler.Count == 1);
        Application.DoEvents();
        Assert.Equal(0, tik);
        PostMessage(f.Handle, 0x201, (IntPtr)1, IntPtr.Zero); PostMessage(f.Handle, 0x202, IntPtr.Zero, IntPtr.Zero);
        Pump(() => tik == 2); // sonraki tık serbest
    });

    [Theory]
    [InlineData(0x100, (int)Keys.Escape, true)]
    [InlineData(0x204, 2, true)]
    [InlineData(0x201, 1, false)] // formun dışına tık
    [InlineData(0x104, (int)Keys.F4, true)]
    public void Vazgecilir(int msg, int w, bool inside) => RunSta(depo =>
    {
        using var f = Show(new Kart(T()));
        E.Choose(Target(f), "İPTAL");
        _mouse = inside ? f.PointToScreen(new Point(200, 200)) : new Point(5000, 5000);
        if (msg == 0x104) { var m = Message.Create(f.Handle, msg, (IntPtr)w, IntPtr.Zero); Assert.False(((IMessageFilter)E).PreFilterMessage(ref m)); }
        else PostMessage(f.Handle, msg, (IntPtr)w, IntPtr.Zero);
        Pump(() => E.Pending == null);
        Assert.Empty(depo.Kaseler);
        Assert.Empty(E.Views);
    });

    [Fact]
    public void Kayit_degisirse_ya_da_pencere_gizlenirse_bekleyen_kase_duser() => RunSta(depo =>
    {
        using var f = Show(new Kart(T()));
        E.Choose(Target(f), "İPTAL");
        OndaStamp.SetRecord(f, T(2));
        Assert.Null(E.Pending);
        E.Choose(Target(f), "İPTAL");
        f.Hide(); Wait(10);
        Assert.Null(E.Pending);
        f.Show();
        Assert.True(OndaStamp.Show(f.Firma));
        OndaStamp.SetRecord(f, T(3));
        Assert.Null(E.Menu); // menü önceki kaydındı
    });

    [Fact]
    public void Izin_verilmeyen_kase_menude_yok_basilmis_olan_soluk() => RunSta(depo =>
    {
        OndaStamp.Define("ÖDENDİ", OndaMessageKind.Info, canUse: r => ((Talep)r).No == 2);
        OndaStamp.Define("BOZUK", canUse: _ => throw new InvalidOperationException("izin servisi yok"));
        using var f = Show(new Kart(T()));
        OndaStamp.Add(T(), "İPTAL");
        OndaStamp.Show(f);
        Assert.Equal(new[] { "Kaşe: Talep 1", "ONAYLANDI", "İPTAL", "", "Kaldır: İPTAL (Xayşe · " + DateTime.Now.ToString("d") + ")" }, E.Menu!.Items.Select(i => i.Text));
        Assert.True(Item("ONAYLANDI").Enabled);
        Assert.False(Item("İPTAL").Enabled);
        Key(f, Keys.D2); Pump(() => E.Menu == null);
        Assert.Null(E.Pending); // aynı kişi aynı kaşeyi iki kez basamaz
        _user = "Xcan";
        OndaStamp.Show(f);
        Assert.True(Item("İPTAL").Enabled);
        Assert.False(E.Menu!.Items.Last().Enabled); // başkasınınkini kaldıramaz ama görür
    });

    [Fact]
    public void Basacak_kase_yoksa_kayit_yoksa_kaydedilmemisse_soylenir() => RunSta(depo =>
    {
        using (var bos = Show(new Kart(null))) { Assert.False(OndaStamp.Show(bos.Firma)); Assert.False(OndaStamp.Show()); }
        using (var yeni = Show(new Kart(new Talep()))) Assert.False(OndaStamp.Show(yeni.Firma));
        OndaStamp.Define("ONAYLANDI", canUse: _ => false); OndaStamp.Define("İPTAL", canUse: _ => false);
        using (var f = Show(new Kart(T()))) Assert.False(OndaStamp.Show(f.Firma));
        Assert.Null(E.Menu);
        Assert.Throws<ArgumentException>(() => OndaStamp.Define(" "));
        Assert.Throws<ArgumentException>(() => OndaStamp.Define(new string('A', 25)));
        Assert.Throws<ArgumentException>(() => OndaStamp.Add("tanıtılmamış", "İPTAL"));
    });

    [Fact]
    public void Kisayol_odaktaki_kaydin_menusunu_acar() => RunSta(depo =>
    {
        E.Modifiers = () => Keys.Control | Keys.Shift;
        using var f = Show(new Kart(T()));
        Key(f.Firma.Controls.OfType<TextBox>().First(), Keys.D);
        Pump(() => E.Menu != null);
    });

    [Fact]
    public void Program_nedenini_soyleyerek_engeller() => RunSta(depo =>
    {
        bool basildi = false;
        OndaStamp.Stamping += (_, e) => e.Cancel("Bütçe aşıldı.");
        OndaStamp.Stamped += (_, _) => basildi = true;
        using var f = Show(new Kart(T()));
        Assert.False(E.Press(Target(f), "ONAYLANDI", 0.5, 0.5));
        Assert.Empty(depo.Kaseler); Assert.False(basildi); Assert.Empty(E.Views);
        Assert.Equal(1, OndaToast.LiveCount);
    });

    [Fact]
    public void Saklanamayan_kase_basilmis_gorunmez() => RunSta(depo =>
    {
        bool basildi = false;
        OndaStamp.Stamped += (_, _) => basildi = true;
        using var f = Show(new Kart(T()));
        depo.Bozuk = true;
        Assert.False(E.Press(Target(f), "ONAYLANDI", 0.5, 0.5));
        Assert.Null(OndaStamp.Add(T(), "ONAYLANDI"));
        Assert.False(basildi); Assert.Empty(E.Views); Assert.Empty(OndaStamp.Marks(T()));
    });

    // ---------------- Kaldırma ----------------

    [Fact]
    public void Kaldirilir_geri_alinir_olaylar_calisir() => RunSta(depo =>
    {
        var olay = new List<string>();
        OndaStamp.Stamped += (_, e) => olay.Add("+" + e.Stamp.Name);
        OndaStamp.Removed += (_, e) => olay.Add("-" + e.Stamp.Name);
        using var f = Show(new Kart(T()));
        E.Press(Target(f), "ONAYLANDI", 0.5, 0.5);
        var id = depo.Kaseler.Keys.Single();
        Undo();
        Assert.Empty(depo.Kaseler); Assert.Empty(E.Views);
        E.Press(Target(f), "İPTAL", 0.5, 0.5);
        id = depo.Kaseler.Keys.Single();
        OndaToast.DismissAll();
        OndaStamp.Show(f);
        Run("Kaldır");
        Assert.Empty(depo.Kaseler);
        Undo();
        Assert.Equal(id, depo.Kaseler.Keys.Single());
        Assert.Equal(new[] { "+ONAYLANDI", "-ONAYLANDI", "+İPTAL", "-İPTAL", "+İPTAL" }, olay);
    });

    static void Undo() => OndaToast.LastAction!();

    [Fact]
    public void Kim_kaldirabilir_programin_karari() => RunSta(depo =>
    {
        var m = new OndaStampMark { Author = "XAYŞE" };
        Assert.True(E.MayRemove(m));
        _user = ""; m.Author = "";
        Assert.False(E.MayRemove(m)); // oturumsuz kimse kaldıramaz
        OndaStamp.CanRemove = x => x.Name == "İPTAL";
        Assert.False(E.MayRemove(m));
        m.Name = "İPTAL";
        Assert.True(E.MayRemove(m));
    });

    [Fact]
    public void Koddan_basma_izin_sormaz_yinelemez() => RunSta(depo =>
    {
        bool olay = false;
        OndaStamp.Stamping += (_, e) => { olay = true; e.Cancel(); };
        var a = OndaStamp.Add(T(), " ONAYLANDI ")!;
        var b = OndaStamp.Add(T(), "ONAYLANDI")!;
        Assert.Equal(a.Id, b.Id);
        Assert.NotNull(OndaStamp.Add(T(), "TANIMSIZ"));
        Assert.False(olay);
        Assert.Equal(2, OndaStamp.Marks(T()).Count);
        Assert.True(OndaStamp.Remove(a));
        Assert.Single(OndaStamp.Marks(T()));
    });

    // ---------------- Formu izleme ----------------

    [Fact]
    public void Kase_formla_tasinir_boyla_kayar_simge_olunca_gizlenir() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI", x: 0.5, y: 0.5); OndaStamp.Refresh();
        using var f = Show(new Kart(T()));
        Wait(500);
        Point Mid() => Center(f.RectangleToScreen(f.ClientRectangle));
        void Near(Point p) { var c = Center(View.Shown); Assert.True(Math.Abs(c.X - p.X) <= 1 && Math.Abs(c.Y - p.Y) <= 1, c + " != " + p); }
        Near(Mid());
        f.Location = new Point(-2500, -2800); // zamanlayıcı beklenmez
        Near(Mid());
        f.Size = new Size(900, 640);
        Near(Mid());
        f.WindowState = FormWindowState.Minimized; Wait(10);
        Assert.True(View.Shown.IsEmpty);
        f.WindowState = FormWindowState.Normal; Wait(10);
        Near(Mid());
        f.Hide(); Wait(500);
        Assert.Empty(E.Views);
    });

    [Fact]
    public void Kapali_sekmedeki_kayit_formunda_kase_gorunmez() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI"); OndaStamp.Refresh();
        var tabs = new OndaTabs { Size = new Size(600, 400) };
        var bir = new OndaTabPage("Bir"); var iki = new OndaTabPage("İki");
        tabs.TabPages.Add(bir); tabs.TabPages.Add(iki);
        OndaStamp.SetRecord(bir, T());
        using var f = Show(new Form { Controls = { tabs } });
        Wait(500);
        Assert.False(View.Shown.IsEmpty);
        tabs.SelectedIndex = 1; Wait(500);
        Assert.Empty(E.Views);
        tabs.SelectedIndex = 0; Wait(500);
        Assert.False(View.Shown.IsEmpty);
    });

    [Fact]
    public void Kayan_formda_kase_icerikle_kayar_kenarda_kesilir() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI", x: 0.5, y: 0.2); OndaStamp.Refresh();
        var p = new Panel { Size = new Size(500, 300), AutoScroll = true };
        p.Controls.Add(new Label { Bounds = new Rectangle(0, 1180, 10, 20) });
        OndaStamp.SetRecord(p, T());
        using var f = Show(new Form { Controls = { p } });
        Wait(500);
        var once = View.Shown;
        p.AutoScrollPosition = new Point(0, 50); Wait(10);
        Assert.Equal(once.Y - 50, View.Shown.Y);
        p.AutoScrollPosition = new Point(0, 240); Wait(10);
        Assert.InRange(View.Shown.Height, 1, once.Height - 1); // üstü panelin dışında kaldı
        Assert.Equal(p.PointToScreen(Point.Empty).Y, View.Shown.Y);
        p.AutoScrollPosition = new Point(0, 700); Wait(10);
        Assert.True(View.Shown.IsEmpty);
    });

    [Fact]
    public void Kayit_degisince_kase_degisir_ic_panelde_ikinci_kez_cizilmez() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI"); depo.Put(2, "İPTAL"); OndaStamp.Refresh();
        using var f = Show(new Kart(T()));
        var ic = new Panel { Size = new Size(300, 300), Top = 90 };
        f.Controls.Add(ic);
        OndaStamp.SetRecord(ic, T());
        Wait(500);
        Assert.Equal("ONAYLANDI", View.Mark.Name);
        OndaStamp.SetRecord(ic, T(2));
        Assert.Equal(new[] { "ONAYLANDI", "İPTAL" }, E.Views.Select(v => v.Mark.Name));
        OndaStamp.SetRecord(f, null);
        Assert.Equal("İPTAL", View.Mark.Name);
    });

    [Fact]
    public void Sagdan_solada_aynalanir_dar_formda_kuculur_icerde_kalir() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI", x: 0.9, y: 0.5); OndaStamp.Refresh();
        using var f = Show(new Kart(T()));
        Wait(500);
        Assert.True(Center(View.Shown).X > Center(f.Bounds).X);
        int genis = View.Shown.Width;
        f.RightToLeft = RightToLeft.Yes; Wait(500);
        Assert.True(Center(View.Shown).X < Center(f.Bounds).X);
        f.Size = new Size(200, 160); Wait(10);
        Assert.InRange(View.Shown.Width, 1, genis - 1);
        Assert.True(f.RectangleToScreen(f.ClientRectangle).Contains(View.Shown));
    });

    [Fact]
    public void Kase_odagi_calmaz_acik_pencerenin_altina_girer() => RunSta(depo =>
    {
        using var f = Show(new Kart(T()));
        using var soru = new Form { Owner = f };
        Show(soru, 300, 200);
        soru.Activate();
        var onde = GetActiveWindow();
        OndaStamp.Add(T(), "ONAYLANDI");
        Assert.Equal(onde, GetActiveWindow());
        var kase = View.Window!.Handle;
        bool soruOnce = false;
        for (var h = GetWindow(f.Handle, 3); h != IntPtr.Zero && !soruOnce; h = GetWindow(h, 3)) // formdan yukarı doğru
        {
            if (h == kase) { soruOnce = true; break; }
            Assert.NotEqual(soru.Handle, h);
        }
        Assert.True(soruOnce);
    });

    [Fact]
    public void Fare_ustune_gelince_ve_altina_yazarken_solar() => RunSta(depo =>
    {
        bool anim = OndaTheme.Animations;
        OndaTheme.Animations = false;
        try
        {
            depo.Put(1, "ONAYLANDI", x: 0.3, y: 0.1); OndaStamp.Refresh();
            using var f = Show(new Kart(T()));
            Wait(500);
            Assert.Equal(1f, View.Alpha);
            _mouse = Center(View.Shown); Wait(50);
            Assert.True(View.Alpha < 0.2f);
            _mouse = new Point(9999, 9999); Wait(50);
            Assert.Equal(1f, View.Alpha);
            E.Focused = () => f.Firma;
            Wait(50); Assert.Equal(1f, View.Alpha); // yalnız odak yetmez
            Key(f.Firma.Controls.OfType<TextBox>().First(), Keys.A);
            Pump(() => { Wait(1); return View.Alpha < 0.3f; });
            Wait(5000);
            Assert.Equal(1f, View.Alpha);
        }
        finally { OndaTheme.Animations = anim; }
    });

    [Fact]
    public void Kapali_form_ve_tema_degisimi() => RunSta(depo =>
    {
        depo.Put(1, "ONAYLANDI"); OndaStamp.Refresh();
        var f = Show(new Kart(T()));
        Wait(500);
        string once = View.Look;
        var mod = OndaTheme.Mode;
        try { OndaTheme.Apply(mod == OndaThemeMode.Dark ? OndaThemeMode.Light : OndaThemeMode.Dark); Wait(50); Assert.NotEqual(once, View.Look); }
        finally { OndaTheme.Apply(mod); }
        f.Close();
        Wait(500);
        Assert.Empty(E.Views);
        f.Dispose();
    });

    // ---------------- Tablo, okuma ----------------

    [Fact]
    public void Tabloda_yalniz_secilen_kolonda_gorunur_satirdan_dogrudan_basilir() => RunSta(depo =>
    {
        var rows = new List<Talep> { T(1), T(2) };
        var g = new OndaGrid { Size = new Size(600, 300), ShowFilterRow = false };
        g.Columns.Add(new OndaGridColumn("Firma", "Firma", 200)); g.Columns.Add(new OndaGridColumn("Kase", "Kaşe", 150));
        g.DataSource = rows;
        using var f = Show(new Form { Controls = { g } });
        g.SelectedIndex = 1;
        Assert.True(OndaStamp.Show(g));
        Run("ONAYLANDI");
        Assert.Null(E.Pending); // tabloda yer seçilmez
        Assert.Equal("2", depo.Kaseler.Values.Single().RecordKey);
        Assert.Null(StampEngine.RowMarks(g, rows[1], g.Columns[1])); // ShowIn çağrılmadı
        OndaStamp.ShowIn(g, "Kase");
        Assert.Single(StampEngine.RowMarks(g, rows[1], g.Columns[1])!);
        Assert.Null(StampEngine.RowMarks(g, rows[1], g.Columns[0]));
        Assert.Null(StampEngine.RowMarks(g, rows[0], g.Columns[1]));
        OndaStamp.ShowIn(g, "");
        Assert.Null(StampEngine.RowMarks(g, rows[1], g.Columns[1]));
    });

    [Fact]
    public void Baskasinin_kasesi_pencereye_donunce_gelir_ag_yoksa_bir_kez_soylenir() => RunSta(depo =>
    {
        using var f = Show(new Kart(T()));
        E.Idle();
        depo.Put(1, "İPTAL", "Xcan");
        int n = depo.Okuma;
        using (Show(new Form())) E.Idle();
        Assert.Equal(n, depo.Okuma); // az önce okundu
        _ms += 11_000;
        E.Idle();
        Assert.Equal("İPTAL", View.Mark.Name);
        Assert.StartsWith("İPTAL kaşesi: Xcan · ", E.LastSaid);
        depo.Bozuk = true;
        OndaStamp.Refresh(); OndaStamp.Refresh();
        Assert.Equal(1, OndaToast.LiveCount);
        Assert.Single(E.Views);
    });

    [Fact]
    public void Okurken_basilan_kase_kaybolmaz_kapatinca_gorunmez() => RunSta(depo =>
    {
        var bekle = new TaskCompletionSource<bool>();
        int kez = 0;
        E.Run = f => { var r = f(); return kez++ == 0 ? bekle.Task.ContinueWith(_ => r, TaskScheduler.Default) : Task.FromResult(r); };
        using var form = Show(new Kart(T()));
        OndaStamp.Refresh();
        Assert.NotNull(OndaStamp.Add(T(), "ONAYLANDI"));
        bekle.SetResult(true);
        Pump(() => kez == 2);
        Assert.Single(OndaStamp.Marks(T()));
        OndaStamp.Disable();
        Assert.Empty(E.Views);
        Assert.Single(depo.Kaseler);
        Assert.Throws<InvalidOperationException>(() => OndaStamp.Show());
    });
}
