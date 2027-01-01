using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Onda;

/// <summary>
/// Sanal çizimli veri tablosu: filtre satırı, çoklu kelime arama (vurgulu), sıralama,
/// satır içi düzenleme ve değişiklik takibi, toplamlar, rozet/ilerleme/onay hücreleri,
/// yumuşak kaydırma ve kolon boyutlandırma. List&lt;T&gt;, BindingList, DataTable destekler.
/// Gruplama (grup toplamlarıyla) ve Excel'e aktarma Onda Pro'dadır.
/// </summary>
[ToolboxItem(true), DefaultEvent("RowActivated")]
public partial class OndaGrid : OndaControl, IOndaAccessible
{
    int ScrollW => Dpi(10);
    int ResizeGrip => Dpi(5);
    int CellPad => Dpi(12);

    /// <summary>Satır yüksekliği (cihaz pikseli): mantıksal <see cref="RowHeight"/> DPI'a göre ölçeklenir.</summary>
    internal int RowPx => RowHeightFor(_rowH, DeviceDpi);

    /// <summary>Mantıksal satır yüksekliğini verilen DPI'a çevirir (testler için DPI parametreli).</summary>
    internal static int RowHeightFor(int logicalRowHeight, int dpi) => OndaDpi.ScaleFor(logicalRowHeight, dpi);

    /// <summary>Kolon genişliği (cihaz pikseli): <see cref="OndaGridColumn.Width"/> mantıksaldır.</summary>
    int ColW(OndaGridColumn c) => c.Fill ? FillW(c) : Dpi(c.Width);

    /// <summary>Fill kolonu: diğer kolonlardan artan genişliği (Fill kolonları arasında eşit) alır; Width en küçük değerdir.</summary>
    int FillW(OndaGridColumn c)
    {
        int fixedW = 0, fills = 0;
        foreach (var x in Columns)
        {
            if (!x.Visible) continue;
            if (x.Fill) fills++; else fixedW += Dpi(x.Width);
        }
        int rest = Width - ScrollW - fixedW;
        return Math.Max(Dpi(c.Width), fills > 0 ? rest / fills : 0);
    }

    // Grup satırları açık sürümde hiç oluşmaz; bu alanları Onda Pro (gruplama) doldurur.
#pragma warning disable CS0649
    sealed class GroupInfo
    {
        public string Text = "";
        public int Count;
        public bool Collapsed;
        public readonly Dictionary<OndaGridColumn, double> Sums = new();
    }
    OndaGridColumn? _groupCol;
#pragma warning restore CS0649

    // Detay yer tutucusu: açılan satırın altındaki her satır dilimi (Item/Group null, Detail dolu).
    // Pro'nun iki parametreli kullanımı ve Deconstruct'ı değişmez; Detail isteğe bağlı üçüncü parametre.
    readonly record struct Row(object? Item, GroupInfo? Group)
    {
        public DetailSlot? Detail { get; }
        public Row(object? item, GroupInfo? group, DetailSlot? detail) : this(item, group) { Detail = detail; }
    }

    sealed class DetailSlot(object owner, int index, int count)
    {
        public readonly object Owner = owner;
        public readonly int Index = index, Count = count;
    }

    // Açık bir ana satırın detay durumu: iç grid, ilk yer tutucunun satır indeksi, kapladığı satır sayısı.
    sealed class DetailState
    {
        public OndaGrid? Grid;
        public int Start = -1, Rows, InnerH;
        public Rectangle Clip = Rectangle.Empty;
    }

    const int MaxDetailRows = 8;
    readonly Dictionary<object, DetailState> _details = new();
    OndaGrid? _parentGrid;
    Func<object, object?>? _detailSource;

    object? _source;
    List<object> _all = new();
    IReadOnlyList<object> _view = Array.Empty<object>();
    // Filtre, arama, sıralama ve toplamlar Onda.Core'daki ortak motorda; grid yalnız çizer ve girişi yönetir.
    readonly OndaDataView<object, OndaGridColumn> _data;
    readonly List<Row> _rows = new();
    int _sel = -1, _hoverRow = -1, _hoverHeader = -1, _curCol;
    float _scrollY, _targetY;
    int _scrollX;
    OndaGridColumn? _sortCol;
    bool _sortDesc;
    readonly HashSet<string> _collapsed = new();
    string _search = "";
    string[] _searchWords = Array.Empty<string>();

    readonly TextBox _filterBox = new() { BorderStyle = BorderStyle.None, Visible = false };
    OndaGridColumn? _filterCol;

    readonly TextBox _editBox = new() { BorderStyle = BorderStyle.None, Visible = false };
    OndaGridColumn? _editCol;
    object? _editItem;
    bool _editError;
    readonly HashSet<(object item, OndaGridColumn col)> _changed = new();

    OndaGridColumn? _resizeCol;
    int _resizeStartX, _resizeStartW;
    int _dragBar; // 0 yok, 1 dikey, 2 yatay
    int _dragStart;
    float _dragStartScroll;
    bool _overVBar, _overHBar;

    // başlık sürükleyerek kolon sıralama
    OndaGridColumn? _hdrCol;
    int _hdrDownX, _hdrGrab, _dragX, _dropIdx = -1;
    bool _reordering;
    int _frozenCount;
    bool _allowReorder = true;

    public OndaGrid()
    {
        _data = new OndaDataView<object, OndaGridColumn>((it, c) => GetValue(c, it), (it, c) => GetText(c, it));
        Size = new Size(Dpi(600), Dpi(360));
        TabStop = true;
        Controls.Add(_filterBox);
        Controls.Add(_editBox);
        _filterBox.TextChanged += (_, _) =>
        {
            if (_filterCol == null) return;
            _filterCol.FilterText = _filterBox.Text;
            ApplyView();
        };
        _filterBox.KeyDown += FilterKeyDown;
        _filterBox.LostFocus += (_, _) => EndFilterEdit();
        _editBox.KeyDown += EditKeyDown;
        _editBox.TextChanged += (_, _) => { if (_editError) { _editError = false; Invalidate(); } };
        _editBox.LostFocus += (_, _) => { if (_editCol != null && !CommitEdit()) CancelEdit(); };
    }

    // ---------------- Olaylar ----------------

    /// <summary>Satıra çift tıklanınca veya Enter'a basılınca (düzenleme kapalıyken).</summary>
    public event EventHandler<OndaRowEventArgs>? RowActivated;
    /// <summary>Seçili satır değişince.</summary>
    public event EventHandler? SelectionChanged;
    /// <summary>Filtre/arama/sıralama/gruplama sonrası görünen satırlar değişince.</summary>
    public event EventHandler? ViewChanged;
    /// <summary>Hücre değeri yazılmadan önce. e.Cancel = true ve e.Error ile reddedin.</summary>
    public event EventHandler<OndaCellEventArgs>? CellValidating;
    /// <summary>Hücre değeri değiştikten sonra.</summary>
    public event EventHandler<OndaCellEventArgs>? CellValueChanged;
    /// <summary>Kolon başlığı sürüklenerek yeri değiştirilince.</summary>
    public event EventHandler? ColumnsReordered;
    /// <summary>Bir satırın detayı açılınca (ana-detay).</summary>
    public event EventHandler<OndaRowEventArgs>? DetailExpanded;
    /// <summary>Bir satırın detayı kapanınca (ana-detay).</summary>
    public event EventHandler<OndaRowEventArgs>? DetailCollapsed;

    // ---------------- Özellikler ----------------

    /// <summary>Grid kolonları; veri bağlanmadan önce doldurulur.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaGridColumn> Columns { get; } = new();

    /// <summary>Gösterilecek kayıtlar (liste, <c>DataTable</c> vb.); atanınca grid yenilenir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource { get => _source; set { DetachServer(); _source = value; ClearDetails(false); RebindLive(); RefreshData(); } }

    bool _showFilter = true, _showFooter = true, _showBorder = true, _striped = true, _showHeader = true, _allowEdit;
    int _rowH = 38, _headerH = 42;

    /// <summary>Kolon tanımlanmamışsa veri kaynağının özelliklerinden kolonları kendiliğinden üretir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool AutoGenerateColumns { get; set; } = true;
    /// <summary>Kolon başlığının altındaki filtre satırını gösterir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool ShowFilterRow { get => _showFilter; set { _showFilter = value; EndFilterEdit(); Invalidate(); } }
    /// <summary>Altta satır sayısı ve kolon toplamlarının göründüğü şeridi gösterir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool ShowFooter { get => _showFooter; set { _showFooter = value; Invalidate(); } }
    /// <summary>Gridin dış çerçevesini çizer.</summary>
    [Category("Onda"), DefaultValue(true)] public bool ShowBorder { get => _showBorder; set { _showBorder = value; Invalidate(); } }
    /// <summary>Tek ve çift satırlara dönüşümlü arka plan verir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool Striped { get => _striped; set { _striped = value; Invalidate(); } }
    /// <summary>Kolon başlık satırını gösterir.</summary>
    [Category("Onda"), DefaultValue(true)] public bool ShowHeader { get => _showHeader; set { _showHeader = value; Invalidate(); } }
    /// <summary>Satır yüksekliği (piksel); en az 20.</summary>
    [Category("Onda"), DefaultValue(38)] public int RowHeight { get => _rowH; set { _rowH = Math.Max(20, value); if (_details.Count > 0) RebuildRows(); ClampScroll(); Invalidate(); } }
    /// <summary>Kolon başlık satırının yüksekliği (piksel).</summary>
    [Category("Onda"), DefaultValue(42)] public int HeaderHeight { get => _headerH; set { _headerH = value; Invalidate(); } }
    /// <summary>
    /// Soldaki ilk N görünür kolon yatay kaydırmada yerinde kalır (çok geniş kullanılırsa
    /// gridin yarısından fazlasını kaplayanlar sabitlenmez).
    /// </summary>
    [Category("Onda"), DefaultValue(0)]
    public int FrozenColumnCount
    {
        get => _frozenCount;
        set
        {
            int v = Math.Max(0, value);
            if (v == _frozenCount) return;
            _frozenCount = v; EndFilterEdit(); EndEdit(); ClampScroll(); Invalidate();
            RaiseLayoutChanged();
        }
    }
    /// <summary>Başlığı sürükleyerek kolon sırasını değiştirmeye izin verir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowColumnReorder { get => _allowReorder; set => _allowReorder = value; }
    /// <summary>Boş listede görünen yazı; boş bırakılırsa <see cref="OndaStrings.NoRecords"/>.</summary>
    [Category("Onda"), DefaultValue("")] public string EmptyText { get; set; } = "";
    /// <summary><see cref="OndaColumnKind.Money"/> kolonlarında tutarın yanında gösterilen para birimi simgesi; boşsa simge yazılmaz.</summary>
    [Category("Onda"), DefaultValue("₺")] public string CurrencySymbol { get; set; } = "₺";
    /// <summary>Fare üzerindeki satırı seçer (açılır listeler için).</summary>
    [Category("Onda"), DefaultValue(false)] public bool HoverSelect { get; set; }
    /// <summary>Filtre sonrası seçim yoksa ilk satırı seç.</summary>
    [Category("Onda"), DefaultValue(false)] public bool AutoSelectFirst { get; set; }

    /// <summary>
    /// Satır içi düzenleme: F2, Enter, çift tık veya doğrudan yazmaya başlayınca hücre düzenlenir.
    /// ←/→ hücre değiştirir, Tab sonraki hücre, Esc vazgeçer. Onay kutuları tek tıkla değişir.
    /// </summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowEdit { get => _allowEdit; set { _allowEdit = value; if (!value) CancelEdit(); Invalidate(); } }

    /// <summary>Satıra özel arka plan tonu (örn. riskli kayıtlar kırmızımsı).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, Color?>? RowTint { get; set; }

    /// <summary>Bütün kolonlarda arar. Boşlukla ayrılan her kelime bir yerde geçmeli.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SearchText
    {
        get => _search;
        set
        {
            _search = value ?? "";
            _data.SearchText = _search;
            _searchWords = _data.SearchWords.ToArray();
            ApplyView();
        }
    }

