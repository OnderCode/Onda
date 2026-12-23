using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Uygulama katmanı: OndaPage yükleme sırası ve durumları, OndaShell gezinmesi, OndaApp açılışı ve günlüğü.</summary>
[Collection("Motion")]
public class OndaAppTests
{
    static void RunSta(Action body)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { body(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    /// <summary>async/await'in pencere iş parçacığına döndüğü bir ortamda çalıştırır.</summary>
    static void RunUi(Action body) => RunSta(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        body();
    });

    static void PumpUntil(Func<bool> done, int ms = 5000)
    {
        var end = Environment.TickCount + ms;
        while (!done() && Environment.TickCount - end < 0) { Application.DoEvents(); Thread.Sleep(5); }
        Assert.True(done(), "beklenen durum süresinde oluşmadı");
    }

    static Form Host(Control c)
    {
        var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), Size = new Size(900, 600) };
        f.Controls.Add(c);
        f.Show();
        return f;
    }

    class TestPage : OndaPage
    {
        public Func<CancellationToken, Task> Load = _ => Task.CompletedTask;
        public int Loads, Running, MaxRunning, Asked;
        public bool AllowLeave = true;
        public readonly List<object?> Shown = new();
        public Size Area;
        public int Px(int n) => Dpi(n);

        protected override async Task LoadAsync(CancellationToken ct)
        {
            Loads++;
            MaxRunning = Math.Max(MaxRunning, ++Running);
            try { await Load(ct); }
            finally { Running--; }
        }

        protected override bool ConfirmLeave() { if (!HasUnsavedChanges) return true; Asked++; return AllowLeave; }
        protected override void OnNavigatedTo(object? parameter) => Shown.Add(parameter);
        protected override void LayoutContent(Rectangle area) => Area = area.Size;
    }

    sealed class PageA : TestPage { }
    sealed class PageB : TestPage { }
    sealed class PageC : TestPage { }
    sealed class Broken : OndaPage { public Broken() => throw new InvalidOperationException("bozuk"); }

    // ---------------- OndaPage ----------------

    [Fact]
    public void Yenileme_istekleri_ust_uste_binmez_ve_tek_ek_yuklemede_birlesir() => RunUi(() =>
    {
        using var p = new TestPage();
        using var f = Host(p);
        var gate = new TaskCompletionSource<bool>();
        bool cancelled = false;
        p.Load = async ct => { await gate.Task; cancelled |= ct.IsCancellationRequested; };
        var first = p.ReloadAsync();
        var second = p.ReloadAsync();
        var third = p.ReloadAsync();
        Assert.Equal(1, p.Loads);
        Assert.False(p.Content.Visible);        // boş liste "kayıt yok" demesin
        gate.SetResult(true);
        PumpUntil(() => first.IsCompleted && second.IsCompleted && third.IsCompleted);
        Assert.Equal(2, p.Loads);
        Assert.Equal(1, p.MaxRunning);
        Assert.True(cancelled);
        Assert.True(p.Content.Visible);
        Assert.Equal(OndaPageState.Ready, p.State);
    });

    [Fact]
    public void Yuklemenin_icinden_gelen_yenileme_sonsuz_donguye_girmez() => RunUi(() =>
    {
        using var p = new TestPage();
        using var f = Host(p);
        p.Load = async _ => { await p.ReloadAsync(); await Task.Yield(); await p.ReloadAsync(); };
        var t = p.ReloadAsync();
        PumpUntil(() => t.IsCompleted);
        Assert.Equal(1, p.Loads);
        t = p.ReloadAsync();
        PumpUntil(() => t.IsCompleted);
        Assert.Equal(2, p.Loads);
    });

    [Fact]
    public void Ilk_yukleme_hatasi_ekranda_sonraki_hata_icerigi_silmez() => RunUi(() =>
    {
        using var p = new TestPage();
        using var f = Host(p);
        var errors = new List<string>();
        bool handle = false;
        p.LoadFailed += (_, e) => { errors.Add(e.Exception.Message); e.Handled = handle; };
        p.Load = _ => throw new InvalidOperationException("bağlantı yok");
        _ = p.ReloadAsync();
        Assert.Equal(OndaPageState.Error, p.State);
        Assert.False(p.Content.Visible);

        p.Load = _ => Task.CompletedTask;
        _ = p.ReloadAsync();
        Assert.Equal(OndaPageState.Ready, p.State);
        Assert.True(p.Content.Visible);

        handle = true;
        p.Load = _ => throw new InvalidOperationException("koptu");
        _ = p.ReloadAsync();
        Assert.Equal(OndaPageState.Ready, p.State);
        Assert.True(p.Content.Visible);
        Assert.Equal(new[] { "bağlantı yok", "koptu" }, errors);
    });

    [Fact]
    public void Bos_durum_sonraki_dolu_yuklemede_kalkar() => RunUi(() =>
    {
        using var p = new TestPage();
        using var f = Host(p);
        p.Load = _ => { p.ShowEmpty("Kayıt yok"); return Task.CompletedTask; };
        _ = p.ReloadAsync();
        Assert.Equal(OndaPageState.Empty, p.State);
        Assert.False(p.Content.Visible);
        p.Load = _ => Task.CompletedTask;
        _ = p.ReloadAsync();
        Assert.Equal(OndaPageState.Ready, p.State);
        Assert.True(p.Content.Visible);
    });

    [Fact]
    public void Yukleme_surerken_kapanan_sayfa_hata_vermez() => RunUi(() =>
    {
        var p = new TestPage();
        using var f = Host(p);
        var gate = new TaskCompletionSource<bool>();
        CancellationToken seen = default;
        p.Load = async ct => { seen = ct; await gate.Task; };
        var t = p.ReloadAsync();
        p.Dispose();
        Assert.True(seen.IsCancellationRequested);
        gate.SetResult(true);
        PumpUntil(() => t.IsCompleted);
        Assert.False(t.IsFaulted);
    });

    [Fact]
    public void Baslik_dugmeleri_saga_dizilir_rtl_de_yansir() => RunUi(() =>
    {
        using var p = new TestPage { Title = "Siparişler" };
        var a = new OndaButton { Text = "A", Width = 90 };
        var b = new OndaButton { Text = "B", Width = 90 };
        p.AddHeaderActions(a, b);
        using var f = Host(p);
        Assert.True(a.Right < b.Left);
        Assert.True(b.Right > p.Width - p.Px(40));
        Assert.Equal(p.Content.ClientSize, p.Area);
        int top = p.Content.Top;
        p.Subtitle = "3 kayıt";
        Assert.True(p.Content.Top > top);
        b.Visible = false;
        Assert.True(a.Right > p.Width - p.Px(40));
        p.RightToLeft = RightToLeft.Yes;
        Assert.True(a.Left < p.Px(40));
    });

    // ---------------- OndaShell ----------------

    static OndaShell Shell()
    {
        var s = new OndaShell { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), UsePalette = false };
        s.AddGroup("Günlük");
        s.AddPage<PageA>("A sayfası", "", Keys.F2);
        s.AddPage<PageB>("B sayfası", "", Keys.Control | Keys.D2);
        s.AddGroup("Yönetim");
        s.AddDetailPage<PageC>("Ayrıntı");
        return s;
    }

    static T Page<T>(OndaShell s) where T : Control => Assert.IsType<T>(s.CurrentPage);

    [Fact]
    public void Ilk_sayfa_acilir_sayfalar_ilk_gosterimde_olusur() => RunUi(() =>
    {
        using var s = Shell();
        Assert.All(s.Pages, e => Assert.Null(e.Page));
        s.Show();
        var a = Page<PageA>(s);
        Assert.Equal("A sayfası", a.Title);
        Assert.Null(s.Pages[1].Page);
        Assert.Equal(1, a.Loads);
        Assert.Equal("A sayfası", s.SideMenu.SelectedItem!.Text);
        Assert.Same(s, a.Shell);
    });

    [Fact]
    public void Gecmis_geri_ileri_ve_deger() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        Assert.False(s.CanGoBack);
        s.Navigate<PageB>();
        var c = s.Navigate<PageC>(7)!;
        Assert.Equal(7, c.Parameter);
        Assert.Equal("B sayfası", s.SideMenu.SelectedItem!.Text);     // ayrıntı sayfasında geldiği yer seçili kalır
        s.Navigate<PageC>(8);
        Assert.True(s.GoBack());
        Assert.Equal(7, c.Parameter);
        Assert.True(s.GoBack());
        Page<PageB>(s);
        Assert.True(s.CanGoForward);
        Assert.True(s.GoForward());
        Assert.Equal(7, Page<PageC>(s).Parameter);
        s.Navigate<PageA>();
        Assert.False(s.CanGoForward);
        Assert.Equal(new object?[] { 7, 8, 7, 7 }, c.Shown);
    });

    [Fact]
    public void Kaydedilmemis_degisiklik_gecisi_durdurur_menu_geri_doner() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        var a = Page<PageA>(s);
        a.HasUnsavedChanges = true;
        a.AllowLeave = false;
        s.SideMenu.SelectedItem = s.SideMenu.Items.Find(i => i.Text == "B sayfası");
        Assert.Same(a, s.CurrentPage);
        Assert.Equal("A sayfası", s.SideMenu.SelectedItem!.Text);
        Assert.Equal(1, a.Asked);
        Assert.Null(s.Pages[1].Page);

        a.AllowLeave = true;
        s.SideMenu.SelectedItem = s.SideMenu.Items.Find(i => i.Text == "B sayfası");
        Page<PageB>(s);
        Assert.False(a.HasUnsavedChanges);
    });

    [Fact]
    public void Vazgecilen_degisiklik_yeniden_yuklenir() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        var a = Page<PageA>(s);
        a.RefreshOnShow = false;
        s.Navigate<PageB>(); s.GoBack();
        Assert.Equal(1, a.Loads);
        a.HasUnsavedChanges = true;
        s.Navigate<PageB>(); s.GoBack();
        Assert.Equal(2, a.Loads);
    });

    [Fact]
    public void Kapanis_sorusunda_vazgecilirse_pencere_ve_isaret_kalir() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        var a = Page<PageA>(s);
        a.HasUnsavedChanges = true;
        a.AllowLeave = false;
        s.Close();
        Assert.True(s.Visible);
        a.AllowLeave = true;
        FormClosingEventHandler stop = (_, e) => e.Cancel = true;
        s.FormClosing += stop;
        s.Close();
        Assert.True(a.HasUnsavedChanges);
        s.FormClosing -= stop;
        s.Close();
        Assert.False(s.Visible);
    });

    [Fact]
    public void Gizli_sayfa_menuden_kisayoldan_ve_paletten_kalkar() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        Assert.Equal(new[] { "Günlük", "A sayfası", "B sayfası" }, s.SideMenu.Items.Select(i => i.Text));   // boş "Yönetim" başlığı çizilmez
        var b = s.Pages[1];
        Assert.True(s.HandleShortcut(Keys.Control | Keys.D2));
        Assert.True(s.HandleShortcut(Keys.F2));
        b.Visible = false;
        Assert.False(s.HandleShortcut(Keys.Control | Keys.D2));
        Assert.False(s.Navigate("PageB"));
        Assert.False(s.CanGoBack && s.GoBack() && s.Current == b);
        Assert.DoesNotContain(s.Palette.Commands, c => c.Text == "B sayfası");
        Assert.DoesNotContain(s.SideMenu.Items, i => i.Text == "B sayfası");
        b.Visible = true;
        b.Badge = "4";
        Assert.Equal("4", s.SideMenu.Items.Single(i => i.Text == "B sayfası").Badge);
    });

    [Fact]
    public void Olusturulamayan_sayfa_acik_sayfayi_ve_menuyu_bozmaz() => RunUi(() =>
    {
        using var s = Shell();
        s.AddPage<Broken>("Bozuk", "");
        s.Show();
        var a = Page<PageA>(s);
        a.HasUnsavedChanges = true;
        Assert.ThrowsAny<Exception>(() => s.SideMenu.SelectedItem = s.SideMenu.Items.Find(i => i.Text == "Bozuk"));
        Assert.Same(a, s.CurrentPage);
        Assert.True(a.HasUnsavedChanges);
        Assert.Equal(0, a.Asked);
        Assert.Equal("A sayfası", s.SideMenu.SelectedItem!.Text);
        Assert.False(s.CanGoBack);
    });

    [Fact]
    public void Komut_kisayolu_paleti_ve_menusu() => RunUi(() =>
    {
        using var s = Shell();
        int n = 0;
        s.AddCommand("Hakkında", () => n++, "", Keys.F1, inMenu: true);
        s.Palette.Commands.Add(new OndaCommand("Elle eklenen", () => { }));
        s.Show();
        Assert.True(s.HandleShortcut(Keys.F1));
        s.SideMenu.SelectedItem = s.SideMenu.Items.Find(i => i.Text == "Hakkında");
        Assert.Equal(2, n);
        Assert.Equal("A sayfası", s.SideMenu.SelectedItem!.Text);
        s.Pages[1].Visible = false;       // yeniden kurulunca elle eklenen komut kaybolmaz
        Assert.Equal(new[] { "A sayfası", "Hakkında", "Elle eklenen" }, s.Palette.Commands.Select(c => c.Text));
        Assert.Throws<ArgumentException>(() => s.AddPage<PageA>("Yine A", ""));
    });

    [Fact]
    public void Navigating_iptal_edilebilir_F5_yeniler() => RunUi(() =>
    {
        using var s = Shell();
        s.Show();
        var a = Page<PageA>(s);
        s.Navigating += (_, e) => e.Cancel = e.To.Key == "PageB";
        Assert.Null(s.Navigate<PageB>());
        Assert.Same(a, s.CurrentPage);
        Assert.True(s.HandleShortcut(Keys.F5));
        Assert.Equal(2, a.Loads);
    });

    // ---------------- OndaApp ----------------

    static string TempDir()
    {
        var d = Path.Combine(Path.GetTempPath(), "onda-app-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    static OndaApp App(string dir) => new("Sınama") { Settings = OndaSettingsStore.ForFile(Path.Combine(dir, "ayar.json")), RememberTheme = false };

    /// <summary>Genel durumu (varsayılan ayar deposu, kültür) testten sonra geri koyar.</summary>
    static void WithApp(Action<string> body)
    {
        var dir = TempDir();
        var store = OndaSettingsStore.Default;
        var (dc, du) = (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture);
        try { RunSta(() => body(dir)); }
        finally
        {
            OndaSettingsStore.Default = store;
            (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture) = (dc, du);
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Uygulama_acilis_isinden_sonra_pencereyi_acar() => WithApp(dir =>
    {
        var app = App(dir);
        app.Culture = CultureInfo.GetCultureInfo("tr-TR");
        var order = new List<string>();
        int ui = Environment.CurrentManagedThreadId, startThread = 0;
        app.Startup = async p => { startThread = Environment.CurrentManagedThreadId; p.Report("hazırlanıyor"); await Task.Delay(500); order.Add("açılış"); };
        int code = app.Run(s =>
        {
            order.Add("kabuk");
            Assert.Same(app, OndaApp.Current);
            Assert.Same(app.Settings, OndaSettingsStore.Default);
            Assert.Equal("tr-TR", CultureInfo.CurrentCulture.Name);
            Assert.Equal(ui, Environment.CurrentManagedThreadId);
            s.StartPosition = FormStartPosition.Manual;
            s.Location = new Point(-3000, -3000);
            s.AddPage<PageA>("A", "");
            s.Navigated += (_, _) => s.BeginInvoke(new Action(s.Close));
        });
        Assert.Equal(0, code);
        Assert.NotEqual(ui, startThread);
        Assert.Equal(new[] { "açılış", "kabuk" }, order);
        Assert.Null(OndaApp.Current);
        Assert.False(File.Exists(app.LogFile));
        Assert.Contains("main", File.ReadAllText(app.Settings.Path));       // pencere konumu saklandı
    });

    [Fact]
    public void Acilis_hatasi_bildirilir_cikis_kodu_1() => WithApp(dir =>
    {
        var app = App(dir);
        (Exception, bool)? shown = null;
        app.ErrorDialog = (ex, canContinue) => { shown = (ex, canContinue); return false; };
        app.Startup = _ => throw new InvalidOperationException("veritabanı açılamadı");
        Assert.Equal(1, app.Run(_ => Assert.Fail("pencere açılmamalı")));
        Assert.Equal("veritabanı açılamadı", shown!.Value.Item1.Message);
        Assert.False(shown.Value.Item2);
        Assert.Contains("veritabanı açılamadı", File.ReadAllText(app.LogFile));
    });

    [Fact]
    public void Arayuz_hatasi_yakalanir_program_surer() => WithApp(dir =>
    {
        var app = App(dir);
        var shown = new List<string>();
        app.ErrorDialog = (ex, _) => { shown.Add(ex.Message); return false; };
        int code = app.Run(() =>
        {
            var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
            f.Shown += async (_, _) =>
            {
                f.BeginInvoke(new Action(() => throw new InvalidOperationException("düğme hatası")));
                await Task.Delay(100);
                await Task.Run(() => app.Report(new InvalidOperationException("arka plandan")));
                await Task.Delay(100);
                f.Close();
            };
            return f;
        });
        Assert.Equal(0, code);
        Assert.Equal(2, shown.Count);
        Assert.Equal("arka plandan", shown[1]);
    });

    [Fact]
    public void Gunluk_tekrari_yazmaz_buyuyunce_dondurur()
    {
        var dir = TempDir();
        try
        {
            var app = App(dir);
            var ex = new InvalidOperationException("aynı");
            app.Log(ex); app.Log(ex);
            Assert.Single(File.ReadAllLines(app.LogFile), l => l.Contains("aynı"));
            File.WriteAllText(app.LogFile, new string('x', 1024 * 1024 + 10));
            app.Log(new InvalidOperationException("yeni"));
            Assert.True(new FileInfo(app.LogFile).Length < 10000);
            Assert.True(File.Exists(app.LogFile + ".old"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Ikinci_kopya_acilmaz_birinciyi_one_getirir()
    {
        var store = OndaSettingsStore.Default;
        var dir = TempDir();
        try
        {
            using var ready = new ManualResetEventSlim();
            using var activated = new ManualResetEventSlim();
            Form? main = null;
            var first = new Thread(() =>
            {
                var app = App(dir);
                app.SingleInstance = true;
                app.Activated += (_, _) => activated.Set();
                app.Run(() =>
                {
                    main = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
                    main.Shown += (_, _) => ready.Set();
                    return main;
                });
            });
            first.SetApartmentState(ApartmentState.STA);
            first.Start();
            Assert.True(ready.Wait(TimeSpan.FromSeconds(20)));
            // aynı süreçte ikinci "program": başka iş parçacığı aynı mutex'i alamaz
            RunSta(() => Assert.False(App(dir).TryBecomeFirstInstance()));
            Assert.True(activated.Wait(TimeSpan.FromSeconds(10)));
            main!.BeginInvoke(new Action(main.Close));
            Assert.True(first.Join(TimeSpan.FromSeconds(20)));
        }
        finally { OndaSettingsStore.Default = store; Directory.Delete(dir, true); }
    }

    [Fact]
    public void Tema_yalniz_degistirilen_degerlerle_hatirlanir()
    {
        var keep = OndaTheme.Export();
        try
        {
            WithApp(dir =>
            {
                int Run(Action<Form> shown)
                {
                    var app = App(dir);
                    app.RememberTheme = true;
                    return app.Run(() =>
                    {
                        var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000) };
                        f.Shown += (_, _) => { shown(f); f.Close(); };
                        return f;
                    });
                }
                OndaTheme.Apply(OndaThemeMode.Light, Color.FromArgb(10, 120, 200));
                Run(_ => OndaTheme.Apply(OndaThemeMode.Dark));
                // programın yeni sürümü varsayılan rengi değiştirdi: kullanıcı renk seçmediği için yeni renk gelir, koyu mod korunur
                OndaTheme.Apply(OndaThemeMode.Light, Color.FromArgb(200, 60, 20));
                (OndaThemeMode, Color)? seen = null;
                Run(_ => { seen = (OndaTheme.Mode, OndaTheme.Accent); OndaTheme.Apply(OndaThemeMode.Dark, Color.FromArgb(1, 2, 3)); });
                Assert.Equal((OndaThemeMode.Dark, Color.FromArgb(200, 60, 20)), seen);
                Run(_ => seen = (OndaTheme.Mode, OndaTheme.Accent));
                Assert.Equal((OndaThemeMode.Dark, Color.FromArgb(1, 2, 3)), seen);
            });
        }
        finally { OndaTheme.Apply(keep); }
    }
}
