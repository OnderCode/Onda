using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Data;
using Onda.Design;
using Xunit;

namespace Onda.Tests;

/// <summary>Tasarımcıda kullanılacak örnek veri sınıfı (testlerde "projedeki sınıf" yerine).</summary>
public class TasarimMusteri
{
    public int MusteriId { get; set; }
    [DisplayName("Müşteri adı")] public string MusteriAdi { get; set; } = "";
    public decimal Bakiye { get; set; }
    public double Oran { get; set; }
    public DateTime KayitTarihi { get; set; }
    public bool Aktif { get; set; }
    public string Adres { get; set; } = "";
    public TimeSpan Saat { get; set; }
    public List<string> Etiketler { get; set; } = new();
}

/// <summary>Akıllı etiketler, sınıftan kolon/alan üretimi, kolonların koda yazılması, form yerleşimi genişleticisi.</summary>
[Collection("Motion")]
public class DesignTimeTests
{
    static void Sta(Action body)
    {
        Exception? error = null;
        var t = new Thread(() => { try { body(); } catch (Exception ex) { error = ex; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error != null) throw new Xunit.Sdk.XunitException(error.ToString());
    }

    static (DesignSurface surface, IDesignerHost host) Surface()
    {
        var surface = new DesignSurface(typeof(UserControl));
        var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
        _ = surface.View;
        return (surface, host);
    }

    [Fact]
    public void Siniftan_kolonlar_turune_gore_uretilir()
    {
        var cols = OndaDesignModel.ColumnsFor(typeof(TasarimMusteri));
        Assert.DoesNotContain(cols, c => c.Field == "Etiketler"); // koleksiyon kolon olmaz
        Assert.Equal(OndaColumnKind.Number, cols.Single(c => c.Field == "MusteriId").Kind);
        Assert.Equal("Müşteri adı", cols.Single(c => c.Field == "MusteriAdi").Caption);
        Assert.Equal(OndaColumnKind.Money, cols.Single(c => c.Field == "Bakiye").Kind);
        Assert.Equal("N2", cols.Single(c => c.Field == "Oran").Format);
        Assert.Equal(OndaColumnKind.Date, cols.Single(c => c.Field == "KayitTarihi").Kind);
        Assert.Equal(OndaColumnKind.Check, cols.Single(c => c.Field == "Aktif").Kind);
        Assert.Equal("Kayit Tarihi", cols.Single(c => c.Field == "KayitTarihi").Caption);
        Assert.Single(cols, c => c.Fill);
        Assert.True(cols.Single(c => c.Field == "MusteriAdi").Fill);
    }

    [Theory]
    [InlineData("MusteriAdi", "Musteri Adi")]
    [InlineData("KDVOrani", "KDV Orani")]
    [InlineData("urun_kodu", "Urun kodu")]
    [InlineData("Adres2", "Adres2")]
    public void Ozellik_adlari_bolunur(string name, string expected) => Assert.Equal(expected, OndaDesignModel.SplitWords(name));

    [Fact]
    public void Form_alanlari_turune_gore_secilir()
    {
        var plans = OndaDesignModel.FieldsFor(typeof(TasarimMusteri));
        Assert.Equal(typeof(OndaNumericUpDown), plans.Single(p => p.Property.Name == "MusteriId").EditorType);
        Assert.Equal(typeof(OndaTextBox), plans.Single(p => p.Property.Name == "MusteriAdi").EditorType);
        Assert.Equal(typeof(OndaSwitch), plans.Single(p => p.Property.Name == "Aktif").EditorType);
        Assert.Equal(typeof(OndaDatePicker), plans.Single(p => p.Property.Name == "KayitTarihi").EditorType);
        Assert.Equal(typeof(OndaTimePicker), plans.Single(p => p.Property.Name == "Saat").EditorType);
        Assert.Equal(2, plans.Single(p => p.Property.Name == "Bakiye").DecimalPlaces);
        Assert.True(plans.Single(p => p.Property.Name == "Adres").Wide);
        Assert.DoesNotContain(plans, p => p.Property.Name == "Etiketler");
    }

    [Fact]
    public void Ornek_tablo_kolon_turlerine_uyar()
    {
        var dt = OndaDesignModel.SampleTable(OndaDesignModel.ColumnsFor(typeof(TasarimMusteri)));
        Assert.Equal(6, dt.Rows.Count);
        Assert.Equal(typeof(decimal), dt.Columns["Bakiye"]!.DataType);
        Assert.Equal(typeof(bool), dt.Columns["Aktif"]!.DataType);
        Assert.Equal(typeof(DateTime), dt.Columns["KayitTarihi"]!.DataType);
    }

    [Fact]
    public void Simge_donusturucusu_adla_calisir()
    {
        var conv = new OndaIconConverter();
        Assert.Equal("Save", conv.ConvertToString(OndaIcons.Save));
        Assert.Equal(OndaIcons.Delete, conv.ConvertFromString("delete"));
        Assert.Equal("", conv.ConvertFromString("U+E8A5"));
        Assert.Equal("", conv.ConvertFromString(OndaStrings.Current.DesignNoIcon));
        Assert.True(conv.GetStandardValues(null)!.Count > 60);
        Assert.Equal(OndaIcons.All.Count, OndaIcons.All.Select(p => p.Value).Distinct().Count()); // aynı karakter iki adla yok
    }

    [Fact]
    public void Grid_tasarimcisi_kolon_uretir_ve_ornek_satir_gosterir()
    {
        Sta(() =>
        {
            var (surface, host) = Surface();
            using (surface)
            {
                var grid = (OndaGrid)host.CreateComponent(typeof(OndaGrid));
                ((Control)host.RootComponent).Controls.Add(grid);
                var designer = Assert.IsType<OndaGridDesigner>(host.GetDesigner(grid));

                var lists = designer.ActionLists!;
                var items = lists[0]!.GetSortedActionItems().Cast<DesignerActionItem>().ToList();
                Assert.Contains(items, i => i is DesignerActionPropertyItem p && p.MemberName == "DataClass");
                Assert.Contains(items, i => i is DesignerActionMethodItem m && m.MemberName == "GenerateColumns");
                Assert.Contains(items, i => i is DesignerActionPropertyItem p && p.MemberName == "ShowFilterRow");

                designer.ReplaceColumns(OndaDesignModel.ColumnsFor(typeof(TasarimMusteri)));
                Assert.Equal(8, grid.Columns.Count);
                // yüzeyde örnek satırlar var, ama Özellikler penceresi/kod için DataSource boş
                Assert.IsType<DataTable>(grid.DataSource);
                Assert.Null(TypeDescriptor.GetProperties(grid)["DataSource"]!.GetValue(grid));
                Assert.Equal(6, grid.RowCount);

                // Columns tasarımcıda görünür ve içerik olarak yazılır
                var colsProp = TypeDescriptor.GetProperties(grid)["Columns"]!;
                Assert.True(colsProp.IsBrowsable);
                Assert.Equal(DesignerSerializationVisibility.Content, colsProp.SerializationVisibility);
            }
        });
    }

    [Fact]
    public void Grid_kolonlari_koda_yazilir_ve_geri_okunur()
    {
        Sta(() =>
        {
            var (surface, host) = Surface();
            using (surface)
            {
                var grid = (OndaGrid)host.CreateComponent(typeof(OndaGrid), "grid1");
                ((Control)host.RootComponent).Controls.Add(grid);
                ((OndaGridDesigner)host.GetDesigner(grid)!).ReplaceColumns(new[]
                {
                    new OndaGridColumn("Ad", "Adı", 200) { Fill = true },
                    new OndaGridColumn("Tutar", "Tutar", 110, OndaColumnKind.Money) { ShowTotal = true, Visible = false },
                });

                var svc = new CodeDomComponentSerializationService(surface);
                var store = svc.CreateStore();
                svc.Serialize(store, grid);
                store.Close();

                var (surface2, host2) = Surface();
                using (surface2)
                {
                    var restored = svc.Deserialize(store, host2.Container).OfType<OndaGrid>().Single();
                    Assert.Equal(2, restored.Columns.Count);
                    Assert.Equal("Adı", restored.Columns[0].Caption);
                    Assert.True(restored.Columns[0].Fill);
                    Assert.Equal(OndaColumnKind.Money, restored.Columns[1].Kind);
                    Assert.True(restored.Columns[1].ShowTotal);
                    Assert.False(restored.Columns[1].Visible);
                }
            }
        });
    }

    [Fact]
    public void Form_yerlesimi_siniftan_bagli_alan_uretir()
    {
        Sta(() =>
        {
            var (surface, host) = Surface();
            using (surface)
            {
                var layout = (OndaFormLayout)host.CreateComponent(typeof(OndaFormLayout));
                ((Control)host.RootComponent).Controls.Add(layout);
                var designer = Assert.IsType<OndaFormLayoutDesigner>(host.GetDesigner(layout));
                Assert.True(designer.GenerateFields(typeof(TasarimMusteri), bind: true));

                var items = layout.Items.ToList();
                Assert.Equal(8, items.Count);
                Assert.Equal("Müşteri adı", items[1].Label);
                Assert.Equal(Enumerable.Range(1, 8), items.Select(i => layout.GetLayoutOrder(i.Editor)));

                var source = host.Container.Components.OfType<BindingSource>().Single();
                Assert.Equal(typeof(TasarimMusteri), source.DataSource);
                var ad = items.Single(i => i.Label == "Müşteri adı").Editor;
                Assert.Equal("Text", ad.DataBindings[0].PropertyName);
                Assert.Equal("MusteriAdi", ad.DataBindings[0].BindingMemberInfo.BindingField);
                Assert.Equal("txtMusteriAdi", ad.Site!.Name);

                // ikinci üretim aynı BindingSource'u kullanır
                designer.GenerateFields(typeof(TasarimMusteri), bind: true);
                Assert.Single(host.Container.Components.OfType<BindingSource>());
                Assert.Equal(16, layout.Items.Count());
            }
        });
    }

    [Fact]
    public void Form_yerlesimine_eklenen_kontrol_alan_olur_ve_tasinir()
    {
        Sta(() =>
        {
            using var layout = new OndaFormLayout();
            var ad = new OndaTextBox { Label = "Ad" };
            var soyad = new OndaTextBox();
            layout.SetLayoutLabel(soyad, "Soyad"); // tasarımcı kodunda Controls.Add'den önce gelebilir
            layout.SetLayoutRequired(soyad, true);
            layout.Controls.Add(ad);
            layout.Controls.Add(soyad);

            var items = layout.Items.ToList();
            Assert.Equal(new[] { "Ad", "Soyad" }, items.Select(i => i.Label));
            Assert.Equal("", ad.Label); // etiket yerleşime taşındı, iki kez çizilmez
            Assert.True(items[1].Required);

            layout.MoveField(soyad, -1);
            Assert.Equal(new[] { "Soyad", "Ad" }, layout.Items.Select(i => i.Label));
            Assert.True(layout.GetLayoutOrder(soyad) < layout.GetLayoutOrder(ad));

            // sırayı yeniden yüklemek (tasarımcı kodu) dizilişi geri getirir
            layout.SetLayoutOrder(soyad, 10);
            Assert.Equal(new[] { "Ad", "Soyad" }, layout.Items.Select(i => i.Label));

            layout.Controls.Remove(ad);
            Assert.Single(layout.Items);
            ad.Dispose();
        });
    }

    [Fact]
    public void Genisletici_ozellikler_yerlesimdeki_kontrolde_gorunur()
    {
        Sta(() =>
        {
            var (surface, host) = Surface();
            using (surface)
            {
                var layout = (OndaFormLayout)host.CreateComponent(typeof(OndaFormLayout), "form1Layout");
                ((Control)host.RootComponent).Controls.Add(layout);
                var tb = (OndaTextBox)host.CreateComponent(typeof(OndaTextBox));
                layout.Controls.Add(tb);
                var props = TypeDescriptor.GetProperties(tb);
                var label = props.Cast<PropertyDescriptor>().FirstOrDefault(p => p.Name == "LayoutLabel");
                Assert.NotNull(label);
                label!.SetValue(tb, "Unvan");
                Assert.Equal("Unvan", layout.Items.Single().Label);
                Assert.True(label.ShouldSerializeValue(tb));
            }
        });
    }

    [Fact]
    public void Akilli_etiket_ozellikleri_bilesene_yonlendirir()
    {
        Sta(() =>
        {
            var (surface, host) = Surface();
            using (surface)
            {
                var btn = (OndaButton)host.CreateComponent(typeof(OndaButton));
                ((Control)host.RootComponent).Controls.Add(btn);
                var designer = Assert.IsType<OndaControlDesigner>(host.GetDesigner(btn));
                var list = designer.ActionLists![0]!;
                var items = list.GetSortedActionItems().OfType<DesignerActionPropertyItem>().Select(i => i.MemberName).ToList();
                Assert.Contains("Text", items);
                Assert.Contains("Icon", items);
                Assert.Contains("DarkPreview", items);

                var icon = TypeDescriptor.GetProperties(list)["Icon"]!;
                Assert.IsType<OndaIconConverter>(icon.Converter);
                icon.SetValue(list, OndaIcons.Save);
                Assert.Equal(OndaIcons.Save, btn.Icon);
                // Özellikler penceresinde de simge listesi
                Assert.IsType<OndaIconConverter>(TypeDescriptor.GetProperties(btn)["Icon"]!.Converter);
            }
        });
    }

    [Fact]
    public void Girislerde_yazi_tabani_hizasi_var()
    {
        Sta(() =>
        {
            using var form = new Form();
            var tb = new OndaTextBox { Width = 200 };
            var lbl = new OndaLabel { Text = "Ad", AutoSize = false, Height = 36, Width = 80 };
            form.Controls.Add(tb);
            form.Controls.Add(lbl);
            form.CreateControl();
            var b1 = DesignerCommon.Baseline(tb);
            var b2 = DesignerCommon.Baseline(lbl);
            Assert.NotNull(b1);
            Assert.NotNull(b2);
            Assert.InRange(b1!.Value, 1, tb.Height - 1);
            Assert.InRange(b2!.Value, 1, lbl.Height - 1);
        });
    }
}

[Collection("Motion")]
public class SmartTagPropertyTests
{
    [Theory]
    [InlineData(typeof(OndaFormLayout))]
    [InlineData(typeof(OndaGrid))]
    [InlineData(typeof(OndaButton))]
    [InlineData(typeof(OndaTextBox))]
    [InlineData(typeof(OndaCard))]
    [InlineData(typeof(OndaNumericUpDown))]
    public void Akilli_etiketteki_her_ozellik_bulunur(Type type)
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                using var surface = new DesignSurface(typeof(Form));
                var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
                _ = surface.View;
                var comp = (Control)host.CreateComponent(type);
                ((Control)host.RootComponent).Controls.Add(comp);
                foreach (DesignerActionList list in ((ComponentDesigner)host.GetDesigner(comp)!).ActionLists!)
                {
                    var props = TypeDescriptor.GetProperties(list);
                    foreach (var item in list.GetSortedActionItems().OfType<DesignerActionPropertyItem>())
                    {
                        var pd = props[item.MemberName];
                        Assert.True(pd != null, $"{type.Name}: '{item.MemberName}' bulunamadı");
                        // DesignerActionPanel.IsReadOnlyProperty'nin yaptığı sınama (null dönerse panel düşer)
                        Assert.True(pd!.IsReadOnly || pd.ComponentType.GetProperty(pd.Name)?.GetSetMethod() != null, $"{type.Name}: '{item.MemberName}' panelde yazılabilirlik sınamasından geçmiyor");
                    }
                    foreach (var item in list.GetSortedActionItems().OfType<DesignerActionMethodItem>())
                        Assert.True(list.GetType().GetMethod(item.MemberName!) != null, $"{type.Name}: '{item.MemberName}()' bulunamadı");
                }
            }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(error);
    }
}

