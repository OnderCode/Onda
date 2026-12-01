namespace Onda;

/// <summary>Visual Studio tasarımcısı desteği için ortak yardımcılar.</summary>
static class OndaDesign
{
    /// <summary>İki yazı tipi aynı aile, boyut ve stilde mi (tasarımcı serileştirme kararı için).</summary>
    internal static bool SameFont(Font? a, Font? b)
        => a != null && b != null && a.Name == b.Name && Math.Abs(a.SizeInPoints - b.SizeInPoints) < 0.01f && a.Style == b.Style;
}
