using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Onda;

/// <summary>Bir etiket: metin, isteğe bağlı renk noktası ve kullanıcı verisi.</summary>
public sealed class OndaTag
{
    // Doygunluğu düşük, açık ve koyu temada okunur kategori renkleri
    static readonly Color[] Pal =
    {
        Color.FromArgb(79, 129, 230), Color.FromArgb(46, 168, 110), Color.FromArgb(214, 150, 36), Color.FromArgb(224, 88, 108),
        Color.FromArgb(139, 98, 214), Color.FromArgb(30, 160, 172), Color.FromArgb(226, 122, 58), Color.FromArgb(112, 128, 150),
    };

    /// <summary>Etiket oluşturur. Renk verilmezse (varsayılan) nokta çizilmez.</summary>
    public OndaTag(string text, Color color = default)
    {
        Text = text ?? "";
        Color = color;
    }

    /// <summary>Etiketin görünen metni.</summary>
    public string Text { get; }

    /// <summary>Renk noktası ve çip tonu; <see cref="System.Drawing.Color.Empty"/> ise renksiz.</summary>
    public Color Color { get; }

    /// <summary>Renk verilmiş mi?</summary>
    public bool HasColor => Color.A != 0;

    /// <summary>Kullanıcı verisi (örn. cari kodu).</summary>
    public object? Tag { get; set; }

    /// <summary>Hazır kategori renkleri.</summary>
    public static IReadOnlyList<Color> Palette => Pal;

    /// <summary>Palette sırayla (döngüyle) renk verir.</summary>
    public static Color PaletteColor(int index) => Pal[((index % Pal.Length) + Pal.Length) % Pal.Length];

    /// <inheritdoc/>
    public override string ToString() => Text;

    // Çizim/animasyon durumu (kutu yönetir): yerleşim konumundan görsel sapma ve hedefi (FLIP)
    internal float OffX, OffY, TargX, TargY;
    internal bool Hidden;
    internal int PulseStart = -1;
}

/// <summary>Etiket eklenirken: iptal edilebilir; metin ve renk değiştirilebilir.</summary>
public sealed class OndaTagAddingEventArgs : CancelEventArgs
{
    internal OndaTagAddingEventArgs(string text, Color color) { Text = text; Color = color; }

    /// <summary>Eklenecek metin (değiştirilebilir).</summary>
    public string Text { get; set; }

    /// <summary>Eklenecek rengi (değiştirilebilir).</summary>
    public Color Color { get; set; }
}

/// <summary>Etiket koleksiyonu: Add/Remove çipleri animasyonla ekler/çıkarır, <see cref="OndaTagBox.TagsChanged"/> tetikler.</summary>
public sealed class OndaTagCollection : Collection<OndaTag>
{
    readonly OndaTagBox _owner;
    internal OndaTagCollection(OndaTagBox owner) { _owner = owner; }

    /// <summary>Metinden etiket oluşturup ekler (<see cref="OndaTagBox.TagAdding"/> ve yinelenme denetimi yapılmaz).</summary>
    public OndaTag Add(string text, Color color = default)
    {
        var t = new OndaTag(text, color);
        Add(t);
        return t;
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, OndaTag item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        _owner.BeforeStructureChange();
        var snap = _owner.FlipBegin();
        base.InsertItem(index, item);
        _owner.AfterInsert(index, item, snap);
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        _owner.BeforeStructureChange();
        var snap = _owner.FlipBegin();
        _owner.LeaveBegin(index);
        base.RemoveItem(index);
        _owner.AfterRemove(index, snap);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        if (Count == 0) return;
        _owner.BeforeStructureChange();
        base.ClearItems();
        _owner.AfterClear();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, OndaTag item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        _owner.BeforeStructureChange();
        base.SetItem(index, item);
        _owner.AfterClear();
    }

    /// <summary>Çipi silmeden listede taşır (yalnız sıra değişir).</summary>
    internal void Move(int from, int to)
    {
        var t = Items[from];
        Items.RemoveAt(from);
        Items.Insert(to, t);
    }
}

/// <summary>
/// Etiket / çip girişi (Linear, Notion tarzı): çipler satır satır sarılır, yazdıkça öneri listesi açılır,
/// Enter ya da virgül yeni etiket oluşturur, çipler sürüklenerek yeniden sıralanır.
/// </summary>
[ToolboxItem(true), DefaultEvent("TagsChanged"), DefaultProperty("Placeholder")]
[System.Drawing.ToolboxBitmap(typeof(OndaTagBox))]
public partial class OndaTagBox : OndaControl, IOndaAccessible
{
    // Metrikler (mantıksal px, Dpi ile ölçeklenir)
    int ChipH => Dpi(26);
    int PadX => Dpi(8);
    int PadY => Dpi(6);
    int GapX => Dpi(6);
    int GapY => Dpi(6);
    int InputMin => Dpi(80);
    int MaxChipText => Dpi(200);

