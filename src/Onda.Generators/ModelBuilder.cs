using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Onda.Generators;

/// <summary>[OndaForm] sınıfının sembollerinden eşitlenebilir model ve tanılar çıkarır.</summary>
internal static class ModelBuilder
{
    const string FieldAttr = "Onda.OndaFieldAttribute";
    const string ColumnAttr = "Onda.OndaColumnAttribute";
    const string IgnoreAttr = "Onda.OndaIgnoreAttribute";

    /// <summary>Okunan [OndaField] değerleri.</summary>
    sealed class FieldOptions
    {
        public string? Label, Suffix, Group, Help;
        public int? Order;
        public FieldKind Kind;
        public bool? Required;
        public bool ReadOnly, Span;
        public string[]? Choices;
        public Location? Location;
    }

    /// <summary>Okunan [OndaColumn] değerleri.</summary>
    sealed class ColumnOptions
    {
        public string? Header, Format;
        public int? Order;
        public int Width;
        public CellKind Kind;
        public bool Fill, Total, Hidden;
        public Location? Location;
    }

    public static FormModel? Build(GeneratorAttributeSyntaxContext ctx, CancellationToken ct)
    {
        if (ctx.TargetSymbol is not INamedTypeSymbol type) return null;
        var compilation = ctx.SemanticModel.Compilation;
        var diags = new List<DiagnosticInfo>();
        var classLoc = type.Locations.FirstOrDefault();
        var formAttr = ctx.Attributes.FirstOrDefault();
        var formLoc = formAttr?.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() ?? classLoc;

        // ---- [OndaForm] ----
        string? title = null;
        int columns = 2;
        if (formAttr != null)
        {
            if (formAttr.ConstructorArguments.Length == 1 && formAttr.ConstructorArguments[0].Value is string t) title = t;
            foreach (var kv in formAttr.NamedArguments)
            {
                if (kv.Key == "Title" && kv.Value.Value is string s) title = s;
                else if (kv.Key == "Columns" && kv.Value.Value is int c) columns = c;
            }
        }
        if (columns < 1 || columns > 4)
        {
            int used = columns < 1 ? 1 : 4;
            diags.Add(DiagnosticInfo.Create(OndaDiagnostics.ColumnsOutOfRange, formLoc, Str(columns), Str(used)));
            columns = used;
        }

        // ---- sınıf uygun mu ----
        string? reason = null;
        if (type.IsGenericType) reason = "generic classes are not supported";
        else if (type.IsStatic) reason = "static classes have no instances";
        else if (!IsReachable(type)) reason = "the class and its containing types must be public or internal";
        bool canGenerate = reason == null;
        if (reason != null) diags.Add(DiagnosticInfo.Create(OndaDiagnostics.ClassNotSupported, classLoc, type.Name, reason));

        // ---- özellikler: taban sınıftan türeyene, tanım sırasıyla ----
        var chain = new List<INamedTypeSymbol>();
        for (var t = type; t != null && t.SpecialType != SpecialType.System_Object; t = t.BaseType) chain.Insert(0, t);
        var props = new List<IPropertySymbol>();
        var indexOf = new Dictionary<string, int>();
        foreach (var t in chain)
        {
            foreach (var m in t.GetMembers())
            {
                if (m is not IPropertySymbol p || p.IsStatic || p.IsIndexer || !p.CanBeReferencedByName) continue;
                if (p.GetMethod == null || !compilation.IsSymbolAccessibleWithin(p, compilation.Assembly) ||
                    !compilation.IsSymbolAccessibleWithin(p.GetMethod, compilation.Assembly)) continue;
                if (indexOf.TryGetValue(p.Name, out int i)) props[i] = p;   // override/new: en türemiş olan
                else { indexOf[p.Name] = props.Count; props.Add(p); }
            }
        }

        var fields = new List<(FieldModel Model, int? Order, int Index)>();
        var cols = new List<(ColumnModel Model, int? Order, int Index, bool ExplicitFill, int? ColumnOrder)>();
        bool anyFill = false;

        for (int index = 0; index < props.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            var p = props[index];
            AttributeData? fa = null, ca = null;
            bool ignore = false;
            foreach (var a in p.GetAttributes())
            {
                string? n = a.AttributeClass?.ToDisplayString();
                if (n == FieldAttr) fa = a;
                else if (n == ColumnAttr) ca = a;
                else if (n == IgnoreAttr) ignore = true;
            }
            if (ignore) continue;

            var fo = fa != null ? ReadField(fa, ct) : null;
            var co = ca != null ? ReadColumn(ca, ct) : null;
            var propLoc = p.Locations.FirstOrDefault();
            var (value, underlying, nullable) = Classify(p.Type);
            string typeDisplay = p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            string label = !string.IsNullOrEmpty(fo?.Label) ? fo!.Label! : Naming.Humanize(p.Name);

            // alanın "anlamı" (kolon için de kullanılır): açık Kind, yoksa türden/addan tahmin
            FieldKind kind = fo != null && fo.Kind != FieldKind.Auto ? fo.Kind : GuessKind(value, p.Name);

            // ---------------- form alanı ----------------
            bool hasSetter = p.SetMethod != null && !p.SetMethod.IsInitOnly &&
                             compilation.IsSymbolAccessibleWithin(p.SetMethod, compilation.Assembly);
            bool fieldOk = true;
            if (fo != null && (value == ValueKind.Other || value == ValueKind.Unsupported))
            {
                diags.Add(DiagnosticInfo.Create(OndaDiagnostics.UnsupportedType, fo.Location ?? propLoc, p.Name, typeDisplay));
                fieldOk = false;
            }
            else if (fo == null && (!hasSetter || value == ValueKind.Other || value == ValueKind.Unsupported))
            {
                fieldOk = false;   // öznitelik yoksa yalnız düzenlenebilir, desteklenen özellikler forma girer
            }
            else if (fo != null && fo.Kind != FieldKind.Auto && !FieldCompatible(fo.Kind, value))
            {
                diags.Add(DiagnosticInfo.Create(OndaDiagnostics.KindMismatch, fo.Location ?? propLoc, fo.Kind.ToString(), p.Name, typeDisplay));
                fieldOk = false;
            }

            if (fieldOk)
            {
                if (fo != null && !hasSetter && !fo.ReadOnly)
                    diags.Add(DiagnosticInfo.Create(OndaDiagnostics.NoSetter, fo.Location ?? propLoc, p.Name));

                var choices = fo?.Choices ?? new string[0];
                var labels = new List<string>();
                var members = new List<string>();
                if (kind == FieldKind.Choice && value == ValueKind.String && choices.Length == 0)
                {
                    diags.Add(DiagnosticInfo.Create(OndaDiagnostics.ChoiceWithoutChoices, fo?.Location ?? propLoc, p.Name));
                    fieldOk = false;
                }
                else if (kind == FieldKind.Choice && value == ValueKind.Enum)
                {
                    var seen = new HashSet<object>();
                    foreach (var f in underlying.GetMembers().OfType<IFieldSymbol>())
                        if (f.HasConstantValue && f.ConstantValue != null && seen.Add(f.ConstantValue)) members.Add(f.Name);
                    if (choices.Length > 0 && choices.Length != members.Count)
                        diags.Add(DiagnosticInfo.Create(OndaDiagnostics.ChoicesCountMismatch, fo?.Location ?? propLoc,
                            p.Name, Str(choices.Length), underlying.Name, Str(members.Count)));
                    labels.AddRange(choices.Length == members.Count && choices.Length > 0 ? choices : members.ToArray());
                }
                else if (kind == FieldKind.Choice)
                {
                    labels.AddRange(choices.Distinct());
                }
                else if (choices.Length > 0)
                {
                    diags.Add(DiagnosticInfo.Create(OndaDiagnostics.ChoicesIgnored, fo?.Location ?? propLoc, p.Name));
                }

                if (fieldOk)
                {
                    var editor = kind switch
                    {
                        FieldKind.Date => EditorKind.DatePicker,
                        FieldKind.Bool => EditorKind.Switch,
                        FieldKind.Choice => EditorKind.ComboBox,
                        _ => EditorKind.TextBox,
                    };
                    // boş bırakılamayan tarih (DateTime, DateOnly) varsayılan olarak zorunlu
                    bool required = fo?.Required ?? ((value == ValueKind.DateTime || value == ValueKind.DateOnly) && !nullable);
                    var model = new FieldModel(
                        p.Name, label, editor, kind, value,
                        underlying.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                        nullable,
                        value == ValueKind.String && p.NullableAnnotation == NullableAnnotation.Annotated,
                        required,
                        fo?.ReadOnly == true || !hasSetter,
                        hasSetter,
                        Empty(fo?.Suffix), Empty(fo?.Group), fo?.Span == true || kind == FieldKind.Multiline,
                        new EquatableArray<string>(labels), new EquatableArray<string>(members),
                        Empty(fo?.Help));
                    fields.Add((model, fo?.Order, index));
                }
            }

            // ---------------- tablo kolonu ----------------
            bool colOk = co != null || (value != ValueKind.Other && value != ValueKind.Unsupported && kind != FieldKind.Password);
            if (colOk && co != null && co.Kind != CellKind.Auto && !CellCompatible(co.Kind, value))
            {
                diags.Add(DiagnosticInfo.Create(OndaDiagnostics.KindMismatch, co.Location ?? propLoc, co.Kind.ToString(), p.Name, typeDisplay));
                colOk = false;
            }
            if (colOk)
            {
                CellKind ck = co != null && co.Kind != CellKind.Auto ? co.Kind : GuessCell(value, kind, p.Name);
                string header = !string.IsNullOrEmpty(co?.Header) ? co!.Header! : label;
                int width = co != null && co.Width > 0 ? co.Width : DefaultWidth(ck);
                bool fill = co?.Fill == true;
                anyFill |= fill;
                cols.Add((new ColumnModel(p.Name, header, width, ck, fill, co?.Total == true, co?.Hidden == true, Empty(co?.Format)),
                    co?.Order ?? fo?.Order, index, fill, co?.Order));
            }
        }

        // ---- sıralama: Order verilenler önce (Order'a göre), sonra tanım sırası ----
        CheckDuplicates(diags, "Fields", fields.Select(f => (f.Model.Name, f.Order, (Location?)null)).ToList(), classLoc);
        CheckDuplicates(diags, "Columns", cols.Select(c => (c.Model.Name, c.ColumnOrder, (Location?)null)).ToList(), classLoc);
        var orderedFields = fields.OrderBy(f => f.Order.HasValue ? 0 : 1).ThenBy(f => f.Order ?? 0).ThenBy(f => f.Index).Select(f => f.Model).ToList();
        var orderedCols = cols.OrderBy(c => c.Order.HasValue ? 0 : 1).ThenBy(c => c.Order ?? 0).ThenBy(c => c.Index).Select(c => c.Model).ToList();

        // hiçbir kolonda Fill yoksa ilk görünür metin kolonu kalan genişliği alsın (sağda boşluk kalmasın)
        if (!anyFill)
        {
            int fi = orderedCols.FindIndex(c => c.Kind == CellKind.Text && !c.Hidden);
            if (fi >= 0) orderedCols[fi] = orderedCols[fi] with { Fill = true };
        }

        if (canGenerate && orderedFields.Count == 0)
            diags.Add(DiagnosticInfo.Create(OndaDiagnostics.NoFields, classLoc, type.Name));

        var names = new List<string>();
        for (var t = type; t != null; t = t.ContainingType) names.Insert(0, t.Name);
        bool isPublic = true;
        for (var t = type; t != null; t = t.ContainingType) isPublic &= t.DeclaredAccessibility == Accessibility.Public;

        return new FormModel(
            type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            string.Join("_", names) + "OndaForm",
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            type.Name,
            isPublic,
            !string.IsNullOrEmpty(title) ? title! : Naming.Humanize(type.Name),
            columns,
            canGenerate,
            new EquatableArray<FieldModel>(orderedFields),
            new EquatableArray<ColumnModel>(orderedCols),
            new EquatableArray<DiagnosticInfo>(diags),
            LocationInfo.From(classLoc));
    }

