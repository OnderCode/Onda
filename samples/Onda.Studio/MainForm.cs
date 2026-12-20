using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Windows.Forms.Design;

namespace Onda.Studio;

/// <summary>
/// Onda Tasarım Stüdyosu: Visual Studio'nun form tasarımcısıyla aynı altyapı (DesignSurface) üzerinde Onda'nın tasarımcı desteğini
/// gösterir. Soldan bileşen eklenir, akıllı etiketlerle (kontrolün sağ üstündeki ok) sınıftan kolon/form üretilir, sağda Özellikler
/// penceresi, "Kod" sekmesinde Visual Studio'nun .Designer.cs'e yazacağı kod canlı görünür.
/// </summary>
sealed class MainForm : OndaForm
{
    readonly OndaTreeView _toolbox = new() { Dock = DockStyle.Fill };
    readonly OndaTabs _tabs = new() { Dock = DockStyle.Fill };
    readonly OndaTabPage _designPage = new("Tasarım") { Icon = OndaIcons.Edit };
    readonly OndaTabPage _codePage = new("Kod (.Designer.cs)") { Icon = OndaIcons.Code };
    readonly OndaCodeEditor _code = new() { Dock = DockStyle.Fill, Language = OndaCodeLanguage.CSharp, ReadOnly = true };
    readonly PropertyGrid _props = new() { Dock = DockStyle.Fill, ToolbarVisible = true, HelpVisible = true };
    readonly OndaLabel _selection = new() { Style = OndaLabelStyle.Muted, AutoSize = false, Dock = DockStyle.Top, Height = 30 };
    readonly OndaToolbar _bar = new() { Dock = DockStyle.Top };
    readonly System.Windows.Forms.Timer _codeTimer = new() { Interval = 350 };

    DesignSurface? _surface;
    IDesignerHost? _host;
    int _cascade;

    public MainForm()
    {
        Text = "Onda Tasarım Stüdyosu";
        TitleIcon = OndaIcons.Edit;
        Size = new Size(1560, 960);
        MinimumSize = new Size(1240, 780);
        StartPosition = FormStartPosition.CenterScreen;

        _bar.AddButton("Yeni form", OndaIcons.Add, (_, _) => NewSurface(false));
        _bar.AddButton("Örnek ekran", OndaIcons.Lightbulb, (_, _) => NewSurface(true));
        _bar.Items.Add(new OndaToolbarSeparator());
        _bar.AddButton("Sil", OndaIcons.Delete, (_, _) => Invoke(StandardCommands.Delete));
        _bar.AddButton("Sola hizala", OndaIcons.ChevronLeft, (_, _) => Invoke(StandardCommands.AlignLeft));
        _bar.AddButton("Üste hizala", OndaIcons.ChevronUp, (_, _) => Invoke(StandardCommands.AlignTop));
        _bar.AddButton("Aynı boyut", OndaIcons.FullScreen, (_, _) => Invoke(StandardCommands.SizeToControl));
        _bar.Items.Add(new OndaToolbarSpacer());
        _bar.AddButton("Açık / koyu", OndaIcons.Lightbulb, (_, _) => OndaTheme.Toggle());
        _bar.AddButton("Kodu kopyala", OndaIcons.Copy, (_, _) => { Clipboard.SetText(_code.Text); OndaToast.Success("Kod panoya kopyalandı."); });

        BuildToolbox();
        _toolbox.NodeActivated += (_, e) => { if (e.Node.Tag is Type t) AddComponent(t); };

        var left = new OndaCard { Dock = DockStyle.Left, Width = 250, Title = "Bileşenler", Icon = OndaIcons.List, Padding = new Padding(8, 4, 8, 8) };
        left.Controls.Add(_toolbox);
        left.Controls.Add(new OndaLabel { Text = "Çift tıklayın: seçili kapsayıcıya eklenir.", Style = OndaLabelStyle.Muted, AutoSize = false, Dock = DockStyle.Bottom, Height = 40 });

        var right = new OndaCard { Dock = DockStyle.Right, Width = 380, Title = "Özellikler", Icon = OndaIcons.Settings, Padding = new Padding(8, 4, 8, 8) };
        right.Controls.Add(_props);
        right.Controls.Add(_selection);

        _codePage.Controls.Add(_code);
        _tabs.TabPages.Add(_designPage);
        _tabs.TabPages.Add(_codePage);
        _tabs.SelectedIndexChanged += (_, _) => { if (_tabs.SelectedTab == _codePage) RefreshCode(); };

        var center = new OndaPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
        center.Controls.Add(_tabs);

        Controls.Add(center);
        Controls.Add(right);
        Controls.Add(left);
        Controls.Add(_bar);

        _codeTimer.Tick += (_, _) => { _codeTimer.Stop(); if (_tabs.SelectedTab == _codePage) RefreshCode(); };
        StyleProperties();
        OndaTheme.Changed += (_, _) => StyleProperties();
    }

