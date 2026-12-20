using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>
/// Türkçe takvimli tarih kutusu. Hızlı yazım: "5" → bu ayın 5'i, "5.3" → bu yılın 5 Mart'ı,
/// "05032026", "b" → bugün. ↑/↓ ile gün değişir, Alt+↓ / F4 takvimi açar.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaDatePicker))]
public class OndaDatePicker : OndaDropDownBase
{
    readonly OndaCalendar _cal = new() { TabStop = false };
    DateTime? _value;
    bool _syncing;

    /// <summary>Seçili gün değişince.</summary>
    public event EventHandler? ValueChanged;

    private protected override string DefaultPlaceholder => "gg.aa.yyyy";


    public OndaDatePicker()
    {
        Placeholder = "gg.aa.yyyy";
        MaxLength = 10;
        _cal.DateSelected += (_, d) => { Value = d; ClosePopup(); Input.SelectAll(); if (EnterMovesNext) MoveNext(); };
    }

    /// <summary>Seçili gün (saat atılır, sınırlara çekilir); boşsa null.</summary>
    [Category("Onda"), DefaultValue(null)]
    public DateTime? Value
    {
        get => _value;
        set
        {
            var v = value?.Date;
            if (v != null && MinDate != null && v < MinDate) v = MinDate;
            if (v != null && MaxDate != null && v > MaxDate) v = MaxDate;
            bool changed = v != _value;
            _value = v;
            _syncing = true;
            Text = v?.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture) ?? "";
            _syncing = false;
            SetError(null);
            if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Seçilebilecek en erken gün; null ise sınır yok.</summary>
    [Category("Onda"), DefaultValue(null)] public DateTime? MinDate { get; set; }
    /// <summary>Seçilebilecek en geç gün; null ise sınır yok.</summary>
    [Category("Onda"), DefaultValue(null)] public DateTime? MaxDate { get; set; }

    protected override string DropGlyph => "";
    protected override bool OpenOnDownKey => false;
    protected override Control CreatePopupContent() => _cal;
    protected override Size PopupSize => new(Dpi(300), Dpi(330));
    protected override void OnPopupOpening()
    {
        _cal.RightToLeft = RightToLeft; // açılır takvim sahibinin yönünü izler
        _cal.SetDate(_value ?? Parse(Text) ?? DateTime.Today);
    }

    protected override bool OnPopupKey(KeyEventArgs e) => _cal.HandleKey(e.KeyCode);

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (!IsOpen && !e.Alt && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
        {
            var d = (Parse(Text) ?? DateTime.Today).AddDays(e.KeyCode == Keys.Up ? 1 : -1);
            Value = d;
            Input.SelectAll();
            e.SuppressKeyPress = e.Handled = true;
            return;
        }
        base.OnInputKeyDown(e);
    }

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char c = e.KeyChar;
        if (char.IsControl(c) || char.IsDigit(c) || c is '.' or '/' or '-' || c is 'b' or 'B' or 't' or 'T') return;
        e.Handled = true;
    }

    protected override void OnInputLeave()
    {
        if (!_syncing)
        {
            var t = Text.Trim();
            if (t.Length == 0) { if (_value != null) Value = null; }
            else if (Parse(t) is { } d) Value = d;
        }
        base.OnInputLeave();
    }

    protected override string? GetError(string text)
    {
        var d = Parse(text);
        if (d == null) return OndaStrings.Current.InvalidDate;
        if (MinDate != null && d < MinDate) return OndaStrings.Format(OndaStrings.Current.DateMinFormat, MinDate);
        if (MaxDate != null && d > MaxDate) return OndaStrings.Format(OndaStrings.Current.DateMaxFormat, MaxDate);
        return null;
    }

    public override void Clear() { Value = null; base.Clear(); }

