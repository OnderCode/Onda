namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Geçmiş çubuğunun erişilebilirlik adı.</summary>
    public string RewindName { get; set; } = "Tablo geçmişi";

    /// <summary>Çubuğun sağ ucu ve bugünkü hâl.</summary>
    public string RewindNow { get; set; } = "Şimdi";

    /// <summary>Bugüne dönen düğme ve menü öğesi.</summary>
    public string RewindBackToNow { get; set; } = "Şimdiye dön";

    /// <summary>Önceki değişiklik düğmesi.</summary>
    public string RewindPrevious { get; set; } = "Önceki değişiklik";

    /// <summary>Sonraki değişiklik düğmesi.</summary>
    public string RewindNext { get; set; } = "Sonraki değişiklik";

    /// <summary>Günlükteki değişiklik sayısı. {0} = sayı.</summary>
    public string RewindCountFormat { get; set; } = "{0} değişiklik";

    /// <summary>Günlük boşken.</summary>
    public string RewindEmpty { get; set; } = "Henüz değişiklik kaydı yok";

    /// <summary>Tablo sunucu kipindeyken.</summary>
    public string RewindServerMode { get; set; } = "Sunucu kipinde geçmiş gösterilemez";

    /// <summary>Alan değişikliği. {0} = kayıt, {1} = alan, {2} = eski değer, {3} = yeni değer.</summary>
    public string RewindUpdatedFormat { get; set; } = "{0} · {1}: {2} → {3}";

    /// <summary>Kayıt ekleme. {0} = kayıt.</summary>
    public string RewindAddedFormat { get; set; } = "{0} eklendi";

    /// <summary>Kayıt silme. {0} = kayıt.</summary>
    public string RewindRemovedFormat { get; set; } = "{0} silindi";

    /// <summary>Boş değerin yazılışı.</summary>
    public string RewindBlank { get; set; } = "(boş)";

    /// <summary>Geçmişteki hücrenin ipucu. {0} = o anki değer, {1} = bugünkü değer.</summary>
    public string RewindCellFormat { get; set; } = "O an: {0}\nŞimdi: {1}";

    /// <summary>İpucunda, değeri sonradan değiştiren. {0} = zaman ve kişi.</summary>
    public string RewindChangedByFormat { get; set; } = "Değiştiren: {0}";

    /// <summary>Menü: hücreyi o anki değerine döndürür. {0} = değer.</summary>
    public string RewindRestoreFormat { get; set; } = "Bu değeri geri getir: {0}";

    /// <summary>Menü: hücrenin önceki değişikliği.</summary>
    public string RewindCellPrevious { get; set; } = "Bu hücrenin önceki değişikliği";

    /// <summary>Menü: hücrenin sonraki değişikliği.</summary>
    public string RewindCellNext { get; set; } = "Bu hücrenin sonraki değişikliği";

    partial void EnglishRewind()
    {
        RewindName = "Table history";
        RewindNow = "Now";
        RewindBackToNow = "Back to now";
        RewindPrevious = "Previous change";
        RewindNext = "Next change";
        RewindCountFormat = "{0} changes";
        RewindEmpty = "No changes recorded yet";
        RewindServerMode = "History is not available in server mode";
        RewindUpdatedFormat = "{0} · {1}: {2} → {3}";
        RewindAddedFormat = "{0} added";
        RewindRemovedFormat = "{0} deleted";
        RewindBlank = "(blank)";
        RewindCellFormat = "Then: {0}\nNow: {1}";
        RewindChangedByFormat = "Changed by: {0}";
        RewindRestoreFormat = "Restore this value: {0}";
        RewindCellPrevious = "Previous change of this cell";
        RewindCellNext = "Next change of this cell";
    }
}
