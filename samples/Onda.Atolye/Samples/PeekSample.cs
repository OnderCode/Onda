namespace Onda.Atolye.Samples;

sealed class PeekSample : Sample<OndaGrid>
{
    public override string Title => "Hızlı bakış";
    public override string Group => "Veri";
    public override string Summary => "OndaPeek tabloya bağlanır. Boşluk'a basılı tutunca seçili kaydın kartı açılır, bırakınca kapanır; kısa basış açık bırakır. Ok tuşları gezdirir, Enter kaydı açar.";
    public override string Icon => "\uE7B3";
    public override string[] KeyProperties => new[] { "AllowEdit", "SelectedIndex" };

    sealed class Musteri
    {
        public string Ad { get; set; } = "";
        public string Sehir { get; set; } = "";
        public decimal Bakiye { get; set; }
        public string Telefon { get; set; } = "";
        public bool Gecikti { get; set; }
    }

    OndaPeek _peek = null!;

    protected override OndaGrid Create(OndaPanel stage)
    {
        var grid = new OndaGrid
        {
            Dock = DockStyle.Fill,
            DataSource = new List<Musteri>
            {
                new() { Ad = "Yılmaz Ltd.", Sehir = "Bursa", Bakiye = 4250m, Telefon = "0224 000 00 01" },
                new() { Ad = "Demir A.Ş.", Sehir = "Ankara", Bakiye = 38400m, Telefon = "0312 000 00 02", Gecikti = true },
                new() { Ad = "Kaya Ticaret", Sehir = "İzmir", Bakiye = 780m, Telefon = "0232 000 00 03" },
            },
        };
        grid.Columns.First(c => c.Field == "Telefon").Visible = false;
        _peek = new OndaPeek(grid);
        grid.Disposed += (_, _) => _peek.Dispose();
        stage.Controls.Add(grid);
        return grid;
    }

    void Show(int row) { C.Focus(); C.SelectedIndex = row; _peek.Show(); }

    [Senaryo("Hazır kart", "new OndaPeek(grid) yeter: kart kolonlardan kurulur, gizli Telefon kolonu da görünür. Kendi kartınızı denediyseniz önce Sıfırla'ya basın.")]
    void Auto() => Show(0);

    [Senaryo("Kendi kartınız", "Card<T> başlığı alır; Subtitle, Badge ve Line ile kart kurulur.")]
    void Custom()
    {
        _peek.Card<Musteri>(m => m.Ad).Subtitle(m => m.Sehir).Badge(m => m.Gecikti ? "Gecikmiş" : null, OndaFormatTone.Danger)
            .Line("Bakiye", m => m.Bakiye, "#,0.00 ₺").Line("Telefon", m => m.Telefon);
        Show(1);
    }

    [Senaryo("Sonradan gelen değer", "LineAsync: değer gelene kadar iskelet durur; başka kayda geçince istek iptal edilir.")]
    void Late()
    {
        _peek.Card<Musteri>(m => m.Ad).Line("Bakiye", m => m.Bakiye, "#,0.00 ₺")
            .LineAsync("Son sipariş", async (m, ct) => { await Task.Delay(1200, ct); return DateTime.Today.AddDays(-m.Ad.Length); });
        Show(2);
    }

    [Senaryo("Kapat", "Close kartı kapatır ve bekleyen istekleri iptal eder. Klavyede Esc.")]
    void Hide() => _peek.Close();
}
