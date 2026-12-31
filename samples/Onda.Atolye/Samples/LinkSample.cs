namespace Onda.Atolye.Samples;

sealed class LinkSample : Sample<OndaPanel>
{
    public override string Title => "Kayıt bağlantısı";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "OndaLink bir kaydın ve alanın bağlantısını üretir; iş arkadaşınızın programı aynı kaydı aynı alanda açar. Bir hücreye tıklayıp Ctrl+Shift+L'ye basın, kopyalananı bir mesaja yapıştırıp bakın.";
    public override string Icon => "\uE71B";
    public override string[] KeyProperties => new[] { "Enabled", "Visible" };

    sealed class Siparis
    {
        public string No { get; set; } = "";
        public string Musteri { get; set; } = "";
        public int Vade { get; set; }
    }

    readonly List<Siparis> _siparisler = new() { new() { No = "S-1041", Musteri = "Örnek Yapı", Vade = 30 }, new() { No = "S-1042", Musteri = "Deneme Gıda", Vade = 45 }, new() { No = "S-1043", Musteri = "Numune Tekstil", Vade = 60 } };
    readonly OndaTabs _kart = new() { Bounds = new Rectangle(330, 0, 270, 200) };
    readonly OndaTextBox _musteri = new() { Label = "Müşteri", Bounds = new Rectangle(0, 14, 266, 62) };
    readonly OndaTextBox _vade = new() { Label = "Vade", Suffix = "gün", Bounds = new Rectangle(0, 14, 266, 62) };

    protected override OndaPanel Create(OndaPanel stage)
    {
        var form = new OndaPanel { Size = new Size(600, 200), UseSurface = true };
        var genel = new OndaTabPage("Genel") { UseSurface = true }; var finans = new OndaTabPage("Finans") { UseSurface = true };
        genel.Controls.Add(_musteri); finans.Controls.Add(_vade);
        _kart.TabPages.Add(genel); _kart.TabPages.Add(finans);
        var liste = new OndaGrid { Bounds = new Rectangle(0, 0, 316, 200), ShowFilterRow = false, ShowFooter = false };
        liste.Columns.Add(new OndaGridColumn("No", "Sipariş", 80));
        liste.Columns.Add(new OndaGridColumn("Musteri", "Müşteri", 140) { Fill = true });
        liste.Columns.Add(new OndaGridColumn("Vade", "Vade", 70, OndaColumnKind.Number));
        liste.DataSource = _siparisler;
        form.Controls.Add(liste);
        form.Controls.Add(_kart);
        stage.Controls.Add(form);

        OndaLink.Enable("atolye");
        OndaLink.Register("Sipariş", (Siparis s) => s.No, open: Ac);
        form.Disposed += (_, _) => OndaLink.Disable();
        return form;
    }

    // Kaydı ekranda açan sizsiniz; doğru sekmeyi ve alanı OndaLink bulur
    void Ac(string no)
    {
        if (_siparisler.Find(s => s.No == no) is not { } s) return;
        _musteri.Text = s.Musteri; _vade.Text = s.Vade.ToString();
        OndaLink.SetRecord(_kart, s);
    }

    [Senaryo("Bağlantı geldi", "Offer, bağlantıyı şeritte önerir. Panodan gelen bağlantı da program öne gelince böyle çıkar. \"Aç\"a basın.")]
    void Offer() => OndaLink.Offer(OndaLink.Create(_siparisler[1], "Vade")!);

    [Senaryo("Hemen aç", "Open sormadan gider: sipariş açılır, Finans sekmesine geçilir, Vade parlar.")]
    void Open() => OndaLink.Open(OndaLink.Create(_siparisler[2], "Vade")!);

    [Senaryo("Başka firmanın bağlantısı", "Scope uyuşmazsa şerit uyarır ve kayıt açılmaz: aynı numara orada başka bir siparişe ait olabilir.")]
    void Scope()
    {
        OndaLink.Scope = "Ankara";
        string link = OndaLink.Create(_siparisler[0])!;
        OndaLink.Scope = "Merkez";
        OndaLink.Offer(link);
        OndaLink.Scope = null;
    }
}
