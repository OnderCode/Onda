namespace Onda.Demo.Pages;

/// <summary>Kaşe: satın alma talebine "ONAYLANDI" basılır, listede de görünür (uydurma veri, kaşeler bellekte durur).</summary>
sealed class StampPage : PageBase
{
    /// <summary>Örnek satın alma talebi.</summary>
    public sealed class Purchase
    {
        public int No { get; set; }
        public string Supplier { get; set; } = "";
        public string Item { get; set; } = "";
        public decimal Amount { get; set; }
        public string AskedBy { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Status { get; set; } = "Bekliyor";
    }

    /// <summary>Kendi saklama yerinizin en kısa hâli.</summary>
    sealed class MemoryStore : IOndaStampStore
    {
        readonly Dictionary<string, OndaStampMark> _marks = new();
        public IEnumerable<OndaStampMark> Load() { lock (_marks) return _marks.Values.ToList(); }
        public void Save(OndaStampMark stamp) { lock (_marks) _marks[stamp.Id] = stamp; }
        public void Remove(OndaStampMark stamp) { lock (_marks) _marks.Remove(stamp.Id); }
    }

    const string Approved = "ONAYLANDI", Rejected = "REDDEDİLDİ", Paid = "ÖDENDİ", Urgent = "ACELE";
    const decimal Budget = 60000m;
    static readonly string[] Users = { "Xcan T.", "Xayşe K.", "Xmehmet D." }, Roles = { "Satın alma", "Müdür", "Muhasebe" };

    readonly OndaCard _card = new() { Title = "Talep", Icon = "\uE8A5" };
    readonly OndaTextBox _supplier = new() { Label = "Firma" }, _item = new() { Label = "Ne alınacak" }, _amount = new() { Label = "Tutar", Kind = OndaInputKind.Money };
    readonly OndaTextBox _asked = new() { Label = "İsteyen" }, _reason = new() { Label = "Neden" };
    readonly OndaCard _list = new() { Title = "Satın alma talepleri", Icon = "\uE7BF" };
    readonly OndaGrid _grid = new() { ShowFilterRow = false, ShowFooter = false };
    readonly OndaButton _stamp = new() { Text = "Kaşe bas", Icon = "\uE8FB", Kind = OndaButtonKind.Primary, Width = 140 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Ctrl+Shift+D kaşe menüsünü açar  ·  Tıklayın ya da oklarla taşıyıp Enter'a basın  ·  Kaşenin üstüne gelin: altı okunur" };
    readonly OndaLabel _who = new() { Style = OndaLabelStyle.Muted, Text = "Oturum:" };
    readonly OndaSegmented _user = new() { Items = Roles, Size = new Size(320, 36), SelectedIndex = 1 };
    readonly List<Purchase> _rows;

    public StampPage() : base("Kaşe", "Kaydın üstüne gerçekten kaşe basılır: kim, ne zaman bastı üstünde kalır, kaydı açan herkes görür.")
    {
        string[] firms = { "Örnek Yapı", "Deneme Gıda", "Numune Tekstil", "Taslak Mobilya", "Prova Kırtasiye", "Model Oto", "Şablon Medikal" };
        string[] items = { "12 ofis koltuğu", "Aylık çay ve kahve", "40 iş önlüğü", "Toplantı masası", "Toner ve kâğıt", "2 araç lastik takımı", "İlk yardım dolabı" };
        string[] people = { "Xali Y.", "Xzeynep K.", "Xelif D." };
        string[] why = { "Eskileri kırıldı, yeni gelenlere yer yok.", "Her ay alınan miktar.", "Kışlık, 1 Şubat'tan önce gelmeli.", "Küçük oda için.", "Depoda bir haftalık kaldı." };
        _rows = Enumerable.Range(0, 28).Select(i => new Purchase
        {
            No = 418 - i, Supplier = firms[i % 7], Item = items[i % 7], Amount = 1850m + i * 7350m % 82000m, AskedBy = people[i * 2 % 3], Reason = why[i % 5],
        }).ToList();
        _rows[0].Amount = 48200m;

        _grid.Columns.Add(new OndaGridColumn("No", "No", 64));
        _grid.Columns.Add(new OndaGridColumn("Supplier", "Firma", 140) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 110, OndaColumnKind.Money));
        _grid.Columns.Add(new OndaGridColumn("Kase", "Kaşe", 150)); // kayıtta karşılığı yok: yalnız kaşeye yer açar
        _grid.DataSource = _rows;
        _grid.SelectionChanged += (_, _) => Open(_grid.SelectedItem as Purchase);
        _list.Controls.AddRange(new Control[] { _grid });
        _card.Controls.AddRange(new Control[] { _supplier, _item, _amount, _asked, _reason });

        OndaStamp.Register("Talep", (Purchase p) => p.No);
        OndaStamp.Define(Approved, OndaMessageKind.Success, canUse: _ => _user.SelectedIndex == 1);
        OndaStamp.Define(Rejected, OndaMessageKind.Error, canUse: _ => _user.SelectedIndex == 1);
        OndaStamp.Define(Paid, OndaMessageKind.Info, canUse: _ => _user.SelectedIndex == 2);
        OndaStamp.Define(Urgent, OndaMessageKind.Warning);
        OndaStamp.Stamping += Check;
        Disposed += (_, _) => OndaStamp.Stamping -= Check;
        OndaStamp.ShowIn(_grid, "Kase");
        OndaStamp.Enable(Sample(), () => Users[_user.SelectedIndex]);

        _stamp.Click += (_, _) => OndaStamp.Show(_card);
        Controls.AddRange(new Control[] { _hint, _card, _list, _stamp, _who, _user });
        _grid.SelectedIndex = 1;
    }

