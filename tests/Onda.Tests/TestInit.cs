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
        internal static void SetDefaultLanguage() => OndaStrings.UseTurkish();
    }
}
