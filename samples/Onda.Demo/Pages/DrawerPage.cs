using System.ComponentModel;

namespace Onda.Demo.Pages;

/// <summary>Çekmece demosu: müşteri satırına tıklayınca sağdan detay, "Filtreler" ile soldan filtre, alttan hızlı bakış.</summary>
sealed class DrawerPage : PageBase
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ara: ünvan, şehir, temsilci…" };
    readonly OndaButton _filters = new() { Text = "Filtreler", Icon = "", Kind = OndaButtonKind.Soft, Width = 130 };
    readonly OndaButton _bottom = new() { Text = "Alttan panel", Icon = "", Kind = OndaButtonKind.Outline, Width = 150 };
    readonly OndaSwitch _pinned = new() { Text = "Sabit kip", Width = 130 };
    readonly OndaGrid _grid = new();

    readonly OndaDrawer _detail = new() { Side = OndaDrawerSide.Right, Width = 520, ShowPinButton = true };
    readonly OndaDrawer _filter = new() { Side = OndaDrawerSide.Left, Width = 380, MinWidth = 320, Title = "Filtreler", Subtitle = "Müşteri listesini daraltın" };
    readonly OndaDrawer _quick = new() { Side = OndaDrawerSide.Bottom, Height = 400 };

    readonly OndaComboBox _city = new() { Label = "Şehir" };
    readonly OndaComboBox _group = new() { Label = "Grup" };
    readonly OndaSegmented _status = new() { Items = new[] { "Tümü", "Aktif", "Riskli", "Pasif" } };
    readonly OndaCheckBox _einvoice = new() { Text = "Yalnız e-fatura kullananlar" };
    readonly OndaCheckBox _overLimit = new() { Text = "Limiti %80'i aşanlar" };

    CustomerDetail? _view;
    List<Customer> _source = DemoData.Customers;

    public DrawerPage() : base("Yan panel","Satıra tıklayın: müşteri detayı sağdan kayar. Genişliği kenarından sürükleyin, Esc ya da dışarı tıklayarak kapatın.")
    {
        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 100));
        _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 240));
        _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 120));
        _grid.Columns.Add(new OndaGridColumn("Group", "Grup", 110, OndaColumnKind.Badge));
        _grid.Columns.Add(new OndaGridColumn("RepName", "Temsilci", 150));
        _grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 140, OndaColumnKind.Money));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
        _grid.DataSource = _source;
        _grid.Columns[1].Fill = true; // sağda boşluk kalmasın: Ünvan kalan genişliği alır

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _grid.RowActivated += (_, e) => OpenDetail((Customer)e.Item);
        _grid.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _grid.SelectedItem is Customer c) OpenDetail(c);
        };

        _filters.Click += (_, _) => OpenFilters();
        _bottom.Click += (_, _) => OpenQuick();
        _pinned.CheckedChanged += (_, _) => { _detail.Pinned = _pinned.Checked; };
        _detail.PinnedChanged += (_, _) => { if (_pinned.Checked != _detail.Pinned) _pinned.Checked = _detail.Pinned; };

        BuildFilter();
        _detail.Closing += OnDetailClosing;
        _detail.Closed += (_, _) => { _view = null; _detail.Content.Controls.Clear(); _detail.ClearButtons(); };

        Controls.AddRange(new Control[] { _search, _filters, _bottom, _pinned, _grid });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int x = r.Right;
        _pinned.SetBounds(x - _pinned.Width, r.Y + 4, _pinned.Width, 28); x -= _pinned.Width + 10;
        _bottom.SetBounds(x - _bottom.Width, r.Y, _bottom.Width, 36); x -= _bottom.Width + 10;
        _filters.SetBounds(x - _filters.Width, r.Y, _filters.Width, 36); x -= _filters.Width + 16;
        _search.SetBounds(r.X, r.Y, Math.Max(200, x - r.X), _search.Height);
        _grid.SetBounds(r.X, r.Y + 52, r.Width, r.Height - 52);
    }

    // ---------------- Müşteri detayı (sağ) ----------------

    void OpenDetail(Customer c)
    {
        var form = FindForm();
        if (form == null) return;
        if (_detail.IsOpen && _view != null && _view.Customer == c) return;

        if (_detail.IsOpen)
        {
            // açık panelde başka müşteriye geçiş: içeriği değiştir
            if (_view != null && _view.Dirty) return;
            FillDetail(c);
            return;
        }
        FillDetail(c);
        _detail.Show(form);
    }

    void FillDetail(Customer c)
    {
        _detail.Content.Controls.Clear();
        _detail.ClearButtons();
        _view = new CustomerDetail(c) { Dock = DockStyle.Top };
        _detail.Content.Controls.Add(_view);
        _detail.Title = c.Name;
        _detail.Subtitle = $"{c.Code}  •  {c.City}  •  {c.Group}";
        _detail.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => _detail.Close());
        _detail.AddButton("Fatura oluştur", OndaButtonKind.Soft, (_, _) => OndaToast.Info($"{c.Name} için yeni fatura taslağı açıldı."));
        _detail.AddButton("Kaydet", OndaButtonKind.Primary, (_, _) =>
        {
            _view?.CommitNote();
            OndaToast.Success($"{c.Name} güncellendi.");
        });
    }

    void OnDetailClosing(object? sender, CancelEventArgs e)
    {
        if (_view == null || !_view.Dirty) return;
        if (!OndaMessageBox.Ask(FindForm(), "Yazdığınız not kaydedilmedi. Yine de kapatılsın mı?", "Kaydedilmemiş değişiklik"))
            e.Cancel = true;
    }

    // ---------------- Filtreler (sol) ----------------

    void BuildFilter()
    {
        _city.Items.Add("Tümü");
        foreach (var s in DemoData.Cities) _city.Items.Add(s);
        _city.SelectedItem = "Tümü";
        _group.Items.Add("Tümü");
        foreach (var s in DemoData.Groups) _group.Items.Add(s);
        _group.SelectedItem = "Tümü";

        var statusLabel = new OndaLabel { Text = "Durum", Style = OndaLabelStyle.Muted, AutoSize = true };
        var body = new OndaPanel { UseSurface = true, Dock = DockStyle.Top };
        int y = 0;
        void Add(Control c, int height, int gap)
        {
            c.SetBounds(0, y, 100, height);
            body.Controls.Add(c);
            y += height + gap;
        }
        Add(_city, _city.Height, 10);
        Add(_group, _group.Height, 16);
        Add(statusLabel, 18, 6);
        Add(_status, 36, 24);
        Add(_einvoice, 28, 8);
        Add(_overLimit, 28, 0);
        body.Height = y;
        body.Resize += (_, _) => { foreach (Control c in body.Controls) c.Width = body.ClientSize.Width; };
        _filter.Content.Controls.Add(body);
        _filter.AddButton("Temizle", OndaButtonKind.Ghost, (_, _) =>
        {
            _city.SelectedItem = "Tümü"; _group.SelectedItem = "Tümü"; _status.SelectedIndex = 0;
            _einvoice.Checked = false; _overLimit.Checked = false;
            ApplyFilters();
        });
        _filter.AddButton("Uygula", OndaButtonKind.Primary, (_, _) => { ApplyFilters(); _filter.Close(); });
    }

    void OpenFilters()
    {
        var form = FindForm();
        if (form == null || _filter.IsOpen) return;
        _filter.Show(form);
    }

    void ApplyFilters()
    {
        IEnumerable<Customer> q = DemoData.Customers;
        if (_city.SelectedItem is string city && city != "Tümü") q = q.Where(c => c.City == city);
        if (_group.SelectedItem is string grp && grp != "Tümü") q = q.Where(c => c.Group == grp);
        if (_status.SelectedIndex > 0) { var s = _status.SelectedText; q = q.Where(c => c.Status == s); }
        if (_einvoice.Checked) q = q.Where(c => c.EInvoice);
        if (_overLimit.Checked) q = q.Where(c => c.Risk >= 80);
        _source = q.ToList();
        _grid.DataSource = _source;
        int active = (_city.SelectedItem as string is { } a && a != "Tümü" ? 1 : 0) + (_group.SelectedItem as string is { } b && b != "Tümü" ? 1 : 0)
                     + (_status.SelectedIndex > 0 ? 1 : 0) + (_einvoice.Checked ? 1 : 0) + (_overLimit.Checked ? 1 : 0);
        _filters.Badge = active > 0 ? active.ToString() : "";
        Subtitle = $"{_source.Count:N0} müşteri listeleniyor" + (active > 0 ? $"  •  {active} filtre etkin" : "");
    }

    // ---------------- Alttan hızlı bakış ----------------

    void OpenQuick()
    {
        var form = FindForm();
        if (form == null || _quick.IsOpen) return;
        var rows = DemoData.Customers.OrderByDescending(c => c.Balance).Take(8).ToList();
        _quick.Title = "En yüksek bakiyeli müşteriler";
        _quick.Subtitle = "Alttan açılan çekmece: hızlı bakış ve toplu işlemler için";
        _quick.Content.Controls.Clear();
        _quick.ClearButtons();
        var mini = new OndaGrid { Dock = DockStyle.Fill, ShowFilterRow = false, ShowFooter = false, RowHeight = 34 };
        mini.Columns.Add(new OndaGridColumn("Name", "Ünvan", 320));
        mini.Columns.Add(new OndaGridColumn("City", "Şehir", 130));
        mini.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 160, OndaColumnKind.Money));
        mini.Columns.Add(new OndaGridColumn("Limit", "Kredi limiti", 160, OndaColumnKind.Money));
        mini.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
        mini.DataSource = rows;
        _quick.Content.Controls.Add(mini);
        _quick.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => _quick.Close());
        _quick.AddButton("Tahsilat listesi gönder", OndaButtonKind.Primary, (_, _) => { OndaToast.Success("Liste e-posta ile gönderildi."); _quick.Close(); });
        _quick.Show(form);
    }

    public override void OnShown() { base.OnShown(); }

    /// <summary>Müşteri detay görünümü: özet kutusu, bilgiler, son faturalar ve notlar (içerik panelinde kaydırılır).</summary>
    sealed class CustomerDetail : OndaPanel
    {
        public Customer Customer { get; }
        readonly OndaGrid _inv = new() { ShowFilterRow = false, ShowFooter = false, Striped = false, RowHeight = 34 };
        readonly OndaTextBox _note = new() { Placeholder = "Not ekleyin ve Enter'a basın…", Icon = "" };
        readonly List<(string When, string Text)> _notes = new()
        {
            ("Dün 16:40", "Vade farkı konusunda arandı; yarın dönüş yapılacak."),
            ("12 Kasım", "Yıllık iskonto anlaşması yenilendi (%4)."),
            ("30 Ekim", "Yeni şube için adres bilgisi güncellendi."),
        };

        const int PadTop = 0, SumY = 40, SumH = 84, InfoY = 148, InfoRow = 50, NotesRowH = 52;
        int _invY, _notesY, _boxY;

        public bool Dirty => _note.Text.Trim().Length > 0;

        public CustomerDetail(Customer c)
        {
            Customer = c;
            UseSurface = true;
            _inv.Columns.Add(new OndaGridColumn("No", "Fatura no", 124));
            _inv.Columns.Add(new OndaGridColumn("Date", "Tarih", 104, OndaColumnKind.Date) { Format = "dd.MM.yyyy" });
            _inv.Columns.Add(new OndaGridColumn("Amount", "Tutar", 110, OndaColumnKind.Money));
            _inv.Columns.Add(new OndaGridColumn("Status", "Durum", 100, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
            var inv = DemoData.Invoices.Where(i => i.Customer == c.Name).Take(5).ToList();
            if (inv.Count < 5)
            {
                int off = Math.Abs(c.Code.GetHashCode()) % 40;
                inv = DemoData.Invoices.Skip(off).Take(5).ToList();
            }
            _inv.DataSource = inv;
            _note.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitNote(); } };
            Controls.Add(_inv);
            Controls.Add(_note);
            Height = 0;
            Relayout();
        }

        public void CommitNote()
        {
            var t = _note.Text.Trim();
            if (t.Length == 0) return;
            _notes.Insert(0, ("Şimdi", t));
            _note.Text = "";
            Relayout();
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); }

        void Relayout()
        {
            int w = Width;
            _invY = InfoY + 14 + 3 * InfoRow + 4;
            int invH = 38 + 5 * 34 + 4;
            _inv.SetBounds(0, _invY + 30, Math.Max(0, w), invH);
            _notesY = _invY + 30 + invH + 28;
            _boxY = _notesY + 30 + _notes.Count * NotesRowH + 8;
            _note.SetBounds(0, _boxY, Math.Max(0, w), _note.Height);
            int total = _boxY + _note.Height + 8;
            if (Height != total) Height = total;
        }

        static string Money(decimal v) => $"{v:N0} ₺";

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Smooth();
            var c = OndaTheme.Colors;
            var cu = Customer;
            int w = Width;

            // durum / grup / e-fatura hapları
            int x = 0;
            x = Pill(g, x, 0, cu.Status, DemoData.StatusColor(cu.Status), true);
            x = Pill(g, x + 8, 0, cu.Group, c.Primary, false);
            if (cu.EInvoice) Pill(g, x + 8, 0, "E-fatura", c.Info, false);

            // özet kutusu
            var box = new Rectangle(0, SumY, w - 1, SumH);
            Gfx.FillRound(g, ColorX.Blend(c.Surface, c.Background, 0.7f), box, 10);
            Gfx.DrawRound(g, c.Border, box, 10);
            int cw = box.Width / 3;
            Stat(g, box.X + 18, box.Y + 12, cw - 18, "Bakiye", Money(cu.Balance), c.Text);
            Stat(g, box.X + cw + 6, box.Y + 12, cw - 12, "Kredi limiti", Money(cu.Limit), c.Text);
            var rc = cu.Risk >= 85 ? c.Danger : cu.Risk >= 60 ? c.Warning : c.Success;
            Stat(g, box.X + cw * 2 + 6, box.Y + 12, cw - 24, "Risk", $"%{cu.Risk:0}", ColorX.Readable(rc));
            var bar = new RectangleF(box.X + 18, box.Bottom - 18, box.Width - 36, 6);
            Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), bar, 3);
            Gfx.FillRound(g, rc, new RectangleF(bar.X, bar.Y, Math.Max(6f, bar.Width * (float)cu.Risk / 100f), bar.Height), 3);

            // bilgiler
            Section(g, "Bilgiler", 0, InfoY - 8 - 14 + 6, w);
            var items = new (string K, string V)[]
            {
                ("Vergi no", cu.TaxNo.Length > 0 ? cu.TaxNo : "—"), ("Temsilci", cu.RepName),
                ("E-posta", cu.Email.Length > 0 ? cu.Email : "—"), ("İletişim", cu.Contact.Length > 0 ? cu.Contact : "—"),
                ("IBAN", cu.Iban.Length > 0 ? cu.Iban : "—"), ("Vade", $"{cu.DueDays} gün"),
            };
            int colW = (w - 16) / 2;
            for (int i = 0; i < items.Length; i++)
            {
                int cx = (i % 2) * (colW + 16), cy = InfoY + 14 + (i / 2) * InfoRow;
                Gfx.Text(g, items[i].K, OndaTheme.FontSmall, new Rectangle(cx, cy, colW, 16), c.TextMuted);
                Gfx.Text(g, items[i].V, OndaTheme.Font, new Rectangle(cx, cy + 17, colW, 22), c.Text);
            }

            // son faturalar
            Section(g, "Son faturalar", 0, _invY, w);

            // notlar
            Section(g, $"Notlar ({_notes.Count})", 0, _notesY, w);
            int ny = _notesY + 30;
            foreach (var n in _notes)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 160), new RectangleF(0, ny + 6, 3, NotesRowH - 18), 1.5f);
                Gfx.Text(g, n.When, OndaTheme.FontSmall, new Rectangle(14, ny, w - 14, 18), c.TextMuted);
                Gfx.Text(g, n.Text, OndaTheme.Font, new Rectangle(14, ny + 18, w - 14, 22), c.Text);
                ny += NotesRowH;
            }
        }

        static void Section(Graphics g, string text, int x, int y, int w)
        {
            var c = OndaTheme.Colors;
            Gfx.Text(g, text, OndaTheme.FontSemibold, new Rectangle(x, y, w, 22), c.Text);
            using var p = new Pen(c.Border);
            g.DrawLine(p, x, y + 25, x + w, y + 25);
        }

        static void Stat(Graphics g, int x, int y, int w, string label, string value, Color valueColor)
        {
            var c = OndaTheme.Colors;
            Gfx.Text(g, label, OndaTheme.FontSmall, new Rectangle(x, y, w, 16), c.TextMuted);
            Gfx.Text(g, value, OndaTheme.FontSemiboldLarge, new Rectangle(x, y + 18, w, 26), valueColor);
        }

        static int Pill(Graphics g, int x, int y, string text, Color color, bool dot)
        {
            var c = OndaTheme.Colors;
            int tw = Gfx.Measure(text, OndaTheme.FontSemiboldSmall).Width;
            int pw = tw + 22 + (dot ? 12 : 0), ph = 26;
            var r = new RectangleF(x, y, pw, ph);
            var fg = ColorX.Readable(color);
            Gfx.FillRound(g, ColorX.Alpha(color, 30), r, ph / 2f);
            int tx = x + 11;
            if (dot)
            {
                using var b = new SolidBrush(fg);
                g.FillEllipse(b, x + 10, y + ph / 2f - 3, 6, 6);
                tx += 12;
            }
            Gfx.Text(g, text, OndaTheme.FontSemiboldSmall, new Rectangle(tx, y, tw + 4, ph), fg, Gfx.Center);
            return x + pw;
        }
    }
}
