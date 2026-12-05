using System.ComponentModel;

namespace Onda;

/// <summary>↑/↓ ile değişen saat kısmı.</summary>
internal enum OndaTimePart { Hour, Minute, Second }

/// <summary>
/// Saat girişi. Hızlı yazım: "9" → 09:00, "930" → 09:30, "9:5" → 09:05, "21.15" → 21:15.
/// ↑/↓ imlecin bulunduğu kısmı (saat/dakika) değiştirir; Alt+↓ / F4 ya da saat ikonu saat listesini açar.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaTimePicker))]
public class OndaTimePicker : OndaDropDownBase
{
    static readonly TimeSpan DayEnd = new(23, 59, 59);

    readonly OndaTimeList _list = new() { TabStop = false };
    TimeSpan? _value;
    TimeSpan _min = TimeSpan.Zero, _max = DayEnd;
    int _minuteStep = 5, _listStep = 30;
    bool _showSeconds, _syncing, _navigated;
    string? _invalidText, _rangeText, _noMatchText;

    /// <summary>Değer değişince oluşur (yazarken değil; odak çıkınca, Enter, liste ya da ↑/↓ ile).</summary>
    public event EventHandler? ValueChanged;

    private protected override string DefaultPlaceholder => OndaStrings.Current.TimePlaceholder;


    public OndaTimePicker()
    {
        Placeholder = OndaStrings.Current.TimePlaceholder;
        MaxLength = 8;
        _list.Picked += (_, t) => { Value = t; ClosePopup(); Input.SelectAll(); if (EnterMovesNext) MoveNext(); };
    }

    // ---------------- Özellikler ----------------