    /// <summary>Filtre ve aramadan geçen kayıtlar (grup başlıkları hariç).</summary>
    [Browsable(false)] public IReadOnlyList<object> VisibleRows { get { SyncLive(); return _view; } }
    /// <summary>Filtre ve aramadan geçen kayıt sayısı.</summary>
    [Browsable(false)] public int RowCount { get { SyncLive(); return ServerMode ? ServerTotal : _view.Count; } }
    /// <summary>Filtre ve aramadan bağımsız toplam kayıt sayısı (sunucu kipinde sunucunun bildirdiği toplam).</summary>
    [Browsable(false)] public int TotalCount { get { SyncLive(); return ServerMode ? ServerTotal : _all.Count; } }
    /// <summary>Filtreden bağımsız, gridin tuttuğu bütün kayıtlar.</summary>
    [Browsable(false)] public IReadOnlyList<object> AllRows { get { SyncLive(); return _all; } }
    /// <summary>Kaydedilmemiş hücre değişikliği var mı.</summary>
    [Browsable(false)] public bool HasChanges => _changed.Count > 0;
    /// <summary>Kaydedilmemiş hücre değişikliği olan satır sayısı.</summary>
    [Browsable(false)] public int ChangeCount => _changed.Count;

    /// <summary>Ekrandaki satır sırası (grup başlıkları dahil).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get { SyncLive(); return _sel; }
        set
        {
            int v = SlotCount == 0 ? -1 : MathX.Clamp(value, -1, SlotCount - 1);
            if (v >= 0 && Slot(v).Detail != null) v = SkipDetail(v, -1); // detay alanı seçilmez, ana satıra gider
            if (v == _sel) return;
            EndEdit();
            _sel = v;
            if (!_keepMarks) ResetMarksToFocus();
            if (v >= 0) EnsureVisible(v);
            Invalidate();
            if (!_quietSelection) SelectionChanged?.Invoke(this, EventArgs.Empty);
            if (v >= 0) { A11yNotify(AccessibleEvents.SelectionAdd, v); A11yNotify(AccessibleEvents.Focus, v); }
        }
    }

    /// <summary>Seçili kayıt (grup başlığı seçiliyse null).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get { SyncLive(); return _sel >= 0 && _sel < SlotCount ? Slot(_sel).Item : null; }
        set => SelectedIndex = value == null ? -1 : IndexOfItem(value);
    }

    int IndexOfItem(object item)
    {
        if (ServerMode) return ServerIndexOf(item);
        for (int i = 0; i < _rows.Count; i++) if (ReferenceEquals(_rows[i].Item, item) || Equals(_rows[i].Item, item)) return i;
        return -1;
    }

    // Görünür kolonlar: önbellek, her erişimde yeniden doğrulanır (Columns değişince ya da bir kolonun Visible değeri değişince yenilenir)
    List<OndaGridColumn> _visCache = new();

    List<OndaGridColumn> VisCols
    {
        get
        {
            var cache = _visCache;
            int j = 0;
            bool same = true;
            var cols = Columns;
            for (int i = 0; i < cols.Count; i++)
            {
                var c = cols[i];
                if (!c.Visible) continue;
                if (j >= cache.Count || !ReferenceEquals(cache[j], c)) { same = false; break; }
                j++;
            }
            if (same && j == cache.Count) return cache;
            var fresh = new List<OndaGridColumn>(cols.Count);
            for (int i = 0; i < cols.Count; i++) if (cols[i].Visible) fresh.Add(cols[i]);
            return _visCache = fresh;
        }
    }
    IEnumerable<OndaGridColumn> VisibleColumns => VisCols;

    // ---------------- Ana-detay ----------------

    /// <summary>
    /// Satır nesnesinden detay listesini verir (DataSource'un kabul ettiği her şey: List, DataTable, DataView...).
    /// Atandığında her satırın soluna ▸/▾ oku gelir; açılan satırın altında iç bir OndaGrid çizilir.
    /// null: ana-detay kapalı. Değişince açık detaylar kapanır.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<object, object?>? DetailSource
    {
        get => _detailSource;
        set
        {
            if (_detailSource == value) return;
            _detailSource = value;
            ClearDetails(false);
            RebuildRows();
        }
    }

    /// <summary>
    /// Her açılan detay grid'ini yapılandırır (kolon ekleme, toplam...). DataSource bundan sonra atanır;
    /// kolon eklenmezse otomatik üretilir. Kolonlardan biri toplam gösteriyorsa alt çubuk kendiliğinden açılır.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<OndaGrid>? DetailGridSetup { get; set; }

    /// <summary>Ana-detay açık mı (<see cref="DetailSource"/> atanmış mı).</summary>
    [Browsable(false)] public bool HasDetails => _detailSource != null && !ServerMode;

    int Gutter => Dpi(28);

    OndaGridColumn? FirstVisible
    {
        get { foreach (var c in Columns) if (c.Visible) return c; return null; }
    }

    // Ok yuvası ilk görünür kolonun sol kenarındadır: o kolonun içeriği bu kadar sağa kayar.
    int Lead(OndaGridColumn col) => ReferenceEquals(col, FirstVisible) ? (HasDetails ? Gutter : 0) + RowHandleW : 0;

    /// <summary>Satırın detayı açık mı.</summary>
    public bool IsExpanded(object item) => item != null && _details.ContainsKey(item);

    /// <summary>Satırın detayını açar (kayıt görünümde yoksa da açık kalır; DetailSource yoksa etkisiz).</summary>
    public void ExpandRow(object item) => SetExpanded(item, true);

    /// <summary>Satırın detayını kapatır.</summary>
    public void CollapseRow(object item) => SetExpanded(item, false);

    /// <summary>Satırın detayını açar ya da kapatır.</summary>
    public void ToggleRow(object item) => SetExpanded(item, !IsExpanded(item));

    /// <summary>Açık bütün detayları kapatır.</summary>
    public void CollapseAllDetails() => ClearDetails(true);

    void SetExpanded(object item, bool on)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        if (!HasDetails || IsExpanded(item) == on) return;
        if (on)
        {
            if (!_all.Contains(item)) return;
            _details[item] = new DetailState();
        }
        else
        {
            DisposeDetail(_details[item]);
            _details.Remove(item);
        }
        RebuildRows();
        int idx = IndexOfItem(item);
        if (on && idx >= 0 && _details.TryGetValue(item, out var st)) RevealDetail(idx, st.Rows);
        var args = new OndaRowEventArgs(item, idx);
        if (on) DetailExpanded?.Invoke(this, args); else DetailCollapsed?.Invoke(this, args);
    }

    // Açılan detay alanı görünür kalsın ama ana satır da ekrandan çıkmasın.
    void RevealDetail(int ownerIndex, int rows)
    {
        float top = ownerIndex * RowPx, bottom = (ownerIndex + 1 + rows) * RowPx;
        if (bottom > _targetY + DataHeight) ScrollTo(Math.Min(bottom - DataHeight, top));
    }

    void ClearDetails(bool notify)
    {
        if (_details.Count == 0) return;
        var items = _details.Keys.ToList();
        foreach (var st in _details.Values) DisposeDetail(st);
        _details.Clear();
        if (!notify) return; // çağıran satırları yeniden kurar
        RebuildRows();
        foreach (var it in items) DetailCollapsed?.Invoke(this, new OndaRowEventArgs(it, IndexOfItem(it)));
    }

    void DisposeDetail(DetailState st)
    {
        if (st.Grid == null) return;
        Controls.Remove(st.Grid);
        st.Grid.Dispose();
        st.Grid = null;
    }

    // Kaynak yenilenince: kaynaktan kalkan nesnelerin detayı silinir, kalanların listesi yeniden okunur.
    void RefreshDetails()
    {
        if (_details.Count == 0) return;
        var alive = new HashSet<object>(_all);
        foreach (var k in _details.Keys.Where(k => !alive.Contains(k)).ToList())
        {
            DisposeDetail(_details[k]);
            _details.Remove(k);
        }
        if (_detailSource == null) return;
        foreach (var kv in _details)
            if (kv.Value.Grid is { } g) g.DataSource = _detailSource(kv.Key);
    }

    // Filtre/sıralama çalıştırmadan satır listesini yeniden kurar (detay açma/kapama).
    void RebuildRows()
    {
        if (_editCol != null) CancelEdit();
        var selItem = SelectedItem;
        BuildRows();
        _sel = selItem != null ? IndexOfItem(selItem) : -1;
        PruneMarks();
        ClampScroll();
        Invalidate();
    }

    OndaGrid CreateDetailGrid(object item)
    {
        var g = new OndaGrid
        {
            ShowFilterRow = false,
            ShowFooter = false,
            Striped = _striped,
            RowHeight = Math.Max(28, _rowH - 6),
            HeaderHeight = Math.Max(30, _headerH - 8),
            CurrencySymbol = CurrencySymbol,
            Visible = false,
        };
        g._parentGrid = this;
        DetailGridSetup?.Invoke(g);
        if (!g.ShowFooter && g.Columns.Any(c => c.ShowTotal)) g.ShowFooter = true;
        g.DataSource = _detailSource!(item);
        Controls.Add(g);
        return g;
    }

    // İç grid'i hazırlar, yüksekliğini ve kapladığı satır sayısını (RowHeight katı) hesaplar.
    void PrepareDetail(object item, DetailState st)
    {
        st.Grid ??= CreateDetailGrid(item);
        st.InnerH = st.Grid.PreferredHeightFor(MaxDetailRows, DeviceDpi);
        st.Rows = Math.Max(1, (st.InnerH + Dpi(16) + RowPx - 1) / RowPx);
    }

    // Satır listesinde açık satırların altına yer tutucu satırlar ekler (gruplu ya da düz fark etmez; grup satırlarına eklenmez).
    void InsertDetailRows()
    {
        foreach (var st in _details.Values) st.Start = -1;
        if (_details.Count == 0) return;
        var tmp = new List<Row>(_rows.Count + 16);
        foreach (var r in _rows)
        {
            tmp.Add(r);
            if (r.Item is { } it && r.Group == null && r.Detail == null && _details.TryGetValue(it, out var st))
            {
                PrepareDetail(it, st);
                st.Start = tmp.Count;
                for (int k = 0; k < st.Rows; k++) tmp.Add(new Row(null, null, new DetailSlot(it, k, st.Rows)));
            }
        }
        _rows.Clear();
        _rows.AddRange(tmp);
    }

    void ScanDetailStarts()
    {
        foreach (var st in _details.Values) st.Start = -1;
        for (int i = 0; i < _rows.Count; i++)
            if (_rows[i].Detail is { Index: 0 } s && _details.TryGetValue(s.Owner, out var st)) st.Start = i;
    }

    // İç grid'leri yer tutucu satırların üstüne yerleştirir; veri alanının dışına taşan kısmı kırpar (kaydırma/yeniden boyutlama).
    void LayoutDetails()
    {
        if (_details.Count == 0) return;
        var dataRect = new Rectangle(0, DataTop, Width, DataHeight);
        bool scanned = false;
        foreach (var kv in _details)
        {
            var st = kv.Value;
            if (st.Grid is not { } g) continue;
            if (st.Start >= 0 && !scanned && (st.Start >= _rows.Count || !Equals(_rows[st.Start].Detail?.Owner, kv.Key)))
            {
                ScanDetailStarts();
                scanned = true;
            }
            if (st.Start < 0) { if (g.Visible) g.Visible = false; continue; }

            int areaTop = DataTop + st.Start * RowPx - (int)_scrollY;
            int x = Gutter + RowHandleW;
            int w = Math.Max(Dpi(60), Width - x - Dpi(8) - (VBar ? ScrollW : 0));
            int y = areaTop + (st.Rows * RowPx - st.InnerH) / 2;
            var full = new Rectangle(x, y, w, st.InnerH);
            var vis = Rectangle.Intersect(full, dataRect);
            if (vis.Width <= 0 || vis.Height <= 0) { if (g.Visible) g.Visible = false; continue; }

            var shown = RtlRect(full); // sağdan sola: ana-detay içeriği de yansır
            if (g.Bounds != shown) g.Bounds = shown;
            var clip = vis == full ? Rectangle.Empty : new Rectangle(0, vis.Y - full.Y, full.Width, vis.Height);
            if (clip != st.Clip)
            {
                st.Clip = clip;
                g.Region = clip.IsEmpty ? null : new Region(clip);
            }
            if (!g.Visible) g.Visible = true;
        }
    }

    int SkipDetail(int i, int dir)
    {
        while (i >= 0 && i < SlotCount && Slot(i).Detail != null) i += dir;
        return i >= 0 && i < SlotCount ? i : -1;
    }

    /// <summary>Verilen x ilk kolondaki ok yuvasının üstünde mi.</summary>
    internal bool ArrowHit(int x)
    {
        var first = FirstVisible;
        if (first == null || !HasDetails || ColumnAt(x) != first) return false;
        int ax = ColumnRect(first).X + RowHandleW;
        return x >= ax && x < ax + Gutter;
    }

    // Test yardımcıları
    internal int HitRow(int y) => RowAt(y);
    internal bool IsDetailRow(int index) => index >= 0 && index < SlotCount && Slot(index).Detail != null;
    internal int RowSlotCount => SlotCount;
    internal int RowIndexOf(object item) => IndexOfItem(item);
    internal int DetailRowsOf(object item) => _details.TryGetValue(item, out var s) ? s.Rows : 0;
    internal OndaGrid? DetailGridOf(object item) => _details.TryGetValue(item, out var s) ? s.Grid : null;
    internal int DataTopPx => DataTop;
    internal int ArrowRight => ColumnRect(FirstVisible!).X + RowHandleW + Gutter;

    // ---------------- Veri ----------------

    /// <summary>Veri kaynağını yeniden okur (kayıt ekleyip sildikten sonra çağırın).</summary>
    public void RefreshData()
    {
        if (ServerMode) { ServerRefresh(); return; }
        CancelEdit();
        IEnumerable? list = _source switch
        {
            DataTable dt => dt.DefaultView,
            DataSet ds when ds.Tables.Count > 0 => ds.Tables[0].DefaultView,
            IListSource ls => ls.GetList(),
            string => null,
            IEnumerable e => e,
            _ => null,
        };
        LiveReset();
        _all = list?.Cast<object>().ToList() ?? new List<object>();
        ApplyPastRows();
        _data.SetSource(_all);

        PropertyDescriptorCollection? props = list is ITypedList tl ? tl.GetItemProperties(null) : ElementProps(list);
        if (Columns.Count == 0 && AutoGenerateColumns) Generate(props);
        foreach (var c in Columns)
            c.Prop = c.Field.Length == 0 ? null : props?.Find(c.Field, true);
        if (_changed.Count > 0 && _past == null) { var alive = new HashSet<object>(_all); _changed.RemoveWhere(x => !alive.Contains(x.item)); }
        SyncItemSubscriptions();
        if (_defaultLayout == null && Columns.Count > 0) _defaultLayout = SaveLayout();
        RefreshDetails();
        ApplyView();
    }

    PropertyDescriptorCollection? ElementProps(IEnumerable? list)
    {
        if (list == null) return null;
        var t = list.GetType().GetInterfaces().Concat(new[] { list.GetType() })
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];
        if (t == null || t == typeof(object)) t = _all.FirstOrDefault()?.GetType();
        if (t == null || IsSimple(t)) return null;
        return TypeDescriptor.GetProperties(t);
    }

    static bool IsSimple(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime) || t == typeof(Guid) ||