    // ---------------- yardımcılar ----------------

    static string Str(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
    static string? Empty(string? s) => string.IsNullOrEmpty(s) ? null : s;

    static void CheckDuplicates(List<DiagnosticInfo> diags, string what, List<(string Name, int? Order, Location? Loc)> items, Location? loc)
    {
        foreach (var g in items.Where(i => i.Order.HasValue).GroupBy(i => i.Order!.Value))
        {
            var list = g.ToList();
            if (list.Count > 1)
                diags.Add(DiagnosticInfo.Create(OndaDiagnostics.DuplicateOrder, loc, what, list[0].Name, list[1].Name, Str(g.Key)));
        }
    }

    /// <summary>Sınıf ve içinde bulunduğu sınıflar üretilen koddan erişilebilir mi (public/internal)?</summary>
    static bool IsReachable(INamedTypeSymbol type)
    {
        for (var t = type; t != null; t = t.ContainingType)
            if (t.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal)) return false;
        return true;
    }

    /// <summary>Türün sınıfı, Nullable&lt;T&gt; ise içteki tür ve null olabilirliği.</summary>
    internal static (ValueKind Kind, ITypeSymbol Underlying, bool Nullable) Classify(ITypeSymbol type)
    {
        bool nullable = false;
        var t = type;
        if (t is INamedTypeSymbol n && n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            t = n.TypeArguments[0];
            nullable = true;
        }
        if (t.TypeKind == TypeKind.Enum) return (ValueKind.Enum, t, nullable);
        var kind = t.SpecialType switch
        {
            SpecialType.System_String => ValueKind.String,
            SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 => ValueKind.Integral,
            SpecialType.System_Decimal => ValueKind.Decimal,
            SpecialType.System_Single or SpecialType.System_Double => ValueKind.Floating,
            SpecialType.System_DateTime => ValueKind.DateTime,
            SpecialType.System_Boolean => ValueKind.Bool,
            _ => t.ToDisplayString() == "System.DateOnly" ? ValueKind.DateOnly : ValueKind.Other,
        };
        if (t.TypeKind == TypeKind.Error) kind = ValueKind.Unsupported;
        return (kind, t, nullable);
    }

