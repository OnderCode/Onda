namespace Onda;

/// <summary>Çekmece yerleşim hesapları (arayüzden bağımsız, test edilebilir).</summary>
internal static class DrawerLayout
{
    /// <summary>Panel, sahibin en çok bu kadarını kaplayabilir.</summary>
    public const float MaxFraction = 0.92f;

    /// <summary>İstenen boyutu [min, max] ile ve sahibin alanına göre sınırlar (piksel).</summary>
    public static int Clamp(int desired, int min, int max, int available)
    {
        int limit = Math.Max(1, Math.Min(max, (int)(available * MaxFraction)));
        int lo = Math.Min(min, limit);
        return MathX.Clamp(desired, lo, limit);
    }

    /// <summary>Panelin sahip içindeki konumu; open 0 = tamamen dışarıda, 1 = tamamen açık.</summary>
    public static Rectangle PanelRect(OndaDrawerSide side, Size host, int size, float open)
    {
        int off = (int)Math.Round(size * (1f - MathX.Clamp(open, 0f, 1f)));
        return side switch
        {
            OndaDrawerSide.Left => new Rectangle(-off, 0, size, host.Height),
            OndaDrawerSide.Bottom => new Rectangle(0, host.Height - size + off, host.Width, size),
            _ => new Rectangle(host.Width - size + off, 0, size, host.Height),
        };
    }

    /// <summary>Fare konumundan (sahip istemci koordinatı) istenen panel boyutu.</summary>
    public static int SizeFromPointer(OndaDrawerSide side, Point p, Size host) => side switch
    {
        OndaDrawerSide.Left => p.X,
        OndaDrawerSide.Bottom => host.Height - p.Y,
        _ => host.Width - p.X,
    };

    /// <summary>Karartma perdesinin açıklığa göre alfa değeri (0..255).</summary>
    public static int ScrimAlpha(float open, bool dark)
        => (int)Math.Round(255 * (dark ? 0.50 : 0.32) * MathX.Clamp(open, 0f, 1f));

    /// <summary>Klavyeyle boyut değişimi için adım (mantıksal piksel).</summary>
    public const int KeyStep = 24;
}
