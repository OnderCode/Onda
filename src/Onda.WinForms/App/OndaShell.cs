using System.ComponentModel;

namespace Onda;

/// <summary>Kabuktaki bir sayfanın kaydı: menü öğesi, kısayolu ve (ilk açılışta oluşturulan) sayfası.</summary>
public sealed class OndaShellEntry
{
    readonly OndaShell _shell;
    readonly Func<Control> _create;
    string _text;
    string? _badge;
    bool _visible = true, _inMenu = true;

    internal OndaShellEntry(OndaShell shell, string key, string text, string icon, string group, Keys shortcut, Func<Control> create)
    {
        _shell = shell;
        Key = key;
        _text = text;
        Icon = icon;
        Group = group;
        Shortcut = shortcut;
        _create = create;
        MenuItem = new OndaMenuItem(text, icon, this);
    }

    internal OndaMenuItem MenuItem { get; }

    /// <summary>Sayfanın anahtarı (<see cref="OndaShell.Navigate(string, object?)"/> ile açmak için).</summary>
    public string Key { get; }

    /// <summary>Simge (Segoe Fluent Icons glifi).</summary>
    public string Icon { get; }

    /// <summary>Sayfanın menüdeki grubu; grup yoksa boş.</summary>
    public string Group { get; }

    /// <summary>Sayfayı açan kısayol tuşu.</summary>
    public Keys Shortcut { get; }

    /// <summary>Menüde ve komut paletinde görünen ad.</summary>
    public string Text { get => _text; set { _text = value ?? ""; MenuItem.Text = _text; _shell.RebuildNavigation(); } }

    /// <summary>Menü öğesinin sağındaki sayaç ("12"); null ya da boşsa çizilmez.</summary>
    public string? Badge { get => _badge; set { _badge = value; MenuItem.Badge = value; _shell.SideMenu.Invalidate(); } }

    /// <summary>
    /// Sayfa kullanılabilir mi? false ise menüden, paletten ve kısayollardan kalkar, <c>Navigate</c> açmaz.
    /// Kullanıcının yetkisi olmayan sayfaları gizlemek içindir (asıl yetki denetimi iş katmanında kalmalıdır).
    /// </summary>
    public bool Visible { get => _visible; set { if (_visible == value) return; _visible = value; _shell.RebuildNavigation(); } }

    /// <summary>
    /// Menüde görünsün mü? Listeden açılan ayrıntı sayfaları için false verin: sayfa <c>Navigate</c> ile açılır ve başlığında geri düğmesi çıkar.
    /// </summary>
    public bool InMenu { get => _inMenu; set { if (_inMenu == value) return; _inMenu = value; _shell.RebuildNavigation(); } }

    /// <summary>Sayfanın kendisi; hiç açılmadıysa null.</summary>
    public Control? Page { get; private set; }

    internal Control GetOrCreate(out bool created)
    {
        created = Page == null || Page.IsDisposed;
        if (created) Page = _create() ?? throw new InvalidOperationException($"\"{Key}\" sayfası oluşturulamadı (null döndü).");
        return Page!;
    }

    internal void Discard() { Page?.Dispose(); Page = null; }

    /// <summary>Menüdeki ad.</summary>
    public override string ToString() => _text;
}

/// <summary><see cref="OndaShell.Navigating"/> olayının bilgisi; <see cref="CancelEventArgs.Cancel"/> geçişi durdurur.</summary>
public sealed class OndaNavigatingEventArgs : CancelEventArgs
{
    internal OndaNavigatingEventArgs(OndaShellEntry? from, OndaShellEntry to, object? parameter) { From = from; To = to; Parameter = parameter; }
    /// <summary>Açık sayfa; ilk açılışta null.</summary>
    public OndaShellEntry? From { get; }
    /// <summary>Geçilecek sayfa.</summary>
    public OndaShellEntry To { get; }
    /// <summary>Sayfaya verilen değer.</summary>
    public object? Parameter { get; }
}

/// <summary><see cref="OndaShell.Navigated"/> olayının bilgisi.</summary>
public sealed class OndaNavigatedEventArgs : EventArgs
{
    internal OndaNavigatedEventArgs(OndaShellEntry entry, object? parameter) { Entry = entry; Parameter = parameter; }
    /// <summary>Açılan sayfa.</summary>
    public OndaShellEntry Entry { get; }
    /// <summary>Sayfaya verilen değer.</summary>
    public object? Parameter { get; }
}

