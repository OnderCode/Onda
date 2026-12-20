using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Globalization;
using System.Windows.Forms.Design;

namespace Onda.Design;

/// <summary>
/// Onda kontrollerinin akıllı etiketi (sağ üstteki ok). Kontrolün en çok kullanılan özelliklerini bileşenin kendi özelliklerine
/// yönlendirerek gösterir (değişiklikler geri alınabilir ve koda yazılır), ayrıca tasarım önizlemesi ve yerleşim kısayolları sunar.
/// Alt sınıflar (grid, form yerleşimi) kendi öğelerini ekler.
/// </summary>
public class OndaSmartTags : DesignerActionList, ICustomTypeDescriptor
{
    /// <summary>Akıllı etikette gösterilmeye aday özellikler, gösterim sırasıyla. Bileşende olmayanlar atlanır.</summary>
    internal static readonly string[] Candidates =
    {
        "Text", "Label", "Placeholder", "PlaceholderText", "HelperText", "Title", "Subtitle", "Description",
        "Kind", "Variant", "Shape", "Icon", "Badge", "Shortcut", "Checked", "Mask", "Multiline",
        "Minimum", "Maximum", "DecimalPlaces", "Format", "Required", "ReadOnly",
    };

    const int MaxForwarded = 9;

    readonly List<PropertyDescriptor> _forwarded = new();

    /// <summary>Bileşen için akıllı etiket listesi oluşturur.</summary>
    public OndaSmartTags(IComponent component) : base(component)
    {
        var props = TypeDescriptor.GetProperties(component);
        foreach (var name in ForwardedNames())
        {
            if (_forwarded.Count >= MaxForwarded) break;
            var p = props[name];
            if (p == null || !p.IsBrowsable || p.IsReadOnly || _forwarded.Any(f => f.Name == p.Name)) continue;
            if (!HasPublicSetter(p)) continue;
            _forwarded.Add(p);
        }
    }

    // Akıllı etiket paneli yazılabilirliği ComponentType.GetProperty(ad).GetSetMethod() ile sınar: bulunamayan ya da
    // gölgelenmiş (new) özellik paneli NullReference/AmbiguousMatch ile düşürür, böyle özellikleri hiç göstermeyiz
    static bool HasPublicSetter(PropertyDescriptor p)
    {
        try { return p.ComponentType.GetProperty(p.Name)?.GetSetMethod() != null; }
        catch (System.Reflection.AmbiguousMatchException) { return false; }
    }

    /// <summary>Bileşenin akıllı etikette gösterilecek özellik adları (alt sınıflar değiştirir).</summary>
    protected virtual IEnumerable<string> ForwardedNames() => Candidates;

    /// <summary>Etiketin bağlı olduğu kontrol.</summary>
    protected Control Control => (Control)Component!;

    /// <summary>Tasarımcı hizmeti.</summary>
    protected T? Service<T>() where T : class => GetService(typeof(T)) as T;

    // ---------------- Tasarım önizlemesi ----------------

    /// <summary>Tasarımcıda bütün Onda kontrollerini koyu temada gösterir (koda yazılmaz; uygulamanın teması değişmez).</summary>
    public bool DarkPreview
    {
        get => OndaTheme.Mode == OndaThemeMode.Dark;
        set
        {
            if (value == DarkPreview) return;
            OndaTheme.Apply(value ? OndaThemeMode.Dark : OndaThemeMode.Light, OndaTheme.Accent);
            Service<DesignerActionUIService>()?.Refresh(Component);
        }
    }

    // ---------------- Yerleşim ----------------

    /// <summary>Kontrolü üst kapsayıcıya yerleştirir ya da yerleştirmeyi kaldırır.</summary>
    public void ToggleDock()
    {
        var p = TypeDescriptor.GetProperties(Control)["Dock"];
        p?.SetValue(Control, Control.Dock == DockStyle.Fill ? DockStyle.None : DockStyle.Fill);
        Service<DesignerActionUIService>()?.Refresh(Component);
    }

