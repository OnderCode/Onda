using Microsoft.JSInterop;

namespace Onda.Web.Core;

/// <summary>Tarayıcı tarafı küçük işler: tema, dosya indirme, yazdırma.</summary>
public sealed class OndaJs(IJSRuntime js)
{
    public ValueTask<string> ToggleThemeAsync() => js.InvokeAsync<string>("onda.toggleTheme");

    public ValueTask<string> ThemeAsync() => js.InvokeAsync<string>("onda.theme");

    public ValueTask SetThemeAsync(string mode) => js.InvokeVoidAsync("onda.setTheme", mode);

    public ValueTask DownloadAsync(string fileName, string contentType, byte[] bytes)
        => js.InvokeVoidAsync("onda.download", fileName, contentType, Convert.ToBase64String(bytes));

    public ValueTask PrintAsync() => js.InvokeVoidAsync("onda.print");

    public ValueTask ScrollTopAsync() => js.InvokeVoidAsync("onda.scrollTop");
}
