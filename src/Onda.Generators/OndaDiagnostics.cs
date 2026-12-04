using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Onda.Generators;

/// <summary>
/// Onda Source Generator tanıları. Mesajlar İngilizce ve kısa (derleyici çıktısı); Türkçe açıklamalar yorumlarda.
/// </summary>
internal static class OndaDiagnostics
{
    const string Category = "Onda.Generators";

    // ONDA001: [OndaField] konmuş özelliğin türü formda düzenlenemez (ör. List<string>, kendi sınıfı).
    public static readonly DiagnosticDescriptor UnsupportedType = new(
        "ONDA001", "Unsupported property type",
        "Property '{0}' of type '{1}' cannot be edited by the generated form (supported: string, numbers, DateTime, DateOnly, bool, enum)",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // ONDA002: Kind = Choice ama Choices verilmemiş (string özellik için seçenek listesi şart).
    public static readonly DiagnosticDescriptor ChoiceWithoutChoices = new(
        "ONDA002", "Choice field without choices",
        "Property '{0}' uses Kind = Choice but has no Choices",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // ONDA003: iki alan ya da iki kolon aynı Order değerini kullanıyor; aralarında tanım sırası geçerli olur.
    public static readonly DiagnosticDescriptor DuplicateOrder = new(
        "ONDA003", "Duplicate order",
        "{0} '{1}' and '{2}' both use Order = {3}; declaration order is used between them",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA004: [OndaField] konmuş ama erişilebilir setter yok (ya da init); alan salt okunur gösterilir.
    public static readonly DiagnosticDescriptor NoSetter = new(
        "ONDA004", "Property without setter",
        "Property '{0}' has no accessible setter; the field is shown read-only",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA005: seçilen Kind özelliğin türüyle uyuşmuyor (ör. string'e Date, int'e Check).
    public static readonly DiagnosticDescriptor KindMismatch = new(
        "ONDA005", "Kind does not match property type",
        "Kind '{0}' cannot be used with property '{1}' of type '{2}'",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // ONDA006: [OndaForm(Columns = …)] 1–4 aralığının dışında; en yakın değer kullanılır.
    public static readonly DiagnosticDescriptor ColumnsOutOfRange = new(
        "ONDA006", "Columns out of range",
        "Columns = {0} is outside 1-4; {1} is used",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA007: sınıf üretici için uygun değil (generic, static ya da dışarıdan erişilemeyen iç içe sınıf).
    public static readonly DiagnosticDescriptor ClassNotSupported = new(
        "ONDA007", "Class cannot be used with [OndaForm]",
        "Class '{0}' cannot be used with [OndaForm]: {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    // ONDA008: Choices verilmiş ama alan açılır liste değil; seçenekler yok sayılır.
    public static readonly DiagnosticDescriptor ChoicesIgnored = new(
        "ONDA008", "Choices ignored",
        "Choices on property '{0}' are ignored because the field is not a choice list",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA009: enum özelliğe verilen Choices sayısı üye sayısını tutmuyor; üye adları gösterilir.
    public static readonly DiagnosticDescriptor ChoicesCountMismatch = new(
        "ONDA009", "Choices do not match enum members",
        "Property '{0}' has {1} Choices but enum '{2}' has {3} members; member names are shown",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA010: proje Onda.WinForms'a başvurmuyor; üretilen kod derlenemeyeceği için hiçbir şey üretilmez.
    public static readonly DiagnosticDescriptor NoWinForms = new(
        "ONDA010", "Onda.WinForms is not referenced",
        "Class '{0}' has [OndaForm] but the project does not reference Onda.WinForms; no code is generated",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    // ONDA011: formda düzenlenebilecek hiçbir özellik yok (hepsi yok sayılmış, setter'sız ya da desteklenmeyen tür).
    public static readonly DiagnosticDescriptor NoFields = new(
        "ONDA011", "No editable properties",
        "Class '{0}' has no properties the generated form can edit",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public static readonly IReadOnlyList<DiagnosticDescriptor> All = new[]
    {
        UnsupportedType, ChoiceWithoutChoices, DuplicateOrder, NoSetter, KindMismatch, ColumnsOutOfRange,
        ClassNotSupported, ChoicesIgnored, ChoicesCountMismatch, NoWinForms, NoFields,
    };

    static readonly Dictionary<string, DiagnosticDescriptor> ById = All.ToDictionary(d => d.Id);

    public static Diagnostic ToDiagnostic(DiagnosticInfo info) =>
        Diagnostic.Create(ById[info.Id], info.Location?.ToLocation(), info.Args.Cast<object>().ToArray());
}
