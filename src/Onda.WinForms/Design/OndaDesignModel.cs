using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Data;
using System.Globalization;
using System.Text;

namespace Onda.Design;

/// <summary>
/// Tasarımcı ve çalışma zamanı ortak modeli: bir veri sınıfının özelliklerinden grid kolonu ve form alanı tarifleri çıkarır.
/// Tasarımcı (akıllı etiketler) ve <see cref="OndaGrid"/>'in kolon üretimi aynı kuralları kullanır.
/// </summary>
internal static class OndaDesignModel
{
    /// <summary>Kolon/alan üretilecek özellikler: okunabilir, basit türde, [Browsable(false)] olmayan.</summary>
    internal static IEnumerable<PropertyDescriptor> UsableProperties(PropertyDescriptorCollection? props)
    {
        if (props == null) yield break;
        foreach (PropertyDescriptor p in props)
        {
            if (!p.IsBrowsable) continue;
            if (!IsSimple(p.PropertyType)) continue;
            yield return p;
        }
    }

    /// <summary>Grid hücresine/forma tek değer olarak sığan tür mü (koleksiyon ve karmaşık sınıflar değil).</summary>
    internal static bool IsSimple(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime)
            || t == typeof(DateTimeOffset) || t == typeof(TimeSpan) || t == typeof(Guid);
    }

    static bool IsWhole(Type t) => t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte)
        || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

    static bool IsFraction(Type t) => t == typeof(decimal) || t == typeof(double) || t == typeof(float);

    /// <summary>Kolon türü: para gibi görünen ondalık alanlar Money, tam sayılar/ondalıklar Number, bool Check, tarih Date.</summary>
    internal static OndaColumnKind KindFor(PropertyDescriptor p)
    {
        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        if (t == typeof(bool)) return OndaColumnKind.Check;
        if (t == typeof(DateTime) || t == typeof(DateTimeOffset)) return OndaColumnKind.Date;
        if (t == typeof(decimal) && LooksLikeMoney(p.Name)) return OndaColumnKind.Money;
        if (IsWhole(t) || IsFraction(t)) return OndaColumnKind.Number;
        return OndaColumnKind.Text;
    }

    static readonly string[] MoneyWords = { "tutar", "fiyat", "bakiye", "borc", "borç", "alacak", "ucret", "ücret", "maas", "maaş", "toplam", "kdv", "iskonto",
        "price", "amount", "total", "balance", "cost", "fee", "salary", "tax", "net", "brut", "brüt" };

    static bool LooksLikeMoney(string name)
    {
        var n = OndaText.Fold(name);
        return MoneyWords.Any(w => n.Contains(OndaText.Fold(w)));
    }

    /// <summary>
    /// Özelliğin ekranda görünecek adı: [DisplayName] / [Display(Name)] varsa o, yoksa PascalCase bölünür ("MusteriAdi" → "Musteri Adi",
    /// "KDVOrani" → "KDV Orani"). Türkçe harf eklemez; ad zaten Türkçe karakterliyse olduğu gibi kalır.
    /// </summary>
    internal static string CaptionFor(PropertyDescriptor p)
    {
        if (!string.IsNullOrEmpty(p.DisplayName) && p.DisplayName != p.Name) return p.DisplayName;
        var display = p.Attributes.Cast<Attribute>().FirstOrDefault(a => a.GetType().FullName == "System.ComponentModel.DataAnnotations.DisplayAttribute");
        if (display != null)
        {
            var name = display.GetType().GetMethod("GetName")?.Invoke(display, null) as string;
            if (!string.IsNullOrEmpty(name)) return name!;
        }
        return SplitWords(p.Name);
    }

    internal static string SplitWords(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var sb = new StringBuilder(name.Length + 8);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == '_') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); continue; }
            if (i > 0 && char.IsUpper(c))
            {
                char prev = name[i - 1];
                bool nextLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                if (char.IsLower(prev) || char.IsDigit(prev) || (char.IsUpper(prev) && nextLower))
                    if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
            }
            sb.Append(c);
        }
        var s = sb.ToString().Trim();
        // "Id" kolonları kısa kalsın, "Musteri Id" → "Musteri No" demeyelim; olduğu gibi bırak
        return s.Length == 0 ? name : char.ToUpper(s[0], CultureInfo.CurrentCulture) + s.Substring(1);
    }

    /// <summary>Kolonun başlangıç genişliği (mantıksal piksel).</summary>
    internal static int WidthFor(PropertyDescriptor p, OndaColumnKind kind) => kind switch
    {
        OndaColumnKind.Check => 80,
        OndaColumnKind.Date => 120,
        OndaColumnKind.Money => 130,
        OndaColumnKind.Number => 100,
        _ => p.Name.EndsWith("Id", StringComparison.Ordinal) || p.Name.EndsWith("No", StringComparison.Ordinal) ? 90 : 160,
    };

    /// <summary>Özellikten kolon tarifi.</summary>
    internal static OndaGridColumn ColumnFor(PropertyDescriptor p)
    {
        var kind = KindFor(p);
        var col = new OndaGridColumn(p.Name, CaptionFor(p), WidthFor(p, kind), kind);
        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        if (kind == OndaColumnKind.Number && IsFraction(t)) col.Format = "N2";
        if (p.IsReadOnly) col.ReadOnly = true;
        return col;
    }

    /// <summary>Bir sınıftan bütün kolon tarifleri (ilk metin kolonu kalan genişliği doldurur).</summary>
    internal static List<OndaGridColumn> ColumnsFor(Type type) => ColumnsFor(TypeDescriptor.GetProperties(type));

    internal static List<OndaGridColumn> ColumnsFor(PropertyDescriptorCollection? props)
    {
        var cols = UsableProperties(props).Select(ColumnFor).ToList();
        var fill = cols.FirstOrDefault(c => c.Kind == OndaColumnKind.Text && !c.Field.EndsWith("Id", StringComparison.Ordinal));
        if (fill != null) fill.Fill = true;
        return cols;
    }

    // ---------------- Form alanları ----------------

    /// <summary>Bir özellik için form alanı tarifi: hangi Onda kontrolü, hangi özelliğine bağlanacağı.</summary>
    internal sealed class FieldPlan
    {
        public FieldPlan(PropertyDescriptor property, Type editorType, string bindProperty)
        {
            Property = property;
            EditorType = editorType;
            BindProperty = bindProperty;
        }

        public PropertyDescriptor Property { get; }
        public Type EditorType { get; }
        public string BindProperty { get; }
        public string Label => CaptionFor(Property);
        public bool Required => Property.Attributes.Cast<Attribute>().Any(a => a.GetType().FullName == "System.ComponentModel.DataAnnotations.RequiredAttribute");
        public int DecimalPlaces { get; set; } = -1;
        public bool Wide { get; set; }
    }

    internal static FieldPlan? FieldFor(PropertyDescriptor p)
    {
        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        if (t == typeof(bool)) return new FieldPlan(p, typeof(OndaSwitch), nameof(OndaSwitch.Checked));
        if (t == typeof(DateTime)) return new FieldPlan(p, typeof(OndaDatePicker), nameof(OndaDatePicker.Value));
        if (t == typeof(TimeSpan)) return new FieldPlan(p, typeof(OndaTimePicker), nameof(OndaTimePicker.Value));
        if (IsWhole(t)) return new FieldPlan(p, typeof(OndaNumericUpDown), nameof(OndaNumericUpDown.Value)) { DecimalPlaces = 0 };
        if (IsFraction(t)) return new FieldPlan(p, typeof(OndaNumericUpDown), nameof(OndaNumericUpDown.Value)) { DecimalPlaces = 2 };
        if (t == typeof(string) || t == typeof(Guid) || t.IsEnum)
        {
            var n = OndaText.Fold(p.Name);
            bool wide = n.Contains("adres") || n.Contains("aciklama") || n.Contains("not") || n.Contains("address") || n.Contains("description");
            return new FieldPlan(p, typeof(OndaTextBox), nameof(Control.Text)) { Wide = wide };
        }
        return null;
    }

    internal static List<FieldPlan> FieldsFor(Type type)
        => UsableProperties(TypeDescriptor.GetProperties(type))
            .Where(p => !(p.IsReadOnly && p.Name.EndsWith("Id", StringComparison.Ordinal)))
            .Select(FieldFor).Where(f => f != null).Cast<FieldPlan>().ToList();

    // ---------------- Örnek veri ----------------

    /// <summary>Tasarımcıda grid'in gösterdiği örnek satırlar: kolon adlarıyla bir DataTable, kolon türüne göre değerler.</summary>
    internal static DataTable SampleTable(IEnumerable<OndaGridColumn> columns, int rows = 6)
    {
        var dt = new DataTable("OndaDesignSample") { Locale = CultureInfo.CurrentCulture };
        var cols = columns.Where(c => c.Field.Length > 0).GroupBy(c => c.Field, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
        foreach (var c in cols)
        {
            var t = c.Kind switch
            {
                OndaColumnKind.Check => typeof(bool),
                OndaColumnKind.Date => typeof(DateTime),
                OndaColumnKind.Money => typeof(decimal),
                OndaColumnKind.Number or OndaColumnKind.Progress => typeof(decimal),
                _ => typeof(string),
            };
            dt.Columns.Add(c.Field, t);
        }
        var sample = OndaStrings.Current.DesignSampleText;
        var today = DateTime.Today;
        for (int r = 0; r < rows; r++)
        {
            var row = dt.NewRow();
            foreach (var c in cols)
            {
                row[c.Field] = c.Kind switch
                {
                    OndaColumnKind.Check => r % 3 != 1,
                    OndaColumnKind.Date => today.AddDays(-r * 7 - 2),
                    OndaColumnKind.Money => Math.Round(1250.5m * (r + 1) + 37.25m * r * r, 2),
                    OndaColumnKind.Progress => (decimal)(c.ProgressMax * ((r * 17 + 25) % 100) / 100.0),
                    OndaColumnKind.Number => (decimal)(r + 1) * (c.Field.EndsWith("Id", StringComparison.Ordinal) ? 1 : 12),
                    _ => $"{c.Caption} {sample} {r + 1}",
                };
            }
            dt.Rows.Add(row);
        }
        return dt;
    }

    // ---------------- Tür keşfi ----------------

    /// <summary>
    /// Tasarımcının "Veri sınıfı" listesi: projede derlenmiş, public, soyut olmayan ve en az bir basit özelliği olan sınıflar.
    /// Sistem, Microsoft ve Onda türleri, formlar ve kontroller listelenmez.
    /// </summary>
    internal static List<Type> DiscoverDataTypes(IServiceProvider? services)
    {
        var result = new List<Type>();
        var seen = new HashSet<Type>();
        IEnumerable<Type> candidates = Array.Empty<Type>();
        if (services?.GetService(typeof(ITypeDiscoveryService)) is ITypeDiscoveryService tds)
        {
            try { candidates = tds.GetTypes(typeof(object), true).OfType<Type>().ToList(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Onda tasarımcı: tür keşfi başarısız: " + ex.Message); }
        }
        foreach (var t in candidates)
        {
            if (!seen.Add(t) || !IsDataType(t)) continue;
            result.Add(t);
        }
        result.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
        return result;
    }

    internal static bool IsDataType(Type t)
    {
        if (!t.IsClass || t.IsAbstract || !t.IsPublic || t.IsGenericTypeDefinition) return false;
        var ns = t.Namespace ?? "";
        var asm = t.Assembly.GetName().Name ?? "";
        if (asm is "Onda.WinForms" or "Onda.Core" or "Onda.Web") return false;
        if (ns.StartsWith("System", StringComparison.Ordinal)
            || ns.StartsWith("Microsoft", StringComparison.Ordinal) || ns.StartsWith("MS.", StringComparison.Ordinal)) return false;
        if (typeof(IComponent).IsAssignableFrom(t) || typeof(Delegate).IsAssignableFrom(t) || typeof(Attribute).IsAssignableFrom(t)
            || typeof(Exception).IsAssignableFrom(t) || typeof(IEnumerable).IsAssignableFrom(t) || typeof(EventArgs).IsAssignableFrom(t)) return false;
        if (t.Name.StartsWith("<", StringComparison.Ordinal) || t.Name == "Program" || t.Name == "Resources" || t.Name == "Settings") return false;
        try { return UsableProperties(TypeDescriptor.GetProperties(t)).Any(); }
        catch (Exception) { return false; } // yüklenemeyen bağımlılık: listede gösterme
    }

    /// <summary>Tür adından türü bulur (tasarımcıda ITypeResolutionService, yoksa yüklü derlemeler).</summary>
    internal static Type? ResolveType(IServiceProvider? services, string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (services?.GetService(typeof(ITypeResolutionService)) is ITypeResolutionService trs)
        {
            try { var t = trs.GetType(name!, false); if (t != null) return t; }
            catch (Exception) { /* aşağıda yüklü derlemelerde ara */ }
        }
        foreach (var t in DiscoverDataTypes(services)) if (t.FullName == name || t.Name == name) return t;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type? t = null;
            try { t = asm.GetType(name!, false); } catch (Exception) { }
            if (t != null) return t;
        }
        return null;
    }
}
