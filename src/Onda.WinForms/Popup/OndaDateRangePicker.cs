using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>Hazır tarih aralıkları (rapor ekranlarındaki "Bu ay", "Son 30 gün" gibi).</summary>
public enum OndaDateRangePreset
{
    /// <summary>Bugün.</summary>
    Today,
    /// <summary>Dün.</summary>
    Yesterday,
    /// <summary>Bu hafta.</summary>
    ThisWeek,
    /// <summary>Geçen hafta.</summary>
    LastWeek,
    /// <summary>Bu ay.</summary>
    ThisMonth,
    /// <summary>Geçen ay.</summary>
    LastMonth,
    /// <summary>Bugün dahil son 7 gün.</summary>
    Last7Days,
    /// <summary>Bugün dahil son 30 gün.</summary>
    Last30Days,
    /// <summary>Bu çeyrek (3 aylık dönem).</summary>
    ThisQuarter,
    /// <summary>Bu yıl.</summary>
    ThisYear,
    /// <summary>Geçen yıl.</summary>
    LastYear,
    /// <summary>Elle seçilen aralık (listede son öğe).</summary>
    Custom,
}

/// <summary>
/// Tarih aralığı kutusu: "01.11.2026 – 30.11.2026". Yazarak ("1.11-30.11", "1.11.2026-30.11.2026")
/// ya da açılır pencereden seçilir: solda hazır aralıklar, sağda yan yana iki ay takvimi.
/// Alt+↓ / F4 açar; takvimde oklar gün değiştirir, Enter başlangıç/bitiş seçer, seçim bittikten sonra Enter uygular.
/// </summary>
[ToolboxItem(true), DefaultEvent("RangeChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaDateRangePicker))]
public class OndaDateRangePicker : OndaDropDownBase
{
    const string Dash = "–";

    RangePopup? _content;
    DateTime? _start, _end;
    OndaDateRangePreset? _preset;
    bool _syncing, _showPresets = true;
    string? _applyText, _presetsLabel, _calendarLabel, _startLabel, _endLabel, _invalidRange;

    /// <summary>Aralık değişince (seçimle, yazıyla ya da kodla).</summary>
    public event EventHandler? RangeChanged;

    private protected override string DefaultPlaceholder => OndaStrings.Current.RangePlaceholder;


    public OndaDateRangePicker()
    {
        Placeholder = OndaStrings.Current.RangePlaceholder;
        MaxLength = 40;
    }

    // ---------------- Değer ----------------

    /// <summary>Başlangıç günü (saat 00:00). Aralık yoksa null.</summary>
    [Category("Onda"), DefaultValue(null)]
    public DateTime? Start { get => _start; set => Commit(value, value == null ? _end : _end ?? value, null); }

    /// <summary>Bitiş günü (dahil, saat 00:00). Aralık yoksa null.</summary>
    [Category("Onda"), DefaultValue(null)]
    public DateTime? End { get => _end; set => Commit(value == null ? _start : _start ?? value, value, null); }

    /// <summary>Seçilebilecek en erken gün; null ise sınır yok.</summary>
    [Category("Onda"), DefaultValue(null)] public DateTime? MinDate { get; set; }
    /// <summary>Seçilebilecek en geç gün; null ise sınır yok.</summary>
    [Category("Onda"), DefaultValue(null)] public DateTime? MaxDate { get; set; }

    /// <summary>Açılır pencerenin solunda hazır aralıklar listesi gösterilsin mi.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowPresets { get => _showPresets; set => _showPresets = value; }

    /// <summary>Seçili hazır aralık; elle seçilmişse Custom, aralık yoksa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaDateRangePreset? Preset
    {
        get
        {
            if (_start is not { } s || _end is not { } e) return null;
            var today = DateTime.Today;
            if (_preset is { } p && p != OndaDateRangePreset.Custom && Compute(p, today) == (s, e)) return p;
            return Detect(s, e, today) ?? OndaDateRangePreset.Custom;
        }
    }

    /// <summary>Başlangıç ve bitişi birlikte ayarlar. Ters verilirse yer değiştirir; biri boşsa tek günlük aralık olur; Min/Max'a kırpılır.</summary>
    public void SetRange(DateTime? start, DateTime? end) => Commit(start, end, null);

    /// <summary>Hazır aralığı bugüne göre uygular (Custom: bir şey yapmaz).</summary>
    public void SetPreset(OndaDateRangePreset preset)
    {
        if (preset == OndaDateRangePreset.Custom) return;
        var (s, e) = Compute(preset, DateTime.Today);
        Commit(s, e, preset);
    }

    public override void Clear() { Commit(null, null, null); base.Clear(); }

    void Commit(DateTime? start, DateTime? end, OndaDateRangePreset? preset)
    {
        DateTime? s = start?.Date, e = end?.Date;
        if (s == null && e == null) { }
        else
        {
            s ??= e; e ??= s;
            if (s > e) (s, e) = (e, s);
            s = ClampDate(s!.Value);
            e = ClampDate(e!.Value);
        }
        bool changed = s != _start || e != _end;
        _start = s; _end = e; _preset = preset;
        _syncing = true;
        Text = s == null ? "" : Format(s.Value, e!.Value);
        _syncing = false;
        SetError(null);
        if (changed) RangeChanged?.Invoke(this, EventArgs.Empty);
    }

    DateTime ClampDate(DateTime d)
    {
        if (MinDate != null && d < MinDate.Value.Date) d = MinDate.Value.Date;
        if (MaxDate != null && d > MaxDate.Value.Date) d = MaxDate.Value.Date;
        return d;
    }

    bool InBounds(DateTime s, DateTime e)
        => (MinDate == null || s >= MinDate.Value.Date) && (MaxDate == null || e <= MaxDate.Value.Date);

    static string Format(DateTime s, DateTime e)
        => s.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture) + " " + Dash + " " + e.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);

    // ---------------- Hazır aralıklar ----------------

    /// <summary>Hazır aralığın bugüne (today) göre başlangıç ve bitişi. Hafta Pazartesi başlar; ay, çeyrek ve yıl bütün olarak alınır.</summary>
    public static (DateTime Start, DateTime End) Compute(OndaDateRangePreset preset, DateTime today)
    {
        today = today.Date;
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var quarterStart = new DateTime(today.Year, (today.Month - 1) / 3 * 3 + 1, 1);
        var yearStart = new DateTime(today.Year, 1, 1);
        switch (preset)
        {
            case OndaDateRangePreset.Today: return (today, today);
            case OndaDateRangePreset.Yesterday: return (today.AddDays(-1), today.AddDays(-1));
            case OndaDateRangePreset.ThisWeek: return (weekStart, weekStart.AddDays(6));
            case OndaDateRangePreset.LastWeek: return (weekStart.AddDays(-7), weekStart.AddDays(-1));
            case OndaDateRangePreset.ThisMonth: return (monthStart, monthStart.AddMonths(1).AddDays(-1));
            case OndaDateRangePreset.LastMonth: return (monthStart.AddMonths(-1), monthStart.AddDays(-1));
            case OndaDateRangePreset.Last7Days: return (today.AddDays(-6), today);
            case OndaDateRangePreset.Last30Days: return (today.AddDays(-29), today);
            case OndaDateRangePreset.ThisQuarter: return (quarterStart, quarterStart.AddMonths(3).AddDays(-1));
            case OndaDateRangePreset.ThisYear: return (yearStart, yearStart.AddYears(1).AddDays(-1));
            case OndaDateRangePreset.LastYear: return (yearStart.AddYears(-1), yearStart.AddDays(-1));
            default: throw new ArgumentOutOfRangeException(nameof(preset), "Custom için aralık hesaplanamaz.");
        }
    }

    /// <summary>Aralık bir hazır aralıkla aynıysa onu döner (Custom hariç), değilse null.</summary>
    public static OndaDateRangePreset? Detect(DateTime start, DateTime end, DateTime today)
    {
        for (var p = OndaDateRangePreset.Today; p < OndaDateRangePreset.Custom; p++)
            if (Compute(p, today) == (start.Date, end.Date)) return p;
        return null;
    }

    /// <summary>Hazır aralığın listede görünen adı.</summary>
    public static string PresetText(OndaDateRangePreset preset) => preset switch
    {
        OndaDateRangePreset.Today => OndaStrings.Current.Today,
        OndaDateRangePreset.Yesterday => OndaStrings.Current.RangeYesterday,
        OndaDateRangePreset.ThisWeek => OndaStrings.Current.RangeThisWeek,
        OndaDateRangePreset.LastWeek => OndaStrings.Current.RangeLastWeek,
        OndaDateRangePreset.ThisMonth => OndaStrings.Current.RangeThisMonth,
        OndaDateRangePreset.LastMonth => OndaStrings.Current.RangeLastMonth,
        OndaDateRangePreset.Last7Days => OndaStrings.Current.RangeLast7Days,
        OndaDateRangePreset.Last30Days => OndaStrings.Current.RangeLast30Days,
        OndaDateRangePreset.ThisQuarter => OndaStrings.Current.RangeThisQuarter,
        OndaDateRangePreset.ThisYear => OndaStrings.Current.RangeThisYear,
        OndaDateRangePreset.LastYear => OndaStrings.Current.RangeLastYear,
        _ => OndaStrings.Current.RangeCustom,
    };

    // ---------------- Metinler (sonra OndaStrings'e taşınacak) ----------------

    /// <summary>Açılır penceredeki onay düğmesinin yazısı.</summary>
    [Category("Onda"), Description("Açılır penceredeki onay düğmesi."), DefaultValue("Uygula")]
    public string ApplyText { get => _applyText ?? OndaStrings.Current.Apply; set => _applyText = value; }
    /// <summary>Hazır aralık listesinin erişilebilirlik adı.</summary>
    [Category("Onda"), Description("Hazır aralık listesinin erişilebilirlik adı."), DefaultValue("Hazır aralıklar")]
    public string PresetsLabel { get => _presetsLabel ?? OndaStrings.Current.RangePresets; set => _presetsLabel = value; }
    /// <summary>Takvimin erişilebilirlik adı.</summary>
    [Category("Onda"), Description("Takvimin erişilebilirlik adı."), DefaultValue("Tarih aralığı takvimi")]
    public string CalendarLabel { get => _calendarLabel ?? OndaStrings.Current.RangeCalendar; set => _calendarLabel = value; }
    /// <summary>Başlangıç gününün erişilebilirlik eki.</summary>
    [Category("Onda"), Description("Başlangıç gününün erişilebilirlik eki."), DefaultValue("başlangıç")]
    public string StartLabel { get => _startLabel ?? OndaStrings.Current.RangeStart; set => _startLabel = value; }
    /// <summary>Bitiş gününün erişilebilirlik eki.</summary>
    [Category("Onda"), Description("Bitiş gününün erişilebilirlik eki."), DefaultValue("bitiş")]
    public string EndLabel { get => _endLabel ?? OndaStrings.Current.RangeEnd; set => _endLabel = value; }
    /// <summary>Geçersiz aralık yazılınca gösterilen hata metni.</summary>
    [Category("Onda"), Description("Geçersiz aralık yazılınca hata mesajı."), DefaultValue("Geçerli bir tarih aralığı girin (gg.aa.yyyy – gg.aa.yyyy).")]
    public string InvalidRangeText { get => _invalidRange ?? OndaStrings.Current.InvalidRange; set => _invalidRange = value; }

    // ---------------- Açılır pencere ----------------

    protected override string DropGlyph => "";
    protected override bool OpenOnDownKey => false;
    protected override Size PopupSize => new(Dpi(_showPresets ? 680 : 520), Dpi(368));

    protected override Control CreatePopupContent()
    {
        if (_content == null)
        {
            _content = new RangePopup(this);
            _content.Applied += (s, e, p) =>
            {
                Commit(s, e, p);
                ClosePopup();
                Input.Focus();
                Input.SelectAll();
            };
            _content.Cancelled += (_, _) => { ClosePopup(); Input.Focus(); };
        }
        return _content;
    }

    protected override void OnPopupOpening()
    {
        DateTime? s = _start, e = _end;
        if (s == null && ParseRange(Text) is { } r && InBounds(r.Start, r.End)) { s = r.Start; e = r.End; }
        _content!.Load(s, e, MinDate, MaxDate);
    }

    protected override bool OnPopupKey(KeyEventArgs e) => _content!.HandleKey(e);

    // ---------------- Yazı girişi ----------------

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char c = e.KeyChar;
        if (char.IsControl(c) || char.IsDigit(c) || c is '.' or '/' or '-' or ' ' or '–' or '—') return;
        e.Handled = true;
    }

    protected override void OnInputLeave()
    {
        if (!_syncing)
        {
            var t = Text.Trim();
            if (t.Length == 0) { if (_start != null) Commit(null, null, null); }
            else if (ParseRange(t) is { } r && InBounds(r.Start, r.End)) Commit(r.Start, r.End, null);
        }
        base.OnInputLeave();
    }

    protected override string? GetError(string text)
    {
        if (ParseRange(text) is not { } r) return InvalidRangeText;
        if (MinDate != null && r.Start < MinDate.Value.Date) return OndaStrings.Format(OndaStrings.Current.DateMinFormat, MinDate);
        if (MaxDate != null && r.End > MaxDate.Value.Date) return OndaStrings.Format(OndaStrings.Current.DateMaxFormat, MaxDate);
        return null;
    }

    /// <summary>
    /// Aralık yazısını çözer. Ayırıcı "–", " - " ya da "-" olabilir; her iki taraf <see cref="OndaDatePicker.Parse"/> kurallarıyla okunur
    /// ("1.11-30.11" bu yıl). Tek tarih tek günlük aralık olur. Başlangıç bitişten büyükse yer değiştirir. Çözülemezse null.
    /// </summary>
    public static (DateTime Start, DateTime End)? ParseRange(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var s = text!.Trim();
        foreach (char dash in new[] { '–', '—' })
        {
            int i = s.IndexOf(dash);
            if (i >= 0) return Pair(s.Substring(0, i), s.Substring(i + 1));
        }
        int k = s.IndexOf(" - ", StringComparison.Ordinal);
        if (k >= 0) return Pair(s.Substring(0, k), s.Substring(k + 3));
        // "01-11-2026" gibi yalnız '-' ile yazılmış tek tarih
        if (s.IndexOf('.') < 0 && s.IndexOf('/') < 0 && s.Split('-').Length == 3 && OndaDatePicker.Parse(s) is { } one) return (one, one);
        for (int i = 1; i < s.Length - 1; i++)
            if (s[i] == '-' && Pair(s.Substring(0, i), s.Substring(i + 1)) is { } r) return r;
        return OndaDatePicker.Parse(s) is { } d ? (d, d) : null;
    }

    static (DateTime Start, DateTime End)? Pair(string a, string b)
    {
        if (OndaDatePicker.Parse(a) is not { } x || OndaDatePicker.Parse(b) is not { } y) return null;
        return x <= y ? (x, y) : (y, x);
    }
}

