using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;

namespace Onda;

// Canlı bağlama: DataSource'un değişikliklerini (IBindingList, INotifyCollectionChanged, öğelerin INotifyPropertyChanged'i) dinler.
// Olaylar birleştirilir (~16 ms) ve arayüz iş parçacığında tek seferde uygulanır; seçim, kaydırma, sıralama, filtre ve arama korunur.
public partial class OndaGrid
{
    const int LiveThrottleMs = 16, LiveBusyRetryMs = 120;
    const int LivePaint = 1, LiveView = 2, LiveData = 4;

    sealed class RefComparer : IEqualityComparer<INotifyPropertyChanged>
    {
        public static readonly RefComparer Instance = new();
        public bool Equals(INotifyPropertyChanged? x, INotifyPropertyChanged? y) => ReferenceEquals(x, y);
        public int GetHashCode(INotifyPropertyChanged o) => RuntimeHelpers.GetHashCode(o);
    }

    bool _live = true;
    IBindingList? _liveBinding;
    INotifyCollectionChanged? _liveNotify;
    bool _liveItemsViaList;
    HashSet<INotifyPropertyChanged>? _itemSubs;
    readonly object _liveLock = new();
    int _liveFlags;
    bool _liveQueued;
    System.Windows.Forms.Timer? _liveTimer;
    readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>
    /// Veri kaynağı değişince (BindingList, DataTable/DataView, BindingSource, ObservableCollection, INotifyPropertyChanged öğeler)
    /// grid kendiliğinden yenilenir. Seçim, kaydırma konumu, sıralama, filtre ve arama korunur; art arda gelen olaylar tek çizimde birleşir.
    /// Kapatılırsa kaynak değişince <see cref="RefreshData"/> elle çağrılmalıdır.
    /// </summary>
    [Category("Onda"), DefaultValue(true)]
    public bool LiveUpdates
    {
        get => _live;
        set
        {
            if (_live == value) return;
            _live = value;
            RebindLive();
            if (value && _source != null && !ServerMode) RefreshData();
        }
    }

    bool OnOwnerThread => Environment.CurrentManagedThreadId == _ownerThread;

    object? LiveList() => _source switch
    {
        DataTable dt => dt.DefaultView,
        DataSet ds when ds.Tables.Count > 0 => ds.Tables[0].DefaultView,
        IListSource ls => ls.GetList(),
        string => null,
        var other => other,
    };

    // Dinlenen kaynağı (yeniden) bağlar; önceki abonelikler kalkar.
    void RebindLive()
    {
        UnbindLiveList();
        if (!_live || _source == null || ServerMode) { DropItemSubs(); return; }
        var list = LiveList();
        if (list is IBindingList { SupportsChangeNotification: true } bl)
        {
            bl.ListChanged += OnLiveListChanged;
            _liveBinding = bl;
            _liveItemsViaList = true;
        }
        else
        {
            _liveItemsViaList = false;
            if (list is INotifyCollectionChanged nc) { nc.CollectionChanged += OnLiveCollectionChanged; _liveNotify = nc; }
        }
        if (_liveItemsViaList) DropItemSubs();
    }

    void UnbindLiveList()
    {
        if (_liveBinding != null) { _liveBinding.ListChanged -= OnLiveListChanged; _liveBinding = null; }
        if (_liveNotify != null) { _liveNotify.CollectionChanged -= OnLiveCollectionChanged; _liveNotify = null; }
    }

    void DropItemSubs()
    {
        if (_itemSubs == null) return;
        foreach (var n in _itemSubs) n.PropertyChanged -= OnLiveItemChanged;
        _itemSubs = null;
    }

    // Sınıfı bırakırken: bütün abonelikler ve bekleyen zamanlayıcı.
    void DisposeLive()
    {
        UnbindLiveList();
        DropItemSubs();
        lock (_liveLock) { _liveFlags = 0; _liveQueued = false; }
        _liveTimer?.Dispose();
        _liveTimer = null;
    }

    // Veri yeniden okununca: bekleyen bildirimler eskidir; öğe abonelikleri güncel listeye göre eşitlenir.
    void LiveReset() { lock (_liveLock) _liveFlags = 0; }

    void SyncItemSubscriptions()
    {
        if (!_live || _liveItemsViaList || ServerMode) { DropItemSubs(); return; }
        HashSet<INotifyPropertyChanged>? now = null;
        foreach (var o in LiveRows)
            if (o is INotifyPropertyChanged n) (now ??= new HashSet<INotifyPropertyChanged>(RefComparer.Instance)).Add(n);
        if (_itemSubs != null)
            foreach (var n in _itemSubs)
                if (now == null || !now.Contains(n)) n.PropertyChanged -= OnLiveItemChanged;
        if (now != null)
            foreach (var n in now)
                if (_itemSubs == null || !_itemSubs.Contains(n)) n.PropertyChanged += OnLiveItemChanged;
        _itemSubs = now;
    }

    void OnLiveListChanged(object? sender, ListChangedEventArgs e)
    {
        if (e.ListChangedType == ListChangedType.ItemChanged) QueueLive(ItemChangeFlag(e.PropertyDescriptor?.Name));
        else QueueLive(LiveData);
    }

