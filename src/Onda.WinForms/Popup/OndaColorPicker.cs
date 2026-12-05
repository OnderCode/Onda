using System.ComponentModel;

namespace Onda;

/// <summary>
/// Renk seçici giriş alanı: kutuda renk örneği ve hex kodu (yazılabilir: #2563EB, 2563EB, #26E); açılır panelde doygunluk/parlaklık karesi,
/// ton çubuğu, isteğe bağlı saydamlık (<see cref="AllowAlpha"/>), hex/RGB/HSL kutuları, hazır renkler, <see cref="CustomColors"/>,
/// son kullanılanlar ve ekrandan renk alan damlalık. Klavye: oklar karede (Shift ×10), Ctrl+←/→ ton, Ctrl+↑/↓ saydamlık, Enter kapatır.
/// </summary>
[ToolboxItem(true), DefaultEvent("ValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaColorPicker))]
public class OndaColorPicker : OndaDropDownBase
{
    const int MaxRecent = 8;
    static readonly List<Color> RecentList = new();

    readonly OndaColorPanel _panel = new() { TabStop = false };
    Color _value = Color.Empty;
    Color[] _custom = Array.Empty<Color>();
    Color _openValue = Color.Empty;
    bool _allowAlpha, _syncing;

    /// <summary>Renk değişince (panelde sürüklerken de sürekli tetiklenir).</summary>
    public event EventHandler? ValueChanged;

    private protected override string DefaultPlaceholder => OndaStrings.Current.ColorPickerPlaceholder;

    /// <summary>Renk seçiciyi oluşturur.</summary>
    public OndaColorPicker()
    {
        base.Icon = " "; // sol baştaki renk örneğine yer açar
        Placeholder = DefaultPlaceholder;
        MaxLength = 9;
        _panel.ColorChanged += c => { SetValueCore(c, true); };
        _panel.SwatchChosen += c => { Remember(c); ClosePopup(); Input.Focus(); };
        _panel.EyedropperRequested += StartEyedropper;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Bu kontrolde sol baştaki yer renk örneğine ayrılmıştır; ikon ayarlanamaz.</summary>
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new string Icon { get => base.Icon; set { } }

    /// <summary>Seçili renk. <see cref="Color.Empty"/> = renk yok. Saydamlık kapalıysa tam opak yapılır.</summary>
    [Category("Onda")]
    public Color Value
    {
        get => _value;
        set => SetValueCore(value, false);
    }

    bool ShouldSerializeValue() => !_value.IsEmpty;
    void ResetValue() => Value = Color.Empty;

    /// <summary>Saydamlık çubuğunu ve hex'te 8 haneyi açar.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowAlpha
    {
        get => _allowAlpha;
        set
        {
            if (_allowAlpha == value) return;
            _allowAlpha = value;
            MaxLength = value ? 9 : 7;
            if (!_value.IsEmpty && !value && _value.A != 255) Value = Color.FromArgb(255, _value);
            else SyncText();
        }
    }

    /// <summary>Uygulamanın panele eklediği özel renkler (örn. kurumsal palet).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color[] CustomColors { get => _custom; set => _custom = value ?? Array.Empty<Color>(); }

    /// <summary>Bütün seçicilerin paylaştığı, en yeni başta son kullanılan renkler.</summary>
    public static IReadOnlyList<Color> RecentColors => RecentList;

    /// <summary>Son kullanılanlar listesini temizler.</summary>
    public static void ClearRecentColors() => RecentList.Clear();

    internal static void Remember(Color c)
    {
        if (c.IsEmpty) return;
        c = Color.FromArgb(c.A, c.R, c.G, c.B);
        RecentList.RemoveAll(x => x.ToArgb() == c.ToArgb());
        RecentList.Insert(0, c);
        if (RecentList.Count > MaxRecent) RecentList.RemoveRange(MaxRecent, RecentList.Count - MaxRecent);
    }

    // ---------------- Değer ----------------

    Color Normalize(Color c) => c.IsEmpty ? c : _allowAlpha ? c : Color.FromArgb(255, c.R, c.G, c.B);

    void SetValueCore(Color c, bool fromPanel)
    {
        c = Normalize(c);
        bool changed = !(c.IsEmpty && _value.IsEmpty) && (c.IsEmpty != _value.IsEmpty || c.ToArgb() != _value.ToArgb());
        _value = c;
        SyncText();
        SetError(null);
        if (!fromPanel && IsOpen) _panel.SetColor(c);
        Invalidate();
        if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    void SyncText()
    {
        _syncing = true;
        Text = _value.IsEmpty ? "" : OndaColorMath.ToHex(_value, _allowAlpha);
        _syncing = false;
    }

    /// <summary>Metin kutusundaki hex'i çözer; çözülemiyorsa false.</summary>
    bool CommitText()
    {
        string t = Text.Trim();
        if (t.Length == 0) { if (!_value.IsEmpty) SetValueCore(Color.Empty, false); return true; }
        if (!OndaColorMath.TryParseHex(t, out var c)) return false;
        SetValueCore(c, false);
        Remember(_value);
        return true;
    }

    // ---------------- Açılır panel ----------------

    protected override string DropGlyph => "";
    protected override Control CreatePopupContent() => _panel;
    protected override Size PopupSize => new(_panel.PreferredWidth, _panel.PreferredHeight);

    protected override void OnPopupOpening()
    {
        _panel.AllowAlpha = _allowAlpha;
        _panel.SetLists(_custom, RecentList);
        _panel.SetColor(_value.IsEmpty ? Color.FromArgb(37, 99, 235) : _value);
        _openValue = _value;
    }

    protected override void OnPopupClosed()
    {
        if (!_value.IsEmpty && (_openValue.IsEmpty || _openValue.ToArgb() != _value.ToArgb())) Remember(_value);
    }

    protected override bool OnPopupKey(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !_panel.IsEditing) { ClosePopup(); return true; }
        if (e.KeyCode == Keys.Enter) { _panel.HandleKey(e); return true; }
        return _panel.HandleKey(e);
    }

    void StartEyedropper()
    {
        ClosePopup();
        if (!IsHandleCreated) return;
        BeginInvoke(new Action(() =>
        {
            var picked = OndaEyeDropper.Pick(FindForm());
            if (picked is { } c)
            {
                if (_allowAlpha && !_value.IsEmpty) c = Color.FromArgb(_value.A, c);
                SetValueCore(c, false);
                Remember(_value);
            }
            Input.Focus();
        }));
    }

    // ---------------- Giriş ----------------

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        char c = e.KeyChar;
        if (char.IsControl(c) || c == '#' || Uri.IsHexDigit(c)) return;
        e.Handled = true;
    }

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (!IsOpen && e.KeyCode == Keys.Enter && !e.Alt && !e.Control)
        {
            CommitText();
        }
        base.OnInputKeyDown(e);
    }

    protected override void OnInputLeave()
    {
        if (!_syncing && !CommitText()) { base.OnInputLeave(); return; }
        base.OnInputLeave();
    }

    protected override void OnInputEnter() { }

    protected override string? GetError(string text)
        => OndaColorMath.TryParseHex(text, out _) ? null : OndaStrings.Current.ColorPickerInvalid;

    /// <summary>Renk yok durumuna döner.</summary>
    public override void Clear() { Value = Color.Empty; base.Clear(); }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        int s = Dpi(20);
        var r = new RectangleF(PadX - Dpi(3), BoxTop + (BoxH - s) / 2f, s, s);
        float rad = Dpi(6f);
        if (_value.IsEmpty)
        {
            using var pen = new Pen(ColorX.Alpha(c.TextMuted, 170), Dpi(1.3f)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
            using var path = Gfx.Round(RectangleF.Inflate(r, -0.6f, -0.6f), rad);
            e.Graphics.DrawPath(pen, path);
            return;
        }
        var st = g.Save();
        using (var path = Gfx.Round(r, rad))
        {
            g.SetClip(path, System.Drawing.Drawing2D.CombineMode.Intersect);
            if (_value.A < 255) Checker(g, r, Dpi(5f));
            using var br = new SolidBrush(_value);
            g.FillRectangle(br, r);
        }
        g.Restore(st);
        Gfx.DrawRound(g, ColorX.Alpha(c.Text, 50), r, rad, 1f);
    }

    static void Checker(Graphics g, RectangleF r, float cell)
    {
        using var light = new SolidBrush(Color.White);
        using var dark = new SolidBrush(Color.FromArgb(206, 208, 212));
        g.FillRectangle(light, r);
        int cols = (int)Math.Ceiling(r.Width / cell), rows = (int)Math.Ceiling(r.Height / cell);
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
                if ((i + j) % 2 == 1) g.FillRectangle(dark, r.X + i * cell, r.Y + j * cell, cell, cell);
    }
}