/// <summary>Açılır pencerenin gövdesi: hazır aralıklar + iki aylık takvim + Vazgeç/Uygula.</summary>
internal sealed class RangePopup : OndaControl
{
    readonly OndaDateRangePicker _owner;
    readonly RangePresetList _list = new() { TabStop = false };
    readonly RangeCalendar _cal = new() { TabStop = false };
    readonly OndaButton _cancel = new() { Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small, TabStop = false };
    readonly OndaButton _apply = new() { Kind = OndaButtonKind.Primary, ButtonSize = OndaButtonSize.Small, TabStop = false };
    bool _navigated;

    public event Action<DateTime?, DateTime?, OndaDateRangePreset?>? Applied;
    public event EventHandler? Cancelled;

    public RangePopup(OndaDateRangePicker owner)
    {
        _owner = owner;
        TabStop = false;
        Controls.Add(_list);
        Controls.Add(_cal);
        Controls.Add(_cancel);
        Controls.Add(_apply);
        _list.ItemClicked += (_, i) => SelectPreset(i);
        _list.ItemDoubleClicked += (_, i) => { SelectPreset(i); if (i != (int)OndaDateRangePreset.Custom) Apply(); };
        _cal.SelectionChanged += (_, _) => { SyncList(); Invalidate(); };
        _cancel.Click += (_, _) => Cancelled?.Invoke(this, EventArgs.Empty);
        _apply.Click += (_, _) => Apply();
    }

