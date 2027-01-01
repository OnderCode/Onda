using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Onda.DocGen;

/// <summary>
/// Onda API başvurusunu üretir: her kontrol, bileşen ve yardımcı sınıf için docs/api/&lt;Tür&gt;.md
/// (özellikler, olaylar, metotlar, ilgili sabit listeleri ve olay bağımsız değişkenleri) ve docs/api/README.md dizini.
/// Açıklamalar koddaki XML belgelerinden gelir; yalnız açık çekirdek (src/*/bin) DLL'leri okunur.
/// Kullanım: dotnet run --project tools/Onda.DocGen -c Release [-- depo-kökü]; HTML kılavuz için -- --html çıktı-klasörü
/// </summary>
static class Program
{
    static readonly Dictionary<string, XElement> Docs = new(StringComparer.Ordinal);
    static readonly List<(string File, string Heading)> GuideHeadings = new();
    static HashSet<Type> PageTypes = new();
    static string Root = "";
    static readonly List<string> MissingIds = new();
    static Type? Current;

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--html") return Html.Run(FindRoot(), args[1]);
        Root = args.Length > 0 ? Path.GetFullPath(args[0]) : FindRoot();
        string bin = Path.Combine(Root, "src", "Onda.WinForms", "bin", "Release", "net10.0-windows");
        string winforms = Path.Combine(bin, "Onda.WinForms.dll");
        if (!File.Exists(winforms)) { Console.Error.WriteLine("Önce derleyin: dotnet build src/Onda.WinForms -c Release (" + winforms + " yok)"); return 1; }

        var asmW = Assembly.LoadFrom(winforms);
        var asmC = Assembly.LoadFrom(Path.Combine(bin, "Onda.Core.dll"));
        foreach (var x in new[] { "Onda.WinForms.xml", "Onda.Core.xml" }) LoadXml(Path.Combine(bin, x));
        LoadGuides();

        var all = asmW.GetExportedTypes().Concat(asmC.GetExportedTypes()).Where(t => !t.IsNested || t.IsNestedPublic).ToList();
        PageTypes = all.Where(IsPageType).ToHashSet();

        string outDir = Path.Combine(Root, "docs", "api");
        if (Directory.Exists(outDir)) foreach (var f in Directory.GetFiles(outDir, "*.md")) File.Delete(f);
        Directory.CreateDirectory(outDir);

