using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Windows.Forms.Design;
using System.Windows.Forms.Design.Behavior;

namespace Onda.Design;

/// <summary>Tasarımcılar için ortak işler: simge listesi, yazı tabanı hizalama çizgisi, akıllı etiket.</summary>
internal static class DesignerCommon
{
    /// <summary>Simge özelliklerini (ad "Icon" ya da "...Icon", tür string) adla seçilen listeye çevirir.</summary>
    internal static void IconProperties(Type componentType, IDictionary properties)
    {
        foreach (var key in properties.Keys.Cast<object>().ToList())
        {
            if (properties[key] is not PropertyDescriptor p || p.PropertyType != typeof(string)) continue;
            if (!p.Name.EndsWith("Icon", StringComparison.Ordinal)) continue;
            properties[key] = TypeDescriptor.CreateProperty(componentType, p, new TypeConverterAttribute(typeof(OndaIconConverter)));
        }
    }

    /// <summary>
    /// Yazı tabanı (baseline) hizalama çizgisi: Onda girişleri, etiketleri ve düğmeleri sürüklenirken yazıları aynı hizaya oturur.
    /// Giriş kontrollerinde içteki metin kutusunun, diğerlerinde dikeyde ortalanmış metnin tabanı kullanılır.
    /// </summary>
    internal static int? Baseline(Control c)
    {
        Font font = c.Font;
        int ascent;
        try
        {
            var ff = font.FontFamily;
            ascent = (int)Math.Round(font.GetHeight() * ff.GetCellAscent(font.Style) / ff.GetLineSpacing(font.Style));
        }
        catch (ArgumentException) { return null; } // yazı tipi o stili desteklemiyor
        if (c is OndaInputBase)
        {
            var inner = c.Controls.OfType<TextBoxBase>().FirstOrDefault(t => t.Visible || !t.IsHandleCreated);
            if (inner != null)
            {
                var f = inner.Font;
                int a = (int)Math.Round(f.GetHeight() * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetLineSpacing(f.Style));
                return inner.Top + a + 1;
            }
            return null;
        }
        if (c.Text.Length == 0) return null;
        int textH = TextRenderer.MeasureText("Ag", font).Height;
        return (c.Height - textH) / 2 + ascent;
    }

    internal static void AddBaseline(IList snapLines, Control c)
    {
        var b = Baseline(c);
        if (b is int y && y > 0 && y < c.Height) snapLines.Add(new SnapLine(SnapLineType.Baseline, y, SnapLinePriority.Medium));
    }
}

/// <summary>Onda kontrollerinin varsayılan tasarımcısı: akıllı etiket, simge listesi, yazı tabanı hizalaması.</summary>
public class OndaControlDesigner : ControlDesigner
{
    DesignerActionListCollection? _lists;

    /// <inheritdoc />
    public override DesignerActionListCollection ActionLists => _lists ??= new DesignerActionListCollection { CreateSmartTags() };

    /// <summary>Kontrolün akıllı etiket listesi.</summary>
    protected virtual DesignerActionList CreateSmartTags() => new OndaSmartTags(Component);

    /// <inheritdoc />
    protected override void PreFilterProperties(IDictionary properties)
    {
        base.PreFilterProperties(properties);
        DesignerCommon.IconProperties(Component.GetType(), properties);
    }

    /// <inheritdoc />
    public override IList SnapLines
    {
        get
        {
            var lines = base.SnapLines;
            DesignerCommon.AddBaseline(lines, Control);
            return lines;
        }
    }
}

/// <summary>Onda kapsayıcıları (kart, panel) için tasarımcı: içine kontrol bırakılabilir, akıllı etiket ve koyu önizleme.</summary>
public class OndaContainerDesigner : ScrollableControlDesigner
{
    DesignerActionListCollection? _lists;

    /// <inheritdoc />
    public override DesignerActionListCollection ActionLists => _lists ??= new DesignerActionListCollection { CreateSmartTags() };

    /// <summary>Kapsayıcının akıllı etiket listesi.</summary>
    protected virtual DesignerActionList CreateSmartTags() => new ContainerTags(Component);

    /// <inheritdoc />
    protected override void PreFilterProperties(IDictionary properties)
    {
        base.PreFilterProperties(properties);
        DesignerCommon.IconProperties(Component.GetType(), properties);
    }

    sealed class ContainerTags(IComponent c) : OndaSmartTags(c)
    {
        protected override bool ShowDock => true;
    }
}

