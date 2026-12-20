namespace Onda;

/// <summary>
/// Kullanıcının arayüz tercihlerini kendiliğinden saklayıp geri yükler: pencere konumu/boyutu, grid düzeni (kolon sırası, genişlik, sıralama),
/// bölücü konumu ve seçili sekme. Değerler <see cref="OndaSettingsStore"/>'da tutulur (varsayılan: <c>%LOCALAPPDATA%\&lt;Uygulama&gt;\onda-settings.json</c>).
/// <code>
/// public MainForm() { InitializeComponent(); OndaPersist.Attach(this, "main"); OndaPersist.Attach(grid, "main.grid"); }
/// </code>
/// <c>Attach</c>'i <c>InitializeComponent</c>'tan sonra çağırın. Anahtarlar tür başına ayrı yazılır; aynı anahtarı farklı kontrollerde kullanabilirsiniz.
/// </summary>
public static class OndaPersist
{
    // ---------------- Pencere ----------------

    /// <summary>Pencerenin konum, boyut ve büyütülmüş durumunu saklar/geri yükler (varsayılan depo).</summary>
    public static void Attach(Form form, string key) => Attach(form, key, OndaSettingsStore.Default);

    /// <summary>
    /// Pencerenin konum, boyut ve büyütülmüş durumunu saklar/geri yükler. Kayıtlı konum artık hiçbir ekranda görünmüyorsa
    /// (ekran çıkarıldı, çözünürlük düştü) pencere birincil ekrana ortalanır; boyut ekrana sığacak şekilde kısılır.
    /// Kayıt pencere kapanırken ve taşıma/boyutlandırma bitince yazılır.
    /// </summary>
    public static void Attach(Form form, string key, OndaSettingsStore store)
    {
        if (form == null) throw new ArgumentNullException(nameof(form));
        if (store == null) throw new ArgumentNullException(nameof(store));
        string k = "window." + key;

        var saved = store.GetObject(k);
        if (saved != null && TryRead(saved, out var bounds, out bool max))
        {
            var areas = new List<Rectangle>();
            foreach (var s in Screen.AllScreens) areas.Add(s.WorkingArea);
            var primary = Screen.PrimaryScreen?.WorkingArea ?? (areas.Count > 0 ? areas[0] : new Rectangle(0, 0, 1280, 720));
            var fit = FitToScreens(bounds, areas, primary, form.MinimumSize);
            form.StartPosition = FormStartPosition.Manual;
            form.Bounds = fit;
            if (max) form.WindowState = FormWindowState.Maximized;
        }

        void Save()
        {
            if (form.IsDisposed) return;
            var r = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            var d = new Dictionary<string, object?>
            {
                ["x"] = r.X, ["y"] = r.Y, ["w"] = r.Width, ["h"] = r.Height,
                ["max"] = form.WindowState == FormWindowState.Maximized,
            };
            store.SetObject(k, d);
        }

        form.ResizeEnd += (_, _) => Save();
        form.FormClosed += (_, _) => Save();
    }

    static bool TryRead(IDictionary<string, object?> d, out Rectangle bounds, out bool max)
    {
        bounds = default; max = false;
        if (!Num(d, "x", out int x) || !Num(d, "y", out int y) || !Num(d, "w", out int w) || !Num(d, "h", out int h)) return false;
        if (w < 1 || h < 1) return false;
        bounds = new Rectangle(x, y, w, h);
        max = d.TryGetValue("max", out var m) && m is bool b && b;
        return true;
    }

    static bool Num(IDictionary<string, object?> d, string key, out int value)
    {
        value = 0;
        if (d.TryGetValue(key, out var v) && v is double x && x >= int.MinValue && x <= int.MaxValue) { value = (int)x; return true; }
        return false;
    }

    /// <summary>
    /// Kayıtlı pencere dikdörtgenini ekranlara göre düzeltir. Başlık şeridi (üst 40 piksel) en az 100 piksel görünüyorsa konum korunur
    /// (boyut, o ekranın çalışma alanına sığacak şekilde kısılır); görünmüyorsa pencere <paramref name="primary"/> ekranına ortalanır.
    /// </summary>
    /// <param name="saved">Kayıtlı konum ve boyut (ekran koordinatı).</param>
    /// <param name="workAreas">Bütün ekranların çalışma alanları.</param>
    /// <param name="primary">Birincil ekranın çalışma alanı.</param>
    /// <param name="minimumSize">Pencerenin en küçük boyutu (boş olabilir).</param>
    public static Rectangle FitToScreens(Rectangle saved, IReadOnlyList<Rectangle> workAreas, Rectangle primary, Size minimumSize)
    {
        int w = Math.Max(saved.Width, Math.Max(minimumSize.Width, 120));
        int h = Math.Max(saved.Height, Math.Max(minimumSize.Height, 80));

        // başlık şeridi hangi ekranda en çok görünüyor?
        var strip = new Rectangle(saved.X, saved.Y, w, Math.Min(40, h));
        Rectangle best = Rectangle.Empty;
        long bestArea = 0;
        foreach (var a in workAreas)
        {
            var i = Rectangle.Intersect(a, strip);
            if (i.Width < Math.Min(100, w) || i.Height < Math.Min(20, strip.Height)) continue;
            long area = (long)i.Width * i.Height;
            if (area > bestArea) { bestArea = area; best = a; }
        }

        if (bestArea > 0)
        {
            int cw = Math.Min(w, Math.Max(best.Width, minimumSize.Width));
            int ch = Math.Min(h, Math.Max(best.Height, minimumSize.Height));
            int x = saved.X, y = saved.Y;
            // üst kenar çalışma alanının üstüne çıkmasın (başlık tutulamaz hâle gelir)
            if (y < best.Top) y = best.Top;
            if (y > best.Bottom - 40) y = best.Bottom - Math.Min(ch, 40);
            return new Rectangle(x, y, cw, ch);
        }

        int pw = Math.Min(w, Math.Max(primary.Width, minimumSize.Width));
        int ph = Math.Min(h, Math.Max(primary.Height, minimumSize.Height));
        return new Rectangle(primary.X + (primary.Width - pw) / 2, primary.Y + (primary.Height - ph) / 2, pw, ph);
    }

