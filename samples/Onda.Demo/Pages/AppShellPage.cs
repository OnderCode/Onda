namespace Onda.Demo.Pages;

/// <summary>OndaApp, OndaShell ve OndaPage: solda canlı bir OndaPage'in durumları, sağda bütün kabuğu ayrı pencerede açan kart.</summary>
sealed class AppShellPage : PageBase
{
    readonly OndaButton _load = new() { Text = "Yavaş yükle", Icon = OndaIcons.Clock, Kind = OndaButtonKind.Outline, Width = 140 };
    readonly OndaButton _refresh = new() { Text = "Yenile", Icon = OndaIcons.Refresh, Kind = OndaButtonKind.Outline, Width = 110 };
    readonly OndaButton _empty = new() { Text = "Boş", Icon = OndaIcons.Package, Kind = OndaButtonKind.Outline, Width = 90 };
    readonly OndaButton _error = new() { Text = "Hata", Icon = OndaIcons.Error, Kind = OndaButtonKind.Outline, Width = 95 };
    readonly OndaPanel _frame = new();
    OndaPage _live = null!;

    readonly OndaCard _card = new() { Title = "Bütün uygulama", Icon = OndaIcons.Home };
    readonly OndaLabel _text = new()
    {
        AutoSize = false,
        Style = OndaLabelStyle.Muted,
        Text = "Menü, sayfa geçişi, geri/ileri, kısayollar ve Ctrl+K paleti kabuktan gelir.\n\n" +
               "Pencerede deneyin:\n" +
               "•  F2, F3: sayfalar arası geçiş\n" +
               "•  Siparişe çift tık: ayrıntı sayfası\n" +
               "•  Alt+Sol, farenin yan tuşu: geri\n" +
               "•  Ayrıntıda bir alanı değiştirip çıkın: sorar\n" +
               "•  F5: açık sayfayı yeniler\n" +
               "•  Ctrl+N: yeni sipariş",
    };
    readonly OndaButton _open = new() { Text = "Örnek uygulamayı aç", Icon = OndaIcons.FullScreen };

    public AppShellPage() : base("Uygulama kabuğu", "OndaApp açılışı, OndaShell menü ve gezinmeyi, OndaPage yükleme, boş ve hata durumlarını üstlenir.")
    {
        _load.Click += (_, _) => Live(p => p.Delay = 1800);
        _refresh.Click += (_, _) => { if (_live is LivePage p) { p.Fail = p.Empty = false; p.Delay = 900; _ = p.ReloadAsync(); } };
        _empty.Click += (_, _) => Live(p => p.Empty = true);
        _error.Click += (_, _) => Live(p => p.Fail = true);
        _open.Click += (_, _) => OpenSample();
        _card.Controls.Add(_text);
        _card.Controls.Add(_open);
        Controls.AddRange(new Control[] { _load, _refresh, _empty, _error, _frame, _card });
        Live(_ => { });
    }

    /// <summary>Örnek kabuğu açar (ekran turu da kullanır).</summary>
    public OndaShell OpenSample()
    {
        var shell = SampleShell.Create();
        shell.Show(FindForm());
        return shell;
    }

    /// <summary>Ekran turu: canlı sayfayı bir duruma getirir.</summary>
    public void DemoState(string state)
    {
        if (state == "yukleniyor") Live(p => p.Delay = 5000);
        else if (state == "hata") Live(p => p.Fail = true);
        else if (state == "bos") Live(p => p.Empty = true);
        else Live(_ => { });
    }

    void Live(Action<LivePage> setup)
    {
        _live?.Dispose();
        var p = new LivePage();
        setup(p);
        _live = p;
        _frame.Controls.Add(p);
        _ = p.ReloadAsync();
    }

    protected override void LayoutPage(Rectangle r)
    {
        int x = r.X;
        foreach (var b in new[] { _load, _refresh, _empty, _error }) { b.Location = new Point(x, r.Y); x += b.Width + 10; }
        int side = Math.Min(380, r.Width / 3), y = r.Y + 52;
        _frame.SetBounds(r.X, y, r.Width - side - Gap, r.Bottom - y);
        _card.SetBounds(_frame.Right + Gap, y, side, 380);
        _open.SetBounds(18, _card.Height - _open.Height - 18, side - 36, _open.Height);
        _text.SetBounds(18, _card.ContentTop, side - 36, _open.Top - _card.ContentTop - 10);
    }

    /// <summary>Tek başına (kabuksuz) kullanılan bir OndaPage.</summary>
    sealed class LivePage : OndaPage
    {
        public int Delay;
        public bool Empty, Fail;
        readonly OndaGrid _grid = new() { Dock = DockStyle.Fill, ShowFooter = false };

