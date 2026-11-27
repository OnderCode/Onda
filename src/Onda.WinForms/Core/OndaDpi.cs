namespace Onda;

/// <summary>
/// DPI ölçekleme mantığı (saf, test edilebilir). Tüm sabit pikseller 96 DPI'a göre "mantıksal" yazılır,
/// çizim ve yerleşimde bu yardımcıyla cihaz pikseline çevrilir.
/// </summary>
internal static class OndaDpi
{
    public const int Base = 96;

    /// <summary>Mantıksal pikseli verilen DPI'a göre ölçekler (en yakına yuvarlar, 0 → 0).</summary>
    public static int ScaleFor(int px, int dpi)
        => dpi <= 0 || dpi == Base ? px : (int)Math.Round(px * (double)dpi / Base, MidpointRounding.AwayFromZero);

    public static float ScaleFor(float px, int dpi) => dpi <= 0 || dpi == Base ? px : px * dpi / Base;

    public static Size ScaleFor(Size s, int dpi) => new(ScaleFor(s.Width, dpi), ScaleFor(s.Height, dpi));

    /// <summary>Cihaz pikselini mantıksala çevirir (kaydırma/isabet hesapları için).</summary>
    public static int Unscale(int px, int dpi)
        => dpi <= 0 || dpi == Base ? px : (int)Math.Round(px * (double)Base / dpi, MidpointRounding.AwayFromZero);
}
