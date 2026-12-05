using System.ComponentModel;
using System.ComponentModel.Design;
using Xunit;

namespace Onda.Tests;

/// <summary>
/// Visual Studio tasarımcısı: araç kutusundaki her kontrol tasarım yüzeyine eklenebilmeli ve temadan gelen değerler
/// (saydam arka plan, tema yazı tipi, tema renkleri) InitializeComponent'e yazılmamalı. Yazılırsa uygulama koyu temada
/// açıldığında etiketler/paneller açık temanın renginde kalır.
/// </summary>
[Collection("Motion")]
public class DesignerTests
{
    static IEnumerable<Type> ToolboxTypes() =>
        typeof(OndaButton).Assembly.GetExportedTypes()
            .Where(t => typeof(Control).IsAssignableFrom(t) && !t.IsAbstract && !typeof(Form).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
            .Where(t => !(TypeDescriptor.GetAttributes(t)[typeof(ToolboxItemAttribute)] is ToolboxItemAttribute a && a.Equals(ToolboxItemAttribute.None)));

    public static IEnumerable<object[]> Types() => ToolboxTypes().Select(t => new object[] { t.Name });

    static Type Find(string name) => ToolboxTypes().First(t => t.Name == name);

    [Fact]
    public void Arac_kutusunda_kontroller_var()
    {
        var names = ToolboxTypes().Select(t => t.Name).ToList();
        Assert.True(names.Count >= 35, string.Join(", ", names));
        Assert.Contains("OndaGrid", names);
        Assert.Contains("OndaSignaturePad", names);
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void Tema_degerleri_koda_yazilmaz(string typeName)
    {
        using var c = (Control)Activator.CreateInstance(Find(typeName))!;
        var props = TypeDescriptor.GetProperties(c);
        foreach (var name in new[] { "BackColor", "Font", "ForeColor" })
        {
            var p = props[name];
            if (p == null || p.SerializationVisibility == DesignerSerializationVisibility.Hidden) continue;
            Assert.False(p.ShouldSerializeValue(c), $"{typeName}.{name} tasarımcı koduna yazılıyor ({p.GetValue(c)})");
        }
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void Dil_metinleri_koda_yazilmaz(string typeName)
    {
        // Varsayılan metinler OndaStrings'ten gelir; koda yazılırsa OndaStrings.English() ile açılan uygulamada Türkçe kalır
        using var c = (Control)Activator.CreateInstance(Find(typeName))!;
        var props = TypeDescriptor.GetProperties(c);
        var offenders = new List<string>();
        foreach (PropertyDescriptor p in props)
        {
            if (p.PropertyType != typeof(string) || p.IsReadOnly || p.Name is "Text" or "Name") continue;
            if (p.SerializationVisibility == DesignerSerializationVisibility.Hidden) continue;
            if (p.ShouldSerializeValue(c) && !string.IsNullOrEmpty(p.GetValue(c) as string)) offenders.Add($"{p.Name}=\"{p.GetValue(c)}\"");
        }
        Assert.True(offenders.Count == 0, $"{typeName}: " + string.Join(", ", offenders));
    }

    [Theory]
    [MemberData(nameof(Types))]
    public void Tasarim_yuzeyine_eklenir(string typeName)
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                using var surface = new DesignSurface(typeof(UserControl));
                var host = (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;
                var comp = (Control)host.CreateComponent(Find(typeName));
                ((Control)host.RootComponent).Controls.Add(comp);
                _ = surface.View;
            }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(error);
    }

    [Fact]
    public void Elle_degistirilen_deger_yazilir()
    {
        using var label = new OndaLabel();
        var fore = TypeDescriptor.GetProperties(label)["ForeColor"]!;
        Assert.False(fore.ShouldSerializeValue(label));
        label.ForeColor = Color.Crimson;
        Assert.True(fore.ShouldSerializeValue(label));
        fore.ResetValue(label);
        Assert.False(fore.ShouldSerializeValue(label));

        using var button = new OndaButton();
        var back = TypeDescriptor.GetProperties(button)["BackColor"]!;
        button.BackColor = Color.Gold;
        Assert.True(back.ShouldSerializeValue(button));
        back.ResetValue(button);
        Assert.Equal(Color.Transparent, button.BackColor);
    }

    [Fact]
    public void ToolboxIcons_ResolveForEveryPublicControl()
    {
        var asm = typeof(OndaButton).Assembly;
        var missing = new List<string>();
        foreach (var t in asm.GetExportedTypes().Where(t => !t.IsAbstract && !t.IsGenericType && typeof(Control).IsAssignableFrom(t)
                     && !typeof(Form).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null
                     && t != typeof(OndaTabPage) && t != typeof(OndaWizardStep)))
        {
            var attr = (System.Drawing.ToolboxBitmapAttribute)TypeDescriptor.GetAttributes(t)[typeof(System.Drawing.ToolboxBitmapAttribute)]!;
            if (attr == System.Drawing.ToolboxBitmapAttribute.Default || attr.GetImage(t) is not { Width: 16 }) missing.Add(t.Name);
        }
        Assert.Empty(missing);
    }
}
