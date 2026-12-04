global using Xunit;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Onda.Generators;

namespace Onda.Generators.Tests;

/// <summary>Üretici çalıştırmasının sonucu.</summary>
sealed class GeneratorRun
{
    public required Compilation Output { get; init; }
    public required ImmutableArray<Diagnostic> GeneratorDiagnostics { get; init; }
    public required IReadOnlyDictionary<string, string> Sources { get; init; }

    /// <summary>Üretilen ana dosyaların (Source.g.cs hariç) birleşik metni.</summary>
    public string Code => string.Join("\n", Sources.Where(s => !s.Key.EndsWith(".Source.g.cs")).Select(s => s.Value));

    /// <summary>Çıktı derlemesinin hataları ve uyarıları (üretilen kod dahil).</summary>
    public IReadOnlyList<Diagnostic> CompileProblems =>
        Output.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).ToList();

    public IEnumerable<string> Ids => GeneratorDiagnostics.Select(d => d.Id);

    /// <summary>Çıktı derlemesini belleğe yazıp yükler (çalışma anı testleri için).</summary>
    public Assembly Load()
    {
        using var ms = new MemoryStream();
        var r = Output.Emit(ms);
        Assert.True(r.Success, string.Join("\n", r.Diagnostics));
        ms.Position = 0;
        return new AssemblyLoadContext("gen" + Guid.NewGuid().ToString("N"), isCollectible: true).LoadFromStream(ms);
    }
}

/// <summary>Kaynak metni derleyip Onda Source Generator'ı çalıştırır.</summary>
static class GeneratorHarness
{
    static readonly Lazy<List<MetadataReference>> AllRefs = new(() =>
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).ToList();
        paths.Add(typeof(OndaGrid).Assembly.Location);
        paths.Add(typeof(OndaFormAttribute).Assembly.Location);
        return paths.Where(p => p.Length > 0 && File.Exists(p))
            .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToList();
    });

    public static GeneratorRun Run(string source, bool winForms = true, LanguageVersion lang = LanguageVersion.Latest, bool nullable = true)
    {
        var refs = winForms
            ? AllRefs.Value
            : AllRefs.Value.Where(r => !string.Equals(Path.GetFileName(r.Display), "Onda.WinForms.dll", StringComparison.OrdinalIgnoreCase)).ToList();
        var parse = new CSharpParseOptions(lang);
        var tree = CSharpSyntaxTree.ParseText(source, parse, path: "Input.cs");
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: nullable && lang >= LanguageVersion.CSharp8 ? NullableContextOptions.Enable : NullableContextOptions.Disable);
        var compilation = CSharpCompilation.Create("GenTest" + Guid.NewGuid().ToString("N"), new[] { tree }, refs, options);

        var driver = CSharpGeneratorDriver.Create(new[] { new OndaFormGenerator().AsSourceGenerator() }, parseOptions: parse);
        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diags);
        var result = driver.GetRunResult();
        var sources = result.Results.SelectMany(r => r.GeneratedSources).ToDictionary(s => s.HintName, s => s.SourceText.ToString());
        return new GeneratorRun { Output = output, GeneratorDiagnostics = diags, Sources = sources };
    }

    /// <summary>Çalıştırır ve hem üretici hem derleme tarafında hiç hata/uyarı olmadığını doğrular.</summary>
    public static GeneratorRun RunClean(string source, LanguageVersion lang = LanguageVersion.Latest)
    {
        var run = Run(source, lang: lang);
        Assert.Empty(run.GeneratorDiagnostics);
        Assert.True(run.CompileProblems.Count == 0, string.Join("\n", run.CompileProblems) + "\n\n" + run.Code);
        return run;
    }
}
