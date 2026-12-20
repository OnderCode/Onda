using System.Collections;
using System.ComponentModel;

namespace Onda.Demo.Pages;

/// <summary>
/// Canlı bağlama: BindingList'teki hisse fiyatları zamanlayıcıyla değişir, grid kendiliğinden yenilenir (seçim, sıralama, filtre korunur).
/// Satır ekle/sil, asenkron yükleme (LoadAsync) ve uzaktan aramalı OndaLookup (SearchProvider).
/// </summary>
sealed class LiveBindingPage : PageBase
{
    sealed class Quote : INotifyPropertyChanged
    {
        string _name = ""; decimal _price; decimal _change; int _volume;
        public event PropertyChangedEventHandler? PropertyChanged;
        void Set<T>(ref T field, T value, string name) { field = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
        public string Kod { get; init; } = "";
        public string Ad { get => _name; set => Set(ref _name, value, nameof(Ad)); }
        public decimal Fiyat { get => _price; set => Set(ref _price, value, nameof(Fiyat)); }
        public decimal Degisim { get => _change; set => Set(ref _change, value, nameof(Degisim)); }
        public int Hacim { get => _volume; set => Set(ref _volume, value, nameof(Hacim)); }
    }

    static readonly string[] Names =
    {
        "Anadolu Çelik", "Ege Enerji", "Marmara Gıda", "Karadeniz Tekstil", "Akdeniz Turizm", "Başkent Bilişim", "Trakya Cam", "Toros Çimento",
        "Kızılırmak Su", "Fırat Lojistik", "Dicle Tarım", "Kapadokya Seramik", "Uludağ İçecek", "Van Gölü Balık", "Ergene Kimya", "Meram Otomotiv",
    };

    static readonly string[] Cities =
    {
        "Adana", "Ankara", "Antalya", "Bursa", "Çanakkale", "Denizli", "Diyarbakır", "Edirne", "Erzurum", "Eskişehir", "Gaziantep", "Hatay", "İstanbul", "İzmir",
        "Kayseri", "Kocaeli", "Konya", "Malatya", "Manisa", "Mersin", "Muğla", "Samsun", "Sivas", "Şanlıurfa", "Trabzon", "Van", "Zonguldak",
    };

    readonly Random _rnd = new(7);
    readonly BindingList<Quote> _quotes = new();
    readonly OndaGrid _grid = new() { AllowEdit = true, MultiSelect = true };
    readonly OndaButton _add = new() { Text = "Satır ekle", Icon = "", Width = 130 };
    readonly OndaButton _remove = new() { Text = "Seçilenleri sil", Icon = "", Kind = OndaButtonKind.Danger, Width = 160 };
    readonly OndaButton _load = new() { Text = "Asenkron yükle", Icon = "", Kind = OndaButtonKind.Secondary, Width = 170 };
    readonly OndaSwitch _live = new() { Text = "Canlı güncelleme", Checked = true, Width = 190 };
    readonly OndaSwitch _tickOn = new() { Text = "Fiyat akışı", Checked = true, Width = 140 };
    readonly OndaLookup _city = new() { Label = "Şehir (uzaktan arama)", Placeholder = "Yazmaya başlayın…", Width = 320 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly OndaLabel _info = new() { Style = OndaLabelStyle.Muted };
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 350 };
    int _updates, _requests, _seq;