        public LivePage()
        {
            Title = "Müşteriler";
            ContentMargin = 20;
            var add = new OndaButton { Text = "Yeni", Icon = OndaIcons.Add, Width = 90 };
            add.Click += (_, _) => OndaToast.Info("Başlıktaki düğmeler AddHeaderActions ile eklenir.");
            AddHeaderActions(add);
            _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 200) { Fill = true });
            _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 120));
            _grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 130, OndaColumnKind.Money));
            Content.Controls.Add(_grid);
        }

        protected override async Task LoadAsync(CancellationToken cancellationToken)
        {
            if (Delay > 0) await Task.Delay(Delay, cancellationToken);
            if (Fail) throw new InvalidOperationException("Sunucuya ulaşılamadı. Bağlantınızı denetleyip yeniden deneyin.");
            if (Empty)
            {
                ShowEmpty("Henüz müşteri yok", "İlk müşterinizi ekleyince burada listelenir.", "Müşteri ekle", () => { Empty = false; _ = ReloadAsync(); }, OndaIcons.People);
                return;
            }
            _grid.DataSource = DemoData.Customers.Take(40).ToList();
            Subtitle = "40 müşteri";
        }
    }
}

/// <summary>Demo'nun örnek uygulaması: OndaShell ile üç sayfa ve bir ayrıntı sayfası.</summary>
static class SampleShell
{
    public sealed class Order
    {
        public int No { get; set; }
        public string Customer { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime Due { get; set; }
        public decimal Total { get; set; }
        public string Note { get; set; } = "";
    }

    static readonly string[] Statuses = { "Hazırlanıyor", "Yolda", "Teslim edildi" };
    static readonly List<Order> Orders = DemoData.Customers.Take(30).Select((c, i) => new Order
    {
        No = 1041 + i, Customer = c.Name, Status = Statuses[i % 3], Due = DateTime.Today.AddDays(i % 9 - 2), Total = 850 + i * 317 % 9000,
    }).ToList();

    public static OndaShell Create()
    {
        var shell = new OndaShell { Text = "Sipariş Takip", Size = new Size(1180, 760), StartPosition = FormStartPosition.CenterParent };
        shell.SideMenu.Title = "Sipariş Takip";
        shell.SideMenu.Subtitle = "Örnek uygulama";
        shell.AddGroup("Günlük");
        shell.AddPage<TodayPage>("Bugün", OndaIcons.Home, Keys.F2);
        shell.AddPage<OrdersPage>("Siparişler", OndaIcons.Cart, Keys.F3).Badge = Orders.Count(o => o.Status != "Teslim edildi").ToString();
        shell.AddDetailPage<OrderPage>("Sipariş");
        shell.AddGroup("Yönetim");
        shell.AddPage<ReportPage>("Raporlar", OndaIcons.Document, Keys.F4);
        shell.AddCommand("Yeni sipariş", () => shell.Navigate<OrdersPage>()?.NewOrder(), OndaIcons.Add, Keys.Control | Keys.N);
        return shell;
    }

