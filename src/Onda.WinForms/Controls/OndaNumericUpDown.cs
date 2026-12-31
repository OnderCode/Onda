using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>
/// Sayı girişi: sağda ▲▼ düğmeleri (basılı tutunca hızlanır), ↑/↓ ±Increment, PageUp/PageDown ±Increment×10,
/// fare tekerleği (odaktayken) ±Increment, Home/End = Minimum/Maximum. Odak çıkınca sınıra sıkıştırır ve biçimler.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaNumericUpDown))]
public class OndaNumericUpDown : OndaInputBase
{
    decimal _min = 0m, _max = 1_000_000m, _inc = 1m;
    decimal? _value;
    int _places;
    bool _thousands = true, _allowEmpty, _syncing;

    // ▲▼ düğmeleri: 0 yukarı, 1 aşağı, -1 yok
    int _hoverPart = -1, _pressPart = -1, _repeatCount;
    readonly System.Windows.Forms.Timer _repeat = new();

    /// <summary>Değer değişince (yazarken geçerli bir sayıya ulaşınca da) oluşur.</summary>
    public event EventHandler? ValueChanged;

    public OndaNumericUpDown()
    {
        Input.TextAlign = HorizontalAlignment.Right;
        _repeat.Tick += (_, _) => RepeatTick();
        _value = Clamp(0m, _min, _max);
        SyncText();
    }

    // ---------------- Özellikler ----------------

    /// <summary>Geçerli değer. AllowEmpty kapalıyken boş bırakılamaz (null verilirse Minimum olur).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? Value
    {
        get => _value;
        set => SetValue(value, true);
    }

    /// <summary>İzin verilen en küçük değer; <see cref="Maximum"/>'un üstüne çıkarsa o da yükselir.</summary>
    [Category("Onda"), DefaultValue(typeof(decimal), "0"), Description("En küçük değer.")]
    public decimal Minimum
    {
        get => _min;
        set { _min = value; if (_max < _min) _max = _min; Reclamp(); }
    }

    /// <summary>İzin verilen en büyük değer; <see cref="Minimum"/>'un altına inerse o da düşer.</summary>
    [Category("Onda"), DefaultValue(typeof(decimal), "1000000"), Description("En büyük değer.")]
    public decimal Maximum
    {
        get => _max;
        set { _max = value; if (_min > _max) _min = _max; Reclamp(); }
    }

    /// <summary>Ok tuşları ve ▲▼ düğmeleriyle değişim adımı (mutlak değeri alınır).</summary>
    [Category("Onda"), DefaultValue(typeof(decimal), "1"), Description("Ok tuşu ve düğmelerle değişim adımı.")]
    public decimal Increment { get => _inc; set => _inc = Math.Abs(value); }

    /// <summary>Ondalık hane sayısı (0-10).</summary>
    [Category("Onda"), DefaultValue(0), Description("Ondalık hane sayısı (0-10).")]
    public int DecimalPlaces
    {
        get => _places;
        set { _places = MathX.Clamp(value, 0, 10); Reclamp(); }
    }

    /// <summary>Odakta değilken binlik ayırıcıyı gösterir (1.250,50).</summary>
    [Category("Onda"), DefaultValue(true), Description("Odakta değilken binlik ayırıcı gösterilir (1.250,50).")]
    public bool ThousandsSeparator { get => _thousands; set { _thousands = value; SyncText(); } }

    /// <summary>Açıksa alan boş bırakılabilir (<c>Value</c> null olur); kapalıyken boşsa <see cref="Minimum"/> değerine döner.</summary>
    [Category("Onda"), DefaultValue(false), Description("Açıksa alan boş bırakılabilir (Value null). Kapalıyken boşsa Minimum'a döner.")]
    public bool AllowEmpty
    {
        get => _allowEmpty;
        set { _allowEmpty = value; if (!value && _value is null) SetValue(null, false); }
    }

    // ---------------- Saf mantık (test edilebilir) ----------------

    /// <summary>Değeri [min, max] aralığına sıkıştırır.</summary>
    internal static decimal Clamp(decimal v, decimal min, decimal max) => MathX.Clamp(v, min, max);

    /// <summary>Verilen ondalık haneye yuvarlar (0,5 yukarı).</summary>
    internal static decimal Round(decimal v, int places)
        => Math.Round(v, MathX.Clamp(places, 0, 10), MidpointRounding.AwayFromZero);

    /// <summary>Yuvarla ve sınıra sıkıştır.</summary>
    internal static decimal Normalize(decimal v, decimal min, decimal max, int places)
        => Clamp(Round(v, places), min, max);

    /// <summary>v'ye delta ekler; sonuç yuvarlanır ve sınıra sıkıştırılır (taşmada ilgili sınıra gider).</summary>
    internal static decimal Step(decimal v, decimal delta, decimal min, decimal max, int places)
    {
        try { return Normalize(v + delta, min, max, places); }
        catch (OverflowException) { return delta > 0 ? max : min; }
    }

