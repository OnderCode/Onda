using System.Collections;
using System.ComponentModel;

namespace Onda;

/// <summary>Takvim ısı haritasının görünümü.</summary>
public enum OndaHeatmapMode
{
    /// <summary>Yıllık görünüm: sütun = hafta, satır = gün (GitHub katkı grafiği gibi).</summary>
    Year,
    /// <summary>Tek ay: büyük hücreli, gün numaralı takvim.</summary>
    Month,
}

/// <summary>Bir güne tıklanınca gelen veri.</summary>
public sealed class OndaHeatmapDayEventArgs : EventArgs
{
    /// <summary>Günü oluşturur.</summary>
    public OndaHeatmapDayEventArgs(DateTime date, double value) { Date = date; Value = value; }

    /// <summary>Tıklanan gün (saat kısmı yok).</summary>
    public DateTime Date { get; }

    /// <summary>Günün değeri (veri yoksa 0).</summary>
    public double Value { get; }
}

/// <summary>Sürükleyerek seçilen tarih aralığı.</summary>
public sealed class OndaHeatmapRangeEventArgs : EventArgs
{
    /// <summary>Aralığı oluşturur.</summary>
    public OndaHeatmapRangeEventArgs(DateTime from, DateTime to, double total) { From = from; To = to; Total = total; }

    /// <summary>İlk gün.</summary>
    public DateTime From { get; }

    /// <summary>Son gün (dahil).</summary>
    public DateTime To { get; }

    /// <summary>Aralıktaki değerlerin toplamı.</summary>
    public double Total { get; }
}

/// <summary>
/// Yıllık yoğunluk takvimi (GitHub katkı grafiği tarzı): günlük satış, sipariş, devam ya da giriş sayısı gibi değerleri
/// 5 seviyeli renk ölçeğiyle gösterir. Üstte ay etiketleri, altta özet ve lejant; üzerine gelince ipucu, tıklama, sürükleyerek
/// aralık seçimi ve tam klavye desteği vardır. <see cref="Mode"/> ile tek aylık büyük takvim görünümüne geçilir.
/// </summary>
[ToolboxItem(true), DefaultEvent("DayClick")]
[System.Drawing.ToolboxBitmap(typeof(OndaCalendarHeatmap))]
public partial class OndaCalendarHeatmap : OndaControl, IOndaAccessible
{
    const int WaveMs = 900;

    readonly Dictionary<DateTime, double> _data = new();
    readonly DayValues _values;
    readonly Tween _reveal = new(1f), _pop = new(1f);

    OndaHeatmapMode _mode = OndaHeatmapMode.Year;
    DateTime? _start, _end, _today, _viewMonth, _selected, _rangeFrom, _rangeTo, _hover, _dragFrom;
    int _cellSize = 12, _cellGap = 3, _navHover;
    bool _autoFit = true, _allowRange, _showFooter = true, _dragging, _pendingWave;
    Color _accent = Color.Empty;
    Color[]? _scale;
    double[]? _thresholds, _thrCache;
    string? _unit, _summaryFormat, _tooltipFormat;
    Func<DateTime, double, string>? _valueFormatter;
    int _labelWKey = -1, _labelWCache, _labelHCache;
    object? _labelStrings;

    /// <summary>Bir güne tıklanınca (ya da seçili günde Enter'a basılınca).</summary>
    public event EventHandler<OndaHeatmapDayEventArgs>? DayClick;

    /// <summary>Sürükleyerek tarih aralığı seçilince (<see cref="AllowRangeSelect"/>).</summary>
    public event EventHandler<OndaHeatmapRangeEventArgs>? RangeSelected;

    /// <summary><see cref="SelectedDate"/> değişince.</summary>
    public event EventHandler? SelectedDateChanged;

    /// <summary>Isı haritasını oluşturur.</summary>
    public OndaCalendarHeatmap()
    {
        _values = new DayValues(this);
        TabStop = true;
        Size = new Size(Dpi(780), Dpi(170));
    }

