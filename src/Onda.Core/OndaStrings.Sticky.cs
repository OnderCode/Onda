namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Yeni notun başlığı. {0} = alan.</summary>
    public string StickyNewFormat { get; set; } = "{0}: yeni not";

    /// <summary>Değiştirilen notun başlığı. {0} = alan.</summary>
    public string StickyEditFormat { get; set; } = "{0}: notu düzenle";

    /// <summary>Notu kaldıran düğme.</summary>
    public string StickyDone { get; set; } = "Tamam";

    /// <summary>Notu kaldıran düğmenin ipucu.</summary>
    public string StickyDoneHint { get; set; } = "İş bitti, not herkesten kalkar";

    /// <summary>Notu değiştiren düğme.</summary>
    public string StickyEdit { get; set; } = "Düzenle";

    /// <summary>Alana bir not daha ekleyen düğme.</summary>
    public string StickyAdd { get; set; } = "Not ekle";

    /// <summary>Sığmayan notlar. {0} = sayı.</summary>
    public string StickyMoreFormat { get; set; } = "{0} not daha";

    /// <summary>Not kutusunun adı (ekran okuyucu).</summary>
    public string StickyTextName { get; set; } = "Not";

    /// <summary>Süre seçiminin adı (ekran okuyucu).</summary>
    public string StickyUntilName { get; set; } = "Not ne zamana kadar dursun";

    /// <summary>Not kaldırılana kadar durur.</summary>
    public string StickyForever { get; set; } = "Süresiz";

    /// <summary>Not yarın akşama kadar durur.</summary>
    public string StickyTomorrow { get; set; } = "Yarın";

    /// <summary>Not bir hafta durur.</summary>
    public string StickyWeek { get; set; } = "1 hafta";

    /// <summary>Not bir ay durur.</summary>
    public string StickyMonth { get; set; } = "1 ay";

    /// <summary>Notun son günü. {0} = tarih.</summary>
    public string StickyUntilFormat { get; set; } = "{0} gününe kadar";

    /// <summary>Not yazarken tuşları hatırlatan satır.</summary>
    public string StickyKeys { get; set; } = "Enter kaydeder, Shift+Enter yeni satır";

    /// <summary>Notun ekran okuyucudaki adı. {0} = alan, {1} = metin, {2} = yazan ve zaman.</summary>
    public string StickyReadFormat { get; set; } = "{0} notu: {1} ({2})";

    /// <summary>Notu olan sekmenin ekran okuyucudaki eki. {0} = sayı.</summary>
    public string StickyTabFormat { get; set; } = "{0} not";

    /// <summary>Not kaldırıldı.</summary>
    public string StickyRemoved { get; set; } = "Not kaldırıldı.";

    /// <summary>Not saklanamadı.</summary>
    public string StickySaveFailed { get; set; } = "Not kaydedilemedi, yeniden deneyin.";

    /// <summary>Notlar okunamadı.</summary>
    public string StickyLoadFailed { get; set; } = "Notlar okunamadı.";

    /// <summary>Kayıt henüz anahtar almadı.</summary>
    public string StickyUnsaved { get; set; } = "Not bırakmak için önce kaydı kaydedin.";

    /// <summary>İmleç not bırakılabilecek bir yerde değil.</summary>
    public string StickyNothing { get; set; } = "Not bırakmak için bir kaydın alanına gelin.";

    /// <summary>Pencerede not yok.</summary>
    public string StickyNone { get; set; } = "Bu pencerede not yok.";

    partial void EnglishSticky()
    {
        StickyNewFormat = "{0}: new note";
        StickyEditFormat = "{0}: edit note";
        StickyDone = "Done";
        StickyDoneHint = "Finished: removes the note for everyone";
        StickyEdit = "Edit";
        StickyAdd = "Add note";
        StickyMoreFormat = "{0} more notes";
        StickyTextName = "Note";
        StickyUntilName = "How long the note stays";
        StickyForever = "No limit";
        StickyTomorrow = "Tomorrow";
        StickyWeek = "1 week";
        StickyMonth = "1 month";
        StickyUntilFormat = "until {0}";
        StickyKeys = "Enter saves, Shift+Enter adds a line";
        StickyReadFormat = "Note on {0}: {1} ({2})";
        StickyTabFormat = "{0} notes";
        StickyRemoved = "Note removed.";
        StickySaveFailed = "The note couldn't be saved, try again.";
        StickyLoadFailed = "Notes couldn't be read.";
        StickyUnsaved = "Save the record before leaving a note.";
        StickyNothing = "Move to a field of a record to leave a note.";
        StickyNone = "There are no notes in this window.";
    }
}
