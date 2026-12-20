using System.ComponentModel;

namespace Onda;

// Sunucu modu: grid kayıtları belleğe almaz; yalnız ekrandaki sayfaları IOndaDataProvider<T>'den ister (OndaPageCache).
// Toplam satır sağlayıcıdan gelir, kaydırma çubuğu tam boydur, gelmemiş satırlar iskelet olarak çizilir.
// Filtre satırı, başlıkla sıralama ve SearchText sorguya dönüşür (yazarken 250 ms gecikmeli).
// Satır düzenleme, ana-detay, gruplama ve satır sürükleme bu modda kapalıdır.
public partial class OndaGrid
{
    const int ServerDebounceMs = 250;
    const int ServerFadeMs = 220;

    IOndaServerSource? _srv;
    System.Windows.Forms.Timer? _srvTimer;
    OndaDataQuery? _srvPending;
    int _srvShownTotal = -1;   // sorgu değişirken eski toplam gösterilir (kaydırma çubuğu zıplamasın)
    bool _srvFading;
    Rectangle _srvRetryRect = Rectangle.Empty;

    /// <summary>Sağlayıcıdan sayfa istenmeye başlayınca (sunucu modu).</summary>
    public event EventHandler<OndaDataLoadEventArgs>? DataLoading;

    /// <summary>Sayfa gelince (sunucu modu): süre (ms), satır sayısı ve toplam satır.</summary>
    public event EventHandler<OndaDataLoadEventArgs>? DataLoaded;

    /// <summary>Sağlayıcı istisna fırlatınca (sunucu modu). Grid hata satırı ve "Yeniden dene" düğmesi gösterir.</summary>
    public event EventHandler<OndaDataLoadEventArgs>? DataError;

    /// <summary>
    /// Sunucu modunu açar: kayıtlar belleğe alınmaz, ekrandaki sayfalar <paramref name="provider"/>'dan asenkron istenir
    /// (son 12 sayfa önbellekte, kaydırma yönündeki sonraki sayfa önceden). Filtre satırı, başlıkla sıralama ve
    /// <see cref="SearchText"/> sorguya (<see cref="OndaDataQuery"/>) çevrilir; kolon adı = <see cref="OndaGridColumn.Field"/>.
    /// Kolon eklenmemişse <typeparamref name="T"/>'nin özelliklerinden üretilir. Satır düzenleme, ana-detay, gruplama ve satır
    /// sürükleme bu modda kapalıdır. <see cref="DataSource"/> atamak ya da <see cref="ClearDataProvider"/> sunucu modunu kapatır.
    /// </summary>
    /// <param name="provider">Sayfa sağlayıcı (<see cref="OndaQueryableDataProvider{T}"/>, <see cref="OndaListDataProvider{T}"/> ya da kendi sınıfınız).</param>
    /// <param name="pageSize">Bir istekteki satır sayısı (10–10000).</param>
    /// <example>
    /// <code>
    /// grid.SetDataProvider(new OndaQueryableDataProvider&lt;Siparis&gt;(db.Siparisler.AsNoTracking()), pageSize: 200);
    /// grid.DataLoaded += (_, e) =&gt; durum.Text = $"{e.TotalCount:N0} kayıt • {e.ElapsedMs:0} ms";
    /// </code>
    /// </example>
    public void SetDataProvider<T>(IOndaDataProvider<T> provider, int pageSize = 100)
    {
        if (provider == null) throw new ArgumentNullException(nameof(provider));
        DetachServer();
        RowDragEnd(false, false);
        EndFilterEdit();
        CancelEdit();
        ClearDetails(false);
        _source = null;
        RebindLive();
        _all = new List<object>();
        _data.SetSource(_all);
        _view = Array.Empty<object>();
        _rows.Clear();
        _changed.Clear();

        var props = TypeDescriptor.GetProperties(typeof(T));
        if (Columns.Count == 0 && AutoGenerateColumns && !IsSimple(typeof(T))) Generate(props);
        foreach (var c in Columns) c.Prop = c.Field.Length == 0 ? null : props.Find(c.Field, true);

        var src = new OndaServerSource<T>(provider, MathX.Clamp(pageSize, 10, 10000));
        src.Loading += OnServerLoading;
        src.Loaded += OnServerLoaded;
        src.Failed += OnServerFailed;
        _srv = src;
        _sel = -1;
        _scrollY = _targetY = 0;
        src.SetQuery(BuildServerQuery());
        ClampScroll();
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        ServerEnsureVisible();
    }

