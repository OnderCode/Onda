using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Onda;

/// <summary><see cref="OndaApp.Error"/> olayının bilgisi.</summary>
public sealed class OndaAppErrorEventArgs : EventArgs
{
    /// <summary>Hata bilgisini oluşturur.</summary>
    public OndaAppErrorEventArgs(Exception exception) => Exception = exception;
    /// <summary>Yakalanmayan hata.</summary>
    public Exception Exception { get; }
    /// <summary>true yapılırsa Onda hata penceresini göstermez (hata günlüğe yine yazılır).</summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Uygulamanın açılışı: kültür, tek kopya denetimi, açılış ekranı, beklenmeyen hata penceresi ve günlüğü,
/// temanın ve pencere konumunun hatırlanması. <c>Program.Main</c> birkaç satıra iner:
/// <code>
/// [STAThread]
/// static int Main()
/// {
///     ApplicationConfiguration.Initialize();
///     var app = new OndaApp("Stok Takip") { Culture = new CultureInfo("tr-TR"), SingleInstance = true };
///     app.Startup = async durum => { durum.Report("Veritabanı hazırlanıyor…"); await Db.InitializeAsync(); };
///     return app.Run(shell => shell.AddPage&lt;TodayPage&gt;("Bugün", OndaIcons.Home));
/// }
/// </code>
/// </summary>
public sealed class OndaApp
{
    const int SplashDelayMs = 300;
    const long MaxLogBytes = 1024 * 1024;
    const string ThemeKey = "app.theme";

    readonly object _logGate = new();
    string _lastLogged = "";
    DateTime _lastLoggedAt;
    OndaSettingsStore? _settings;
    Form? _main;
    SynchronizationContext? _ui;
    int _uiThread;
    bool _errorOpen, _running;
    Mutex? _mutex;
    EventWaitHandle? _show;
    RegisteredWaitHandle? _showWait;
    (int Accent, int Radius, OndaDensity Density) _themeDefault;

    /// <summary>Hata penceresinin yerine geçer (testler): hata, devam edilebilir mi → programı kapat mı.</summary>
    internal Func<Exception, bool, bool>? ErrorDialog;

    /// <summary>Uygulamayı tanımlar.</summary>
    /// <param name="name">Görünen ad; ayar ve günlük klasörü de bu addan üretilir (<c>%LOCALAPPDATA%\&lt;ad&gt;</c>).</param>
    public OndaApp(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Uygulama adı boş.", nameof(name));
        Name = name;
    }

    /// <summary>Çalışan uygulama; <c>Run</c> dışında null.</summary>
    public static OndaApp? Current { get; private set; }

    /// <summary>Uygulamanın görünen adı.</summary>
    public string Name { get; }

    /// <summary>
    /// Ayar deposu; <see cref="OndaSettingsStore.Default"/> da bu olur. Varsayılan: <c>%LOCALAPPDATA%\&lt;ad&gt;\onda-settings.json</c>.
    /// Taşınabilir kurulum için <c>OndaSettingsStore.ForFile</c> ile başka bir yer verin; günlük de aynı klasöre yazılır.
    /// </summary>
    public OndaSettingsStore Settings
    {
        get => _settings ??= OndaSettingsStore.ForApp(Name);
        set { EnsureNotRunning(); _settings = value ?? throw new ArgumentNullException(nameof(value)); }
    }

    /// <summary>Hata günlüğünün tam yolu (ayar dosyasının yanındaki <c>hata.log</c>). 1 MB'ı geçince eskisi <c>hata.log.old</c> olur.</summary>
    public string LogFile => Path.Combine(Path.GetDirectoryName(Settings.Path)!, "hata.log");

    /// <summary>Bütün iş parçacıklarının kültürü; verilmezse Windows ayarı kullanılır.</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>
    /// true ise program ikinci kez açılmaz: açık olan pencere öne gelir. Aynı ayar dosyasını kullanan kopyalar "aynı program" sayılır.
    /// Varsayılan: false.
    /// </summary>
    public bool SingleInstance { get; set; }

    /// <summary>Ana pencerenin konumu, boyutu ve büyütülmüş durumu hatırlansın mı? Varsayılan: true.</summary>
    public bool RememberWindow { get; set; } = true;