    /// <summary>Metni sayıya çevirir (işaret, ondalık ve binlik ayırıcı kültüre göre).</summary>
    internal static bool TryParse(string? text, CultureInfo culture, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return decimal.TryParse(text!.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
            culture, out value);
    }

    /// <summary>Gösterim biçimi: binlik ayırıcılı ya da düz, sabit ondalık hane.</summary>
    internal static string Format(decimal v, int places, bool thousands, CultureInfo culture)
        => v.ToString((thousands ? "N" : "F") + MathX.Clamp(places, 0, 10).ToString(CultureInfo.InvariantCulture), culture);

    // ---------------- Değer yönetimi ----------------

    void SetValue(decimal? value, bool syncText)
    {
        decimal? v = value is { } d ? Normalize(d, _min, _max, _places) : _allowEmpty ? null : _min;
        bool changed = v != _value;
        _value = v;
        if (syncText) { SyncText(); SetError(null); }
        if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    void Reclamp()
    {
        if (_value is { } v) SetValue(v, true); else SyncText();
    }

    string DisplayText(bool raw)
        => _value is { } v ? Format(v, _places, _thousands && !raw, CultureInfo.CurrentCulture) : "";

    void SyncText()
    {
        _syncing = true;
        Input.Text = DisplayText(Input.Focused);
        _syncing = false;
        Invalidate();
    }

    /// <summary>Yazılı metni değere uygular (sınıra sıkıştırır) ve metni biçimler. Geçersizse eski değere döner.</summary>
    void CommitText()
    {
        string t = Input.Text;
        if (string.IsNullOrWhiteSpace(t)) SetValue(null, true);
        else if (TryParse(t, CultureInfo.CurrentCulture, out var d)) SetValue(d, true);
        else SyncText();
    }

    decimal CurrentForStep()
        => TryParse(Input.Text, CultureInfo.CurrentCulture, out var d) ? Normalize(d, _min, _max, _places) : _value ?? _min;

    void DoStep(decimal delta)
    {
        if (!CanEdit) return;
        SetValue(Step(CurrentForStep(), delta, _min, _max, _places), true);
        if (Input.Focused) Input.SelectAll();
    }

    bool CanEdit => Enabled && !ReadOnly;

    // ---------------- Giriş ----------------

    protected override AccessibleRole A11yInputRole => AccessibleRole.SpinButton;

    protected override void OnInputTextChanged()
    {
        if (_syncing) return;
        // yazarken: geçerli ve aralık içindeyse değeri canlı güncelle (sıkıştırma odak çıkınca)
        if (string.IsNullOrWhiteSpace(Input.Text))
        {
            if (_allowEmpty && _value != null) { _value = null; ValueChanged?.Invoke(this, EventArgs.Empty); }
        }
        else if (TryParse(Input.Text, CultureInfo.CurrentCulture, out var d))
        {
            d = Round(d, _places);
            if (d >= _min && d <= _max && d != _value) { _value = d; ValueChanged?.Invoke(this, EventArgs.Empty); }
        }
    }

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char ch = e.KeyChar;
        if (char.IsControl(ch)) return;
        string sep = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        string t = Input.Text;
        int selStart = Input.SelectionStart, selEnd = selStart + Input.SelectionLength;
        string kept = t.Remove(selStart, selEnd - selStart); // seçili kısım yazılınca silinecek

        if (_places > 0 && (ch == '.' || ch == ',')) e.KeyChar = ch = sep[0]; // numpad noktası da virgül de ondalık olsun

        bool ok;
        if (ch >= '0' && ch <= '9')
        {
            ok = true;
            int sepAt = kept.IndexOf(sep, StringComparison.Ordinal);
            if (sepAt >= 0 && selStart > sepAt && kept.Length - sepAt - sep.Length >= _places) ok = false; // fazla ondalık hane
        }
        else if (ch == '-') ok = _min < 0 && selStart == 0 && kept.IndexOf('-') < 0;
        else if (_places > 0 && ch == sep[0]) ok = kept.IndexOf(sep, StringComparison.Ordinal) < 0;
        else ok = false;

        if (!ok) { e.Handled = true; System.Media.SystemSounds.Beep.Play(); }
    }

    protected override void OnInputEnter()
    {
        // Düzenlerken binlik ayırıcı olmasın
        if (_value != null) { _syncing = true; Input.Text = DisplayText(true); _syncing = false; }
        base.OnInputEnter();
    }