    // ---------------- Veri ----------------

    /// <summary>
    /// Günlük değerler (anahtarın yalnız tarih kısmı esastır). Eleman ekleyip çıkarmak görünümü günceller.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IDictionary<DateTime, double> Values => _values;

    /// <summary>Bütün değerleri verilenlerle değiştirir. Aynı güne birden çok değer gelirse toplanır; hücreler soldan sağa dalgayla belirir.</summary>
    public void SetValues(IEnumerable<KeyValuePair<DateTime, double>> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        _data.Clear();
        foreach (var kv in values)
        {
            var d = kv.Key.Date;
            _data[d] = _data.TryGetValue(d, out var old) ? old + kv.Value : kv.Value;
        }
        Changed(true);
    }

    /// <summary>Bütün değerleri siler.</summary>
    public void Clear()
    {
        if (_data.Count == 0) return;
        _data.Clear();
        Changed(false);
    }

    /// <summary>Giriş dalgasını yeniden oynatır.</summary>
    public void Replay() => StartWave();

    /// <summary>Günün değeri (veri yoksa 0).</summary>
    public double GetValue(DateTime date) => _data.TryGetValue(date.Date, out var v) ? v : 0d;

    /// <summary>Günün renk seviyesi (0 = boş, 1–4 = koyulaşan).</summary>
    public int GetLevel(DateTime date) => LevelOf(GetValue(date), EffectiveThresholds());

    /// <summary>Görüntülenen aralıktaki değerlerin toplamı (negatifler sayılmaz).</summary>
    public double Total
    {
        get
        {
            var (s, e) = Range();
            return SumRange(s, e);
        }
    }

    // ---------------- Tarih aralığı ----------------

    /// <summary>"Bugün" (testlerde sabitlemek için). Atanmazsa <see cref="DateTime.Today"/>.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Today
    {
        get => (_today ?? DateTime.Today).Date;
        set { _today = value.Date; RangeChanged(); }
    }

    /// <summary>Yıl görünümünün ilk günü. Atanmazsa bitişten 53 hafta (53 sütun) geriye, Pazartesiye hizalı.</summary>
    [Category("Onda")]
    public DateTime StartDate
    {
        get => YearRange().Start;
        set { _start = value.Date; RangeChanged(); }
    }

    /// <summary>Yıl görünümünün son günü (dahil). Atanmazsa <see cref="Today"/>.</summary>
    [Category("Onda")]
    public DateTime EndDate
    {
        get => YearRange().End;
        set { _end = value.Date; RangeChanged(); }
    }

    bool ShouldSerializeStartDate() => _start != null;
    void ResetStartDate() { _start = null; RangeChanged(); }
    bool ShouldSerializeEndDate() => _end != null;
    void ResetEndDate() { _end = null; RangeChanged(); }

    /// <summary>Görünüm: yıl ya da tek ay.</summary>
    [Category("Onda"), DefaultValue(OndaHeatmapMode.Year)]
    public OndaHeatmapMode Mode
    {
        get => _mode;
        set { if (_mode == value) return; _mode = value; _hover = null; RangeChanged(); }
    }

    /// <summary>Ay görünümünde gösterilen ay (herhangi bir günü). Atanmazsa bu ay.</summary>
    [Category("Onda")]
    public DateTime ViewMonth
    {
        get { var v = _viewMonth ?? Today; return new DateTime(v.Year, v.Month, 1); }
        set { _viewMonth = new DateTime(value.Year, value.Month, 1); _hover = null; RangeChanged(); }
    }

    bool ShouldSerializeViewMonth() => _viewMonth != null;
    void ResetViewMonth() { _viewMonth = null; RangeChanged(); }

    // ---------------- Görünüm ayarları ----------------