    /// <summary>Seçili saat (gün içi süre). Boşsa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan? Value
    {
        get => _value;
        set
        {
            TimeSpan? v = value is { } t ? Normalize(t) : null;
            bool changed = v != _value;
            _value = v;
            SetText(v is { } x ? Format(x, _showSeconds) : "");
            SetError(null);
            if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Seçilebilecek en erken saat.</summary>
    [Category("Onda"), DefaultValue(typeof(TimeSpan), "00:00:00"), Description("En erken saat.")]
    public TimeSpan MinTime
    {
        get => _min;
        set { _min = ClampT(value, TimeSpan.Zero, DayEnd); if (_max < _min) _max = _min; Reapply(); }
    }

    /// <summary>Seçilebilecek en geç saat.</summary>
    [Category("Onda"), DefaultValue(typeof(TimeSpan), "23:59:59"), Description("En geç saat.")]
    public TimeSpan MaxTime
    {
        get => _max;
        set { _max = ClampT(value, TimeSpan.Zero, DayEnd); if (_min > _max) _min = _max; Reapply(); }
    }

    /// <summary>↑/↓ ile dakika kısmının değişim adımı (dakika, 1–60).</summary>
    [Category("Onda"), DefaultValue(5), Description("↑/↓ ile dakika kısmının adımı (dakika).")]
    public int MinuteStep { get => _minuteStep; set => _minuteStep = MathX.Clamp(value, 1, 60); }

    /// <summary>Açılır saat listesinin aralığı (dakika, 1–720).</summary>
    [Category("Onda"), DefaultValue(30), Description("Açılır saat listesinin aralığı (dakika).")]
    public int ListStep { get => _listStep; set => _listStep = MathX.Clamp(value, 1, 720); }

    /// <summary>Saniye kısmını da gösterir (ss:dd:ss).</summary>
    [Category("Onda"), DefaultValue(false), Description("Saniye kısmı da gösterilir (ss:dd:ss).")]
    public bool ShowSeconds { get => _showSeconds; set { _showSeconds = value; Reapply(); } }

    /// <summary>Geçersiz saat yazılınca hata metni.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string InvalidTimeText { get => _invalidText ?? OndaStrings.Current.InvalidTime; set => _invalidText = value; }

    /// <summary>Aralık dışı saat hatası; {0} en erken, {1} en geç saat.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TimeRangeFormat { get => _rangeText ?? OndaStrings.Current.TimeRangeFormat; set => _rangeText = value; }

    /// <summary>Yazılan metne uyan saat yokken listede görünen yazı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string NoMatchText { get => _noMatchText ?? OndaStrings.Current.NoMatchingTime; set => _noMatchText = value; }

    // ---------------- Saf mantık (test edilebilir) ----------------

    /// <summary>
    /// Esnek saat çözümleyici: "9", "930", "0930", "9:5", "21.15", "14:30:15". Saat 0-23, dakika/saniye 0-59.
    /// </summary>
    public static bool TryParse(string? text, out TimeSpan value)
    {
        value = default;
        if (text == null) return false;
        string s = text.Trim();
        if (s.Length == 0) return false;

        int h, m = 0, sec = 0;
        var parts = s.Split(':', '.');
        if (parts.Length == 1)
        {
            if (!AllDigits(s)) return false;
            switch (s.Length)
            {
                case 1: case 2: h = Num(s); break;
                case 3: h = Num(s.Substring(0, 1)); m = Num(s.Substring(1)); break;
                case 4: h = Num(s.Substring(0, 2)); m = Num(s.Substring(2)); break;
                case 5: h = Num(s.Substring(0, 1)); m = Num(s.Substring(1, 2)); sec = Num(s.Substring(3)); break;
                case 6: h = Num(s.Substring(0, 2)); m = Num(s.Substring(2, 2)); sec = Num(s.Substring(4)); break;
                default: return false;
            }
        }
        else if (parts.Length is 2 or 3)
        {
            if (parts[0].Length is < 1 or > 2 || !AllDigits(parts[0])) return false;
            h = Num(parts[0]);
            // "9:" → 09:00
            if (parts[1].Length == 0 && parts.Length == 2) m = 0;
            else
            {
                if (parts[1].Length is < 1 or > 2 || !AllDigits(parts[1])) return false;
                m = Num(parts[1]);
            }
            if (parts.Length == 3)
            {
                if (parts[2].Length is < 1 or > 2 || !AllDigits(parts[2])) return false;
                sec = Num(parts[2]);
            }
        }
        else return false;

        if (h > 23 || m > 59 || sec > 59) return false;
        value = new TimeSpan(h, m, sec);
        return true;
    }

    static bool AllDigits(string s)
    {
        foreach (char c in s) if (c < '0' || c > '9') return false;
        return s.Length > 0;
    }

    static int Num(string s) => int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>"HH:mm" ya da "HH:mm:ss" (24 saat, kültürden bağımsız).</summary>
    internal static string Format(TimeSpan t, bool seconds)
        => seconds ? $"{t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Hours:00}:{t.Minutes:00}";

    /// <summary>Tam saniyeye indirir, saniye gösterilmiyorsa dakikaya; aralığa sıkıştırır.</summary>
    internal static TimeSpan Normalize(TimeSpan t, TimeSpan min, TimeSpan max, bool seconds)
    {
        t = new TimeSpan(t.Days * 24 + t.Hours, t.Minutes, seconds ? t.Seconds : 0);
        return ClampT(t, min, max);
    }

    TimeSpan Normalize(TimeSpan t) => Normalize(t, _min, _max, _showSeconds);

    static TimeSpan ClampT(TimeSpan v, TimeSpan min, TimeSpan max) => v < min ? min : v > max ? max : v;

    static bool IsFullDay(TimeSpan min, TimeSpan max) => min <= TimeSpan.Zero && max >= DayEnd;

    /// <summary>
    /// Verilen kısmı bir adım değiştirir: saat ±1, dakika ±minuteStep, saniye ±1.
    /// Tam gün aralığında gece yarısını sarar (23:55 ↑ → 00:00); kısıtlı aralıkta sınırda durur.
    /// </summary>
    internal static TimeSpan Step(TimeSpan v, OndaTimePart part, int dir, int minuteStep, TimeSpan min, TimeSpan max)
    {
        int unit = part switch { OndaTimePart.Hour => 3600, OndaTimePart.Minute => Math.Max(1, minuteStep) * 60, _ => 1 };
        long sec = (long)v.TotalSeconds + (dir >= 0 ? unit : -unit);
        if (IsFullDay(min, max)) return TimeSpan.FromSeconds(((sec % 86400) + 86400) % 86400);
        return ClampT(TimeSpan.FromSeconds(sec), min, max);
    }

    /// <summary>Açılır liste saatleri: aralık içinde, step dakikanın katı olan saatler.</summary>
    internal static List<TimeSpan> BuildList(TimeSpan min, TimeSpan max, int stepMinutes)
    {
        var res = new List<TimeSpan>();
        int step = Math.Max(1, stepMinutes) * 60;
        long start = ((long)Math.Ceiling(min.TotalSeconds) + step - 1) / step * step;
        for (long s = start; s <= max.TotalSeconds && s < 86400; s += step) res.Add(TimeSpan.FromSeconds(s));
        return res;
    }

    /// <summary>Yazılan metin bu saatin önekiyle eşleşiyor mu ("9" → 09:00, "9:3" → 09:30).</summary>
    internal static bool Matches(TimeSpan item, string typed, bool seconds)
    {
        string t = typed.Trim().Replace('.', ':');
        if (t.Length == 0) return true;
        string s = Format(item, seconds);
        if (s.StartsWith(t, StringComparison.Ordinal)) return true;
        if (s.Length > 1 && s[0] == '0' && s.Substring(1).StartsWith(t, StringComparison.Ordinal)) return true; // "9:30"
        return t.IndexOf(':') < 0 && s.Replace(":", "").StartsWith(t, StringComparison.Ordinal);
    }

    /// <summary>İmleç konumundaki kısım (ayırıcı sayısına göre).</summary>
    internal static OndaTimePart PartAt(string text, int caret, bool seconds)
    {
        int n = 0;
        for (int i = 0; i < Math.Min(caret, text.Length); i++) if (text[i] is ':' or '.') n++;
        return n == 0 ? OndaTimePart.Hour : n == 1 || !seconds ? OndaTimePart.Minute : OndaTimePart.Second;
    }

    // ---------------- Metin / değer ----------------

    void SetText(string s)
    {
        _syncing = true;
        Text = s;
        _syncing = false;
        Invalidate();
    }

    void Reapply()
    {
        if (_value is { } v) Value = v; // aralığa/biçime yeniden uydur
    }

    bool InRange(TimeSpan t) => t >= _min && t <= _max;

    /// <summary>Yazılı metni değere çevirir; geçersiz/aralık dışıysa metni olduğu gibi bırakır (hata gösterilir).</summary>
    void CommitText()
    {
        string t = Text.Trim();
        if (t.Length == 0) { if (_value != null) Value = null; return; }
        if (TryParse(t, out var p) && InRange(Normalize(p))) Value = p;
    }

    protected override string? GetError(string text)
    {
        if (!TryParse(text, out var p)) return InvalidTimeText;
        var n = Normalize(p, TimeSpan.Zero, DayEnd, _showSeconds);
        if (!InRange(n)) return string.Format(System.Globalization.CultureInfo.CurrentCulture, TimeRangeFormat, Format(_min, false), Format(_max, false));
        return null;
    }

    public override void Clear() { Value = null; base.Clear(); }

    // ---------------- Açılır liste ----------------

    protected override string DropGlyph => "";
    protected override bool OpenOnDownKey => false;
    protected override Control CreatePopupContent() => _list;

    protected override Size PopupSize
    {
        get
        {
            int rows = Math.Max(1, Math.Min(8, _list.Count));
            return new Size(Math.Max(Width, Dpi(150)), rows * _list.RowHeight + Dpi(8) + Dpi(2));
        }
    }

    protected override void OnPopupOpening()
    {
        _navigated = false;
        bool showAll = Text.Trim().Length == 0 || (_value is { } v && Text == Format(v, _showSeconds));
        RebuildList(showAll);
    }

    void RebuildList(bool showAll)
    {
        var all = BuildList(_min, _max, _listStep);
        string t = showAll ? "" : Text.Trim();
        List<TimeSpan> view = all;
        TimeSpan? target = _value;
        bool parsed = t.Length > 0 && TryParse(t, out var p) && (target = p) != null;
        if (t.Length > 0)
        {
            var f = all.Where(i => Matches(i, t, _showSeconds)).ToList();
            if (f.Count > 0) { view = f; if (!(_value is { } cv && f.Contains(cv))) target = null; }
            else if (!parsed) view = f; // eşleşen yok
        }
        int sel = 0;
        if (view.Count > 0)
        {
            if (target is { } tg)
            {
                sel = view.FindIndex(i => i >= tg);
                if (sel < 0) sel = view.Count - 1;
            }
        }
        _list.SetView(view, view.Count == 0 ? -1 : sel, _value, NoMatchText, _showSeconds);
    }

    protected override void OnInputTextChanged()
    {
        if (_syncing || !Input.Focused) return;
        _navigated = false;
        if (IsOpen) { RebuildList(false); RefreshPopupBounds(); }
    }

    protected override bool OnPopupKey(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down: _navigated = true; _list.MoveSelection(1); return true;
            case Keys.Up: _navigated = true; _list.MoveSelection(-1); return true;
            case Keys.PageDown: _navigated = true; _list.MoveSelection(7); return true;
            case Keys.PageUp: _navigated = true; _list.MoveSelection(-7); return true;
            case Keys.Enter:
                string t = Text.Trim();
                TimeSpan? pick = null;
                if (!_navigated && t.Length > 0 && TryParse(t, out var p) && InRange(Normalize(p))) pick = p; // yazılan tam saat
                else if (_navigated || t.Length > 0) pick = _list.Selected;
                if (pick is { } v) Value = v;
                ClosePopup();
                Input.SelectAll();
                if (EnterMovesNext) MoveNext();
                return true;
            default: return false;
        }
    }

    protected override void OnInputMouseWheel(MouseEventArgs e)
    {
        if (IsOpen) _list.ScrollRows(e.Delta > 0 ? -3 : 3);
    }

    // ---------------- Klavye ----------------

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char c = e.KeyChar;
        if (char.IsControl(c) || (c >= '0' && c <= '9') || c is ':' or '.') return;
        e.Handled = true;
    }

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (!IsOpen && !e.Alt && !e.Control && e.KeyCode is Keys.Up or Keys.Down)
        {
            StepPart(e.KeyCode == Keys.Up ? 1 : -1);
            e.SuppressKeyPress = e.Handled = true;
            return;
        }
        if (!IsOpen && e.KeyCode == Keys.Enter) CommitText();
        base.OnInputKeyDown(e);
    }

    void StepPart(int dir)
    {
        if (ReadOnly) return;
        string text = Text;
        var part = PartAt(text, Input.SelectionStart, _showSeconds);
        TimeSpan cur;
        if (TryParse(text, out var p)) cur = p;
        else if (_value is { } v) cur = v;
        else
        {
            // boşken ilk basış: şimdiki saati yaz
            Value = DateTime.Now.TimeOfDay;
            Input.Select(0, 2);
            return;
        }
        Value = Step(cur, part, dir, _minuteStep, _min, _max);
        int start = part == OndaTimePart.Hour ? 0 : part == OndaTimePart.Minute ? 3 : 6;
        if (Text.Length >= start + 2) Input.Select(start, 2);
    }

    protected override void OnInputLeave()
    {
        CommitText();
        base.OnInputLeave();
    }
}