    /// <summary>Sunucu modunu kapatır; grid boşalır (yeniden <see cref="DataSource"/> atayın).</summary>
    public void ClearDataProvider()
    {
        if (!ServerMode) return;
        DetachServer();
        ApplyView();
    }

    /// <summary>Sunucu modundaki sağlayıcı (<see cref="IOndaDataProvider{T}"/>); kapalıysa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataProvider => _srv?.Provider;

    /// <summary>Sunucu modu açık mı.</summary>
    [Browsable(false)] public bool IsServerMode => _srv != null;

    /// <summary>Sunucu modunda sayfa önbelleğinin sayaçları (yüklenen sayfa, istek, isabet, son süre).</summary>
    [Browsable(false)] public OndaPageCacheStats ServerStats => _srv?.Stats ?? default;

    /// <summary>Sunucu modunda sağlayıcıya giden geçerli sorgu (sayfa bilgisi hariç); kapalıysa null.</summary>
    [Browsable(false)] public OndaDataQuery? ServerQuery => _srv?.Query;

    /// <summary>Sunucu modunda hatalı sayfaları yeniden ister (hata satırındaki "Yeniden dene" ile aynı).</summary>
    public void RetryDataLoad()
    {
        if (_srv == null) return;
        _srv.Retry();
        ServerAnimate();
        Invalidate();
    }

    // ---------------- İç durum ----------------

    bool ServerMode => _srv != null;

    // Pencere tutamacı yoksa (test, görünmeyen grid) animasyon zamanlayıcısına kaydolma; olay iş parçacığından gelebilir.
    void ServerAnimate() { if (IsHandleCreated && !IsDisposed) Animate(); }

    /// <summary>Kaydırma yüksekliği int sığsın diye sunucu modunda çizilebilen en fazla satır (38 px'te ~56 milyon).</summary>
    int MaxServerRows => int.MaxValue / Math.Max(1, RowPx) - 2;

    int ServerTotal => _srv?.TotalCount ?? Math.Max(0, _srvShownTotal);

    int SlotCount => ServerMode ? Math.Min(ServerTotal, MaxServerRows) : _rows.Count;

    Row Slot(int i) => ServerMode ? new Row(_srv!.TryGet(i, out var it) ? it : null, null) : _rows[i];

    int ServerContentH => SlotCount * RowPx;

    bool ServerKnown => _srv != null && (_srv.TotalCount != null || _srvShownTotal >= 0);

    internal bool ServerShimmer => _srv != null && (_srvFading || (_srv.LastError == null && (_srv.IsBusy || !ServerKnown)));

    int ServerIndexOf(object item) => _srv?.IndexOf(item) ?? -1;

    double ServerSum(OndaGridColumn col) =>
        _srv?.Totals is { } t && col.Field.Length > 0 && t.TryGetValue(col.Field, out var v) ? v : 0;

    string ServerCountText()
    {
        if (!ServerKnown) return LoadingText;
        var s = OndaStrings.Current;
        string text = OndaStrings.Format(s.RecordsFormat, ServerTotal);
        return _srv!.IsBusy ? text + "  •  " + s.ServerLoadingPage : text;
    }

    /// <summary>Grid durumundan (filtre satırı, sıralama, arama, toplam kolonları) sağlayıcı sorgusu.</summary>
    internal OndaDataQuery BuildServerQuery()
    {
        var cols = VisibleColumns.Where(c => c.Prop != null && c.Field.Length > 0).ToList();
        var sorts = _sortCol is { Prop: not null } sc && sc.Field.Length > 0 ? new[] { new OndaSortField(sc.Field, _sortDesc) } : null;
        return new OndaDataQuery(0, _srv?.PageSize ?? 100, sorts,
            cols.Where(c => c.FilterText.Trim().Length > 0).Select(c => new KeyValuePair<string, string>(c.Field, c.FilterText)),
            _search, cols.Select(c => c.Field), cols.Where(c => c.ShowTotal).Select(c => c.Field));
    }

    /// <summary>Yeni sorgu gecikmeli mi uygulanmalı: filtre ya da arama değiştiyse (yazarken) evet, yalnız sıralama değiştiyse hayır.</summary>
    internal static bool ShouldDebounce(OndaDataQuery current, OndaDataQuery next) =>
        !string.Equals(current.Search, next.Search, StringComparison.Ordinal) || !current.WithSort(null).WithTotals(null).SameShape(next.WithSort(null).WithTotals(null));