    /// <summary>Kullanıcının seçtiği tema (açık/koyu, vurgu rengi, köşe, yoğunluk) hatırlansın mı? Varsayılan: true.</summary>
    public bool RememberTheme { get; set; } = true;

    /// <summary>
    /// Ana pencereden önce yapılacak iş (veritabanını hazırlamak gibi). Arayüz donmasın diye arka planda çalışır, içinde kontrollere dokunmayın.
    /// 0,3 saniyeden uzun sürerse açılış ekranı görünür; <c>Report</c> ile verilen metin orada yazar. Hata verirse program açılmaz.
    /// </summary>
    public Func<IProgress<string>, Task>? Startup { get; set; }

    /// <summary>Beklenmeyen hata olunca, hata penceresinden önce. Arka plan iş parçacığından da gelebilir.</summary>
    public event EventHandler<OndaAppErrorEventArgs>? Error;

    /// <summary>Program ikinci kez başlatılıp bu pencere öne getirilince (<see cref="SingleInstance"/>).</summary>
    public event EventHandler? Activated;

    void EnsureNotRunning() { if (_running) throw new InvalidOperationException("Bu ayar uygulama başlamadan önce verilmelidir."); }

    // ---------------- Çalıştırma ----------------

    /// <summary>Yan menülü bir <see cref="OndaShell"/> kurup çalıştırır; pencere kapanınca döner.</summary>
    /// <param name="build">Sayfaların ve komutların eklendiği yer.</param>
    /// <returns>Çıkış kodu: 0 normal, 1 açılış hatası.</returns>
    public int Run(Action<OndaShell> build)
    {
        if (build == null) throw new ArgumentNullException(nameof(build));
        return Run(() =>
        {
            var shell = new OndaShell { Text = Name };
            shell.SideMenu.Title = Name;
            try { shell.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? shell.Icon; }
            catch (Exception ex) when (ex is ArgumentException or IOException) { }   // ağ yolundan çalışıyor: varsayılan simge
            build(shell);
            return shell;
        });
    }

    /// <summary>Kendi ana pencerenizle çalıştırır; pencere, <see cref="Startup"/> bittikten sonra oluşturulur.</summary>
    /// <param name="createMainForm">Ana pencereyi oluşturan işlev.</param>
    /// <returns>Çıkış kodu: 0 normal, 1 açılış hatası.</returns>
    public int Run(Func<Form> createMainForm)
    {
        if (createMainForm == null) throw new ArgumentNullException(nameof(createMainForm));
        if (Current != null) throw new InvalidOperationException("Uygulama zaten çalışıyor.");

        if (Culture != null)
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture =
                CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Culture;

        InitializeWinForms();
        if (SingleInstance && !TryBecomeFirstInstance()) return 0;

        Current = this;
        _running = true;
        _uiThread = Environment.CurrentManagedThreadId;
        OndaSettingsStore.Default = Settings;
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        if (RememberTheme) { LoadTheme(); OndaTheme.Changed += OnThemeChanged; }
        try
        {
            using var context = new ApplicationContext();
            _ui = new WindowsFormsSynchronizationContext();
            int exitCode = 0;
            _ui.Post(async _ =>
            {
                if (await StartAsync(context, createMainForm)) return;
                exitCode = 1;
                context.ExitThread();
            }, null);
            Application.Run(context);
            return exitCode;
        }
        finally
        {
            OndaTheme.Changed -= OnThemeChanged;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            Application.ThreadException -= OnThreadException;
            _showWait?.Unregister(null);
            _show?.Dispose();
            if (_mutex != null) { _mutex.ReleaseMutex(); _mutex.Dispose(); }
            _showWait = null; _show = null; _mutex = null;
            (_ui as IDisposable)?.Dispose();
            _ui = null;
            _main = null;
            _running = false;
            Current = null;
        }
    }

    static void InitializeWinForms()
    {
        // ApplicationConfiguration.Initialize() çağrıldıysa bunlar bir şey değiştirmez
        Application.EnableVisualStyles();
        try { Application.SetCompatibleTextRenderingDefault(false); }
        catch (InvalidOperationException) { }      // daha önce pencere oluşturulmuş
        try { Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException, threadScope: true); }
        catch (InvalidOperationException) { }
    }

