namespace Onda.Atolye.Samples;

sealed class RewindSample : Sample<OndaRewind>
{
    public override string Title => "Tablo geçmişi";
    public override string Group => "Veri";
    public override string Summary => "Tablonun altına konan zaman çubuğu. Geri çekince liste o andaki hâline döner: eski değerler, silinen satırlar, kimin değiştirdiği. Değişiklikleri OndaChangeLog tutar.";
    public override string Icon => "\uE81C";
    public override string[] KeyProperties => new[] { "RecordEdits", "AllowRestore" };

    sealed class Urun
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public int Stok { get; set; }
        public decimal Fiyat { get; set; }
    }

    OndaGrid _grid = null!;
    OndaChangeLog<Urun> _log = null!;
    List<Urun> _rows = null!;

    protected override OndaRewind Create(OndaPanel stage)
    {
        _rows = new List<Urun>
        {
            new() { Id = 1, Ad = "Vida M6", Stok = 120, Fiyat = 5.25m },
            new() { Id = 2, Ad = "Somun M6", Stok = 40, Fiyat = 2m },
            new() { Id = 4, Ad = "Rondela", Stok = 85, Fiyat = 1.5m },
        };
        _grid = new OndaGrid { Dock = DockStyle.Fill, DataSource = _rows, AllowEdit = true };
        _grid.Columns[0].Visible = false;

        var gun = DateTime.Today;
        _log = new OndaChangeLog<Urun>(u => u.Id) { User = "Siz" };
        _log.Load(new[]
        {
            new OndaChange(gun.AddDays(-6).AddHours(9), 1, "Fiyat", 4m, 4.5m, "Ayşe"),
            new OndaChange(gun.AddDays(-5).AddHours(15), 2, "Stok", 90, 60, "Can"),
            OndaChange.Added(gun.AddDays(-4).AddHours(11), 4, "Elif"),
            new OndaChange(gun.AddDays(-3).AddHours(10), 1, "Fiyat", 4.5m, 5.25m, "Can"),
            OndaChange.Removed(gun.AddDays(-2).AddHours(16), 3, new Urun { Id = 3, Ad = "Pul 6 mm", Stok = 7, Fiyat = 1m }, "Can"),
            new OndaChange(gun.AddDays(-1).AddHours(14), 2, "Stok", 60, 40, "Ayşe"),
        });
        var bar = new OndaRewind { Dock = DockStyle.Bottom, Grid = _grid, Log = _log };
        stage.Controls.Add(_grid);
        stage.Controls.Add(bar);
        return bar;
    }

    [Senaryo("Üç gün öncesine git", "GoTo bir an alır. Değişen hücreler sarı, sonradan silinen satırlar kırmızı görünür.")]
    void Yesterday() => C.GoTo(DateTime.Today.AddDays(-3).AddHours(8));

    [Senaryo("Önceki değişiklik", "GoToPrevious: her basışta bir değişiklik geri alınır, çubukta kim, ne, neyi değiştirdi yazar. Klavyede Alt+PgUp.")]
    void Previous() => C.GoToPrevious();

    [Senaryo("Bu hücreyi kim değiştirdi", "GoToCellChange yalnız o hücrenin değişikliklerinde gezer. Sağ tık menüsünde de vardır.")]
    void Cell() => C.GoToCellChange(_rows[0], _grid.Columns.First(c => c.Field == "Fiyat"), previous: true);

    [Senaryo("Değeri geri getir", "Restore hücreyi o anki değerine döndürür ve bugüne döner. Restoring olayıyla iptal edebilir ya da değeri kendiniz yazabilirsiniz.")]
    void Restore()
    {
        C.GoTo(DateTime.Today.AddDays(-5).AddHours(8));
        C.Restore(_rows[1], _grid.Columns.First(c => c.Field == "Stok"));
    }

    [Senaryo("Düzenlemeleri kaydet", "RecordEdits açıkken tabloda yaptığınız düzenleme günlüğe kendiliğinden yazılır.")]
    void Record() => C.RecordEdits = !C.RecordEdits;

    [Senaryo("Şimdiye dön", "GoToNow: tablo yeniden düzenlenebilir. Klavyede Esc.")]
    void Now() => C.GoToNow();
}