/// <summary>
/// Uygulama kabuğu: yan menü, sayfalar, geri/ileri geçmişi, kısayollar ve komut paleti (Ctrl+K).
/// Sayfalar ilk açılışta oluşturulur ve bellekte kalır. Alt+Sol / Alt+Sağ ve farenin yan tuşları geçmişte gezer, F5 açık sayfayı yeniler.
/// <code>
/// var shell = new OndaShell { Text = "Stok" };
/// shell.AddGroup("Günlük");
/// shell.AddPage&lt;TodayPage&gt;("Bugün", OndaIcons.Home);
/// shell.AddPage&lt;OrdersPage&gt;("Siparişler", OndaIcons.Document, Keys.F2);
/// shell.AddDetailPage&lt;OrderPage&gt;("Sipariş");          // shell.Navigate&lt;OrderPage&gt;(siparisNo)
/// </code>
/// </summary>
[DesignerCategory("Code")]
public class OndaShell : OndaForm
{
    const int MaxHistory = 50;

    readonly OndaPanel _host = new() { Dock = DockStyle.Fill };
    readonly List<object> _layout = new();                       // string: grup, OndaShellEntry, MenuCommand
    readonly List<OndaShellEntry> _entries = new();
    readonly List<OndaCommand> _commands = new();
    readonly HashSet<OndaCommand> _ownPalette = new();
    readonly List<(OndaShellEntry Entry, object? Parameter)> _history = new();
    int _pos = -1;
    string _group = "";
    OndaShellEntry? _current, _menuEntry;
    bool _syncing;

    sealed class MenuCommand
    {
        public MenuCommand(OndaCommand command) { Command = command; Item = new OndaMenuItem(command.Text, command.Icon, this); }
        public OndaCommand Command { get; }
        public OndaMenuItem Item { get; }
    }

    /// <summary>Boş bir kabuk oluşturur.</summary>
    public OndaShell()
    {
        Size = new Size(1280, 820);
        MinimumSize = new Size(960, 640);
        Controls.Add(_host);          // önce Fill, sonra yan menü
        Controls.Add(SideMenu);
        SideMenu.SelectedChanged += (_, _) => MenuSelected();
        SideMenu.MouseClick += MenuClicked;
    }

    // ---------------- Kurulum ----------------

    /// <summary>
    /// Yan menü: başlık, alt başlık ve kullanıcı kartı buradan ayarlanır. Öğeleri kabuk yönetir;
    /// <c>SideMenu.Items</c>'a elle eklemeyin, <see cref="AddPage{T}(string, string)"/> ve <see cref="AddCommand"/> kullanın.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaSideMenu SideMenu { get; } = new() { Subtitle = "" };

    /// <summary>Ctrl+K ile açılan komut paleti. Kayıt aramak için <see cref="OndaCommandPalette.Provider"/> verin.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaCommandPalette Palette { get; } = new();

    /// <summary>Ctrl+K komut paletini açsın mı? Pencere gösterilmeden önce ayarlayın.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool UsePalette { get; set; } = true;

    /// <summary>Ekleme sırasıyla bütün sayfalar.</summary>
    [Browsable(false)]
    public IReadOnlyList<OndaShellEntry> Pages => _entries;

    /// <summary>Menüye grup başlığı ekler; sonra eklenen sayfalar bu grupta görünür. Görünen sayfası olmayan başlık çizilmez.</summary>
    public void AddGroup(string text)
    {
        _group = text ?? "";
        _layout.Add(_group);
        RebuildNavigation();
    }

    /// <summary>Menüye sayfa ekler; anahtarı türün adıdır. Sayfa ilk açılışta oluşturulur.</summary>
    public OndaShellEntry AddPage<T>(string text, string icon) where T : Control, new() => AddPage<T>(text, icon, Keys.None);

    /// <summary>Menüye kısayol tuşu olan bir sayfa ekler (F2, Ctrl+1…); anahtarı türün adıdır.</summary>
    public OndaShellEntry AddPage<T>(string text, string icon, Keys shortcut) where T : Control, new()
        => AddPage(typeof(T).Name, text, icon, () => new T(), shortcut);