    /// <summary>Açılış işini yapar ve ana pencereyi gösterir; açılamadıysa false.</summary>
    async Task<bool> StartAsync(ApplicationContext context, Func<Form> create)
    {
        SplashForm? splash = null;
        try
        {
            if (Startup is { } startup)
            {
                string status = OndaStrings.Current.AppStarting;
                var progress = new Progress<string>(t => { status = t; if (splash is { IsDisposed: false }) splash.Status = t; });
                var work = Task.Run(() => startup(progress));
                if (await Task.WhenAny(work, Task.Delay(SplashDelayMs)) != work)
                {
                    splash = new SplashForm(Name, status);
                    splash.Show();
                }
                await work;
            }
            var main = create() ?? throw new InvalidOperationException("Ana pencere oluşturulamadı (null döndü).");
            if (RememberWindow) OndaPersist.Attach(main, "main", Settings);
            _main = main;
            context.MainForm = main;
            main.Show();
            splash?.Close();
            if (main.IsDisposed) return true;      // açılırken kendini kapattı
            main.Activate();
            return true;
        }
        catch (Exception ex)
        {
            splash?.Close();
            Handle(ex, canContinue: false);
            return false;
        }
    }

    // ---------------- Hatalar ----------------

    void OnThreadException(object sender, ThreadExceptionEventArgs e) => Report(e.Exception);

