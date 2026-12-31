namespace Onda;

/// <summary>
/// <see cref="OndaTrail.RevealRequested"/> ve <see cref="OndaFind.RevealRequested"/> olaylarının bilgisi: gidilecek alan kapalı bir sayfada.
/// </summary>
public sealed class OndaRevealEventArgs : EventArgs
{
    internal OndaRevealEventArgs(Control control) => Control = control;

    /// <summary>Görünür olması gereken kontrol. İçinde bulunduğu sayfayı ya da bölümü gösterin.</summary>
    public Control Control { get; }
}
