using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>Etkinliğin türü: düğümün rengini ve varsayılan ikonunu belirler.</summary>
public enum OndaTimelineKind
{
    /// <summary>Bilgi (vurgu rengi).</summary>
    Info,
    /// <summary>Başarı (yeşil).</summary>
    Success,
    /// <summary>Uyarı (sarı/turuncu).</summary>
    Warning,
    /// <summary>Hata ya da tehlike (kırmızı).</summary>
    Danger,
    /// <summary>Nötr (soluk gri).</summary>
    Neutral,
}

/// <summary>Etkinlik akışındaki tek kayıt (oluşturuldu, onaylandı, ödeme alındı…).</summary>
[ToolboxItem(false)]
public class OndaTimelineItem
{
    DateTime _time;
    string _title = "", _description = "", _icon = "", _user = "";
    OndaTimelineKind _kind;

    internal OndaTimeline? Owner;
    // Ölçüm önbelleği (genişlik değişince ya da açıklama değişince geçersiz)
    internal int MeasuredW = -1, DescFullH, DescLines;

    public OndaTimelineItem() { }
    public OndaTimelineItem(DateTime time, string title, string description = "", OndaTimelineKind kind = OndaTimelineKind.Info, string user = "", string icon = "")
    {
        _time = time; _title = title ?? ""; _description = description ?? ""; _kind = kind; _user = user ?? ""; _icon = icon ?? "";
    }

    /// <summary>Etkinliğin zamanı (göreli zaman ve gün başlığı bundan türetilir).</summary>
    public DateTime Time { get => _time; set { _time = value; Changed(true); } }

    /// <summary>Kalın başlık satırı.</summary>
    public string Title { get => _title; set { _title = value ?? ""; Changed(false); } }

    /// <summary>İsteğe bağlı ayrıntı metni; 3 satırdan uzunsa "devamı" bağlantısı çıkar.</summary>
    public string Description { get => _description; set { _description = value ?? ""; MeasuredW = -1; Changed(false); } }

    /// <summary>Düğümdeki glif (Segoe Fluent/MDL2). Boşsa türe göre varsayılan.</summary>
    public string Icon { get => _icon; set { _icon = value ?? ""; Changed(false); } }

    /// <summary>Etkinliğin türü (düğüm rengi).</summary>
    public OndaTimelineKind Kind { get => _kind; set { _kind = value; Changed(false); } }

    /// <summary>İşlemi yapan kişi (boşsa gösterilmez).</summary>
    public string User { get => _user; set { _user = value ?? ""; Changed(false); } }

    /// <summary>Uygulamanın kayıtla ilişkilendirdiği serbest nesne.</summary>
    public object? Tag { get; set; }

    void Changed(bool order) => Owner?.ItemChanged(order);
}

/// <summary>Etkinlik olayı verisi.</summary>
public class OndaTimelineItemEventArgs : EventArgs
{
    public OndaTimelineItemEventArgs(OndaTimelineItem item) { Item = item; }
    public OndaTimelineItem Item { get; }
}

/// <summary>Etkinlik koleksiyonu; ekleme/çıkarma akışı günceller (yeni en güncel kayıt üstte kayarak belirir).</summary>
public sealed class OndaTimelineItemCollection : Collection<OndaTimelineItem>
{
    readonly OndaTimeline _owner;
    internal OndaTimelineItemCollection(OndaTimeline owner) { _owner = owner; }

    protected override void InsertItem(int index, OndaTimelineItem item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        base.InsertItem(index, item);
        _owner.ItemInserted(item);
    }

    protected override void RemoveItem(int index)
    {
        var it = this[index];
        base.RemoveItem(index);
        _owner.ItemRemoved(it);
    }

    protected override void ClearItems()
    {
        var old = Items.ToArray();
        base.ClearItems();
        _owner.ItemsCleared(old);
    }

    protected override void SetItem(int index, OndaTimelineItem item)
    {
        RemoveAt(index);
        Insert(index, item);
    }

    /// <summary>Birçok kaydı tek seferde ekler (animasyon yok, tek yerleşim).</summary>
    public void AddRange(IEnumerable<OndaTimelineItem> items)
    {
        _owner.BeginBulk();
        try { foreach (var it in items) Add(it); }
        finally { _owner.EndBulk(); }
    }
}

