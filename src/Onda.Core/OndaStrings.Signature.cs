namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>İmza alanı boşken ortada görünen ipucu.</summary>
    public string SignatureHint { get; set; } = "Buraya imzalayın";

    /// <summary>Zorunlu imza alanı boş bırakılınca gösterilen hata.</summary>
    public string SignatureRequired { get; set; } = "Lütfen imzalayın.";

    /// <summary>İmza alanının ekran okuyucu adı.</summary>
    public string SignatureName { get; set; } = "İmza alanı";

    /// <summary>İmza alanı boşken ekran okuyucuya bildirilen değer (ve salt okunur boş alanın yazısı).</summary>
    public string SignatureEmptyState { get; set; } = "İmzalanmadı";

    /// <summary>İmza atılmışken ekran okuyucuya bildirilen değer.</summary>
    public string SignatureSignedState { get; set; } = "İmzalandı";

    partial void EnglishSignature()
    {
        SignatureHint = "Sign here";
        SignatureRequired = "Please sign.";
        SignatureName = "Signature area";
        SignatureEmptyState = "Not signed";
        SignatureSignedState = "Signed";
    }
}