    void OnLiveCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => QueueLive(LiveData);

    void OnLiveItemChanged(object? sender, PropertyChangedEventArgs e) => QueueLive(ItemChangeFlag(e.PropertyName));

    // Tek öğe değişti: yalnız çizim yeter, ama sıralanan/filtrelenen/aranan/toplanan kolon değiştiyse görünüm yeniden uygulanır.
    // Başka iş parçacığında kolon yapısına dokunulmaz; tutucu davranılır.
    int ItemChangeFlag(string? name)
    {
        if (!OnOwnerThread) return LiveView;
        bool all = string.IsNullOrEmpty(name);
        bool searching = _searchWords.Length > 0;
        foreach (var c in Columns)
        {
            if (!all && !string.Equals(c.Field, name, StringComparison.Ordinal)) continue;
            if (all && !(c == _sortCol || c == _groupCol || c.ShowTotal || c.FilterText.Trim().Length > 0 || searching)) continue;
            if (c == _sortCol || c == _groupCol || c.ShowTotal || (c.Visible && (searching || c.FilterText.Trim().Length > 0))) return LiveView;
            if (!c.Visible && c.FilterText.Trim().Length > 0) return LiveView;
        }
        return LivePaint;
    }

    void QueueLive(int flags)
    {
        if (IsDisposed || ServerMode) return;
        lock (_liveLock)
        {
            _liveFlags |= flags;
            if (_liveQueued || !IsHandleCreated) return;
            _liveQueued = true;
        }
        if (OnOwnerThread) { StartLiveTimer(LiveThrottleMs); return; }
        try { BeginInvoke(new Action(() => StartLiveTimer(LiveThrottleMs))); }
        catch (InvalidOperationException) { lock (_liveLock) _liveQueued = false; }
    }

    void StartLiveTimer(int interval)
    {
        if (IsDisposed) return;
        if (_liveTimer == null)
        {
            _liveTimer = new System.Windows.Forms.Timer();
            _liveTimer.Tick += (_, _) => { _liveTimer!.Stop(); FlushLive(); };
        }
        _liveTimer.Stop();
        _liveTimer.Interval = interval;
        _liveTimer.Start();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        bool pending;
        lock (_liveLock) { pending = _liveFlags != 0 && !_liveQueued; if (pending) _liveQueued = true; }
        if (pending) StartLiveTimer(LiveThrottleMs);
    }

    /// <summary>Bekleyen kaynak değişikliklerini hemen uygular (normalde ~16 ms içinde kendiliğinden uygulanır).</summary>
    internal void FlushLive()
    {
        if (IsDisposed) return;
        int f;
        lock (_liveLock)
        {
            f = _liveFlags;
            if (f == 0) { _liveQueued = false; return; }
            // hücre yazılırken yapı değişirse düzenleme kaybolur: görünümü yenilemeyi düzenleme bitene dek beklet
            if (_editCol != null && (f & ~LivePaint) != 0)
            {
                _liveFlags = f & ~LivePaint;
                _liveQueued = true;
            }
            else { _liveFlags = 0; _liveQueued = false; }
        }
        if (_editCol != null && (f & ~LivePaint) != 0)
        {
            Invalidate();
            StartLiveTimer(LiveBusyRetryMs);
            return;
        }
        if ((f & LiveData) != 0) RefreshData();
        else if ((f & LiveView) != 0) ApplyView();
        else Invalidate();
        _peek?.DataChanged();
    }

    // Pencere yokken (henüz gösterilmemiş grid) zamanlayıcı çalışmaz: okuyan yer bekleyen değişikliği o an uygular.
    void SyncLive()
    {
        if (_liveFlags != 0 && !IsHandleCreated && !IsDisposed && OnOwnerThread) FlushLive();
    }

    /// <summary>Test: hücreyi düzenleme kutusu olmadan yazar.</summary>
    internal bool TestSetCell(object item, OndaGridColumn col, object? value) => SetCellValue(item, col, value);
    /// <summary>Test: bekleyen canlı güncelleme bayrakları (1 çizim, 2 görünüm, 4 veri).</summary>
    internal int LivePending { get { lock (_liveLock) return _liveFlags; } }
    /// <summary>Test: kaynak listeye abone mi.</summary>
    internal bool LiveListBound => _liveBinding != null || _liveNotify != null;
    /// <summary>Test: abone olunan INotifyPropertyChanged öğe sayısı.</summary>
    internal int LiveItemSubscriptions => _itemSubs?.Count ?? 0;
    /// <summary>Test: görünür kolon önbelleğinin içeriği.</summary>
    internal IReadOnlyList<OndaGridColumn> VisibleColumnsCached => VisCols;

    // Hücreye yazar. DataView/BindingSource üstündeki DataRowView satır düzenleme durumunda kalmasın diye hemen onaylanır
    // (DataView'ın ItemChanged bildirimi de bu sırada çıkar).
    static void WriteCell(PropertyDescriptor prop, object item, object? value)
    {
        prop.SetValue(item, value);
        if (item is DataRowView drv) drv.EndEdit();
    }
}