    static OndaGrid OrderGrid()
    {
        var g = new OndaGrid { Dock = DockStyle.Fill };
        g.Columns.Add(new OndaGridColumn("No", "No", 80));
        g.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 220) { Fill = true });
        g.Columns.Add(new OndaGridColumn("Status", "Durum", 130, OndaColumnKind.Badge)
        {
            BadgeColor = v => (string?)v switch { "Teslim edildi" => OndaTheme.Colors.Success, "Yolda" => OndaTheme.Accent, _ => OndaTheme.Colors.Warning },
        });
        g.Columns.Add(new OndaGridColumn("Due", "Teslim", 115, OndaColumnKind.Date));
        g.Columns.Add(new OndaGridColumn("Total", "Tutar", 130, OndaColumnKind.Money));
        return g;
    }

    sealed class TodayPage : OndaPage
    {
        readonly OndaGrid _grid = OrderGrid();

        public TodayPage()
        {
            Content.Controls.Add(_grid);
            _grid.RowActivated += (_, e) => Shell?.Navigate<OrderPage>(((Order)e.Item).No);
        }

        protected override Task LoadAsync(CancellationToken cancellationToken)
        {
            var due = Orders.Where(o => o.Due <= DateTime.Today && o.Status != "Teslim edildi").ToList();
            Subtitle = $"{DateTime.Today:dd MMMM dddd}  •  teslimi gelen {due.Count} sipariş";
            _grid.DataSource = due;
            return Task.CompletedTask;
        }
    }

    public sealed class OrdersPage : OndaPage
    {
        readonly OndaGrid _grid = OrderGrid();
        readonly OndaTextBox _search = new() { Compact = true, Icon = OndaIcons.Search, ShowClearButton = true, Placeholder = "Sipariş no, müşteri ya da durum ara" };
        readonly OndaPanel _list = new();

        public OrdersPage()
        {
            var add = new OndaButton { Text = "Yeni sipariş", Icon = OndaIcons.Add, Width = 140 };
            add.Click += (_, _) => NewOrder();
            AddHeaderActions(add);
            _list.Controls.Add(_grid);
            Content.Controls.Add(_search);
            Content.Controls.Add(_list);
            _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
            _grid.RowActivated += (_, e) => Shell?.Navigate<OrderPage>(((Order)e.Item).No);
        }

        protected override async Task LoadAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(500, cancellationToken);      // veritabanı sorgusunun yerine
            _grid.DataSource = Orders.OrderByDescending(o => o.No).ToList();
            Subtitle = $"{Orders.Count} sipariş";
        }

        protected override void LayoutContent(Rectangle area)
        {
            _search.SetBounds(0, 0, Math.Min(area.Width, Dpi(340)), _search.Height);
            int y = _search.Bottom + Dpi(14);
            _list.SetBounds(0, y, area.Width, Math.Max(0, area.Height - y));
        }

        public void NewOrder()
        {
            var o = new Order { No = Orders.Max(x => x.No) + 1, Customer = "Yeni müşteri", Status = Statuses[0], Due = DateTime.Today.AddDays(3) };
            Orders.Add(o);
            Shell?.Navigate<OrderPage>(o.No);
        }
    }

    public sealed class OrderPage : OndaPage
    {
        readonly OndaTextBox _customer = new() { Label = "Müşteri", Required = true };
        readonly OndaComboBox _status = new() { Label = "Durum" };
        readonly OndaDatePicker _due = new() { Label = "Teslim tarihi" };
        readonly OndaTextBox _note = new() { Label = "Not", Multiline = true, Height = 150 };
        Order? _order;
        bool _filling;

        public OrderPage()
        {
            foreach (var s in Statuses) _status.Items.Add(s);
            var save = new OndaButton { Text = "Kaydet", Icon = OndaIcons.Save, Width = 150, Shortcut = Keys.Control | Keys.S };
            save.Click += (_, _) => Save();
            AddHeaderActions(save);
            Content.Controls.AddRange(new Control[] { _customer, _status, _due, _note });
            _customer.TextChanged += (_, _) => Touched();
            _note.TextChanged += (_, _) => Touched();
            _status.SelectedItemChanged += (_, _) => Touched();
            _due.ValueChanged += (_, _) => Touched();
        }

        void Touched() { if (!_filling) HasUnsavedChanges = true; }

        protected override Task LoadAsync(CancellationToken cancellationToken)
        {
            _order = Orders.First(o => o.No == (int)Parameter!);
            _filling = true;
            _customer.Text = _order.Customer;
            _status.SelectedItem = _order.Status;
            _due.Value = _order.Due;
            _note.Text = _order.Note;
            _filling = false;
            HasUnsavedChanges = false;
            Title = $"Sipariş {_order.No}";
            Subtitle = $"Tutar {_order.Total:N2} ₺";
            return Task.CompletedTask;
        }

        void Save()
        {
            if (_order == null) return;
            (_order.Customer, _order.Status, _order.Due, _order.Note) = (_customer.Text, _status.SelectedItem as string ?? _order.Status, _due.Value ?? _order.Due, _note.Text);
            HasUnsavedChanges = false;
            OndaToast.Success($"Sipariş {_order.No} kaydedildi.");
        }

        protected override void LayoutContent(Rectangle area)
        {
            int gap = Dpi(16), w = Math.Min(area.Width, Dpi(640)), half = (w - gap) / 2;
            _customer.SetBounds(0, 0, w, _customer.Height);
            int y = _customer.Bottom + gap;
            _status.SetBounds(0, y, half, _status.Height);
            _due.SetBounds(half + gap, y, w - half - gap, _due.Height);
            _note.SetBounds(0, Math.Max(_status.Bottom, _due.Bottom) + gap, w, _note.Height);
        }
    }

    sealed class ReportPage : OndaPage
    {
        protected override Task LoadAsync(CancellationToken cancellationToken)
        {
            ShowEmpty("Henüz rapor yok", "Bir sayfanın gösterecek kaydı olmadığında ShowEmpty bu görünümü verir.", "Siparişlere git", () => Shell?.Navigate<OrdersPage>(), OndaIcons.Document);
            return Task.CompletedTask;
        }
    }
}
