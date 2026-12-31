namespace Onda.Demo.Pages;

/// <summary>Kayıt bağlantısı: satışın gönderdiği bağlantı muhasebede aynı siparişi aynı alanda açar (uydurma veri).</summary>
sealed class LinkPage : PageBase
{
    /// <summary>Örnek sipariş.</summary>
    public sealed class LinkOrder
    {
        public string No { get; set; } = "";
        public string Customer { get; set; } = "";
        public DateTime Date { get; set; }
        public int Term { get; set; }
        public decimal Total { get; set; }
        public string Delivery { get; set; } = "";
    }

    readonly OndaCard _sales = new() { Title = "Satış: bir hücre seçip Ctrl+Shift+L", Icon = "\uE7BF" };
    readonly OndaGrid _grid = new() { ShowFilterRow = false };
    readonly OndaButton _send = new() { Text = "Bağlantıyı gönder", Icon = "\uE71B", Kind = OndaButtonKind.Primary, Width = 200 };

    readonly OndaCard _chat = new() { Title = "Muhasebeye gelen mesaj", Icon = "\uE8BD" };
    readonly OndaLabel _message = new() { AutoSize = false, Text = "Henüz mesaj yok. Soldan bir bağlantı gönderin." };
    readonly OndaButton _copy = new() { Text = "Kopyala, programa dön", Icon = "\uE8C8", Kind = OndaButtonKind.Secondary, Width = 220, Enabled = false };

    readonly OndaCard _order = new() { Title = "Muhasebe", Icon = "\uE8C7" };
    readonly OndaEmptyState _empty = new() { Icon = "\uE71B", Title = "Açık sipariş yok", Description = "Bağlantı açılınca sipariş burada görünür." };
    readonly OndaTabs _tabs = new() { Visible = false };
    readonly OndaPanel _general = new() { UseSurface = true }, _finance = new() { UseSurface = true }, _shipping = new() { UseSurface = true };
    readonly OndaTextBox _customer = new() { Label = "Müşteri" }, _date = new() { Label = "Sipariş tarihi" };
    readonly OndaTextBox _term = new() { Label = "Vade", Kind = OndaInputKind.Integer, Suffix = "gün" }, _total = new() { Label = "Tutar", Kind = OndaInputKind.Money };
    readonly OndaTextBox _delivery = new() { Label = "Teslim notu" };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly List<LinkOrder> _orders;
    string _text = "";

    public LinkPage() : base("Kayıt bağlantısı", "\"1042 numaralı siparişi aç, Finans'a gir, vadeye bak\" demek yerine bağlantı gönderin: iş arkadaşınızın programı aynı alanı açar.")
    {
        string[] customers = { "Örnek Yapı", "Deneme Gıda", "Numune Tekstil", "Taslak Mobilya", "Prova Kırtasiye" };
        string[] notes = { "Arka kapıdan", "Öğleden önce", "Vinç gerekli", "", "Sevkten önce arayın" };
        _orders = Enumerable.Range(0, 40).Select(i => new LinkOrder
        {
            No = "S-" + (1050 - i), Customer = customers[i * 3 % 5], Date = DateTime.Today.AddDays(-i), Term = new[] { 30, 45, 60, 0 }[i % 4],
            Total = 1850m + i * 731.5m % 24000m, Delivery = notes[i * 2 % 5],
        }).ToList();

        _grid.Columns.Add(new OndaGridColumn("No", "Sipariş", 78));
        _grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 110) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Term", "Vade", 62, OndaColumnKind.Number));
        _grid.Columns.Add(new OndaGridColumn("Total", "Tutar", 112, OndaColumnKind.Money));
        _grid.DataSource = _orders;
        _sales.Controls.Add(_grid); _sales.Controls.Add(_send);

        _chat.Controls.Add(_message); _chat.Controls.Add(_copy);

        foreach (var (title, body, boxes) in new[] { ("Genel", _general, new[] { _customer, _date }), ("Finans", _finance, new[] { _term, _total }), ("Sevkiyat", _shipping, new[] { _delivery }) })
        {
            var page = new OndaTabPage(title) { UseSurface = true };
            body.Dock = DockStyle.Fill;
            body.Controls.AddRange(boxes);
            body.Resize += (_, _) => { int w = (body.Width - 14) / 2; for (int i = 0; i < boxes.Length; i++) boxes[i].SetBounds(i * (w + 14), 14, w, boxes[i].Height); };
            page.Controls.Add(body);
            _tabs.TabPages.Add(page);
        }
        _order.Controls.Add(_tabs); _order.Controls.Add(_empty);

        // Bağlantıdaki anahtar bir siparişe aitse muhasebe tarafında açılır
        OndaLink.Register("Sipariş", (LinkOrder o) => o.No, open: OpenOrder);

        _send.Click += (_, _) =>
        {
            _grid.Focus();
            if (OndaLink.Copy()) Receive(Clipboard.GetText());
        };
        _copy.Click += (_, _) => OndaLink.Offer(_text);
        _hint.Text = "Ctrl+Shift+L bağlantıyı kopyalar  ·  Ctrl+Shift+O panodakini açar  ·  Müşteri kartlarında da çalışır";
        Controls.AddRange(new Control[] { _hint, _sales, _chat, _order });
    }

    void Receive(string text)
    {
        _text = text;
        _message.Text = "Buna bakar mısın?\r\n" + text;
        _copy.Enabled = true;
    }

    void OpenOrder(string no)
    {
        if (_orders.Find(o => o.No == no) is not { } o) return;
        _order.Title = "Muhasebe: Sipariş " + o.No;
        _customer.Text = o.Customer; _date.Text = o.Date.ToString("d"); _term.Text = o.Term.ToString(); _total.Number = o.Total; _delivery.Text = o.Delivery;
        _tabs.SelectedIndex = 0;
        _empty.Visible = false;
        _tabs.Visible = true;
        OndaLink.SetRecord(_order, o);
    }

    protected override void LayoutPage(Rectangle r)
    {
        _hint.Location = new Point(r.X, r.Y);
        int top = r.Y + 32, w = (r.Width - Gap) / 2, h = r.Bottom - top;
        _sales.SetBounds(r.X, top, w, h);
        _grid.SetBounds(18, _sales.ContentTop, w - 36, h - _sales.ContentTop - 68);
        _send.Location = new Point(18, h - 54);
        int x = r.X + w + Gap, ch = Math.Min(200, h / 2);
        _chat.SetBounds(x, top, r.Width - w - Gap, ch);
        _copy.Location = new Point(18, ch - 54);
        _message.SetBounds(18, _chat.ContentTop, _chat.Width - 36, ch - _chat.ContentTop - 62);
        _order.SetBounds(x, top + ch + Gap, _chat.Width, h - ch - Gap);
        _tabs.SetBounds(18, _order.ContentTop, _order.Width - 36, Math.Max(80, _order.Height - _order.ContentTop - 18));
        _empty.Bounds = _tabs.Bounds;
    }

    // ---------------- Ekran turu (panoya dokunmaz) ----------------

    /// <summary>Mesaj gelir ve şerit çıkar.</summary>
    public void DemoOffer()
    {
        _tabs.Visible = false; _empty.Visible = true; _order.Title = "Muhasebe"; OndaLink.SetRecord(_order, null);
        var o = _orders[8];
        _grid.SelectedItem = o;
        Receive($"Sipariş {o.No} · Vade\r\n{OndaLink.Create(o, "Vade")}");
        OndaLink.Offer(_text);
    }

    /// <summary>Şerit açılır: Finans sekmesindeki Vade.</summary>
    public void DemoOpen() => OndaLink.Open(_text);
}