/// <summary>
/// <see cref="OndaGrid"/> tasarımcısı: kolonlar Özellikler penceresinden ve akıllı etiketten düzenlenir, koda yazılır; projedeki bir
/// sınıftan tek tıkla kolon üretilir; DataSource bir BindingSource'a bağlanınca kolonlar kendiliğinden gelir; tasarım yüzeyinde grid
/// örnek satırlarla görünür (örnek veri koda yazılmaz).
/// </summary>
public class OndaGridDesigner : OndaControlDesigner
{
    bool _sample = true;
    string _dataClass = "";
    IComponentChangeService? _changes;

    OndaGrid Grid => (OndaGrid)Component;

    /// <inheritdoc />
    public override void Initialize(IComponent component)
    {
        base.Initialize(component);
        _changes = GetService(typeof(IComponentChangeService)) as IComponentChangeService;
        if (_changes != null) _changes.ComponentChanged += OnComponentChanged;
        ShadowProperties["DataSource"] = Grid.DataSource;
        RefreshPreview();
    }

    /// <inheritdoc />
    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        // Yeni bırakılan grid: kolon yok, akıllı etiketi aç ki "Veri sınıfı" hemen seçilsin
        if (GetService(typeof(DesignerActionUIService)) is DesignerActionUIService ui) ui.ShowUI(Component);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _changes != null) _changes.ComponentChanged -= OnComponentChanged;
        base.Dispose(disposing);
    }

    void OnComponentChanged(object? sender, ComponentChangedEventArgs e)
    {
        if (ReferenceEquals(e.Component, Component) && e.Member?.Name != "DataSource") RefreshPreview();
    }

    /// <summary>Bağlanan veri kaynağı (tasarımcıda gölgelenir: koda kullanıcının seçtiği yazılır, yüzeyde örnek satırlar görünür).</summary>
    [AttributeProvider(typeof(IListSource)), Category("Data"), DefaultValue(null), RefreshProperties(RefreshProperties.Repaint)]
    public object? DataSource
    {
        get => ShadowProperties["DataSource"];
        set
        {
            ShadowProperties["DataSource"] = value;
            if (value != null && Grid.Columns.Count == 0)
            {
                PropertyDescriptorCollection? props = null;
                try { props = ListBindingHelper.GetListItemProperties(value); } catch (Exception) { /* tür henüz derlenmemiş olabilir */ }
                var cols = OndaDesignModel.ColumnsFor(props);
                if (cols.Count > 0) ReplaceColumns(cols);
            }
            RefreshPreview();
        }
    }

    internal bool SampleData
    {
        get => _sample;
        set { _sample = value; RefreshPreview(); }
    }

    internal string DataClass
    {
        get => _dataClass;
        set => _dataClass = value ?? "";
    }

    /// <inheritdoc />
    protected override void PreFilterProperties(IDictionary properties)
    {
        base.PreFilterProperties(properties);
        if (properties["Columns"] is PropertyDescriptor cols)
            properties["Columns"] = TypeDescriptor.CreateProperty(typeof(OndaGrid), cols,
                BrowsableAttribute.Yes,
                new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Content),
                new EditorAttribute(typeof(CollectionEditor), typeof(UITypeEditor)),
                new CategoryAttribute("Onda"),
                new DescriptionAttribute("Grid kolonları. Akıllı etiketteki \"Sınıftan kolonları üret\" ile tek tıkla doldurulur."));
        var ds = TypeDescriptor.CreateProperty(typeof(OndaGridDesigner), nameof(DataSource), typeof(object),
            new AttributeProviderAttribute(typeof(IListSource)), new CategoryAttribute("Data"), new DefaultValueAttribute(null),
            new RefreshPropertiesAttribute(RefreshProperties.Repaint), BrowsableAttribute.Yes,
            new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Visible));
        properties["DataSource"] = ds;
    }

    /// <summary>Tasarım yüzeyindeki grid'i kolonlara göre örnek satırlarla doldurur (yalnız tasarımcıda).</summary>
    internal void RefreshPreview()
    {
        try
        {
            if (_sample && Grid.Columns.Count > 0) Grid.DataSource = OndaDesignModel.SampleTable(Grid.Columns);
            else Grid.DataSource = null;
            Grid.Invalidate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Onda tasarımcı: grid önizlemesi kurulamadı: " + ex.Message);
        }
    }

    /// <summary>Kolonları tek geri alınabilir işlemle değiştirir.</summary>
    internal void ReplaceColumns(IList<OndaGridColumn> columns)
    {
        var host = GetService(typeof(IDesignerHost)) as IDesignerHost;
        using var tx = host?.CreateTransaction(OndaStrings.Current.DesignUndoColumns);
        var prop = TypeDescriptor.GetProperties(Grid)["Columns"];
        _changes?.OnComponentChanging(Grid, prop);
        Grid.Columns.Clear();
        Grid.Columns.AddRange(columns);
        _changes?.OnComponentChanged(Grid, prop, null, null);
        tx?.Commit();
        RefreshPreview();
    }

    /// <inheritdoc />
    protected override DesignerActionList CreateSmartTags() => new GridTags(this);

    sealed class GridTags : OndaSmartTags
    {
        readonly OndaGridDesigner _d;

        public GridTags(OndaGridDesigner d) : base(d.Component) { _d = d; }

        protected override IEnumerable<string> ForwardedNames() => new[] { "ShowFilterRow", "ShowFooter", "Striped", "AllowEdit", "MultiSelect", "EmptyText" };

        /// <summary>Kolonların üretileceği sınıf.</summary>
        [TypeConverter(typeof(OndaDataClassConverter))]
        public string DataClass { get => _d.DataClass; set => _d.DataClass = value; }

        /// <summary>Tasarım yüzeyinde örnek satır göster.</summary>
        public bool SampleData { get => _d.SampleData; set => _d.SampleData = value; }

        public void GenerateColumns()
        {
            var type = OndaDesignModel.ResolveType(_d.Component.Site, _d.DataClass);
            if (type == null) { ShowMessage(OndaStrings.Current.DesignPickClassFirst); return; }
            _d.ReplaceColumns(OndaDesignModel.ColumnsFor(type));
            Service<DesignerActionUIService>()?.Refresh(_d.Component);
        }

        public void EditColumns()
        {
            if (_d.Component.Site is IServiceProvider sp) OndaEditorContext.Edit(_d.Component, "Columns", sp);
            _d.RefreshPreview();
        }

        public void ClearColumns() => _d.ReplaceColumns(Array.Empty<OndaGridColumn>());

        void ShowMessage(string text)
        {
            if (Service<IUIService>() is IUIService ui) ui.ShowMessage(text);
            else MessageBox.Show(text, "Onda");
        }

        protected override void AddTop(DesignerActionItemCollection items)
        {
            var s = OndaStrings.Current;
            items.Add(new DesignerActionHeaderItem(s.DesignData));
            items.Add(new DesignerActionPropertyItem("DataClass", s.DesignDataClass, s.DesignData, "Kolonların üretileceği sınıf (projede derlenmiş public sınıflar)."));
            items.Add(new DesignerActionMethodItem(this, nameof(GenerateColumns), s.DesignGenerateColumns, s.DesignData, "Seçilen sınıfın özelliklerinden kolon üretir; türe göre tutar/tarih/onay kutusu biçimi verir.", true));
            items.Add(new DesignerActionMethodItem(this, nameof(EditColumns), s.DesignEditColumns, s.DesignData, "", true));
            if (((OndaGrid)Component!).Columns.Count > 0)
                items.Add(new DesignerActionMethodItem(this, nameof(ClearColumns), s.DesignClearColumns, s.DesignData, "", false));
        }

        protected override void AddBottom(DesignerActionItemCollection items)
            => items.Add(new DesignerActionPropertyItem("SampleData", OndaStrings.Current.DesignSampleData, OndaStrings.Current.DesignPreview, "Yalnız tasarımcıda örnek satır gösterir; koda yazılmaz."));

        protected override bool ShowDock => true;
    }
}

