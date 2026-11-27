namespace Onda.Web.Core;

public enum OndaToastKind { Info, Success, Warning, Error }

public sealed record OndaToast(Guid Id, OndaToastKind Kind, string Text, string? Title);

/// <summary>
/// Bildirimler: <c>Toast.Success("Kaydedildi.")</c>. Sayfada bir kez <c>&lt;OndaToastHost /&gt;</c> bulunmalıdır.
/// </summary>
public sealed class OndaToastService
{
    readonly List<OndaToast> _items = [];

    public IReadOnlyList<OndaToast> Items => _items;

    public event Action? Changed;

    public void Show(OndaToastKind kind, string text, string? title = null, int milliseconds = 3800)
    {
        var toast = new OndaToast(Guid.NewGuid(), kind, text, title);
        lock (_items) _items.Add(toast);
        Changed?.Invoke();
        _ = DismissLater(toast.Id, milliseconds);
    }

    public void Success(string text, string? title = null) => Show(OndaToastKind.Success, text, title);
    public void Info(string text, string? title = null) => Show(OndaToastKind.Info, text, title);
    public void Warning(string text, string? title = null) => Show(OndaToastKind.Warning, text, title, 5000);
    public void Error(string text, string? title = null) => Show(OndaToastKind.Error, text, title ?? OndaStrings.Current.OperationFailed, 6500);

    public void Dismiss(Guid id)
    {
        lock (_items) _items.RemoveAll(t => t.Id == id);
        Changed?.Invoke();
    }

    async Task DismissLater(Guid id, int ms)
    {
        await Task.Delay(ms);
        Dismiss(id);
    }
}