    /// <summary>Açılırken geçerli aralık ve sınırlarla yeniler.</summary>
    public void Load(DateTime? start, DateTime? end, DateTime? min, DateTime? max)
    {
        var names = new string[(int)OndaDateRangePreset.Custom + 1];
        for (int i = 0; i < names.Length; i++) names[i] = OndaDateRangePicker.PresetText((OndaDateRangePreset)i);
        _list.Items = names;
        _list.AccessibleName = _owner.PresetsLabel;
        _cal.AccessibleName = _owner.CalendarLabel;
        _cal.StartLabel = _owner.StartLabel;
        _cal.EndLabel = _owner.EndLabel;
        _cancel.Text = OndaStrings.Current.Cancel;
        _apply.Text = _owner.ApplyText;
        _cal.MinDate = min;
        _cal.MaxDate = max;
        _cal.SetRange(start, end, false);
        _navigated = false;
        DoLayout();
        SyncList();
        Invalidate();
    }

    void SyncList()
    {
        if (_cal.Start is not { } s) { _list.Selected = -1; return; }
        var p = _cal.InProgress ? null : OndaDateRangePicker.Detect(s, _cal.End ?? s, DateTime.Today);
        _list.Selected = (int)(p ?? OndaDateRangePreset.Custom);
    }