    protected override void OnInputLeave()
    {
        StopRepeat();
        CommitText();
        base.OnInputLeave();
    }

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (!e.Alt && !e.Control)
        {
            decimal? delta = e.KeyCode switch
            {
                Keys.Up => _inc,
                Keys.Down => -_inc,
                Keys.PageUp => _inc * 10,
                Keys.PageDown => -_inc * 10,
                _ => null,
            };
            if (delta is { } d) { DoStep(d); e.SuppressKeyPress = e.Handled = true; return; }
            if (e.KeyCode is Keys.Home or Keys.End)
            {
                if (CanEdit) { SetValue(e.KeyCode == Keys.Home ? _min : _max, true); Input.SelectAll(); }
                e.SuppressKeyPress = e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Enter) CommitText();
        }
        base.OnInputKeyDown(e);
    }

    protected override void OnInputMouseWheel(MouseEventArgs e)
    {
        if (!Input.Focused || e.Delta == 0) return;
        DoStep(e.Delta > 0 ? _inc : -_inc);
        if (e is HandledMouseEventArgs h) h.Handled = true;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (Input.Focused && e.Delta != 0)
        {
            DoStep(e.Delta > 0 ? _inc : -_inc);
            if (e is HandledMouseEventArgs h) h.Handled = true;
            return;
        }
        base.OnMouseWheel(e);
    }

    public override void Clear() { SetValue(null, true); base.Clear(); }

    // ---------------- ▲▼ düğmeleri ----------------

    protected override int DropButtonWidth => Dpi(22);

    Rectangle SpinRect => RtlRect(new(Width - DropButtonWidth, BoxTop, DropButtonWidth, BoxH));

    int PartAt(Point p)
    {
        var r = SpinRect;
        if (!r.Contains(p)) return -1;
        return p.Y < r.Y + r.Height / 2 ? 0 : 1;
    }

    bool PartEnabled(int part) => CanEdit && _value is { } v && (part == 0 ? v < _max : v > _min);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int p = CanEdit ? PartAt(e.Location) : -1;
        if (p != _hoverPart) { _hoverPart = p; Invalidate(); }
        if (SpinRect.Contains(e.Location)) Cursor = Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hoverPart != -1) { _hoverPart = -1; Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !CanEdit) return;
        int p = PartAt(e.Location);
        if (p < 0) return;
        _pressPart = p;
        _repeatCount = 0;
        DoStep(p == 0 ? _inc : -_inc);
        _repeat.Interval = 400; // ilk bekleme
        _repeat.Start();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        StopRepeat();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        if (!Enabled) StopRepeat();
        base.OnEnabledChanged(e);
    }

    void StopRepeat()
    {
        _repeat.Stop();
        if (_pressPart != -1) { _pressPart = -1; Invalidate(); }
    }

    void RepeatTick()
    {
        if (_pressPart < 0 || !PartEnabled(_pressPart)) { StopRepeat(); return; }
        DoStep(_pressPart == 0 ? _inc : -_inc);
        _repeatCount++;
        _repeat.Interval = Math.Max(25, 130 - _repeatCount * 8); // basılı tuttukça hızlanır
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _repeat.Dispose();
        base.Dispose(disposing);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var c = C;
        var zone = SpinRect;
        float rad = Dpi((float)OndaTheme.Radius);
        float bw = Dpi(1.6f);

        // temel sınıfın çizdiği boş açılır düğme alanını (ayraç, hover) kutu rengiyle örter
        var inner = new RectangleF(bw, BoxTop + bw, Width - bw * 2, BoxH - bw * 2);
        using (var path = Gfx.Round(inner, Math.Max(1f, rad - bw)))
        {
            var state = g.Save();
            g.SetClip(path);
            g.IntersectClip(zone);
            using (var br = new SolidBrush(BoxFill)) g.FillRectangle(br, zone);
            g.Restore(state);
        }

        using (var p = new Pen(ColorX.Alpha(c.Border, 200)))
            g.DrawLine(p, IsRtl ? zone.Right - 1 : zone.X, zone.Y + Dpi(8), IsRtl ? zone.Right - 1 : zone.X, zone.Bottom - Dpi(8));

        for (int part = 0; part < 2; part++)
        {
            var r = new RectangleF(zone.X + Dpi(3), zone.Y + Dpi(4) + part * (zone.Height - Dpi(8)) / 2f, zone.Width - Dpi(7), (zone.Height - Dpi(8)) / 2f);
            bool on = PartEnabled(part);
            if (on && _pressPart == part) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 46), r, Dpi(4f));
            else if (on && _hoverPart == part) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 24), r, Dpi(4f));

            var col = !on ? ColorX.Alpha(c.TextMuted, 90) : _pressPart == part || _hoverPart == part ? c.Primary : c.TextMuted;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, w = Dpi(4.5f), h = Dpi(2.5f);
            PointF[] tri = part == 0
                ? new[] { new PointF(cx - w, cy + h / 2), new PointF(cx + w, cy + h / 2), new PointF(cx, cy - h) }
                : new[] { new PointF(cx - w, cy - h / 2), new PointF(cx + w, cy - h / 2), new PointF(cx, cy + h) };
            using var fb = new SolidBrush(col);
            g.FillPolygon(fb, tri);
        }
        PaintFindMark(g, BoxRect);
    }
}