    // Program kaşeyi nedenini söyleyerek engelleyebilir
    static void Check(object? sender, OndaStampingEventArgs e)
    {
        if (e.Record is Purchase { Amount: > Budget } && e.Stamp.Name == Approved) e.Cancel($"{Budget:N0} ₺ üstü talepleri genel müdür onaylar.");
    }

    static MemoryStore Sample()
    {
        var store = new MemoryStore();
        void Add(int no, string name, int user, double hoursAgo, double x = 0.76, double y = 0.3) => store.Save(new OndaStampMark
        {
            RecordType = nameof(Purchase), RecordKey = no.ToString(), Name = name, Author = Users[user], CreatedAt = DateTime.Now.AddHours(-hoursAgo), X = x, Y = y,
        });
        Add(417, Approved, 1, 3);
        Add(416, Rejected, 1, 20);
        Add(415, Approved, 1, 50);
        Add(415, Paid, 2, 26, 0.7, 0.62);
        Add(413, Urgent, 0, 5);
        Add(411, Approved, 1, 75);
        return store;
    }

    void Open(Purchase? p)
    {
        if (p == null) return;
        _card.Title = "Satın alma talebi " + p.No;
        _supplier.Text = p.Supplier; _item.Text = p.Item; _amount.Number = p.Amount; _asked.Text = p.AskedBy; _reason.Text = p.Reason;
        OndaStamp.SetRecord(_card, p);
    }

    protected override void LayoutPage(Rectangle r)
    {
        _hint.Location = new Point(r.X, r.Y);
        int top = r.Y + 32, cw = (r.Width - Gap) * 10 / 21, h = r.Bottom - top;
        _card.SetBounds(r.X, top, cw, Math.Min(430, h - 60));
        int fw = cw - 36, y = _card.ContentTop;
        foreach (var box in new[] { _supplier, _item, _amount, _asked, _reason }) { box.SetBounds(18, y, fw, box.Height); y += 70; }
        _list.SetBounds(r.X + cw + Gap, top, r.Width - cw - Gap, h);
        _grid.SetBounds(18, _list.ContentTop, _list.Width - 36, h - _list.ContentTop - 18);
        _stamp.Location = new Point(r.X, _card.Bottom + 12);
        _who.Location = new Point(_stamp.Right + 20, _card.Bottom + 20);
        _user.SetBounds(_who.Left + 64, _card.Bottom + 12, Math.Max(200, r.X + cw - _who.Left - 64), 36);
    }

    // ---------------- Ekran turu ----------------

    public void DemoShow(string state)
    {
        _grid.SelectedIndex = state == "bos" ? 0 : state == "iki" ? 3 : 1;
        if (state == "menu") OndaStamp.Show(_card);
    }
}