    void SelectPreset(int i)
    {
        var p = (OndaDateRangePreset)i;
        if (p == OndaDateRangePreset.Custom) { _cal.CancelPick(); _list.Selected = i; return; }
        var (s, e) = OndaDateRangePicker.Compute(p, DateTime.Today);
        if (_cal.MinDate is { } mn && s < mn) s = mn;
        if (_cal.MaxDate is { } mx && e > mx) e = mx;
        if (s > e) return; // sınırların tamamen dışında
        _cal.SetRange(s, e, false);
        _list.Selected = i;
        _navigated = false;
        Invalidate();
    }

    void Apply()
    {
        if (_cal.Start is not { } s) { Cancelled?.Invoke(this, EventArgs.Empty); return; }
        var e = _cal.End ?? s;
        Applied?.Invoke(s, e, OndaDateRangePicker.Detect(s, e, DateTime.Today));
    }

    void MovePreset(int delta)
    {
        int last = (int)OndaDateRangePreset.Custom - 1;
        int next = _list.Selected < 0 || _list.Selected > last ? (delta > 0 ? 0 : last) : MathX.Clamp(_list.Selected + delta, 0, last);
        SelectPreset(next);
    }

    /// <summary>Açık pencerede gelen tuş (metin kutusundan yönlendirilir).</summary>
    public bool HandleKey(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.F4:
                _owner.ClosePopup();
                return true;
            case Keys.Down when e.Alt:
                _owner.ClosePopup();
                return true;
            case Keys.Enter:
                if (_navigated || _cal.InProgress) { _cal.PickFocus(); _navigated = false; }
                else Apply();
                return true;
            case Keys.Up when e.Control:
                if (_owner.ShowPresets) MovePreset(-1);
                return true;
            case Keys.Down when e.Control:
                if (_owner.ShowPresets) MovePreset(1);
                return true;
            default:
                if (_cal.HandleKey(e.KeyCode)) { _navigated = true; return true; }
                return false;
        }
    }

    int FooterH => Dpi(52);

    void DoLayout()
    {
        if (Width <= 0 || Height <= 0) return;
        int listW = _owner.ShowPresets ? Dpi(160) : 0;
        _list.Visible = listW > 0;
        _list.SetBounds(0, 0, listW, Height);
        _cal.SetBounds(listW, 0, Width - listW, Height - FooterH);
        int bw = Dpi(96), bh = Dpi(32), y = Height - FooterH + (FooterH - bh) / 2, pad = Dpi(14);
        _apply.SetBounds(Width - pad - bw, y, bw, bh);
        _cancel.SetBounds(Width - pad - bw * 2 - Dpi(8), y, bw, bh);
    }

    protected override void OnResize(EventArgs e) { DoLayout(); base.OnResize(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var bg = new SolidBrush(c.Surface)) g.FillRectangle(bg, ClientRectangle);
        int listW = _list.Visible ? _list.Width : 0;
        int top = Height - FooterH;
        using (var p = new Pen(c.Border)) g.DrawLine(p, listW + Dpi(12), top, Width - Dpi(12), top);
        if (_cal.Start is { } s)
        {
            var en = _cal.End ?? s;
            string txt = s == en ? s.ToString("dd MMMM yyyy, dddd", CultureInfo.CurrentCulture)
                : s.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture) + " – " + en.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);
            int tx = listW + Dpi(16);
            Gfx.Text(g, txt, OndaTheme.FontSemiboldSmall, new Rectangle(tx, top, _cancel.Left - tx - Dpi(8), FooterH), c.TextMuted);
        }
    }
}

