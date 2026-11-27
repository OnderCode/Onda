namespace Onda.Web.Core;

/// <summary>Seçim listesi satırı.</summary>
public sealed record OndaOption<T>(T Value, string Text, string? Icon = null);

public static class OndaOption
{
    public static IReadOnlyList<OndaOption<T>> From<T>(IEnumerable<T> items, Func<T, string> text) => items.Select(i => new OndaOption<T>(i, text(i))).ToList();

    public static IReadOnlyList<OndaOption<TValue>> From<TItem, TValue>(IEnumerable<TItem> items, Func<TItem, TValue> value, Func<TItem, string> text)
        => items.Select(i => new OndaOption<TValue>(value(i), text(i))).ToList();
}
