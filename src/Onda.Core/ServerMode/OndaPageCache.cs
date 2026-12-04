using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Onda;

/// <summary>Sayfa yükleme olayının bilgisi (grid'in <c>DataLoading</c>, <c>DataLoaded</c>, <c>DataError</c> olayları da bunu taşır).</summary>
public sealed class OndaDataLoadEventArgs : EventArgs
{
    /// <param name="query">İstenen sayfanın sorgusu (Skip/Take dahil).</param>
    /// <param name="page">Sayfa numarası (0'dan).</param>
    /// <param name="rows">Gelen satır sayısı (yükleme başında 0).</param>
    /// <param name="totalCount">Filtreden geçen toplam satır (bilinmiyorsa -1).</param>
    /// <param name="elapsedMs">Sağlayıcı çağrısının süresi (ms; yükleme başında 0).</param>
    /// <param name="error">Hata (yalnız hata olayında).</param>
    public OndaDataLoadEventArgs(OndaDataQuery query, int page, int rows, int totalCount, double elapsedMs, Exception? error)
    {
        Query = query; Page = page; Rows = rows; TotalCount = totalCount; ElapsedMs = elapsedMs; Error = error;
    }

    /// <summary>İstenen sayfanın sorgusu.</summary>
    public OndaDataQuery Query { get; }

    /// <summary>Sayfa numarası (0'dan).</summary>
    public int Page { get; }

    /// <summary>Gelen satır sayısı.</summary>
    public int Rows { get; }

    /// <summary>Filtreden geçen toplam satır sayısı (bilinmiyorsa -1).</summary>
    public int TotalCount { get; }

    /// <summary>Sağlayıcı çağrısının süresi (milisaniye).</summary>
    public double ElapsedMs { get; }

    /// <summary>Sağlayıcının fırlattığı istisna (hata olayında).</summary>
    public Exception? Error { get; }
}

/// <summary>Sayfa önbelleğinin anlık sayaçları (canlı gösterge ve testler için).</summary>
public readonly struct OndaPageCacheStats
{
    /// <param name="loadedPages">Bellekteki sayfa sayısı.</param>
    /// <param name="pendingRequests">Süren (ya da sırada bekleyen) istek sayısı.</param>
    /// <param name="fetches">Sağlayıcıya giden toplam istek.</param>
    /// <param name="hits">Önbellekten karşılanan sayfa istekleri.</param>
    /// <param name="cancelled">İptal edilen istekler.</param>
    /// <param name="lastFetchMs">Son başarılı isteğin süresi (ms).</param>
    public OndaPageCacheStats(int loadedPages, int pendingRequests, long fetches, long hits, long cancelled, double lastFetchMs)
    {
        LoadedPages = loadedPages; PendingRequests = pendingRequests; Fetches = fetches; Hits = hits; Cancelled = cancelled; LastFetchMs = lastFetchMs;
    }

    /// <summary>Bellekteki sayfa sayısı.</summary>
    public int LoadedPages { get; }

    /// <summary>Süren ya da sırada bekleyen istek sayısı.</summary>
    public int PendingRequests { get; }

    /// <summary>Sağlayıcıya giden toplam istek sayısı.</summary>
    public long Fetches { get; }

    /// <summary>Önbellekten karşılanan sayfa istekleri.</summary>
    public long Hits { get; }

    /// <summary>İptal edilen istek sayısı.</summary>
    public long Cancelled { get; }

    /// <summary>Son başarılı isteğin süresi (milisaniye).</summary>
    public double LastFetchMs { get; }
}

/// <summary>
/// Sunucu modunun sayfa önbelleği: son <see cref="Capacity"/> sayfayı tutar (en eski kullanılan atılır), aynı sorgu biçimi için
/// bir sayfayı ikinci kez istemez, aynı anda istenen sayfayı tek isteğe indirir, kaydırma yönünde bir sonraki sayfayı önceden ister,
/// ekrandan çıkan sayfaların süren isteklerini <see cref="CancellationToken"/> ile iptal eder. Sorgu biçimi
/// (<see cref="OndaDataQuery.ShapeKey"/>) değişince her şey geçersiz olur.
/// </summary>
/// <typeparam name="T">Satır türü.</typeparam>
/// <remarks>
/// Olaylar, çağıranın eşitleme bağlamında (WinForms'ta arayüz iş parçacığı) tetiklenir. Sağlayıcı iş parçacığı havuzunda çağrılır,
/// böylece eşzamanlı yazılmış bir sağlayıcı da arayüzü dondurmaz.
/// </remarks>
public sealed class OndaPageCache<T> : IDisposable
{
    sealed class Entry
    {
        public Entry(IReadOnlyList<T> items, long tick) { Items = items; Tick = tick; LoadedAt = Clock.ElapsedMilliseconds; }
        public readonly IReadOnlyList<T> Items;
        public long Tick;
        public readonly long LoadedAt;
    }