    /// <summary>Esnek tarih çözümleyici.</summary>
    public static DateTime? Parse(string s)
    {
        s = s.Trim();
        if (s.Length == 0) return null;
        if (s is "b" or "B" or "t" or "T") return DateTime.Today;
        var today = DateTime.Today;
        var parts = s.Split('.', '/', '-');
        try
        {
            if (parts.Length == 1 && s.All(char.IsDigit))
            {
                if (s.Length <= 2) return new DateTime(today.Year, today.Month, int.Parse(s));
                if (s.Length == 4) return new DateTime(today.Year, int.Parse(s.Substring(2)), int.Parse(s.Substring(0, 2)));
                if (s.Length == 6) return new DateTime(2000 + int.Parse(s.Substring(4)), int.Parse(s.Substring(2, 2)), int.Parse(s.Substring(0, 2)));
                if (s.Length == 8) return new DateTime(int.Parse(s.Substring(4)), int.Parse(s.Substring(2, 2)), int.Parse(s.Substring(0, 2)));
                return null;
            }
            if (parts.Length == 2 && parts.All(p => p.Length > 0 && p.All(char.IsDigit)))
                return new DateTime(today.Year, int.Parse(parts[1]), int.Parse(parts[0]));
            if (parts.Length == 3 && parts.All(p => p.Length > 0 && p.All(char.IsDigit)))
            {
                int y = int.Parse(parts[2]);
                if (parts[2].Length <= 2) y += 2000;
                return new DateTime(y, int.Parse(parts[1]), int.Parse(parts[0]));
            }
        }
        catch (FormatException) { } // geçersiz sayı: kullanıcı yazarken beklenen durum
        catch (OverflowException) { } // çok büyük sayı
        catch (ArgumentOutOfRangeException) { } // geçersiz gün/ay
        return null;
    }
}

/// <summary>Türkçe, pazartesi başlangıçlı ay takvimi.</summary>
[ToolboxItem(true), DefaultEvent("DateSelected")]
[System.Drawing.ToolboxBitmap(typeof(OndaCalendar))]
public class OndaCalendar : OndaControl
{
    static string[] Days => OndaStrings.Current.DayNamesShort;
    DateTime _month, _focus;
    DateTime? _selected;
    int _hoverCell = -1, _hoverBtn = -1; // btn: 0 önceki, 1 sonraki, 2 bugün
    float _slide;  // ay geçişi animasyonu
    int _slideDir;

    /// <summary>Kullanıcı takvimden bir gün seçince.</summary>
    public event EventHandler<DateTime>? DateSelected;

    public OndaCalendar()
    {
        Size = new Size(Dpi(300), Dpi(330));
        SetDate(DateTime.Today);
    }

    /// <summary>Takvimi verilen güne ve ayına getirir, günü seçili yapar.</summary>
    public void SetDate(DateTime d)
    {
        _selected = d.Date;
        _focus = d.Date;
        _month = new DateTime(d.Year, d.Month, 1);
        Invalidate();
    }

    void ShowMonth(DateTime m, int dir)
    {
        _month = new DateTime(m.Year, m.Month, 1);
        _slideDir = dir; _slide = 1f;
        Animate();
        Invalidate();
    }

    protected override bool OnAnimate()
    {
        if (_slide <= 0) return false;
        _slide = Math.Max(0, _slide - 0.12f);
        return _slide > 0;
    }

    int HeaderH => Dpi(52);
    int WeekH => Dpi(28);
    int FooterH => Dpi(40);
    int Pad => Dpi(10);
    int Circle => Dpi(34);
    int CellW => (Width - Pad * 2) / 7;
    int CellH => (Height - HeaderH - WeekH - FooterH) / 6;
    DateTime GridStart => _month.AddDays(-(((int)_month.DayOfWeek + 6) % 7));
    Rectangle CellRect(int i) => RtlRect(new(Pad + (i % 7) * CellW, HeaderH + WeekH + (i / 7) * CellH, CellW, CellH));
    Rectangle PrevRect => RtlRect(new(Width - Dpi(84), Dpi(10), Dpi(34), Dpi(32)));
    Rectangle NextRect => RtlRect(new(Width - Dpi(46), Dpi(10), Dpi(34), Dpi(32)));
    Rectangle TodayRect => RtlRect(new(Pad, Height - FooterH + Dpi(4), Width - Pad * 2, FooterH - Dpi(10)));

    private protected override bool SupportsRtl => true;