    static FieldKind GuessKind(ValueKind value, string name) => value switch
    {
        ValueKind.String => Naming.GuessTextKind(name),
        ValueKind.Integral => FieldKind.Integer,
        ValueKind.Decimal or ValueKind.Floating => Naming.IsMoneyName(name) ? FieldKind.Money : FieldKind.Decimal,
        ValueKind.DateTime or ValueKind.DateOnly => FieldKind.Date,
        ValueKind.Bool => FieldKind.Bool,
        ValueKind.Enum => FieldKind.Choice,
        _ => FieldKind.Text,
    };

    static CellKind GuessCell(ValueKind value, FieldKind kind, string name)
    {
        if (kind == FieldKind.Money && value is ValueKind.Decimal or ValueKind.Floating or ValueKind.Integral) return CellKind.Money;
        return value switch
        {
            ValueKind.Integral => CellKind.Number,
            ValueKind.Decimal or ValueKind.Floating => Naming.IsMoneyName(name) ? CellKind.Money : CellKind.Number,
            ValueKind.DateTime or ValueKind.DateOnly => CellKind.Date,
            ValueKind.Bool => CellKind.Check,
            ValueKind.Enum => CellKind.Badge,
            _ => CellKind.Text,
        };
    }

    internal static bool FieldCompatible(FieldKind kind, ValueKind value) => kind switch
    {
        FieldKind.Text or FieldKind.Tckn or FieldKind.Vkn or FieldKind.Iban or FieldKind.Phone or FieldKind.Email
            or FieldKind.Multiline or FieldKind.Password => value == ValueKind.String,
        FieldKind.Choice => value is ValueKind.String or ValueKind.Enum,
        FieldKind.Integer => value is ValueKind.Integral or ValueKind.String,
        FieldKind.Decimal or FieldKind.Money => value is ValueKind.Integral or ValueKind.Decimal or ValueKind.Floating or ValueKind.String,
        FieldKind.Date => value is ValueKind.DateTime or ValueKind.DateOnly,
        FieldKind.Bool => value == ValueKind.Bool,
        _ => true,
    };

