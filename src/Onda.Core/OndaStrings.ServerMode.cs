namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Sunucu modu: sağlayıcı hata verince grid'de görünen başlık.</summary>
    public string ServerLoadFailed { get; set; } = "Veriler yüklenemedi";

    /// <summary>Sunucu modu: hata satırındaki yeniden deneme düğmesi.</summary>
    public string ServerRetry { get; set; } = "Yeniden dene";

    /// <summary>Sunucu modu: sayfa beklenirken alt bilgide kayıt sayısının yanına eklenen yazı.</summary>
    public string ServerLoadingPage { get; set; } = "sayfa yükleniyor…";

    /// <summary>Sunucu modu: ekran okuyucu için yüklenmemiş satırın adı.</summary>
    public string ServerRowLoading { get; set; } = "Satır yükleniyor";

    partial void EnglishServerMode()
    {
        ServerLoadFailed = "Couldn't load data";
        ServerRetry = "Try again";
        ServerLoadingPage = "loading page…";
        ServerRowLoading = "Row loading";
    }
}
