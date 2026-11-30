using Onda;
using OndaApp.Pages;

namespace OndaApp;

/// <summary>Uygulama kabuğu: solda menü, sağda sayfalar. Yeni sayfa eklemek için menüye bir öğe ve <see cref="CreatePage"/> içine bir satır ekleyin.</summary>
sealed class MainForm : OndaForm
{
    readonly OndaSideMenu _menu = new()
    {
        Title = "OndaApp",
        Subtitle = "COMPANY_NAME",
        UserName = Environment.UserName,
        UserRole = "Kullanıcı",
    };
    readonly OndaPanel _host = new() { Dock = DockStyle.Fill };
    readonly Dictionary<string, Page> _pages = new();

    public MainForm()
    {
        Text = "OndaApp";
        Size = new Size(1280, 820);
        MinimumSize = new Size(1000, 680);
        StartPosition = FormStartPosition.CenterScreen;

        _menu.Items.Add(OndaMenuItem.Header("Genel"));
        _menu.Items.Add(new OndaMenuItem("Ana sayfa", "", "home"));
        _menu.Items.Add(OndaMenuItem.Header("Kayıtlar"));
        _menu.Items.Add(new OndaMenuItem("Müşteriler", "", "customers"));
        _menu.Items.Add(OndaMenuItem.Header("Uygulama"));
        _menu.Items.Add(new OndaMenuItem("Ayarlar", "", "settings"));

        Controls.Add(_host);   // önce Fill, sonra yan menü
        Controls.Add(_menu);
        _menu.SelectedChanged += (_, _) => Navigate(_menu.SelectedItem?.Tag as string);
        _menu.SelectedItem = _menu.Items.First(i => i.Tag as string == "home");

        // Yan menüdeki ay simgesiyle tema değişince tercihi sakla
        OndaTheme.Changed += OnThemeChanged;
    }

    /// <summary>Menüden bir sayfayı açar; <paramref name="newRecord"/> ise sayfada yeni kayıt penceresini de açar.</summary>
    public void ShowPage(string key, bool newRecord = false)
    {
        var item = _menu.Items.FirstOrDefault(i => i.Tag as string == key);
        if (item == null) return;
        _menu.SelectedItem = item;
        if (newRecord && _pages.TryGetValue(key, out var page) && page is CustomersPage customers)
            BeginInvoke(new Action(customers.NewRecord));
    }

    static Page CreatePage(string key) => key switch
    {
        "customers" => new CustomersPage(),
        "settings" => new SettingsPage(),
        _ => new HomePage(),
    };

    void Navigate(string? key)
    {
        if (key == null) return;
        if (!_pages.TryGetValue(key, out var page))
        {
            page = CreatePage(key);
            page.Visible = false;
            _pages[key] = page;
            _host.Controls.Add(page);
        }
        _host.SuspendLayout();
        foreach (var p in _pages.Values) p.Visible = p == page;
        _host.ResumeLayout();
        page.OnShown();
    }

    void OnThemeChanged(object? sender, EventArgs e) => AppSettings.SaveCurrent();

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        OndaTheme.Changed -= OnThemeChanged;
        base.OnFormClosed(e);
    }
}
