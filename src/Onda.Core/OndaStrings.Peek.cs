namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Kayıt kartında henüz gelmemiş değer (ekran okuyucu için).</summary>
    public string PeekLoading { get; set; } = "yükleniyor";

    /// <summary>Kayıt kartında alınamayan değer.</summary>
    public string PeekFailed { get; set; } = "Alınamadı";

    /// <summary>Kayıt kartında boş değerin yazılışı.</summary>
    public string PeekBlank { get; set; } = "—";

    /// <summary>Karta sığmayan alanlar. {0} = sayı.</summary>
    public string PeekMoreFormat { get; set; } = "+{0} alan daha";

    /// <summary>Tablo geçmişteyken bugünkü bilgileri gösteren kartın notu.</summary>
    public string PeekTodayNote { get; set; } = "Karttaki bilgiler bugüne ait";

    /// <summary>Kartın alt satırı: ok tuşlarıyla gezinme.</summary>
    public string PeekHintMove { get; set; } = "↑ ↓ gez";

    /// <summary>Kartın alt satırı: tuş basılı tutulurken.</summary>
    public string PeekHintRelease { get; set; } = "Bırakınca kapanır";

    /// <summary>Kartın alt satırı: tam kaydı açma.</summary>
    public string PeekHintOpen { get; set; } = "Enter: aç";

    /// <summary>Kartın alt satırı: kapatma.</summary>
    public string PeekHintClose { get; set; } = "Esc: kapat";

    partial void EnglishPeek()
    {
        PeekLoading = "loading";
        PeekFailed = "Unavailable";
        PeekBlank = "—";
        PeekMoreFormat = "+{0} more fields";
        PeekTodayNote = "This card shows today's data";
        PeekHintMove = "↑ ↓ browse";
        PeekHintRelease = "Release to close";
        PeekHintOpen = "Enter: open";
        PeekHintClose = "Esc: close";
    }
}
