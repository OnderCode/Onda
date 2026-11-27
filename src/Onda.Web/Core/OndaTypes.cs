namespace Onda.Web.Core;

/// <summary>Renk tonu (rozet, istatistik kartı, ilerleme çubuğu).</summary>
public enum OndaTone { Neutral, Primary, Success, Warning, Danger, Info }

public enum OndaButtonKind { Primary, Secondary, Outline, Ghost, Soft, Danger, Success }

public enum OndaSize { Small, Medium, Large }

public enum OndaInputKind { Text, Email, Phone, Password, Search, Multiline }

public enum OndaColumnKind { Text, Number, Money, Date, DateTime, Time, Percent, Badge, Progress, Check }

public enum OndaChartKind { Bar, Line, Area }

/// <summary>Yan menü öğesi. <see cref="IsGroup"/> ise başlık olarak çizilir.</summary>
public sealed record OndaMenuItem(string Text, string Icon = "", string Href = "", string? Badge = null, bool IsGroup = false, bool Exact = false)
{
    public static OndaMenuItem Group(string text) => new(text, IsGroup: true);
}

/// <summary>Grafik serisi.</summary>
public sealed record OndaSeries(string Name, IReadOnlyList<double> Values, string? Color = null);

/// <summary>Halka grafik dilimi.</summary>
public sealed record OndaSlice(string Name, double Value, string Color);

internal static class ToneCss
{
    public static string Of(OndaTone t) => t switch
    {
        OndaTone.Primary => "primary",
        OndaTone.Success => "success",
        OndaTone.Warning => "warning",
        OndaTone.Danger => "danger",
        OndaTone.Info => "info",
        _ => "",
    };

    public static string Var(OndaTone t) => t switch
    {
        OndaTone.Primary => "var(--o-primary)",
        OndaTone.Success => "var(--o-success)",
        OndaTone.Warning => "var(--o-warning)",
        OndaTone.Danger => "var(--o-danger)",
        OndaTone.Info => "var(--o-info)",
        _ => "var(--o-muted)",
    };
}