    void ServerApplyView()
    {
        if (_srv == null) return;
        if (_editCol != null) CancelEdit();
        var q = BuildServerQuery();
        if (_srvPending != null && _srvPending.SameShape(q)) { Invalidate(); return; }
        if (_srv.Query.SameShape(q)) { _srvTimer?.Stop(); _srvPending = null; Invalidate(); return; } // yazılan geri silindi
        if (ShouldDebounce(_srv.Query, q))
        {
            _srvPending = q;
            if (_srvTimer == null)
            {
                _srvTimer = new System.Windows.Forms.Timer { Interval = ServerDebounceMs };
                _srvTimer.Tick += (_, _) => { _srvTimer!.Stop(); if (_srvPending is { } p) ApplyServerQuery(p); };
            }
            _srvTimer.Stop();
            _srvTimer.Start();
            Invalidate();
            return;
        }
        ApplyServerQuery(q);
    }

    /// <summary>Sorguyu hemen uygular (gecikme beklemeden): sayfalar atılır, en üste kaydırılır.</summary>
    internal void ApplyServerQuery(OndaDataQuery q)
    {
        if (_srv == null) return;
        _srvTimer?.Stop();
        _srvPending = null;
        if (_srv.TotalCount is int t) _srvShownTotal = t;
        if (!_srv.SetQuery(q)) { Invalidate(); return; }
        int old = _sel;
        _sel = -1;
        ScrollTo(0, false);
        ClampScroll();
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        if (old >= 0) SelectionChanged?.Invoke(this, EventArgs.Empty);
        ServerEnsureVisible();
        ServerAnimate();
    }

    /// <summary>Bekleyen (gecikmeli) sorgu varsa hemen uygular. Testler ve "Enter'a basınca hemen ara" için.</summary>
    internal bool FlushServerQuery()
    {
        if (_srvPending is not { } p) return false;
        ApplyServerQuery(p);
        return true;
    }

    internal bool HasPendingServerQuery => _srvPending != null;

    // Test yardımcıları (arayüzsüz)
    internal bool IsServerRowLoaded(int index) => _srv != null && _srv.TryGet(index, out var it) && it != null;
    internal Exception? ServerError => _srv?.LastError;
    internal bool ServerTotalKnown => ServerKnown;

    void ServerRefresh()
    {
        if (_srv == null) return;
        if (_srv.TotalCount is int t) _srvShownTotal = t;
        _srv.Invalidate();
        ServerEnsureVisible();
        ServerAnimate();
        Invalidate();
    }

    /// <summary>Ekrandaki satır aralığını önbelleğe bildirir (eksik sayfalar istenir); aralığı döner.</summary>
    internal (int first, int last) ServerEnsureVisible()
    {
        if (_srv == null) return (0, -1);
        // yumuşak kaydırmanın hedefi: ara satırlar zaten geçilecek, hedef sayfa hemen istensin
        int first = Math.Max(0, (int)(_targetY / RowPx));
        int visible = Math.Max(1, DataHeight / Math.Max(1, RowPx) + 1);
        int last = first + visible;
        if (ServerKnown)
        {
            int n = SlotCount;
            if (n == 0 && _srv.TotalCount != null) return (0, -1);
            if (n > 0) { last = Math.Min(last, n - 1); first = Math.Min(first, Math.Max(0, n - 1)); }
        }
        _srv.EnsureRange(first, last);
        return (first, last);
    }

    void DetachServer()
    {
        if (_srv == null) return;
        var s = _srv;
        _srv = null;
        s.Loading -= OnServerLoading;
        s.Loaded -= OnServerLoaded;
        s.Failed -= OnServerFailed;
        s.Dispose();
        _srvTimer?.Stop();
        _srvPending = null;
        _srvShownTotal = -1;
        _srvFading = false;
        _srvRetryRect = Rectangle.Empty;
        _sel = -1;
        _scrollY = _targetY = 0;
    }