/// <summary>
/// Etkinlik akışı: dikey çizgi üzerinde renkli düğümler, güne göre gruplama başlıkları ("Bugün", "Dün", "12 Kasım"),
/// göreli zaman ("3 dk önce", "dün 14:20"), 3 satırdan uzun açıklamada "devamı" bağlantısı ve işlemi yapan kişi.
/// Yalnız görünen satırlar çizilir (1.000+ kayıt akıcı); fare tekerleği/ok tuşlarıyla yumuşak kaydırılır.
/// Yeni en güncel kayıt eklenince üstte kayarak belirir.
/// </summary>
[ToolboxItem(true), DefaultEvent("ItemClick")]
[System.Drawing.ToolboxBitmap(typeof(OndaTimeline))]
public class OndaTimeline : OndaControl, IOndaAccessible
{
    static string MonthName(int month) => OndaStrings.Current.MonthNames[month - 1];
    static string DayName(DayOfWeek d) => OndaStrings.Current.DayNames[(int)d];

    // Kullanıcı rengi paleti (doygunluğu düşük, koyu temada okunur)
    static readonly Color[] Palette =
    {
        Color.FromArgb(99, 102, 241), Color.FromArgb(14, 165, 233), Color.FromArgb(16, 185, 129), Color.FromArgb(217, 119, 6),
        Color.FromArgb(219, 39, 119), Color.FromArgb(139, 92, 246), Color.FromArgb(13, 148, 136),
    };

    struct Row
    {
        public bool Header;
        public string Text;
        public OndaTimelineItem? Item;
        public int Top, H, FullH;
        public int ShownDescH;   // çizilen açıklama yüksekliği (kırpılmış olabilir)
        public bool HasLink;     // "devamı" bağlantısı var
        public int ItemOrder;    // sıralı liste indeksi (üstbilgide -1)
    }

    readonly OndaTimelineItemCollection _items = null!;
    OndaTimelineItem[] _sorted = Array.Empty<OndaTimelineItem>();
    Row[] _rows = Array.Empty<Row>();
    int[] _itemRow = Array.Empty<int>();
    readonly HashSet<OndaTimelineItem> _expanded = new();
    bool _dirty = true, _bulk;
    int _layW = -1;
    int _total;
    int _scroll;
    float _scrollF;       // yumuşak kaydırma değeri
    int _scrollTarget;
    bool _newestFirst = true, _animateNew = true, _showUser = true;
    int _maxLines = 3;
    DateTime? _now;
    DateTime _newestTime = DateTime.MinValue;

    int _hoverRow = -1;
    bool _hoverLink, _hoverTime;
    bool _barHover, _barDrag;
    float _barGrab;

    OndaTimelineItem? _enterItem;
    readonly Tween _enter = new(1f);
    OndaTimelineItem? _anchorItem;

    string? _moreText, _lessText, _todayText, _yesterdayText, _emptyTitle, _emptyText, _a11yName;

    public OndaTimeline()
    {
        _items = new OndaTimelineItemCollection(this);
        Size = new Size(Dpi(420), Dpi(480));
        TabStop = true;
    }

    /// <summary>Akıştaki etkinlik kayıtları.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public OndaTimelineItemCollection Items => _items;

    /// <summary>true: en güncel kayıt üstte (varsayılan).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool NewestFirst { get => _newestFirst; set { if (_newestFirst == value) return; _newestFirst = value; Dirty(); } }

    /// <summary>Yeni en güncel kayıt eklenince üstte kayarak belirsin mi?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AnimateNewItems { get => _animateNew; set => _animateNew = value; }

    /// <summary>İşlemi yapan kişi satırı gösterilsin mi?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowUser { get => _showUser; set { if (_showUser == value) return; _showUser = value; Dirty(); } }

    /// <summary>Açıklamanın "devamı" bağlantısından önce gösterilen en çok satırı.</summary>
    [Category("Onda"), DefaultValue(3)]
    public int MaxDescriptionLines { get => _maxLines; set { value = Math.Max(1, value); if (_maxLines == value) return; _maxLines = value; Dirty(); } }

    /// <summary>"Şimdi" kabul edilen an (göreli zaman ve gün başlıkları için). Boşsa sistem saati; demo/test için sabitlenebilir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Now { get => _now ?? DateTime.Now; set { _now = value; Dirty(); } }

    /// <summary>Bir kayda tıklandı.</summary>
    public event EventHandler<OndaTimelineItemEventArgs>? ItemClick;

    // Görünen metinler (Türkçe varsayılan; OndaStrings'e taşınacak)
    /// <summary>Uzun açıklamanın altındaki bağlantı (kapalıyken).</summary>
    [Category("Onda"), DefaultValue("Devamını göster")]
    public string MoreText { get => _moreText ?? OndaStrings.Current.TimelineMore; set { _moreText = value; Dirty(); } }