    /// <summary>Hücre boyutu (mantıksal px; 6–40). <see cref="AutoFit"/> kapalıyken ya da ay görünümünde alt sınır olarak kullanılır.</summary>
    [Category("Onda"), DefaultValue(12)]
    public int CellSize
    {
        get => _cellSize;
        set { _cellSize = MathX.Clamp(value, 6, 40); Invalidate(); }
    }

    /// <summary>Hücreler arası boşluk (mantıksal px; 1–8).</summary>
    [Category("Onda"), DefaultValue(3)]
    public int CellGap
    {
        get => _cellGap;
        set { _cellGap = MathX.Clamp(value, 1, 8); Invalidate(); }
    }

    /// <summary>Hücre boyutu genişliğe sığacak şekilde 8–18 px arasında ayarlanır (yıl görünümü).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AutoFit
    {
        get => _autoFit;
        set { _autoFit = value; Invalidate(); }
    }

    /// <summary>Altta özet ve lejant satırı.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowFooter
    {
        get => _showFooter;
        set { _showFooter = value; Invalidate(); }
    }

    /// <summary>Tek renkli ölçeğin vurgu rengi (boşsa tema vurgusu). Açıktan koyuya 4 ton üretilir.</summary>
    [Category("Onda")]
    public Color Accent
    {
        get => _accent;
        set { _accent = value; Invalidate(); }
    }

    bool ShouldSerializeAccent() => !_accent.IsEmpty;
    void ResetAccent() { _accent = Color.Empty; Invalidate(); }

    /// <summary>
    /// 5 renk: [0] boş hücre, [1]–[4] açıktan koyuya. Okunca geçerli ölçeği verir; null atamak varsayılana döner.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color[] ColorScale
    {
        get => (Color[])Scale().Clone();
        set
        {
            if (value != null && value.Length != 5) throw new ArgumentException("ColorScale 5 renk içermeli.", nameof(value));
            _scale = value == null ? null : (Color[])value.Clone();
            Invalidate();
        }
    }

    /// <summary>
    /// Seviye sınırları: 1.–3. seviyenin üst sınırı (3 değer, artan); bunun üstü 4. seviye. Null ise sıfır olmayan değerlerin
    /// dörtte bir dilimleri (quantile) kullanılır.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double[]? Thresholds
    {
        get => _thresholds == null ? null : (double[])_thresholds.Clone();
        set
        {
            if (value != null && value.Length == 0) value = null;
            _thresholds = value == null ? null : (double[])value.Clone();
            if (_thresholds != null) Array.Sort(_thresholds);
            Invalidate();
        }
    }

    /// <summary>Değerin birimi ("sipariş", "TL"). Null ise <see cref="OndaStrings.HeatmapUnit"/>; boş metin birimi gizler.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? ValueUnit
    {
        get => _unit;
        set { _unit = value; Invalidate(); }
    }

    /// <summary>Özet metin kalıbı ({0} toplam, {1} birim, {2} dönem). Null ise <see cref="OndaStrings"/>.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? SummaryFormat
    {
        get => _summaryFormat;
        set { _summaryFormat = string.IsNullOrEmpty(value) ? null : value; Invalidate(); }
    }

    /// <summary>İpucu kalıbı ({0} değer, {1} birim, {2} tarih). Null ise <see cref="OndaStrings"/>.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? TooltipFormat
    {
        get => _tooltipFormat;
        set { _tooltipFormat = string.IsNullOrEmpty(value) ? null : value; }
    }

    /// <summary>İpucu metnini tamamen üreten işlev (tarih, değer → metin). Verilirse <see cref="TooltipFormat"/> yok sayılır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DateTime, double, string>? ValueFormatter
    {
        get => _valueFormatter;
        set => _valueFormatter = value;
    }

    // ---------------- Seçim ----------------

    /// <summary>Sürükleyerek tarih aralığı seçmeye (<see cref="RangeSelected"/>) izin ver.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowRangeSelect
    {
        get => _allowRange;
        set { _allowRange = value; if (!value) ClearRange(); }
    }

