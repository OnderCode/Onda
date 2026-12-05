using System.ComponentModel;

namespace Onda;

/// <summary>Adres kutusunun yerleşimi.</summary>
public enum OndaAddressLayout
{
    /// <summary>Tek sütun: her alan kendi satırında, tam genişlikte.</summary>
    Stacked,
    /// <summary>İki sütun: il | ilçe, mahalle | posta kodu, altta adres satırı. Dar alanda tek sütuna düşer.</summary>
    Compact,
    /// <summary>İl ve ilçe tek satırda yan yana; diğer alanlar altında tek sütun.</summary>
    Inline,
}

/// <summary>
/// Türkiye adres girişi: il (aramalı), ilçe (ile göre dolar), mahalle/semt, adres satırı ve posta kodu.
/// Posta kodu seçili ille tutarlı olmalıdır; il boşken posta kodu girilirse il kendiliğinden seçilir.
/// İç alanlar <see cref="OndaInputBase"/> olduğu için <see cref="OndaValidate.All(Control)"/> hepsini doğrular.
/// </summary>
[ToolboxItem(true), DefaultEvent("AddressChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaAddressPicker))]
public class OndaAddressPicker : OndaControl
{
    readonly AddressLookup _province = new() { ShowClearButton = true };
    readonly AddressLookup _district = new() { ShowClearButton = true };
    readonly AddressLookup _neighborhood = new() { ShowClearButton = true, FreeText = true };
    readonly OndaTextBox _line = new() { MaxLength = 200 };
    readonly PostalBox _postal = new();

    OndaAddressLayout _layout = OndaAddressLayout.Stacked;
    bool _showNeighborhood = true, _showPostal = true, _required, _readOnly;
    int _updating;
    readonly bool _ready;

    /// <summary>Adres herhangi bir alanda değişince.</summary>
    public event EventHandler? AddressChanged;

    /// <summary>Adres kutusunu oluşturur.</summary>
    public OndaAddressPicker()
    {
        TabStop = false;
        AccessibleRole = AccessibleRole.Grouping;

        _province.DataSource = ProvinceNames();
        _province.Resolve = t => OndaTurkey.FindProvince(t)?.Name;
        _province.SelectedValueChanged += (_, _) => { if (_updating == 0) SetProvince(OndaTurkey.FindProvince(_province.SelectedItem as string), true); };

        _district.Resolve = t => OndaTurkey.FindDistrict(CurrentProvinceCode ?? 0, t);
        _district.SelectedValueChanged += (_, _) => Changed();

        _neighborhood.Resolve = t => FindSuggestion(t);
        _neighborhood.InputEntered += RefreshSuggestions;
        _neighborhood.TextChanged += (_, _) => Changed();

        _line.TextChanged += (_, _) => Changed();
        _postal.CurrentProvince = () => OndaTurkey.FindProvince(_province.SelectedItem as string);
        _postal.TextChanged += (_, _) => OnPostalTextChanged();

        ApplyTexts();
        Controls.AddRange(new Control[] { _province, _district, _neighborhood, _line, _postal });
        SetDistrictSource(null);
        Size = new Size(Dpi(360), Dpi(80));
        _ready = true;
        Relayout();
    }

    static List<string> ProvinceNames()
    {
        var l = new List<string>(81);
        foreach (var p in OndaTurkey.Provinces) l.Add(p.Name);
        return l;
    }

    void ApplyTexts()
    {
        var s = OndaStrings.Current;
        _province.Label = s.AddressProvince; _province.Placeholder = s.AddressProvincePlaceholder;
        _district.Label = s.AddressDistrict; _district.Placeholder = s.AddressDistrictPlaceholder;
        _neighborhood.Label = s.AddressNeighborhood; _neighborhood.Placeholder = s.AddressNeighborhoodPlaceholder;
        _line.Label = s.AddressLine; _line.Placeholder = s.AddressLinePlaceholder;
        _postal.Label = s.AddressPostalCode; _postal.Placeholder = s.AddressPostalPlaceholder;
    }

    // ---------------- Özellikler ----------------

    /// <summary>İl adı. Listede olmayan değer il alanını boşaltır; il değişince ilçe temizlenir.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Province
    {
        get => _province.SelectedItem as string ?? "";
        set => SetProvince(OndaTurkey.FindProvince(value), true);
    }

    /// <summary>İlçe adı. Seçili ilin ilçesi değilse yok sayılır.</summary>
    [Category("Onda"), DefaultValue("")]
    public string District
    {
        get => _district.SelectedItem as string ?? "";
        set
        {
            string? d = CurrentProvinceCode is int c ? OndaTurkey.FindDistrict(c, value) : null;
            if (d == (_district.SelectedItem as string)) return;
            _district.SelectedItem = d;
        }
    }

    /// <summary>Mahalle ya da semt (serbest metin).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Neighborhood
    {
        get => _neighborhood.Text.Trim();
        set => _neighborhood.SelectedItem = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>Cadde, sokak, bina ve daire numarası.</summary>
    [Category("Onda"), DefaultValue("")]
    public string AddressLine
    {
        get => _line.Text.Trim();
        set => _line.Text = value ?? "";
    }

    /// <summary>5 haneli posta kodu.</summary>
    [Category("Onda"), DefaultValue("")]
    public string PostalCode
    {
        get => _postal.Text.Trim();
        set => _postal.Text = value ?? "";
    }

    /// <summary>Bütün alanların değeri tek nesne olarak; atanınca alanlar topluca güncellenir (<see cref="AddressChanged"/> bir kez).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaAddress Value
    {
        get => new OndaAddress { Province = Province, District = District, Neighborhood = Neighborhood, AddressLine = AddressLine, PostalCode = PostalCode };
        set
        {
            value ??= new OndaAddress();
            _updating++;
            try
            {
                SetProvince(OndaTurkey.FindProvince(value.Province), true, raise: false);
                District = value.District;
                Neighborhood = value.Neighborhood;
                AddressLine = value.AddressLine;
                PostalCode = value.PostalCode;
                if (_province.SelectedItem == null && OndaTurkey.IsValidPostalCode(PostalCode))
                    SetProvince(OndaTurkey.ProvinceFromPostalCode(PostalCode), false, raise: false);
            }
            finally { _updating--; }
            Changed();
        }
    }

    /// <summary>Zorunlu: il ve ilçe boş bırakılamaz (başlıkta kırmızı yıldız).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Required
    {
        get => _required;
        set { _required = value; _province.Required = value; _district.Required = value; }
    }

    /// <summary>Mahalle/semt alanı görünsün mü.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowNeighborhood
    {
        get => _showNeighborhood;
        set { if (_showNeighborhood == value) return; _showNeighborhood = value; _neighborhood.Enabled = value; Relayout(); }
    }

    /// <summary>Posta kodu alanı görünsün mü.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowPostalCode
    {
        get => _showPostal;
        set { if (_showPostal == value) return; _showPostal = value; _postal.Enabled = value; Relayout(); }
    }

    /// <summary>Alanların yerleşimi.</summary>
    [Category("Onda"), DefaultValue(OndaAddressLayout.Stacked)]
    public OndaAddressLayout AddressLayout
    {
        get => _layout;
        set { if (_layout == value) return; _layout = value; Relayout(); }
    }

    /// <summary>Yalnız gösterim: alanlar değiştirilemez.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            _province.ReadOnly = _district.ReadOnly = _neighborhood.ReadOnly = _line.ReadOnly = _postal.ReadOnly = value;
        }
    }

    /// <summary>
    /// Mahalle önerileri: (il, ilçe) verilince o ilçenin mahalle adlarını döndürür. Boşsa mahalle serbest metindir.
    /// Alana odaklanınca çağrılır; listede olmayan yazı da kabul edilir.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, string, IEnumerable<string>>? NeighborhoodProvider { get; set; }

    /// <summary>Seçili ilin plaka kodu; il yoksa null.</summary>
    [Browsable(false)]
    public int? ProvinceCode => CurrentProvinceCode;

    int? CurrentProvinceCode => OndaTurkey.FindProvince(_province.SelectedItem as string)?.Code;

    // ---------------- Mantık ----------------

    void Changed()
    {
        if (_updating == 0) AddressChanged?.Invoke(this, EventArgs.Empty);
    }

    void SetDistrictSource(OndaProvince? p)
    {
        var list = new List<string>();
        if (p != null) list.AddRange(OndaTurkey.Districts(p.Code));
        _district.DataSource = list;
        _district.Enabled = p != null;
        _district.Placeholder = p == null ? OndaStrings.Current.AddressDistrictFirst : OndaStrings.Current.AddressDistrictPlaceholder;
    }

    void SetProvince(OndaProvince? p, bool clearDistrict, bool raise = true)
    {
        string? name = p?.Name;
        bool sameProvince = name == (_province.SelectedItem as string);
        _updating++;
        try
        {
            if (!sameProvince && clearDistrict) _district.SelectedItem = null;
            _province.SelectedItem = name;
            if (!sameProvince || _district.Enabled != (p != null)) SetDistrictSource(p);
            if (!sameProvince) _neighborhood.Suggestions = null;
        }
        finally { _updating--; }

        if (!sameProvince)
        {
            // posta kodu yeni ille uyuşuyor mu: doluysa yeniden doğrula, yarımsa hatayı temizle
            if (_postal.Text.Trim().Length == 5) _postal.ValidateInput();
            else if (_postal.HasError) _postal.SetError(null);
        }
        if (raise && !sameProvince) Changed();
    }

    void OnPostalTextChanged()
    {
        if (_updating == 0 && _province.SelectedItem == null)
        {
            string t = _postal.Text.Trim();
            if (t.Length == 5)
            {
                var p = OndaTurkey.ProvinceFromPostalCode(t);
                if (p != null) { SetProvince(p, false, raise: false); }
            }
        }
        Changed();
    }

    void RefreshSuggestions()
    {
        var provider = NeighborhoodProvider;
        string prov = Province, dist = District;
        if (provider == null || prov.Length == 0)
        {
            _neighborhood.Suggestions = null;
            return;
        }
        List<string>? list = null;
        try
        {
            var src = provider(prov, dist);
            if (src != null) list = src.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList();
        }
        catch (Exception) { list = null; } // sağlayıcının hatası giriş kutusunu bozmasın
        _neighborhood.Suggestions = list;
    }

    string? FindSuggestion(string text)
    {
        string f = OndaText.Fold(text).Trim();
        foreach (var s in _neighborhood.Suggestions ?? new List<string>())
            if (OndaText.Fold(s) == f) return s;
        return null;
    }

    // ---------------- Yerleşim ----------------

    internal enum Field { Province, District, Neighborhood, Line, Postal }

    internal readonly struct Slot
    {
        public Slot(Field field, Rectangle bounds) { Field = field; Bounds = bounds; }
        public Field Field { get; }
        public Rectangle Bounds { get; }
    }

    /// <summary>
    /// Alanların yerleşimi (görsel sıra = Tab sırası) ve gereken yükseklik. Piksel cinsinden, arayüzsüz.
    /// İki sütunlu düzenler <paramref name="minColW"/>'den dar kalırsa tek sütuna düşer.
    /// </summary>
    internal static (Slot[] Slots, int Height) Arrange(OndaAddressLayout layout, int width, int rowH, int gapX, int gapY, int minColW, bool neighborhood, bool postal)
    {
        width = Math.Max(1, width);
        bool canPair = layout != OndaAddressLayout.Stacked && width >= 2 * minColW + gapX;
        int colW = (width - gapX) / 2, x2 = colW + gapX, w2 = width - x2;
        var rows = new List<(Field F, int X, int W)[]>();

        (Field, int, int) Full(Field f) => (f, 0, width);
        (Field, int, int) Left(Field f) => (f, 0, colW);
        (Field, int, int) Right(Field f) => (f, x2, w2);

        if (!canPair)
        {
            rows.Add(new[] { Full(Field.Province) });
            rows.Add(new[] { Full(Field.District) });
            if (neighborhood) rows.Add(new[] { Full(Field.Neighborhood) });
            rows.Add(new[] { Full(Field.Line) });
            if (postal) rows.Add(new[] { Full(Field.Postal) });
        }
        else if (layout == OndaAddressLayout.Compact)
        {
            rows.Add(new[] { Left(Field.Province), Right(Field.District) });
            if (neighborhood && postal) rows.Add(new[] { Left(Field.Neighborhood), Right(Field.Postal) });
            else if (neighborhood) rows.Add(new[] { Full(Field.Neighborhood) });
            else if (postal) rows.Add(new[] { Full(Field.Postal) });
            rows.Add(new[] { Full(Field.Line) });
        }
        else // Inline
        {
            rows.Add(new[] { Left(Field.Province), Right(Field.District) });
            if (neighborhood) rows.Add(new[] { Full(Field.Neighborhood) });
            rows.Add(new[] { Full(Field.Line) });
            if (postal) rows.Add(new[] { Left(Field.Postal) });
        }

        var slots = new List<Slot>();
        for (int r = 0; r < rows.Count; r++)
            foreach (var (f, x, w) in rows[r])
                slots.Add(new Slot(f, new Rectangle(x, r * (rowH + gapY), w, rowH)));
        int height = rows.Count * rowH + (rows.Count - 1) * gapY;
        return (slots.ToArray(), height);
    }

    Control ControlOf(Field f) => f switch
    {
        Field.Province => _province,
        Field.District => _district,
        Field.Neighborhood => _neighborhood,
        Field.Line => _line,
        _ => _postal,
    };

    (Slot[] Slots, int Height) Plan(int width)
        => Arrange(_layout, width, _province.Height, Dpi(14), Dpi(12), Dpi(170), _showNeighborhood, _showPostal);

    /// <summary>Yüksekliği yeniden hesaplar ve alanları dizer.</summary>
    void Relayout()
    {
        if (!_ready) return;
        Height = 0; // SetBoundsCore içeriğe göre ayarlar
        ApplyLayout();
    }

    void ApplyLayout()
    {
        if (!_ready || Width <= 0) return;
        var (slots, _) = Plan(Width);
        _neighborhood.Visible = _showNeighborhood;
        _postal.Visible = _showPostal;
        int tab = 0;
        SuspendLayout();
        foreach (var s in slots)
        {
            var c = ControlOf(s.Field);
            c.SetBounds(s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height);
            c.TabIndex = tab++;
        }
        ResumeLayout(false);
    }

    /// <inheritdoc />
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if (!_ready) { base.SetBoundsCore(x, y, width, height, specified); return; }
        base.SetBoundsCore(x, y, width, Plan(width).Height, specified);
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e) { ApplyLayout(); base.OnResize(e); }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged() => Relayout();

    // ---------------- İç denetimler ----------------

    /// <summary>Aramalı liste; serbest metin kipinde (mahalle) listede olmayan yazı da kalır. Yazılan il/ilçe katlamayla (istanbul → İstanbul) çözülür.</summary>
    sealed class AddressLookup : OndaLookup
    {
        List<string>? _suggestions;

        public Func<string, object?>? Resolve;
        public bool FreeText;
        public event Action? InputEntered;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<string>? Suggestions
        {
            get => _suggestions;
            set
            {
                bool had = HasSuggestions;
                _suggestions = value;
                DataSource = value ?? new List<string>();
                if (had != HasSuggestions) { LayoutInput(); Invalidate(); }
            }
        }

        bool HasSuggestions => _suggestions is { Count: > 0 };

        protected override int DropButtonWidth => FreeText && !HasSuggestions ? 0 : base.DropButtonWidth;
        protected override bool IsEmpty => FreeText ? Text.Trim().Length == 0 : base.IsEmpty;

        protected override void OnInputEnter()
        {
            InputEntered?.Invoke();
            base.OnInputEnter();
        }

        protected override void OnInputTextChanged()
        {
            if (FreeText && !HasSuggestions) return; // öneri yoksa liste açılmaz
            base.OnInputTextChanged();
        }

        protected override void OnInputKeyDown(KeyEventArgs e)
        {
            if (FreeText && !HasSuggestions && (e.KeyCode == Keys.F4 || e.KeyCode == Keys.Down)) return;
            base.OnInputKeyDown(e);
        }

        protected override void OnInputLeave()
        {
            string t = Text.Trim();
            if (FreeText)
            {
                // yazılan metin olduğu gibi kalır; öneriyle eşleşiyorsa öneri yazımı alınır
                SelectedItem = t.Length == 0 ? null : (Resolve?.Invoke(t) ?? t);
            }
            else if (t.Length > 0 && t != DisplayOf(SelectedItem) && Resolve?.Invoke(t) is { } hit)
            {
                SelectedItem = hit;
            }
            base.OnInputLeave();
        }
    }

    /// <summary>Yalnız rakam kabul eden, il ile tutarlılığı denetleyen posta kodu kutusu.</summary>
    sealed class PostalBox : OndaTextBox
    {
        public Func<OndaProvince?>? CurrentProvince;

        public PostalBox()
        {
            MaxLength = 5;
            ShowClearButton = true;
        }

        protected override void OnInputKeyPress(KeyPressEventArgs e)
        {
            char ch = e.KeyChar;
            if (char.IsControl(ch)) return;
            if (ch < '0' || ch > '9') { e.Handled = true; System.Media.SystemSounds.Beep.Play(); }
        }

        protected override string? GetError(string t)
        {
            if (!OndaTurkey.IsValidPostalCode(t)) return OndaStrings.Current.AddressPostalInvalid;
            var p = CurrentProvince?.Invoke();
            if (p != null && !OndaTurkey.IsValidPostalCode(t, p.Code))
                return string.Format(OndaFormat.Tr, OndaStrings.Current.AddressPostalMismatchFormat, p.Name);
            return null;
        }

        protected override void OnInputLeave()
        {
            // yapıştırılan boşluk/tire gibi rakam dışı karakterleri at
            var digits = new System.Text.StringBuilder(5);
            foreach (char c in Input.Text) if (c >= '0' && c <= '9') digits.Append(c);
            if (digits.Length > 0 && digits.ToString() != Input.Text.Trim()) Input.Text = digits.ToString();
            base.OnInputLeave();
        }
    }
}
