using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Onda.Atolye;

/// <summary>Bir senaryo: Atölye'de listelenir, kodu gösterilir, "Uygula" ile çalışır.</summary>
[AttributeUsage(AttributeTargets.Method)]
sealed class SenaryoAttribute : Attribute
{
    public SenaryoAttribute(string title, string description = "") { Title = title; Description = description; }
    public string Title { get; }
    public string Description { get; }
}

/// <summary>
/// Bir bileşenin Atölye sayfası. Alt sınıflar bileşeni <see cref="Build"/> içinde sahneye koyar,
/// senaryoları [Senaryo] işaretli parametresiz metotlar olarak yazar. Ekranda gösterilen kod bu metotların kaynağıdır.
/// </summary>
abstract class Sample
{
    /// <summary>Menüde görünen ad ("Yan menü").</summary>
    public abstract string Title { get; }
    /// <summary>Menü grubu (<see cref="Groups"/> sırasından biri).</summary>
    public abstract string Group { get; }
    /// <summary>Bir iki cümlelik açıklama: ne işe yarar, nerede kullanılır.</summary>
    public abstract string Summary { get; }
    /// <summary>Menü ikonu (Segoe Fluent glifi).</summary>
    public virtual string Icon => "";
    /// <summary>Tanıtılan tür (OndaSideMenu, OndaToast…).</summary>
    public abstract Type ComponentType { get; }
    /// <summary>Özellik panelinde düzenlenen ve olayları izlenen nesne (statik bileşenlerde null).</summary>
    public object? Target { get; protected set; }
    /// <summary>Onda Pro bileşeni mi.</summary>
    public virtual bool IsPro => ProTypes.Contains(ComponentType.Name);
    /// <summary>Önce gösterilecek özellikler (gerisi kategorilerine göre sonra gelir).</summary>
    public virtual string[] KeyProperties => Array.Empty<string>();
    /// <summary>Bileşeni oluşturup sahneye koyar ve <see cref="Target"/>'ı ayarlar. Kod sekmesinde "Kurulum" olarak bu metodun kaynağı görünür.</summary>
    public abstract void Build(OndaPanel stage);
    /// <summary>Türün C#'taki adı (genel türlerde OndaEditForm&lt;Musteri&gt; biçiminde).</summary>
    public string TypeName => Pretty(ComponentType);
    static string Pretty(Type t) => t.IsGenericType ? t.Name.Substring(0, t.Name.IndexOf('`')) + "<" + string.Join(", ", t.GetGenericArguments().Select(Pretty)) + ">" : t.Name;
    /// <summary>Sayfadan çıkılırken: forma bağlanan kısayol, izleme gibi şeyleri bırakır.</summary>
    public virtual void Unload() { }
    /// <summary>Kurulum kodunu taşıyan metodun adı (kaynak gösterimi için).</summary>
    public virtual string SetupMethod => "Build";

    public static readonly string[] Groups =
        { "Başlarken", "Düğmeler ve seçim", "Giriş alanları", "Veri", "Gezinme ve düzen", "Geri bildirim", "Yapı taşları", "Grafik ve görsel", "Pencereler ve araçlar", "Onda Pro", "Diğer" };

    static readonly HashSet<string> ProTypes = new()
        { "OndaScheduler", "OndaKanban", "OndaPivotGrid", "OndaDashboard", "OndaGantt", "OndaChart", "OndaStatCard", "OndaPieChart", "OndaReportDesigner" };

    public IEnumerable<(MethodInfo Method, SenaryoAttribute Info)> Scenarios() =>
        GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(m => (m, m.GetCustomAttribute<SenaryoAttribute>()))
            .Where(x => x.Item2 != null && x.m.GetParameters().Length == 0)
            .OrderBy(x => x.m.MetadataToken)
            .Select(x => (x.m, x.Item2!));

    /// <summary>Uygulamadaki bütün örnekler (Pro yoksa Pro örnekleri derlenmez).</summary>
    public static List<Sample> All()
    {
        var list = typeof(Sample).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(Sample).IsAssignableFrom(t) && t != typeof(GenericSample) && t.GetConstructor(Type.EmptyTypes) != null)
            .Select(t => (Sample)Activator.CreateInstance(t)!)
            .ToList();
        // Örneği yazılmamış bileşen kalmasın: genel sayfa (özellikler + olaylar)
        var covered = list.Select(s => s.ComponentType).ToHashSet();
        foreach (var t in typeof(OndaControl).Assembly.GetExportedTypes())
            if (!t.IsAbstract && !t.IsGenericType && typeof(Control).IsAssignableFrom(t) && !typeof(Form).IsAssignableFrom(t)
                && t.GetConstructor(Type.EmptyTypes) != null && !covered.Contains(t) && t != typeof(OndaTabPage) && t != typeof(OndaWizardStep))
                list.Add(new GenericSample(t));
        return list.OrderBy(s => Array.IndexOf(Groups, s.Group) is var i && i < 0 ? 99 : i).ThenBy(s => s.Title, StringComparer.CurrentCulture).ToList();
    }
}

/// <summary>Bir kontrolün örneği: <see cref="C"/> sahnedeki bileşendir, senaryolar onu değiştirir.</summary>
abstract class Sample<T> : Sample where T : Control
{
    protected T C = null!;
    public override Type ComponentType => typeof(T);
    public override string SetupMethod => nameof(Create);
    public sealed override void Build(OndaPanel stage) { C = Create(stage); Target = C; }
    /// <summary>Bileşeni oluşturur, sahneye ekler ve döner.</summary>
    protected abstract T Create(OndaPanel stage);
}