    /// <summary>Seçili (klavye imlecinin bulunduğu) gün; yoksa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? SelectedDate
    {
        get => _selected;
        set => SetSelected(value?.Date);
    }

    /// <summary>Seçili aralığın ilk günü (aralık yoksa null).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? SelectedFrom => _rangeFrom;

    /// <summary>Seçili aralığın son günü (aralık yoksa null).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? SelectedTo => _rangeTo;

    /// <summary>Gün ve aralık seçimini kaldırır.</summary>
    public void ClearSelection()
    {
        bool had = _selected != null || _rangeFrom != null;
        _rangeFrom = _rangeTo = _rangeAnchor = null;
        SetSelected(null);
        if (had) Invalidate();
    }

    // ---------------- Değişiklik bildirimleri ----------------

    void Changed(bool wave)
    {
        _thrCache = null;
        Invalidate();
        A11yNotify(AccessibleEvents.ValueChange);
        if (wave) StartWave();
    }

    void RangeChanged()
    {
        _thrCache = null;
        _rangeFrom = _rangeTo = null;
        Invalidate();
        A11yNotify(AccessibleEvents.ValueChange);
    }

    void StartWave()
    {
        if (!IsHandleCreated) { _pendingWave = true; return; }
        _pendingWave = false;
        _reveal.Snap(0f);
        _reveal.To(1f, WaveMs, OndaMotion.Linear);
        Animate();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_pendingWave || (_data.Count > 0 && !_waved)) StartWave();
        else if (!_reveal.Done) Animate();
        if (_data.Count > 0) _waved = true;
    }

    bool _waved;

    /// <inheritdoc />
    protected override bool OnAnimate()
    {
        bool more = _reveal.Advance();
        if (_pop.Advance()) more = true;
        return more;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTooltip.Remove(this);
        base.Dispose(disposing);
    }

    // ---------------- Veri sözlüğü ----------------

    /// <summary>Tarihin saat kısmını atan ve değişiklikleri bildiren sözlük sarmalayıcısı.</summary>
    sealed class DayValues : IDictionary<DateTime, double>
    {
        readonly OndaCalendarHeatmap _o;
        public DayValues(OndaCalendarHeatmap o) { _o = o; }

        Dictionary<DateTime, double> D => _o._data;
        void Touch() => _o.Changed(_o._reveal.Done);

        public double this[DateTime key]
        {
            get => D[key.Date];
            set { D[key.Date] = value; Touch(); }
        }

        public ICollection<DateTime> Keys => D.Keys;
        public ICollection<double> Values => D.Values;
        public int Count => D.Count;
        public bool IsReadOnly => false;

        public void Add(DateTime key, double value) { D.Add(key.Date, value); Touch(); }
        public void Add(KeyValuePair<DateTime, double> item) => Add(item.Key, item.Value);
        public void Clear() { if (D.Count == 0) return; D.Clear(); Touch(); }
        public bool Contains(KeyValuePair<DateTime, double> item) => D.TryGetValue(item.Key.Date, out var v) && v == item.Value;
        public bool ContainsKey(DateTime key) => D.ContainsKey(key.Date);
        public void CopyTo(KeyValuePair<DateTime, double>[] array, int arrayIndex) => ((ICollection<KeyValuePair<DateTime, double>>)D).CopyTo(array, arrayIndex);
        public IEnumerator<KeyValuePair<DateTime, double>> GetEnumerator() => D.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => D.GetEnumerator();
        public bool Remove(DateTime key) { bool r = D.Remove(key.Date); if (r) Touch(); return r; }
        public bool Remove(KeyValuePair<DateTime, double> item) => Contains(item) && Remove(item.Key);
        public bool TryGetValue(DateTime key, out double value) => D.TryGetValue(key.Date, out value);
    }
}
