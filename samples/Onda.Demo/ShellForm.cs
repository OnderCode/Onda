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

        var dash = new OndaMenuItem("Gösterge paneli", "", "dash");
        _menu.Items.Add(OndaMenuItem.Header("Genel"));
        _menu.Items.Add(dash);
        _menu.Items.Add(new OndaMenuItem("Müşteriler", "", "cust") { Badge = DemoData.Customers.Count(c => c.Status == "Riskli").ToString() });
        _menu.Items.Add(new OndaMenuItem("Ürünler ve stok", "\uE7B8", "prod"));
        _menu.Items.Add(OndaMenuItem.Header("Ekran yapı taşları"));
        _menu.Items.Add(new OndaMenuItem("Hazır liste ve form", "", "crud"));
        _menu.Items.Add(new OndaMenuItem("Sekmeler ve araçlar", "", "tabs"));
        _menu.Items.Add(new OndaMenuItem("Ağaç ve sihirbaz", "", "tree"));
        _menu.Items.Add(new OndaMenuItem("Komut paleti", "", "palette") { Badge = "Ctrl+K" });
        _menu.Items.Add(new OndaMenuItem("Faturalar (ana-detay)", "", "invoices"));
        _menu.Items.Add(new OndaMenuItem("Tarih aralığı", "", "range"));
        _menu.Items.Add(new OndaMenuItem("Sayı ve saat girişi", "", "numtime"));
        _menu.Items.Add(new OndaMenuItem("Belgeler", "", "docs"));
#if ONDA_PRO
        _menu.Items.Add(new OndaMenuItem("Randevu takvimi", "", "sched"));
        _menu.Items.Add(new OndaMenuItem("İş panosu", "", "kanban"));
        _menu.Items.Add(new OndaMenuItem("Satış analizi", "", "pivot"));
#endif
        _menu.Items.Add(new OndaMenuItem("Sürükle-bırak liste", "\uE8CB", "rowdrag"));
        _menu.Items.Add(new OndaMenuItem("Menü ve ipuçları", "\uE700", "menus"));
        _menu.Items.Add(new OndaMenuItem("Hareket ve geri bildirim", "\uE945", "motion"));
        _menu.Items.Add(OndaMenuItem.Header("Onda"));
        _menu.Items.Add(new OndaMenuItem("Bileşenler", "", "comp"));
        _menu.Items.Add(new OndaMenuItem("Görünüm", "", "look"));
        _menu.Items.Add(new OndaMenuItem("Onda hakkında", "", "about"));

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

    /// <summary>Menüden bir sayfayı seçer.</summary>
    public void ShowPage(string key)
    {
        var item = _menu.Items.FirstOrDefault(i => i.Tag as string == key);
        if (item != null) _menu.SelectedItem = item;
    }

    public T? Page<T>(string key) where T : PageBase => _pages.TryGetValue(key, out var p) ? p as T : null;

    void Navigate(string? key)
    {
        if (key == null) return;
        if (key == "about")
        {
            OndaMessageBox.Info(this,
                "Onda, WinForms için açık kaynaklı (MIT) modern bileşen çatısıdır.\n\n" +
                "Grid, Lookup, tarih seçici, akıllı giriş alanları, grafikler, tema motoru…\nHepsi tek bir DLL, sıfır bağımlılık.\n\n" +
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
                "range" => new RangePage(),
                "numtime" => new NumberTimePage(),
                "docs" => new DocumentsPage(),
                "rowdrag" => new RowDragPage(),
                "menus" => new MenusPage(),
                "motion" => new MotionPage(),
#if ONDA_PRO
                "sched" => new SchedulerPage(),
                "kanban" => new KanbanPage(),
                "pivot" => new PivotPage(),
                _ => new DashboardPage(),
#else
                _ => new CustomersPage(),
#endif
            };
            page.Visible = false;
            _pages[key] = page;
            _host.Controls.Add(page);
        }
        _host.SuspendLayout();
        foreach (var p in _pages.Values) p.Visible = p == page;
        _host.ResumeLayout();
        page.OnShown();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        if (Program.ShotsDir != null) { Screenshots.Run(this, Program.ShotsDir); return; }
        OndaToast.Show("Koyu tema için sol alttaki ay simgesine, menüyü daraltmak için logoya tıklayın.", OndaMessageKind.Info, "Onda'ya hoş geldiniz", 6000);
    }
}