    void StyleProperties()
    {
        var c = OndaTheme.Colors;
        _props.BackColor = c.Surface;
        _props.ViewBackColor = c.Surface;
        _props.ViewForeColor = c.Text;
        _props.LineColor = c.SurfaceAlt;
        _props.CategoryForeColor = c.Text;
        _props.CategorySplitterColor = c.SurfaceAlt;
        _props.HelpBackColor = c.Surface;
        _props.HelpForeColor = c.Text;
        _props.ViewBorderColor = c.Border;
        _props.HelpBorderColor = c.Border;
        _props.CommandsBackColor = c.Surface;
        _props.CommandsForeColor = c.Text;
        _props.CommandsLinkColor = c.Primary;
        _props.CommandsActiveLinkColor = c.Primary;
        _props.CommandsDisabledLinkColor = c.TextMuted;
        _props.SelectedItemWithFocusBackColor = c.Primary;
        _props.SelectedItemWithFocusForeColor = Color.White;
        _props.Font = OndaTheme.Font;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // Ekran görüntüsü kipi: pencere ekran dışında açılır, kullanıcının çalışmasını bölmez
        if (Program.ShotsDir != null) { StartPosition = FormStartPosition.Manual; Location = new Point(-4000, 40); ShowInTaskbar = false; }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { NewSurface(true); }
        catch (Exception ex)
        {
            if (Program.ShotsDir != null) { Directory.CreateDirectory(Program.ShotsDir); File.WriteAllText(Path.Combine(Program.ShotsDir, "hata.txt"), ex.ToString()); }
            OndaToast.Error(ex.Message, "Örnek ekran kurulamadı");
        }
        if (Program.ShotsDir != null) _ = Shots(Program.ShotsDir);
    }

    // ---------------- Araç kutusu ----------------

    static readonly (string Group, Type[] Types)[] Groups =
    {
        ("Yerleşim", new[] { typeof(OndaFormLayout), typeof(OndaCard), typeof(OndaPanel) }),
        ("Veri", new[] { typeof(OndaGrid), typeof(OndaListView), typeof(OndaTreeView) }),
        ("Girişler", new[] { typeof(OndaTextBox), typeof(OndaNumericUpDown), typeof(OndaDatePicker), typeof(OndaTimePicker), typeof(OndaLookup), typeof(OndaTagBox) }),
        ("Seçim", new[] { typeof(OndaCheckBox), typeof(OndaSwitch), typeof(OndaRadio), typeof(OndaSegmented), typeof(OndaRating) }),
        ("Düğmeler ve metin", new[] { typeof(OndaButton), typeof(OndaSplitButton), typeof(OndaLabel), typeof(OndaBadge) }),
        ("Geri bildirim", new[] { typeof(OndaProgress), typeof(OndaEmptyState), typeof(OndaStatusFlow), typeof(OndaAvatar) }),
    };

    void BuildToolbox()
    {
        foreach (var (group, types) in Groups)
        {
            var g = new OndaTreeNode(group, OndaIcons.Folder) { Expanded = true };
            foreach (var t in types) g.Children.Add(new OndaTreeNode(t.Name.Substring(4), "", t));
            _toolbox.Nodes.Add(g);
        }
    }

    // ---------------- Tasarım yüzeyi ----------------

