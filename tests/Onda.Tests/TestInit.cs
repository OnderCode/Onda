using System.Globalization;
using System.Runtime.CompilerServices;

#if NETFRAMEWORK
namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    internal sealed class ModuleInitializerAttribute : Attribute { }
}
#endif

namespace Onda.Tests
{
    /// <summary>Testler çalıştıkları makinenin diline bağlı kalmasın: varsayılan metinler Türkçe.</summary>
    static class TestInit
    {
        [ModuleInitializer]
        internal static void SetDefaultLanguage()
        {
            // ONDA_TEST_CULTURE: aynı testleri başka bir bölge ayarında koşturur (CI: tr-TR, en-US, de-DE, sabit kültür için "invariant")
            var name = Environment.GetEnvironmentVariable("ONDA_TEST_CULTURE");
            if (!string.IsNullOrEmpty(name))
            {
                var culture = name == "invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name);
                CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
            }
            OndaStrings.UseTurkish();
        }
    }
}
