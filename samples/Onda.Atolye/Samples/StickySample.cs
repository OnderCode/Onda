namespace Onda.Atolye.Samples;

sealed class StickySample : Sample<OndaPanel>
{
    public override string Title => "Yapışkan not";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "OndaSticky, kaydın bir alanına not yapıştırır; kaydı açan herkes notu o alanda görür. Bir alana ya da hücreye tıklayıp Shift+F2'ye basın, kıvrık köşenin üstüne gelin.";
    public override string Icon => "\uE70B";
    public override string[] KeyProperties => new[] { "Enabled", "Visible" };

    sealed class Cari
    {
        public int Id { get; set; }
        public string Unvan { get; set; } = "";
        public string Telefon { get; set; } = "";
    }

    // Notlar veritabanında dursun isterseniz yazmanız gereken üç yöntem
    sealed class Depo : IOndaStickyStore
    {
        readonly Dictionary<string, OndaStickyNote> _notlar = new();
        public IEnumerable<OndaStickyNote> Load() { lock (_notlar) return _notlar.Values.ToList(); }
        public void Save(OndaStickyNote note) { lock (_notlar) _notlar[note.Id] = note; }
        public void Remove(OndaStickyNote note) { lock (_notlar) _notlar.Remove(note.Id); }
    }

    readonly List<Cari> _cariler = new() { new() { Id = 1, Unvan = "Örnek Yapı", Telefon = "0500 000 00 01" }, new() { Id = 2, Unvan = "Deneme Gıda", Telefon = "0500 000 00 02" }, new() { Id = 3, Unvan = "Numune Tekstil", Telefon = "0500 000 00 03" } };
    readonly OndaPanel _kart = new() { Bounds = new Rectangle(346, 0, 254, 200), UseSurface = true };
    readonly OndaTextBox _unvan = new() { Label = "Ünvan", Bounds = new Rectangle(0, 4, 240, 62) };
    readonly OndaTextBox _telefon = new() { Label = "Telefon", Bounds = new Rectangle(0, 76, 240, 62) };

    protected override OndaPanel Create(OndaPanel stage)
    {
        var form = new OndaPanel { Size = new Size(600, 200), UseSurface = true };
        _kart.Controls.Add(_unvan); _kart.Controls.Add(_telefon);
        var liste = new OndaGrid { Bounds = new Rectangle(0, 0, 330, 200), ShowFilterRow = false, ShowFooter = false };
        liste.Columns.Add(new OndaGridColumn("Unvan", "Ünvan", 140) { Fill = true });
        liste.Columns.Add(new OndaGridColumn("Telefon", "Telefon", 140));
        liste.DataSource = _cariler;
        liste.SelectionChanged += (_, _) => { if (liste.SelectedItem is Cari c) Goster(c); };
        form.Controls.Add(liste); form.Controls.Add(_kart);
        stage.Controls.Add(form);

        OndaSticky.Enable(new Depo(), () => "Xayşe");
        OndaSticky.Register("Cari", (Cari c) => c.Id);
        Goster(_cariler[0]);
        form.Disposed += (_, _) => OndaSticky.Disable();
        return form;
    }

    // Form hangi kaydı gösterdiğini söyler; notları OndaSticky yerleştirir
    void Goster(Cari c)
    {
        _unvan.Text = c.Unvan; _telefon.Text = c.Telefon;
        OndaSticky.SetRecord(_kart, c);
    }

    [Senaryo("Koddan not bırak", "Add, kayda ve alana not ekler. Telefonun köşesi hem tabloda hem kartta kıvrılır.")]
    void Add() { Goster(_cariler[1]); OndaSticky.Add(_cariler[1], "Telefon", "Öğleden önce arama."); }

    [Senaryo("Süreli not", "until verilen not o günden sonra kendiliğinden görünmez olur.")]
    void Until() => OndaSticky.Add(_cariler[0], "Unvan", "Ünvan değişiyor, yeni levha bekleniyor.", DateTime.Today.AddDays(7));

    [Senaryo("Notu yazdır", "Edit, alanın notunu açar; not yoksa yazı kutusu gelir. Shift+F2 ile aynıdır.")]
    void Edit() => OndaSticky.Edit(_telefon);
}