    readonly OndaTagCollection _items = null!;
    readonly TagTextList _textView = null!;
    readonly CueBox _input = new() { BorderStyle = BorderStyle.None };
    readonly List<OndaTag> _suggestions = new();

    bool _readOnly, _autoColor;
    bool _allowCustom = true, _allowReorder = true;
    int _maxTags, _maxLines = 4, _maxSuggestionRows = 7;
    int _hi = -1;                       // Backspace için vurgulanan çip
    int _hoverIdx = -1, _hoverClose = -1;
    int _scroll;
    float _focusV;
    bool _syncing;
    Func<string, bool>? _validator;
    string? _placeholder, _createText, _noMatchText, _maxText, _removeText, _listName, _inputName;

    /// <summary>Etiket listesi değişti (ekleme, silme, sıra değişimi).</summary>
    public event EventHandler? TagsChanged;

    /// <summary>Kullanıcı ya da <see cref="AddTag"/> bir etiket eklemeden önce; iptal edilebilir, metin/renk değiştirilebilir.</summary>
    public event EventHandler<OndaTagAddingEventArgs>? TagAdding;

    /// <summary>Etiket kutusunu oluşturur.</summary>
    public OndaTagBox()
    {
        _items = new OndaTagCollection(this);
        _textView = new TagTextList(this);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Size = new Size(Dpi(360), Dpi(38));
        _input.Font = OndaTheme.Font;
        _input.AccessibleName = InputName;
        Controls.Add(_input);
        ApplyColors();
        WireInput();
        SyncCue();
        UpdateInput();
    }

    /// <summary>İç yazı kutusu: boşken silik ipucu gösterir (.NET Framework'te EM_SETCUEBANNER).</summary>
    sealed class CueBox : TextBox
    {
#if NETFRAMEWORK
        string _cue = "";
        public string Cue { get => _cue; set { _cue = value; ApplyCue(); } }
        void ApplyCue() { if (IsHandleCreated) SendMessage(Handle, 0x1501, (IntPtr)1, _cue); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyCue(); }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
#else
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Cue { get => PlaceholderText; set => PlaceholderText = value; }
#endif
    }

    // Etiket varsa ipucu gösterilmez (yalnız boş kutuda)
    void SyncCue() => _input.Cue = _items.Count == 0 && !_readOnly ? Placeholder : "";

    // ---------------- Özellikler ----------------

    /// <summary>Etiketler (çip nesneleri). Doğrudan Add/Remove animasyonlu çalışır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTagCollection Items => _items;

    /// <summary>Etiket metinleri (canlı görünüm). Ekleme <see cref="AddTag"/> kurallarına uyar.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList<string> Tags => _textView;

    /// <summary>Bütün etiketleri verilen metinlerle değiştirir (yineleyenler atlanır).</summary>
    public void SetTags(IEnumerable<string> texts)
    {
        if (texts is null) throw new ArgumentNullException(nameof(texts));
        _items.Clear();
        foreach (var s in texts) AddTag(s);
    }

    /// <summary>Yazarken önerilecek etiketler (renkleri çipe geçer).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaTag> Suggestions => _suggestions;

    /// <summary>Öneri listesine düz metinler ekler.</summary>
    public void AddSuggestions(IEnumerable<string> texts)
    {
        if (texts is null) throw new ArgumentNullException(nameof(texts));
        foreach (var s in texts) _suggestions.Add(new OndaTag(s));
    }

    /// <summary>Kutu boşken görünen silik yazı.</summary>
    [Category("Onda"), DefaultValue("Etiket ekle…")]
    public string Placeholder { get => _placeholder ?? OndaStrings.Current.TagBoxPlaceholder; set { _placeholder = value; SyncCue(); UpdateInput(); Invalidate(); } }