/// <summary>Hazır aralık listesi (RangePopup'ın solu).</summary>
internal sealed class RangePresetList : OndaControl, IOndaAccessible
{
    string[] _items = Array.Empty<string>();
    int _selected = -1, _hover = -1;

    public event EventHandler<int>? ItemClicked;
    public event EventHandler<int>? ItemDoubleClicked;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string[] Items { get => _items; set { _items = value; Invalidate(); } }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public int Selected { get => _selected; set { if (_selected != value) { _selected = value; Invalidate(); } } }

    int ItemH => Dpi(28);
    int Top0 => Dpi(10);
    Rectangle ItemRect(int i) => new(Dpi(8), Top0 + i * ItemH, Width - Dpi(16) - 1, ItemH - Dpi(2));

    int HitTest(Point p)
    {
        for (int i = 0; i < _items.Length; i++) if (ItemRect(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = HitTest(e.Location);
        if (h >= 0) ItemClicked?.Invoke(this, h);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        int h = HitTest(e.Location);
        if (h >= 0) ItemDoubleClicked?.Invoke(this, h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var bg = new SolidBrush(c.SurfaceAlt)) g.FillRectangle(bg, ClientRectangle);
        using (var p = new Pen(c.Border)) g.DrawLine(p, Width - 1, 0, Width - 1, Height);
        for (int i = 0; i < _items.Length; i++)
        {
            var r = ItemRect(i);
            bool sel = i == _selected;
            if (sel) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 28), r, Dpi(8f));
            else if (i == _hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 14), r, Dpi(8f));
            if (sel)
                using (var bar = new SolidBrush(c.Primary)) g.FillRectangle(bar, r.X + Dpi(1), r.Y + Dpi(7), Dpi(3), r.Height - Dpi(14));
            var tr = new Rectangle(r.X + Dpi(14), r.Y, r.Width - Dpi(18), r.Height);
            Gfx.Text(g, _items[i], sel ? OndaTheme.FontSemibold : OndaTheme.Font, tr, sel ? c.Primary : c.Text);
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleName ?? "";
    string? IOndaAccessible.A11yValue => _selected >= 0 && _selected < _items.Length ? _items[_selected] : null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => _items.Length;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => new(_items[i], AccessibleRole.ListItem,
        AccessibleStates.Selectable | (i == _selected ? AccessibleStates.Selected : AccessibleStates.None),
        ItemRect(i), null, OndaStrings.Current.ActionSelect);
    void IOndaAccessible.A11yChildAction(int i) => ItemClicked?.Invoke(this, i);
}

/// <summary>Yan yana iki aylık, aralık seçen takvim.</summary>
internal sealed class RangeCalendar : OndaControl, IOndaAccessible
{
    DateTime _month = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    DateTime _focus = DateTime.Today;
    DateTime? _start, _end, _anchor, _hover;
    bool _showFocus;
    int _hoverBtn = -1;