    /// <summary>Açılmış açıklamanın altındaki bağlantı.</summary>
    [Category("Onda"), DefaultValue("Daha az göster")]
    public string LessText { get => _lessText ?? OndaStrings.Current.TimelineLess; set { _lessText = value; Dirty(); } }

    /// <summary>Bugünün grup başlığı.</summary>
    [Category("Onda"), DefaultValue("Bugün")]
    public string TodayText { get => _todayText ?? OndaStrings.Current.TimelineToday; set { _todayText = value; Dirty(); } }

    /// <summary>Dünün grup başlığı.</summary>
    [Category("Onda"), DefaultValue("Dün")]
    public string YesterdayText { get => _yesterdayText ?? OndaStrings.Current.TimelineYesterday; set { _yesterdayText = value; Dirty(); } }

    /// <summary>Boş durum başlığı.</summary>
    [Category("Onda"), DefaultValue("Henüz etkinlik yok")]
    public string EmptyTitle { get => _emptyTitle ?? OndaStrings.Current.TimelineEmptyTitle; set { _emptyTitle = value; Invalidate(); } }

    /// <summary>Boş durum açıklaması.</summary>
    [Category("Onda"), DefaultValue("Bu kayıtla ilgili işlemler gerçekleştikçe burada sıralanır.")]
    public string EmptyText { get => _emptyText ?? OndaStrings.Current.TimelineEmptyText; set { _emptyText = value; Invalidate(); } }

    /// <summary>Ekran okuyucudaki kontrol adı.</summary>
    [Category("Onda"), DefaultValue("Etkinlik akışı")]
    public string AccessibleListName { get => _a11yName ?? OndaStrings.Current.TimelineListName; set => _a11yName = value; }

    // ---------------- Zaman biçimleri ----------------

    /// <summary>Göreli zaman: "şimdi", "3 dk önce", "2 sa önce", "bugün 14:20", "dün 14:20", "Salı 09:05", "12 Kasım 14:20".</summary>
    public static string FormatRelative(DateTime time, DateTime now)
    {
        var s = OndaStrings.Current;
        var diff = now - time;
        if (diff.TotalSeconds < 60 && diff.TotalSeconds > -60) return s.TimelineJustNow;
        string hm = time.ToString("HH:mm");
        if (diff.TotalSeconds < 0) return FormatAbsolute(time, now);
        if (diff.TotalMinutes < 60) return string.Format(s.TimelineMinutesAgoFormat, (int)diff.TotalMinutes);
        int days = (now.Date - time.Date).Days;
        if (days == 0) return diff.TotalHours < 6 ? string.Format(s.TimelineHoursAgoFormat, (int)diff.TotalHours) : string.Format(s.TimelineTodayAtFormat, hm);
        if (days == 1) return string.Format(s.TimelineYesterdayAtFormat, hm);
        if (days < 7) return DayName(time.DayOfWeek) + " " + hm;
        return FormatAbsolute(time, now);
    }

    static string DateText(DateTime d, DateTime now)
        => d.Year != now.Year
            ? string.Format(OndaStrings.Current.TimelineDateYearFormat, d.Day, MonthName(d.Month), d.Year)
            : string.Format(OndaStrings.Current.TimelineDateFormat, d.Day, MonthName(d.Month));

    static string FormatAbsolute(DateTime time, DateTime now)
        => DateText(time, now) + " " + time.ToString("HH:mm");

    /// <summary>Gün grup başlığı: "Bugün", "Dün", "12 Kasım" (yıl farklıysa "12 Kasım 2025"). today/yesterday verilmezse OndaStrings kullanılır.</summary>
    public static string FormatDay(DateTime day, DateTime now, string? today = null, string? yesterday = null)
    {
        int d = (now.Date - day.Date).Days;
        if (d == 0) return today ?? OndaStrings.Current.TimelineToday;
        if (d == 1) return yesterday ?? OndaStrings.Current.TimelineYesterday;
        return DateText(day, now);
    }

    /// <summary>İpucu için tam zaman: "12 Kasım 2026 Perşembe, 14:20".</summary>
    public static string FormatFull(DateTime t)
        => string.Format(OndaStrings.Current.TimelineFullDateFormat, t.Day, MonthName(t.Month), t.Year, DayName(t.DayOfWeek), t.ToString("HH:mm"));

    // ---------------- Veri değişimi ----------------

    internal void BeginBulk() => _bulk = true;
    internal void EndBulk() { _bulk = false; Dirty(); }