    public LiveBindingPage() : base("Canlı bağlama", "BindingList / ObservableCollection / DataTable değişince grid kendiliğinden yenilenir; yükleme ve arama asenkron.")
    {
        _grid.Columns.Add(new OndaGridColumn(nameof(Quote.Kod), "Kod", 90) { ReadOnly = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Quote.Ad), "Şirket", 200) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Quote.Fiyat), "Fiyat", 120, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Quote.Degisim), "Değişim %", 110, OndaColumnKind.Number) { Format = "+0.00;-0.00;0.00" });
        _grid.Columns.Add(new OndaGridColumn(nameof(Quote.Hacim), "Hacim", 110, OndaColumnKind.Number));

        for (int i = 0; i < 12; i++) _quotes.Add(NewQuote(i));
        _grid.DataSource = _quotes;

        _add.Click += (_, _) => { _quotes.Insert(0, NewQuote(_quotes.Count + _seq++)); Info(); };
        _remove.Click += (_, _) =>
        {
            foreach (var q in _grid.SelectedItems.OfType<Quote>().ToList()) _quotes.Remove(q);
            Info();
        };
        _live.CheckedChanged += (_, _) => { _grid.LiveUpdates = _live.Checked; Info(); };
        _tickOn.CheckedChanged += (_, _) => { if (_tickOn.Checked) _timer.Start(); else _timer.Stop(); };
        _load.Click += async (_, _) => await LoadAsync();
        _timer.Tick += (_, _) => Tick();

        _city.SearchDelay = 250;
        _city.SearchProvider = SearchCityAsync;

        _hint.Text = "Başlığa tıklayıp Fiyat'a göre sıralayın; fiyatlar değiştikçe sıra canlı değişir, seçili satır yerinde kalır. Fiyat hücresini çift tıklayıp düzenleyebilirsiniz.";
        Controls.AddRange(new Control[] { _add, _remove, _load, _live, _tickOn, _city, _hint, _info, _grid });
        Info();
    }

    Quote NewQuote(int i) => new()
    {
        Kod = "HS" + (100 + i),
        Ad = Names[i % Names.Length] + (i >= Names.Length ? " " + (i / Names.Length + 1) : ""),
        Fiyat = Math.Round(20m + (decimal)_rnd.NextDouble() * 180m, 2),
        Degisim = 0,
        Hacim = _rnd.Next(1_000, 90_000),
    };

    void Tick()
    {
        if (_quotes.Count == 0) return;
        for (int k = 0; k < 4; k++)
        {
            var q = _quotes[_rnd.Next(_quotes.Count)];
            decimal old = q.Fiyat;
            decimal next = Math.Max(1m, Math.Round(old * (1m + ((decimal)_rnd.NextDouble() - 0.5m) / 12m), 2));
            q.Fiyat = next;
            q.Degisim = Math.Round((next - old) / old * 100m, 2);
            q.Hacim += _rnd.Next(50, 900);
            _updates++;
        }
        Info();
    }

    async Task LoadAsync()
    {
        _load.Busy = true;
        try
        {
            // sunucudan geliyormuş gibi: 1,2 sn bekler, bu sırada grid iskelet gösterir
            await _grid.LoadAsync(async ct =>
            {
                await Task.Delay(1200, ct);
                // yükleyicinin devamı arayüz iş parçacığında çalışır: canlı listeyi tazele
                _quotes.RaiseListChangedEvents = false;
                _quotes.Clear();
                foreach (var q in Enumerable.Range(0, 40).Select(NewQuote)) _quotes.Add(q);
                _quotes.RaiseListChangedEvents = true;
                return (IEnumerable)_quotes;
            });
            Info();
        }
        finally { _load.Busy = false; }
    }

    async Task<IEnumerable> SearchCityAsync(string text, CancellationToken ct)
    {
        _requests++;
        await Task.Delay(450, ct); // uzak sunucu gecikmesi
        string t = OndaText.Fold(text);
        return Cities.Where(c => OndaText.Fold(c).Contains(t)).ToList();
    }

    void Info() => _info.Text = $"{_grid.RowCount} satır  •  {_updates} fiyat güncellemesi  •  {_requests} arama isteği  •  canlı güncelleme {(_grid.LiveUpdates ? "açık" : "kapalı")}";

    public override void OnShown()
    {
        base.OnShown();
        if (_tickOn.Checked) _timer.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) _timer.Stop();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    protected override void LayoutPage(Rectangle r)
    {
        int y = r.Y;
        _add.Location = new Point(r.X, y);
        _remove.Location = new Point(_add.Right + 10, y);
        _load.Location = new Point(_remove.Right + 10, y);
        _live.Location = new Point(_load.Right + 24, y + (_add.Height - _live.Height) / 2);
        _tickOn.Location = new Point(_live.Right + 8, y + (_add.Height - _tickOn.Height) / 2);
        // Arama kutusu sağa sığarsa düğmelerle aynı satırda (kutusu düğmelerle alt hizalı), sığmazsa alt satırda
        if (_tickOn.Right + 32 + 320 <= r.Right)
        {
            _city.SetBounds(r.Right - 320, y + _add.Height - _city.Height, 320, _city.Height);
            y += _add.Height + 16;
        }
        else
        {
            y += _add.Height + 12;
            _city.SetBounds(r.X, y, 320, _city.Height);
            y += _city.Height + 12;
        }
        _hint.SetBounds(r.X, y, r.Width, 20);
        _info.SetBounds(r.X, y + 24, r.Width, 20);
        y += 56;
        _grid.SetBounds(r.X, y, r.Width, Math.Max(220, r.Bottom - y));
    }
}
