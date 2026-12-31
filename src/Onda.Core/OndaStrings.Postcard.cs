namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Resim önizleme penceresinin başlığı.</summary>
    public string PostcardWindow { get; set; } = "Resim olarak paylaş";

    /// <summary>Resmi panoya kopyalayan düğme.</summary>
    public string PostcardCopy { get; set; } = "Resmi kopyala";

    /// <summary>Resmi dosyaya kaydeden düğme.</summary>
    public string PostcardSave { get; set; } = "PNG kaydet";

    /// <summary>Kaydetme penceresinin dosya türü süzgeci.</summary>
    public string PostcardFilter { get; set; } = "PNG resmi (*.png)|*.png";

    /// <summary>Başlık boşsa önerilen dosya adı.</summary>
    public string PostcardFileName { get; set; } = "Kayıtlar";

    /// <summary>Kolon listesinin adı.</summary>
    public string PostcardColumns { get; set; } = "Resimdeki kolonlar";

    /// <summary>Başlık boşken önizlemede görünen yazı; resme çizilmez.</summary>
    public string PostcardAddTitle { get; set; } = "Başlık ekle";

    /// <summary>Başlığın ipucu.</summary>
    public string PostcardEditTitle { get; set; } = "Başlığı değiştir (F2)";

    /// <summary>Resimdeki bir kolonun ipucu. {0} = kolon.</summary>
    public string PostcardHideFormat { get; set; } = "{0}: resimden çıkar";

    /// <summary>Kolon çıkarıldı (ekran okuyucu). {0} = kolon.</summary>
    public string PostcardHiddenFormat { get; set; } = "{0} resimden çıkarıldı";

    /// <summary>Kolon geri kondu (ekran okuyucu). {0} = kolon.</summary>
    public string PostcardShownFormat { get; set; } = "{0} resme eklendi";

    /// <summary>Programın paylaşıma kapattığı kolon. {0} = kolon.</summary>
    public string PostcardLockedFormat { get; set; } = "{0} paylaşıma kapalı";

    /// <summary>Son kolon çıkarılmak istendi.</summary>
    public string PostcardLastColumn { get; set; } = "Resimde en az bir kolon kalmalı.";

    /// <summary>Resme sığmayan kayıtlar. {0} = sayı.</summary>
    public string PostcardMoreFormat { get; set; } = "+{0} kayıt daha";

    /// <summary>Toplam satırı. {0} = "12 kayıt".</summary>
    public string PostcardTotalFormat { get; set; } = "Toplam ({0})";

    /// <summary>Tablo geçmişteyken resme yazılan not. {0} = tarih ve saat.</summary>
    public string PostcardPastFormat { get; set; } = "{0} tarihindeki durum";

    /// <summary>Önizlemenin alt satırı. {0} = "12 kayıt", {1} ve {2} = genişlik ve yükseklik.</summary>
    public string PostcardInfoFormat { get; set; } = "{0}  ·  {1} × {2} piksel";

    /// <summary>Seçimde birden çok değer var. {0} = sayı, {1} = kolon, {2} = değerler.</summary>
    public string PostcardMixedFormat { get; set; } = "Seçimde {0} farklı {1} var: {2}";

    /// <summary>Karışık seçimde kopyalamadan önce sorulan soru.</summary>
    public string PostcardMixedAsk { get; set; } = "Yine de paylaşılsın mı?";

    /// <summary>Resim panoya kondu.</summary>
    public string PostcardCopied { get; set; } = "Resim kopyalandı. Mesaja Ctrl+V ile yapıştırın.";

    /// <summary>Resim dosyaya yazıldı. {0} = dosya adı.</summary>
    public string PostcardSavedFormat { get; set; } = "{0} kaydedildi";

    /// <summary>Pano başka programda.</summary>
    public string PostcardCopyFailed { get; set; } = "Pano şu an kullanılıyor, yeniden deneyin.";

    /// <summary>Program paylaşmaya izin vermedi.</summary>
    public string PostcardDenied { get; set; } = "Bu kayıtların paylaşılmasına izin verilmiyor.";

    /// <summary>Seçili kayıt yok.</summary>
    public string PostcardNothing { get; set; } = "Önce tablodan kayıt seçin.";

    /// <summary>Bütün kolonlar paylaşıma kapalı.</summary>
    public string PostcardNoColumns { get; set; } = "Bu tabloda paylaşılabilecek kolon yok.";

    partial void EnglishPostcard()
    {
        PostcardWindow = "Share as image";
        PostcardCopy = "Copy image";
        PostcardSave = "Save PNG";
        PostcardFilter = "PNG image (*.png)|*.png";
        PostcardFileName = "Records";
        PostcardColumns = "Columns in the image";
        PostcardAddTitle = "Add a title";
        PostcardEditTitle = "Edit title (F2)";
        PostcardHideFormat = "{0}: remove from image";
        PostcardHiddenFormat = "{0} removed from the image";
        PostcardShownFormat = "{0} added to the image";
        PostcardLockedFormat = "{0} can't be shared";
        PostcardLastColumn = "The image needs at least one column.";
        PostcardMoreFormat = "+{0} more records";
        PostcardTotalFormat = "Total ({0})";
        PostcardPastFormat = "As of {0}";
        PostcardInfoFormat = "{0}  ·  {1} × {2} pixels";
        PostcardMixedFormat = "The selection has {0} different values for {1}: {2}";
        PostcardMixedAsk = "Share it anyway?";
        PostcardCopied = "Image copied. Paste it into your message with Ctrl+V.";
        PostcardSavedFormat = "{0} saved";
        PostcardCopyFailed = "The clipboard is busy, try again.";
        PostcardDenied = "Sharing these records isn't allowed.";
        PostcardNothing = "Select records in the grid first.";
        PostcardNoColumns = "This grid has no columns that can be shared.";
    }
}