/// <summary>Akıllı etiket panelini gerçekten açar (Visual Studio'daki gibi akıllı etiket hizmetleri açık tasarım yüzeyinde).</summary>
[Collection("Motion")]
public class SmartTagPanelTests
{
    sealed class Options : System.Windows.Forms.Design.WindowsFormsDesignerOptionService
    {
        readonly System.Windows.Forms.Design.DesignerOptions _o = new() { UseSmartTags = true, ObjectBoundSmartTagAutoShow = true, UseSnapLines = true };
        public override System.Windows.Forms.Design.DesignerOptions CompatibilityOptions => _o;
    }

    sealed class Surface : DesignSurface
    {
        public Surface()
        {
            ServiceContainer.AddService(typeof(DesignerOptionService), new Options());
            _ = new DesignerActionService(this);
            var ui = (DesignerActionUIService)Activator.CreateInstance(typeof(DesignerActionUIService),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { this }, null)!;
            if (GetService(typeof(DesignerActionUIService)) == null) ServiceContainer.AddService(typeof(DesignerActionUIService), ui);
        }
    }

    [Theory]
    [InlineData(typeof(OndaFormLayout))]
    [InlineData(typeof(OndaGrid))]
    [InlineData(typeof(OndaButton))]
    [InlineData(typeof(OndaTextBox))]
    [InlineData(typeof(OndaCard))]
    [InlineData(typeof(OndaSwitch))]
    [InlineData(typeof(OndaDatePicker))]
    public void Akilli_etiket_paneli_acilir(Type type)
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                using var surface = new Surface();
                surface.BeginLoad(typeof(Form));
                var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
                var view = (Control)surface.View;
                using var form = new Form { Size = new Size(900, 700), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000, 0) };
                view.Dock = DockStyle.Fill;
                form.Controls.Add(view);
                form.Show();
                var comp = (Control)host.CreateComponent(type);
                if (host.GetDesigner(comp) is IComponentInitializer init) init.InitializeNewComponent(null);
                ((Control)host.RootComponent).Controls.Add(comp);
                var ui = (DesignerActionUIService)surface.GetService(typeof(DesignerActionUIService))!;
                ui.ShowUI(comp);
                Application.DoEvents();
                ui.HideUI(comp);
                form.Close();
            }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(error);
    }
}