    /// <summary>Gezinme tuşunu işler (ok tuşları gün/hafta, PageUp/PageDown ay, Home/End ayın başı/sonu); tuş işlendiyse true.</summary>
    public bool HandleKey(Keys k)
    {
        DateTime f = _focus;
        switch (k)
        {
            case Keys.Left: f = f.AddDays(IsRtl ? 1 : -1); break; // sağdan sola: gün sağa doğru azalır
            case Keys.Right: f = f.AddDays(IsRtl ? -1 : 1); break;
            case Keys.Up: f = f.AddDays(-7); break;
            case Keys.Down: f = f.AddDays(7); break;
            case Keys.PageUp: f = f.AddMonths(-1); break;
            case Keys.PageDown: f = f.AddMonths(1); break;
            case Keys.Home: f = new DateTime(f.Year, f.Month, 1); break;
            case Keys.End: f = new DateTime(f.Year, f.Month, DateTime.DaysInMonth(f.Year, f.Month)); break;
            case Keys.Enter: DateSelected?.Invoke(this, _focus); return true;
            default: return false;
        }
        _focus = f;
        if (f.Year != _month.Year || f.Month != _month.Month) ShowMonth(f, f > _month ? 1 : -1);
        Invalidate();
        return true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hc = -1, hb = PrevRect.Contains(e.Location) ? 0 : NextRect.Contains(e.Location) ? 1 : TodayRect.Contains(e.Location) ? 2 : -1;
        for (int i = 0; i < 42 && hb < 0; i++) if (CellRect(i).Contains(e.Location)) { hc = i; break; }
        if (hc != _hoverCell || hb != _hoverBtn) { _hoverCell = hc; _hoverBtn = hb; Invalidate(); }
        Cursor = hc >= 0 || hb >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverCell = _hoverBtn = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (PrevRect.Contains(e.Location)) ShowMonth(_month.AddMonths(-1), -1);
        else if (NextRect.Contains(e.Location)) ShowMonth(_month.AddMonths(1), 1);
        else if (TodayRect.Contains(e.Location)) DateSelected?.Invoke(this, DateTime.Today);
        else
            for (int i = 0; i < 42; i++)
                if (CellRect(i).Contains(e.Location)) { DateSelected?.Invoke(this, GridStart.AddDays(i)); break; }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ShowMonth(_month.AddMonths(e.Delta > 0 ? -1 : 1), e.Delta > 0 ? -1 : 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        using (var bg = new SolidBrush(c.Surface)) g.FillRectangle(bg, ClientRectangle);

        string title = _month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
        title = char.ToUpper(title[0], CultureInfo.CurrentCulture) + title.Substring(1);
        Gfx.Text(g, title, OndaTheme.FontTitle, RtlRect(new Rectangle(Pad + Dpi(6), 0, Width - Dpi(100), HeaderH)), c.Text);
        foreach (var (r, glyph, i) in IsRtl ? new[] { (PrevRect, "", 0), (NextRect, "", 1) } : new[] { (PrevRect, "", 0), (NextRect, "", 1) })
        {
            if (_hoverBtn == i) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), r, Dpi(8f));
            Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, c.Text, Gfx.Center);
        }

        for (int i = 0; i < 7; i++)
            Gfx.Text(g, Days[i], OndaTheme.FontSemiboldSmall, RtlRect(new Rectangle(Pad + i * CellW, HeaderH, CellW, WeekH)), i >= 5 ? ColorX.Alpha(c.Danger, 200) : c.TextMuted, Gfx.Center);

        int offset = (int)(_slideDir * Dpi(24) * _slide) * (IsRtl ? -1 : 1);
        var start = GridStart;
        var state = g.Save();
        g.TranslateTransform(offset, 0);
        for (int i = 0; i < 42; i++)
        {
            var d = start.AddDays(i);
            var r = CellRect(i);
            var circle = new RectangleF(r.X + (r.Width - Circle) / 2f, r.Y + (r.Height - Circle) / 2f, Circle, Circle);
            bool inMonth = d.Month == _month.Month;
            bool sel = _selected == d, today = d == DateTime.Today, focus = d == _focus;

            if (sel) Gfx.FillRound(g, c.Primary, circle, Circle / 2f);
            else if (i == _hoverCell) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), circle, Circle / 2f);
            if (focus && !sel) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 160), circle, Circle / 2f, Dpi(1.5f));

            var color = sel ? Color.White : today ? c.Primary : !inMonth ? ColorX.Blend(c.TextMuted, c.Surface, 0.45f) : c.Text;
            Gfx.Text(g, d.Day.ToString(), today || sel ? OndaTheme.FontSemibold : OndaTheme.Font, Rectangle.Round(circle), color, Gfx.Center);
            if (today && !sel)
                using (var dot = new SolidBrush(c.Primary)) g.FillEllipse(dot, circle.X + Dpi(15), circle.Bottom - Dpi(7), Dpi(4), Dpi(4));
        }
        g.Restore(state);

        using (var p = new Pen(c.Border)) g.DrawLine(p, Pad, Height - FooterH, Width - Pad, Height - FooterH);
        var tr = TodayRect;
        if (_hoverBtn == 2) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 20), tr, Dpi(8f));
        Gfx.Text(g, $"{OndaStrings.Current.Today}  •  {DateTime.Today:dd MMMM yyyy, dddd}", OndaTheme.FontSemiboldSmall, tr, c.Primary, Gfx.Center);
    }
}
