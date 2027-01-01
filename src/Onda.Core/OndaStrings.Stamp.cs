namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Kaşe menüsünün başlığı. {0} = kayıt.</summary>
    public string StampMenuFormat { get; set; } = "Kaşe: {0}";

    /// <summary>Basılmış kaşeyi kaldıran menü satırı. {0} = kaşe, {1} = basan ve tarih.</summary>
    public string StampRemoveFormat { get; set; } = "Kaldır: {0} ({1})";

    /// <summary>Basılmış, kullanıcının kaldıramadığı kaşenin menü satırı. {0} = kaşe, {1} = basan ve tarih.</summary>
    public string StampThereFormat { get; set; } = "{0} ({1})";

    /// <summary>Kaşe taşınırken tuşları hatırlatan satır.</summary>
    public string StampPlaceHint { get; set; } = "Tıkla ya da Enter: bas  ·  Esc: vazgeç";

    /// <summary>Kaşe basıldı. {0} = kaşe.</summary>
    public string StampDoneFormat { get; set; } = "{0} kaşesi basıldı.";

    /// <summary>Kaşe kaldırıldı. {0} = kaşe.</summary>
    public string StampRemovedFormat { get; set; } = "{0} kaşesi kaldırıldı.";

    /// <summary>Program kaşeye izin vermedi, nedenini de söylemedi. {0} = kaşe.</summary>
    public string StampRefusedFormat { get; set; } = "{0} kaşesi bu kayda basılamaz.";

    /// <summary>Kaşenin okunuşu (ipucu ve ekran okuyucu). {0} = kaşe, {1} = basan ve tarih.</summary>
    public string StampReadFormat { get; set; } = "{0} kaşesi: {1}";

    /// <summary>Tabloda sığmayan kaşelerin sayısı. {0} = sayı.</summary>
    public string StampMoreFormat { get; set; } = "+{0}";

    /// <summary>Kullanıcının bu kayda basabileceği kaşe yok.</summary>
    public string StampNoneAllowed { get; set; } = "Bu kayda basabileceğiniz bir kaşe yok.";

    /// <summary>İmleç kaşe basılabilecek bir kayıtta değil.</summary>
    public string StampNothing { get; set; } = "Kaşe basmak için bir kaydın üstüne gelin.";

    /// <summary>Kayıt henüz anahtar almadı.</summary>
    public string StampUnsaved { get; set; } = "Kaşe basmak için önce kaydı kaydedin.";

    /// <summary>Kaşe saklanamadı.</summary>
    public string StampSaveFailed { get; set; } = "Kaşe kaydedilemedi, yeniden deneyin.";

    /// <summary>Kaşeler okunamadı.</summary>
    public string StampLoadFailed { get; set; } = "Kaşeler okunamadı.";

    partial void EnglishStamp()
    {
        StampMenuFormat = "Stamp: {0}";
        StampRemoveFormat = "Remove: {0} ({1})";
        StampThereFormat = "{0} ({1})";
        StampPlaceHint = "Click or Enter: stamp  ·  Esc: cancel";
        StampDoneFormat = "Stamped {0}.";
        StampRemovedFormat = "{0} stamp removed.";
        StampRefusedFormat = "{0} can't be stamped on this record.";
        StampReadFormat = "{0} stamp: {1}";
        StampMoreFormat = "+{0}";
        StampNoneAllowed = "There is no stamp you can use on this record.";
        StampNothing = "Move to a record to stamp it.";
        StampUnsaved = "Save the record before stamping it.";
        StampSaveFailed = "The stamp couldn't be saved, try again.";
        StampLoadFailed = "Stamps couldn't be read.";
    }
}
