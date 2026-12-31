namespace Onda.Atolye.Samples;

sealed class PostcardSample : Sample<OndaGrid>
{
    public override string Title => "Resim olarak paylaş";
    public override string Group => "Veri";
    public override string Summary => "OndaPostcard tabloya bağlanır. Satırları seçip Ctrl+Shift+C'ye basınca telefonda okunabilen bir resim hazırlanır; Enter panoya kopyalar, Ctrl+S PNG kaydeder.";
    public override string Icon => "\uE72D";
    public override string[] KeyProperties => new[] { "MultiSelect", "SelectedIndex" };

    sealed class Fatura
    {
        public string No { get; set; } = "";
        public string Musteri { get; set; } = "";
        public DateTime Vade { get; set; }
        public decimal Kalan { get; set; }
        public decimal Maliyet { get; set; }
    }

    readonly List<Fatura> _faturalar = new()
    {
        new() { No = "F-1", Musteri = "Örnek Yapı", Vade = DateTime.Today.AddDays(5), Kalan = 4250m, Maliyet = 3100m },
        new() { No = "F-2", Musteri = "Örnek Yapı", Vade = DateTime.Today.AddDays(12), Kalan = 1890.5m, Maliyet = 1500m },
        new() { No = "F-3", Musteri = "Deneme Gıda", Vade = DateTime.Today.AddDays(20), Kalan = 780m, Maliyet = 610m },
    };
    OndaPostcard _kart = null!;

    protected override OndaGrid Create(OndaPanel stage)
    {
        var grid = new OndaGrid { Dock = DockStyle.Fill, MultiSelect = true, ShowFilterRow = false, DataSource = _faturalar };
        grid.Columns.First(c => c.Field == "Kalan").ShowTotal = true;
        grid.Columns.First(c => c.Field == "Musteri").Caption = "Müşteri";
        _kart = new OndaPostcard(grid) { Title = () => "Açık faturalar" };
        grid.Disposed += (_, _) => _kart.Dispose();
        stage.Controls.Add(grid);
        return grid;
    }

    void Sec(int adet)
    {
        C.SelectedIndex = 0;
        for (int i = 0; i < _faturalar.Count; i++) C.SetSelected(_faturalar[i], i < adet);
    }

    [Senaryo("Başlık ve alt bilgi", "Title her açılışta sorulur, Footer resmin altına yazılır. Ctrl+Shift+C'ye basın.")]
    void Baslik()
    {
        _kart.Title = () => _faturalar[0].Musteri + ": açık faturalar";
        _kart.Footer = "Örnek Ticaret";
        Sec(2);
    }

    [Senaryo("Paylaşılmayacak kolon", "NeverShow kolonu resme hiç girmez; önizlemede kilitli görünür. Ctrl+Shift+C'ye basın.")]
    void Gizli() { _kart.NeverShow("Maliyet"); Sec(3); }

    [Senaryo("Karışık seçim", "WarnWhenMixed: seçimde iki müşteri varsa önizleme uyarır, kopyalamadan önce sorar.")]
    void Karisik() { _kart.WarnWhenMixed("Musteri"); Sec(3); }

    [Senaryo("Önizlemesiz resim", "Render resmi doğrudan verir; e-postaya eklemek için uygundur.")]
    void Resim()
    {
        Sec(2);
        using var bmp = _kart.Render();
        if (bmp != null) OndaToast.Info($"Resim hazır: {bmp.Width} × {bmp.Height} piksel");
    }
}