    /// <summary>Form yerleşiminde alanı bir yukarı taşır.</summary>
    public void MoveUp() => Move(-1);

    /// <summary>Form yerleşiminde alanı bir aşağı taşır.</summary>
    public void MoveDown() => Move(1);

    void Move(int delta)
    {
        if (Control.Parent is not OndaFormLayout layout) return;
        var host = Service<IDesignerHost>();
        using var tx = host?.CreateTransaction(delta < 0 ? OndaStrings.Current.DesignMoveUp : OndaStrings.Current.DesignMoveDown);
        var cs = Service<IComponentChangeService>();
        var siblings = layout.Items.Select(i => i.Editor).ToList();
        cs?.OnComponentChanging(layout, null);
        foreach (var s in siblings) cs?.OnComponentChanging(s, null);
        layout.MoveField(Control, delta);
        foreach (var s in siblings) cs?.OnComponentChanged(s, null, null, null);
        cs?.OnComponentChanged(layout, null, null, null);
        tx?.Commit();
    }

    /// <inheritdoc />
    public override DesignerActionItemCollection GetSortedActionItems()
    {
        var s = OndaStrings.Current;
        var items = new DesignerActionItemCollection();
        AddTop(items);
        foreach (var p in _forwarded)
            items.Add(new DesignerActionPropertyItem(p.Name, Friendly(p), s.DesignAppearance, p.Description));
        AddBottom(items);
        if (Control.Parent is OndaFormLayout)
        {
            items.Add(new DesignerActionMethodItem(this, nameof(MoveUp), s.DesignMoveUp, s.DesignLayout, "", true));
            items.Add(new DesignerActionMethodItem(this, nameof(MoveDown), s.DesignMoveDown, s.DesignLayout, "", true));
        }
        else if (Control.Parent != null && ShowDock && !FrameworkDocks)
        {
            items.Add(new DesignerActionMethodItem(this, nameof(ToggleDock), Control.Dock == DockStyle.Fill ? s.DesignUndock : s.DesignDockFill, s.DesignLayout, "", false));
        }
        items.Add(new DesignerActionPropertyItem(nameof(DarkPreview), s.DesignDarkTheme, s.DesignPreview,
            "Tasarımcıdaki bütün Onda kontrollerini koyu temada çizer. Koda yazılmaz."));
        return items;
    }

    // [Docking] özniteliği olan kontrollerde (Panel türevleri) tasarımcı kendi "üst kapsayıcıya yerleştir" komutunu ekler
    bool FrameworkDocks => TypeDescriptor.GetAttributes(Control)[typeof(DockingAttribute)] is DockingAttribute d && d.DockingBehavior != DockingBehavior.Never;

    static readonly Dictionary<string, (string Tr, string En)> Names = new()
    {
        ["Text"] = ("Metin", "Text"), ["Label"] = ("Etiket", "Label"), ["Placeholder"] = ("Yer tutucu", "Placeholder"),
        ["PlaceholderText"] = ("Yer tutucu", "Placeholder"), ["HelperText"] = ("Yardım metni", "Helper text"), ["Title"] = ("Başlık", "Title"),
        ["Subtitle"] = ("Alt başlık", "Subtitle"), ["Description"] = ("Açıklama", "Description"), ["Kind"] = ("Tür", "Kind"),
        ["Variant"] = ("Biçim", "Variant"), ["Shape"] = ("Şekil", "Shape"), ["Icon"] = ("Simge", "Icon"), ["Badge"] = ("Rozet", "Badge"),
        ["Shortcut"] = ("Kısayol", "Shortcut"), ["Checked"] = ("Seçili", "Checked"), ["Mask"] = ("Maske", "Mask"),
        ["Multiline"] = ("Çok satırlı", "Multi-line"), ["Minimum"] = ("En küçük", "Minimum"), ["Maximum"] = ("En büyük", "Maximum"),
        ["DecimalPlaces"] = ("Ondalık basamak", "Decimal places"), ["Format"] = ("Biçim dizesi", "Format"), ["Required"] = ("Zorunlu", "Required"),
        ["ReadOnly"] = ("Salt okunur", "Read-only"), ["ShowFilterRow"] = ("Filtre satırı", "Filter row"), ["ShowFooter"] = ("Alt bilgi satırı", "Footer"),
        ["Striped"] = ("Çizgili satırlar", "Striped rows"), ["AllowEdit"] = ("Hücre düzenleme", "Cell editing"), ["MultiSelect"] = ("Çoklu seçim", "Multi-select"),
        ["EmptyText"] = ("Boş liste metni", "Empty text"), ["Columns"] = ("Kolon sayısı", "Columns"), ["LabelPosition"] = ("Etiket konumu", "Label position"),
        ["MaxLabelWidth"] = ("En geniş etiket", "Max label width"), ["UseSurface"] = ("Kart zemini", "Card surface"),
    };

