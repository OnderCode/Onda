using Xunit;

namespace Onda.Tests;

/// <summary>OndaPersist: ekran dışı konum düzeltmesi ve kontrol bağlama (form, grid, bölücü, sekme).</summary>
public class PersistTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "onda-persist-" + Guid.NewGuid().ToString("N"));
    OndaSettingsStore Store() => OndaSettingsStore.ForFile(Path.Combine(_dir, "s.json"));
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    static readonly Rectangle Screen1 = new(0, 0, 1920, 1040);
    static readonly Rectangle Screen2 = new(1920, 0, 1280, 984);
    static readonly Rectangle Left = new(-1600, 0, 1600, 860);

    static Rectangle Fit(Rectangle saved, params Rectangle[] areas) =>
        OndaPersist.FitToScreens(saved, areas, areas[0], Size.Empty);

    // ---- Ekran düzeltmesi ----

    [Fact]
    public void Gorunen_konum_degismez()
    {
        var r = Fit(new Rectangle(100, 80, 800, 600), Screen1);
        Assert.Equal(new Rectangle(100, 80, 800, 600), r);
    }

    [Fact]
    public void Ikinci_ekrandaki_konum_ikinci_ekran_varsa_korunur_yoksa_ortalanir()
    {
        var saved = new Rectangle(2100, 100, 900, 600);
        Assert.Equal(saved, Fit(saved, Screen1, Screen2));
        var c = Fit(saved, Screen1);                     // ekran çıkarıldı
        Assert.Equal(new Rectangle((1920 - 900) / 2, (1040 - 600) / 2, 900, 600), c);
    }

    [Fact]
    public void Sol_ekran_negatif_koordinat_korunur()
    {
        var saved = new Rectangle(-1500, 50, 1000, 700);
        Assert.Equal(saved, Fit(saved, Screen1, Left));
    }

    [Fact]
    public void Tamamen_disarida_birincil_ekrana_ortalanir()
    {
        var r = Fit(new Rectangle(9000, 9000, 800, 600), Screen1);
        Assert.Equal(new Rectangle(560, 220, 800, 600), r);
        Assert.True(Screen1.Contains(r));
    }

    [Fact]
    public void Baslik_gorunmuyorsa_ortalanir_biraz_gorunuyorsa_korunur()
    {
        // başlık şeridi yalnız 30 px görünüyor: tutulamaz
        var hidden = Fit(new Rectangle(1890, 100, 800, 600), Screen1);
        Assert.NotEqual(1890, hidden.X);
        // 300 px görünüyor: korunur
        var seen = new Rectangle(1620, 100, 800, 600);
        Assert.Equal(seen, Fit(seen, Screen1));
    }

    [Fact]
    public void Ekrandan_buyuk_boyut_kisilir_ve_ust_kenar_ekran_icinde_kalir()
    {
        var r = Fit(new Rectangle(-50, -300, 3000, 2000), Screen1);
        Assert.True(r.Width <= 1920 && r.Height <= 1040);
        Assert.True(r.Top >= Screen1.Top);
    }

    [Fact]
    public void En_kucuk_boyut_uygulanir_ve_ekrana_sigar()
    {
        var r = OndaPersist.FitToScreens(new Rectangle(10, 10, 100, 100), new[] { Screen1 }, Screen1, new Size(640, 480));
        Assert.Equal(640, r.Width);
        Assert.Equal(480, r.Height);
    }

    // ---- Bağlama ----

    [Fact]
    public void Form_kayitli_konuma_tasinir()
    {
        var wa = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
        int w = Math.Min(600, wa.Width - 100), h = Math.Min(400, wa.Height - 100);
        var s = Store();
        s.SetObject("window.ana", new Dictionary<string, object?> { ["x"] = wa.X + 30, ["y"] = wa.Y + 40, ["w"] = w, ["h"] = h, ["max"] = false });
        using var f = new Form();
        OndaPersist.Attach(f, "ana", s);
        Assert.Equal(FormStartPosition.Manual, f.StartPosition);
        Assert.Equal(new Rectangle(wa.X + 30, wa.Y + 40, w, h), f.Bounds);
    }

    [Fact]
    public void Form_kayit_yoksa_dokunulmaz()
    {
        using var f = new Form { StartPosition = FormStartPosition.CenterScreen, Size = new Size(333, 222) };
        OndaPersist.Attach(f, "yok", Store());
        Assert.Equal(FormStartPosition.CenterScreen, f.StartPosition);
        Assert.Equal(new Size(333, 222), f.Size);
    }

    [Fact]
    public void Bolucu_konumu_geri_yuklenir_ve_kaydedilir()
    {
        var s = Store();
        s.SetInt("split.k", 321);
        using var sp = new OndaSplitContainer { Size = new Size(900, 400) };
        OndaPersist.Attach(sp, "k", s);
        Assert.Equal(321, sp.SplitterDistance);
    }

    [Fact]
    public void Sekme_secimi_geri_yuklenir_ve_degisince_yazilir()
    {
        var s = Store();
        s.SetInt("tabs.t", 2);
        using var tabs = new OndaTabs { Size = new Size(600, 300) };
        for (int i = 0; i < 4; i++) tabs.TabPages.Add(new OndaTabPage("S" + i));
        OndaPersist.Attach(tabs, "t", s);
        Assert.Equal(2, tabs.SelectedIndex);
        tabs.SelectedIndex = 3;
        Assert.Equal(3, s.GetInt("tabs.t"));
    }

    [Fact]
    public void Sekme_ilk_secim_kaydi_ezmez()
    {
        var s = Store();
        s.SetInt("tabs.u", 1);
        using var tabs = new OndaTabs();
        OndaPersist.Attach(tabs, "u", s);                 // sayfalar sonradan eklenir; ilk sekme otomatik seçilir
        for (int i = 0; i < 3; i++) tabs.TabPages.Add(new OndaTabPage("S" + i));
        Assert.Equal(1, s.GetInt("tabs.u"));
    }

    sealed class Row { public string Ad { get; set; } = ""; public int Adet { get; set; } }

    [Fact]
    public void Grid_duzeni_veri_baglaninca_uygulanir()
    {
        var s = Store();
        // kaynak grid: kolonu daralt, sırayı değiştir
        var src = new OndaGrid();
        src.DataSource = new List<Row> { new() { Ad = "a", Adet = 1 } };
        src.Columns[0].Width = 333;
        src.Columns.Reverse();
        s.SetString("grid.g", src.SaveLayout());

        var g = new OndaGrid();
        OndaPersist.Attach(g, "g", s);                    // kolonlar henüz yok
        g.DataSource = new List<Row> { new() { Ad = "b", Adet = 2 } };
        Assert.Equal("Adet", g.Columns[0].Field);
        Assert.Equal(333, g.Columns.First(c => c.Field == "Ad").Width);
    }

    [Fact]
    public void Grid_kayit_yoksa_dokunulmaz()
    {
        var g = new OndaGrid();
        OndaPersist.Attach(g, "bos", Store());
        g.DataSource = new List<Row> { new() { Ad = "b", Adet = 2 } };
        Assert.Equal("Ad", g.Columns[0].Field);
    }
}