    // Önbellek olayları çağıranın bağlamında gelir (arayüz iş parçacığı); bağlam yoksa (test) arayüze aktarılır.
    void OnUi(Action a)
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }
        else a();
    }

    void OnServerLoading(OndaDataLoadEventArgs e) => OnUi(() =>
    {
        DataLoading?.Invoke(this, e);
        ServerAnimate();
        Invalidate();
    });

    void OnServerLoaded(OndaDataLoadEventArgs e) => OnUi(() =>
    {
        if (_srv == null) return;
        if (e.TotalCount != _srvShownTotal)
        {
            _srvShownTotal = e.TotalCount;
            if (_sel >= SlotCount) _sel = SlotCount - 1;
            ClampScroll();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
        int p = _srv.PageOf(_sel);
        if (_sel >= 0 && p == e.Page) SelectionChanged?.Invoke(this, EventArgs.Empty); // seçili satırın kaydı artık okunabilir
        _srvFading = OndaMotion.On;
        ServerAnimate();
        Invalidate();
        DataLoaded?.Invoke(this, e);
    });

    void OnServerFailed(OndaDataLoadEventArgs e) => OnUi(() =>
    {
        Invalidate();
        DataError?.Invoke(this, e);
    });

    bool ServerMouseDown(Point p)
    {
        if (_srv?.LastError == null || !_srvRetryRect.Contains(p)) return false;
        RetryDataLoad();
        return true;
    }

    /// <summary>Hata satırı (yeniden dene düğmesinin yeri) çizildi mi; testler için.</summary>
    internal Rectangle ServerRetryBounds => _srvRetryRect;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachServer();
            DisposeLive();
            try { _loadCts?.Cancel(); } catch (ObjectDisposedException) { }
            _srvTimer?.Dispose();
            _srvTimer = null;
        }
        base.Dispose(disposing);
    }

    // ---------------- Çizim ----------------

    void PaintServerRows(Graphics g, OndaPalette c)
    {
        var src = _srv!;
        var err = src.LastError;
        int total = SlotCount;
        bool known = ServerKnown;
        _srvRetryRect = Rectangle.Empty;
        if (known && src.TotalCount == 0 && !src.IsBusy && err == null) { PaintEmpty(g, c); return; }

        var dataRect = new Rectangle(0, DataTop, Width, DataHeight);
        var state = g.Save();
        g.IntersectClip(dataRect);
        using var sk = new SkeletonPaint(this, c);
        bool fading = false;
        if (!known)
        {
            ServerEnsureVisible();
            for (int r = 0; r < SkeletonRowCount; r++)
            {
                int y = DataTop + r * RowPx;
                if (y >= DataBottom) break;
                PaintSkeletonRow(g, sk, r, y);
            }
        }
        else
        {
            ServerEnsureVisible();
            int first = Math.Max(0, (int)(_scrollY / RowPx));
            int y = DataTop + first * RowPx - (int)_scrollY;
            using var rowLine = new Pen(ColorX.Alpha(c.Border, 110));
            var cols = ColumnRects(0, RowPx).ToList();
            var (fn, fw) = Frozen();
            for (int i = first; i < total && y < DataBottom; i++, y += RowPx)
            {
                if (src.TryGet(i, out var item) && item != null)
                {
                    bool stripe = Striped && i % 2 == 1 && RowTint?.Invoke(item) == null;
                    PaintItemRow(g, c, i, y, item, stripe, cols, fn, fw, rowLine, false);
                    long age = src.PageAge(src.PageOf(i));
                    if (OndaMotion.On && age >= 0 && age < ServerFadeMs)
                    {
                        // yerine oturma: yeni gelen satırlar iskeletten yumuşakça belirir
                        int a = (int)(200 * (1 - age / (double)ServerFadeMs));
                        using var fb = new SolidBrush(ColorX.Alpha(c.Surface, MathX.Clamp(a, 0, 255)));
                        g.FillRectangle(fb, 0, y, Width, RowPx - 1);
                        fading = true;
                    }
                }
                else
                {
                    if (i == _sel)
                    {
                        using (var b = new SolidBrush(ColorX.Alpha(c.Primary, Focused ? 38 : 24))) g.FillRectangle(b, 0, y, Width, RowPx);
                        using (var bar = new SolidBrush(c.Primary)) g.FillRectangle(bar, 0, y, Dpi(3), RowPx);
                    }
                    PaintSkeletonRow(g, sk, i, y);
                }
            }
        }
        g.Restore(state);
        _srvFading = fading;
        if (err != null) PaintServerError(g, c, err);
        if (ServerShimmer) ServerAnimate();
    }

    void PaintServerError(Graphics g, OndaPalette c, Exception err)
    {
        var str = OndaStrings.Current;
        int pad = Dpi(12);
        int right = Width - pad - (VBar ? ScrollW : 0);
        var box = new Rectangle(pad, DataTop + Dpi(10), Math.Max(Dpi(120), right - pad), Dpi(58));
        Gfx.FillRound(g, c.Surface, box, Dpi(8f));
        Gfx.FillRound(g, ColorX.Alpha(c.Danger, OndaTheme.Mode == OndaThemeMode.Light ? 18 : 34), box, Dpi(8f));
        Gfx.DrawRound(g, ColorX.Alpha(c.Danger, 120), box, Dpi(8f));

        var icon = new Rectangle(box.X + Dpi(12), box.Y + (box.Height - Dpi(32)) / 2, Dpi(32), Dpi(32));
        Gfx.FillRound(g, ColorX.Alpha(c.Danger, 40), icon, Dpi(16f));
        Gfx.Text(g, "", OndaTheme.IconFont, icon, c.Danger, Gfx.Center);

        string btn = str.ServerRetry;
        int bw = Gfx.Measure(btn, OndaTheme.FontSemibold).Width + Dpi(28), bh = Dpi(32);
        var b = new Rectangle(box.Right - Dpi(12) - bw, box.Y + (box.Height - bh) / 2, bw, bh);
        bool showBtn = b.X > icon.Right + Dpi(60);
        if (showBtn)
        {
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 34), b, Dpi(6f));
            Gfx.Text(g, btn, OndaTheme.FontSemibold, b, ColorX.Readable(c.Primary), Gfx.Center);
            _srvRetryRect = b;
        }
        else _srvRetryRect = box; // dar grid: kutunun tamamı düğme

        int tx = icon.Right + Dpi(12), tw = (showBtn ? b.X - Dpi(12) : box.Right - Dpi(12)) - tx;
        Gfx.Text(g, str.ServerLoadFailed, OndaTheme.FontSemibold, new Rectangle(tx, box.Y + Dpi(9), tw, Dpi(20)), c.Text);
        Gfx.Text(g, err.GetBaseException().Message, OndaTheme.FontSmall, new Rectangle(tx, box.Y + Dpi(30), tw, Dpi(18)), c.TextMuted);
    }
}