    /// <summary>Akıllı etikette özelliğin okunur adı (arayüz diline göre).</summary>
    internal static string Friendly(PropertyDescriptor p)
    {
        if (p.DisplayName != p.Name) return p.DisplayName; // [DisplayName] verilmiş
        if (!Names.TryGetValue(p.Name, out var n)) return OndaDesignModel.SplitWords(p.Name);
        return OndaStrings.Current.DesignData == "Veri" ? n.Tr : n.En;
    }

    /// <summary>Yerleşim kısayolu (Dock) gösterilsin mi.</summary>
    protected virtual bool ShowDock => false;

    /// <summary>Yönlendirilen özelliklerden önce eklenecek öğeler.</summary>
    protected virtual void AddTop(DesignerActionItemCollection items) { }

    /// <summary>Yönlendirilen özelliklerden sonra eklenecek öğeler.</summary>
    protected virtual void AddBottom(DesignerActionItemCollection items) { }

    // ---------------- ICustomTypeDescriptor: bileşenin özelliklerini bu listenin özelliği gibi göster ----------------

    AttributeCollection ICustomTypeDescriptor.GetAttributes() => TypeDescriptor.GetAttributes(this, true);
    string? ICustomTypeDescriptor.GetClassName() => TypeDescriptor.GetClassName(this, true);
    string? ICustomTypeDescriptor.GetComponentName() => TypeDescriptor.GetComponentName(this, true);
    TypeConverter ICustomTypeDescriptor.GetConverter() => TypeDescriptor.GetConverter(this, true);
    EventDescriptor? ICustomTypeDescriptor.GetDefaultEvent() => null;
    PropertyDescriptor? ICustomTypeDescriptor.GetDefaultProperty() => null;
    object? ICustomTypeDescriptor.GetEditor(Type editorBaseType) => null;
    EventDescriptorCollection ICustomTypeDescriptor.GetEvents() => EventDescriptorCollection.Empty;
    EventDescriptorCollection ICustomTypeDescriptor.GetEvents(Attribute[]? attributes) => EventDescriptorCollection.Empty;
    PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties() => Properties();
    PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties(Attribute[]? attributes) => Properties();
    object? ICustomTypeDescriptor.GetPropertyOwner(PropertyDescriptor? pd) => this;

    PropertyDescriptorCollection Properties()
    {
        var own = TypeDescriptor.GetProperties(this, true).Cast<PropertyDescriptor>();
        var forwarded = _forwarded.Select(p => (PropertyDescriptor)new Forward(p, Component!));
        return new PropertyDescriptorCollection(own.Concat(forwarded).ToArray());
    }

    /// <summary>Bileşenin özelliğini akıllı etikete taşıyan tanımlayıcı: okuma/yazma bileşene gider (geri alma ve kod üretimi çalışır).</summary>
    sealed class Forward : PropertyDescriptor
    {
        readonly PropertyDescriptor _target;
        readonly IComponent _component;

        public Forward(PropertyDescriptor target, IComponent component) : base(target, null)
        {
            _target = target;
            _component = component;
        }