    /// <summary>true: çipler silinemez, sürüklenemez, yazı girilemez.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            if (_readOnly == value) return;
            _readOnly = value;
            ResetInteraction();
            ClosePopup();
            _lay = null;
            ApplyColors();
            SyncCue();
            UpdateHeight();
            UpdateInput();
            Invalidate();
        }
    }

    /// <summary>true (varsayılan): listede olmayan metin de yeni etiket olabilir ("“xyz” oluştur").</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowCustom { get => _allowCustom; set => _allowCustom = value; }

    /// <summary>true: yeni oluşturulan etiketlere metinden türetilen sabit bir palet rengi verilir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AutoColor { get => _autoColor; set => _autoColor = value; }

    /// <summary>En fazla etiket sayısı (0: sınırsız).</summary>
    [Category("Onda"), DefaultValue(0)]
    public int MaxTags { get => _maxTags; set => _maxTags = Math.Max(0, value); }

    /// <summary>Kutu bu kadar satıra kadar büyür, sonrası dikey kaydırılır.</summary>
    [Category("Onda"), DefaultValue(4)]
    public int MaxLines
    {
        get => _maxLines;
        set { _maxLines = MathX.Clamp(value, 1, 20); UpdateHeight(); UpdateInput(); Invalidate(); }
    }

    /// <summary>Çipleri sürükleyerek sıralamaya izin verir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowReorder { get => _allowReorder; set { _allowReorder = value; if (!value) DragEnd(false); } }

    /// <summary>Öneri listesinde en fazla kaç satır görünsün.</summary>
    [Category("Onda"), DefaultValue(7)]
    public int MaxSuggestionRows { get => _maxSuggestionRows; set => _maxSuggestionRows = MathX.Clamp(value, 1, 20); }

    /// <summary>Çip metnini denetler; false dönenler kırmızı kenarlıkla çizilir (örn. geçersiz e-posta).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, bool>? TagValidator
    {
        get => _validator;
        set { _validator = value; _lay = null; Invalidate(); }
    }

    /// <summary><see cref="TagValidator"/> tarafından reddedilen çip var mı?</summary>
    [Browsable(false)]
    public bool HasInvalidTags
    {
        get
        {
            var v = GetLay(Width).Valid;
            for (int i = 0; i < v.Length; i++) if (!v[i]) return true;
            return false;
        }
    }

    /// <summary>Girilmekte olan (henüz çipe dönmemiş) metin.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string InputText { get => _input.Text; set => _input.Text = value ?? ""; }

    // Metinler (OndaStrings'e taşınacak)

    /// <summary>"Oluştur" satırı; {0} = yazılan metin.</summary>
    [Category("Onda")] [DefaultValue("“{0}” oluştur")]
    public string CreateText { get => _createText ?? OndaStrings.Current.TagBoxCreateFormat; set => _createText = value; }

    /// <summary>Öneri kalmayınca (yeni etiket de yoksa) gösterilen metin.</summary>
    [Category("Onda")] [DefaultValue("Eşleşen etiket yok")]
    public string NoMatchText { get => _noMatchText ?? OndaStrings.Current.TagBoxNoMatch; set => _noMatchText = value; }

    /// <summary>Üst sınıra ulaşılınca ipucu; {0} = <see cref="MaxTags"/>.</summary>
    [Category("Onda")] [DefaultValue("En fazla {0} etiket eklenebilir")]
    public string MaxReachedText { get => _maxText ?? OndaStrings.Current.TagBoxMaxReachedFormat; set => _maxText = value; }

    /// <summary>Silme eylemi adı (erişilebilirlik, ipucu).</summary>
    [Category("Onda")] [DefaultValue("Kaldır")]
    public string RemoveText { get => _removeText ?? OndaStrings.Current.TagBoxRemove; set => _removeText = value; }

    /// <summary>Ekran okuyucu için liste adı.</summary>
    [Category("Onda")] [DefaultValue("Etiketler")]
    public string ListName { get => _listName ?? OndaStrings.Current.TagBoxListName; set => _listName = value; }

    /// <summary>Ekran okuyucu için yazı alanının adı.</summary>
    [Category("Onda")] [DefaultValue("Etiket ekle")]
    public string InputName { get => _inputName ?? OndaStrings.Current.TagBoxInputName; set { _inputName = value; _input.AccessibleName = InputName; } }

    // ---------------- Ekleme / silme ----------------

    int IndexOfText(string text)
    {
        string f = OndaText.Fold(text);
        for (int i = 0; i < _items.Count; i++)
            if (string.Equals(OndaText.Fold(_items[i].Text), f, StringComparison.Ordinal)) return i;
        return -1;
    }

    /// <summary>
    /// Etiket ekler. Boşsa, yineleniyorsa (yineleyen çip kısa süre vurgulanır), <see cref="MaxTags"/> doluysa
    /// ya da <see cref="TagAdding"/> iptal ederse eklenmez (false).
    /// </summary>
    public bool AddTag(string text, Color color = default)
    {
        string s = (text ?? "").Trim();
        if (s.Length == 0) return false;
        int dup = IndexOfText(s);
        if (dup >= 0) { Pulse(dup); return false; }
        if (_maxTags > 0 && _items.Count >= _maxTags) { ShowMaxTip(); return false; }
        var args = new OndaTagAddingEventArgs(s, color);
        TagAdding?.Invoke(this, args);
        if (args.Cancel) return false;
        s = (args.Text ?? "").Trim();
        if (s.Length == 0) return false;
        var tag = new OndaTag(s, args.Color);
        _items.Add(tag);
        return true;
    }

    /// <summary>Metni eşleşen etiketi kaldırır.</summary>
    public bool RemoveTag(string text)
    {
        int i = IndexOfText(text ?? "");
        if (i < 0) return false;
        _items.RemoveAt(i);
        return true;
    }

    /// <summary>Bütün etiketleri siler.</summary>
    public void ClearTags() => _items.Clear();

    /// <summary>Yazı alanına odaklanır.</summary>
    public void FocusInput() { if (!_readOnly) _input.Focus(); }

    void ShowMaxTip()
    {
        if (!IsHandleCreated) return;
        OndaTooltip.Show(this, new Rectangle(0, 0, Width, Height), string.Format(MaxReachedText, _maxTags), null, 0);
    }

    void Pulse(int index)
    {
        if (index < 0 || index >= _items.Count) return;
        _items[index].PulseStart = Environment.TickCount;
        EnsureVisible(GetLay(Width).Chips[index]);
        Kick();
    }

    Color AutoColorFor(string text)
    {
        if (!_autoColor) return default;
        int h = 17;
        foreach (char ch in OndaText.Fold(text)) h = unchecked(h * 31 + ch);
        return OndaTag.PaletteColor(Math.Abs(h % 1024));
    }

    // ---------------- Yerleşim ----------------

    sealed class Lay
    {
        public int Width;
        public int[] W = Array.Empty<int>();
        public bool[] Valid = Array.Empty<bool>();
        public Rectangle[] Chips = Array.Empty<Rectangle>();
        public Rectangle Input;
        public int ContentH;
    }

    Lay? _lay;

    /// <summary>Sarma sonucu: çip konumları, yazı alanı ve içerik yüksekliği.</summary>
    internal sealed class FlowResult
    {
        public Rectangle[] Chips = Array.Empty<Rectangle>();
        public Rectangle Input;
        public int ContentH;
        public int Rows;
    }

    /// <summary>
    /// Çipleri soldan sağa dizer, sığmayınca alt satıra geçirir; yazı alanı son çipin yanına (en az
    /// <paramref name="inputMin"/> yer kalmadıysa yeni satıra) konur. Saf hesap, testlenebilir.
    /// </summary>
    internal static FlowResult Flow(IReadOnlyList<int> widths, int width, int padX, int padY, int chipH, int gapX, int gapY, int inputMin)
    {
        int limit = Math.Max(padX + 1, width - padX), avail = limit - padX;
        var res = new FlowResult { Chips = new Rectangle[widths.Count] };
        int x = padX, row = 0;
        for (int i = 0; i < widths.Count; i++)
        {
            int w = Math.Min(widths[i], avail);
            if (x > padX && x + w > limit) { row++; x = padX; }
            res.Chips[i] = new Rectangle(x, padY + row * (chipH + gapY), w, chipH);
            x += w + gapX;
        }
        if (widths.Count > 0 && limit - x < inputMin) { row++; x = padX; }
        res.Input = new Rectangle(x, padY + row * (chipH + gapY), Math.Max(1, limit - x), chipH);
        res.Rows = row + 1;
        res.ContentH = padY * 2 + res.Rows * chipH + (res.Rows - 1) * gapY;
        return res;
    }

    int ChipWidth(OndaTag t)
    {
        int left = t.HasColor ? Dpi(10) : Dpi(12);
        int dot = t.HasColor ? Dpi(8) + Dpi(6) : 0;
        int right = _readOnly ? Dpi(12) : Dpi(30);
        int tw = Math.Min(Gfx.Measure(t.Text, OndaTheme.Font).Width, MaxChipText);
        return left + dot + tw + Dpi(2) + right;
    }

    Lay GetLay(int width)
    {
        if (_lay != null && _lay.Width == width) return _lay;
        int n = _items.Count;
        var w = new int[n];
        var valid = new bool[n];
        int avail = Math.Max(Dpi(40), width - PadX * 2);
        for (int i = 0; i < n; i++)
        {
            var t = _items[i];
            w[i] = Math.Min(ChipWidth(t), avail);
            valid[i] = _validator == null || _validator(t.Text);
        }
        var f = Flow(w, width, PadX, PadY, ChipH, GapX, GapY, InputMin);
        _lay = new Lay { Width = width, W = w, Valid = valid, Chips = f.Chips, Input = f.Input, ContentH = f.ContentH };
        return _lay;
    }

    int MaxHeight => PadY * 2 + _maxLines * ChipH + (_maxLines - 1) * GapY;

    int HeightFor(int width) => Math.Max(PadY * 2 + ChipH, Math.Min(GetLay(width).ContentH, MaxHeight));

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (_items == null || _drag != null) { base.SetBoundsCore(x, y, width, height, specified); return; }
        int w = (specified & BoundsSpecified.Width) != 0 ? width : Width;
        base.SetBoundsCore(x, y, width, HeightFor(w), specified);
    }

    protected override void OnResize(EventArgs e)
    {
        _lay = null;
        base.OnResize(e);
        ClampScroll();
        UpdateInput();
    }

    protected override void OnDpiScaleChanged() { _lay = null; UpdateHeight(); UpdateInput(); }

    void UpdateHeight()
    {
        if (_items == null || _drag != null) return;
        int h = HeightFor(Width);
        if (h != Height) Height = h;
        ClampScroll();
    }

    int MaxScroll => Math.Max(0, GetLay(Width).ContentH - Height);

    void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, MaxScroll);

    /// <summary>İçerik koordinatındaki dikdörtgeni görünür alana kaydırır.</summary>
    void EnsureVisible(Rectangle content)
    {
        if (content.Top - _scroll < PadY) _scroll = content.Top - PadY;
        else if (content.Bottom - _scroll > Height - PadY) _scroll = content.Bottom - Height + PadY;
        ClampScroll();
        UpdateInput();
    }

    /// <summary>Çipin ekrandaki (kaydırma ve animasyon sapması dahil) konumu.</summary>
    Rectangle RectOf(int i)
    {
        var lay = GetLay(Width);
        var t = _items[i];
        var r = lay.Chips[i];
        return new Rectangle(r.X + (int)Math.Round(t.OffX), r.Y + (int)Math.Round(t.OffY) - _scroll, r.Width, r.Height);
    }

    // ---------------- Hareket (FLIP, geçişler) ----------------

    sealed class Transient
    {
        public Bitmap Bmp = null!;
        public OndaTag? Tag;        // giren çip (yerleşimden konum alır)
        public RectangleF Rect;     // çıkan çip: içerik koordinatında sabit konum
        public int Start;
        public bool Leaving;
    }

    readonly List<Transient> _trans = new();
    const int TransMs = 170, PulseMs = 520;

    bool CanAnimate => IsHandleCreated && Visible && OndaMotion.On;

    /// <summary>Yapı değişiminden önce çağrılır: sürükleme iptal, vurgu sıfırlanır.</summary>
    internal void BeforeStructureChange() => ResetInteraction();

    /// <summary>Her çipin şu anki görsel konumunu saklar; değişimden sonra eski yerinden yenisine kaysın diye.</summary>
    internal Dictionary<OndaTag, PointF>? FlipBegin(bool force = false)
    {
        if (!force && !CanAnimate) return null;
        var lay = GetLay(Width);
        var d = new Dictionary<OndaTag, PointF>(_items.Count);
        for (int i = 0; i < _items.Count && i < lay.Chips.Length; i++)
        {
            var t = _items[i];
            d[t] = new PointF(lay.Chips[i].X + t.OffX, lay.Chips[i].Y + t.OffY);
        }
        return d;
    }

    void FlipEnd(Dictionary<OndaTag, PointF>? snap)
    {
        _lay = null;
        var lay = GetLay(Width);
        for (int i = 0; i < _items.Count; i++)
        {
            var t = _items[i];
            if (snap != null && snap.TryGetValue(t, out var o)) { t.OffX = o.X - lay.Chips[i].X; t.OffY = o.Y - lay.Chips[i].Y; }
            else t.OffX = t.OffY = 0;
            t.TargX = t.TargY = 0;
        }
    }

    internal void AfterInsert(int index, OndaTag tag, Dictionary<OndaTag, PointF>? snap)
    {
        if (_hi >= index) _hi++;
        FlipEnd(snap);
        if (CanAnimate)
        {
            tag.Hidden = true;
            _trans.Add(new Transient { Bmp = MakeChipBitmap(index), Tag = tag, Start = Environment.TickCount });
        }
        AfterChange(index);
        A11yNotify(AccessibleEvents.Create, index);
    }

    /// <summary>Çıkan çipin hayaletini hazırlar (silinmeden önce).</summary>
    internal void LeaveBegin(int index)
    {
        if (!CanAnimate) return;
        var lay = GetLay(Width);
        var t = _items[index];
        var r = lay.Chips[index];
        _trans.Add(new Transient
        {
            Bmp = MakeChipBitmap(index), Leaving = true, Start = Environment.TickCount,
            Rect = new RectangleF(r.X + t.OffX, r.Y + t.OffY, r.Width, r.Height),
        });
    }

    internal void AfterRemove(int index, Dictionary<OndaTag, PointF>? snap)
    {
        if (_hi == index) _hi = -1; else if (_hi > index) _hi--;
        _hoverIdx = _hoverClose = -1;
        FlipEnd(snap);
        AfterChange(-1);
        A11yNotify(AccessibleEvents.Destroy, index);
    }

    internal void AfterClear()
    {
        _hi = -1;
        _hoverIdx = _hoverClose = -1;
        ClearTransients();
        FlipEnd(null);
        AfterChange(-1);
    }

    void AfterChange(int focusIndex)
    {
        SyncCue();
        UpdateHeight();
        UpdateInput();
        if (focusIndex >= 0&& focusIndex < _items.Count) EnsureVisible(GetLay(Width).Chips[focusIndex]);
        else ClampScroll();
        RefreshSuggestions(false);
        Kick();
        Invalidate();
        TagsChanged?.Invoke(this, EventArgs.Empty);
    }

    void ClearTransients()
    {
        foreach (var t in _trans) { t.Bmp.Dispose(); if (t.Tag != null) t.Tag.Hidden = false; }
        _trans.Clear();
    }

    /// <summary>Animasyonu başlatır; tutamaç yoksa (testler) hepsini bir adımda bitirir.</summary>
    void Kick()
    {
        if (IsHandleCreated) { Animate(); return; }
        SnapAll();
    }

    void SnapAll()
    {
        foreach (var t in _items) { t.OffX = t.TargX; t.OffY = t.TargY; t.PulseStart = -1; }
        ClearTransients();
        if (_settleTag != null) EndSettle();
    }

    bool FocusActive => _input.Focused || IsPopupOpen;

    protected override bool OnAnimate()
    {
        bool more = false;
        int now = Environment.TickCount;

        float ft = FocusActive ? 1f : 0f;
        if (_focusV != ft)
        {
            _focusV = OndaMotion.On ? Animator.Approach(_focusV, ft, 0.14f) : ft;
            if (_focusV != ft) more = true;
        }

        // FLIP: çipler eski yerinden yeni yerine yumuşakça kayar
        bool snap = !OndaMotion.On;
        for (int i = 0; i < _items.Count; i++)
        {
            var t = _items[i];
            float dx = t.TargX - t.OffX, dy = t.TargY - t.OffY;
            if (snap || (Math.Abs(dx) < 0.5f && Math.Abs(dy) < 0.5f)) { t.OffX = t.TargX; t.OffY = t.TargY; }
            else { t.OffX += dx * 0.3f; t.OffY += dy * 0.3f; more = true; }
            if (t.PulseStart >= 0)
            {
                if (now - t.PulseStart >= PulseMs) t.PulseStart = -1; else more = true;
            }
        }

        if (_drag != null)
        {
            if (DragLift(_drag) < 1f) more = true;
            if (EdgeScroll()) more = true;
        }
        if (_settleTag != null)
        {
            if (now - _settleStart >= SettleMs) EndSettle(); else more = true;
        }

        for (int i = _trans.Count - 1; i >= 0; i--)
        {
            var tr = _trans[i];
            if (now - tr.Start >= TransMs)
            {
                tr.Bmp.Dispose();
                if (tr.Tag != null) tr.Tag.Hidden = false;
                _trans.RemoveAt(i);
            }
            else more = true;
        }
        return more;
    }

    // ---------------- Yazı alanı yerleşimi ----------------

    void UpdateInput()
    {
        if (_items == null) return;
        var lay = GetLay(Width);
        var r = _drag != null ? _drag.InputRect : lay.Input;
        int h = _input.Height;
        _input.Visible = !_readOnly;
        int x = r.X, w = r.Width - Dpi(2);
        if (PaintsCue)
        {
            // odaksızken ipucunu kendimiz çizeriz; yazı kutusu ipucunun sağına kayar
            int shift = Math.Min(Gfx.Measure(Placeholder, OndaTheme.Font).Width + Dpi(10), Math.Max(0, r.Width - Dpi(48)));
            x += shift; w -= shift;
        }
        _input.SetBounds(x, r.Y + (r.Height - h) / 2 - _scroll + Dpi(1), Math.Max(Dpi(4), w), h);
    }

    /// <summary>Boş ve odaksız kutuda ipucu bizim tarafımızdan çizilir (odaktayken kutunun kendi ipucu görünür).</summary>
    bool PaintsCue => _items.Count == 0 && !_readOnly && _input.Text.Length == 0 && !_input.Focused;

    void ApplyColors()
    {
        var c = C;
        _input.BackColor = _readOnly || !Enabled ? c.SurfaceAlt : c.Surface;
        _input.ForeColor = c.Text;
    }

    Color BoxFill => _readOnly || !Enabled ? C.SurfaceAlt : C.Surface;

    protected override void OnThemeChanged() => ApplyColors();

    protected override void OnEnabledChanged(EventArgs e)
    {
        _input.Enabled = Enabled;
        ApplyColors();
        base.OnEnabledChanged(e);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var lay = GetLay(Width);
        float rad = Dpi((float)OndaTheme.Radius);
        var box = new RectangleF(0, 0, Width, Height);
        Gfx.FillRound(g, BoxFill, box, rad);

        var state = g.Save();
        g.SetClip(new Rectangle(1, 1, Math.Max(1, Width - 2), Math.Max(1, Height - 2)));
        int now = Environment.TickCount;
        for (int i = 0; i < _items.Count; i++)
        {
            var t = _items[i];
            if (t.Hidden || (_drag != null && _drag.Index == i)) continue;
            var r = RectOf(i);
            if (r.Bottom < 0 || r.Top > Height) continue;
            float pulse = t.PulseStart >= 0 ? MathX.Clamp((now - t.PulseStart) / (float)PulseMs, 0f, 1f) : -1f;
            PaintChip(g, t, r, lay.Valid[i], i == _hoverIdx && _drag == null, i == _hoverClose && _drag == null, i == _hi && _input.Focused, pulse, false);
        }

        if ((_readOnly && _items.Count == 0) || PaintsCue)
        {
            var ir = lay.Input;
            Gfx.Text(g, Placeholder, OndaTheme.Font, new Rectangle(ir.X + Dpi(3), ir.Y - _scroll, Math.Max(10, ir.Width - Dpi(3)), ir.Height), c.TextMuted);
        }

        PaintDragOverlay(g);
        PaintTransients(g);
        g.Restore(state);

        PaintScrollBar(g);

        // kenarlık + odak halkası (InputBase ile aynı dil)
        var border = ColorX.Blend(ColorX.Blend(c.Border, c.BorderStrong, HoverT), c.Primary, _focusV);
        Gfx.DrawRound(g, border, box, rad, Dpi(1f + 0.6f * _focusV));
        if (_focusV > 0.01f)
        {
            var halo = RectangleF.Inflate(box, -Dpi(1.2f), -Dpi(1.2f));
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, (int)(60 * _focusV)), halo, Math.Max(1f, rad - Dpi(1.2f)), Dpi(3f * _focusV));
        }
        PaintFindMark(g);
    }

    RectangleF CloseRectOf(Rectangle r)
        => new(r.Right - Dpi(4) - Dpi(18), r.Y + (r.Height - Dpi(18)) / 2f, Dpi(18), Dpi(18));

    /// <summary>Tek çipi çizer. ghost: ölçekli/saydam bitmap'e çiziliyor (yazı GDI+ ile).</summary>
    void PaintChip(Graphics g, OndaTag t, Rectangle r, bool valid, bool hover, bool hoverClose, bool hilite, float pulse, bool ghost)
    {
        var c = C;
        void Txt(string s, Font f, Rectangle rc, Color col, TextFormatFlags fl)
        {
            if (ghost) OndaDragGhost.Text(g, s, f, rc, col, fl); else Gfx.Text(g, s, f, rc, col, fl);
        }

        float rad = r.Height / 2f;
        bool dim = !Enabled;
        Color tone = t.HasColor ? ColorX.Readable(t.Color) : c.TextMuted;
        Color fill, line, text = c.Text;
        if (!valid)
        {
            fill = ColorX.Alpha(c.Danger, hover ? 40 : 28);
            line = ColorX.Alpha(c.Danger, 190);
            text = ColorX.Readable(c.Danger);
        }
        else if (t.HasColor)
        {
            fill = ColorX.Blend(BoxFill, tone, hover ? 0.24f : 0.16f);
            line = ColorX.Alpha(tone, hover ? 130 : 80);
        }
        else
        {
            fill = ColorX.Blend(BoxFill, c.Text, hover ? 0.10f : 0.06f);
            line = ColorX.Blend(c.Border, c.BorderStrong, hover ? 0.7f : 0.3f);
        }
        if (dim) { fill = ColorX.Alpha(fill, 140); text = c.TextMuted; }

        var rf = new RectangleF(r.X, r.Y, r.Width, r.Height);
        Gfx.FillRound(g, fill, rf, rad);
        Gfx.DrawRound(g, line, rf, rad, Dpi(1f));
        if (hilite)
        {
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 34), rf, rad);
            Gfx.DrawRound(g, c.Primary, rf, rad, Dpi(1.6f));
        }
        if (pulse >= 0f)
        {
            float k = 1f - OndaMotion.EaseOut(pulse);
            Gfx.FillRound(g, ColorX.Alpha(c.Warning, (int)(70 * k)), rf, rad);
            Gfx.DrawRound(g, ColorX.Alpha(c.Warning, (int)(240 * k)), RectangleF.Inflate(rf, Dpi(1.5f) * k, Dpi(1.5f) * k), rad + Dpi(1.5f), Dpi(1.8f));
        }

        int x = r.X + (t.HasColor ? Dpi(10) : Dpi(12));
        if (t.HasColor)
        {
            float d = Dpi(8f);
            using var br = new SolidBrush(dim ? ColorX.Alpha(tone, 120) : tone);
            g.FillEllipse(br, x, r.Y + (r.Height - d) / 2f, d, d);
            x += Dpi(8) + Dpi(6);
        }
        int right = _readOnly ? Dpi(12) : Dpi(30);
        int tw = Math.Max(Dpi(10), r.Right - x - right + Dpi(2));
        Txt(t.Text, OndaTheme.Font, new Rectangle(x, r.Y, tw, r.Height), text, Gfx.Left);

        if (!_readOnly)
        {
            var cr = CloseRectOf(r);
            if (hoverClose) Gfx.FillRound(g, ColorX.Alpha(c.Danger, 44), cr, cr.Width / 2f);
            Txt("", OndaTheme.IconFontSmall, Rectangle.Round(cr), hoverClose ? ColorX.Readable(c.Danger) : hover || hilite ? c.Text : c.TextMuted, Gfx.Center);
        }
    }

    Bitmap MakeChipBitmap(int index)
    {
        var t = _items[index];
        var lay = GetLay(Width);
        int w = lay.Chips[index].Width, h = ChipH;
        bool valid = lay.Valid[index];
        return OndaDragGhost.Make(w, h, DeviceDpi, g => PaintChip(g, t, new Rectangle(0, 0, w, h), valid, false, false, false, -1f, true));
    }

    void PaintTransients(Graphics g)
    {
        if (_trans.Count == 0) return;
        var lay = GetLay(Width);
        int now = Environment.TickCount;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        foreach (var tr in _trans)
        {
            float p = OndaMotion.EaseOut((now - tr.Start) / (float)TransMs);
            RectangleF r;
            if (tr.Leaving) r = new RectangleF(tr.Rect.X, tr.Rect.Y - _scroll, tr.Rect.Width, tr.Rect.Height);
            else
            {
                int i = tr.Tag == null ? -1 : _items.IndexOf(tr.Tag);
                if (i < 0 || i >= lay.Chips.Length) continue;
                r = RectOf(i);
            }
            float alpha = tr.Leaving ? 1f - p : p;
            float s = tr.Leaving ? 1f - 0.12f * p : 0.88f + 0.12f * p;
            float w = r.Width * s, h = r.Height * s;
            var dest = new RectangleF(r.X + (r.Width - w) / 2f, r.Y + (r.Height - h) / 2f, w, h);
            using var ia = new ImageAttributes();
            ia.SetColorMatrix(new ColorMatrix { Matrix33 = MathX.Clamp(alpha, 0f, 1f) }, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(tr.Bmp, Rectangle.Round(dest), 0, 0, tr.Bmp.Width, tr.Bmp.Height, GraphicsUnit.Pixel, ia);
        }
    }

    void PaintScrollBar(Graphics g)
    {
        int max = MaxScroll;
        if (max <= 0) return;
        int content = max + Height;
        float trackH = Height - Dpi(12f);
        float thumbH = Math.Max(Dpi(24f), trackH * Height / content);
        float y = Dpi(6f) + (trackH - thumbH) * (_scroll / (float)max);
        Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, IsHover ? 150 : 90), new RectangleF(Width - Dpi(6f), y, Dpi(3f), thumbH), Dpi(1.5f));
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => ListName;

    string? IOndaAccessible.A11yValue
    {
        get
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _items.Count; i++) { if (i > 0) sb.Append(", "); sb.Append(_items[i].Text); }
            return sb.ToString();
        }
    }

    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => _readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => _items.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var t = _items[i];
        var r = RectOf(i);
        var st = AccessibleStates.Selectable | AccessibleStates.Focusable | (i == _hi ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None);
        return new(t.Text, AccessibleRole.ListItem, st, r, null, _readOnly ? null : RemoveText);
    }

    void IOndaAccessible.A11yChildAction(int i) { if (!_readOnly && i >= 0 && i < _items.Count) _items.RemoveAt(i); }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClosePopup();
            DisposePopup();
            _drag?.Ghost?.Dispose();
            _settleBmp?.Dispose();
            ClearTransients();
        }
        base.Dispose(disposing);
    }

    // ---------------- IList<string> görünümü ----------------

    sealed class TagTextList(OndaTagBox o) : IList<string>
    {
        OndaTagCollection I => o._items;

        public string this[int index]
        {
            get => I[index].Text;
            set { var old = I[index]; I[index] = new OndaTag(value, old.Color) { Tag = old.Tag }; }
        }

        public int Count => I.Count;
        public bool IsReadOnly => false;
        public void Add(string item) => o.AddTag(item);
        public void Clear() => I.Clear();
        public bool Contains(string item) => IndexOf(item) >= 0;
        public void CopyTo(string[] array, int arrayIndex) { for (int i = 0; i < I.Count; i++) array[arrayIndex + i] = I[i].Text; }
        public IEnumerator<string> GetEnumerator() { for (int i = 0; i < I.Count; i++) yield return I[i].Text; }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public int IndexOf(string item) => o.IndexOfText(item ?? "");
        public void Insert(int index, string item) => I.Insert(index, new OndaTag(item));
        public bool Remove(string item) { int i = IndexOf(item); if (i < 0) return false; I.RemoveAt(i); return true; }
        public void RemoveAt(int index) => I.RemoveAt(index);
    }
}
