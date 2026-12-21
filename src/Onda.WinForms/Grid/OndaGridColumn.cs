using System.ComponentModel;

namespace Onda;

/// <summary>OndaGrid kolonunun veri türü; gösterim ve hizayı belirler.</summary>
public enum OndaColumnKind
{
    /// <summary>Düz metin.</summary>
    Text,
    /// <summary>Sayı: sağa yaslı, binlik ayraçlı.</summary>
    Number,
    /// <summary>Tutar: sağa yaslı, iki ondalık ve para birimi simgesi.</summary>
    Money,
    /// <summary>Tarih (saat varsa saatiyle).</summary>
    Date,
    /// <summary>Onay kutusu (bool); ortalı, tek tıkla değişir.</summary>
    Check,
    /// <summary>Renkli rozet olarak çizilen metin.</summary>
    Badge,
    /// <summary>İlerleme çubuğu (değer 0 ile ProgressMax arasında).</summary>
    Progress,
}

/// <summary>OndaGrid kolonu. Tasarımcıda grid'in "Columns" özelliğinden ya da akıllı etiketten düzenlenir.</summary>
[TypeConverter(typeof(Onda.Design.OndaGridColumnConverter))]
public sealed class OndaGridColumn
{
    /// <summary>Boş kolon (tasarımcı ve kolon düzenleyicisi için).</summary>
    public OndaGridColumn() { }

    public OndaGridColumn(string field, string caption, int width = 120, OndaColumnKind kind = OndaColumnKind.Text)
    {
        Field = field; Caption = caption; Width = width; Kind = kind;
    }

    /// <summary>Bağlanan özellik/kolon adı. Boşsa satırın kendisi (string listeleri için).</summary>
    [Category("Veri"), DefaultValue("")] public string Field { get; set; } = "";
    /// <summary>Kolon başlığında görünen yazı.</summary>
    [Category("Görünüm"), DefaultValue(""), Localizable(true)] public string Caption { get; set; } = "";
    /// <summary>Kolon genişliği (piksel).</summary>
    [Category("Görünüm"), DefaultValue(120)] public int Width { get; set; } = 120;
    /// <summary>Kolonun sürüklenerek daraltılabileceği en küçük genişlik (piksel).</summary>
    [Category("Görünüm"), DefaultValue(48)] public int MinWidth { get; set; } = 48;
    /// <summary>Kolon, grid genişledikçe artan alanı doldurur (birden çok Fill kolonu eşit paylaşır). Width bu durumda en küçük genişliktir.</summary>
    [Category("Görünüm"), DefaultValue(false)] public bool Fill { get; set; }
    /// <summary>Bant başlığı: yan yana duran ve aynı bandı taşıyan kolonların üstünde ortak bir başlık çizilir ("Adres" → İl, İlçe). Boşsa kolon bantsızdır.</summary>
    [Category("Görünüm"), DefaultValue(""), Localizable(true)] public string Band { get; set; } = "";
    /// <summary>
    /// Alt alta aynı metni taşıyan hücreleri tek hücre gibi gösterir. Soldaki birleşik kolonların sınırını aşmaz
    /// (iki ayrı ildeki "Merkez" ilçesi birleşmez). Sunucu kipinde ve ok/tutamak taşıyan ilk kolonda etkisizdir.
    /// </summary>
    [Category("Görünüm"), DefaultValue(false)] public bool MergeCells { get; set; }
    /// <summary>Kolonun veri türü; gösterimi ve hizayı belirler.</summary>
    [Category("Veri"), DefaultValue(OndaColumnKind.Text)] public OndaColumnKind Kind { get; set; }
    /// <summary>.NET biçim dizesi. Örn: "N2", "dd.MM.yyyy", "P0".</summary>
    [Category("Görünüm"), DefaultValue(null)] public string? Format { get; set; }
    /// <summary>Hücre yazısının hizası; boşsa kolon türüne göre belirlenir (sayılar sağa, onay kutusu ortaya).</summary>
    [Category("Görünüm"), DefaultValue(null)] public HorizontalAlignment? Align { get; set; }
    /// <summary>Kolon görünür mü.</summary>
    [Category("Görünüm"), DefaultValue(true)] public bool Visible { get; set; } = true;
    /// <summary>Alt satırda toplamı göster (sayısal kolonlar).</summary>
    [Category("Davranış"), DefaultValue(false)] public bool ShowTotal { get; set; }
    /// <summary>Başlığa tıklayınca kolona göre sıralanabilir.</summary>
    [Category("Davranış"), DefaultValue(true)] public bool Sortable { get; set; } = true;
    /// <summary>Kolonun filtre satırında filtre yazılabilir.</summary>
    [Category("Davranış"), DefaultValue(true)] public bool Filterable { get; set; } = true;
    /// <summary>Grid düzenlenebilirken (AllowEdit) bu kolon kilitli kalsın.</summary>
    [Category("Davranış"), DefaultValue(false)] public bool ReadOnly { get; set; }
    /// <summary>Filtre satırındaki metin. Sayısal kolonlarda &gt;1000, &lt;=50, =0 gibi ifadeler de çalışır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string FilterText { get; set; } = "";
    /// <summary>Badge kolonunda değere göre renk.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Func<object?, Color>? BadgeColor { get; set; }
    /// <summary>Progress kolonunda en büyük değer (varsayılan 100).</summary>
    [Category("Görünüm"), DefaultValue(100d)] public double ProgressMax { get; set; } = 100;
    /// <summary>Progress kolonunda orana (0..1) göre renk.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Func<double, Color>? ProgressColor { get; set; }
    /// <summary>Hücre metnini tamamen özelleştirmek için.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Func<object?, string>? Formatter { get; set; }