/// <summary>
/// <see cref="OndaFormLayout"/> tasarımcısı: içine bırakılan her kontrol etiketli bir form alanı olur (etiket, yayılma, zorunluluk
/// Özellikler penceresinde "LayoutLabel on ..." olarak görünür); projedeki bir sınıftan bütün alanlar BindingSource bağlamalarıyla
/// birlikte tek tıkla üretilir.
/// </summary>
public class OndaFormLayoutDesigner : OndaContainerDesigner
{
    string _dataClass = "";
    bool _bind = true;

    OndaFormLayout Layout => (OndaFormLayout)Component;

    /// <inheritdoc />
    public override void InitializeNewComponent(IDictionary? defaultValues)
    {
        base.InitializeNewComponent(defaultValues);
        if (GetService(typeof(DesignerActionUIService)) is DesignerActionUIService ui) ui.ShowUI(Component);
    }

    /// <inheritdoc />
    protected override DesignerActionList CreateSmartTags() => new LayoutTags(this);

    /// <summary>Seçilen sınıfın alanlarını üretir. Bağlama isteniyorsa formdaki uygun BindingSource kullanılır ya da yenisi oluşturulur.</summary>
    internal bool GenerateFields(Type type, bool bind)
    {
        var host = (IDesignerHost?)GetService(typeof(IDesignerHost));
        if (host == null) return false;
        var changes = (IComponentChangeService?)GetService(typeof(IComponentChangeService));
        var plans = OndaDesignModel.FieldsFor(type);
        if (plans.Count == 0) return false;

        using var tx = host.CreateTransaction(OndaStrings.Current.DesignUndoFields);
        BindingSource? source = null;
        if (bind)
        {
            source = host.Container.Components.OfType<BindingSource>().FirstOrDefault(b => b.DataSource is Type t && t == type);
            if (source == null)
            {
                source = (BindingSource)host.CreateComponent(typeof(BindingSource), char.ToLowerInvariant(type.Name[0]) + type.Name.Substring(1) + "Kaynak");
                TypeDescriptor.GetProperties(source)["DataSource"]!.SetValue(source, type);
            }
        }

        var controlsProp = TypeDescriptor.GetProperties(Layout)["Controls"];
        changes?.OnComponentChanging(Layout, controlsProp);
        foreach (var plan in plans)
        {
            var name = UniqueName(host, Prefix(plan.EditorType) + plan.Property.Name);
            var editor = (Control)host.CreateComponent(plan.EditorType, name);
            if (plan.DecimalPlaces >= 0 && editor is OndaNumericUpDown num) TypeDescriptor.GetProperties(num)["DecimalPlaces"]?.SetValue(num, plan.DecimalPlaces);
            Layout.Controls.Add(editor);
            Layout.SetLayoutLabel(editor, plan.Label);
            if (plan.Required) Layout.SetLayoutRequired(editor, true);
            if (plan.Wide && Layout.Columns > 1) Layout.SetLayoutSpan(editor, Layout.Columns);
            if (source != null)
            {
                var bindingsProp = TypeDescriptor.GetProperties(editor)["DataBindings"];
                changes?.OnComponentChanging(editor, bindingsProp);
                editor.DataBindings.Add(new Binding(plan.BindProperty, source, plan.Property.Name, true, DataSourceUpdateMode.OnPropertyChanged));
                changes?.OnComponentChanged(editor, bindingsProp, null, null);
            }
        }
        changes?.OnComponentChanged(Layout, controlsProp, null, null);
        tx.Commit();
        return true;
    }