    void Dirty()
    {
        _dirty = true;
        if (_bulk) return;
        if (IsHandleCreated) Invalidate();
    }

    internal void ItemChanged(bool order) { Dirty(); }

    internal void ItemInserted(OndaTimelineItem it)
    {
        it.Owner = this;
        it.MeasuredW = -1;
        bool newest = it.Time >= _newestTime;
        if (it.Time > _newestTime) _newestTime = it.Time;
        if (!_bulk && _animateNew && newest && _newestFirst && _items.Count > 1 && IsHandleCreated && Visible && OndaMotion.On)
        {
            if (_scrollTarget <= 0) { _enterItem = it; _enter.Snap(0f); _enter.To(1f, 280, OndaMotion.EaseOut); Animate(); }
            else _anchorItem = it; // aşağıda okunurken görünüm kaymasın
        }
        Dirty();
    }

    internal void ItemRemoved(OndaTimelineItem it)
    {
        it.Owner = null;
        _expanded.Remove(it);
        if (ReferenceEquals(_enterItem, it)) _enterItem = null;
        RecomputeNewest();
        Dirty();
    }

    internal void ItemsCleared(OndaTimelineItem[] old)
    {
        foreach (var it in old) it.Owner = null;
        _expanded.Clear();
        _enterItem = null;
        _newestTime = DateTime.MinValue;
        _scroll = _scrollTarget = 0; _scrollF = 0;
        Dirty();
    }

    void RecomputeNewest()
    {
        _newestTime = DateTime.MinValue;
        foreach (var it in _items) if (it.Time > _newestTime) _newestTime = it.Time;
    }

    // ---------------- Ölçüler (mantıksal px → Dpi) ----------------

    int RailX => Dpi(24);
    int NodeD => Dpi(28);
    int TextX => Dpi(52);
    int RightPad => Dpi(18);
    int TextW => Math.Max(Dpi(40), Width - TextX - RightPad);
    int HeaderH => Dpi(34);
    int TitleBand => Dpi(28);
    int RowTopPad => Dpi(4);
    int RowBottomPad => Dpi(14);
    int LinkH => Dpi(20);
    int UserH => Dpi(24);
    int LineH => Math.Max(Dpi(14), Gfx.Measure("Ag", OndaTheme.Font).Height + Dpi(2));

    const TextFormatFlags DescFlags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

    // ---------------- Yerleşim ----------------

    /// <summary>Sıralar, gruplar ve her satırın tam yüksekliğini ölçer (yalnız veri/genişlik değişince).</summary>
    void Measure()
    {
        int w = TextW;
        if (!_dirty && w == _layW) return;
        _dirty = false;
        _layW = w;
        var now = Now;
        _sorted = (_newestFirst ? _items.OrderByDescending(i => i.Time) : _items.OrderBy(i => i.Time)).ToArray();
        var rows = new List<Row>(_sorted.Length + 16);
        var itemRow = new int[_sorted.Length];
        int lineH = LineH;
        DateTime? day = null;
        for (int i = 0; i < _sorted.Length; i++)
        {
            var it = _sorted[i];
            if (day == null || day.Value != it.Time.Date)
            {
                day = it.Time.Date;
                rows.Add(new Row { Header = true, Text = FormatDay(day.Value, now, TodayText, YesterdayText), FullH = HeaderH, ItemOrder = -1 });
            }
            if (it.MeasuredW != w)
            {
                it.MeasuredW = w;
                if (it.Description.Length == 0) { it.DescFullH = 0; it.DescLines = 0; }
                else
                {
                    var sz = TextRenderer.MeasureText(it.Description, OndaTheme.Font, new Size(w, int.MaxValue), DescFlags & ~TextFormatFlags.EndEllipsis);
                    it.DescFullH = sz.Height;
                    it.DescLines = Math.Max(1, (int)Math.Round(sz.Height / (double)Math.Max(1, lineH - Dpi(2))));
                }
            }
            bool hasDesc = it.Description.Length > 0;
            bool clampable = hasDesc && it.DescLines > _maxLines;
            bool open = clampable && _expanded.Contains(it);
            int descH = !hasDesc ? 0 : clampable && !open ? _maxLines * (lineH - Dpi(2)) : it.DescFullH;
            int h = RowTopPad + TitleBand - Dpi(2) + descH + (clampable ? LinkH : 0)
                    + (_showUser && it.User.Length > 0 ? UserH : 0) + RowBottomPad;
            itemRow[i] = rows.Count;
            rows.Add(new Row { Item = it, FullH = h, ShownDescH = descH, HasLink = clampable, ItemOrder = i });
        }
        _rows = rows.ToArray();
        _itemRow = itemRow;
        Place();
        if (_anchorItem != null)
        {
            int idx = Array.IndexOf(_sorted, _anchorItem);
            if (idx >= 0) { int d = _rows[_itemRow[idx]].FullH; _scroll += d; _scrollTarget += d; _scrollF += d; }
            _anchorItem = null;
        }
        ClampScroll(true);
    }

