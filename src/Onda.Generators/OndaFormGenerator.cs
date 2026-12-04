using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Text;

namespace Onda.Generators;

/// <summary>
/// [OndaForm] sınıfları için derleme anında <c>XOndaForm</c> statik sınıfı üretir:
/// <c>Edit</c> (OndaEditForm ile kayıt formu), <c>Build</c>, <c>Configure(OndaGrid)</c>, <c>Configure(OndaListView)</c>
/// ve <c>GeneratedSource</c> (üretilen kaynak, sabit dize). Çalışma anında yansıma kullanılmaz.
/// Kod yalnız derleme Onda.WinForms'a başvuruyorsa üretilir.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class OndaFormGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var forms = context.SyntaxProvider.ForAttributeWithMetadataName(
                "Onda.OndaFormAttribute",
                static (node, _) => node is ClassDeclarationSyntax,
                static (ctx, ct) => ModelBuilder.Build(ctx, ct))
            .Where(static m => m != null)
            .WithTrackingName("OndaForms");

        var info = context.CompilationProvider.Select(static (c, _) => new CompilationInfo(
            c.GetTypeByMetadataName("Onda.OndaEditForm`1") != null && c.GetTypeByMetadataName("Onda.OndaListView") != null,
            c is CSharpCompilation cs && cs.LanguageVersion >= LanguageVersion.CSharp8));

        context.RegisterSourceOutput(forms.Combine(info), static (spc, pair) => Emit(spc, pair.Left!, pair.Right));
    }

    static void Emit(SourceProductionContext spc, FormModel model, CompilationInfo info)
    {
        foreach (var d in model.Diagnostics) spc.ReportDiagnostic(OndaDiagnostics.ToDiagnostic(d));
        if (!model.CanGenerate) return;
        if (!info.HasWinForms)
        {
            spc.ReportDiagnostic(Diagnostic.Create(OndaDiagnostics.NoWinForms, model.Location?.ToLocation(), model.DisplayName));
            return;
        }
        string source = SourceWriter.WriteForm(model, info.SupportsNullable);
        string hint = (model.Namespace != null ? model.Namespace + "." : "") + model.ClassName;
        spc.AddSource(hint + ".g.cs", SourceText.From(source, Encoding.UTF8));
        spc.AddSource(hint + ".Source.g.cs", SourceText.From(SourceWriter.WriteSourceConstant(model, source, info.SupportsNullable), Encoding.UTF8));
    }
}
