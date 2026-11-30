namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Baskı önizleme penceresinin başlığı (belgenin başlığı yoksa).</summary>
    public string PrintPreviewTitle { get; set; } = "Baskı önizleme";

    /// <summary>"PDF olarak kaydet" düğmesi ve kayıt penceresinin başlığı.</summary>
    public string PrintSavePdf { get; set; } = "PDF olarak kaydet";

    /// <summary>Dikey sayfa yönü.</summary>
    public string PrintPortrait { get; set; } = "Dikey";

    /// <summary>Yatay sayfa yönü.</summary>
    public string PrintLandscape { get; set; } = "Yatay";

    /// <summary>Sayfanın tamamını gösteren yakınlaştırma.</summary>
    public string PrintFitPage { get; set; } = "Sayfaya sığdır";

    /// <summary>Sayfayı pencere genişliğine sığdıran yakınlaştırma.</summary>
    public string PrintFitWidth { get; set; } = "Genişliğe sığdır";

    /// <summary>Gerçek boyut (yüzde yüz) yakınlaştırma.</summary>
    public string PrintActualSize { get; set; } = "%100";

    /// <summary>Yakınlaştırma yüzdesi. {0}: yüzde sayısı.</summary>
    public string PrintZoomFormat { get; set; } = "%{0}";

    /// <summary>Sayfa altbilgisindeki sayfa numarası. {0}: sayfa, {1}: toplam sayfa.</summary>
    public string PrintPageOfFormat { get; set; } = "Sayfa {0} / {1}";

    /// <summary>Önceki sayfa düğmesinin ipucu.</summary>
    public string PrintPrevPageTip { get; set; } = "Önceki sayfa (PageUp)";

    /// <summary>Sonraki sayfa düğmesinin ipucu.</summary>
    public string PrintNextPageTip { get; set; } = "Sonraki sayfa (PageDown)";

    /// <summary>PDF yazıcısı bulunamadığında gösterilen uyarı.</summary>
    public string PrintNoPdfPrinter { get; set; } = "Bu bilgisayarda “Microsoft Print to PDF” yazıcısı bulunamadı. Yazdır düğmesiyle başka bir PDF yazıcısı seçebilirsiniz.";

    /// <summary>Hiç yazıcı kurulu değilken gösterilen uyarı.</summary>
    public string PrintNoPrinter { get; set; } = "Bu bilgisayarda kurulu bir yazıcı yok. Belgeyi PDF olarak kaydedebilirsiniz.";

    /// <summary>Yazdırma ya da PDF kaydı başarısız olunca. {0}: hata iletisi.</summary>
    public string PrintFailedFormat { get; set; } = "Yazdırılamadı: {0}";

    /// <summary>PDF kaydedilince gösterilen bildirim. {0}: dosya adı.</summary>
    public string PrintPdfSavedFormat { get; set; } = "PDF kaydedildi: {0}";

    /// <summary>PDF kayıt penceresinin dosya türü süzgeci.</summary>
    public string PrintPdfFilter { get; set; } = "PDF dosyası (*.pdf)|*.pdf";

    /// <summary>Belgenin başlığı boşsa önizleme penceresinde ve PDF dosya adında kullanılan ad.</summary>
    public string PrintUntitled { get; set; } = "Adsız belge";

    partial void EnglishPrint()
    {
        PrintPreviewTitle = "Print preview";
        PrintSavePdf = "Save as PDF";
        PrintPortrait = "Portrait";
        PrintLandscape = "Landscape";
        PrintFitPage = "Fit page";
        PrintFitWidth = "Fit width";
        PrintActualSize = "100%";
        PrintZoomFormat = "{0}%";
        PrintPageOfFormat = "Page {0} / {1}";
        PrintPrevPageTip = "Previous page (PageUp)";
        PrintNextPageTip = "Next page (PageDown)";
        PrintNoPdfPrinter = "The “Microsoft Print to PDF” printer was not found on this computer. You can pick another PDF printer with the Print button.";
        PrintNoPrinter = "No printer is installed on this computer. You can save the document as a PDF.";
        PrintFailedFormat = "Could not print: {0}";
        PrintPdfSavedFormat = "PDF saved: {0}";
        PrintPdfFilter = "PDF file (*.pdf)|*.pdf";
        PrintUntitled = "Untitled document";
    }
}