    public event EventHandler? SelectionChanged;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public DateTime? MinDate { get; set; }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public DateTime? MaxDate { get; set; }
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string StartLabel { get; set; } = OndaStrings.Current.RangeStart;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string EndLabel { get; set; } = OndaStrings.Current.RangeEnd;

    public DateTime? Start => _start;
    public DateTime? End => _end;
    /// <summary>İlk tık yapıldı, bitiş bekleniyor.</summary>
    public bool InProgress => _anchor != null;

    public RangeCalendar() { Size = new Size(Dpi(520), Dpi(316)); }

    public void SetRange(DateTime? s, DateTime? e, bool notify = true)
    {
        _start = s?.Date;
        _end = _start == null ? null : (e ?? s)!.Value.Date;
        if (_start > _end) (_start, _end) = (_end, _start);
        _anchor = null; _hover = null; _showFocus = false;
        _focus = Clamp(_start ?? DateTime.Today);
        _month = new DateTime(_focus.Year, _focus.Month, 1);
        Invalidate();
        if (notify) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Yarım kalan seçimi bırakır (Özel'e tıklanınca).</summary>
    public void CancelPick() { _anchor = null; Invalidate(); }

    bool Allowed(DateTime d) => (MinDate == null || d >= MinDate.Value.Date) && (MaxDate == null || d <= MaxDate.Value.Date);

    DateTime Clamp(DateTime d)
    {
        if (MinDate != null && d < MinDate.Value.Date) d = MinDate.Value.Date;
        if (MaxDate != null && d > MaxDate.Value.Date) d = MaxDate.Value.Date;
        return d;
    }

    /// <summary>İlk çağrı başlangıcı, ikincisi bitişi seçer.</summary>
    public void PickDate(DateTime d)
    {
        d = d.Date;
        if (!Allowed(d)) return;
        _focus = d;
        if (_anchor == null) { _anchor = d; _start = d; _end = null; }
        else
        {
            var a = _anchor.Value;
            _start = a <= d ? a : d;
            _end = a <= d ? d : a;
            _anchor = null;
        }
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void PickFocus() => PickDate(_focus);

    // ---------------- Yerleşim ----------------

    int Pad => Dpi(12);
    int Gap => Dpi(20);
    int HeaderH => Dpi(46);
    int WeekH => Dpi(26);
    int PaneW => (Width - Pad * 2 - Gap) / 2;
    int CellW => Math.Max(1, PaneW / 7);
    int CellH => Math.Max(Dpi(20), (Height - HeaderH - WeekH - Dpi(8)) / 6);
    int PaneX(int pane) => Pad + pane * (PaneW + Gap) + (PaneW - CellW * 7) / 2;
    DateTime MonthOf(int pane) => _month.AddMonths(pane);
    DateTime GridStart(int pane) { var m = MonthOf(pane); return m.AddDays(-(((int)m.DayOfWeek + 6) % 7)); }
    Rectangle CellRect(int pane, int i) => new(PaneX(pane) + (i % 7) * CellW, HeaderH + WeekH + (i / 7) * CellH, CellW, CellH);
    Rectangle PrevRect => new(Pad - Dpi(2), Dpi(8), Dpi(32), Dpi(30));
    Rectangle NextRect => new(Width - Pad - Dpi(30), Dpi(8), Dpi(32), Dpi(30));

    DateTime? HitDate(Point p)
    {
        for (int pane = 0; pane < 2; pane++)
        {
            var gs = GridStart(pane);
            int month = MonthOf(pane).Month;
            for (int i = 0; i < 42; i++)
            {
                var d = gs.AddDays(i);
                if (d.Month == month && CellRect(pane, i).Contains(p)) return d;
            }
        }
        return null;
    }

    (DateTime Lo, DateTime Hi)? Shown()
    {
        if (_anchor is { } a && _hover is { } h) return a <= h ? (a, h) : (h, a);
        if (_start is { } s) return (s, _end ?? s);
        return null;
    }

    void ShowMonth(DateTime m)
    {
        _month = new DateTime(m.Year, m.Month, 1);
        Invalidate();
    }

    void EnsureVisible(DateTime d)
    {
        var first = new DateTime(d.Year, d.Month, 1);
        if (first < _month) ShowMonth(first);
        else if (first > _month.AddMonths(1)) ShowMonth(first.AddMonths(-1));
    }

    // ---------------- Klavye ----------------

    /// <summary>Ok/PageUp/Home vb. odak gününü taşır. İşlendiyse true (Enter burada değil, <see cref="PickFocus"/>).</summary>
    public bool HandleKey(Keys k)
    {
        DateTime f = _focus;
        switch (k)
        {
            case Keys.Left: f = f.AddDays(-1); break;
            case Keys.Right: f = f.AddDays(1); break;
            case Keys.Up: f = f.AddDays(-7); break;
            case Keys.Down: f = f.AddDays(7); break;
            case Keys.PageUp: f = f.AddMonths(-1); break;
            case Keys.PageDown: f = f.AddMonths(1); break;
            case Keys.Home: f = new DateTime(f.Year, f.Month, 1); break;
            case Keys.End: f = new DateTime(f.Year, f.Month, DateTime.DaysInMonth(f.Year, f.Month)); break;
            default: return false;
        }
        _showFocus = true;
        f = Clamp(f);
        _focus = f;
        EnsureVisible(f);
        if (_anchor != null) { _hover = f; SelectionChanged?.Invoke(this, EventArgs.Empty); }
        Invalidate();
        return true;
    }

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hb = PrevRect.Contains(e.Location) ? 0 : NextRect.Contains(e.Location) ? 1 : -1;
        var hd = hb < 0 ? HitDate(e.Location) : null;
        if (hd != null && !Allowed(hd.Value)) hd = null;
        if (hb != _hoverBtn || hd != _hover) { _hoverBtn = hb; _hover = hd; Invalidate(); }
        Cursor = hb >= 0 || hd != null ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverBtn = -1; _hover = null; Invalidate(); base.OnMouseLeave(e); }

    void HandleClick(Point p)
    {
        if (PrevRect.Contains(p)) ShowMonth(_month.AddMonths(-1));
        else if (NextRect.Contains(p)) ShowMonth(_month.AddMonths(1));
        else if (HitDate(p) is { } d) { _showFocus = false; PickDate(d); }
    }

    protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); HandleClick(e.Location); }
    protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); HandleClick(e.Location); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ShowMonth(_month.AddMonths(e.Delta > 0 ? -1 : 1));
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var bg = new SolidBrush(c.Surface)) g.FillRectangle(bg, ClientRectangle);

        var days = OndaStrings.Current.DayNamesShort;
        var shown = Shown();
        var band = ColorX.Blend(c.Surface, c.Primary, 0.16f);
        var dim = ColorX.Blend(c.TextMuted, c.Surface, 0.45f);
        int dia = Math.Max(Dpi(16), Math.Min(CellH, CellW) - Dpi(4));
        var today = DateTime.Today;

        // başlık: ay adları ve ‹ ›
        for (int pane = 0; pane < 2; pane++)
        {
            string title = MonthOf(pane).ToString("MMMM yyyy", CultureInfo.CurrentCulture);
            title = char.ToUpper(title[0], CultureInfo.CurrentCulture) + title.Substring(1);
            Gfx.Text(g, title, OndaTheme.FontTitle, new Rectangle(PaneX(pane), 0, CellW * 7, HeaderH), c.Text, Gfx.Center);
            for (int i = 0; i < 7; i++)
                Gfx.Text(g, days[i], OndaTheme.FontSemiboldSmall, new Rectangle(PaneX(pane) + i * CellW, HeaderH, CellW, WeekH), i >= 5 ? ColorX.Alpha(c.Danger, 200) : c.TextMuted, Gfx.Center);
        }
        foreach (var (r, glyph, i) in new[] { (PrevRect, "", 0), (NextRect, "", 1) })
        {
            if (_hoverBtn == i) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), r, Dpi(8f));
            Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, c.Text, Gfx.Center);
        }

        // günler: önce aralık bandı, sonra daireler ve yazılar
        for (int pane = 0; pane < 2; pane++)
        {
            var gs = GridStart(pane);
            int month = MonthOf(pane).Month;
            for (int i = 0; i < 42; i++)
            {
                var d = gs.AddDays(i);
                if (d.Month != month) continue;
                var cr = CellRect(pane, i);
                var circle = new RectangleF(cr.X + (cr.Width - dia) / 2f, cr.Y + (cr.Height - dia) / 2f, dia, dia);
                bool ok = Allowed(d);
                bool isLo = shown is { } sh0 && d == sh0.Lo, isHi = shown is { } sh1 && d == sh1.Hi;
                bool inRange = shown is { } sh2 && d >= sh2.Lo && d <= sh2.Hi;

                if (inRange && shown is { } sh && sh.Lo != sh.Hi)
                {
                    int col = i % 7;
                    bool leftCap = isLo || col == 0 || d.Day == 1;
                    bool rightCap = isHi || col == 6 || d.Day == DateTime.DaysInMonth(d.Year, d.Month);
                    int cx = cr.X + cr.Width / 2;
                    int bx = leftCap ? cx : cr.X, bx2 = rightCap ? cx : cr.Right;
                    using (var bb = new SolidBrush(band))
                    {
                        g.FillRectangle(bb, bx, (int)circle.Y, bx2 - bx, (int)Math.Ceiling(circle.Height));
                        if (leftCap || rightCap) g.FillEllipse(bb, circle);
                    }
                }

                bool solid = isLo || isHi;
                if (solid) Gfx.FillRound(g, c.Primary, circle, dia / 2f);
                else if (ok && _hover == d) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), circle, dia / 2f);
                if (_showFocus && d == _focus)
                    Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 200), RectangleF.Inflate(circle, Dpi(1.5f), Dpi(1.5f)), dia / 2f + Dpi(1.5f), Dpi(1.5f));

                bool isToday = d == today;
                var col2 = solid ? Color.White : !ok ? dim : isToday ? c.Primary : c.Text;
                Gfx.Text(g, d.Day.ToString(CultureInfo.CurrentCulture), solid || isToday ? OndaTheme.FontSemibold : OndaTheme.Font, Rectangle.Round(circle), col2, Gfx.Center);
                if (isToday && !solid)
                    using (var dot = new SolidBrush(c.Primary)) g.FillEllipse(dot, circle.X + circle.Width / 2f - Dpi(2), circle.Bottom - Dpi(7), Dpi(4), Dpi(4));
            }
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    int LeftDays => DateTime.DaysInMonth(_month.Year, _month.Month);

    (DateTime Date, Rectangle Rect) ChildInfo(int k)
    {
        int n0 = LeftDays;
        int pane = k < n0 ? 0 : 1;
        var m = MonthOf(pane);
        int day = pane == 0 ? k + 1 : k - n0 + 1;
        int idx = ((int)m.DayOfWeek + 6) % 7 + day - 1;
        return (new DateTime(m.Year, m.Month, day), CellRect(pane, idx));
    }

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Table;
    string IOndaAccessible.A11yName => AccessibleName ?? "";
    string? IOndaAccessible.A11yValue => _start is { } s ? s.ToString("d MMMM yyyy", CultureInfo.CurrentCulture) + (_end is { } en && en != s ? " – " + en.ToString("d MMMM yyyy", CultureInfo.CurrentCulture) : "") : null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => LeftDays + DateTime.DaysInMonth(MonthOf(1).Year, MonthOf(1).Month);

    OndaA11yChild IOndaAccessible.A11yChild(int k)
    {
        var (d, r) = ChildInfo(k);
        string name = d.ToString("d MMMM yyyy dddd", CultureInfo.CurrentCulture);
        if (_start == d) name += ", " + StartLabel;
        if (_end == d && _end != _start) name += ", " + EndLabel;
        var st = AccessibleStates.Selectable;
        if (_start is { } s && d >= s && d <= (_end ?? s)) st |= AccessibleStates.Selected;
        if (d == _focus) st |= AccessibleStates.Focused;
        if (!Allowed(d)) st |= AccessibleStates.Unavailable;
        return new OndaA11yChild(name, AccessibleRole.Cell, st, r, null, OndaStrings.Current.ActionSelect);
    }

    void IOndaAccessible.A11yChildAction(int k) => PickDate(ChildInfo(k).Date);
}