    // ---------------- Grid ----------------

    /// <summary>Grid düzenini (kolon sırası, genişlik, görünürlük, sıralama, sabit kolon) saklar/geri yükler (varsayılan depo).</summary>
    public static void Attach(OndaGrid grid, string key) => Attach(grid, key, OndaSettingsStore.Default);

    /// <summary>
    /// Grid düzenini <see cref="OndaGrid.SaveLayout"/>/<see cref="OndaGrid.LoadLayout"/> ile saklar/geri yükler. Kolonlar henüz yoksa
    /// (veri sonradan bağlanıyorsa) düzen ilk veri bağlanınca uygulanır. Kullanıcı düzeni değiştirince (<see cref="OndaGrid.LayoutChanged"/>) kısa bir bekleyişle kaydedilir.
    /// "Varsayılana dön" yine koddaki ilk düzene döner.
    /// </summary>
    public static void Attach(OndaGrid grid, string key, OndaSettingsStore store)
    {
        if (grid == null) throw new ArgumentNullException(nameof(grid));
        if (store == null) throw new ArgumentNullException(nameof(store));
        string k = "grid." + key;
        bool applied = false;

        void TryApply(bool markDefault)
        {
            if (applied) return;
            var text = store.GetString(k);
            if (string.IsNullOrEmpty(text)) { applied = true; return; }
            if (grid.Columns.Count == 0) return;
            applied = true;
            if (markDefault) grid.MarkDefaultLayout();
            grid.LoadLayout(text);
        }

        TryApply(true);
        if (!applied) grid.ViewChanged += (_, _) => TryApply(false);

        var wait = new Debounce(400);
        grid.LayoutChanged += (_, _) => wait.Schedule(() => store.SetString(k, grid.SaveLayout()));
        grid.Disposed += (_, _) => wait.Dispose(flush: true);
    }

    // ---------------- Bölücü ----------------

    /// <summary>Bölücü konumunu saklar/geri yükler (varsayılan depo).</summary>
    public static void Attach(OndaSplitContainer split, string key) => Attach(split, key, OndaSettingsStore.Default);

    /// <summary>Bölücü konumunu (<see cref="OndaSplitContainer.SplitterDistance"/>) saklar/geri yükler; sürükleme bitince kısa bir bekleyişle yazılır.</summary>
    public static void Attach(OndaSplitContainer split, string key, OndaSettingsStore store)
    {
        if (split == null) throw new ArgumentNullException(nameof(split));
        if (store == null) throw new ArgumentNullException(nameof(store));
        string k = "split." + key;
        int saved = store.GetInt(k, -1);
        if (saved >= 0) split.SplitterDistance = saved;

        var wait = new Debounce(300);
        split.SplitterMoved += (_, _) => wait.Schedule(() => store.SetInt(k, split.SplitterDistance));
        split.Disposed += (_, _) => wait.Dispose(flush: true);
    }

    // ---------------- Sekmeler ----------------

    /// <summary>Seçili sekmeyi saklar/geri yükler (varsayılan depo).</summary>
    public static void Attach(OndaTabs tabs, string key) => Attach(tabs, key, OndaSettingsStore.Default);

    /// <summary>
    /// Seçili sekmenin sırasını saklar/geri yükler. Sekmeler henüz eklenmediyse geri yükleme kontrol oluşturulunca yapılır
    /// (kayıt, geri yükleme bitmeden başlamaz; böylece ilk sekme kaydı ezmez).
    /// </summary>
    public static void Attach(OndaTabs tabs, string key, OndaSettingsStore store)
    {
        if (tabs == null) throw new ArgumentNullException(nameof(tabs));
        if (store == null) throw new ArgumentNullException(nameof(store));
        string k = "tabs." + key;
        bool ready = false;

        void Ready()
        {
            if (ready) return;
            ready = true;
            int i = store.GetInt(k, -1);
            if (i >= 0 && tabs.TabPages.Count > 0) tabs.SelectedIndex = i;
            tabs.SelectedIndexChanged += (_, _) => { if (tabs.SelectedIndex >= 0) store.SetInt(k, tabs.SelectedIndex); };
        }

        if (tabs.TabPages.Count > 0) Ready();
        else if (tabs.IsHandleCreated) Ready();
        else tabs.HandleCreated += (_, _) => Ready();
    }

    // ---------------- Yardımcı ----------------

    /// <summary>Art arda gelen çağrıları birleştirir: son çağrıdan <c>ms</c> sonra bir kez çalışır.</summary>
    sealed class Debounce
    {
        readonly System.Windows.Forms.Timer _timer;
        Action? _action;

        public Debounce(int ms)
        {
            _timer = new System.Windows.Forms.Timer { Interval = ms };
            _timer.Tick += (_, _) => Flush();
        }

        public void Schedule(Action action)
        {
            _action = action;
            _timer.Stop();
            _timer.Start();
        }

        void Flush()
        {
            _timer.Stop();
            var a = _action;
            _action = null;
            a?.Invoke();
        }

        public void Dispose(bool flush)
        {
            if (flush) Flush();
            _timer.Dispose();
        }
    }
}