/// <summary>Saat listesi (açılır pencere içeriği): satırlar, vurgu, kaydırma, ekran okuyucu.</summary>
internal sealed class OndaTimeList : OndaControl, IOndaAccessible
{
    List<TimeSpan> _items = new();
    int _sel = -1, _hover = -1, _scroll; // _scroll: piksel
    TimeSpan? _current;
    string _emptyText = "";
    bool _seconds;

    public event EventHandler<TimeSpan>? Picked;

    public OndaTimeList()
    {
        TabStop = false;
        AccessibleName = "";
    }

    public int Count => _items.Count;
    public int RowHeight => Dpi(32);
    public TimeSpan? Selected => _sel >= 0 && _sel < _items.Count ? _items[_sel] : null;

    int Pad => Dpi(4);
    int Content => _items.Count * RowHeight;
    int ViewH => Height - Pad * 2;
    int MaxScroll => Math.Max(0, Content - ViewH);

    public void SetView(List<TimeSpan> items, int selected, TimeSpan? current, string emptyText, bool seconds)
    {
        _items = items;
        _sel = selected;
        _current = current;
        _emptyText = emptyText;
        _seconds = seconds;
        _hover = -1;
        _scroll = 0;
        EnsureVisible(_sel, true);
        Invalidate();
    }