    void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e) => Log(e.Exception);

    void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        // Arka plan iş parçacığında yakalanmayan hata: süreç birazdan sonlanır, arayüz iş parçacığı beklenemez
        var ex = e.ExceptionObject as Exception ?? new InvalidOperationException(Convert.ToString(e.ExceptionObject, CultureInfo.InvariantCulture));
        Log(ex);
        if (Notify(ex)) return;
        if (ErrorDialog != null) { ErrorDialog(ex, false); return; }
        var s = OndaStrings.Current;
        MessageBox.Show(ex.Message + Environment.NewLine + Environment.NewLine + string.Format(s.AppLogFormat, LogFile), Name + " · " + s.AppErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    /// <summary>
    /// Yakaladığınız bir hatayı beklenmeyen hata gibi bildirir: günlüğe yazar ve hata penceresini gösterir. Her iş parçacığından çağrılabilir.
    /// </summary>
    public void Report(Exception exception)
    {
        if (exception == null) throw new ArgumentNullException(nameof(exception));
        if (_running && Environment.CurrentManagedThreadId != _uiThread) { _ui?.Post(_ => Report(exception), null); return; }
        Handle(exception, canContinue: true);
    }

    void Handle(Exception ex, bool canContinue)
    {
        Log(ex);
        if (Notify(ex)) return;
        if (_errorOpen) return;       // zamanlayıcıdan art arda gelen hata pencere yığmasın; günlükte duruyor
        _errorOpen = true;
        try
        {
            bool exit;
            if (ErrorDialog != null) exit = ErrorDialog(ex, canContinue);
            else
            {
                var owner = Form.ActiveForm ?? (_main is { IsDisposed: false, Visible: true } ? _main : null);
                using var f = new ErrorForm(Name, ex, LogFile, canContinue);
                f.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                exit = (owner == null ? f.ShowDialog() : f.ShowDialog(owner)) == DialogResult.Abort;
            }
            if (exit && canContinue) Application.Exit();
        }
        finally { _errorOpen = false; }
    }

    bool Notify(Exception ex)
    {
        var args = new OndaAppErrorEventArgs(ex);
        try { Error?.Invoke(this, args); }
        catch (Exception inner) { Log(inner); }
        return args.Handled;
    }

    /// <summary>
    /// Hatayı pencere göstermeden günlüğe yazar. Aynı hata art arda gelirse beş saniyede bir kez yazılır. Yazılamazsa sessizce geçilir.
    /// </summary>
    public void Log(Exception exception)
    {
        if (exception == null) throw new ArgumentNullException(nameof(exception));
        string text = exception.ToString();
        lock (_logGate)
        {
            var now = DateTime.UtcNow;
            if (text == _lastLogged && now - _lastLoggedAt < TimeSpan.FromSeconds(5)) return;
            _lastLogged = text;
            _lastLoggedAt = now;
            try
            {
                var file = LogFile;
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                if (File.Exists(file) && new FileInfo(file).Length > MaxLogBytes)
                {
                    File.Delete(file + ".old");
                    File.Move(file, file + ".old");
                }
                File.AppendAllText(file, Describe(exception) + Environment.NewLine + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Trace.WriteLine("Onda: günlük yazılamadı: " + ex.Message); }
        }
    }

    internal static string Describe(Exception ex) => string.Format(CultureInfo.InvariantCulture, "[{0:yyyy-MM-dd HH:mm:ss}] {1} · {2}{3}{4}",
        DateTime.Now, Application.ProductName + " " + Application.ProductVersion, Environment.OSVersion.VersionString, Environment.NewLine, ex);

    // ---------------- Tema ----------------

    // Yalnız kullanıcının değiştirdiği değerler saklanır: programın yeni sürümü varsayılan rengini değiştirebilsin
    void LoadTheme()
    {
        _themeDefault = (OndaTheme.Accent.ToArgb(), OndaTheme.Radius, OndaTheme.Density);
        if (Settings.GetObject(ThemeKey) is not { } d) return;
        if (d.TryGetValue("radius", out var r) && r is double radius) OndaTheme.Radius = (int)MathX.Clamp(radius, 0, 20);
        if (d.TryGetValue("density", out var y) && y is double density && Enum.IsDefined(typeof(OndaDensity), (int)density)) OndaTheme.Density = (OndaDensity)(int)density;
        Color? accent = d.TryGetValue("accent", out var a) && a is string hex && OndaThemeColor.TryParse(hex, out int rgb)
            ? Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255) : null;
        bool dark = d.TryGetValue("mode", out var m) ? m as string == "dark" : OndaTheme.Mode == OndaThemeMode.Dark;
        OndaTheme.Apply(dark ? OndaThemeMode.Dark : OndaThemeMode.Light, accent);
    }

    void OnThemeChanged(object? sender, EventArgs e)
    {
        var d = new Dictionary<string, object?> { ["mode"] = OndaTheme.Mode == OndaThemeMode.Dark ? "dark" : "light" };
        if (OndaTheme.Accent.ToArgb() != _themeDefault.Accent) d["accent"] = OndaThemeColor.ToHex(OndaTheme.Accent.ToArgb());
        if (OndaTheme.Radius != _themeDefault.Radius) d["radius"] = (double)OndaTheme.Radius;
        if (OndaTheme.Density != _themeDefault.Density) d["density"] = (double)(int)OndaTheme.Density;
        Settings.SetObject(ThemeKey, d);
    }

    // ---------------- Tek kopya ----------------

    internal bool TryBecomeFirstInstance()
    {
        // Oturum başına (Local\): aynı bilgisayardaki başka kullanıcı kendi kopyasını açabilir
        string id = @"Local\Onda.App." + Fnv(Settings.Path.ToUpperInvariant()).ToString("x16", CultureInfo.InvariantCulture);
        try
        {
            var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + ".show");
            var mutex = new Mutex(false, id);
            bool first;
            try { first = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { first = true; }      // önceki kopya çökmüş
            if (!first)
            {
                AllowSetForegroundWindow(-1);                       // öne gelme hakkı bizde; açık olan kopyaya devret
                show.Set();
                show.Dispose();
                mutex.Dispose();
                return false;
            }
            _mutex = mutex;
            _show = show;
            _showWait = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => _ui?.Post(_ => BringToFront(), null), null, Timeout.Infinite, false);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            // Açık olan kopya yönetici olarak çalışıyor: ona ulaşılamaz, sessizce kapanmak yerine söyle
            OndaMessageBox.Info(null, string.Format(OndaStrings.Current.AppAlreadyRunningFormat, Name), Name);
            return false;
        }
    }

    void BringToFront()
    {
        if (_main is not { IsDisposed: false, IsHandleCreated: true } main) return;      // daha açılıyor
        if (!main.Visible) main.Show();
        if (main.WindowState == FormWindowState.Minimized) ShowWindow(main.Handle, 9);   // SW_RESTORE: büyütülmüşse büyütülmüş döner
        SetForegroundWindow(GetLastActivePopup(main.Handle));                            // açık pencere varsa odak onda kalsın
        Activated?.Invoke(this, EventArgs.Empty);
    }

    static ulong Fnv(string s)
    {
        ulong h = 14695981039346656037;
        foreach (char c in s) h = unchecked((h ^ c) * 1099511628211);
        return h;
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);
    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int cmd);
}