    /// <summary>Kolon düzenleyicisinde görünen ad: "Başlık (Alan)".</summary>
    public override string ToString() => Caption.Length > 0 ? (Field.Length > 0 ? $"{Caption} ({Field})" : Caption) : (Field.Length > 0 ? Field : nameof(OndaGridColumn));

    PropertyDescriptor? _prop;

    /// <summary>Kolonun bağlandığı özellik tanımı; değişince derlenmiş okuyucu atılır.</summary>
    internal PropertyDescriptor? Prop
    {
        get => _prop;
        set { if (!ReferenceEquals(_prop, value)) { _prop = value; _getterBuilt = false; _getter = null; _getterType = null; } }
    }

    Func<object, object?>? _getter;
    Type? _getterType;
    bool _getterBuilt;

    /// <summary>
    /// Özelliği derlenmiş bir ifadeyle okur (yansıma yerine); sınıf özelliği değilse (DataRowView, ICustomTypeDescriptor...)
    /// ya da öğe beklenen türde değilse tanım üzerinden okur.
    /// </summary>
    internal object? ReadValue(object item)
    {
        var p = _prop!;
        if (!_getterBuilt) BuildGetter(p);
        if (_getter != null && _getterType!.IsInstanceOfType(item)) return _getter(item);
        return p.GetValue(item);
    }

    void BuildGetter(PropertyDescriptor p)
    {
        _getterBuilt = true;
        try
        {
            // yalnız düz CLR özellikleri: ReflectPropertyDescriptor (DataColumn, özel tanım vb. geri düşer)
            if (p.GetType().Name != "ReflectPropertyDescriptor") return;
            var owner = p.ComponentType;
            if (owner == null || owner.ContainsGenericParameters) return;
            System.Reflection.PropertyInfo? pi;
            try { pi = owner.GetProperty(p.Name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); }
            catch (System.Reflection.AmbiguousMatchException) { return; }
            if (pi == null || !pi.CanRead || pi.GetIndexParameters().Length > 0 || pi.PropertyType.IsByRef || pi.PropertyType.IsPointer) return;
            var get = pi.GetGetMethod();
            if (get == null || get.IsStatic) return;
            var arg = System.Linq.Expressions.Expression.Parameter(typeof(object), "o");
            var call = System.Linq.Expressions.Expression.Property(System.Linq.Expressions.Expression.Convert(arg, owner), pi);
            var body = System.Linq.Expressions.Expression.Convert(call, typeof(object));
            _getter = System.Linq.Expressions.Expression.Lambda<Func<object, object?>>(body, arg).Compile();
            _getterType = owner;
        }
        catch { _getter = null; _getterType = null; }
    }

    internal HorizontalAlignment EffectiveAlign => Align ?? Kind switch
    {
        OndaColumnKind.Number or OndaColumnKind.Money => HorizontalAlignment.Right,
        OndaColumnKind.Check => HorizontalAlignment.Center,
        _ => HorizontalAlignment.Left,
    };

    internal bool IsNumeric => Kind is OndaColumnKind.Number or OndaColumnKind.Money or OndaColumnKind.Progress;
}

public sealed class OndaRowEventArgs(object item, int index) : EventArgs
{
    public object Item { get; } = item;
    public int Index { get; } = index;
}
