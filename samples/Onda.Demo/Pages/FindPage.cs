namespace Onda.Demo.Pages;

/// <summary>Pencerede arama: çok sekmeli müşteri kartında alan ve değer bulma (uydurma veri).</summary>
sealed class FindPage : PageBase
{
    /// <summary>Hesap hareketi.</summary>
    public sealed class Movement
    {
        public DateTime Date { get; set; }
        public string Document { get; set; } = "";
        public string Note { get; set; } = "";
        public decimal Amount { get; set; }
        public DateTime Due { get; set; }
    }

    readonly OndaButton _open = new() { Text = "Bu pencerede ara", Icon = "\uE721", Kind = OndaButtonKind.Primary, Width = 190 };
    readonly OndaLabel _try = new() { Text = "Deneyin:", Style = OndaLabelStyle.Muted };
    readonly OndaButton[] _samples = new[] { "vade", "vade 45", "ankara", "iban" }.Select(q => new OndaButton { Text = q, Kind = OndaButtonKind.Secondary, Width = 92 }).ToArray();
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };

    readonly OndaTabs _tabs = new();
    readonly OndaCard _general = new(), _address = new(), _finance = new();
    readonly OndaGrid _moves = new() { ShowFilterRow = false };
    readonly OndaAccordion _more = new();
    readonly List<Action> _layout = new();

    static OndaTextBox Box(string label, string text = "", OndaInputKind kind = OndaInputKind.Text, string suffix = "") =>
        new() { Label = label, Kind = kind, Text = text, Suffix = suffix };

    public FindPage() : base("Bu pencerede ara", "Beş sekmeli bir kartta aradığınız alan için sekme sekme gezmeyin: Ctrl+F'e basıp yazın, Enter ile bulunan alana gidin.")
    {
        void Card(OndaCard card, params Control[][] rows)
        {
            foreach (var c in rows.SelectMany(r => r)) card.Controls.Add(c);
            _layout.Add(() => Rows(card, rows));
        }

        Card(_general,
            Row(Box("Ünvan", "Örnek Yapı Malzemeleri Ltd. Şti."), Box("Kısa ad", "Örnek Yapı")),
            Row(Box("Vergi dairesi", "Ankara Kurumlar"), Box("Vergi no")),
            Row(Box("Yetkili kişi", "Deniz Örnek"), Box("E-posta", "bilgi@ornek.example", OndaInputKind.Email)),
            Row(new OndaSwitch { Text = "Aktif müşteri", Checked = true }, new OndaSwitch { Text = "Vadeli satış yapılabilir", Checked = true }));
        Card(_address,
            Row(Box("Fatura adresi", "1. Cadde No: 12"), Box("Fatura şehri", "Ankara")),
            Row(Box("Teslim adresi", "Sanayi Sitesi C Blok 4"), Box("Teslim şehri", "Konya")),
            Row(Box("Depo tarifi", "Arka kapıdan, vinç var")));
        Card(_finance,
            Row(Box("Kredi limiti", "250000", OndaInputKind.Money), Box("Vade", "45", OndaInputKind.Integer, "gün")),
            Row(Box("Vade farkı", "2,5", OndaInputKind.Decimal, "%"), Box("İskonto", "8", OndaInputKind.Decimal, "%")),
            Row(Box("IBAN", "", OndaInputKind.Iban), new OndaDatePicker { Label = "Son mutabakat", Value = DateTime.Today.AddDays(-20) }));

        _moves.Columns.Add(new OndaGridColumn("Date", "Tarih", 110, OndaColumnKind.Date));
        _moves.Columns.Add(new OndaGridColumn("Document", "Belge", 120));
        _moves.Columns.Add(new OndaGridColumn("Note", "Açıklama", 260) { Fill = true });
        _moves.Columns.Add(new OndaGridColumn("Amount", "Tutar", 140, OndaColumnKind.Money));
        _moves.Columns.Add(new OndaGridColumn("Due", "Vade", 110, OndaColumnKind.Date));
        string[] notes = { "Satış faturası", "Havale, Ankara şubesi", "İade", "Satış faturası, vade 45 gün", "Çek tahsilatı" };
        _moves.DataSource = Enumerable.Range(0, 400).Select(i => new Movement
        {
            Date = DateTime.Today.AddDays(-i), Document = $"F-{2400 - i}", Note = notes[i * 7 % 5], Amount = 1250m + i * 137.4m % 9000m, Due = DateTime.Today.AddDays(30 - i),
        }).ToList();

        OndaPanel Section(params Control[] boxes)
        {
            var p = new OndaPanel { Size = new Size(600, 150), UseSurface = true };
            p.Controls.AddRange(boxes);
            void Place() { for (int i = 0; i < boxes.Length; i++) boxes[i].SetBounds(i % 2 * (p.Width / 2 + 7), i / 2 * 76, p.Width / 2 - 7, boxes[i].Height); }
            p.Resize += (_, _) => Place();
            Place();
            return p;
        }
        _more.Sections.Add(new OndaAccordionSection("Sözleşme", Section(Box("Sözleşme no", "S-118"), Box("Bitiş tarihi", "31.12.2027"), Box("Vade koşulu", "Fatura tarihinden itibaren"), Box("Ceza oranı", "0"))) { Icon = "\uE8A5" });
        _more.Sections.Add(new OndaAccordionSection("Notlar", Section(Box("Satış notu", "Ankara dışına nakliye alıcıya ait"), Box("Tahsilat notu"))) { Icon = "\uE70B" });

        foreach (var (title, content) in new (string, Control)[] { ("Genel", _general), ("Adres", _address), ("Finans", _finance), ("Hareketler", _moves), ("Ek bilgiler", _more) })
        {
            var page = new OndaTabPage(title) { Padding = new Padding(0, 14, 0, 0) };
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            _tabs.TabPages.Add(page);
        }

        _open.Click += (_, _) => OndaFind.Show(this);
        foreach (var b in _samples) b.Click += (_, _) => OndaFind.Show(this, b.Text);
        // aranan sözcükler düğmelerin üstünde de yazıyor: sonuç sayılmasınlar
        foreach (var b in _samples) OndaFind.Ignore(b);
        OndaFind.Ignore(_open); OndaFind.Ignore(_hint);
        _hint.Text = "Enter sonraki  ·  Shift+Enter önceki  ·  Esc kapatır, imleç bulunan alanda kalır  ·  Bu demodaki bütün pencerelerde çalışır";
        Controls.AddRange(new Control[] { _open, _try, _hint, _tabs });
        Controls.AddRange(_samples);
    }

    protected override void LayoutPage(Rectangle r)
    {
        _open.Location = r.Location;
        _try.Location = new Point(_open.Right + 18, r.Y + (_open.Height - _try.Height) / 2);
        int x = _try.Right + 8;
        foreach (var b in _samples) { b.Location = new Point(x, r.Y); x += b.Width + 8; }
        _hint.Location = new Point(r.X, r.Y + 50);
        _tabs.SetBounds(r.X, r.Y + 80, r.Width, r.Bottom - r.Y - 80);
        foreach (var c in new[] { _general, _address, _finance }) c.Size = new Size(_tabs.Width, _tabs.PageArea.Height - 14);
        foreach (var a in _layout) a();
    }

    /// <summary>Ekran turu: sekmeyi seçer.</summary>
    public void DemoTab(int index) => _tabs.SelectedIndex = index;
}
