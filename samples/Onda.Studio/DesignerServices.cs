using System.CodeDom;
using System.CodeDom.Compiler;
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Reflection;
using Microsoft.CSharp;

namespace Onda.Studio;

/// <summary>Bileşenlere Visual Studio gibi ad verir: ondaGrid1, ondaTextBox2…</summary>
sealed class NameCreation : INameCreationService
{
    public string CreateName(IContainer? container, Type dataType)
    {
        var baseName = char.ToLowerInvariant(dataType.Name[0]) + dataType.Name.Substring(1);
        var used = new HashSet<string>((container?.Components.Cast<IComponent>() ?? Enumerable.Empty<IComponent>())
            .Select(c => c.Site?.Name ?? ""), StringComparer.OrdinalIgnoreCase);
        for (int i = 1; ; i++) if (!used.Contains(baseName + i)) return baseName + i;
    }

    public bool IsValidName(string name) => name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '_') && name.All(c => char.IsLetterOrDigit(c) || c == '_');

    public void ValidateName(string name)
    {
        if (!IsValidName(name)) throw new ArgumentException($"Geçersiz ad: {name}");
    }
}

/// <summary>Tasarımcının "Veri sınıfı" listesi: bu uygulamadaki örnek veri sınıfları ve yüklü derlemeler.</summary>
sealed class TypeServices : ITypeDiscoveryService, ITypeResolutionService
{
    public ICollection GetTypes(Type? baseType, bool excludeGlobalTypes)
        => typeof(TypeServices).Assembly.GetTypes().Where(t => baseType == null || baseType.IsAssignableFrom(t)).ToList();

    public Assembly? GetAssembly(AssemblyName name) => GetAssembly(name, false);
    public Assembly? GetAssembly(AssemblyName name, bool throwOnError)
    {
        try { return Assembly.Load(name); }
        catch (Exception) when (!throwOnError) { return null; }
    }

    public string? GetPathOfAssembly(AssemblyName name) => GetAssembly(name)?.Location;
    public Type? GetType(string name) => GetType(name, false, false);
    public Type? GetType(string name, bool throwOnError) => GetType(name, throwOnError, false);

    public Type? GetType(string name, bool throwOnError, bool ignoreCase)
    {
        var t = Type.GetType(name, false, ignoreCase);
        if (t != null) return t;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType(name, false, ignoreCase);
            if (t != null) return t;
        }
        if (throwOnError) throw new TypeLoadException(name);
        return null;
    }

    public void ReferenceAssembly(AssemblyName name) { }
}

/// <summary>Tasarım yüzeyindeki formun InitializeComponent kodunu üretir (Visual Studio'nun .Designer.cs'e yazdığının aynısı).</summary>
static class CodeGen
{
    public static string Generate(IDesignerHost host, string className)
    {
        var manager = new DesignerSerializationManager(host);
        using (manager.CreateSession())
        {
            var serializer = (TypeCodeDomSerializer?)manager.GetSerializer(host.RootComponent.GetType(), typeof(TypeCodeDomSerializer));
            if (serializer == null) return "// serileştirici bulunamadı";
            var members = host.Container.Components.Cast<IComponent>().Where(c => !ReferenceEquals(c, host.RootComponent)).ToList();
            var decl = serializer.Serialize(manager, host.RootComponent, members);
            if (manager.Errors.Count > 0)
                return "// Kod üretilemedi:\r\n" + string.Join("\r\n", manager.Errors.Cast<object>().Select(e => "// " + e));
            decl.Name = className;
            decl.IsPartial = true;
            decl.BaseTypes.Clear();
            var ns = new CodeNamespace("Uygulamam");
            ns.Types.Add(decl);
            using var w = new StringWriter();
            using var provider = new CSharpCodeProvider();
            provider.GenerateCodeFromNamespace(ns, w, new CodeGeneratorOptions { BracingStyle = "C", BlankLinesBetweenMembers = false, IndentString = "    " });
            return Tidy(w.ToString());
        }
    }

    // CodeDom'un ürettiği gürültüyü (otomatik üretildi başlığı, uzun tam adlar) sadeleştir
    static string Tidy(string code)
    {
        var lines = code.Replace("\r\n", "\n").Split('\n').ToList();
        int start = lines.FindIndex(l => l.StartsWith("namespace", StringComparison.Ordinal));
        if (start > 0) lines.RemoveRange(0, start);
        return string.Join("\r\n", lines)
            .Replace("System.Windows.Forms.", "")
            .Replace("System.Drawing.", "")
            .Replace("System.ComponentModel.", "")
            .Replace("Onda.Studio.", "")
            .Replace("Onda.", "")
            .Replace("((System.ComponentModel.ISupportInitialize)", "((ISupportInitialize)");
    }
}