    /// <summary>Üst konumları verir; yeni eklenen satırın yüksekliği animasyonla büyür.</summary>
    void Place()
    {
        int y = Dpi(8);
        float e = _enterItem != null ? _enter.Value : 1f;
        for (int i = 0; i < _rows.Length; i++)
        {
            ref var r = ref _rows[i];
            r.Top = y;
            r.H = r.Item != null && ReferenceEquals(r.Item, _enterItem) && e < 1f ? (int)Math.Round(r.FullH * OndaMotion.EaseOut(e)) : r.FullH;
            y += r.H;
        }
        _total = y + Dpi(8);
    }

    int MaxScroll() { Measure(); return Math.Max(0, _total - Height); }

    void ClampScroll(bool snap)
    {
        int max = Math.Max(0, _total - Height);
        _scrollTarget = MathX.Clamp(_scrollTarget, 0, max);
        if (snap) { _scrollF = _scrollTarget; _scroll = _scrollTarget; }
        else { _scrollF = MathX.Clamp(_scrollF, 0f, max); _scroll = (int)Math.Round(_scrollF); }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_items != null) { _dirty = true; }
    }

    int FirstVisibleRow(int top)
    {
        int lo = 0, hi = _rows.Length - 1, res = _rows.Length;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (_rows[mid].Top + _rows[mid].H > top) { res = mid; hi = mid - 1; } else lo = mid + 1;
        }
        return res;
    }

    // ---------------- Kaydırma ----------------

    /// <summary>En üste kaydırır.</summary>
    public void ScrollToTop() { Measure(); GoTo(0); }

    void GoTo(int target)
    {
        _scrollTarget = target;
        ClampScroll(false);
        if (IsHandleCreated && Visible) Animate(); else { _scrollF = _scrollTarget; _scroll = _scrollTarget; }
    }

    /// <summary>Kaydı görünür alana getirir (üstten biraz boşlukla).</summary>
    public void ScrollTo(OndaTimelineItem item)
    {
        Measure();
        int idx = Array.IndexOf(_sorted, item);
        if (idx < 0) return;
        GoTo(Math.Max(0, _rows[_itemRow[idx]].Top - Dpi(8)));
    }

    internal int ScrollOffset => _scroll;
    internal int ContentHeight { get { Measure(); return _total; } }
    internal int RowCount { get { Measure(); return _rows.Length; } }
    internal int HeaderCount { get { Measure(); return _rows.Count(r => r.Header); } }
    internal string HeaderTextAt(int rowIndex) { Measure(); return _rows[rowIndex].Header ? _rows[rowIndex].Text : ""; }

    /// <summary>Şu an çizilecek (görünür) satır sayısı: sanal çizimin ölçüsü.</summary>
    internal int VisibleRowCount
    {
        get
        {
            Measure();
            int first = FirstVisibleRow(_scroll), n = 0;
            for (int i = first; i < _rows.Length && _rows[i].Top < _scroll + Height; i++) n++;
            return n;
        }
    }

    void ScrollBy(int d)
    {
        Measure();
        _scrollTarget += d;
        GoTo(_scrollTarget);
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        if (_enterItem != null)
        {
            if (_enter.Advance()) more = true; else _enterItem = null;
            Place();
            ClampScroll(false);
        }
        if (Math.Abs(_scrollTarget - _scrollF) > 0.5f)
        {
            _scrollF += (_scrollTarget - _scrollF) * 0.3f;
            _scroll = (int)Math.Round(_scrollF);
            more = true;
        }
        else if (_scroll != _scrollTarget) { _scrollF = _scrollTarget; _scroll = _scrollTarget; }
        return more;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollBy(e.Delta > 0 ? -Dpi(96) : Dpi(96));
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down: ScrollBy(Dpi(48)); e.Handled = true; break;
            case Keys.Up: ScrollBy(-Dpi(48)); e.Handled = true; break;
            case Keys.PageDown: ScrollBy(Height - Dpi(40)); e.Handled = true; break;
            case Keys.PageUp: ScrollBy(-(Height - Dpi(40))); e.Handled = true; break;
            case Keys.Home: ScrollBy(-int.MaxValue / 2); e.Handled = true; break;
            case Keys.End: ScrollBy(int.MaxValue / 2); e.Handled = true; break;
        }
        base.OnKeyDown(e);
    }

    // ---------------- Fare ----------------

    Rectangle ThumbRect()
    {
        int max = Math.Max(0, _total - Height);
        if (max <= 0) return Rectangle.Empty;
        int th = Math.Max(Dpi(28), (int)((long)Height * Height / Math.Max(1, _total)));
        int ty = (int)((Height - th) * (_scroll / (float)max));
        return new Rectangle(Width - Dpi(8), ty, Dpi(5), th);
    }

    Rectangle LinkRect(int ri)
    {
        var r = _rows[ri];
        int y = r.Top - _scroll + RowTopPad + TitleBand - Dpi(2) + r.ShownDescH;
        var text = _expanded.Contains(r.Item!) ? LessText : MoreText;
        return new Rectangle(TextX, y, Gfx.Measure(text, OndaTheme.FontSmall).Width + Dpi(4), LinkH);
    }

    Rectangle TimeRect(int ri)
    {
        var r = _rows[ri];
        string t = FormatRelative(r.Item!.Time, Now);
        int w = Gfx.Measure(t, OndaTheme.FontSmall).Width + Dpi(2);
        return new Rectangle(Width - RightPad - w, r.Top - _scroll + RowTopPad, w, TitleBand);
    }

    int HitRow(Point p)
    {
        Measure();
        int y = p.Y + _scroll;
        int i = FirstVisibleRow(y);
        if (i >= _rows.Length || _rows[i].Top > y) return -1;
        return i;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_barDrag)
        {
            if ((e.Button & MouseButtons.Left) == 0) _barDrag = false;
            else
            {
                var th = ThumbRect();
                int track = Height - th.Height, max = Math.Max(0, _total - Height);
                if (track > 0 && max > 0)
                {
                    _scrollTarget = (int)Math.Round((e.Y - _barGrab) / track * max);
                    ClampScroll(true);
                    Invalidate();
                }
                return;
            }
        }
        int ri = HitRow(e.Location);
        bool item = ri >= 0 && !_rows[ri].Header;
        bool link = item && _rows[ri].HasLink && LinkRect(ri).Contains(e.Location);
        bool time = item && TimeRect(ri).Contains(e.Location);
        bool bar = !ThumbRect().IsEmpty && ThumbRect().Inflate2(Dpi(4)).Contains(e.Location);
        if (ri != _hoverRow || link != _hoverLink || time != _hoverTime || bar != _barHover)
        {
            bool timeChanged = time != _hoverTime || (time && ri != _hoverRow);
            _hoverRow = item ? ri : -1;
            _hoverLink = link; _hoverTime = time; _barHover = bar;
            Cursor = link ? Cursors.Hand : Cursors.Default;
            Invalidate();
            if (timeChanged)
            {
                if (time) OndaTooltip.Show(this, TimeRect(ri), FormatFull(_rows[ri].Item!.Time));
                else OndaTooltip.Hide();
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hoverRow = -1; _hoverLink = false; _hoverTime = false; _barHover = false;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var th = ThumbRect();
        if (!th.IsEmpty && th.Inflate2(Dpi(4)).Contains(e.Location)) { _barDrag = true; _barGrab = e.Y - th.Y; return; }
        int ri = HitRow(e.Location);
        if (ri < 0 || _rows[ri].Header) return;
        var it = _rows[ri].Item!;
        if (_rows[ri].HasLink && LinkRect(ri).Contains(e.Location)) { ToggleExpanded(it); return; }
        ItemClick?.Invoke(this, new OndaTimelineItemEventArgs(it));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _barDrag = false;
        base.OnMouseUp(e);
    }

    /// <summary>Uzun açıklamayı açar/kapatır.</summary>
    public void ToggleExpanded(OndaTimelineItem item)
    {
        if (!_expanded.Remove(item)) _expanded.Add(item);
        Measure(); // eski ölçümler önbellekte, yalnız yükseklikler yeniden hesaplanır
        _dirty = true;
        Measure();
        ClampScroll(true);
        Invalidate();
    }

    /// <summary>Açıklaması açık mı?</summary>
    public bool IsExpanded(OndaTimelineItem item) => _expanded.Contains(item);

    // ---------------- Çizim ----------------

    static Color KindColor(OndaTimelineKind k, OndaPalette c) => k switch
    {
        OndaTimelineKind.Success => c.Success,
        OndaTimelineKind.Warning => c.Warning,
        OndaTimelineKind.Danger => c.Danger,
        OndaTimelineKind.Neutral => c.TextMuted,
        _ => c.Info,
    };

    static string DefaultIcon(OndaTimelineKind k) => k switch
    {
        OndaTimelineKind.Success => "",
        OndaTimelineKind.Warning => "",
        OndaTimelineKind.Danger => "",
        OndaTimelineKind.Neutral => "",
        _ => "",
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        Measure();
        if (_rows.Length == 0) { PaintEmpty(g); return; }
        var c = C;
        int top = _scroll, bottom = _scroll + Height;
        int first = FirstVisibleRow(top);
        int start = Math.Max(0, first - 3);
        var railCol = ColorX.Blend(c.Border, c.TextMuted, 0.12f);
        for (int i = start; i < _rows.Length; i++)
        {
            var r = _rows[i];
            if (r.Top - _scroll > Height + NodeD) break;
            if (r.Header) { if (r.Top + r.H >= top && r.Top <= bottom) PaintHeader(g, r); continue; }
            // çizgi parçası: bu düğümden sonraki düğüme
            int next = r.ItemOrder + 1 < _sorted.Length ? _itemRow[r.ItemOrder + 1] : -1;
            if (next >= 0)
            {
                float y1 = r.Top - _scroll + RowTopPad + NodeD + Dpi(3), y2 = _rows[next].Top - _scroll + RowTopPad - Dpi(3);
                y1 = Math.Min(y1, r.Top - _scroll + r.H);
                if (y2 > y1 && y2 > 0 && y1 < Height)
                    using (var pen = new Pen(railCol, Dpi(2f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                        g.DrawLine(pen, RailX, y1, RailX, y2);
            }
            if (r.Top + r.H < top) continue;
            PaintItem(g, i, r, i == _hoverRow);
        }
        var th = ThumbRect();
        if (!th.IsEmpty) Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, _barHover || _barDrag ? 150 : 80), th, th.Width / 2f);
    }

    void PaintHeader(Graphics g, Row r)
    {
        var c = C;
        int y = r.Top - _scroll;
        // küçük halka düğüm çizgi üzerinde, solda; yazı yanında
        var dot = new RectangleF(RailX - Dpi(4), y + HeaderH / 2f - Dpi(4) + Dpi(2), Dpi(8), Dpi(8));
        Gfx.DrawRound(g, ColorX.Alpha(c.TextMuted, 150), dot, Dpi(4f), Dpi(1.5f));
        Gfx.Text(g, r.Text, OndaTheme.FontSemiboldSmall, new Rectangle(TextX, y + Dpi(2), TextW, HeaderH - Dpi(2)), c.TextMuted, Gfx.Left);
    }

    void PaintItem(Graphics g, int ri, Row r, bool hover)
    {
        var c = C;
        var it = r.Item!;
        int y = r.Top - _scroll;
        var area = new Rectangle(Dpi(4), y, Width - Dpi(4) - Dpi(10), r.H);
        var state = g.Save();
        if (r.H < r.FullH)
        {
            // yeni satır: yüksekliği büyürken içerik yukarıdan aşağı açılarak ortaya çıkar (altındakiler aşağı kayar)
            g.SetClip(new Rectangle(0, y, Width, Math.Max(0, r.H)));
        }
        if (hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 8), new RectangleF(area.X, y + Dpi(1), area.Width, r.FullH - Dpi(2)), Dpi(8f));

        var col = KindColor(it.Kind, c);
        var node = new RectangleF(RailX - NodeD / 2f, y + RowTopPad, NodeD, NodeD);
        Gfx.FillRound(g, ColorX.Alpha(col, 38), node, NodeD / 2f);
        string icon = it.Icon.Length > 0 ? it.Icon : DefaultIcon(it.Kind);
        if (icon.Length > 0)
            Gfx.Text(g, icon, OndaTheme.IconFont, Rectangle.Round(node), ColorX.Readable(col), Gfx.Center);
        else
            Gfx.FillRound(g, ColorX.Readable(col), new RectangleF(node.X + NodeD / 2f - Dpi(3.5f), node.Y + NodeD / 2f - Dpi(3.5f), Dpi(7), Dpi(7)), Dpi(3.5f));

        // başlık + göreli zaman
        string time = FormatRelative(it.Time, Now);
        int tw = Gfx.Measure(time, OndaTheme.FontSmall).Width + Dpi(2);
        int right = Width - RightPad;
        Gfx.Text(g, time, OndaTheme.FontSmall, new Rectangle(right - tw, y + RowTopPad, tw, TitleBand), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        Gfx.Text(g, it.Title, OndaTheme.FontSemibold, new Rectangle(TextX, y + RowTopPad, Math.Max(Dpi(20), right - tw - Dpi(12) - TextX), TitleBand), c.Text, Gfx.Left);

        int cy = y + RowTopPad + TitleBand - Dpi(2);
        if (it.Description.Length > 0)
        {
            Gfx.Text(g, it.Description, OndaTheme.Font, new Rectangle(TextX, cy, TextW, r.ShownDescH), c.TextMuted, DescFlags);
            cy += r.ShownDescH;
        }
        if (r.HasLink)
        {
            string lt = _expanded.Contains(it) ? LessText : MoreText;
            var lc = ColorX.Readable(c.Primary);
            var lr = new Rectangle(TextX, cy, Gfx.Measure(lt, OndaTheme.FontSmall).Width + Dpi(4), LinkH);
            Gfx.Text(g, lt, OndaTheme.FontSmall, lr, _hoverLink && hover ? ColorX.Shade(lc, 0.15f) : lc, Gfx.Left & ~TextFormatFlags.EndEllipsis);
            if (_hoverLink && hover)
                using (var pen = new Pen(ColorX.Alpha(lc, 160), 1f)) g.DrawLine(pen, lr.X, lr.Bottom - Dpi(3), lr.X + lr.Width - Dpi(4), lr.Bottom - Dpi(3));
            cy += LinkH;
        }
        if (_showUser && it.User.Length > 0)
        {
            var uc = UserColor(it.User);
            var av = new RectangleF(TextX, cy + Dpi(4), Dpi(18), Dpi(18));
            Gfx.FillRound(g, ColorX.Alpha(uc, 44), av, Dpi(9f));
            Gfx.Text(g, Initials(it.User), OndaTheme.FontSemiboldSmall, Rectangle.Round(new RectangleF(av.X - Dpi(2), av.Y, av.Width + Dpi(4), av.Height)), ColorX.Readable(uc), Gfx.Center);
            Gfx.Text(g, it.User, OndaTheme.FontSmall, new Rectangle(TextX + Dpi(26), cy + Dpi(4), Math.Max(Dpi(20), TextW - Dpi(26)), Dpi(18)), c.TextMuted, Gfx.Left);
        }
        g.Restore(state);
    }

    static Color UserColor(string name)
    {
        int h = 17;
        foreach (char ch in name) h = h * 31 + ch;
        return Palette[(h & 0x7fffffff) % Palette.Length];
    }

    static string Initials(string name)
    {
        var parts = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        string s = parts[0].Substring(0, 1);
        if (parts.Length > 1) s += parts[parts.Length - 1].Substring(0, 1);
        return s.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
    }

    void PaintEmpty(Graphics g)
    {
        var c = C;
        float cx = Width / 2f, cy = Height / 2f - Dpi(14);
        var disc = new RectangleF(cx - Dpi(24), cy - Dpi(48), Dpi(48), Dpi(48));
        Gfx.FillRound(g, ColorX.Alpha(c.Primary, 24), disc, Dpi(24f));
        Gfx.Text(g, "", OndaTheme.IconFontLarge, Rectangle.Round(disc), ColorX.Readable(c.Primary), Gfx.Center);
        Gfx.Text(g, EmptyTitle, OndaTheme.FontSemibold, new Rectangle(0, (int)cy + Dpi(8), Width, Dpi(22)), c.Text, Gfx.Center);
        Gfx.Text(g, EmptyText, OndaTheme.FontSmall, new Rectangle(Dpi(16), (int)cy + Dpi(30), Width - Dpi(32), Dpi(20)), c.TextMuted, Gfx.Center);
    }

    protected override void OnDpiScaleChanged() { _dirty = true; }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    string? IOndaAccessible.A11yValue => null;
    void IOndaAccessible.A11yChildAction(int i) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleListName;
    int IOndaAccessible.A11yChildCount { get { Measure(); return _sorted.Length; } }

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        Measure();
        var it = _sorted[i];
        string name = it.Title + ", " + FormatRelative(it.Time, Now);
        if (it.User.Length > 0) name += ", " + it.User;
        var r = _rows[_itemRow[i]];
        var bounds = new Rectangle(0, r.Top - _scroll, Width, r.H);
        return new(name, AccessibleRole.ListItem, AccessibleStates.ReadOnly, bounds, it.Description.Length > 0 ? it.Description : null, null);
    }
}