    void NewSurface(bool sample)
    {
        DisposeSurface();
        _cascade = 0;
        var surface = new StudioSurface();
        surface.BeginLoad(typeof(OndaForm));
        _surface = surface;
        _host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;

        var root = (Form)_host.RootComponent;
        root.Text = "Müşteri";
        root.Size = new Size(880, 640);

        var view = (Control)surface.View;
        view.Dock = DockStyle.Fill;
        _designPage.Controls.Add(view);

        var selection = (ISelectionService)surface.GetService(typeof(ISelectionService))!;
        selection.SelectionChanged += (_, _) => OnSelection(selection);
        var changes = (IComponentChangeService)surface.GetService(typeof(IComponentChangeService))!;
        changes.ComponentChanged += (_, _) => ScheduleCode();
        changes.ComponentAdded += (_, _) => ScheduleCode();
        changes.ComponentRemoved += (_, _) => ScheduleCode();

        if (sample) BuildSample();
        OnSelection(selection);
        RefreshCode();
    }

    void DisposeSurface()
    {
        if (_surface == null) return;
        _designPage.Controls.Clear();
        _props.SelectedObject = null;
        _surface.Dispose();
        _surface = null;
        _host = null;
    }

    void OnSelection(ISelectionService selection)
    {
        var selected = selection.GetSelectedComponents().Cast<object>().ToArray();
        _props.SelectedObjects = selected.Length > 0 ? selected : (_host != null ? new object[] { _host.RootComponent } : Array.Empty<object>());
        var first = selected.FirstOrDefault() as IComponent;
        _selection.Text = first?.Site is { } site ? $"{site.Name}  ·  {first.GetType().Name}" : "";
    }

