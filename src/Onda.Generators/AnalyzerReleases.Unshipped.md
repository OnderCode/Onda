; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
ONDA001 | Onda.Generators | Error | Unsupported property type
ONDA002 | Onda.Generators | Error | Choice field without choices
ONDA003 | Onda.Generators | Warning | Duplicate order
ONDA004 | Onda.Generators | Warning | Property without setter
ONDA005 | Onda.Generators | Error | Kind does not match property type
ONDA006 | Onda.Generators | Warning | Columns out of range
ONDA007 | Onda.Generators | Error | Class cannot be used with [OndaForm]
ONDA008 | Onda.Generators | Warning | Choices ignored
ONDA009 | Onda.Generators | Warning | Choices do not match enum members
ONDA010 | Onda.Generators | Warning | Onda.WinForms is not referenced
ONDA011 | Onda.Generators | Warning | No editable properties
