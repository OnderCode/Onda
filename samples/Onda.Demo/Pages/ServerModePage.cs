using System.Diagnostics;

namespace Onda.Demo.Pages;

/// <summary>
/// Sunucu modu: 1.000.000 siparişlik grid. Satırlar bellekte durmaz; sağlayıcı her satırı numarasından hesaplar,
/// grid yalnız ekrandaki sayfaları (100 satır) asenkron ister. İkinci kaynak: 200.000 satırlık IQueryable (EF Core yerine).
/// </summary>
sealed class ServerModePage : PageBase
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ara: müşteri, şehir, ürün, sipariş no… (birden çok kelime)" };
    readonly OndaSegmented _source = new() { Items = new[] { "1.000.000 · hesaplanan", "200.000 · IQueryable" } };
    readonly OndaSegmented _delay = new() { Items = new[] { "0 ms", "50 ms", "300 ms" }, SelectedIndex = 1 };
    readonly OndaButton _fail = new() { Text = "Hata oluştur", Icon = "", Kind = OndaButtonKind.Ghost, Width = 140 };
    readonly OndaGrid _grid = new() { FrozenColumnCount = 1 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Filtre satırı: >5.000, 1.000..2.500, <>0, ist*, =Ankara, 03.2026, >=01.06.2026  •  Ctrl+End: son satır  •  F5: yenile" };
    readonly (OndaCard card, OndaLabel caption, OndaLabel value)[] _stats;
    readonly System.Windows.Forms.Timer _tick = new() { Interval = 500 };

    readonly OrderProvider _computed = new(1_000_000);
    QueryableOrders? _queryable;
    double _lastMs;
    int _lastRows;

    public ServerModePage() : base("Sunucu modu", "Milyonlarca satır belleğe alınmadan: grid yalnız ekrandaki sayfayı ister, gelene kadar iskelet çizer.")
    {
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.No), "Sipariş no", 104));
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Tarih), "Tarih", 96, OndaColumnKind.Date));
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Musteri), "Müşteri", 130) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Sehir), "Şehir", 96));
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Urun), "Ürün", 116) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Adet), "Adet", 60, OndaColumnKind.Number));
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Tutar), "Tutar", 172, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Durum), "Durum", 118, OndaColumnKind.Badge) { BadgeColor = StatusColor });
        _grid.Columns.Add(new OndaGridColumn(nameof(Order.Odendi), "Ödendi", 70, OndaColumnKind.Check));

        _stats = new[] { Stat("Toplam kayıt"), Stat("Yüklenen sayfa"), Stat("Son sorgu"), Stat("Bellek (yönetilen)") };

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _source.SelectedIndexChanged += (_, _) => Bind();
        _delay.SelectedIndexChanged += (_, _) => ApplyDelay();
        _fail.Click += (_, _) =>
        {
            _computed.FailNext = true;
            if (_queryable != null) _queryable.FailNext = true;
            _grid.RefreshData(); // sayfaları atar ve yeniden ister: ilk istek hata verir
        };
        _grid.DataLoaded += (_, e) => { _lastMs = e.ElapsedMs; _lastRows = e.Rows; UpdateStats(); };
        _grid.DataError += (_, _) => UpdateStats();
        _grid.ViewChanged += (_, _) => UpdateStats();
        _tick.Tick += (_, _) => UpdateStats();

        Controls.AddRange(new Control[] { _search, _source, _delay, _fail, _hint, _grid });
        foreach (var s in _stats) Controls.Add(s.card);
        ApplyDelay();
        Bind();
    }

    static (OndaCard, OndaLabel, OndaLabel) Stat(string caption)
    {
        var card = new OndaCard();
        var cap = new OndaLabel { Style = OndaLabelStyle.Caption, Text = caption, AutoSize = false };
        var val = new OndaLabel { Style = OndaLabelStyle.Title, Text = "—", AutoSize = false };
        card.Controls.Add(cap);
        card.Controls.Add(val);
        return (card, cap, val);
    }

    void ApplyDelay()
    {
        int ms = _delay.SelectedIndex switch { 0 => 0, 2 => 300, _ => 50 };
        _computed.DelayMs = ms;
        if (_queryable != null) _queryable.DelayMs = ms;
    }

    void Bind()
    {
        if (_source.SelectedIndex == 1)
        {
            _queryable ??= new QueryableOrders(Enumerable.Range(0, 200_000).Select(OrderProvider.Make).ToList());
            ApplyDelay();
            _grid.SetDataProvider(_queryable, pageSize: 100);
        }
        else _grid.SetDataProvider(_computed, pageSize: 100);
        _lastMs = 0;
        UpdateStats();
    }

    void UpdateStats()
    {
        var st = _grid.ServerStats;
        _stats[0].value.Text = _grid.ServerQuery == null ? "—" : $"{_grid.RowCount:N0}";
        _stats[1].value.Text = $"{st.LoadedPages:N0}  ·  {st.Fetches:N0} istek";
        _stats[2].value.Text = st.Fetches == 0 ? "—" : $"{_lastMs:N0} ms  ·  {_lastRows} satır";
        _stats[3].value.Text = $"{GC.GetTotalMemory(false) / 1048576.0:N0} MB";
    }

    public override void OnShown()
    {
        base.OnShown();
        _tick.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) _tick.Stop();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tick.Dispose();
        base.Dispose(disposing);
    }

    protected override void LayoutPage(Rectangle r)
    {
        int h = _search.Height;
        int segW = 340, delayW = 210;
        int searchW = Math.Max(220, r.Width - segW - delayW - 24);
        _search.SetBounds(r.X, r.Y, searchW, h);
        _source.SetBounds(_search.Right + 12, r.Y + (h - _source.Height) / 2, segW, _source.Height);
        _delay.SetBounds(_source.Right + 12, r.Y + (h - _delay.Height) / 2, delayW, _delay.Height);

        int y = r.Y + h + 14, tileH = 70, gap = 12;
        int tileW = (r.Width - _fail.Width - gap * 4) / 4;
        for (int i = 0; i < _stats.Length; i++)
        {
            var (card, cap, val) = _stats[i];
            card.SetBounds(r.X + i * (tileW + gap), y, tileW, tileH);
            cap.SetBounds(16, 12, tileW - 32, 18);
            val.SetBounds(16, 32, tileW - 32, 28);
        }
        _fail.Location = new Point(r.Right - _fail.Width, y + (tileH - _fail.Height) / 2);

        y += tileH + 12;
        _hint.SetBounds(r.X, y, r.Width, 20);
        y += 28;
        _grid.SetBounds(r.X, y, r.Width, Math.Max(220, r.Bottom - y));
    }

    static Color StatusColor(object? v) => (v as string) switch
    {
        "Teslim edildi" => OndaTheme.Colors.Success,
        "Kargoda" => OndaTheme.Colors.Info,
        "Hazırlanıyor" => OndaTheme.Colors.Warning,
        "İptal" => OndaTheme.Colors.Danger,
        _ => OndaTheme.Colors.TextMuted,
    };

    // ---------------- Veri ----------------

    public sealed class Order
    {
        public int Id { get; set; }
        public string No { get; set; } = "";
        public DateTime Tarih { get; set; }
        public string Musteri { get; set; } = "";
        public string Sehir { get; set; } = "";
        public string Urun { get; set; } = "";
        public int Adet { get; set; }
        public decimal Tutar { get; set; }
        public string Durum { get; set; } = "";
        public bool Odendi { get; set; }
    }

    /// <summary>
    /// 1.000.000 siparişi hiç saklamadan sunan sağlayıcı: her satır numarasından (belirlenimci) hesaplanır.
    /// Bir sorgu biçimi için yalnız satır numaraları (int[]) tutulur; sayfa istendiğinde o satırlar o an üretilir.
    /// </summary>
    sealed class OrderProvider(int count) : IOndaDataProvider<Order>
    {
        static readonly string[] Customers =
        {
            "Ege Yapı Malzemeleri A.Ş.", "Anadolu Kırtasiye Ltd.", "Marmara Gıda San.", "Karadeniz Tekstil", "Akdeniz Turizm A.Ş.", "Başkent Bilişim",
            "Toros Otomotiv", "Kapadokya Seramik", "Uludağ İçecek", "Trakya Tarım Ürünleri", "Boğaziçi Lojistik", "Ilgaz Mobilya", "Erciyes Makine",
            "Pamukkale Tekstil", "Fırat Enerji", "Van Gölü Balıkçılık", "Çukurova Pamuk", "Datça Zeytincilik", "Sakarya Döküm", "İzmir Liman Hizmetleri",
            "Konya Un Fabrikası", "Bursa İpek", "Mersin Narenciye", "Kayseri Pastırma", "Gaziantep Baklava Evi", "Rize Çay İşletmeleri", "Trabzon Fındık",
            "Edirne Peynircilik", "Eskişehir Lüle Taşı", "Afyon Mermer", "Denizli Havlu", "Manisa Üzüm", "Aydın İncir", "Muğla Bal", "Antalya Sera",
        };
        static readonly string[] Cities = { "İstanbul", "Ankara", "İzmir", "Bursa", "Antalya", "Konya", "Adana", "Gaziantep", "Kayseri", "Eskişehir", "Trabzon", "Samsun", "Denizli", "Mersin", "Şanlıurfa", "Diyarbakır" };
        static readonly (string name, decimal price)[] Products =
        {
            ("A4 fotokopi kâğıdı (5'li)", 649.90m), ("Lazer yazıcı toneri", 1890m), ("Ofis koltuğu", 7450m), ("Toplantı masası", 18900m), ("27\" monitör", 9850m),
            ("Kablosuz klavye-fare", 1290m), ("Dizüstü bilgisayar", 42500m), ("Çalışma lambası", 890m), ("Dosya dolabı", 6200m), ("Beyaz tahta 120×90", 2350m),
            ("Projeksiyon cihazı", 21400m), ("Kahve makinesi", 5600m), ("Su sebili", 3900m), ("Güvenlik kamerası", 2750m), ("Ağ anahtarı 24 port", 8300m),
            ("UPS 1500 VA", 6900m), ("Etiket yazıcı", 4300m), ("Barkod okuyucu", 2150m), ("Telsiz kulaklık", 3450m), ("Harici disk 2 TB", 3150m),
        };
        static readonly string[] Statuses = { "Hazırlanıyor", "Kargoda", "Teslim edildi", "Teslim edildi", "Teslim edildi", "İptal", "İade" };
        static readonly DateTime Start = new(2024, 1, 1, 8, 0, 0);

        readonly object _gate = new();
        string? _shape;
        int[] _view = Array.Empty<int>();
        double _sum;

        public int DelayMs { get; set; }
        public volatile bool FailNext;

        static ulong Mix(ulong x) { x += 0x9E3779B97F4A7C15UL; x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL; x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL; return x ^ (x >> 31); }

        /// <summary>i. siparişi üretir (aynı i her zaman aynı siparişi verir).</summary>
        public static Order Make(int i)
        {
            ulong h = Mix((ulong)i);
            var p = Products[(int)(h % (ulong)Products.Length)];
            int qty = 1 + (int)((h >> 8) % 24);
            return new Order
            {
                Id = i + 1,
                No = "SP-" + (i + 1).ToString("0000000"),
                Tarih = Start.AddMinutes(i * 1.5 + (int)((h >> 16) % 60)).Date,
                Musteri = Customers[(int)((h >> 24) % (ulong)Customers.Length)],
                Sehir = Cities[(int)((h >> 32) % (ulong)Cities.Length)],
                Urun = p.name,
                Adet = qty,
                Tutar = decimal.Round(p.price * qty * (1 - (int)((h >> 40) % 15) / 100m), 2),
                Durum = Statuses[(int)((h >> 48) % (ulong)Statuses.Length)],
                Odendi = ((h >> 56) & 3) != 0,
            };
        }

        static object? Value(Order o, string col) => col switch
        {
            nameof(Order.Id) => o.Id, nameof(Order.No) => o.No, nameof(Order.Tarih) => o.Tarih, nameof(Order.Musteri) => o.Musteri,
            nameof(Order.Sehir) => o.Sehir, nameof(Order.Urun) => o.Urun, nameof(Order.Adet) => o.Adet, nameof(Order.Tutar) => o.Tutar,
            nameof(Order.Durum) => o.Durum, nameof(Order.Odendi) => o.Odendi, _ => null,
        };

        static OndaFilterValueType TypeOf(string col) => col switch
        {
            nameof(Order.Tarih) => OndaFilterValueType.Date,
            nameof(Order.Adet) or nameof(Order.Tutar) or nameof(Order.Id) => OndaFilterValueType.Number,
            nameof(Order.Odendi) => OndaFilterValueType.Boolean,
            _ => OndaFilterValueType.Text,
        };

        public async Task<OndaDataPage<Order>> FetchAsync(OndaDataQuery query, CancellationToken ct)
        {
            if (DelayMs > 0) await Task.Delay(DelayMs, ct);
            if (FailNext) { FailNext = false; throw new TimeoutException("Sunucu 30 saniye içinde yanıt vermedi (deneme amaçlı hata)."); }
            int[] view; double sum;
            lock (_gate)
            {
                if (_shape != query.ShapeKey)
                {
                    (_view, _sum) = Build(query, ct);
                    _shape = query.ShapeKey;
                }
                view = _view; sum = _sum;
            }
            int skip = Math.Min(query.Skip, view.Length), take = Math.Min(query.Take, view.Length - skip);
            var items = new Order[take];
            for (int k = 0; k < take; k++) items[k] = Make(view[skip + k]);
            var totals = query.TotalColumns.Contains(nameof(Order.Tutar)) ? new Dictionary<string, double> { [nameof(Order.Tutar)] = sum } : null;
            return new OndaDataPage<Order>(items, view.Length, totals);
        }

        (int[] view, double sum) Build(OndaDataQuery q, CancellationToken ct)
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            var terms = q.Filters.Select(kv => (col: kv.Key, term: OndaFilterTerm.Parse(kv.Value, TypeOf(kv.Key), culture))).Where(t => t.term.Kind != OndaFilterKind.None).ToArray();
            var words = OndaText.Words(q.Search);
            string[] searchCols = { nameof(Order.No), nameof(Order.Musteri), nameof(Order.Sehir), nameof(Order.Urun), nameof(Order.Durum) };
            var list = new List<int>(terms.Length == 0 && words.Length == 0 ? count : 1024);
            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                if ((i & 0xFFFF) == 0) ct.ThrowIfCancellationRequested();
                if (terms.Length > 0 || words.Length > 0)
                {
                    var o = Make(i);
                    bool ok = true;
                    foreach (var t in terms) if (!t.term.Matches(Value(o, t.col), culture)) { ok = false; break; }
                    if (ok && words.Length > 0) ok = OndaText.MatchesAll(words, searchCols.Select(c => Value(o, c) as string));
                    if (!ok) continue;
                    sum += (double)o.Tutar;
                }
                else sum += (double)Make(i).Tutar;
                list.Add(i);
            }
            var view = list.ToArray();
            if (q.Sorts.Count > 0)
            {
                var s = q.Sorts[0];
                // tek sıralama anahtarı: satır başına bir sayı (metinler için havuzdaki sıra)
                var keys = new double[view.Length];
                for (int k = 0; k < view.Length; k++) keys[k] = SortKey(Make(view[k]), s.Column, culture);
                var idx = Enumerable.Range(0, view.Length).ToArray();
                Array.Sort(idx, (a, b) => { int r = keys[a].CompareTo(keys[b]); if (s.Descending) r = -r; return r != 0 ? r : view[a].CompareTo(view[b]); });
                view = idx.Select(k => view[k]).ToArray();
            }
            return (view, sum);
        }

        static readonly Dictionary<string, Dictionary<string, int>> Ranks = new();

        static double SortKey(Order o, string col, System.Globalization.CultureInfo culture)
        {
            switch (Value(o, col))
            {
                case DateTime d: return d.Ticks;
                case bool b: return b ? 1 : 0;
                case string str when col == nameof(Order.No): return o.Id;
                case string str:
                    lock (Ranks)
                    {
                        if (!Ranks.TryGetValue(col, out var r))
                        {
                            var pool = col switch
                            {
                                nameof(Order.Musteri) => Customers, nameof(Order.Sehir) => Cities, nameof(Order.Urun) => Products.Select(p => p.name).ToArray(),
                                _ => Statuses.Distinct().ToArray(),
                            };
                            var sorted = pool.Distinct().OrderBy(x => x, StringComparer.Create(culture, true)).ToList();
                            Ranks[col] = r = sorted.Select((x, k) => (x, k)).ToDictionary(t => t.x, t => t.k);
                        }
                        return r.TryGetValue(str, out int rank) ? rank : int.MaxValue;
                    }
                case object v: return OndaValues.ToNumber(v) ?? 0;
                default: return 0;
            }
        }
    }

    /// <summary>EF Core yerine: bellekteki IQueryable; yapay gecikme ve hata denemesiyle.</summary>
    sealed class QueryableOrders(List<Order> rows) : OndaQueryableDataProvider<Order>(rows.AsQueryable())
    {
        public int DelayMs { get; set; }
        public volatile bool FailNext;

        public override async Task<OndaDataPage<Order>> FetchAsync(OndaDataQuery query, CancellationToken cancellationToken)
        {
            if (DelayMs > 0) await Task.Delay(DelayMs, cancellationToken);
            if (FailNext) { FailNext = false; throw new InvalidOperationException("Veritabanı bağlantısı kesildi (deneme amaçlı hata)."); }
            return await base.FetchAsync(query, cancellationToken);
        }
    }
}
