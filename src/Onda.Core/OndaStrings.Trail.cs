namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Son yerler listesinin başlığı.</summary>
    public string TrailTitle { get; set; } = "Nerede kalmıştım?";

    /// <summary>Listenin ilk satırı: hiçbir yere gitmeden kapatır.</summary>
    public string TrailStay { get; set; } = "Burada kal";

    /// <summary>Dönülecek yer yokken gösterilen bildirim.</summary>
    public string TrailEmpty { get; set; } = "Henüz değiştirdiğiniz bir yer yok.";

    /// <summary>Listenin alt satırı: kısayolun tuşları basılı tutulurken.</summary>
    public string TrailHintHeld { get; set; } = "↑ ↓ seç  ·  Bırakınca gider";

    /// <summary>Listenin alt satırı: liste açık dururken.</summary>
    public string TrailHintOpen { get; set; } = "↑ ↓ seç  ·  Enter: git  ·  Esc: kapat";

    /// <summary>Boş değerin yazılışı.</summary>
    public string TrailBlank { get; set; } = "(boş)";

    /// <summary>İşaretli onay kutusunun değeri.</summary>
    public string TrailOn { get; set; } = "Açık";

    /// <summary>İşaretsiz onay kutusunun değeri.</summary>
    public string TrailOff { get; set; } = "Kapalı";

    /// <summary>Kayıt tablodaki filtre yüzünden görünmüyor. {0} = kayıt.</summary>
    public string TrailFilteredFormat { get; set; } = "{0} şu anki filtrede görünmüyor.";

    /// <summary>Kayıt silinmiş ya da artık açılamıyor. {0} = kayıt.</summary>
    public string TrailGoneFormat { get; set; } = "{0} artık bulunamıyor.";

    /// <summary>Yer, önde duran pencere kapanmadan açılamaz.</summary>
    public string TrailBlocked { get; set; } = "Önce öndeki pencereyi kapatın.";

    /// <summary>Alan var ama ekranda gösterilemiyor. {0} = alan.</summary>
    public string TrailHiddenFormat { get; set; } = "{0} alanı şu an ekranda görünmüyor.";

    /// <summary>Kayıt açılırken hata oluştu (bildirim başlığı).</summary>
    public string TrailOpenFailed { get; set; } = "Kayıt açılamadı";

    partial void EnglishTrail()
    {
        TrailTitle = "Where was I?";
        TrailStay = "Stay here";
        TrailEmpty = "You haven't changed anything yet.";
        TrailHintHeld = "↑ ↓ choose  ·  Release to go";
        TrailHintOpen = "↑ ↓ choose  ·  Enter: go  ·  Esc: close";
        TrailBlank = "(empty)";
        TrailOn = "On";
        TrailOff = "Off";
        TrailFilteredFormat = "{0} is hidden by the current filter.";
        TrailGoneFormat = "{0} can no longer be found.";
        TrailBlocked = "Close the window in front first.";
        TrailHiddenFormat = "The {0} field isn't visible right now.";
        TrailOpenFailed = "Couldn't open the record";
    }
}
