namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Kayıt bağlantısı panoya kopyalandı (bildirim başlığı).</summary>
    public string LinkCopied { get; set; } = "Bağlantı kopyalandı";

    /// <summary>İmlecin bulunduğu yerde bağlantısı alınacak kayıt yok.</summary>
    public string LinkNothing { get; set; } = "Burada bağlantısı alınacak bir kayıt yok.";

    /// <summary>Kayıt daha kaydedilmediği için bağlantısı yok.</summary>
    public string LinkUnsaved { get; set; } = "Kayıt henüz kaydedilmedi. Önce kaydedin.";

    /// <summary>Panoya yazılamadı.</summary>
    public string LinkCopyFailed { get; set; } = "Pano şu an kullanılamıyor, yeniden deneyin.";

    /// <summary>Şeritteki düğme: kaydı açar.</summary>
    public string LinkOpen { get; set; } = "Aç";

    /// <summary>Şeridin alt satırı. {0} = kısayol.</summary>
    public string LinkHintFormat { get; set; } = "Kayıt bağlantısı  ·  {0}";

    /// <summary>Panoda bu programın bağlantısı yok.</summary>
    public string LinkClipboardEmpty { get; set; } = "Panoda bir kayıt bağlantısı yok.";

    /// <summary>Metin bu programın tanıdığı bir bağlantı değil.</summary>
    public string LinkUnknown { get; set; } = "Bu bağlantı tanınmadı.";

    /// <summary>Bağlantı başka firmadan (ya da şubeden, yıldan). {0} = bağlantınınki, {1} = açık olan.</summary>
    public string LinkScopeFormat { get; set; } = "Bağlantı “{0}” için, açık olan “{1}”.";

    /// <summary>Bağlantıda ya da programda firma belirtilmemiş.</summary>
    public string LinkScopeNone { get; set; } = "belirtilmemiş";

    /// <summary>Kayıt yok ya da kullanıcı açamıyor. {0} = kayıt.</summary>
    public string LinkNotFoundFormat { get; set; } = "{0} bulunamadı ya da açma yetkiniz yok.";

    /// <summary>Kayıt açıldı ama alan bu ekranda yok. {0} = alan.</summary>
    public string LinkNoFieldFormat { get; set; } = "{0} alanı bu ekranda bulunamadı.";

    /// <summary>Kayıt yalnız listeden gösterilebiliyor ve liste açık değil. {0} = kayıt.</summary>
    public string LinkNoScreenFormat { get; set; } = "{0} için açık bir liste yok. Listeyi açıp yeniden deneyin.";

    partial void EnglishLink()
    {
        LinkCopied = "Link copied";
        LinkNothing = "There is no record to link to here.";
        LinkUnsaved = "This record hasn't been saved yet. Save it first.";
        LinkCopyFailed = "The clipboard is busy, try again.";
        LinkOpen = "Open";
        LinkHintFormat = "Record link  ·  {0}";
        LinkClipboardEmpty = "There is no record link on the clipboard.";
        LinkUnknown = "This link wasn't recognized.";
        LinkScopeFormat = "The link is for “{0}”, but “{1}” is open.";
        LinkScopeNone = "not specified";
        LinkNotFoundFormat = "{0} wasn't found, or you don't have access to it.";
        LinkNoFieldFormat = "There is no {0} field on this screen.";
        LinkNoScreenFormat = "No open list shows {0}. Open the list and try again.";
    }
}