    sealed class Request
    {
        public Request(int page, int generation) { Page = page; Generation = generation; }
        public readonly int Page, Generation;
        public readonly CancellationTokenSource Cts = new CancellationTokenSource();
        public Task<OndaDataPage<T>?>? Task;
    }

    static readonly Stopwatch Clock = Stopwatch.StartNew();

    readonly object _lock = new object();
    readonly IOndaDataProvider<T> _provider;
    readonly SemaphoreSlim _gate;
    readonly Dictionary<int, Entry> _pages = new Dictionary<int, Entry>();
    readonly Dictionary<int, Request> _inflight = new Dictionary<int, Request>();
    readonly HashSet<int> _failed = new HashSet<int>();
    HashSet<int> _wanted = new HashSet<int>();
    OndaDataQuery _query;
    int _generation, _lastFirst = -1, _direction = 1;
    long _tick, _fetches, _hits, _cancelled;
    double _lastMs;
    int? _total;
    IReadOnlyDictionary<string, double>? _totals;
    bool _disposed;

    /// <param name="provider">Veri sağlayıcı.</param>
    /// <param name="pageSize">Sayfa boyu (satır; en az 1).</param>
    /// <param name="capacity">Bellekte tutulan en fazla sayfa (en az 2).</param>
    /// <param name="maxConcurrentFetches">Sağlayıcıya aynı anda en fazla kaç istek gider. EF Core DbContext eşzamanlı sorgu kaldırmaz; varsayılan 1.</param>
    public OndaPageCache(IOndaDataProvider<T> provider, int pageSize = 100, int capacity = 12, int maxConcurrentFetches = 1)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        PageSize = Math.Max(1, pageSize);
        Capacity = Math.Max(2, capacity);
        _gate = new SemaphoreSlim(Math.Max(1, maxConcurrentFetches));
        _query = new OndaDataQuery(0, PageSize);
    }

    /// <summary>Veri sağlayıcı.</summary>
    public IOndaDataProvider<T> Provider => _provider;

    /// <summary>Sayfa boyu (satır).</summary>
    public int PageSize { get; }

    /// <summary>Bellekte tutulan en fazla sayfa.</summary>
    public int Capacity { get; }

    /// <summary>Geçerli sorgu biçimi (Skip = 0, Take = <see cref="PageSize"/>).</summary>
    public OndaDataQuery Query { get { lock (_lock) return _query; } }

    /// <summary>Filtreden geçen toplam satır; ilk sayfa gelene kadar null.</summary>
    public int? TotalCount { get { lock (_lock) return _total; } }

    /// <summary>Sağlayıcının verdiği kolon toplamları (yoksa null).</summary>
    public IReadOnlyDictionary<string, double>? Totals { get { lock (_lock) return _totals; } }

    /// <summary>Son hata (yeniden denenene ya da sorgu değişene kadar); yoksa null.</summary>
    public Exception? LastError { get; private set; }

    /// <summary>Süren istek var mı.</summary>
    public bool IsBusy { get { lock (_lock) return _inflight.Count > 0; } }

    /// <summary>Anlık sayaçlar.</summary>
    public OndaPageCacheStats Stats { get { lock (_lock) return new OndaPageCacheStats(_pages.Count, _inflight.Count, _fetches, _hits, _cancelled, _lastMs); } }

    /// <summary>Bir sayfa istenmeye başlayınca.</summary>
    public event EventHandler<OndaDataLoadEventArgs>? PageLoading;

    /// <summary>Bir sayfa gelince.</summary>
    public event EventHandler<OndaDataLoadEventArgs>? PageLoaded;

    /// <summary>Sağlayıcı istisna fırlatınca (iptal hata sayılmaz).</summary>
    public event EventHandler<OndaDataLoadEventArgs>? PageFailed;

    /// <summary>Satırın sayfa numarası.</summary>
    public int PageOf(int index) => index < 0 ? -1 : index / PageSize;

    /// <summary>
    /// Sorgu biçimini değiştirir. Biçim değiştiyse (sayfa dışında bir şey) bütün sayfalar atılır, süren istekler iptal edilir ve
    /// true döner; aynıysa hiçbir şey yapmaz. Sorgunun Skip/Take değerleri önemsizdir.
    /// </summary>
    public bool SetQuery(OndaDataQuery query)
    {
        if (query == null) throw new ArgumentNullException(nameof(query));
        lock (_lock)
        {
            if (_query.SameShape(query)) return false;
            _query = query.WithPage(0, PageSize);
            ResetLocked(keepTotal: false);
            return true;
        }
    }

    /// <summary>Bütün sayfaları atar ve süren istekleri iptal eder (veri değişince); sorgu aynı kalır.</summary>
    public void Invalidate()
    {
        lock (_lock) ResetLocked(keepTotal: false);
    }

    void ResetLocked(bool keepTotal)
    {
        _generation++;
        foreach (var r in _inflight.Values) { try { r.Cts.Cancel(); } catch (ObjectDisposedException) { } _cancelled++; }
        _inflight.Clear();
        _pages.Clear();
        _failed.Clear();
        _wanted = new HashSet<int>();
        _lastFirst = -1;
        _direction = 1;
        LastError = null;
        if (!keepTotal) { _total = null; _totals = null; }
    }

    /// <summary>Sayfa bellekte mi.</summary>
    public bool IsPageLoaded(int page) { lock (_lock) return _pages.ContainsKey(page); }

    /// <summary>Sayfa için istek sürüyor mu.</summary>
    public bool IsPageLoading(int page) { lock (_lock) return _inflight.ContainsKey(page); }

    /// <summary>Sayfanın gelişinden bu yana geçen süre (ms); sayfa yoksa -1. Yerine oturma animasyonu için.</summary>
    public long PageAge(int page)
    {
        lock (_lock) return _pages.TryGetValue(page, out var e) ? Clock.ElapsedMilliseconds - e.LoadedAt : -1;
    }

    /// <summary>Satır bellekteyse döner (kullanım zamanını tazeler).</summary>
    public bool TryGetItem(int index, out T item)
    {
        item = default!;
        if (index < 0) return false;
        lock (_lock)
        {
            if (!_pages.TryGetValue(index / PageSize, out var e)) return false;
            int i = index % PageSize;
            if (i >= e.Items.Count) return false;
            e.Tick = ++_tick;
            item = e.Items[i];
            return true;
        }
    }

    /// <summary>Bellekteki satırlar arasında öğenin satır numarası (yoksa -1).</summary>
    public int IndexOf(T item, IEqualityComparer<T>? comparer = null)
    {
        comparer ??= EqualityComparer<T>.Default;
        lock (_lock)
        {
            foreach (var kv in _pages)
                for (int i = 0; i < kv.Value.Items.Count; i++)
                    if (comparer.Equals(kv.Value.Items[i], item)) return kv.Key * PageSize + i;
        }
        return -1;
    }

    /// <summary>
    /// Ekrandaki satır aralığını bildirir: eksik sayfaları ister, kaydırma yönündeki bir sonraki sayfayı önceden ister ve artık
    /// gerekmeyen sayfaların süren isteklerini iptal eder. Her çizimde çağrılabilir; gereksiz istek göndermez. İstenen sayfa sayısını döner.
    /// </summary>
    public int EnsureRange(int firstIndex, int lastIndex)
    {
        var start = new List<Request>();
        lock (_lock)
        {
            if (_disposed) return 0;
            if (lastIndex < firstIndex) { int s = firstIndex; firstIndex = lastIndex; lastIndex = s; }
            firstIndex = Math.Max(0, firstIndex);
            if (_total is int total)
            {
                if (total == 0) return 0;
                lastIndex = Math.Min(lastIndex, total - 1);
                firstIndex = Math.Min(firstIndex, total - 1);
            }
            if (_lastFirst >= 0 && firstIndex != _lastFirst) _direction = firstIndex > _lastFirst ? 1 : -1;
            _lastFirst = firstIndex;

            int p0 = PageOf(firstIndex), p1 = PageOf(Math.Max(firstIndex, lastIndex));
            var wanted = new HashSet<int>();
            for (int p = p0; p <= p1; p++) wanted.Add(p);
            int pre = _direction > 0 ? p1 + 1 : p0 - 1;
            int lastPage = _total is int t2 ? (t2 - 1) / PageSize : int.MaxValue;
            if (pre >= 0 && pre <= lastPage) wanted.Add(pre);

            // ekrandan çıkan sayfaların istekleri gereksiz: iptal
            foreach (var kv in _inflight.Where(kv => !wanted.Contains(kv.Key)).ToList())
            {
                try { kv.Value.Cts.Cancel(); } catch (ObjectDisposedException) { }
                _inflight.Remove(kv.Key);
                _cancelled++;
            }
            _wanted = wanted;

            foreach (int p in wanted.OrderBy(p => p == pre ? 1 : 0).ThenBy(p => p))
            {
                if (_pages.TryGetValue(p, out var e)) { e.Tick = ++_tick; continue; }
                if (_inflight.ContainsKey(p) || _failed.Contains(p)) continue;
                var r = new Request(p, _generation);
                _inflight[p] = r;
                start.Add(r);
            }
        }
        foreach (var r in start) r.Task = RunAsync(r);
        return start.Count;
    }

    /// <summary>
    /// Sayfayı ister ve gelmesini bekler; bellekteyse hemen döner, istek sürüyorsa aynı isteği bekler. İptal ya da sorgu değişirse null.
    /// </summary>
    public Task<OndaDataPage<T>?> GetPageAsync(int page)
    {
        if (page < 0) throw new ArgumentOutOfRangeException(nameof(page));
        Request r;
        lock (_lock)
        {
            if (_pages.TryGetValue(page, out var e))
            {
                e.Tick = ++_tick;
                _hits++;
                return Task.FromResult<OndaDataPage<T>?>(new OndaDataPage<T>(e.Items, _total ?? e.Items.Count, _totals));
            }
            if (_inflight.TryGetValue(page, out var running) && running.Task != null) { _hits++; return running.Task; }
            _failed.Remove(page);
            r = new Request(page, _generation);
            _inflight[page] = r;
            _wanted.Add(page);
        }
        r.Task = RunAsync(r);
        return r.Task;
    }

    /// <summary>Hatalı sayfaları yeniden ister (ekrandaki aralık son <see cref="EnsureRange"/> çağrısından alınır).</summary>
    public void Retry()
    {
        List<int> again;
        lock (_lock)
        {
            again = _failed.ToList();
            _failed.Clear();
            LastError = null;
            if (again.Count == 0 && _wanted.Count == 0) again.Add(0);
        }
        foreach (int p in again) _ = GetPageAsync(p);
    }

    async Task<OndaDataPage<T>?> RunAsync(Request r)
    {
        var token = r.Cts.Token;
        OndaDataQuery q;
        lock (_lock) q = _query.WithPage(r.Page * PageSize, PageSize);
        bool entered = false;
        try
        {
            await _gate.WaitAsync(token);
            entered = true;
            token.ThrowIfCancellationRequested();
            lock (_lock) _fetches++;
            PageLoading?.Invoke(this, new OndaDataLoadEventArgs(q, r.Page, 0, TotalCount ?? -1, 0, null));
            var sw = Stopwatch.StartNew();
            var page = await Task.Run(() => _provider.FetchAsync(q, token), token);
            sw.Stop();
            if (page == null) throw new InvalidOperationException("Sağlayıcı null sayfa döndü.");
            token.ThrowIfCancellationRequested();
            lock (_lock)
            {
                if (r.Generation != _generation || _disposed) return null; // sorgu değişti
                if (_inflight.TryGetValue(r.Page, out var cur) && ReferenceEquals(cur, r)) _inflight.Remove(r.Page);
                _pages[r.Page] = new Entry(page.Items, ++_tick);
                _total = page.TotalCount;
                if (page.Totals != null) _totals = page.Totals;
                _lastMs = sw.Elapsed.TotalMilliseconds;
                Evict();
            }
            PageLoaded?.Invoke(this, new OndaDataLoadEventArgs(q, r.Page, page.Items.Count, page.TotalCount, sw.Elapsed.TotalMilliseconds, null));
            return page;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            lock (_lock) if (_inflight.TryGetValue(r.Page, out var cur) && ReferenceEquals(cur, r)) { _inflight.Remove(r.Page); _cancelled++; }
            return null;
        }
        catch (Exception ex)
        {
            bool current;
            lock (_lock)
            {
                current = r.Generation == _generation && !_disposed;
                if (_inflight.TryGetValue(r.Page, out var cur) && ReferenceEquals(cur, r)) _inflight.Remove(r.Page);
                if (current) { _failed.Add(r.Page); LastError = ex; }
            }
            if (current) PageFailed?.Invoke(this, new OndaDataLoadEventArgs(q, r.Page, 0, TotalCount ?? -1, 0, ex));
            return null;
        }
        finally
        {
            if (entered) _gate.Release();
            r.Cts.Dispose();
        }
    }

    // En eski kullanılan sayfayı at; ekranda (ya da önden yüklemede) olan sayfalar korunur.
    void Evict()
    {
        while (_pages.Count > Capacity)
        {
            int victim = -1;
            long oldest = long.MaxValue;
            foreach (var kv in _pages)
                if (!_wanted.Contains(kv.Key) && kv.Value.Tick < oldest) { oldest = kv.Value.Tick; victim = kv.Key; }
            if (victim < 0) break;
            _pages.Remove(victim);
        }
    }

    /// <summary>Süren istekleri iptal eder; önbellek artık istek göndermez.</summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            ResetLocked(keepTotal: true);
            _disposed = true;
        }
    }
}
