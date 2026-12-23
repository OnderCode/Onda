namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Komut paletinde sayfaların grubu.</summary>
    public string ShellPagesGroup { get; set; } = "Sayfalar";

    /// <summary>Komut paletinde kabuk komutlarının grubu.</summary>
    public string ShellCommandsGroup { get; set; } = "Komutlar";

    /// <summary>Ayrıntı sayfasındaki geri düğmesinin ipucu ve ekran okuyucu adı.</summary>
    public string ShellBack { get; set; } = "Geri (Alt+Sol)";

    /// <summary>Sayfa ilk kez yüklenemediğinde görünen başlık.</summary>
    public string PageLoadFailed { get; set; } = "Sayfa yüklenemedi";

    /// <summary>Açık sayfa yenilenemediğinde görünen bildirimin başlığı (eski veriler ekranda kalır).</summary>
    public string PageRefreshFailed { get; set; } = "Veriler yenilenemedi";

    /// <summary>Beklenmeyen hata penceresinin başlığı.</summary>
    public string AppErrorTitle { get; set; } = "Beklenmeyen hata";

    /// <summary>Beklenmeyen hata penceresinin açıklaması.</summary>
    public string AppErrorMessage { get; set; } = "Program bir sorunla karşılaştı. Devam edebilirsiniz; sorun sürerse ayrıntıyı kopyalayıp destek için iletin.";

    /// <summary>Program açılırken oluşan hatanın açıklaması (devam edilemez).</summary>
    public string AppStartErrorMessage { get; set; } = "Program açılamadı. Ayrıntıyı kopyalayıp destek için iletebilirsiniz.";

    /// <summary>Hata penceresinde günlük dosyasının yeri: {0} = tam yol.</summary>
    public string AppLogFormat { get; set; } = "Günlük: {0}";

    /// <summary>Hata ayrıntısını panoya kopyalayan düğme.</summary>
    public string AppErrorCopy { get; set; } = "Ayrıntıyı kopyala";

    /// <summary>Kopyalama düğmesinin, kopyalandıktan sonraki metni.</summary>
    public string AppErrorCopied { get; set; } = "Kopyalandı";

    /// <summary>Hata penceresini kapatıp programa dönen düğme.</summary>
    public string AppErrorContinue { get; set; } = "Devam et";

    /// <summary>Hata penceresinden programı kapatan düğme.</summary>
    public string AppErrorClose { get; set; } = "Programı kapat";

    /// <summary>Açılış ekranının ilk durum yazısı.</summary>
    public string AppStarting { get; set; } = "Başlatılıyor…";

    /// <summary>Program başka bir yetkiyle açıkken ikinci kez başlatılınca: {0} = uygulamanın adı.</summary>
    public string AppAlreadyRunningFormat { get; set; } = "{0} zaten açık.";

    partial void EnglishApp()
    {
        ShellPagesGroup = "Pages";
        ShellCommandsGroup = "Commands";
        ShellBack = "Back (Alt+Left)";
        PageLoadFailed = "Could not load the page";
        PageRefreshFailed = "Could not refresh the data";
        AppErrorTitle = "Unexpected error";
        AppErrorMessage = "The program ran into a problem. You can continue; if it keeps happening, copy the details and send them to support.";
        AppStartErrorMessage = "The program could not start. You can copy the details and send them to support.";
        AppLogFormat = "Log: {0}";
        AppErrorCopy = "Copy details";
        AppErrorCopied = "Copied";
        AppErrorContinue = "Continue";
        AppErrorClose = "Close program";
        AppStarting = "Starting…";
        AppAlreadyRunningFormat = "{0} is already running.";
    }
}