/// <summary>Grid generic olmadığından sunucu modu kaynağının türden bağımsız yüzü.</summary>
internal interface IOndaServerSource : IDisposable
{
    object Provider { get; }
    int PageSize { get; }
    OndaDataQuery Query { get; }
    int? TotalCount { get; }
    IReadOnlyDictionary<string, double>? Totals { get; }
    Exception? LastError { get; }
    bool IsBusy { get; }
    OndaPageCacheStats Stats { get; }
    bool TryGet(int index, out object? item);
    int IndexOf(object item);
    int PageOf(int index);
    long PageAge(int page);
    bool SetQuery(OndaDataQuery query);
    int EnsureRange(int first, int last);
    void Retry();
    void Invalidate();
    event Action<OndaDataLoadEventArgs>? Loading;
    event Action<OndaDataLoadEventArgs>? Loaded;
    event Action<OndaDataLoadEventArgs>? Failed;
}

/// <summary><see cref="OndaPageCache{T}"/>'i grid'e türden bağımsız sunan sarmalayıcı.</summary>
internal sealed class OndaServerSource<T> : IOndaServerSource
{
    readonly OndaPageCache<T> _cache;

    public OndaServerSource(IOndaDataProvider<T> provider, int pageSize, int capacity = 12, int maxConcurrent = 1)
    {
        _cache = new OndaPageCache<T>(provider, pageSize, capacity, maxConcurrent);
        _cache.PageLoading += (_, e) => Loading?.Invoke(e);
        _cache.PageLoaded += (_, e) => Loaded?.Invoke(e);
        _cache.PageFailed += (_, e) => Failed?.Invoke(e);
    }

    public OndaPageCache<T> Cache => _cache;
    public object Provider => _cache.Provider;
    public int PageSize => _cache.PageSize;
    public OndaDataQuery Query => _cache.Query;
    public int? TotalCount => _cache.TotalCount;
    public IReadOnlyDictionary<string, double>? Totals => _cache.Totals;
    public Exception? LastError => _cache.LastError;
    public bool IsBusy => _cache.IsBusy;
    public OndaPageCacheStats Stats => _cache.Stats;

    public bool TryGet(int index, out object? item)
    {
        if (_cache.TryGetItem(index, out var t)) { item = t; return true; }
        item = null;
        return false;
    }

    public int IndexOf(object item) => item is T t ? _cache.IndexOf(t) : -1;
    public int PageOf(int index) => _cache.PageOf(index);
    public long PageAge(int page) => _cache.PageAge(page);
    public bool SetQuery(OndaDataQuery query) => _cache.SetQuery(query);
    public int EnsureRange(int first, int last) => _cache.EnsureRange(first, last);
    public void Retry() => _cache.Retry();
    public void Invalidate() => _cache.Invalidate();

    public event Action<OndaDataLoadEventArgs>? Loading;
    public event Action<OndaDataLoadEventArgs>? Loaded;
    public event Action<OndaDataLoadEventArgs>? Failed;

    public void Dispose() => _cache.Dispose();
}