/// <summary>Tasarımcının .Designer.cs'e yazacağı kod: Onda değerleri koda çevrilmeli, .resx'e (ikili kaynak) düşmemeli.</summary>
[Collection("Motion")]
public class DesignerCodeTests
{
    sealed class Resources : IResourceService
    {
        public readonly List<string> Names = new();
        public System.Resources.IResourceReader GetResourceReader(System.Globalization.CultureInfo info) => new Reader();
        public System.Resources.IResourceWriter GetResourceWriter(System.Globalization.CultureInfo info) => new Writer(Names);
        sealed class Reader : System.Resources.IResourceReader
        {
            public void Close() { }
            public void Dispose() { }
            public System.Collections.IDictionaryEnumerator GetEnumerator() => new System.Collections.Hashtable().GetEnumerator();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }
        sealed class Writer(List<string> names) : System.Resources.IResourceWriter
        {
            public void AddResource(string name, byte[]? value) => names.Add(name);
            public void AddResource(string name, object? value) => names.Add(name + " = " + value?.GetType().Name);
            public void AddResource(string name, string? value) => names.Add(name);
            public void Close() { }
            public void Dispose() { }
            public void Generate() { }
        }
    }

    sealed class Surface : DesignSurface
    {
        public readonly Resources Res = new();
        public Surface() { ServiceContainer.AddService(typeof(IResourceService), Res); }
    }