/// <summary>Statik ya da pencere açan bileşenler (OndaToast, OndaMessageBox, OndaDrawer…): sahnede açıklama, iş senaryolarda.</summary>
abstract class ActionSample : Sample
{
    public override void Build(OndaPanel stage)
    {
        stage.Controls.Add(new OndaEmptyState
        {
            Dock = DockStyle.Fill,
            Icon = Icon,
            Title = Title,
            Description = "Aşağıdaki senaryolardan birini seçip \"Uygula\"ya basın.",
        });
    }
}

/// <summary>Örneği yazılmamış bileşen için: varsayılan haliyle sahne, özellikler ve olaylar.</summary>
sealed class GenericSample : Sample
{
    readonly Type _type;
    public GenericSample(Type type) => _type = type;
    public override string Title => _type.Name.StartsWith("Onda") ? _type.Name.Substring(4) : _type.Name;
    public override string Group => "Diğer";
    public override string Summary => XmlDocs.Summary("T:" + _type.FullName) ?? "";
    public override Type ComponentType => _type;
    public override void Build(OndaPanel stage)
    {
        var c = (Control)Activator.CreateInstance(_type)!;
        c.Location = new Point(24, 24);
        if (c.Width < 200) c.Width = 260;
        stage.Controls.Add(c);
        Target = c;
    }
}

/// <summary>Gömülü örnek kaynaklarından metot gövdesi okur.</summary>
static class SourceIndex
{
    static readonly Dictionary<string, string> Files = Load();

    static Dictionary<string, string> Load()
    {
        var asm = typeof(SourceIndex).Assembly;
        var d = new Dictionary<string, string>();
        foreach (var n in asm.GetManifestResourceNames().Where(n => n.StartsWith("src/")))
        {
            using var s = asm.GetManifestResourceStream(n)!;
            using var r = new StreamReader(s, Encoding.UTF8);
            d[n] = r.ReadToEnd().Replace("\r\n", "\n");
        }
        return d;
    }

    /// <summary>Sınıfın içindeki metodu (imzası ve gövdesiyle, girintisi alınmış) döner.</summary>
    public static string Method(Type type, string method)
    {
        foreach (var text in Files.Values)
        {
            var cls = Regex.Match(text, @"\bclass\s+" + Regex.Escape(type.Name) + @"\b");
            if (!cls.Success) continue;
            var m = Regex.Match(text.Substring(cls.Index), @"^[ \t]*(?:(?:public|protected|private|internal|override|static|async|sealed)\s+)*[\w<>\[\]?,. ]+\s" + Regex.Escape(method) + @"\s*\([^)]*\)\s*(?:=>)?", RegexOptions.Multiline);
            if (!m.Success) continue;
            int start = cls.Index + m.Index;
            int i = start + m.Length;
            string body;
            if (text.Substring(start, m.Length).TrimEnd().EndsWith("=>"))
            {
                int end = text.IndexOf(";\n", i, StringComparison.Ordinal);
                body = text.Substring(start, (end < 0 ? text.Length : end + 1) - start);
            }
            else
            {
                int open = text.IndexOf('{', i);
                int depth = 0, j = open;
                for (; j < text.Length; j++)
                {
                    if (text[j] == '{') depth++;
                    else if (text[j] == '}' && --depth == 0) break;
                }
                body = text.Substring(start, Math.Min(text.Length, j + 1) - start);
            }
            return Dedent(body);
        }
        return "// kaynak bulunamadı";
    }

    static string Dedent(string s)
    {
        var lines = s.Split('\n');
        int min = lines.Skip(1).Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        lines[0] = lines[0].TrimStart();
        for (int k = 1; k < lines.Length; k++) lines[k] = lines[k].Length >= min ? lines[k].Substring(min) : lines[k].TrimStart();
        // Segoe Fluent ikon karakterleri (özel kullanım alanı) ekranda kutu görünür: kaçış dizisi olarak yaz
        return Regex.Replace(string.Join("\r\n", lines), "[-]", m => "\\u" + ((int)m.Value[0]).ToString("X4"));
    }
}

/// <summary>Onda'nın XML belgelerinden (Onda.WinForms.xml) özet metinleri.</summary>
static class XmlDocs
{
    static readonly Dictionary<string, string> Map = Load();

    static Dictionary<string, string> Load()
    {
        var d = new Dictionary<string, string>();
        foreach (var file in new[] { "Onda.WinForms.xml", "Onda.Core.xml" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, file);
            if (!File.Exists(path)) continue;
            try
            {
                foreach (var m in XDocument.Load(path).Descendants("member"))
                {
                    var name = (string?)m.Attribute("name");
                    var sum = m.Element("summary");
                    if (name == null || sum == null) continue;
                    var text = string.Concat(sum.Nodes().Select(n => n is XElement e
                        ? (string?)e.Attribute("cref") is { } cref ? cref.Substring(cref.LastIndexOf('.') + 1) : (string?)e.Attribute("langword") ?? e.Value
                        : n.ToString()));
                    d[name] = Regex.Replace(System.Net.WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
                }
            }
            catch (Exception) { }
        }
        return d;
    }

    public static string? Summary(string id) => Map.TryGetValue(id, out var s) ? s : null;

    /// <summary>Özelliğin özeti; türde yoksa taban türlerde arar.</summary>
    public static string? Property(PropertyInfo p)
    {
        for (var t = p.ReflectedType; t != null && t != typeof(object); t = t.BaseType)
            if (Summary($"P:{t.FullName}.{p.Name}") is { } s) return s;
        return null;
    }

    public static string? Event(EventInfo e)
    {
        for (var t = e.ReflectedType; t != null && t != typeof(object); t = t.BaseType)
            if (Summary($"E:{t.FullName}.{e.Name}") is { } s) return s;
        return null;
    }
}
