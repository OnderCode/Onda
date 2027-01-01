namespace Onda.Atolye.Samples;

sealed class StampSample : Sample<OndaPanel>
{
    public override string Title => "Kaşe";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "OndaStamp, kaydın üstüne \"ONAYLANDI\" gibi bir kaşe basar; kim, ne zaman bastı üstünde kalır. Kartta bir alana tıklayıp Ctrl+Shift+D'ye basın, kaşeyi seçin ve formda bir yere tıklayın.";
    public override string Icon => "\uE8FB";
    public override string[] KeyProperties => new[] { "Enabled", "Visible" };

    sealed class Talep
    {
        public int No { get; set; }
        public string Firma { get; set; } = "";
        public decimal Tutar { get; set; }
    }

    // Önemli onaylar veritabanında dursun: yazmanız gereken üç yöntem
    sealed class Depo : IOndaStampStore
    {
        readonly Dictionary<string, OndaStampMark> _kaseler = new();
        public IEnumerable<OndaStampMark> Load() { lock (_kaseler) return _kaseler.Values.ToList(); }
        public void Save(OndaStampMark stamp) { lock (_kaseler) _kaseler[stamp.Id] = stamp; }
        public void Remove(OndaStampMark stamp) { lock (_kaseler) _kaseler.Remove(stamp.Id); }
    }

    readonly List<Talep> _talepler = new() { new() { No = 1, Firma = "Örnek Yapı", Tutar = 48200 }, new() { No = 2, Firma = "Deneme Gıda", Tutar = 9200 }, new() { No = 3, Firma = "Numune Tekstil", Tutar = 75000 } };
    readonly OndaPanel _kart = new() { Bounds = new Rectangle(346, 0, 300, 220), UseSurface = true };
    readonly OndaTextBox _firma = new() { Label = "Firma", Bounds = new Rectangle(0, 4, 286, 62) };
    readonly OndaTextBox _tutar = new() { Label = "Tutar", Kind = OndaInputKind.Money, Bounds = new Rectangle(0, 76, 286, 62) };

    protected override OndaPanel Create(OndaPanel stage)
    {
        var form = new OndaPanel { Size = new Size(650, 220), UseSurface = true };
        _kart.Controls.Add(_firma); _kart.Controls.Add(_tutar);
        var liste = new OndaGrid { Bounds = new Rectangle(0, 0, 330, 220), ShowFilterRow = false, ShowFooter = false };
        liste.Columns.Add(new OndaGridColumn("Firma", "Firma", 140) { Fill = true });
        liste.Columns.Add(new OndaGridColumn("Kase", "Kaşe", 140)); // kayıtta karşılığı yok: kaşeye yer açar
        liste.DataSource = _talepler;
        liste.SelectionChanged += (_, _) => { if (liste.SelectedItem is Talep t) Goster(t); };
        form.Controls.Add(liste); form.Controls.Add(_kart);
        stage.Controls.Add(form);

        OndaStamp.Register("Talep", (Talep t) => t.No);
        OndaStamp.Define("ONAYLANDI", OndaMessageKind.Success);
        OndaStamp.Define("REDDEDİLDİ", OndaMessageKind.Error);
        OndaStamp.ShowIn(liste, "Kase");
        OndaStamp.Stamping += Denetle;
        OndaStamp.Enable(new Depo(), () => "Xayşe");
        Goster(_talepler[0]);
        form.Disposed += (_, _) => { OndaStamp.Stamping -= Denetle; OndaStamp.Disable(); };
        return form;
    }

    // Kaşe basılmadan önce sorulur: nedeni kullanıcıya gösterilir
    static void Denetle(object? sender, OndaStampingEventArgs e)
    {
        if (e.Record is Talep { Tutar: > 60000 } && e.Stamp.Name == "ONAYLANDI") e.Cancel("60.000 ₺ üstünü genel müdür onaylar.");
    }

    // Form hangi kaydı gösterdiğini söyler; kaşeyi OndaStamp yerleştirir
    void Goster(Talep t)
    {
        _firma.Text = t.Firma; _tutar.Number = t.Tutar;
        OndaStamp.SetRecord(_kart, t);
    }

    [Senaryo("Kaşe menüsünü aç", "Show, kaydın kaşelerini listeler. 1-9 tuşlarıyla da seçilir, Esc vazgeçer. Ctrl+Shift+D ile aynıdır.")]
    void Show() => OndaStamp.Show(_firma);

    [Senaryo("Koddan kaşe bas", "Add izin sormaz ve boş bir yere basar: toplu aktarımda kullanın. Kaşe hem kartta hem listede görünür.")]
    void Add() { Goster(_talepler[1]); OndaStamp.Add(_talepler[1], "ONAYLANDI"); }

    [Senaryo("Kaşeleri oku ve kaldır", "Marks kaydın kaşelerini yenisi önde verir, Remove kaldırır.")]
    void Remove() { foreach (var k in OndaStamp.Marks(_talepler[1])) OndaStamp.Remove(k); }
}