    void Invoke(CommandID command) => (_surface?.GetService(typeof(IMenuCommandService)) as IMenuCommandService)?.GlobalInvoke(command);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_tabs.SelectedTab == _designPage && !_props.ContainsFocus)
        {
            switch (keyData)
            {
                case Keys.Delete: Invoke(StandardCommands.Delete); return true;
                case Keys.Left: Invoke(MenuCommands.KeyMoveLeft); return true;
                case Keys.Right: Invoke(MenuCommands.KeyMoveRight); return true;
                case Keys.Up: Invoke(MenuCommands.KeyMoveUp); return true;
                case Keys.Down: Invoke(MenuCommands.KeyMoveDown); return true;
                case Keys.Control | Keys.A: Invoke(StandardCommands.SelectAll); return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Bileşeni seçili kapsayıcıya (yoksa forma) ekler; tasarımcısının "yeni bileşen" kurulumunu çalıştırır.</summary>
    IComponent? AddComponent(Type type, Control? parent = null, Rectangle? bounds = null)
    {
        if (_host == null) return null;
        using var tx = _host.CreateTransaction("Ekle " + type.Name);
        var comp = _host.CreateComponent(type);
        if (_host.GetDesigner(comp) is IComponentInitializer init) init.InitializeNewComponent(null);
        if (comp is Control c)
        {
            parent ??= SelectedContainer() ?? (Control)_host.RootComponent;
            var changes = (IComponentChangeService)_host.GetService(typeof(IComponentChangeService))!;
            changes.OnComponentChanging(parent, TypeDescriptor.GetProperties(parent)["Controls"]);
            if (bounds is Rectangle b) c.Bounds = b;
            else if (parent is not OndaFormLayout)
            {
                c.Location = new Point(24 + _cascade * 24, 66 + _cascade * 24); // OndaForm başlık çubuğunun altı
                _cascade = (_cascade + 1) % 8;
            }
            parent.Controls.Add(c);
            c.BringToFront();
            changes.OnComponentChanged(parent, TypeDescriptor.GetProperties(parent)["Controls"], null, null);
        }
        tx.Commit();
        ((ISelectionService)_host.GetService(typeof(ISelectionService))!).SetSelectedComponents(new[] { comp }, SelectionTypes.Replace);
        return comp;
    }

    Control? SelectedContainer()
    {
        var sel = (ISelectionService?)_host?.GetService(typeof(ISelectionService));
        return sel?.PrimarySelection is Control c && _host!.GetDesigner(c) is ParentControlDesigner && !ReferenceEquals(c, _host.RootComponent) ? c : null;
    }

    /// <summary>Örnek ekran: sınıftan üretilmiş, BindingSource'a bağlı bir müşteri formu ve aynı sınıftan kolonları olan bir liste.</summary>
    void BuildSample()
    {
        if (_host == null) return;
        var root = (Control)_host.RootComponent;

        var card = (OndaCard)AddComponent(typeof(OndaCard), root, new Rectangle(16, 58, 400, 520))!;
        card.Title = "Müşteri kartı";
        card.Icon = OndaIcons.Contact;
        var layout = (OndaFormLayout)AddComponent(typeof(OndaFormLayout), card)!;
        layout.Dock = DockStyle.Fill;
        if (_host.GetDesigner(layout) is Onda.Design.OndaFormLayoutDesigner ld) ld.GenerateFields(typeof(Musteri), bind: true);

        var grid = (OndaGrid)AddComponent(typeof(OndaGrid), root, new Rectangle(432, 58, 430, 462))!;
        if (_host.GetDesigner(grid) is Onda.Design.OndaGridDesigner gd)
        {
            gd.DataSource = _host.Container.Components.OfType<BindingSource>().FirstOrDefault();
        }

        var save = (OndaButton)AddComponent(typeof(OndaButton), root, new Rectangle(712, 536, 150, 40))!;
        save.Text = "Kaydet";
        save.Icon = OndaIcons.Save;
        var cancel = (OndaButton)AddComponent(typeof(OndaButton), root, new Rectangle(552, 536, 150, 40))!;
        cancel.Text = "Vazgeç";
        cancel.Kind = OndaButtonKind.Secondary;

        ((ISelectionService)_host.GetService(typeof(ISelectionService))!).SetSelectedComponents(new[] { grid }, SelectionTypes.Replace);
    }

    // ---------------- Kod ----------------

    void ScheduleCode()
    {
        _codeTimer.Stop();
        _codeTimer.Start();
    }

    void RefreshCode()
    {
        if (_host == null) return;
        try { _code.Text = CodeGen.Generate(_host, "MusteriFormu"); }
        catch (Exception ex) { _code.Text = "// Kod üretilemedi: " + ex.Message; }
    }

    // ---------------- Ekran görüntüleri (--shots klasör) ----------------

    async Task Shots(string dir)
    {
        Directory.CreateDirectory(dir);
        await Task.Delay(800);
        Save(dir, "01-tasarim-acik");
        OpenSmartTag(_host?.Container.Components.OfType<OndaGrid>().FirstOrDefault());
        await Task.Delay(600);
        Save(dir, "02-akilli-etiket-grid");
        CloseSmartTag();
        OpenSmartTag(_host?.Container.Components.OfType<OndaFormLayout>().FirstOrDefault());
        await Task.Delay(600);
        Save(dir, "03-akilli-etiket-form");
        CloseSmartTag();
        _tabs.SelectedTab = _codePage;
        await Task.Delay(500);
        Save(dir, "04-kod");
        _tabs.SelectedTab = _designPage;
        OndaTheme.Toggle();
        await Task.Delay(700);
        Save(dir, "05-tasarim-koyu");
        OpenSmartTag(_host?.Container.Components.OfType<OndaGrid>().FirstOrDefault());
        await Task.Delay(600);
        Save(dir, "06-akilli-etiket-koyu");
        Close();
    }

    IComponent? _tagTarget;

    void OpenSmartTag(IComponent? c)
    {
        _tagTarget = c;
        if (c != null && _surface?.GetService(typeof(DesignerActionUIService)) is DesignerActionUIService ui) ui.ShowUI(c);
    }

    void CloseSmartTag()
    {
        if (_surface?.GetService(typeof(DesignerActionUIService)) is not DesignerActionUIService ui || _host == null) return;
        foreach (IComponent c in _host.Container.Components) ui.HideUI(c);
        _tagTarget = null;
    }

    // Ekran görüntüsü ekrandan değil pencerelerden alınır (PrintWindow): pencere ekran dışında da olsa, önünde başka uygulama da olsa
    // doğru çıkar. Bu uygulamanın görünür bütün üst pencereleri (akıllı etiket paneli, açılır listeler) ana pencerenin üstüne yerleştirilir.
    void Save(string dir, string name)
    {
        var main = Bounds;
        using var bmp = new Bitmap(main.Width, main.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            var windows = new List<IntPtr>();
            uint pid = (uint)Environment.ProcessId;
            Native.EnumWindows((h, _) =>
            {
                Native.GetWindowThreadProcessId(h, out var wp);
                if (wp == pid && Native.IsWindowVisible(h)) windows.Add(h);
                return true;
            }, IntPtr.Zero);
            windows.Reverse(); // z sırası: en alttaki önce çizilsin
            windows.Remove(Handle);
            windows.Insert(0, Handle);
            foreach (var h in windows)
            {
                Native.GetWindowRect(h, out var r);
                int w = r.Right - r.Left, hh = r.Bottom - r.Top;
                if (w <= 0 || hh <= 0) continue;
                var rect = new Rectangle(r.Left - main.Left, r.Top - main.Top, w, hh);
                if (!rect.IntersectsWith(new Rectangle(Point.Empty, main.Size)))
                {
                    // Ekran dışındaki pencerenin açılır paneli ekran kenarına kaydırılır: görüntüde akıllı etiketin olduğu yere koy
                    if (_tagTarget is not Control target || !target.IsHandleCreated) continue;
                    var tr = target.RectangleToScreen(target.ClientRectangle);
                    rect = new Rectangle(tr.Right - main.Left - w + 14, tr.Top - main.Top + 14, w, hh);
                }
                using var wb = new Bitmap(w, hh);
                using (var wg = Graphics.FromImage(wb))
                {
                    var dc = wg.GetHdc();
                    Native.PrintWindow(h, dc, 2); // PW_RENDERFULLCONTENT
                    wg.ReleaseHdc(dc);
                }
                g.DrawImage(wb, rect);
            }
        }
        bmp.Save(Path.Combine(dir, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
    }

}

/// <summary>Tasarım yüzeyi: ad verme, tür keşfi ve komut hizmetleri eklenmiş DesignSurface.</summary>
sealed class StudioSurface : DesignSurface
{
    public StudioSurface()
    {
        ServiceContainer.AddService(typeof(INameCreationService), new NameCreation());
        var types = new TypeServices();
        ServiceContainer.AddService(typeof(ITypeDiscoveryService), types);
        ServiceContainer.AddService(typeof(ITypeResolutionService), types);
        ServiceContainer.AddService(typeof(IMenuCommandService), new MenuCommandService(this));
        // Akıllı etiketler: Visual Studio bu iki hizmeti kendisi ekler; kendi tasarım yüzeyimizde biz ekliyoruz
        ServiceContainer.AddService(typeof(DesignerOptionService), new StudioOptions());
        ServiceContainer.AddService(typeof(IResourceService), new TrayResources());
        // (DesignerActionService kendini kaydeder; DesignerActionUIService'in kurucusu public değil)
        if (GetService(typeof(DesignerActionService)) == null) _ = new DesignerActionService(this);
        var ui = (DesignerActionUIService)Activator.CreateInstance(typeof(DesignerActionUIService),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { this }, null)!;
        if (GetService(typeof(DesignerActionUIService)) == null) ServiceContainer.AddService(typeof(DesignerActionUIService), ui);
    }
}

/// <summary>Tasarımcı seçenekleri: akıllı etiketler, hizalama çizgileri (Visual Studio'da varsayılan açık; DesignSurface'te kapalı gelir).</summary>
sealed class StudioOptions : WindowsFormsDesignerOptionService
{
    readonly DesignerOptions _options = new() { UseSmartTags = true, ObjectBoundSmartTagAutoShow = true, UseSnapLines = true, ShowGrid = false, SnapToGrid = false };
    public override DesignerOptions CompatibilityOptions => _options;
}

static class Native
{
    public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
    [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
    public struct RECT { public int Left, Top, Right, Bottom; }
}

/// <summary>Kaynak hizmeti: Visual Studio bileşen tepsisi konumunu (TrayLocation) .resx'e yazar; stüdyoda yok sayılır.</summary>
sealed class TrayResources : IResourceService
{
    public System.Resources.IResourceReader GetResourceReader(System.Globalization.CultureInfo info) => new Empty();
    public System.Resources.IResourceWriter GetResourceWriter(System.Globalization.CultureInfo info) => new Empty();

    sealed class Empty : System.Resources.IResourceReader, System.Resources.IResourceWriter
    {
        public void AddResource(string name, byte[]? value) { }
        public void AddResource(string name, object? value) { }
        public void AddResource(string name, string? value) { }
        public void Generate() { }
        public void Close() { }
        public void Dispose() { }
        public System.Collections.IDictionaryEnumerator GetEnumerator() => new System.Collections.Hashtable().GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
