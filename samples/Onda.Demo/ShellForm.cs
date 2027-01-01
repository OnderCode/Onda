using Onda.Demo.Pages;

namespace Onda.Demo;

/// <summary>Demo kabuğu: yan menü + sayfalar. Bu uygulamada tek bir standart WinForms kontrolü kullanılmadı.</summary>
sealed class ShellForm : OndaForm
{
    readonly OndaSideMenu _menu = new()
    {
        Title = "Onda ERP",
        Subtitle = "Onda Ticaret A.Ş.",
        UserName = "Abdurrahman Önder",
        UserRole = "Sistem yöneticisi",
    };
    readonly OndaPanel _host = new() { Dock = DockStyle.Fill };
    readonly Dictionary<string, PageBase> _pages = new();

    public ShellForm()
    {
        Text = "Onda — WinForms için modern bileşen çatısı";
        TitleIcon = "";
        Size = new Size(1380, 900);
        MinimumSize = new Size(1220, 800);

        var dash = new OndaMenuItem("Gösterge paneli", "\uE80F", "dash");
        _menu.Items.Add(OndaMenuItem.Header("Örnek uygulama"));
        _menu.Items.Add(dash);
        _menu.Items.Add(new OndaMenuItem("Müşteriler", "\uE716", "cust") { Badge = DemoData.Customers.Count(c => c.Status == "Riskli").ToString() });
        _menu.Items.Add(new OndaMenuItem("Ürünler ve stok", "\uE7B8", "prod"));
        _menu.Items.Add(new OndaMenuItem("Faturalar (ana-detay)", "\uE8A5", "invoices"));
        _menu.Items.Add(new OndaMenuItem("Bant ve birleşik hücre", "\uF0E2", "bands") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Tablo geçmişi", "\uE81C", "rewind") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Hızlı bakış", "\uE7B3", "peek") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Nerede kalmıştım", "\uE72B", "trail") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Bu pencerede ara", "\uE721", "find") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Kayıt bağlantısı", "\uE71B", "link") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Resim olarak paylaş", "\uE72D", "postcard") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Yapışkan not", "\uE70B", "sticky") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Kaşe", "\uE8FB", "stamp") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Belgeler", "\uE7C3", "docs"));
        _menu.Items.Add(OndaMenuItem.Header("Veri girişi"));
        _menu.Items.Add(new OndaMenuItem("Hazır liste ve form", "\uE8FD", "crud"));
        _menu.Items.Add(new OndaMenuItem("Form yerleşimi", "\uE8A1", "formlayout") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Tarih aralığı", "\uE787", "range"));
        _menu.Items.Add(new OndaMenuItem("Sayı ve saat girişi", "\uE823", "numtime"));
        _menu.Items.Add(new OndaMenuItem("Etiket girişi", "\uE8EC", "tagbox"));
        _menu.Items.Add(new OndaMenuItem("Açılır bölümler", "\uE8C4", "accordion"));
        _menu.Items.Add(new OndaMenuItem("Adres girişi", "\uE81D", "address") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("İmza alanı", "\uE70F", "signature") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Yorum ve etiketleme", "\uE8F2", "mention") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Renk seçici", "\uE790", "color") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Zengin metin", "\uE8D2", "richtext") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("İçe aktarma", "\uE8B5", "import") { Badge = "Yeni" });
        _menu.Items.Add(OndaMenuItem.Header("Gezinme ve düzen"));
        _menu.Items.Add(new OndaMenuItem("Uygulama kabuğu", "\uE80F", "appshell") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Sekmeler ve araçlar", "\uE737", "tabs"));
        _menu.Items.Add(new OndaMenuItem("Ağaç ve sihirbaz", "\uE8B7", "tree"));
        _menu.Items.Add(new OndaMenuItem("Yan panel", "\uE8A0", "drawer"));
        _menu.Items.Add(new OndaMenuItem("Menü ve ipuçları", "\uE700", "menus"));
        _menu.Items.Add(new OndaMenuItem("Komut paleti", "\uE721", "palette") { Badge = "Ctrl+K" });
        _menu.Items.Add(new OndaMenuItem("Ürün turu", "\uE897", "tour") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Bildirim merkezi", "\uEA8F", "notify") { Badge = "Yeni" });
        _menu.Items.Add(OndaMenuItem.Header("Etkileşim"));
        _menu.Items.Add(new OndaMenuItem("Sürükle-bırak liste", "\uE8CB", "rowdrag"));
        _menu.Items.Add(new OndaMenuItem("Hareket ve geri bildirim", "\uE945", "motion"));
        _menu.Items.Add(new OndaMenuItem("Yapı taşları", "\uE77B", "prims"));
        _menu.Items.Add(new OndaMenuItem("Takvim ısı haritası", "\uE787", "heatmap") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Durum akışı", "\uE9D9", "flow") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Yazdırma ve önizleme", "\uE749", "print") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Sağdan sola", "", "rtl") { Badge = "Yeni" });
#if ONDA_PRO
        _menu.Items.Add(OndaMenuItem.Header("Onda Pro"));
        _menu.Items.Add(new OndaMenuItem("Randevu takvimi", "\uE163", "sched"));
        _menu.Items.Add(new OndaMenuItem("İş panosu", "\uF0E2", "kanban"));
        _menu.Items.Add(new OndaMenuItem("Satış analizi", "\uE9D2", "pivot"));
        _menu.Items.Add(new OndaMenuItem("Yönetici panosu", "\uE80A", "tiles"));
        _menu.Items.Add(new OndaMenuItem("Proje planı", "\uE7C4", "gantt"));
        _menu.Items.Add(new OndaMenuItem("Rapor tasarımcısı", "", "report") { Badge = "Yeni" });
#endif
        _menu.Items.Add(OndaMenuItem.Header("Geliştirici araçları"));
        _menu.Items.Add(new OndaMenuItem("Sunucu modu (1M satır)", "\uE968", "server") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Kaynak üretici", "\uE943", "generator") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Kod düzenleyici", "\uE70F", "code") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Geri al ve yinele", "\uE7A7", "undo") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Canlı bağlama", "\uE72C", "livebind") { Badge = "Yeni" });
        _menu.Items.Add(new OndaMenuItem("Tema düzenleyici", "\uE771", "themeedit") { Badge = "Yeni" });
        _menu.Items.Add(OndaMenuItem.Header("Onda"));
        _menu.Items.Add(new OndaMenuItem("Bileşenler", "", "comp"));
        _menu.Items.Add(new OndaMenuItem("Görünüm", "", "look"));
        _menu.Items.Add(new OndaMenuItem("English", "\uE774", "lang"));
        _menu.Items.Add(new OndaMenuItem("Onda hakkında", "", "about"));

        EnableTrail();
        EnableFind();
        OndaLink.Enable("ondademo"); // kayıt türleri OndaTrail ile ortak: müşteri bağlantısı kartı açar
        if (Program.Offscreen) { StartPosition = FormStartPosition.Manual; Location = new Point(-20000, -20000); ShowInTaskbar = false; }
        Controls.Add(_host);
        Controls.Add(_menu);
        _menu.SelectedChanged += (_, _) => Navigate(_menu.SelectedItem?.Tag as string);
#if ONDA_PRO
        _menu.SelectedItem = dash;
#else
        _menu.Items.Remove(dash); // gösterge paneli grafikleri Onda Pro'da
        _menu.SelectedItem = _menu.Items.First(i => i.Tag as string == "cust");
#endif
    }

    // Ctrl+Shift+Backspace: bütün sayfalarda son değiştirilen alana döner
    void EnableTrail()
    {
        OndaTrail.Enable();
        OndaTrail.Register("Müşteri", (Customer c) => c.Code, c => c.Name, CustomerEditForm.OpenCard);
        OndaTrail.Register("Ürün", (Product p) => p.Code, p => p.Name);
        // Sayfa geçişi bu forma özel: gizli sayfadaki alanı göstermek için sayfayı biz açarız
        OndaTrail.RevealRequested += (_, e) =>
        {
            if (e.Control.FindForm() is CustomerEditForm card) { card.Reveal(e.Control); return; }
            foreach (var (key, page) in _pages) if (page.Contains(e.Control)) { ShowPage(key); return; }
        };
    }

    // Ctrl+F: bütün pencerelerde alan ve değer arar
    static void EnableFind()
    {
        OndaFind.Enable();
        OndaFind.RevealRequested += (_, e) => (e.Control.FindForm() as CustomerEditForm)?.Reveal(e.Control);
    }

    /// <summary>Menüden bir sayfayı seçer.</summary>
    public void ShowPage(string key)
    {
        var item = _menu.Items.FirstOrDefault(i => i.Tag as string == key);
        if (item != null) _menu.SelectedItem = item;
    }

    /// <summary>Menüdeki sayfa anahtarları (başlıklar ve "hakkında" hariç).</summary>
    public IEnumerable<(string Key, string Text)> PageKeys =>
        _menu.Items.Where(i => i.Tag is string k && k is not ("about" or "lang")).Select(i => ((string)i.Tag!, i.Text)).ToList();

    public T? Page<T>(string key) where T : PageBase => _pages.TryGetValue(key, out var p) ? p as T : null;

    void Navigate(string? key)
    {
        if (key == null) return;
        if (key == "lang") { Program.SwitchLanguage(); return; }
        if (key == "about")
        {
            OndaMessageBox.Info(this,
                "Onda, WinForms için modern bileşen çatısıdır. Çekirdeği açık kaynak (MIT); takvim, kanban, pivot, pano ve Gantt Onda Pro'dadır.\n\n" +
                "Grid, Lookup, tarih seçici, akıllı giriş alanları, sekmeler, ağaç, yan panel, tema motoru…\nTek DLL, sıfır bağımlılık, .NET Framework 4.8'den .NET 10'a.\n\n" +
                "Abdurrahman Önder  •  ondercode.com", "Onda hakkında");
            return;
        }
        if (!_pages.TryGetValue(key, out var page))
        {
            page = key switch
            {
                "cust" => new CustomersPage(),
                "prod" => new ProductsPage(),
                "comp" => new ComponentsPage(),
                "look" => new AppearancePage(),
                "crud" => new CrudPage(),
                "tabs" => new TabsPage(),
                "tree" => new TreeWizardPage(),
                "palette" => new PalettePage(),
                "invoices" => new InvoicesPage(),
                "bands" => new BandsPage(),
                "rewind" => new RewindPage(),
                "peek" => new PeekPage(),
                "trail" => new TrailPage(),
                "find" => new FindPage(),
                "link" => new LinkPage(),
                "postcard" => new PostcardPage(),
                "sticky" => new StickyPage(),
                "stamp" => new StampPage(),
                "range" => new RangePage(),
                "numtime" => new NumberTimePage(),
                "docs" => new DocumentsPage(),
                "rowdrag" => new RowDragPage(),
                "menus" => new MenusPage(),
                "motion" => new MotionPage(),
                "prims" => new PrimitivesPage(),
                "tagbox" => new TagBoxPage(),
                "appshell" => new AppShellPage(),
                "drawer" => new DrawerPage(),
                "accordion" => new AccordionPage(),
                "address" => new AddressPage(),
                "signature" => new SignaturePage(),
                "tour" => new TourPage(),
                "notify" => new NotificationsPage(),
                "heatmap" => new HeatmapPage(),
                "mention" => new MentionPage(),
                "color" => new ColorPickerPage(),
                "richtext" => new RichTextPage(),
                "import" => new ImportPage(),
                "flow" => new StatusFlowPage(),
                "formlayout" => new FormLayoutPage(),
                "generator" => new GeneratorPage(),
                "server" => new ServerModePage(),
                "code" => new CodeEditorPage(),
                "undo" => new UndoPage(),
                "livebind" => new LiveBindingPage(),
                "themeedit" => new ThemeEditorPage(),
                "print" => new PrintPage(),
                "rtl" => new RtlPage(),
#if ONDA_PRO
                "sched" => new SchedulerPage(),
                "kanban" => new KanbanPage(),
                "pivot" => new PivotPage(),
                "tiles" => new TileDashboardPage(),
                "gantt" => new GanttPage(),
                "report" => new ReportDesignerPage(),
                _ => new DashboardPage(),
#else
                _ => new CustomersPage(),
#endif
            };
            page.Visible = false;
            _pages[key] = page;
            OndaTrail.SetRecord(page, _menu.Items.First(i => i.Tag as string == key).Text);
            _host.Controls.Add(page);
        }
        _host.SuspendLayout();
        foreach (var p in _pages.Values) p.Visible = p == page;
        _host.ResumeLayout();
        page.OnShown();
    }

    protected override bool ShowWithoutActivation => Program.Offscreen;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        if (Program.ShotsDir != null) { Screenshots.Run(this, Program.ShotsDir); return; }
        if (Program.TourDir != null) { Screenshots.Tour(this, Program.TourDir, Program.TourDocs); return; }
        OndaToast.Show("Koyu tema için sol alttaki ay simgesine, menüyü daraltmak için logoya tıklayın.", OndaMessageKind.Info, "Onda'ya hoş geldiniz", 6000);
    }
}