    /// <summary>Menüye sayfa ekler. Sayfa ilk açılışta <paramref name="create"/> ile oluşturulur (bağımlılık enjeksiyonu için uygundur).</summary>
    /// <param name="key">Benzersiz anahtar.</param>
    /// <param name="text">Menüdeki ad.</param>
    /// <param name="icon">Simge glifi.</param>
    /// <param name="create">Sayfayı oluşturan işlev; <see cref="OndaPage"/> ya da herhangi bir kontrol döndürebilir.</param>
    public OndaShellEntry AddPage(string key, string text, string icon, Func<Control> create) => AddPage(key, text, icon, create, Keys.None);

    /// <summary>Menüye kısayol tuşu olan bir sayfa ekler; sayfa ilk açılışta <paramref name="create"/> ile oluşturulur.</summary>
    /// <param name="key">Benzersiz anahtar.</param>
    /// <param name="text">Menüdeki ad.</param>
    /// <param name="icon">Simge glifi.</param>
    /// <param name="create">Sayfayı oluşturan işlev.</param>
    /// <param name="shortcut">Sayfayı açan tuş (F2, Ctrl+1…).</param>
    public OndaShellEntry AddPage(string key, string text, string icon, Func<Control> create, Keys shortcut)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentException("Sayfa anahtarı boş olamaz.", nameof(key));
        if (create == null) throw new ArgumentNullException(nameof(create));
        if (Find(key) != null) throw new ArgumentException($"\"{key}\" anahtarlı bir sayfa zaten var.", nameof(key));
        var e = new OndaShellEntry(this, key, text ?? "", icon ?? "", _group, shortcut, create);
        _entries.Add(e);
        _layout.Add(e);
        RebuildNavigation();
        return e;
    }

    /// <summary>
    /// Menüde görünmeyen ayrıntı sayfası ekler. <c>Navigate&lt;T&gt;(kayıtNo)</c> ile açılır; başlığında geri düğmesi çıkar, menüde geldiği sayfa seçili kalır.
    /// </summary>
    public OndaShellEntry AddDetailPage<T>(string text) where T : Control, new()
    {
        var e = AddPage<T>(text, "");
        e.InMenu = false;
        return e;
    }

    /// <summary>Komut ekler: kısayolu pencerenin her yerinde çalışır, komut paletinde görünür.</summary>
    /// <param name="text">Komutun adı ("Yeni sipariş").</param>
    /// <param name="execute">Çalışacak iş.</param>
    /// <param name="icon">Simge glifi.</param>
    /// <param name="shortcut">Kısayol tuşu.</param>
    /// <param name="inMenu">true ise yan menüde de görünür (ör. "Hakkında"); tıklanınca çalışır, sayfa değişmez.</param>
    public OndaCommand AddCommand(string text, Action execute, string icon = "", Keys shortcut = Keys.None, bool inMenu = false)
    {
        if (execute == null) throw new ArgumentNullException(nameof(execute));
        var c = new OndaCommand(text, execute, OndaStrings.Current.ShellCommandsGroup, icon) { Shortcut = shortcut };
        _commands.Add(c);
        if (inMenu) _layout.Add(new MenuCommand(c));
        RebuildNavigation();
        return c;
    }

    internal void RebuildNavigation()
    {
        _syncing = true;
        try
        {
            SideMenu.Items.Clear();
            string? header = null;
            foreach (var x in _layout)
            {
                if (x is string g) { header = g; continue; }
                var item = x is OndaShellEntry { Visible: true, InMenu: true } e ? e.MenuItem : x is MenuCommand m ? m.Item : null;
                if (item == null) continue;
                if (!string.IsNullOrEmpty(header)) SideMenu.Items.Add(OndaMenuItem.Header(header!));
                header = null;
                SideMenu.Items.Add(item);
            }
        }
        finally { _syncing = false; }
        SideMenu.Invalidate();

        Palette.Commands.RemoveAll(_ownPalette.Contains);
        _ownPalette.Clear();
        int i = 0;
        foreach (var e in _entries)
        {
            if (!e.Visible || !e.InMenu) continue;
            var c = new OndaCommand(e.Text, () => Navigate(e.Key), OndaStrings.Current.ShellPagesGroup, e.Icon) { Shortcut = e.Shortcut, Keywords = e.Group };
            _ownPalette.Add(c);
            Palette.Commands.Insert(i++, c);
        }
        foreach (var c in _commands) { _ownPalette.Add(c); Palette.Commands.Insert(i++, c); }
    }

    // ---------------- Gezinme ----------------

    /// <summary>Açık sayfanın kaydı; hiçbiri açık değilse null.</summary>
    [Browsable(false)]
    public OndaShellEntry? Current => _current;

    /// <summary>Açık sayfa.</summary>
    [Browsable(false)]
    public Control? CurrentPage => _current?.Page;

    /// <summary>Sayfa değişmeden önce; <c>Cancel</c> ile durdurulabilir.</summary>
    public event EventHandler<OndaNavigatingEventArgs>? Navigating;

    /// <summary>Sayfa değiştikten sonra, verisi yüklenmeden önce.</summary>
    public event EventHandler<OndaNavigatedEventArgs>? Navigated;

    /// <summary>Geçmişte önceki sayfa var mı?</summary>
    [Browsable(false)]
    public bool CanGoBack => Step(-1) >= 0;

    /// <summary>Geçmişte sonraki sayfa var mı?</summary>
    [Browsable(false)]
    public bool CanGoForward => Step(1) >= 0;

    OndaShellEntry? Find(string key) => _entries.Find(e => e.Key == key);

    /// <summary>
    /// Sayfayı açar. Açık sayfada kaydedilmemiş değişiklik varsa önce sorulur. Sayfa yoksa, gizliyse ya da kullanıcı vazgeçerse false döner.
    /// </summary>
    /// <param name="key">Sayfanın anahtarı.</param>
    public bool Navigate(string key) => Navigate(key, null);

    /// <summary>Sayfayı bir değerle açar (örneğin listeden seçilen kaydın numarası).</summary>
    /// <param name="key">Sayfanın anahtarı.</param>
    /// <param name="parameter">Sayfaya verilecek değer (<see cref="OndaPage.Parameter"/>).</param>
    public bool Navigate(string key, object? parameter) => Find(key) is { } e && Go(e, parameter);

    /// <summary>Türüyle eklenmiş sayfayı açar ve döndürür; açılamadıysa null.</summary>
    public T? Navigate<T>() where T : Control => Navigate<T>(null);

    /// <summary>Türüyle eklenmiş sayfayı bir değerle açar ve döndürür; açılamadıysa null.</summary>
    /// <param name="parameter">Sayfaya verilecek değer (<see cref="OndaPage.Parameter"/>).</param>
    public T? Navigate<T>(object? parameter) where T : Control
        => Navigate(typeof(T).Name, parameter) ? CurrentPage as T : null;

    /// <summary>Önceki sayfaya döner.</summary>
    public bool GoBack() => Travel(-1);

    /// <summary>Geri dönülen sayfadan ileri gider.</summary>
    public bool GoForward() => Travel(1);

    /// <summary>Açık sayfanın verisini yeniler (bir pencerede kayıt değiştikten sonra).</summary>
    public Task ReloadCurrentAsync() => CurrentPage is OndaPage p ? p.ReloadAsync() : Task.CompletedTask;

    int Step(int dir)
    {
        for (int i = _pos + dir; i >= 0 && i < _history.Count; i += dir)
            if (_history[i].Entry.Visible) return i;
        return -1;
    }

    bool Travel(int dir)
    {
        int i = Step(dir);
        if (i < 0) return false;
        var (e, p) = _history[i];
        return Go(e, p, historyIndex: i);
    }

    bool Go(OndaShellEntry entry, object? parameter, bool fromMenu = false, int historyIndex = -1)
    {
        if (!entry.Visible) return false;
        if (entry == _current && historyIndex < 0 && Equals(_history[_pos].Parameter, parameter))
        {
            if (!fromMenu) FocusPage(entry.Page!);
            return true;
        }

        var args = new OndaNavigatingEventArgs(_current, entry, parameter);
        Navigating?.Invoke(this, args);
        if (args.Cancel) return false;
        var old = _current;
        // önce sayfa oluşsun: yapıcısı hata verirse açık sayfa ve değişiklikleri yerinde kalır
        var page = entry.GetOrCreate(out bool created);
        if (old?.Page is OndaPage leaving && !leaving.TryLeave()) { if (created) entry.Discard(); return false; }

        if (created)
        {
            if (page is OndaPage { Title.Length: 0 } p) p.Title = entry.Text;
            page.Visible = false;
            page.Dock = DockStyle.Fill;
            _host.Controls.Add(page);
        }

        if (historyIndex >= 0) _pos = historyIndex;
        else
        {
            if (_pos + 1 < _history.Count) _history.RemoveRange(_pos + 1, _history.Count - _pos - 1);
            _history.Add((entry, parameter));
            if (_history.Count > MaxHistory) _history.RemoveAt(0);
            _pos = _history.Count - 1;
        }
        _current = entry;
        if (entry.InMenu) _menuEntry = entry;
        SyncMenu();

        if (old?.Page is { IsDisposed: false } oldPage && oldPage != page)
        {
            _host.SuspendLayout();
            page.Visible = true;
            page.BringToFront();
            // odak eski sayfadaysa WinForms gizlerken menüye atar; önce yeni sayfaya geçsin
            if (!fromMenu) FocusPage(page);
            oldPage.Visible = false;
            _host.ResumeLayout();
            (oldPage as OndaPage)?.NavigateAway();
        }
        else
        {
            page.Visible = true;
            page.BringToFront();
            if (!fromMenu) FocusPage(page);
        }

        Navigated?.Invoke(this, new OndaNavigatedEventArgs(entry, parameter));
        if (_current == entry && page is OndaPage shown) shown.NavigateTo(parameter, !entry.InMenu && CanGoBack);
        return true;
    }

    static void FocusPage(Control page)
    {
        if (page is OndaPage p) p.FocusFirst();
        else if (!page.ContainsFocus) page.SelectNextControl(null, true, true, true, false);
    }

    void SyncMenu()
    {
        _syncing = true;
        try { SideMenu.SelectedItem = _menuEntry is { Visible: true, InMenu: true } e ? e.MenuItem : null; }
        finally { _syncing = false; }
    }

    void MenuSelected()
    {
        if (_syncing) return;
        switch (SideMenu.SelectedItem?.Tag)
        {
            case MenuCommand m:
                SyncMenu();
                m.Command.Execute?.Invoke();
                break;
            case OndaShellEntry e:
                bool ok = false;
                try { ok = Go(e, null, fromMenu: true); }
                finally { if (!ok) SyncMenu(); }      // vazgeçildi ya da sayfa oluşturulamadı: seçim açık sayfada kalsın
                break;
        }
    }

    // Ayrıntı sayfasındayken menüde seçili görünen sayfaya tıklamak da oraya döndürür (seçim değişmediği için olay gelmez)
    void MenuClicked(object? s, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _current == null || _current == _menuEntry) return;
        int i = SideMenu.HitTestItem(SideMenu.RightToLeft == RightToLeft.Yes ? new Point(SideMenu.Width - 1 - e.X, e.Y) : e.Location);
        if (i >= 0 && SideMenu.Items[i] == SideMenu.SelectedItem && SideMenu.Items[i].Tag is OndaShellEntry entry) Go(entry, null, fromMenu: true);
    }

    // ---------------- Pencere ----------------

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (UsePalette) Palette.Attach(this);
        // hiçbir sayfa açılmadıysa menünün ilk sayfası
        if (_current == null && _entries.Find(x => x.Visible && x.InMenu) is { } first) Go(first, null);
    }

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        SideMenu.Dock = RightToLeft == RightToLeft.Yes ? DockStyle.Right : DockStyle.Left;
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => base.ProcessCmdKey(ref msg, keyData) || HandleShortcut(keyData);

    internal bool HandleShortcut(Keys key)
    {
        if (key == Keys.None) return false;
        foreach (var c in _commands)
            if (c.Shortcut == key) { c.Execute?.Invoke(); return true; }
        foreach (var e in _entries)
            if (e.Shortcut == key && e.Visible) { Go(e, null); return true; }
        switch (key)
        {
            case Keys.Alt | Keys.Left: return GoBack();
            case Keys.Alt | Keys.Right: return GoForward();
            case Keys.F5 when CurrentPage is OndaPage p: _ = p.ReloadAsync(); return true;
        }
        return false;
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        const int WM_APPCOMMAND = 0x319;
        if (m.Msg == WM_APPCOMMAND)
        {
            // farenin yan tuşları ve klavyedeki geri/ileri tuşları (1: geri, 2: ileri)
            int cmd = (int)(((long)m.LParam >> 16) & 0xFFF);
            if (cmd == 1 && GoBack() || cmd == 2 && GoForward()) { m.Result = (IntPtr)1; return; }
        }
        base.WndProc(ref m);
    }

    /// <inheritdoc />
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!e.Cancel && e.CloseReason != CloseReason.TaskManagerClosing)
            foreach (var entry in _entries)
                if (entry.Page is OndaPage { IsDisposed: false } p && !p.CanClose()) { e.Cancel = true; break; }
        base.OnFormClosing(e);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) Palette.Detach();
        base.Dispose(disposing);
    }
}
