namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Pencerede arama kutusunun silik yazısı ve ekran okuyucudaki adı.</summary>
    public string FindPlaceholder { get; set; } = "Bu pencerede ara";

    /// <summary>Aranan metin pencerede yok.</summary>
    public string FindNone { get; set; } = "Sonuç yok";

    /// <summary>Sonuç sayısı. {0} = sayı.</summary>
    public string FindCountFormat { get; set; } = "{0} sonuç";

    /// <summary>Bulunan yer ekranda gösterilemiyor. {0} = alan.</summary>
    public string FindHiddenFormat { get; set; } = "{0} şu an ekranda gösterilemiyor.";

    partial void EnglishFind()
    {
        FindPlaceholder = "Find in this window";
        FindNone = "No results";
        FindCountFormat = "{0} results";
        FindHiddenFormat = "{0} can't be shown right now.";
    }
}