    internal static bool CellCompatible(CellKind kind, ValueKind value) => kind switch
    {
        CellKind.Number or CellKind.Money or CellKind.Progress => value is ValueKind.Integral or ValueKind.Decimal or ValueKind.Floating,
        CellKind.Date => value is ValueKind.DateTime or ValueKind.DateOnly,
        CellKind.Check => value == ValueKind.Bool,
        _ => true,
    };

    internal static int DefaultWidth(CellKind kind) => kind switch
    {
        CellKind.Number => 100,
        CellKind.Money => 130,
        CellKind.Date => 110,
        CellKind.Check => 80,
        CellKind.Badge => 110,
        CellKind.Progress => 140,
        _ => 160,
    };

    static FieldOptions ReadField(AttributeData a, CancellationToken ct)
    {
        var o = new FieldOptions { Location = a.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() };
        if (a.ConstructorArguments.Length == 1 && a.ConstructorArguments[0].Value is string l) o.Label = l;
        foreach (var kv in a.NamedArguments)
        {
            var v = kv.Value;
            switch (kv.Key)
            {
                case "Label": o.Label = v.Value as string; break;
                case "Order": if (v.Value is int ord) o.Order = ord; break;
                case "Kind": if (v.Value is int k) o.Kind = (FieldKind)k; break;
                case "Required": if (v.Value is bool r) o.Required = r; break;
                case "ReadOnly": o.ReadOnly = v.Value is true; break;
                case "Suffix": o.Suffix = v.Value as string; break;
                case "Group": o.Group = v.Value as string; break;
                case "Span": o.Span = v.Value is true; break;
                case "Help": o.Help = v.Value as string; break;
                case "Choices":
                    if (v.Kind == TypedConstantKind.Array && !v.IsNull)
                        o.Choices = v.Values.Select(x => x.Value as string).Where(x => !string.IsNullOrEmpty(x)).Select(x => x!).ToArray();
                    break;
            }
        }
        return o;
    }

    static ColumnOptions ReadColumn(AttributeData a, CancellationToken ct)
    {
        var o = new ColumnOptions { Location = a.ApplicationSyntaxReference?.GetSyntax(ct).GetLocation() };
        if (a.ConstructorArguments.Length == 1 && a.ConstructorArguments[0].Value is string h) o.Header = h;
        foreach (var kv in a.NamedArguments)
        {
            var v = kv.Value;
            switch (kv.Key)
            {
                case "Header": o.Header = v.Value as string; break;
                case "Width": if (v.Value is int w) o.Width = w; break;
                case "Order": if (v.Value is int ord) o.Order = ord; break;
                case "Kind": if (v.Value is int k) o.Kind = (CellKind)k; break;
                case "Fill": o.Fill = v.Value is true; break;
                case "Total": o.Total = v.Value is true; break;
                case "Hidden": o.Hidden = v.Value is true; break;
                case "Format": o.Format = v.Value as string; break;
            }
        }
        return o;
    }
}
