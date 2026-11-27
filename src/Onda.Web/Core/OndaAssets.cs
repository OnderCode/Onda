using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;

namespace Onda.Web.Core;

/// <summary>
/// Onda'nın CSS ve JS dosyaları statik dosya olarak <c>_content/Onda.Web/</c> altından sunulur
/// (Blazor Server, WebAssembly ve MAUI Blazor Hybrid'de aynı şekilde). Sürüm parametresi için
/// dosyaların bir kopyası derlemeye de gömülüdür.
/// </summary>
public static class OndaAssets
{
    internal sealed record Asset(string Hash);

    static readonly Lazy<Asset> Css = new(() => Load("Onda.Web.onda.css"));
    static readonly Lazy<Asset> Js = new(() => Load("Onda.Web.onda.js"));

    /// <summary>Statik dosyaların adres öneki.</summary>
    public const string BasePath = "_content/Onda.Web/";

    /// <summary>Dosya değiştikçe değişen sürüm parametresi (tarayıcı önbelleği için).</summary>
    public static string Version => Css.Value.Hash + Js.Value.Hash;

    internal static string CssHash => Css.Value.Hash;
    internal static string JsHash => Js.Value.Hash;

    static Asset Load(string name)
    {
        using var stream = typeof(OndaAssets).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Onda kaynağı bulunamadı: {name}");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return new Asset(Convert.ToHexString(SHA256.HashData(ms.ToArray()))[..10].ToLowerInvariant());
    }

    /// <summary>Onda servislerini (bildirim, JS yardımcıları) kaydeder.</summary>
    public static IServiceCollection AddOnda(this IServiceCollection services)
    {
        services.AddScoped<OndaToastService>();
        services.AddScoped<OndaJs>();
        return services;
    }

    /// <summary>
    /// Eski sürümlerle uyumluluk için duruyor. CSS ve JS artık statik dosya olarak sunulduğu için
    /// ek bir uç nokta gerekmez; <c>app.MapStaticAssets()</c> ya da <c>app.UseStaticFiles()</c> yeterlidir.
    /// </summary>
    public static T MapOnda<T>(this T endpoints) where T : class => endpoints;
}