        int members = 0, missing = 0;
        foreach (var t in PageTypes.OrderBy(t => t.Name))
        {
            var (text, m, miss) = Page(t);
            members += m; missing += miss;
            File.WriteAllText(Path.Combine(outDir, FileName(t)), text, new UTF8Encoding(false));
        }
        File.WriteAllText(Path.Combine(outDir, "README.md"), Index(asmC), new UTF8Encoding(false));
        Console.WriteLine($"{PageTypes.Count} sayfa, {members} üye, açıklaması eksik: {missing}");
        if (Environment.GetEnvironmentVariable("ONDA_DOCGEN_MISSING") is { Length: > 0 } mf) File.WriteAllLines(mf, MissingIds);
        return 0;
    }

    static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Onda.slnx"))) d = d.Parent;
        return d?.FullName ?? Directory.GetCurrentDirectory();
    }

    // ---------------- Hangi türler sayfa olur ----------------

    static bool IsPageType(Type t)
    {
        if (t.IsNested || t.IsEnum || t.IsInterface && !t.Name.StartsWith("IOnda", StringComparison.Ordinal)) return false;
        if (typeof(Delegate).IsAssignableFrom(t)) return false;
        if (typeof(EventArgs).IsAssignableFrom(t)) return false;
        if (t.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never) return false;
        if (t.Name.EndsWith("Collection", StringComparison.Ordinal)) return false;
        // yalnız dahili çizim yardımcıları (Gfx, ColorX) başvuruda yer almaz
        if (t.Name is "Gfx" or "ColorX" or "MathX") return false;
        return true;
    }

    static string Category(Type t)
    {
        if (t.Assembly.GetName().Name == "Onda.Core") return "Onda.Core (arayüzden bağımsız)";
        if (typeof(Form).IsAssignableFrom(t)) return "Pencereler";
        if (typeof(Control).IsAssignableFrom(t)) return t.IsAbstract ? "Temel sınıflar" : "Kontroller";
        if (typeof(Component).IsAssignableFrom(t)) return "Bileşenler";
        if (t.IsAbstract && t.IsSealed) return "Statik yardımcılar";
        return "Modeller ve yardımcı türler";
    }

    static readonly string[] CategoryOrder =
        { "Kontroller", "Pencereler", "Bileşenler", "Statik yardımcılar", "Modeller ve yardımcı türler", "Temel sınıflar", "Onda.Core (arayüzden bağımsız)" };

    static string FileName(Type t) => CleanName(t) + ".md";
    static string CleanName(Type t) => Regex.Replace(t.Name, "`\\d+$", "");

    // ---------------- Sayfa ----------------

    static (string Text, int Members, int Missing) Page(Type t)
    {
        Current = t;
        var sb = new StringBuilder();
        int count = 0, missing = 0;
        bool strings = t.Name == "OndaStrings";
        string title = TypeTitle(t);
        sb.AppendLine("# " + title).AppendLine();
        string summary = Summary("T:" + DocId(t));
        if (summary.Length > 0) sb.AppendLine(summary).AppendLine();
        string remarks = Remarks("T:" + DocId(t));
        if (remarks.Length > 0) sb.AppendLine(remarks).AppendLine();

        var info = new List<string> { "**Paket:** `" + t.Assembly.GetName().Name + "`" };
        var chain = BaseChain(t);
        if (chain.Count > 0) info.Add("**Türediği sınıf:** " + string.Join(" → ", chain.Select(LinkType)));
        var ifaces = t.GetInterfaces().Where(i => i.Namespace == "Onda" && i.IsPublic && i.Name != "IOndaAccessible").Select(LinkType).ToList();
        if (ifaces.Count > 0) info.Add("**Arayüzler:** " + string.Join(", ", ifaces));
        foreach (var g in GuideLinks(t)) info.Add("**Kılavuz:** " + g);
        sb.AppendLine(string.Join("  \n", info)).AppendLine();

        object? sample = CreateSample(t);
        var related = new SortedDictionary<string, Type>(StringComparer.Ordinal);

        // Özellikler
        var props = t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(p => p.GetIndexParameters().Length == 0 && Visible(p) && (p.GetMethod?.IsPublic == true || p.SetMethod?.IsPublic == true))
            .Where(p => !IsInheritedOverride(p.GetMethod ?? p.SetMethod!, "P:" + DocId(t) + "." + p.Name))
            .OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        if (props.Count > 0)
        {
            sb.AppendLine("## Özellikler").AppendLine();
            if (strings) sb.AppendLine("| Metin | Türkçe varsayılan |").AppendLine("|---|---|");
            else sb.AppendLine("| Özellik | Tür | Varsayılan | Açıklama |").AppendLine("|---|---|---|---|");
            foreach (var p in props)
            {
                string d = Summary("P:" + DocId(t) + "." + p.Name);
                if (strings && p.PropertyType == typeof(string))
                {
                    count++;
                    string v = sample != null ? (p.GetValue(sample) as string ?? "") : "";
                    sb.AppendLine($"| `{p.Name}` | {(d.Length > 0 ? d + " " : "")}{(v.Length > 0 ? "\"" + Esc(v).Replace("\n", " ") + "\"" : "—")} |");
                    continue;
                }
                if (d.Length == 0) { missing++; MissingIds.Add("P:" + DocId(t) + "." + p.Name); }
                count++;
                string name = "`" + p.Name + "`" + (p.SetMethod?.IsPublic == true ? "" : " *(salt okunur)*") + (p.GetMethod?.IsStatic == true ? " *(statik)*" : "");
                sb.AppendLine($"| {name} | {TypeRef(p.PropertyType, related)} | {Default(p, sample)} | {Cell(d)} |");
            }
            sb.AppendLine();
        }

        // Olaylar
        var events = t.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(Visible).OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
        if (events.Count > 0)
        {
            sb.AppendLine("## Olaylar").AppendLine();
            sb.AppendLine("| Olay | Bağımsız değişken | Açıklama |").AppendLine("|---|---|---|");
            foreach (var e in events)
            {
                string d = Summary("E:" + DocId(t) + "." + e.Name);
                if (d.Length == 0) { missing++; MissingIds.Add("E:" + DocId(t) + "." + e.Name); }
                count++;
                sb.AppendLine($"| `{e.Name}`{(e.AddMethod?.IsStatic == true ? " *(statik)*" : "")} | {EventArgsRef(e.EventHandlerType!, related)} | {Cell(d)} |");
            }
            sb.AppendLine();
        }

        // Metotlar
        var methods = t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && !m.Name.Contains('<') && Visible(m) && m.Name is not ("Dispose" or "ToString" or "Equals" or "GetHashCode" or "Deconstruct"))
            .Where(m => !IsInheritedOverride(m, "M:" + MethodDocId(t, m)))
            .OrderBy(m => m.Name, StringComparer.Ordinal).ThenBy(m => m.GetParameters().Length).ToList();
        var ctors = t.IsAbstract ? Array.Empty<ConstructorInfo>() : t.GetConstructors().Where(c => c.GetParameters().Length > 0).ToArray();
        if (methods.Count > 0 || ctors.Length > 0)
        {
            sb.AppendLine("## Metotlar").AppendLine();
            sb.AppendLine("| Metot | Açıklama |").AppendLine("|---|---|");
            foreach (var c in ctors)
            {
                string d = Summary("M:" + DocId(t) + ".#ctor(" + string.Join(",", c.GetParameters().Select(p => ParamId(p.ParameterType))) + ")");
                count++;
                sb.AppendLine($"| `new {CleanName(t)}({Params(c.GetParameters(), related)})` | {Cell(d)} |");
            }
            foreach (var m in methods)
            {
                string d = Summary("M:" + MethodDocId(t, m));
                if (d.Length == 0) { missing++; MissingIds.Add("M:" + MethodDocId(t, m)); }
                count++;
                string ret = m.ReturnType == typeof(void) ? "" : " → " + TypeName(m.ReturnType);
                Collect(m.ReturnType, related);
                string st = m.IsStatic ? (t.IsAbstract && t.IsSealed ? "" : " *(statik)*") : "";
                sb.AppendLine($"| `{m.Name}{Generic(m)}({Params(m.GetParameters(), related)}){ret}`{st} | {Cell(d)} |");
            }
            sb.AppendLine();
        }

        // Sabit listesi değerleri (bu türün kendisi enum değil; kullandığı enum'lar) ve olay bağımsız değişkenleri
        var enums = related.Values.Where(r => r.IsEnum).ToList();
        var argTypes = related.Values.Where(r => typeof(EventArgs).IsAssignableFrom(r) && r.Namespace == "Onda").ToList();
        if (enums.Count > 0 || argTypes.Count > 0)
        {
            sb.AppendLine("## İlgili türler").AppendLine();
            foreach (var en in enums)
            {
                sb.AppendLine("### " + en.Name).AppendLine();
                string ed = Summary("T:" + DocId(en));
                if (ed.Length > 0) sb.AppendLine(ed).AppendLine();
                sb.AppendLine("| Değer | Açıklama |").AppendLine("|---|---|");
                foreach (var f in en.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (Summary("F:" + DocId(en) + "." + f.Name).Length == 0 && !MissingIds.Contains("F:" + DocId(en) + "." + f.Name)) MissingIds.Add("F:" + DocId(en) + "." + f.Name);
                    sb.AppendLine($"| `{f.Name}` | {Cell(Summary("F:" + DocId(en) + "." + f.Name))} |");
                }
                sb.AppendLine();
            }
            foreach (var a in argTypes)
            {
                sb.AppendLine("### " + TypeTitle(a)).AppendLine();
                string ad = Summary("T:" + DocId(a));
                if (ad.Length > 0) sb.AppendLine(ad).AppendLine();
                var ap = a.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.Name).ToList();
                if (ap.Count > 0)
                {
                    sb.AppendLine("| Özellik | Tür | Açıklama |").AppendLine("|---|---|---|");
                    foreach (var p in ap)
                        sb.AppendLine($"| `{p.Name}`{(p.SetMethod?.IsPublic == true ? "" : "")} | {TypeName(p.PropertyType)} | {Cell(Summary("P:" + DocId(a) + "." + p.Name))} |");
                    sb.AppendLine();
                }
            }
        }

        var baseOnda = chain.FirstOrDefault(b => PageTypes.Contains(b));
        if (baseOnda != null)
            sb.AppendLine($"> Bu sayfada yalnız `{CleanName(t)}` içinde tanımlanan üyeler var. Ortak üyeler için: {string.Join(", ", chain.Where(PageTypes.Contains).Select(LinkType))}.").AppendLine();
        sb.AppendLine("[← API başvurusu](README.md) · [Kılavuz](../README.md)");
        return (sb.ToString(), count, missing);
    }

    static string TypeTitle(Type t)
    {
        if (!t.IsGenericTypeDefinition) return t.Name;
        return CleanName(t) + "<" + string.Join(", ", t.GetGenericArguments().Select(a => a.Name)) + ">";
    }

    static List<Type> BaseChain(Type t)
    {
        var list = new List<Type>();
        for (var b = t.BaseType; b != null && b != typeof(object) && b != typeof(ValueType); b = b.BaseType)
        {
            list.Add(b.IsGenericType ? b.GetGenericTypeDefinition() : b);
            if (b.Namespace != "Onda") break;   // ilk WinForms/.NET tabanında dur
        }
        return list;
    }

    static string LinkType(Type t)
    {
        var d = t.IsGenericType ? t.GetGenericTypeDefinition() : t;
        return PageTypes.Contains(d) ? $"[{CleanName(d)}]({FileName(d)})" : "`" + TypeName(t) + "`";
    }

    static bool Visible(MemberInfo m)
    {
        if (m.GetCustomAttribute<EditorBrowsableAttribute>()?.State == EditorBrowsableState.Never) return false;
        if (m.GetCustomAttribute<ObsoleteAttribute>() != null) return false;
        return true;
    }

    /// <summary>Temel sınıftaki üyeyi yalnız ezen (kendi açıklaması olmayan ya da inheritdoc) üyeler başvuruda tekrarlanmaz.</summary>
    static bool IsInheritedOverride(MethodInfo? m, string docId)
    {
        if (m == null) return false;
        bool isOverride = m.GetBaseDefinition().DeclaringType != m.DeclaringType;
        if (!isOverride) return false;
        if (!Docs.TryGetValue(docId, out var x)) return true;
        return x.Element("inheritdoc") != null || x.Element("summary") == null;
    }

    // ---------------- Varsayılan değerler ----------------

    static object? CreateSample(Type t)
    {
        if (t.IsAbstract || t.IsGenericTypeDefinition || t.GetConstructor(Type.EmptyTypes) == null) return null;
        if (!typeof(Component).IsAssignableFrom(t) && !t.IsClass) return null;
        try { return Activator.CreateInstance(t); } catch { return null; }
    }

    static string Default(PropertyInfo p, object? sample)
    {
        var dv = p.GetCustomAttribute<DefaultValueAttribute>();
        if (dv != null) return Value(dv.Value);
        if (p.GetMethod == null || !p.GetMethod.IsPublic) return "";
        var pt = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        bool simple = pt.IsPrimitive || pt.IsEnum || pt == typeof(string) || pt == typeof(decimal) || pt == typeof(TimeSpan);
        if (!simple) return "";
        object? target = p.GetMethod.IsStatic ? null : sample;
        if (target == null && !p.GetMethod.IsStatic) return "";
        if (p.GetMethod.IsStatic) return "";   // statik değerler uygulama durumuna bağlı
        try { return Value(p.GetValue(target)); } catch { return ""; }
    }

    static string Value(object? v) => v switch
    {
        null => "`null`",
        string s when s.Length == 0 => "`\"\"`",
        string s when Guid.TryParseExact(s, "N", out _) => "", // her nesnede yeni kimlik: yazılırsa belge her üretimde değişir
        string s => "`\"" + Esc(s.Length > 40 ? s[..40] + "…" : s) + "\"`",
        bool b => b ? "`true`" : "`false`",
        Enum e => "`" + e + "`",
        float f => "`" + f.ToString(CultureInfo.InvariantCulture) + "`",
        double d => "`" + d.ToString(CultureInfo.InvariantCulture) + "`",
        decimal m => "`" + m.ToString(CultureInfo.InvariantCulture) + "`",
        IFormattable f => "`" + f.ToString(null, CultureInfo.InvariantCulture) + "`",
        _ => "`" + Esc(v.ToString() ?? "") + "`",
    };

    // ---------------- Tür adları ----------------

    static readonly Dictionary<Type, string> Aliases = new()
    {
        [typeof(string)] = "string", [typeof(int)] = "int", [typeof(long)] = "long", [typeof(bool)] = "bool", [typeof(float)] = "float",
        [typeof(double)] = "double", [typeof(decimal)] = "decimal", [typeof(object)] = "object", [typeof(char)] = "char", [typeof(byte)] = "byte",
        [typeof(void)] = "void", [typeof(short)] = "short", [typeof(uint)] = "uint", [typeof(ulong)] = "ulong",
    };

    static string TypeName(Type t)
    {
        if (t.IsByRef) return TypeName(t.GetElementType()!);
        if (Aliases.TryGetValue(t, out var a)) return a;
        if (t.IsArray) return TypeName(t.GetElementType()!) + "[]";
        var u = Nullable.GetUnderlyingType(t);
        if (u != null) return TypeName(u) + "?";
        if (t.IsGenericParameter) return t.Name;
        if (t.IsGenericType)
            return CleanName(t) + "<" + string.Join(", ", t.GetGenericArguments().Select(TypeName)) + ">";
        return t.Name;
    }

    static string TypeRef(Type t, IDictionary<string, Type> related)
    {
        Collect(t, related);
        var d = t.IsGenericType ? t.GetGenericTypeDefinition() : t;
        if (PageTypes.Contains(d) && !t.IsGenericType) return $"[{TypeName(t)}]({FileName(d)})";
        return "`" + Esc(TypeName(t)) + "`";
    }

    static void Collect(Type t, IDictionary<string, Type> related)
    {
        if (t.IsByRef || t.IsArray) { Collect(t.GetElementType()!, related); return; }
        var u = Nullable.GetUnderlyingType(t);
        if (u != null) { Collect(u, related); return; }
        if (t.IsGenericType) { foreach (var g in t.GetGenericArguments()) Collect(g, related); }
        if (t.Namespace == "Onda" && (t.IsEnum || typeof(EventArgs).IsAssignableFrom(t)) && !t.IsGenericParameter)
            related[t.Name] = t;
    }

    static string EventArgsRef(Type handler, IDictionary<string, Type> related)
    {
        var invoke = handler.GetMethod("Invoke");
        var ps = invoke?.GetParameters();
        if (ps == null || ps.Length == 0) return "—";
        var arg = ps[^1].ParameterType;
        Collect(arg, related);
        return "`" + Esc(TypeName(arg)) + "`";
    }

    static string Params(ParameterInfo[] ps, IDictionary<string, Type> related) => string.Join(", ", ps.Select(p =>
    {
        Collect(p.ParameterType, related);
        string mod = p.IsOut ? "out " : p.ParameterType.IsByRef ? "ref " : p.GetCustomAttribute<ParamArrayAttribute>() != null ? "params " : "";
        string def = p.HasDefaultValue ? " = " + Literal(p.DefaultValue) : "";
        return mod + TypeName(p.ParameterType) + " " + p.Name + def;
    }));

    static string Literal(object? v) => v switch
    {
        null => "null",
        string s => "\"" + s + "\"",
        bool b => b ? "true" : "false",
        Enum e => e.GetType().Name + "." + e,
        float f => f.ToString(CultureInfo.InvariantCulture) + "f",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    static string Generic(MethodInfo m) => m.IsGenericMethodDefinition ? "<" + string.Join(", ", m.GetGenericArguments().Select(a => a.Name)) + ">" : "";

    // ---------------- XML belge kimlikleri ----------------

    static string DocId(Type t) => (t.IsGenericType ? t.GetGenericTypeDefinition() : t).FullName!.Replace('+', '.');

    static string MethodDocId(Type t, MethodInfo m)
    {
        string name = DocId(t) + "." + m.Name + (m.IsGenericMethodDefinition ? "``" + m.GetGenericArguments().Length : "");
        var ps = m.GetParameters();
        if (ps.Length > 0) name += "(" + string.Join(",", ps.Select(p => ParamId(p.ParameterType, m))) + ")";
        if (m.Name is "op_Implicit" or "op_Explicit") name += "~" + ParamId(m.ReturnType, m);
        return name;
    }

    static string ParamId(Type t, MethodInfo? m = null)
    {
        if (t.IsByRef) return ParamId(t.GetElementType()!, m) + "@";
        if (t.IsArray) return ParamId(t.GetElementType()!, m) + "[]";
        if (t.IsGenericParameter)
            return t.DeclaringMethod != null ? "``" + t.GenericParameterPosition : "`" + t.GenericParameterPosition;
        if (t.IsGenericType)
        {
            var def = t.GetGenericTypeDefinition().FullName!;
            def = Regex.Replace(def, "`\\d+", "");
            return def.Replace('+', '.') + "{" + string.Join(",", t.GetGenericArguments().Select(a => ParamId(a, m))) + "}";
        }
        return t.FullName!.Replace('+', '.');
    }

    static void LoadXml(string path)
    {
        if (!File.Exists(path)) return;
        foreach (var m in XDocument.Load(path).Descendants("member"))
            if (m.Attribute("name")?.Value is { } n) Docs[n] = m;
    }

    static string Summary(string id) => Docs.TryGetValue(id, out var x) && x.Element("summary") is { } s ? Inline(s) : "";
    static string Remarks(string id) => Docs.TryGetValue(id, out var x) && x.Element("remarks") is { } s ? Inline(s) : "";

    /// <summary>XML belge düğümünü tek satır Markdown'a çevirir.</summary>
    static string Inline(XElement e)
    {
        var sb = new StringBuilder();
        foreach (var n in e.Nodes())
        {
            if (n is XText tx) sb.Append(tx.Value);
            else if (n is XElement el)
            {
                switch (el.Name.LocalName)
                {
                    case "see":
                    case "seealso":
                        var cref = el.Attribute("cref")?.Value;
                        var lang = el.Attribute("langword")?.Value;
                        if (lang != null) sb.Append('`').Append(lang).Append('`');
                        else if (cref != null) sb.Append(CrefLink(cref, el.Value));
                        else sb.Append(el.Value);
                        break;
                    case "paramref":
                    case "typeparamref":
                        sb.Append('`').Append(el.Attribute("name")?.Value).Append('`');
                        break;
                    case "c":
                        sb.Append('`').Append(el.Value).Append('`');
                        break;
                    case "para":
                    case "br":
                        sb.Append(' ').Append(Inline(el)).Append(' ');
                        break;
                    case "code":
                        sb.Append(" `").Append(el.Value.Trim()).Append("` ");
                        break;
                    case "list":
                        foreach (var item in el.Elements("item"))
                            sb.Append(" • ").Append(Inline(item.Element("description") ?? item.Element("term") ?? item));
                        break;
                    default:
                        sb.Append(Inline(el));
                        break;
                }
            }
        }
        return Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
    }

    static string CrefLink(string cref, string text)
    {
        string body = cref.Length > 2 && cref[1] == ':' ? cref[2..] : cref;
        body = Regex.Replace(body, "\\(.*$", "");
        string shortName = body.StartsWith("Onda.", StringComparison.Ordinal) ? body[5..] : body.Substring(body.LastIndexOf('.') + 1);
        shortName = Regex.Replace(shortName, "`+\\d+", "");
        if (Current != null && !cref.StartsWith("T:", StringComparison.Ordinal) && body.StartsWith(DocId(Current) + ".", StringComparison.Ordinal))
            shortName = body[(DocId(Current).Length + 1)..];
        if (text.Length > 0) shortName = text;
        // tür sayfası varsa bağlantı
        string typeName = cref.StartsWith("T:", StringComparison.Ordinal) ? body : body.Contains('.') ? body[..body.LastIndexOf('.')] : body;
        var page = PageTypes.FirstOrDefault(p => DocId(p) == typeName || DocId(p) == body);
        return page != null ? $"[`{shortName}`]({FileName(page)})" : "`" + shortName + "`";
    }

    // ---------------- Kılavuz bağlantıları ----------------

    static void LoadGuides()
    {
        string docs = Path.Combine(Root, "docs");
        foreach (var f in Directory.GetFiles(docs, "*.md"))
            foreach (var line in File.ReadLines(f))
                if (line.StartsWith("## ", StringComparison.Ordinal) || line.StartsWith("### ", StringComparison.Ordinal))
                    GuideHeadings.Add((Path.GetFileName(f), line.TrimStart('#').Trim()));
    }

    static IEnumerable<string> GuideLinks(Type t)
    {
        string n = CleanName(t);
        var rx = new Regex(@"(?<![A-Za-z0-9])" + Regex.Escape(n) + @"(?![A-Za-z0-9])");
        return GuideHeadings.Where(h => rx.IsMatch(h.Heading) && !h.Heading.StartsWith("İpuç", StringComparison.Ordinal))
            .Take(2).Select(h => $"[{Path.GetFileNameWithoutExtension(h.File)} › {h.Heading}](../{h.File}#{Anchor(h.Heading)})");
    }

    /// <summary>GitHub başlık bağlantısı: küçük harf, harf/rakam/boşluk/tire dışındakiler silinir, boşluk tire olur.</summary>
    static string Anchor(string heading)
    {
        var sb = new StringBuilder();
        foreach (char c in heading.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            else if (c == ' ') sb.Append('-');
        }
        return sb.ToString();
    }

    // ---------------- Dizin ----------------

    static string Index(Assembly core)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# API başvurusu").AppendLine();
        sb.AppendLine("Onda'nın açık çekirdeğindeki (MIT) her kontrol, bileşen ve yardımcı sınıfın bütün özellikleri, olayları ve metotları. " +
                      "Sayfalar koddaki XML belgelerinden `tools/Onda.DocGen` ile üretilir; nasıl kullanılacağını örneklerle anlatan bölümler için [kılavuza](../README.md) bakın.").AppendLine();
        sb.AppendLine("```powershell").AppendLine("dotnet build src/Onda.WinForms -c Release").AppendLine("dotnet run --project tools/Onda.DocGen -c Release").AppendLine("```").AppendLine();
        foreach (var cat in CategoryOrder)
        {
            var types = PageTypes.Where(t => Category(t) == cat).OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
            if (types.Count == 0) continue;
            sb.AppendLine("## " + cat + $" ({types.Count})").AppendLine();
            sb.AppendLine("| Tür | Açıklama |").AppendLine("|---|---|");
            foreach (var t in types)
            {
                string s = Summary("T:" + DocId(t));
                int dot = FirstSentenceEnd(s);
                if (dot > 0) s = s[..(dot + 1)];
                sb.AppendLine($"| [{TypeTitle(t).Replace("<", "\\<")}]({FileName(t)}) | {Cell(s)} |");
            }
            sb.AppendLine();
        }
        sb.AppendLine("[← Kılavuz ana sayfası](../README.md)");
        return sb.ToString();
    }

    static int FirstSentenceEnd(string s)
    {
        int depth = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '`' ) depth ^= 1;
            if (depth == 0 && s[i] == '.' && (i + 1 == s.Length || s[i + 1] == ' ') && i > 20) return i;
        }
        return -1;
    }

    static string Cell(string s) => s.Length == 0 ? "—" : s.Replace("|", "\\|");
    static string Esc(string s) => s.Replace("|", "\\|").Replace("`", "'");
}
