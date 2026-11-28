// .NET Framework 4.8 için eksik dil/çalışma zamanı parçaları. Yeni çatılarda yalnız MathX/Compat derlenir.
#pragma warning disable CS1591

namespace Onda
{
    /// <summary>Math.Clamp (.NET Framework'te yok) yerine her çatıda aynı sonucu veren yardımcı.</summary>
    internal static class MathX
    {
        public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
        public static long Clamp(long v, long min, long max) => v < min ? min : v > max ? max : v;
        public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
        public static double Clamp(double v, double min, double max) => v < min ? min : v > max ? max : v;
        public static decimal Clamp(decimal v, decimal min, decimal max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>Çatılar arası küçük API farkları.</summary>
    internal static class Compat
    {
        /// <summary>Enum.TryParse(Type, …) .NET Framework'te yok.</summary>
        public static bool TryParseEnum(Type enumType, string text, out object? value)
        {
#if NETFRAMEWORK
            try { value = Enum.Parse(enumType, text, true); return true; }
            catch (ArgumentException) { value = null; return false; }
            catch (OverflowException) { value = null; return false; }
#else
            return Enum.TryParse(enumType, text, true, out value);
#endif
        }
    }
}

#if NETFRAMEWORK
namespace Onda
{
    internal static class NetFxExtensions
    {
        public static bool TryAdd<TKey, TValue>(this Dictionary<TKey, TValue> d, TKey key, TValue value) where TKey : notnull
        {
            if (d.ContainsKey(key)) return false;
            d.Add(key, value);
            return true;
        }
    }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>record ve init erişimcileri için derleyici işaretçisi.</summary>
    internal static class IsExternalInit { }
}

namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    internal sealed class AllowNullAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue)]
    internal sealed class MaybeNullAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Parameter)]
    internal sealed class NotNullWhenAttribute : Attribute
    {
        public NotNullWhenAttribute(bool returnValue) => ReturnValue = returnValue;
        public bool ReturnValue { get; }
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    internal sealed class MaybeNullWhenAttribute : Attribute
    {
        public MaybeNullWhenAttribute(bool returnValue) => ReturnValue = returnValue;
        public bool ReturnValue { get; }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.ReturnValue)]
    internal sealed class NotNullAttribute : Attribute { }
}
#endif
