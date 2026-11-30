namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Ürün turu: önceki adıma dönen düğme.</summary>
    public string TourBack { get; set; } = "Geri";

    /// <summary>Ürün turu: sonraki adıma geçen (birincil) düğme.</summary>
    public string TourNext { get; set; } = "İleri";

    /// <summary>Ürün turu: son adımdaki bitirme düğmesi.</summary>
    public string TourFinish { get; set; } = "Bitir";

    /// <summary>Ürün turu: turu erken kapatan bağlantı.</summary>
    public string TourSkip { get; set; } = "Turu atla";

    /// <summary>Ürün turu: ilerleme metni; {0} geçerli adım, {1} toplam adım.</summary>
    public string TourStepFormat { get; set; } = "{0} / {1}";

    /// <summary>Ürün turu: ekran okuyucular için pencere adı.</summary>
    public string TourName { get; set; } = "Ürün turu";

    partial void EnglishTour()
    {
        TourBack = "Back";
        TourNext = "Next";
        TourFinish = "Finish";
        TourSkip = "Skip tour";
        TourStepFormat = "{0} of {1}";
        TourName = "Product tour";
    }
}