    static string Prefix(Type t) => t == typeof(OndaTextBox) ? "txt" : t == typeof(OndaNumericUpDown) ? "num" : t == typeof(OndaDatePicker) ? "dt"
        : t == typeof(OndaTimePicker) ? "tm" : t == typeof(OndaSwitch) ? "sw" : "ctl";

    static string UniqueName(IDesignerHost host, string name)
    {
        var used = new HashSet<string>(host.Container.Components.Cast<IComponent>().Select(c => c.Site?.Name ?? ""), StringComparer.OrdinalIgnoreCase);
        if (!used.Contains(name)) return name;
        for (int i = 2; ; i++) if (!used.Contains(name + i)) return name + i;
    }

    sealed class LayoutTags : OndaSmartTags
    {
        readonly OndaFormLayoutDesigner _d;

        public LayoutTags(OndaFormLayoutDesigner d) : base(d.Component) { _d = d; }

        protected override IEnumerable<string> ForwardedNames() => new[] { "Columns", "LabelPosition", "MaxLabelWidth", "UseSurface" };

        /// <summary>Alanların üretileceği sınıf.</summary>
        [TypeConverter(typeof(OndaDataClassConverter))]
        public string DataClass { get => _d._dataClass; set => _d._dataClass = value ?? ""; }

        /// <summary>Üretilen alanlar BindingSource ile bağlansın.</summary>
        public bool BindFields { get => _d._bind; set => _d._bind = value; }

        public void GenerateFields()
        {
            var type = OndaDesignModel.ResolveType(_d.Component.Site, _d._dataClass);
            if (type == null)
            {
                if (Service<IUIService>() is IUIService ui) ui.ShowMessage(OndaStrings.Current.DesignPickClassFirst);
                return;
            }
            _d.GenerateFields(type, _d._bind);
            Service<DesignerActionUIService>()?.Refresh(_d.Component);
        }

        protected override void AddTop(DesignerActionItemCollection items)
        {
            var s = OndaStrings.Current;
            items.Add(new DesignerActionHeaderItem(s.DesignData));
            items.Add(new DesignerActionPropertyItem("DataClass", s.DesignDataClass, s.DesignData, "Alanların üretileceği sınıf (projede derlenmiş public sınıflar)."));
            items.Add(new DesignerActionPropertyItem("BindFields", s.DesignBindFields, s.DesignData, "Formda bu sınıfa bağlı bir BindingSource yoksa oluşturulur ve her alan ona bağlanır."));
            items.Add(new DesignerActionMethodItem(this, nameof(GenerateFields), s.DesignGenerateFields, s.DesignData,
                "Her özellik için türüne uygun Onda kontrolü (metin, sayı, tarih, saat, anahtar) ekler; etiketleri ve zorunlu alanları ayarlar.", true));
        }

        protected override bool ShowDock => true;
    }
}
