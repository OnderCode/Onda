namespace Onda.Generators;

/// <summary>Onda.Core'daki <c>OndaFieldKind</c> ile aynı sıra (öznitelik değeri tamsayı olarak gelir).</summary>
internal enum FieldKind { Auto, Text, Tckn, Vkn, Iban, Phone, Email, Integer, Decimal, Money, Date, Bool, Choice, Multiline, Password }

/// <summary>Onda.Core'daki <c>OndaCellKind</c> ile aynı sıra.</summary>
internal enum CellKind { Auto, Text, Number, Money, Date, Badge, Check, Progress }

/// <summary>Özellik türünün sınıfı (dönüşüm kodunu belirler).</summary>
internal enum ValueKind { Unsupported, String, Integral, Decimal, Floating, DateTime, DateOnly, Bool, Enum, Other }

/// <summary>Formdaki alanı çizen Onda kontrolü.</summary>
internal enum EditorKind { TextBox, DatePicker, Switch, ComboBox }

/// <summary>Formdaki bir alan.</summary>
internal sealed record FieldModel(
    string Name,
    string Label,
    EditorKind Editor,
    FieldKind Kind,
    ValueKind Value,
    string TypeName,
    bool IsNullable,
    bool IsNullableReference,
    bool Required,
    bool ReadOnly,
    bool HasSetter,
    string? Suffix,
    string? Group,
    bool Span,
    EquatableArray<string> Choices,
    EquatableArray<string> EnumMembers,
    string? Help);

/// <summary>Tablodaki bir kolon.</summary>
internal sealed record ColumnModel(
    string Name,
    string Header,
    int Width,
    CellKind Kind,
    bool Fill,
    bool Total,
    bool Hidden,
    string? Format);

/// <summary>Bir [OndaForm] sınıfından üretilecek her şey.</summary>
internal sealed record FormModel(
    string? Namespace,
    string ClassName,
    string TypeName,
    string DisplayName,
    bool IsPublic,
    string Title,
    int Columns,
    bool CanGenerate,
    EquatableArray<FieldModel> Fields,
    EquatableArray<ColumnModel> GridColumns,
    EquatableArray<DiagnosticInfo> Diagnostics,
    LocationInfo? Location);

/// <summary>Derleme geneli bilgiler.</summary>
internal sealed record CompilationInfo(bool HasWinForms, bool SupportsNullable);