    internal static string Generate(IDesignerHost host)
    {
        var manager = new DesignerSerializationManager(host);
        using (manager.CreateSession())
        {
            var ser = (TypeCodeDomSerializer)manager.GetSerializer(host.RootComponent.GetType(), typeof(TypeCodeDomSerializer))!;
            var decl = ser.Serialize(manager, host.RootComponent, host.Container.Components.Cast<IComponent>().Where(c => c != host.RootComponent).ToList());
            if (manager.Errors.Count > 0) throw new Xunit.Sdk.XunitException(string.Join("\n", manager.Errors.Cast<object>()));
            using var w = new StringWriter();
            new Microsoft.CSharp.CSharpCodeProvider().GenerateCodeFromType(decl, w, new System.CodeDom.Compiler.CodeGeneratorOptions());
            return w.ToString();
        }
    }

    [Fact]
    public void Grid_ve_bagli_form_koda_yazilir_kaynaga_dusmez()
    {
        string? code = null; List<string>? res = null; Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                using var surface = new Surface();
                surface.BeginLoad(typeof(Form));
                var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
                var root = (Control)host.RootComponent;
                var card = (OndaCard)host.CreateComponent(typeof(OndaCard), "card1");
                card.Title = "Müşteri"; card.Icon = OndaIcons.Contact;
                root.Controls.Add(card);
                var layout = (OndaFormLayout)host.CreateComponent(typeof(OndaFormLayout), "layout1");
                card.Controls.Add(layout);
                ((OndaFormLayoutDesigner)host.GetDesigner(layout)!).GenerateFields(typeof(TasarimMusteri), bind: true);
                var grid = (OndaGrid)host.CreateComponent(typeof(OndaGrid), "grid1");
                root.Controls.Add(grid);
                ((OndaGridDesigner)host.GetDesigner(grid)!).ReplaceColumns(OndaDesignModel.ColumnsFor(typeof(TasarimMusteri)));
                foreach (var ctl in new Control[] { (Control)host.CreateComponent(typeof(OndaButton), "btn1"), (Control)host.CreateComponent(typeof(OndaSegmented), "seg1"),
                             (Control)host.CreateComponent(typeof(OndaRadio), "radio1"), (Control)host.CreateComponent(typeof(OndaSwitch), "sw1") })
                    root.Controls.Add(ctl);
                code = Generate(host);
                res = surface.Res.Names;
            }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(error);
        // TrayLocation: Visual Studio'nun bileşen tepsisindeki konumu her zaman .resx'e üst veri olarak yazar (beklenen)
        var leaked = res!.Where(n => !n.Contains(".TrayLocation")).ToList();
        Assert.True(leaked.Count == 0, "Kaynağa düşen değerler: " + string.Join(", ", leaked));
        Assert.Contains("new Onda.OndaGridColumn()", code);
        Assert.Contains("SetLayoutLabel(this.txtMusteriAdi, \"Müşteri adı\")", code);
        Assert.Contains("DataBindings.Add(new System.Windows.Forms.Binding(\"Text\"", code);
        Assert.Contains("typeof(Onda.Tests.TasarimMusteri)", code);
    }
}

public class RuntimeColumnTests
{
    public class Satir
    {
        public int SiparisNo { get; set; }
        public string MusteriAdi { get; set; } = "";
        public decimal ToplamTutar { get; set; }
        public decimal Oran { get; set; }
        public DateTime Tarih { get; set; }
    }

    [Fact]
    public void Calisma_zamaninda_uretilen_kolonlar_tasarimci_kurallarini_kullanir()
    {
        using var g = new OndaGrid();
        g.DataSource = new List<Satir> { new() };
        Assert.Equal("Musteri Adi", g.Columns.Single(c => c.Field == "MusteriAdi").Caption);
        Assert.Equal(OndaColumnKind.Money, g.Columns.Single(c => c.Field == "ToplamTutar").Kind);
        Assert.Equal(OndaColumnKind.Number, g.Columns.Single(c => c.Field == "Oran").Kind);
        Assert.Equal(OndaColumnKind.Date, g.Columns.Single(c => c.Field == "Tarih").Kind);
    }
}