    public void MoveSelection(int delta)
    {
        if (_items.Count == 0) return;
        _sel = MathX.Clamp(_sel < 0 ? (delta > 0 ? 0 : _items.Count - 1) : _sel + delta, 0, _items.Count - 1);
        EnsureVisible(_sel, false);
        A11yNotify(AccessibleEvents.SelectionAdd, _sel);
        Invalidate();
    }

    public void ScrollRows(int rows)
    {
        _scroll = MathX.Clamp(_scroll + rows * RowHeight, 0, MaxScroll);
        Invalidate();
    }

    /// <summary>Satırı görünür yap; center: ortaya getir (açılışta seçili saat kaydırılmış görünür).</summary>
    void EnsureVisible(int i, bool center)
    {
        if (i < 0) { _scroll = 0; return; }
        int top = i * RowHeight, bottom = top + RowHeight;
        if (center) _scroll = MathX.Clamp(top - (ViewH - RowHeight) / 2, 0, MaxScroll);
        else if (top < _scroll) _scroll = top;
        else if (bottom > _scroll + ViewH) _scroll = bottom - ViewH;
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
        if (_sel >= 0) EnsureVisible(_sel, true);
        base.OnSizeChanged(e);
    }

    Rectangle RowRect(int i) => new(Pad, Pad + i * RowHeight - _scroll, Width - Pad * 2, RowHeight);