#if NET6_0_OR_GREATER
            t == typeof(DateOnly) ||
#endif
             t == typeof(TimeSpan);
    }

    void Generate(PropertyDescriptorCollection? props)
    {
        if (props == null)
        {
            if (_all.Count > 0) Columns.Add(new OndaGridColumn("", OndaStrings.Current.Value, 200));
            return;
        }
        // Tasarımcıyla aynı kurallar (Onda.Design.OndaDesignModel): okunur başlık ("MusteriAdi" → "Musteri Adi"),
        // tutar/fiyat adlı ondalıklar para kolonu, salt okunur özellik düzenlenmez
        foreach (PropertyDescriptor p in props)
        {
            if (!p.IsBrowsable || !IsSimple(p.PropertyType)) continue;
            var col = Onda.Design.OndaDesignModel.ColumnFor(p);
            int measured = OndaDpi.Unscale(Gfx.Measure(col.Caption, OndaTheme.FontSemibold).Width, DeviceDpi) + 40;
            col.Width = Math.Max(Math.Max(col.Kind == OndaColumnKind.Text ? 140 : 100, measured), Math.Min(col.Width, 140));
            Columns.Add(col);
        }
    }

    /// <summary>Satırdan kolonun ham değerini okur; alan adı boşsa satırın kendisini döndürür.</summary>
    public object? GetValue(OndaGridColumn col, object item)
    {
        if (col.Prop != null) return _past != null && _past.TryGetValue(item, col, out var then) ? then : col.ReadValue(item);
        return col.Field.Length == 0 ? item : null;
    }

    /// <summary>Hücrenin kolon biçimine göre ekranda görünen metnini döndürür.</summary>
    public string GetText(OndaGridColumn col, object item) => FormatValue(col, GetValue(col, item));

    internal string FormatValue(OndaGridColumn col, object? v)
    {
        if (col.Formatter != null) return col.Formatter(v);
        if (v is null or DBNull) return "";
        var cul = CultureInfo.CurrentCulture;
        if (col.Format != null && v is IFormattable f) return f.ToString(col.Format, cul);
        return col.Kind switch
        {
            OndaColumnKind.Money when v is IFormattable m => m.ToString("N2", cul) + (CurrencySymbol.Length > 0 ? " " + CurrencySymbol : ""),
            OndaColumnKind.Number when v is double or float or decimal => ((IFormattable)v).ToString("#,0.##", cul),
            OndaColumnKind.Number when v is IFormattable n => n.ToString("N0", cul),
            OndaColumnKind.Check => v is true ? OndaStrings.Current.Yes : OndaStrings.Current.No,
            _ => v switch
            {
                DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("dd.MM.yyyy", cul) : d.ToString("dd.MM.yyyy HH:mm", cul),
                IFormattable x => x.ToString(null, cul),
                _ => v.ToString() ?? "",
            },
        };
    }

    static double? ToDouble(object? v) => OndaValues.ToNumber(v);

    /// <summary>
    /// Arama anahtarı: küçük harf + Türkçe karakterleri sadeleştirir (İ/I/ı→i, ş→s, ğ→g, ü→u, ö→o, ç→c).
    /// Harf harf çevrildiği için uzunluk değişmez; vurgulama konumu korunur. (<see cref="OndaText.Fold"/>)
    /// </summary>
    public static string Fold(string s) => OndaText.Fold(s);

    /// <summary>Filtre, arama, sıralama ve gruplamayı yeniden uygular.</summary>
    public void ApplyView()
    {
        if (ServerMode) { ServerApplyView(); return; }
        if (_editCol != null) CancelEdit();
        if (_rdActive) RowDragEnd(false, false);
        var selItem = SelectedItem;
        _data.Culture = CultureInfo.CurrentCulture;
        _data.ClearFilters();
        foreach (var c in VisibleColumns)
            if (c.FilterText.Trim().Length > 0) _data.SetFilter(c, c.FilterText, c.IsNumeric);
        _data.SearchColumns = VisCols;
        _data.Sort(_sortCol, _sortDesc);
        _view = _data.Refresh();

        BuildRows();

        int old = _sel;
        _sel = selItem != null ? IndexOfItem(selItem) : -1;
        if (_sel < 0 && AutoSelectFirst && _rows.Count > 0) _sel = _rows.FindIndex(r => r.Item != null);
        bool marksChanged = PruneMarks();
        ClampScroll();
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        if (old != _sel || !Equals(selItem, SelectedItem) || marksChanged) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    void BuildRows()
    {
        _rows.Clear();
        bool built = false;
        BuildGroupedRows(ref built);
        if (!built)
            foreach (var it in _view) _rows.Add(new Row(it, null));
        InsertDetailRows();
    }

    // Uzantı noktaları: Onda Pro (gruplama) bunları doldurur; açık sürümde derleyici çağrıları kaldırır.
    partial void BuildGroupedRows(ref bool built);
    partial void ToggleGroup(GroupInfo g);
    partial void PaintGroupRow(Graphics g, OndaPalette c, GroupInfo grp, Rectangle rr, bool selected, List<(OndaGridColumn col, Rectangle r)> cols);

    static int CompareValues(object? a, object? b) => OndaValues.Compare(a, b, CultureInfo.CurrentCulture);

    /// <summary>Kolona göre sıralar (null: sıralamayı kaldırır).</summary>
    public void Sort(OndaGridColumn? col, bool descending = false)
    {
        bool changed = _sortCol != col || (col != null && _sortDesc != descending);
        _sortCol = col; _sortDesc = descending;
        ApplyView();
        if (changed) RaiseLayoutChanged();
    }

    /// <summary>Bütün filtreleri ve aramayı temizler.</summary>
    public void ClearFilters()
    {
        EndFilterEdit();
        foreach (var c in Columns) c.FilterText = "";
        SearchText = "";
    }

    /// <summary>Kolonun filtreden geçen satırlardaki toplamı (sunucu kipinde sunucudan gelen toplam).</summary>
    public double Sum(OndaGridColumn col) => ServerMode ? ServerSum(col) : _data.Sum(col);

    /// <summary>Değişiklik işaretlerini temizler (kaydettikten sonra çağırın).</summary>
    public void AcceptChanges() { _changed.Clear(); Invalidate(); }

    // ---------------- Ölçüler / kaydırma ----------------

    int HeaderH => ShowHeader ? Dpi(HeaderHeight) + BandH : 0;
    int FilterH => ShowFilterRow && ShowHeader ? Dpi(38) : 0;
    int FooterH => ShowFooter ? Dpi(38) : 0;
    int DataTop => HeaderH + FilterH;
    int DataBottom => Height - FooterH;
    int DataHeight => Math.Max(0, DataBottom - DataTop);
    int ContentH => _loading ? 0 : ServerMode ? ServerContentH : _rows.Count * RowPx;
    int TotalW => VisibleColumns.Sum(ColW);
    float MaxScrollY => Math.Max(0, ContentH - DataHeight);
    int MaxScrollX => Math.Max(0, TotalW + ScrollW - Width);
    bool VBar => ContentH > DataHeight;
    bool HBar => MaxScrollX > 0;

    /// <summary>Belirli sayıda satırı gösterecek yükseklik (açılır listeler için).</summary>
    public int PreferredHeightFor(int maxRows) => PreferredHeightFor(maxRows, DeviceDpi);

    /// <summary>Verilen DPI'da (örn. sahibin DPI'ı) belirli sayıda satırı gösterecek yükseklik.</summary>
    internal int PreferredHeightFor(int maxRows, int dpi)
    {
        int Sc(int px) => OndaDpi.ScaleFor(px, dpi);
        int header = ShowHeader ? Sc(HeaderHeight) + (HasBands ? Sc(BandPx) : 0) : 0;
        int filter = ShowFilterRow && ShowHeader ? Sc(38) : 0;
        int footer = ShowFooter ? Sc(38) : 0;
        return header + filter + footer + Math.Max(1, Math.Min(maxRows, SlotCount)) * RowHeightFor(_rowH, dpi) + (ShowBorder ? Sc(2) : 0);
    }

    void ClampScroll()
    {
        _targetY = MathX.Clamp(_targetY, 0, MaxScrollY);
        _scrollY = MathX.Clamp(_scrollY, 0, MaxScrollY);
        _scrollX = MathX.Clamp(_scrollX, 0, MaxScrollX);
        LayoutDetails();
    }

    void ScrollTo(float y, bool smooth = true)
    {
        _targetY = MathX.Clamp(y, 0, MaxScrollY);
        if (!smooth) _scrollY = _targetY;
        LayoutDetails();
        Animate();
        Invalidate();
    }

    protected override bool OnAnimate()
    {
        bool more = RowDragStep() | LoadingAnimationWanted;
        if (Math.Abs(_scrollY - _targetY) < 0.5f) { _scrollY = _targetY; LayoutDetails(); return more; }
        float next = _scrollY + (_targetY - _scrollY) * 0.3f;
        _scrollY = next == _scrollY ? _targetY : next; // çok büyük kaydırmada (milyon satır) float adımı yutabilir
        LayoutDetails();
        return true;
    }

    /// <summary><paramref name="index"/> sıralı satırı görünür alana kaydırır; zaten görünüyorsa kaydırmaz. <paramref name="smooth"/> animasyonlu kaydırmayı belirler.</summary>
    public void EnsureVisible(int index, bool smooth = true)
    {
        if (index < 0) return;
        float top = index * RowPx, bottom = top + RowPx;
        if (top < _targetY) ScrollTo(top, smooth);
        else if (bottom > _targetY + DataHeight) ScrollTo(bottom - DataHeight, smooth);
    }

    /// <summary>Satır sayısı kadar kaydırır (pozitif: aşağı).</summary>
    public void ScrollRows(int rows) => ScrollTo(_targetY + rows * RowPx);

    /// <summary>Seçimi <paramref name="delta"/> satır kaydırır (pozitif: aşağı), liste sınırlarında durur ve detay alanlarını atlar.</summary>
    public void MoveSelection(int delta)
    {
        if (SlotCount == 0) return;
        int t = _sel < 0 ? (delta > 0 ? 0 : SlotCount - 1) : MathX.Clamp(_sel + delta, 0, SlotCount - 1);
        if (Slot(t).Detail != null) // detay alanını atla
        {
            int d = delta >= 0 ? 1 : -1, n = SkipDetail(t, d);
            t = n >= 0 ? n : SkipDetail(t, -d);
        }
        SelectedIndex = t;
    }

    int PageRows => Math.Max(1, DataHeight / RowPx - 1);

    // ---------------- Hücre geometrisi ----------------

    /// <summary>Gerçekten sabitlenen kolon sayısı ve toplam genişliği (gridin yarısını aşmaz).</summary>
    (int count, int width) Frozen()
    {
        if (_frozenCount <= 0) return (0, 0);
        int n = 0, w = 0, limit = Width / 2;
        foreach (var c in VisibleColumns)
        {
            if (n >= _frozenCount || w + ColW(c) > limit) break;
            w += ColW(c); n++;
        }
        return (n, w);
    }

    internal int FrozenCount => Frozen().count;
    internal int FrozenWidth => Frozen().width;
    internal void SetScrollX(int x) { _scrollX = MathX.Clamp(x, 0, MaxScrollX); Invalidate(); }

    // Kolon x konumlarının tek kaynağı: sabit kolonlar 0'dan dizilir, kayanlar sabit alanın sağından başlayıp _scrollX kadar kayar.
    IEnumerable<(OndaGridColumn col, Rectangle r, bool frozen)> ColumnRectsEx(int top, int height)
    {
        var (fn, fw) = Frozen();
        int fx = 0, sx = fw - _scrollX, i = 0;
        foreach (var c in VisibleColumns)
        {
            bool frozen = i++ < fn;
            int cw = ColW(c);
            if (frozen) { yield return (c, new Rectangle(fx, top, cw, height), true); fx += cw; }
            else { yield return (c, new Rectangle(sx, top, cw, height), false); sx += cw; }
        }
    }

    IEnumerable<(OndaGridColumn col, Rectangle r)> ColumnRects(int top, int height)
    {
        foreach (var (c, r, _) in ColumnRectsEx(top, height)) yield return (c, r);
    }

    /// <summary>Kolonun ekrandaki dikdörtgeni (kaydırma ve sabitleme uygulanmış; kırpma yapılmaz).</summary>
    internal Rectangle ColumnRect(OndaGridColumn col, int top = 0, int height = 1)
    {
        foreach (var (c, r) in ColumnRects(top, height)) if (c == col) return r;
        return Rectangle.Empty;
    }

    // Kayan kolon sabit alanın altına girmişse o kısım tıklanamaz; üstünde kalan kısmını kırp.
    System.Drawing.Drawing2D.GraphicsState? ClipScrolling(Graphics g, bool frozen, Rectangle r, int fw, int top, int h)
    {
        if (frozen || r.Left >= fw) return null;
        var st = g.Save();
        g.IntersectClip(new Rectangle(fw, top, Math.Max(0, Width - fw), h));
        return st;
    }

    int RowAt(int y)
    {
        if (y < DataTop || y >= DataBottom || _loading) return -1;
        int i = (int)((y - DataTop + _scrollY) / RowPx);
        return i >= 0 && i < SlotCount ? i : -1;
    }

    internal OndaGridColumn? ColumnAt(int x)
    {
        int fw = FrozenWidth;
        foreach (var (c, r, frozen) in ColumnRectsEx(0, 1))
        {
            if (!frozen && x < fw) continue; // sabit alanın altında kalan kısım
            if (x >= r.Left && x < r.Right) return c;
        }
        return null;
    }

    OndaGridColumn? ResizeEdgeAt(Point p)
    {
        if (p.Y >= HeaderH || InBand(p)) return null;
        int fw = FrozenWidth;
        foreach (var (c, r, frozen) in ColumnRectsEx(0, HeaderH))
        {
            if (!frozen && r.Right < fw) continue;
            if (!frozen && p.X < fw) continue;
            if (Math.Abs(p.X - r.Right) <= ResizeGrip) return c;
        }
        return null;
    }

    Rectangle CellRect(int row, OndaGridColumn col)
    {
        var r = ColumnRect(col, 0, RowPx);
        return new Rectangle(r.X, DataTop + row * RowPx - (int)_scrollY, r.Width, RowPx);
    }

    void EnsureColumnVisible(OndaGridColumn col)
    {
        var (fn, fw) = Frozen();
        if (VisibleColumns.Take(fn).Contains(col)) return; // sabit kolon hep görünür
        var r = ColumnRect(col);
        if (r.Left < fw) _scrollX = Math.Max(0, _scrollX + r.Left - fw);
        else if (r.Right > Width - ScrollW) _scrollX = Math.Min(MaxScrollX, _scrollX + r.Right - Width + ScrollW);
        Invalidate();
    }

    Rectangle VThumb()
    {
        int track = DataHeight - Dpi(8);
        int th = Math.Max(Dpi(32), (int)(track * (DataHeight / (float)Math.Max(1, ContentH))));
        int ty = DataTop + Dpi(4) + (MaxScrollY <= 0 ? 0 : (int)((track - th) * (_scrollY / MaxScrollY)));
        return new Rectangle(Width - ScrollW - Dpi(1), ty, ScrollW - Dpi(2), th);
    }

    Rectangle HThumb()
    {
        int track = Width - Dpi(8) - (VBar ? ScrollW : 0);
        int tw = Math.Max(Dpi(40), (int)(track * (Width / (float)Math.Max(1, TotalW + ScrollW))));
        int tx = Dpi(4) + (MaxScrollX <= 0 ? 0 : (int)((track - tw) * (_scrollX / (float)MaxScrollX)));
        return new Rectangle(tx, DataBottom - ScrollW - Dpi(1), tw, ScrollW - Dpi(2));
    }

    // ---------------- Filtre düzenleyici ----------------

    Rectangle FilterCellBox(Rectangle cell) => new(cell.X + Dpi(4), cell.Y + Dpi(5), cell.Width - Dpi(8), cell.Height - Dpi(10));

    void BeginFilterEdit(OndaGridColumn col)
    {
        if (!col.Filterable) return;
        EndEdit();
        EnsureColumnVisible(col);
        var cell = ColumnRect(col, HeaderH, FilterH);
        _filterCol = col;
        var box = FilterCellBox(cell);
        _filterBox.Font = Font;
        _filterBox.BackColor = C.Surface;
        _filterBox.ForeColor = C.Text;
        _filterBox.Text = col.FilterText;
        _filterBox.AccessibleName = col.Caption;
        PlaceChild(_filterBox, box.X + Dpi(24), box.Y + (box.Height - _filterBox.PreferredHeight) / 2 + Dpi(1), Math.Max(Dpi(20), box.Width - Dpi(30)), _filterBox.PreferredHeight);
        _filterBox.Visible = true;
        _filterBox.Focus();
        _filterBox.SelectAll();
        Invalidate();
    }

    void EndFilterEdit()
    {
        if (_filterCol == null) return;
        _filterCol = null;
        _filterBox.Visible = false;
        Invalidate();
    }

    void FilterKeyDown(object? s, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = e.Handled = true;
            _filterBox.Text = "";
            EndFilterEdit();
            Focus();
        }
        else if (e.KeyCode is Keys.Enter or Keys.Down)
        {
            e.SuppressKeyPress = e.Handled = true;
            EndFilterEdit();
            Focus();
            if (_sel < 0) MoveSelection(1);
        }
        else if (e.KeyCode == Keys.Tab && _filterCol != null)
        {
            e.SuppressKeyPress = e.Handled = true;
            var cols = VisibleColumns.Where(c => c.Filterable).ToList();
            int i = cols.IndexOf(_filterCol) + (e.Shift ? -1 : 1);
            if (i >= 0 && i < cols.Count) { var next = cols[i]; EndFilterEdit(); BeginFilterEdit(next); }
        }
    }

    // ---------------- Satır içi düzenleme ----------------

    bool IsEditable(OndaGridColumn col) => _past == null && AllowEdit && !ServerMode && !col.ReadOnly && col.Prop is { IsReadOnly: false };

    /// <summary>Seçili satırın geçerli hücresini düzenlemeye başlar.</summary>
    public bool BeginEdit(char? firstChar = null)
    {
        if (!AllowEdit || SelectedItem is not { } item) return false;
        var cols = VisCols;
        if (cols.Count == 0) return false;
        _curCol = MathX.Clamp(_curCol, 0, cols.Count - 1);
        var col = cols[_curCol];
        if (!IsEditable(col)) { System.Media.SystemSounds.Beep.Play(); return false; }
        if (col.Kind == OndaColumnKind.Check) { SetCellValue(item, col, !(GetValue(col, item) is true)); return true; }

        EndFilterEdit();
        EnsureVisible(_sel, false);
        EnsureColumnVisible(col);
        var r = CellRect(_sel, col);
        _editCol = col;
        _editItem = item;
        _editError = false;
        _editBox.Font = col.Kind == OndaColumnKind.Money ? OndaTheme.FontSemibold : Font;
        _editBox.BackColor = C.Surface;
        _editBox.ForeColor = C.Text;
        _editBox.TextAlign = col.EffectiveAlign;
        _editBox.AccessibleName = col.Caption;
        _editBox.Text = firstChar is { } ch ? ch.ToString() : EditText(col, GetValue(col, item));
        int h = _editBox.PreferredHeight;
        int lead = Lead(col);
        PlaceChild(_editBox, r.X + lead + CellPad - Dpi(2), r.Y + (r.Height - h) / 2 + Dpi(1), Math.Max(Dpi(30), r.Width - lead - CellPad * 2 + Dpi(4)), h);
        _editBox.Visible = true;
        _editBox.Focus();
        if (firstChar != null) _editBox.SelectionStart = _editBox.Text.Length; else _editBox.SelectAll();
        Invalidate();
        return true;
    }

    static string EditText(OndaGridColumn col, object? v)
    {
        var cul = CultureInfo.CurrentCulture;
        return v switch
        {
            null or DBNull => "",
            DateTime d => d.ToString("dd.MM.yyyy", cul),
            decimal or double or float => ((IFormattable)v).ToString("0.##", cul),
            IFormattable f => f.ToString(null, cul),
            _ => v.ToString() ?? "",
        };
    }

    /// <summary>Düzenlenen hücreyi kaydeder. Değer geçersizse false.</summary>
    public bool CommitEdit()
    {
        if (_editCol == null || _editItem == null) return true;
        var col = _editCol; var item = _editItem;
        if (!TryParseCell(col, _editBox.Text, out var value))
        {
            _editError = true;
            System.Media.SystemSounds.Beep.Play();
            Invalidate();
            return false;
        }
        _editCol = null; _editItem = null;
        bool hadFocus = _editBox.Focused;
        _editBox.Visible = false;
        if (hadFocus) Focus();
        if (!SetCellValue(item, col, value)) { Invalidate(); return true; }
        return true;
    }

    /// <summary>Açık hücre düzenlemesini değeri yazmadan kapatır; düzenleme yoksa bir şey yapmaz.</summary>
    public void CancelEdit()
    {
        if (_editCol == null) return;
        _editCol = null; _editItem = null; _editError = false;
        bool hadFocus = _editBox.Focused;
        _editBox.Visible = false;
        if (hadFocus) Focus();
        Invalidate();
    }

    void EndEdit() { if (_editCol != null && !CommitEdit()) CancelEdit(); }

    bool SetCellValue(object item, OndaGridColumn col, object? value)
    {
        if (col.Prop == null) return false;
        var old = col.Prop.GetValue(item);
        if (Equals(old, value)) return false;
        var args = new OndaCellEventArgs(item, col, old, value);
        CellValidating?.Invoke(this, args);
        if (args.Cancel)
        {
            if (!string.IsNullOrEmpty(args.Error)) OndaToast.Warning(args.Error!);
            return false;
        }
        try { WriteCell(col.Prop, item, args.NewValue); }
        catch (Exception ex) { OndaToast.Error(ex.Message, OndaStrings.Current.WriteFailed); return false; }
        _changed.Add((item, col));
        CellValueChanged?.Invoke(this, args);
        ApplyView();
        RecordCellUndo(item, col, old, args.NewValue);
        if (!ServerMode) TrailEngine.CellEdited(this, item, col, old, args.NewValue);
        return true;
    }

    bool TryParseCell(OndaGridColumn col, string text, out object? value)
    {
        value = null;
        if (col.Prop == null) return false;
        var pt = col.Prop.PropertyType;
        var t = Nullable.GetUnderlyingType(pt) ?? pt;
        bool nullable = !pt.IsValueType || Nullable.GetUnderlyingType(pt) != null;
        var cul = CultureInfo.CurrentCulture;
        text = text.Trim();
        if (text.Length == 0)
        {
            if (t == typeof(string)) { value = ""; return true; }
            return nullable;
        }
        string num = text.Replace(CurrencySymbol, "").Replace("%", "").Trim();
        const NumberStyles ns = NumberStyles.Number;
        bool ok = true;
        if (t == typeof(string)) value = text;
        else if (t == typeof(decimal)) { ok = decimal.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(double)) { ok = double.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(float)) { ok = float.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(int)) { ok = int.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(long)) { ok = long.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(short)) { ok = short.TryParse(num, ns, cul, out var v); value = v; }
        else if (t == typeof(DateTime)) { var d = OndaDatePicker.Parse(text); ok = d != null; value = d; }
        else if (t == typeof(bool)) value = Fold(text) is "evet" or "e" or "1" or "true" or "x";
        else if (t.IsEnum) { ok = Compat.TryParseEnum(t, text, out var v); value = v; }
        else
        {
            try { value = col.Prop.Converter.ConvertFromString(null, cul, text); }
            catch { ok = false; }
        }
        return ok;
    }

    void EditKeyDown(object? s, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Escape:
                e.SuppressKeyPress = e.Handled = true;
                CancelEdit();
                break;
            case Keys.Enter:
            case Keys.Down:
            case Keys.Up:
                e.SuppressKeyPress = e.Handled = true;
                if (CommitEdit()) MoveToItemRow(e.KeyCode == Keys.Up ? -1 : 1);
                break;
            case Keys.Tab:
                e.SuppressKeyPress = e.Handled = true;
                if (CommitEdit()) { MoveCell(e.Shift ? -1 : 1, wrap: true); BeginEdit(); }
                break;
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // formun Esc/Enter davranışından önce düzenleyiciler yakalasın
        if (keyData == Keys.Escape && _rdActive) { if (!_rdSettling) RowDragEnd(false, true); return true; }
        if (keyData == Keys.Escape && _editCol != null) { CancelEdit(); return true; }
        if (keyData == Keys.Enter && _editCol != null) { if (CommitEdit()) MoveToItemRow(1); return true; }
        if (keyData == Keys.Escape && _filterCol != null) { _filterBox.Text = ""; EndFilterEdit(); Focus(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        // düzenlerken Tab formun sonraki kontrolüne değil sonraki hücreye gitsin
        if (_editCol != null && (keyData & Keys.KeyCode) == Keys.Tab)
        {
            EditKeyDown(this, new KeyEventArgs(keyData));
            return true;
        }
        return base.ProcessDialogKey(keyData);
    }

    void MoveToItemRow(int dir)
    {
        int i = _sel + dir;
        while (i >= 0 && i < SlotCount && Slot(i).Item == null) i += dir;
        if (i >= 0 && i < SlotCount) SelectedIndex = i;
    }

    void MoveCell(int dir, bool wrap)
    {
        var cols = VisCols;
        if (cols.Count == 0) return;
        int c = _curCol;
        for (int n = 0; n < cols.Count; n++)
        {
            c += dir;
            if (c >= cols.Count || c < 0)
            {
                if (!wrap) return;
                c = c < 0 ? cols.Count - 1 : 0;
                MoveToItemRow(dir);
            }
            if (!wrap || IsEditable(cols[c])) break;
        }
        _curCol = MathX.Clamp(c, 0, cols.Count - 1);
        EnsureColumnVisible(cols[_curCol]);
    }

    // ---------------- Fare ----------------

    /// <summary>
    /// Görünür kolon <paramref name="from"/>'u görünür sıra <paramref name="to"/>'ya taşır (Columns listesinde).
    /// Sabit/kayan sınırını geçen taşıma reddedilir.
    /// </summary>
    internal bool MoveColumn(int from, int to)
    {
        var vis = VisCols;
        if (from == to || from < 0 || to < 0 || from >= vis.Count || to >= vis.Count) return false;
        int fn = FrozenCount;
        if ((from < fn) != (to < fn)) return false;
        var col = vis[from]; var target = vis[to];
        Columns.Remove(col);
        int ti = Columns.IndexOf(target);
        Columns.Insert(to > from ? ti + 1 : ti, col);
        _hoverHeader = -1;
        Invalidate();
        ColumnsReordered?.Invoke(this, EventArgs.Empty);
        RaiseLayoutChanged();
        return true;
    }

    /// <summary>Sürüklenen kolonun (görünür sıra <paramref name="from"/>) fare x'ine göre bırakılacağı görünür sıra.</summary>
    internal int DropIndexAt(int x, int from)
    {
        var vis = VisCols;
        int fn = FrozenCount;
        int lo = from < fn ? 0 : fn, hi = from < fn ? fn - 1 : vis.Count - 1;
        var col = ColumnAt(x);
        int t = col == null ? (x < 0 ? lo : hi) : vis.IndexOf(col);
        return MathX.Clamp(t, lo, Math.Max(lo, hi));
    }

    // ---------------- Sağdan sola ----------------
    // Grid soldan sağa "mantıksal" koordinatlarda hesaplanır; sağdan sola kipinde Graphics yatay yansıtılır (kolonlar sağdan dizilir,
    // dikey kaydırma çubuğu solda görünür), metinler Gfx.Text'te yansıtılır, fare konumu girişte mantıksala çevrilir.

    private protected override bool SupportsRtl => true;
    private protected override bool MirrorByTransform => true;

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e) { base.OnRightToLeftChanged(e); EndEdit(); EndFilterEdit(); }

    /// <summary>Ekran konumundaki kolon (sağdan sola kipinde ekran x'i önce mantıksala çevrilir).</summary>
    internal OndaGridColumn? ColumnAtScreen(int screenX) => ColumnAt(RtlPoint(new Point(screenX, 0)).X);

    /// <summary>İç düzenleme kutusunu mantıksal dikdörtgenin ekrandaki (yansıtılmış) yerine koyar.</summary>
    void PlaceChild(Control child, int x, int y, int w, int h)
    {
        var r = RtlRect(new Rectangle(x, y, w, h));
        child.SetBounds(r.X, r.Y, r.Width, r.Height);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        e = LogicalMouse(e);
        if (RowDragMouseMove(e)) return;
        if (_hdrCol != null && e.Button == MouseButtons.Left)
        {
            if (!_reordering && AllowColumnReorder && Math.Abs(e.X - _hdrDownX) > Dpi(5) && VisCols.Count > 1)
            {
                _reordering = true;
                _hdrGrab = _hdrDownX - ColumnRect(_hdrCol).X;
            }
            if (_reordering)
            {
                _dragX = e.X;
                _dropIdx = DropIndexAt(e.X, VisCols.IndexOf(_hdrCol));
                Cursor = Cursors.SizeAll;
                Invalidate();
                return;
            }
        }
        if (_resizeCol != null)
        {
            _resizeCol.Width = Math.Max(_resizeCol.MinWidth, OndaDpi.Unscale(_resizeStartW + e.X - _resizeStartX, DeviceDpi));
            ClampScroll(); Invalidate(); return;
        }
        if (_dragBar == 1)
        {
            var th = VThumb(); int track = DataHeight - Dpi(8) - th.Height;
            if (track > 0) ScrollTo(_dragStartScroll + (e.Y - _dragStart) * MaxScrollY / track, false);
            return;
        }
        if (_dragBar == 2)
        {
            var th = HThumb(); int track = Width - Dpi(8) - (VBar ? ScrollW : 0) - th.Width;
            if (track > 0) { _scrollX = (int)MathX.Clamp(_dragStartScroll + (e.X - _dragStart) * MaxScrollX / (float)track, 0, MaxScrollX); Invalidate(); }
            return;
        }

        bool ov = VBar && e.X >= Width - ScrollW - Dpi(4) && e.Y >= DataTop && e.Y < DataBottom;
        bool oh = HBar && e.Y >= DataBottom - ScrollW - Dpi(4) && e.Y < DataBottom;
        int hr = ov || oh ? -1 : RowAt(e.Y);
        int hh = e.Y < HeaderH && !InBand(e.Location) ? VisCols.IndexOf(ColumnAt(e.X)!) : -1;
        if (hr != _hoverRow || hh != _hoverHeader || ov != _overVBar || oh != _overHBar)
        {
            _hoverRow = hr; _hoverHeader = hh; _overVBar = ov; _overHBar = oh;
            if (HoverSelect && hr >= 0 && hr != _sel && Slot(hr).Detail == null) { _sel = hr; SelectionChanged?.Invoke(this, EventArgs.Empty); } // kaydırmadan seç
            Invalidate();
        }
        UpdateCellTip(e.Location);
        Cursor = ResizeEdgeAt(e.Location) != null ? Cursors.VSplit
            : (e.Y >= HeaderH && e.Y < DataTop) ? Cursors.IBeam
            : InBand(e.Location) ? Cursors.Default
            : e.Y < HeaderH || (hr >= 0 && Slot(hr).Group != null) || (hr >= 0 && Slot(hr).Item != null && ArrowHit(e.X)) ? Cursors.Hand : Cursors.Default;
        RowDragHover(e.Location);
    }

    // Hücre metni "…" ile kesiliyorsa tam metin ipucunda (600 ms sonra)
    void UpdateCellTip(Point p)
    {
        int row = RowAt(p.Y);
        var col = row >= 0 ? ColumnAt(p.X) : null;
        if (col != null && Slot(row).Item is { } item && StickyEngine.RowNotes(this, item)?.ContainsKey(col) != true && col.Kind is not (OndaColumnKind.Check or OndaColumnKind.Badge or OndaColumnKind.Progress))
        {
            var cr = CellRect(row, col);
            if (_past?.Tip(item, col) is { } past) { OndaTooltip.Show(this, RtlRect(cr), past, null, 300); return; }
            if (StampEngine.RowMarks(this, item, col) is { } stamps) { OndaTooltip.Show(this, RtlRect(cr), string.Join(Environment.NewLine, stamps.Select(StampEngine.Read)), null, 300); return; }
            string text = GetText(col, item);
            var font = col.Kind is OndaColumnKind.Money ? OndaTheme.FontSemibold : Font;
            if (text.Length > 0 && Gfx.Measure(text, font).Width > cr.Width - CellPad * 2) { OndaTooltip.Show(this, RtlRect(cr), text, null, 600); return; }
        }
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hoverRow = _hoverHeader = -1; _overVBar = _overHBar = _rdHandleHot = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        e = LogicalMouse(e);
        if (e.Button != MouseButtons.Left) return;
        EndFilterEdit();
        EndEdit();
        if (ServerMouseDown(e.Location)) return;

        if (VBar && e.X >= Width - ScrollW - Dpi(4) && e.Y >= DataTop && e.Y < DataBottom)
        {
            var th = VThumb();
            if (th.Contains(new Point(th.X, e.Y))) { _dragBar = 1; _dragStart = e.Y; _dragStartScroll = _scrollY; }
            else ScrollTo(_targetY + (e.Y < th.Y ? -DataHeight : DataHeight));
            return;
        }
        if (HBar && e.Y >= DataBottom - ScrollW - Dpi(4) && e.Y < DataBottom)
        {
            var th = HThumb();
            if (th.Contains(new Point(e.X, th.Y))) { _dragBar = 2; _dragStart = e.X; _dragStartScroll = _scrollX; }
            else { _scrollX = MathX.Clamp(_scrollX + (e.X < th.X ? -Width / 2 : Width / 2), 0, MaxScrollX); Invalidate(); }
            return;
        }

        if (e.Y < HeaderH)
        {
            var edge = ResizeEdgeAt(e.Location);
            if (edge != null) { _resizeCol = edge; _resizeStartX = e.X; _resizeStartW = ColW(edge); _resizeStartLogical = edge.Width; return; }
            if (InBand(e.Location)) return; // bant başlığı sıralamaz, sürüklenmez
            // sıralama fare bırakılınca (sürükleme değilse) yapılır
            _hdrCol = ColumnAt(e.X); _hdrDownX = e.X; _reordering = false;
            return;
        }
        if (e.Y < DataTop)
        {
            var col = ColumnAt(e.X);
            if (col != null) BeginFilterEdit(col);
            return;
        }
        int row = RowAt(e.Y);
        if (row < 0) return;
        if (Slot(row).Detail != null) return; // detay alanının boşluğu
        if (HasDetails && Slot(row).Item is { } owner && ArrowHit(e.X)) { SelectedIndex = row; ToggleRow(owner); return; }
        if (Slot(row).Group is { } g) { SelectedIndex = row; ToggleGroup(g); return; }
        if (MultiSelectClick(row)) return;
        SelectedIndex = row;
        RowDragArm(row, e.Location);
        if (AllowEdit && ColumnAt(e.X) is { } cc)
        {
            _curCol = VisCols.IndexOf(cc);
            if (cc.Kind == OndaColumnKind.Check && IsEditable(cc)) BeginEdit();
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        e = LogicalMouse(e);
        if (e.Button == MouseButtons.Left && RowDragMouseUp(e)) { base.OnMouseUp(e); return; }
        if (e.Button == MouseButtons.Right && e.Y < HeaderH && AllowColumnMenu && !_reordering && _resizeCol == null)
        {
            base.OnMouseUp(e);
            ShowColumnMenu(ColumnAt(e.X), RtlPoint(e.Location));
            return;
        }
        if (_resizeCol != null && _resizeCol.Width != _resizeStartLogical) RaiseLayoutChanged();
        _resizeCol = null; _dragBar = 0;
        var hc = _hdrCol; bool reorder = _reordering;
        _hdrCol = null; _reordering = false;
        if (hc != null && e.Button == MouseButtons.Left)
        {
            if (reorder)
            {
                MoveColumn(VisCols.IndexOf(hc), _dropIdx);
                _dropIdx = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
            else if (e.Y < HeaderH && ColumnAt(e.X) == hc && hc.Sortable)
            {
                if (_sortCol != hc) Sort(hc, false);
                else if (!_sortDesc) Sort(hc, true);
                else Sort(null);
            }
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        e = LogicalMouse(e);
        // açılır listede tek tık seçimi onaylar
        if (HoverSelect && e.Button == MouseButtons.Left && RowAt(e.Y) is int r && r >= 0 && Slot(r).Item is { } it)
            RowActivated?.Invoke(this, new OndaRowEventArgs(it, r));
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        e = LogicalMouse(e);
        if (e.Y < HeaderH && ResizeEdgeAt(e.Location) is { } col) { AutoFit(col); RaiseLayoutChanged(); return; }
        if (HoverSelect) return;
        int row = RowAt(e.Y);
        if (row < 0 || Slot(row).Item is not { } it) return;
        if (AllowEdit && ColumnAt(e.X) is { } cc && IsEditable(cc))
        {
            if (cc.Kind != OndaColumnKind.Check) BeginEdit();
            return;
        }
        RowActivated?.Invoke(this, new OndaRowEventArgs(it, row));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        EndFilterEdit();
        EndEdit();
        // iç grid'de kaydıracak yer kalmadıysa tekerlek ana grid'e geçer
        if (_parentGrid != null && (MaxScrollY <= 0 || (e.Delta > 0 && _targetY <= 0) || (e.Delta < 0 && _targetY >= MaxScrollY))) _parentGrid.OnMouseWheel(e);
        else if (ModifierKeys.HasFlag(Keys.Shift) && HBar) { _scrollX = MathX.Clamp(_scrollX - e.Delta / 2, 0, MaxScrollX); Invalidate(); }
        else ScrollTo(_targetY - e.Delta / 120f * RowPx * 3);
    }

    /// <summary>Kolonu içeriğine göre genişletir (başlık kenarına çift tık).</summary>
    public void AutoFit(OndaGridColumn col)
    {
        int w = Gfx.Measure(col.Caption, OndaTheme.FontSemibold).Width + Dpi(40);
        foreach (var it in _view.Take(300))
            w = Math.Max(w, Gfx.Measure(GetText(col, it), Font).Width + CellPad * 2 + Lead(col) + (col.Kind == OndaColumnKind.Badge ? Dpi(20) : 0));
        col.Width = Math.Min(OndaDpi.Unscale(w, DeviceDpi), 600);
        ClampScroll();
        Invalidate();
    }

    // ---------------- Klavye ----------------

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End or Keys.Left or Keys.Right or Keys.Enter
        || (keyData == Keys.Escape && (_past != null || _peek is { IsOpen: true }))
        || base.IsInputKey(keyData);

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        // düzenleme açıkken yazmaya başlamak hücreyi düzenler (Excel gibi)
        if (AllowEdit && !char.IsControl(e.KeyChar) && e.KeyChar != ' ' && _editCol == null && SelectedItem != null)
        {
            var cols = VisCols;
            if (_curCol < cols.Count && IsEditable(cols[_curCol]) && cols[_curCol].Kind != OndaColumnKind.Check)
            {
                BeginEdit(e.KeyChar);
                e.Handled = true;
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && _peek?.KeyDown(e) == true) { e.Handled = e.SuppressKeyPress = true; return; }
        if (!e.Handled && _postcard?.KeyDown(e) == true) { e.Handled = e.SuppressKeyPress = true; return; }
        if (RowDragKey(e)) { e.Handled = true; return; }
        if (MultiSelectKey(e)) { e.Handled = true; return; }
        var group = _sel >= 0 && _sel < SlotCount ? Slot(_sel).Group : null;
        switch (e.KeyCode)
        {
            case Keys.Up: MoveSelection(-1); break;
            case Keys.Down: MoveSelection(1); break;
            case Keys.PageUp: MoveSelection(-PageRows); break;
            case Keys.PageDown: MoveSelection(PageRows); break;
            case Keys.Home when e.Control: SelectedIndex = 0; break;
            case Keys.End when e.Control: SelectedIndex = SkipDetail(SlotCount - 1, -1); break;
            case Keys.Left when group != null: if (!group.Collapsed) ToggleGroup(group); break;
            case Keys.Right when group != null: if (group.Collapsed) ToggleGroup(group); break;
            case Keys.Right when e.Control && HasDetails && SelectedItem is { } expandItem: ExpandRow(expandItem); break;
            case Keys.Left when e.Control && HasDetails && SelectedItem is { } collapseItem: CollapseRow(collapseItem); break;
            case Keys.Add or Keys.Oemplus when HasDetails && !AllowEdit && SelectedItem is { } plusItem: e.SuppressKeyPress = true; ExpandRow(plusItem); break;
            case Keys.Subtract or Keys.OemMinus when HasDetails && !AllowEdit && SelectedItem is { } minusItem: e.SuppressKeyPress = true; CollapseRow(minusItem); break;
            case Keys.Left when AllowEdit: MoveCell(-1, wrap: false); break;
            case Keys.Right when AllowEdit: MoveCell(1, wrap: false); break;
            case Keys.Left: _scrollX = Math.Max(0, _scrollX - Dpi(60)); Invalidate(); break;
            case Keys.Right: _scrollX = Math.Min(MaxScrollX, _scrollX + Dpi(60)); Invalidate(); break;
            case Keys.Space when group != null: ToggleGroup(group); break;
            case Keys.Space when AllowEdit && SelectedItem != null && _curCol < VisCols.Count && VisCols[_curCol].Kind == OndaColumnKind.Check:
                BeginEdit(); break;
            case Keys.F2 when AllowEdit: BeginEdit(); break;
            case Keys.F5 when ServerMode: ServerRefresh(); break;
            case Keys.Enter:
                if (group != null) ToggleGroup(group);
                else if (AllowEdit) BeginEdit();
                else if (SelectedItem is { } it) RowActivated?.Invoke(this, new OndaRowEventArgs(it, _sel));
                break;
            case Keys.C when e.Control && SelectedItem != null:
                Clipboard.SetText(CopyText());
                break;
            case Keys.F when e.Control && ShowFilterRow:
                var first = VisibleColumns.FirstOrDefault(c => c.Filterable);
                if (first != null) BeginFilterEdit(first);
                break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnResize(EventArgs e) { EndFilterEdit(); EndEdit(); ClampScroll(); base.OnResize(e); }

    protected override void OnDpiScaleChanged() { EndFilterEdit(); EndEdit(); if (_details.Count > 0) RebuildRows(); ClampScroll(); }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        BeginMirror(g); // sağdan sola: şekiller yatay yansır
        var c = C;
        float rad = ShowBorder ? Dpi((float)OndaTheme.Radius + 2) : 0;
        var all = new RectangleF(0, 0, Width, Height);
        using var clip = Gfx.Round(all, rad);

        Gfx.FillRound(g, c.Surface, all, rad);
        var state = g.Save();
        if (ShowBorder) g.SetClip(clip);

        if (ShowHeader) PaintHeader(g, c);
        if (FilterH > 0) PaintFilterRow(g, c);
        PaintRows(g, c);
        if (ShowFooter) PaintFooter(g, c);
        PaintFrozenEdge(g, c);
        PaintScrollBars(g, c);
        if (_reordering) PaintReorder(g, c);
        if (_rdActive) PaintRowDrag(g, c);

        g.Restore(state);
        if (_past != null) Gfx.DrawRound(g, ColorX.Alpha(c.Warning, 190), all, rad, Dpi(1.5f)); // geçmişteyken belli olsun
        else if (ShowBorder) Gfx.DrawRound(g, ShowFocusRing && _editCol == null ? ColorX.Alpha(c.Primary, 150) : c.Border, all, rad, ShowFocusRing && _editCol == null ? Dpi(1.5f) : 1f);
        _peek?.GridPainted();
    }

    static TextFormatFlags AlignFlags(HorizontalAlignment a) => a switch
    {
        HorizontalAlignment.Right => (Gfx.Left & ~TextFormatFlags.Left) | TextFormatFlags.Right,
        HorizontalAlignment.Center => (Gfx.Left & ~TextFormatFlags.Left) | TextFormatFlags.HorizontalCenter,
        _ => Gfx.Left,
    };

    void PaintHeader(Graphics g, OndaPalette c)
    {
        using (var b = new SolidBrush(ColorX.Blend(c.Surface, c.SurfaceAlt, 0.7f))) g.FillRectangle(b, 0, 0, Width, HeaderH);
        int i = 0;
        using var sep = new Pen(ColorX.Alpha(c.Border, 160));
        int fw = FrozenWidth;
        foreach (var (col, full, frozen) in ColumnRectsEx(0, HeaderH))
        {
            int bandH = BandTop(col);
            var r = new Rectangle(full.X, bandH, full.Width, full.Height - bandH);
            if (r.Right >= 0 && r.Left <= Width && (frozen || r.Right > fw))
            {
                var clipSt = ClipScrolling(g, frozen, r, fw, 0, HeaderH);
                if (col == _hdrCol && _reordering) // sürüklenen kolonun yeri soluk
                    using (var gb = new SolidBrush(ColorX.Alpha(c.Text, 14))) g.FillRectangle(gb, r);
                PaintFind(g, col, null, r);
                if (i == _hoverHeader && col.Sortable)
                    using (var hb = new SolidBrush(ColorX.Alpha(c.Text, 10))) g.FillRectangle(hb, r);

                int lead = Lead(col); // ana-detay ok yuvası + sürükleme tutamağı
                bool sorted = col == _sortCol;
                bool grouped = col == _groupCol;
                int glyphW = sorted ? Dpi(16) : 0;
                int groupW = grouped ? Dpi(18) : 0;
                if (grouped)
                    Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(r.X + lead + CellPad - Dpi(2), r.Y, Dpi(14), r.Height), c.Primary, Gfx.Center);
                var tr = new Rectangle(r.X + lead + CellPad + groupW, r.Y, r.Width - lead - CellPad * 2 - glyphW - groupW, r.Height);
                Gfx.Text(g, col.Caption, OndaTheme.FontSemibold, tr, sorted || grouped ? c.Primary : c.TextMuted, AlignFlags(col.EffectiveAlign));
                if (sorted)
                    Gfx.Text(g, _sortDesc ? "" : "", OndaTheme.IconFontSmall, new Rectangle(r.Right - CellPad - Dpi(14), r.Y, Dpi(14), r.Height), c.Primary, Gfx.Center);
                if (AllowEdit && IsEditable(col))
                    using (var eb = new SolidBrush(ColorX.Alpha(c.Primary, 160))) g.FillRectangle(eb, r.X + Dpi(8), r.Bottom - Dpi(3), r.Width - Dpi(16), Dpi(2));
                g.DrawLine(sep, r.Right - 1, r.Y + Dpi(12), r.Right - 1, r.Bottom - Dpi(12));
                if (clipSt != null) g.Restore(clipSt);
            }
            i++;
        }
        PaintBands(g, c);
        using var line = new Pen(c.Border);
        g.DrawLine(line, 0, HeaderH - 1, Width, HeaderH - 1);
    }

    void PaintFilterRow(Graphics g, OndaPalette c)
    {
        int top = HeaderH;
        int fw = FrozenWidth;
        foreach (var (col, r, frozen) in ColumnRectsEx(top, FilterH))
        {
            if (r.Right < 0 || r.Left > Width || !col.Filterable || (!frozen && r.Right <= fw)) continue;
            var clipSt = ClipScrolling(g, frozen, r, fw, top, FilterH);
            var box = FilterCellBox(r);
            bool editing = col == _filterCol;
            bool active = col.FilterText.Length > 0;
            Gfx.FillRound(g, editing ? c.Surface : ColorX.Blend(c.Surface, c.Background, 0.6f), box, Dpi(6f));
            Gfx.DrawRound(g, editing ? c.Primary : active ? ColorX.Alpha(c.Primary, 140) : ColorX.Alpha(c.Border, 200), box, Dpi(6f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(box.X + Dpi(4), box.Y, Dpi(18), box.Height), active || editing ? c.Primary : c.TextMuted, Gfx.Center);
            if (!editing)
            {
                var tr = new Rectangle(box.X + Dpi(24), box.Y, box.Width - Dpi(28), box.Height);
                if (active) Gfx.Text(g, col.FilterText, Font, tr, c.Text);
                else Gfx.Text(g, col.IsNumeric ? OndaStrings.Current.NumericFilterHint : OndaStrings.Current.FilterHint, OndaTheme.FontSmall, tr, ColorX.Blend(c.TextMuted, c.Surface, 0.35f));
            }
            if (clipSt != null) g.Restore(clipSt);
        }
        using var line = new Pen(c.Border);
        g.DrawLine(line, 0, DataTop - 1, Width, DataTop - 1);
    }

    void PaintRows(Graphics g, OndaPalette c)
    {
        var dataRect = new Rectangle(0, DataTop, Width, DataHeight);
        if (_loading) { PaintSkeleton(g, c); return; }
        if (ServerMode) { PaintServerRows(g, c); return; }
        if (_rows.Count == 0) { PaintEmpty(g, c); return; }
        PaintRowsCore(g, c, dataRect);
    }

    void PaintEmpty(Graphics g, OndaPalette c)
    {
        {
            int cy = DataTop + DataHeight / 2;
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 22), new RectangleF(Width / 2f - Dpi(26), cy - Dpi(44), Dpi(52), Dpi(52)), Dpi(26f));
            Gfx.Text(g, _searchWords.Length > 0 || Columns.Any(x => x.FilterText.Length > 0) ? "" : "", OndaTheme.IconFontLarge, new Rectangle(Width / 2 - Dpi(26), cy - Dpi(44), Dpi(52), Dpi(52)), c.Primary, Gfx.Center);
            Gfx.Text(g, EmptyText.Length > 0 ? EmptyText : OndaStrings.Current.NoRecords, OndaTheme.FontSemibold, new Rectangle(0, cy + Dpi(14), Width, Dpi(22)), c.TextMuted, Gfx.Center);
        }
    }

    void PaintRowsCore(Graphics g, OndaPalette c, Rectangle dataRect)
    {
        var state = g.Save();
        g.IntersectClip(dataRect);
        int first = (int)(_scrollY / RowPx);
        if (RowDragPainting) first = Math.Max(0, first - 1);
        int y = DataTop + first * RowPx - (int)_scrollY;
        using var rowLine = new Pen(ColorX.Alpha(c.Border, 110));
        var cols = ColumnRects(0, RowPx).ToList();
        var (fn, fw) = Frozen();
        int itemIndex = 0;

        for (int i = first; i < _rows.Count && y < DataBottom; i++, y += RowPx)
        {
            var rr = new Rectangle(0, y, Width, RowPx);
            if (_rows[i].Detail is { } slot)
            {
                PaintDetailRow(g, c, slot, rr);
                continue;
            }
            if (_rows[i].Group is { } grp)
            {
                PaintGroupRow(g, c, grp, rr, i == _sel, cols);
                g.DrawLine(rowLine, 0, y + RowPx - 1, Width, y + RowPx - 1);
                itemIndex = 0;
                continue;
            }
            var item = _rows[i].Item!;
            bool stripe = Striped && itemIndex % 2 == 1 && _rows[i].Item != null && RowTint?.Invoke(item) == null;
            itemIndex++;
            if (_rdActive && i == _rdSrc) continue;
            PaintItemRow(g, c, i, y + RowDragOffset(i), item, stripe, cols, fn, fw, rowLine, false);
        }
        PaintMergedCells(g, c, cols, fn, fw, rowLine);
        g.Restore(state);
    }

    // Tek veri satırını verilen y'de çizer (liste ve sürükleme hayaleti ortak kullanır).
    void PaintItemRow(Graphics g, OndaPalette c, int i, int y, object item, bool stripe, List<(OndaGridColumn col, Rectangle r)> cols, int fn, int fw, Pen rowLine, bool lifted)
    {
        var rr = new Rectangle(0, y, Width, RowPx);
        Color? tint = RowTint?.Invoke(item);
        var rowFmt = HasFormatting ? RowFormat(item, c) : default;
        if (tint is { } t) using (var tb = new SolidBrush(t)) g.FillRectangle(tb, rr);
        else if (rowFmt.Back is { } rb) using (var fb = new SolidBrush(rb)) g.FillRectangle(fb, rr);
        else if (stripe) using (var sb = new SolidBrush(ColorX.Alpha(c.Text, OndaTheme.Mode == OndaThemeMode.Light ? 6 : 8))) g.FillRectangle(sb, rr);

        bool focusRow = i == _sel;
        bool marked = MultiSelectActive ? _marked.Contains(item) : focusRow;
        if (marked)
            using (var b = new SolidBrush(ColorX.Alpha(c.Primary, Focused || HoverSelect || _editCol != null ? 38 : 24))) g.FillRectangle(b, rr);
        else if (!lifted && i == _hoverRow)
            using (var b = new SolidBrush(ColorX.Alpha(c.Text, 12))) g.FillRectangle(b, rr);
        if (focusRow)
            using (var bar = new SolidBrush(marked ? c.Primary : ColorX.Alpha(c.Primary, 110))) g.FillRectangle(bar, 0, y, Dpi(3), RowPx);

        var sticky = StickyEngine.RowNotes(this, item);
        for (int ci = 0; ci < cols.Count; ci++)
        {
            var (col, cr0) = cols[ci];
            var cr = new Rectangle(cr0.X, y, cr0.Width, RowPx);
            bool frozen = ci < fn;
            if (cr.Right < 0 || cr.Left > Width || (!frozen && cr.Right <= fw)) continue;
            var clipSt = ClipScrolling(g, frozen, cr, fw, y, RowPx);
            bool editingThis = _editCol == col && ReferenceEquals(_editItem, item);
            int cl = ci == 0 ? Lead(col) : 0;
            if (ci == 0) PaintRowHandle(g, c, i, y, cr.X, lifted);
            if (HasDetails && ci == 0)
            {
                bool open = IsExpanded(item);
                Gfx.Text(g, open ? "" : "", OndaTheme.IconFontSmall, new Rectangle(cr.X + RowHandleW, y, Gutter, RowPx), open ? c.Primary : c.TextMuted, Gfx.Center);
            }
            if (editingThis)
            {
                var er = new RectangleF(cr.X + cl + Dpi(3), cr.Y + Dpi(4), cr.Width - cl - Dpi(6), cr.Height - Dpi(8));
                Gfx.FillRound(g, c.Surface, er, Dpi(5f));
                Gfx.DrawRound(g, _editError ? c.Danger : c.Primary, er, Dpi(5f), Dpi(1.6f));
                if (clipSt != null) g.Restore(clipSt);
                continue;
            }
            var cellFmt = HasFormatting ? CellFormat(item, col, i, rowFmt, c) : default;
            if (cellFmt.Back is { } cb)
                using (var cbb = new SolidBrush(cb)) g.FillRectangle(cbb, cr.X, cr.Y, cr.Width, cr.Height - 1);
            PaintCell(g, c, col, item, cl > 0 ? new Rectangle(cr.X + cl, cr.Y, Math.Max(0, cr.Width - cl), cr.Height) : cr, marked, cellFmt.Fore, cellFmt.Bold);
            PaintPastFocus(g, c, item, col, cr);
            if (_past == null && _changed.Contains((item, col)))
            {
                using var tri = new SolidBrush(c.Warning);
                g.FillPolygon(tri, new[] { new Point(cr.X + 1, cr.Y + 1), new Point(cr.X + Dpi(9), cr.Y + 1), new Point(cr.X + 1, cr.Y + Dpi(9)) });
            }
            if (StampEngine.RowMarks(this, item, col) is { } stamps) StampEngine.PaintCell(g, this, stamps, cr, GetText(col, item).Length > 0);
            if (sticky?.ContainsKey(col) == true) StickyPaint.Fold(g, new RectangleF(cr.X, cr.Y, cr.Width, cr.Height - 1), Dpi(12f), 0, false);
            if (AllowEdit && i == _sel && ci == _curCol && _editCol == null && Focused)
                Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 200), new RectangleF(cr.X + Dpi(2), cr.Y + Dpi(3), cr.Width - Dpi(4), cr.Height - Dpi(6)), Dpi(5f), Dpi(1.5f));
            if (clipSt != null) g.Restore(clipSt);
        }
        g.DrawLine(rowLine, 0, y + RowPx - 1, Width, y + RowPx - 1);
    }

    // Detay alanı: hafif farklı zemin, sol kenarda ince Primary çizgi (iç grid ayrı bir alt kontrol olarak üstüne biner).
    void PaintDetailRow(Graphics g, OndaPalette c, DetailSlot slot, Rectangle rr)
    {
        using (var b = new SolidBrush(ColorX.Blend(c.Surface, c.SurfaceAlt, 0.85f))) g.FillRectangle(b, rr);
        bool last = slot.Index == slot.Count - 1;
        int top = slot.Index == 0 ? Dpi(4) : 0, bottom = last ? Dpi(4) : 0;
        using (var bar = new SolidBrush(ColorX.Alpha(c.Primary, 200))) g.FillRectangle(bar, Dpi(13) + RowHandleW, rr.Y + top, Dpi(2), Math.Max(1, rr.Height - top - bottom));
        if (last)
            using (var line = new Pen(ColorX.Alpha(c.Border, 110))) g.DrawLine(line, 0, rr.Bottom - 1, Width, rr.Bottom - 1);
    }

    void PaintCell(Graphics g, OndaPalette c, OndaGridColumn col, object item, Rectangle cr, bool selected, Color? fore = null, bool bold = false)
    {
        PaintFind(g, col, item, cr);
        var v = GetValue(col, item);
        switch (col.Kind)
        {
            case OndaColumnKind.Check:
            {
                bool on = v is true;
                float k = DpiScale;
                var box = new RectangleF(cr.X + (cr.Width - Dpi(16)) / 2f, cr.Y + (cr.Height - Dpi(16)) / 2f, Dpi(16), Dpi(16));
                if (on)
                {
                    Gfx.FillRound(g, c.Primary, box, Dpi(4f));
                    using var pen = new Pen(Color.White, 1.8f * k);
                    g.DrawLines(pen, new[] { new PointF(box.X + 4 * k, box.Y + 8.5f * k), new PointF(box.X + 7 * k, box.Y + 11.5f * k), new PointF(box.X + 12 * k, box.Y + 5.5f * k) });
                }
                else Gfx.DrawRound(g, c.BorderStrong, box, Dpi(4f), Dpi(1.4f));
                return;
            }
            case OndaColumnKind.Badge:
            {
                string s = GetText(col, item);
                if (s.Length == 0) return;
                var color = col.BadgeColor?.Invoke(v) ?? AutoBadgeColor(s, c);
                int w = Gfx.Measure(s, OndaTheme.FontSemiboldSmall).Width + Dpi(22);
                int x = col.EffectiveAlign == HorizontalAlignment.Center ? cr.X + (cr.Width - w) / 2 : col.EffectiveAlign == HorizontalAlignment.Right ? cr.Right - CellPad - w : cr.X + CellPad;
                var br = new RectangleF(x, cr.Y + (cr.Height - Dpi(22)) / 2f, Math.Min(w, cr.Width - CellPad * 2), Dpi(22));
                Gfx.FillRound(g, ColorX.Alpha(color, OndaTheme.Mode == OndaThemeMode.Light ? 34 : 50), br, Dpi(11f));
                using (var dot = new SolidBrush(ColorX.Readable(color))) g.FillEllipse(dot, br.X + Dpi(8), br.Y + Dpi(8), Dpi(6), Dpi(6));
                Gfx.Text(g, s, OndaTheme.FontSemiboldSmall, new Rectangle((int)br.X + Dpi(17), (int)br.Y, (int)br.Width - Dpi(19), (int)br.Height), ColorX.Readable(ColorX.Shade(color, -0.15f)), Gfx.Left);
                return;
            }
            case OndaColumnKind.Progress:
            {
                double d = ToDouble(v) ?? 0;
                double ratio = MathX.Clamp(d / (col.ProgressMax <= 0 ? 100 : col.ProgressMax), 0, 1);
                var color = col.ProgressColor?.Invoke(ratio) ?? c.Primary;
                int textW = Dpi(44);
                var bar = new RectangleF(cr.X + CellPad, cr.Y + cr.Height / 2f - Dpi(3), Math.Max(Dpi(10), cr.Width - CellPad * 2 - textW), Dpi(6));
                Gfx.FillRound(g, ColorX.Alpha(c.Text, 22), bar, Dpi(3f));
                if (ratio > 0) Gfx.FillRound(g, color, new RectangleF(bar.X, bar.Y, Math.Max(Dpi(6), (float)(bar.Width * ratio)), bar.Height), Dpi(3f));
                Gfx.Text(g, col.Format != null || col.Formatter != null ? GetText(col, item) : OndaStrings.Format(OndaStrings.Current.PercentFormat, d.ToString("0")), OndaTheme.FontSmall, new Rectangle((int)bar.Right + Dpi(6), cr.Y, textW - Dpi(6), cr.Height), c.TextMuted, Gfx.Left);
                return;
            }
        }

        string text = FormatValue(col, v);
        if (text.Length == 0) return;
        var tr = new Rectangle(cr.X + CellPad, cr.Y, cr.Width - CellPad * 2, cr.Height);
        var align = col.EffectiveAlign;
        var font = bold || col.Kind is OndaColumnKind.Money ? OndaTheme.FontSemibold : Font;

        // arama vurgusu
        if (_searchWords.Length > 0)
        {
            int full = Gfx.Measure(text, font).Width;
            if (full <= tr.Width)
            {
                int startX = align == HorizontalAlignment.Right ? tr.Right - full : align == HorizontalAlignment.Center ? tr.X + (tr.Width - full) / 2 : tr.X;
                string folded = Fold(text);
                foreach (var w in _searchWords)
                {
                    int idx = folded.IndexOf(w, StringComparison.Ordinal), len = w.Length;
                    if (idx < 0 || len == 0) continue;
                    int pre = idx == 0 ? 0 : Gfx.Measure(text.Substring(0, idx), font).Width;
                    int mw = Gfx.Measure(text.Substring(0, idx + len), font).Width - pre; // harf aralığını hesaba kat
                    Gfx.FillRound(g, ColorX.Alpha(c.Warning, OndaTheme.Mode == OndaThemeMode.Light ? 70 : 90), new RectangleF(startX + pre - Dpi(1), cr.Y + cr.Height / 2f - Dpi(10), mw + Dpi(2), Dpi(20)), Dpi(4f));
                }
            }
        }

        var color2 = fore ?? (col.Kind == OndaColumnKind.Money && ToDouble(v) is < 0 ? c.Danger : c.Text);
        Gfx.Text(g, text, font, tr, color2, AlignFlags(align));
    }

    internal static Color AutoBadgeColor(string s, OndaPalette c)
    {
        var palette = new[] { c.Primary, c.Success, c.Warning, c.Danger, c.Info, Color.FromArgb(124, 58, 237), Color.FromArgb(13, 148, 136) };
        int h = 0;
        foreach (char ch in s) h = h * 31 + ch;
        return palette[Math.Abs(h % palette.Length)];
    }

    void PaintFooter(Graphics g, OndaPalette c)
    {
        int top = Height - FooterH;
        using (var b = new SolidBrush(ColorX.Blend(c.Surface, c.SurfaceAlt, 0.7f))) g.FillRectangle(b, 0, top, Width, FooterH);
        using (var line = new Pen(c.Border)) g.DrawLine(line, 0, top, Width, top);

        var str = OndaStrings.Current;
        string count = _loading ? LoadingText : ServerMode ? ServerCountText() : _view.Count == _all.Count ? OndaStrings.Format(str.RecordsFormat, _view.Count) : OndaStrings.Format(str.FilteredRecordsFormat, _view.Count, _all.Count);
        if (_changed.Count > 0 && !_loading) count += "  •  " + OndaStrings.Format(str.ChangesFormat, _changed.Count);
        if (MultiSelectActive && _marked.Count > 1 && !_loading) count += "  •  " + OndaStrings.Format(str.GridSelectedFormat, _marked.Count);
        int countW = Gfx.Measure(count, OndaTheme.FontSemiboldSmall).Width;
        Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(Dpi(10), top, Dpi(16), FooterH), c.TextMuted, Gfx.Center);
        Gfx.Text(g, count, OndaTheme.FontSemiboldSmall, new Rectangle(Dpi(30), top, countW + Dpi(4), FooterH), _changed.Count > 0 ? ColorX.Readable(c.Warning) : c.TextMuted);

        int fw = FrozenWidth;
        foreach (var (col, r, frozen) in ColumnRectsEx(top, FooterH))
        {
            if (!col.ShowTotal || _loading || r.Right < 0 || r.Left > Width || (!frozen && r.Right <= fw)) continue;
            var clipSt = ClipScrolling(g, frozen, r, fw, top, FooterH);
            double sum = Sum(col);
            object boxed = col.Kind == OndaColumnKind.Money || col.Format == "N2" ? (object)(decimal)sum : sum;
            string s = "Σ " + FormatValue(col, boxed);
            var tr = new Rectangle(r.X + CellPad, r.Y, r.Width - CellPad * 2, r.Height);
            Gfx.Text(g, s, OndaTheme.FontSemibold, tr, c.Text, (Gfx.Left & ~TextFormatFlags.Left) | (col.EffectiveAlign == HorizontalAlignment.Left ? TextFormatFlags.Left : TextFormatFlags.Right));
            if (clipSt != null) g.Restore(clipSt);
        }
    }

    // Sabit alanın sağ kenarı: ince çizgi, kaydırılmışsa yumuşak gölge
    void PaintFrozenEdge(Graphics g, OndaPalette c)
    {
        var (fn, fw) = Frozen();
        if (fn == 0 || fw <= 0) return;
        int bottom = ShowFooter ? Height : DataBottom;
        using (var line = new Pen(ColorX.Alpha(c.Border, 230))) g.DrawLine(line, fw - 1, 0, fw - 1, bottom);
        if (_scrollX > 0 && Width - fw > Dpi(6))
        {
            var sh = new Rectangle(fw, 0, Dpi(6), Math.Max(1, bottom));
            using var br = new System.Drawing.Drawing2D.LinearGradientBrush(sh, ColorX.Alpha(Color.Black, OndaTheme.Mode == OndaThemeMode.Light ? 36 : 90), Color.Transparent, System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillRectangle(br, sh);
        }
    }

    // Kolon sürüklenirken: fareyi izleyen yarı saydam hayalet ve hedef çizgisi
    void PaintReorder(Graphics g, OndaPalette c)
    {
        if (_hdrCol == null) return;
        var vis = VisCols;
        int from = vis.IndexOf(_hdrCol);
        if (from < 0) return;
        int fw = FrozenWidth;

        if (_dropIdx >= 0 && _dropIdx < vis.Count)
        {
            var tr = ColumnRect(vis[_dropIdx]);
            int lx = _dropIdx > from ? tr.Right : tr.Left;
            if (from >= FrozenCount) lx = Math.Max(lx, fw);
            lx = MathX.Clamp(lx, 1, Width - 2);
            using var pen = new Pen(c.Primary, Dpi(2f));
            g.DrawLine(pen, lx, Dpi(2), lx, DataBottom);
        }

        var gr = new RectangleF(_dragX - _hdrGrab, Dpi(2), ColW(_hdrCol), Math.Max(Dpi(20), HeaderH - Dpi(4)));
        Gfx.FillRound(g, ColorX.Alpha(c.Primary, 46), gr, Dpi(6f));
        Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 160), gr, Dpi(6f));
        var rect = Rectangle.Round(gr);
        Gfx.Text(g, _hdrCol.Caption, OndaTheme.FontSemibold, new Rectangle(rect.X + CellPad, rect.Y, rect.Width - CellPad * 2, rect.Height), c.Primary, AlignFlags(_hdrCol.EffectiveAlign));
    }

    void PaintScrollBars(Graphics g, OndaPalette c)
    {
        if (VBar)
        {
            var th = VThumb();
            bool hot = _overVBar || _dragBar == 1;
            var r = hot ? th : new Rectangle(th.X + Dpi(2), th.Y, th.Width - Dpi(3), th.Height);
            Gfx.FillRound(g, ColorX.Alpha(c.Text, hot ? 120 : IsHover ? 70 : 40), r, r.Width / 2f);
        }
        if (HBar)
        {
            var th = HThumb();
            bool hot = _overHBar || _dragBar == 2;
            var r = hot ? th : new Rectangle(th.X, th.Y + Dpi(2), th.Width, th.Height - Dpi(3));
            Gfx.FillRound(g, ColorX.Alpha(c.Text, hot ? 120 : IsHover ? 70 : 40), r, r.Height / 2f);
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    /// <summary>Satırın ekran okuyucudaki adı: görünen hücre metinlerinin virgülle birleşimi (grup satırında grup başlığı).</summary>
    internal string RowAccessibleName(int index)
    {
        if (index < 0 || index >= SlotCount) return "";
        var row = Slot(index);
        if (row.Group is { } g) return g.Text;
        if (row.Item == null) return ServerMode ? OndaStrings.Current.ServerRowLoading : "";
        return string.Join(", ", VisibleColumns.Select(c => GetText(c, row.Item!)).Where(s => s.Length > 0));
    }

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleStates IOndaAccessible.A11yState => _loading ? AccessibleStates.Busy : AccessibleStates.None;
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Table;
    string IOndaAccessible.A11yName => string.IsNullOrEmpty(AccessibleName) ? OndaStrings.Current.A11yTable : AccessibleName;
    string? IOndaAccessible.A11yValue => _loading ? LoadingText : OndaStrings.Format(OndaStrings.Current.RecordsFormat, RowCount);
    int IOndaAccessible.A11yChildCount => _loading ? 0 : SlotCount;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var st = AccessibleStates.Selectable | AccessibleStates.Focusable;
        if (i == _sel) st |= AccessibleStates.Focused;
        if (IsSelectedSlot(i)) st |= AccessibleStates.Selected;
        if (MultiSelectActive) st |= AccessibleStates.MultiSelectable;
        var bounds = new Rectangle(0, DataTop + i * RowPx - (int)_scrollY, Width, RowPx);
        if (Slot(i).Detail != null) return new("", AccessibleRole.None, AccessibleStates.Invisible | AccessibleStates.Unavailable, bounds, null, null);
        var str = OndaStrings.Current;
        bool group = Slot(i).Group != null;
        if (group) st |= Slot(i).Group!.Collapsed ? AccessibleStates.Collapsed : AccessibleStates.Expanded;
        bool owner = HasDetails && !group && Slot(i).Item != null;
        bool open = owner && IsExpanded(Slot(i).Item!);
        if (owner) st |= open ? AccessibleStates.Expanded : AccessibleStates.Collapsed;
        return new(RowAccessibleName(i), AccessibleRole.Row, st, bounds, null, group ? str.ActionToggle : owner ? (open ? str.ActionCollapse : str.ActionExpand) : str.ActionSelect);
    }

    void IOndaAccessible.A11yChildAction(int i)
    {
        if (i < 0 || i >= SlotCount) return;
        SelectedIndex = i;
        if (Slot(i).Group is { } g) ToggleGroup(g);
        else if (HasDetails && Slot(i).Item is { } owner) ToggleRow(owner);
    }
}

/// <summary>Hücre değişikliği bilgisi.</summary>
public sealed class OndaCellEventArgs(object item, OndaGridColumn column, object? oldValue, object? newValue) : EventArgs
{
    public object Item { get; } = item;
    public OndaGridColumn Column { get; } = column;
    public object? OldValue { get; } = oldValue;
    /// <summary>CellValidating içinde değiştirilebilir.</summary>
    public object? NewValue { get; set; } = newValue;
    public bool Cancel { get; set; }
    public string? Error { get; set; }
}
