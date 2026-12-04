namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Bölünmüş düğme: ok düğmesinin ipucu ve ekran okuyucu adı.</summary>
    public string SplitButtonMore { get; set; } = "Diğer seçenekler";

    partial void EnglishSplitButton()
    {
        SplitButtonMore = "More options";
    }
}
