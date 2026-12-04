namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Maskeli giriş kutusu: maske tam doldurulmadığında gösterilen hata.</summary>
    public string MaskIncomplete { get; set; } = "Alanı eksiksiz doldurun.";

    partial void EnglishMask()
    {
        MaskIncomplete = "Fill in the whole field.";
    }
}
