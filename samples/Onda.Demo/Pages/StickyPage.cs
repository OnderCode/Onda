namespace Onda.Demo.Pages;

/// <summary>Yapışkan not: satışın cari kartına bıraktığı notu muhasebe de aynı alanda görür (uydurma veri, notlar bellekte durur).</summary>
sealed class StickyPage : PageBase
{
    /// <summary>Örnek cari.</summary>
    public sealed class Account
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Contact { get; set; } = "";
        public int Term { get; set; }
        public decimal Limit { get; set; }
        public string Delivery { get; set; } = "";
    }

    /// <summary>Kendi saklama yerinizin en kısa hâli.</summary>
    sealed class MemoryStore : IOndaStickyStore
    {
        readonly Dictionary<string, OndaStickyNote> _notes = new();
        public IEnumerable<OndaStickyNote> Load() { lock (_notes) return _notes.Values.ToList(); }
        public void Save(OndaStickyNote note) { lock (_notes) _notes[note.Id] = note; }
        public void Remove(OndaStickyNote note) { lock (_notes) _notes.Remove(note.Id); }
    }

    static readonly string[] Users = { "Xayşe (satış)", "Xmehmet (muhasebe)" };

    readonly OndaCard _list = new() { Title = "Cariler: bir hücreye tıklayıp Shift+F2", Icon = "\uE716" };
    readonly OndaGrid _grid = new() { ShowFilterRow = false, ShowFooter = false };
    readonly OndaButton _add = new() { Text = "Seçili hücreye not", Icon = "\uE70B", Kind = OndaButtonKind.Primary, Width = 200 };
    readonly OndaButton _next = new() { Text = "Sonraki not", Icon = "\uE72A", Kind = OndaButtonKind.Secondary, Width = 150 };

    readonly OndaCard _card = new() { Title = "Cari kartı", Icon = "\uE77B" };
    readonly OndaTabs _tabs = new();
    readonly OndaTextBox _name = new() { Label = "Ünvan" }, _phone = new() { Label = "Telefon" }, _contact = new() { Label = "Yetkili" };
    readonly OndaTextBox _term = new() { Label = "Vade", Kind = OndaInputKind.Integer, Suffix = "gün" }, _limit = new() { Label = "Limit", Kind = OndaInputKind.Money };
    readonly OndaTextBox _delivery = new() { Label = "Teslim adresi" };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Shift+F2 not bırakır  ·  Ctrl+Shift+F2 sonraki nota gider  ·  Kıvrık köşenin üstüne gelin" };
    readonly OndaLabel _who = new() { Style = OndaLabelStyle.Muted, Text = "Notu yazan:" };
    readonly OndaSegmented _user = new() { Items = Users, Size = new Size(380, 36) };
    readonly List<Account> _accounts;

    public StickyPage() : base("Yapışkan not", "\"Öğleden önce arama\" monitöre değil, telefon alanına yapışır: kaydı kim açarsa o alanda görür.")
    {
        string[] names = { "Örnek Yapı", "Deneme Gıda", "Numune Tekstil", "Taslak Mobilya", "Prova Kırtasiye", "Model Oto", "Şablon Medikal", "Kopya Matbaa" };
        string[] contacts = { "Xali Y.", "Xzeynep K.", "Xcan T.", "Xelif D." };
        _accounts = Enumerable.Range(0, 24).Select(i => new Account
        {
            Id = 101 + i, Name = names[i % 8] + (i < 8 ? "" : " " + (i / 8 + 1)), Phone = $"0500 000 {i + 10:00} {i * 7 % 90 + 10:00}", Contact = contacts[i * 3 % 4],
            Term = new[] { 30, 45, 60 }[i % 3], Limit = 25000m + i * 7500m % 90000m, Delivery = $"Örnek Mah. {i + 1}. Sok. No: {i * 3 + 2}",
        }).ToList();

        _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 140) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Phone", "Telefon", 130));
        _grid.Columns.Add(new OndaGridColumn("Term", "Vade", 66, OndaColumnKind.Number));
        _grid.Columns.Add(new OndaGridColumn("Limit", "Limit", 110, OndaColumnKind.Money));
        _grid.DataSource = _accounts;
        _grid.SelectionChanged += (_, _) => Open(_grid.SelectedItem as Account);
        _list.Controls.AddRange(new Control[] { _grid, _add, _next });

        foreach (var (title, boxes) in new[] { ("Genel", new[] { _name, _phone, _contact }), ("Ödeme", new[] { _term, _limit }), ("Sevkiyat", new[] { _delivery }) })
        {
            var page = new OndaTabPage(title) { UseSurface = true };
            var body = new OndaPanel { UseSurface = true, Dock = DockStyle.Fill };
            body.Controls.AddRange(boxes);
            body.Resize += (_, _) => { for (int i = 0; i < boxes.Length; i++) boxes[i].SetBounds(0, 14 + i * 74, Math.Max(80, body.Width * 2 / 3), boxes[i].Height); };
            page.Controls.Add(body);
            _tabs.TabPages.Add(page);
        }
        _card.Controls.Add(_tabs);

        // Aynı alan tabloda ve kartta: başlıkları da tuttuğu için bu satırlar olmadan da bulunurdu
        OndaSticky.SetField(_phone, "Phone"); OndaSticky.SetField(_term, "Term"); OndaSticky.SetField(_limit, "Limit"); OndaSticky.SetField(_name, "Name");
        OndaSticky.Register("Cari", (Account a) => a.Id);
        OndaSticky.Enable(Sample(), () => Users[_user.SelectedIndex]);

        _add.Click += (_, _) => OndaSticky.Edit(_grid);
        _next.Click += (_, _) => OndaSticky.Next();
        Controls.AddRange(new Control[] { _hint, _list, _card, _who, _user });
        _grid.SelectedIndex = 1;
    }

    static MemoryStore Sample()
    {
        var store = new MemoryStore();
        void Add(int id, string field, string label, string text, int user, double daysAgo, int? until = null) => store.Save(new OndaStickyNote
        {
            RecordType = nameof(Account), RecordKey = id.ToString(), Field = field, Label = label, Text = text, Author = Users[user],
            CreatedAt = DateTime.Now.AddDays(-daysAgo), Until = until is { } u ? DateTime.Today.AddDays(u) : null,
        });
        Add(102, "Phone", "Telefon", "Öğleden önce arama, telefonu depoda bırakıyor. Acilse Xcan Bey'i ara.", 0, 0.1);
        Add(102, "Term", "Vade", "Bu ay vadeyi 10 gün uzattık, hatırlatma gönderme.", 1, 2, 12);
        Add(104, "Limit", "Limit", "Limiti artırmadan önce bana sor.", 1, 5);
        Add(106, "Name", "Ünvan", "Ünvan değişiyor, yeni vergi levhası gelecek.", 0, 1, 6);
        Add(108, "Phone", "Telefon", "Numara değişti diyorlar, doğrulayalım.", 1, 0.02);
        return store;
    }

    void Open(Account? a)
    {
        if (a == null) return;
        _card.Title = "Cari kartı: " + a.Name;
        _name.Text = a.Name; _phone.Text = a.Phone; _contact.Text = a.Contact; _term.Text = a.Term.ToString(); _limit.Number = a.Limit; _delivery.Text = a.Delivery;
        OndaSticky.SetRecord(_card, a);
    }

    protected override void LayoutPage(Rectangle r)
    {
        _hint.Location = new Point(r.X, r.Y);
        int top = r.Y + 32, w = (r.Width - Gap) * 11 / 20, h = r.Bottom - top, cw = r.Width - w - Gap;
        _list.SetBounds(r.X + cw + Gap, top, w, h);
        _grid.SetBounds(18, _list.ContentTop, w - 36, h - _list.ContentTop - 68);
        _add.Location = new Point(18, h - 54);
        _next.Location = new Point(_add.Right + 10, h - 54);
        int x = r.X;
        _card.SetBounds(x, top, cw, Math.Min(360, h - 60));
        _tabs.SetBounds(18, _card.ContentTop, cw - 36, Math.Max(80, _card.Height - _card.ContentTop - 18));
        _who.Location = new Point(x, _card.Bottom + 20);
        _user.SetBounds(x + 100, _card.Bottom + 12, Math.Min(380, cw - 100), 36);
    }

    // ---------------- Ekran turu ----------------

    public void DemoShow(string state)
    {
        _tabs.SelectedIndex = 0;
        if (state == "yaz") OndaSticky.Edit(_contact);
        else if (state == "oku") OndaSticky.Edit(_phone);
        else { _grid.Focus(); OndaSticky.Edit(_grid); }
    }
}