    int RowAt(Point p)
    {
        if (p.Y < Pad || p.Y >= Height - Pad) return -1;
        int i = (p.Y - Pad + _scroll) / RowHeight;
        return i >= 0 && i < _items.Count ? i : -1;
    }

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = RowAt(e.Location);
        if (i != _hover) { _hover = i; Invalidate(); }
        Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hover != -1) { _hover = -1; Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int i = RowAt(e.Location);
        if (i >= 0) { _sel = i; Picked?.Invoke(this, _items[i]); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        ScrollRows(e.Delta > 0 ? -3 : 3);
        if (e is HandledMouseEventArgs h) h.Handled = true;
        base.OnMouseWheel(e);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        g.Clear(c.Surface);

        if (_items.Count == 0)
        {
            Gfx.Text(g, _emptyText, OndaTheme.Font, new Rectangle(Pad, 0, Width - Pad * 2, Height), c.TextMuted, Gfx.Center);
            return;
        }

        g.SetClip(new Rectangle(0, Pad, Width, Math.Max(0, Height - Pad * 2)));
        int first = Math.Max(0, _scroll / RowHeight), last = Math.Min(_items.Count - 1, (_scroll + ViewH) / RowHeight);
        for (int i = first; i <= last; i++)
        {
            var r = RowRect(i);
            bool sel = i == _sel, cur = _current is { } cv && cv == _items[i];
            if (sel) Gfx.FillRound(g, ColorX.Alpha(c.Primary, cur ? 40 : 28), new RectangleF(r.X, r.Y + Dpi(1), r.Width, r.Height - Dpi(2)), Dpi(6f));
            else if (i == _hover) Gfx.FillRound(g, ColorX.Alpha(c.Text, 12), new RectangleF(r.X, r.Y + Dpi(1), r.Width, r.Height - Dpi(2)), Dpi(6f));
            var col = sel || cur ? c.Primary : c.Text;
            Gfx.Text(g, OndaTimePicker.Format(_items[i], _seconds), cur ? OndaTheme.FontSemibold : OndaTheme.Font,
                new Rectangle(r.X + Dpi(10), r.Y, r.Width - Dpi(20), r.Height), col, Gfx.Left);
        }
        g.ResetClip();

        // ince kaydırma çubuğu
        if (MaxScroll > 0)
        {
            float track = ViewH, th = Math.Max(Dpi(24), track * ViewH / Content);
            float ty = Pad + (track - th) * _scroll / MaxScroll;
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 110), new RectangleF(Width - Dpi(6), ty, Dpi(3), th), Dpi(1.5f));
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleName ?? "";
    string? IOndaAccessible.A11yValue => Selected is { } s ? OndaTimePicker.Format(s, _seconds) : null;
    int IOndaAccessible.A11yChildCount => _items.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var r = RowRect(i);
        bool visible = r.Bottom > 0 && r.Top < Height;
        var st = AccessibleStates.Selectable
                 | (i == _sel ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None)
                 | (visible ? AccessibleStates.None : AccessibleStates.Offscreen);
        return new OndaA11yChild(OndaTimePicker.Format(_items[i], _seconds), AccessibleRole.ListItem, st, r, null, OndaStrings.Current.ActionSelect);
    }

    void IOndaAccessible.A11yChildAction(int i)
    {
        if (i >= 0 && i < _items.Count) { _sel = i; Picked?.Invoke(this, _items[i]); }
    }
}