        // Panel bu türde özelliği yansımayla arar: hedef bileşenin türü olmalı
        public override Type ComponentType => _target.ComponentType;
        public override bool IsReadOnly => _target.IsReadOnly;
        public override Type PropertyType => _target.PropertyType;
        public override TypeConverter Converter => _target.Converter;
        public override object? GetEditor(Type editorBaseType) => _target.GetEditor(editorBaseType);
        public override bool CanResetValue(object component) => _target.CanResetValue(_component);
        public override object? GetValue(object? component) => _target.GetValue(_component);
        public override void ResetValue(object component) => _target.ResetValue(_component);
        public override void SetValue(object? component, object? value) => _target.SetValue(_component, value);
        public override bool ShouldSerializeValue(object component) => false;
    }
}

/// <summary>"Veri sınıfı" listesi: projedeki veri sınıflarını adlarıyla sunar.</summary>
public sealed class OndaDataClassConverter : StringConverter
{
    /// <inheritdoc />
    public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

    /// <inheritdoc />
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;

    /// <inheritdoc />
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
    {
        var services = (context?.Instance as DesignerActionList)?.Component?.Site ?? (IServiceProvider?)context;
        return new StandardValuesCollection(OndaDesignModel.DiscoverDataTypes(services).Select(t => t.FullName!).ToArray());
    }
}

/// <summary>Grid kolonunu tasarımcı koduna "new OndaGridColumn()" + özellik atamaları olarak yazar.</summary>
public sealed class OndaGridColumnConverter : ExpandableObjectConverter
{
    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        => destinationType == typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType == typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor) && value is OndaGridColumn)
        {
            var ctor = typeof(OndaGridColumn).GetConstructor(Type.EmptyTypes)!;
            return new System.ComponentModel.Design.Serialization.InstanceDescriptor(ctor, Array.Empty<object>(), false);
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }
}

/// <summary>Kod içinden bir tür düzenleyicisini (ör. koleksiyon düzenleyicisi) açmak için tasarımcı bağlamı.</summary>
internal sealed class OndaEditorContext : ITypeDescriptorContext, IWindowsFormsEditorService
{
    readonly IComponent _component;
    readonly PropertyDescriptor _property;
    readonly IServiceProvider _services;

    OndaEditorContext(IComponent component, PropertyDescriptor property, IServiceProvider services)
    {
        _component = component;
        _property = property;
        _services = services;
    }

    /// <summary>Bileşenin özelliği için kayıtlı düzenleyiciyi açar; değer değişirse tasarımcıya bildirir.</summary>
    internal static void Edit(IComponent component, string propertyName, IServiceProvider services)
    {
        var prop = TypeDescriptor.GetProperties(component)[propertyName];
        if (prop?.GetEditor(typeof(UITypeEditor)) is not UITypeEditor editor) return;
        var ctx = new OndaEditorContext(component, prop, services);
        var old = prop.GetValue(component);
        var value = editor.EditValue(ctx, ctx, old);
        if (!ReferenceEquals(old, value) && !prop.IsReadOnly) prop.SetValue(component, value);
    }

    public IContainer? Container => _component.Site?.Container;
    public object Instance => _component;
    public PropertyDescriptor PropertyDescriptor => _property;

    public void OnComponentChanged() => (_services.GetService(typeof(IComponentChangeService)) as IComponentChangeService)?.OnComponentChanged(_component, _property, null, null);

    public bool OnComponentChanging()
    {
        try { (_services.GetService(typeof(IComponentChangeService)) as IComponentChangeService)?.OnComponentChanging(_component, _property); return true; }
        catch (CheckoutException ex) when (ex == CheckoutException.Canceled) { return false; }
    }

    public object? GetService(Type serviceType) => serviceType == typeof(IWindowsFormsEditorService) ? this : _services.GetService(serviceType);

    public void CloseDropDown() { }
    public void DropDownControl(Control? control) { }

    public DialogResult ShowDialog(Form dialog)
    {
        if (_services.GetService(typeof(IUIService)) is IUIService ui) return ui.ShowDialog(dialog);
        return dialog.ShowDialog();
    }
}
