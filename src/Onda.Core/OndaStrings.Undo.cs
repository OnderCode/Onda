namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Yinele düğmesi ve menü metni.</summary>
    public string Redo { get; set; } = "Yinele";

    /// <summary>Geri al ipucu: {0} = adımın adı (örn. "Geri al: Ünvan değişikliği").</summary>
    public string UndoFormat { get; set; } = "Geri al: {0}";

    /// <summary>Yinele ipucu: {0} = adımın adı.</summary>
    public string RedoFormat { get; set; } = "Yinele: {0}";

    /// <summary>Bir alanın değişikliğinin adı: {0} = alanın başlığı (örn. "Ünvan değişikliği").</summary>
    public string UndoChangeFormat { get; set; } = "{0} değişikliği";

    /// <summary>Tablo satırının sürükleyerek taşınmasının adı.</summary>
    public string UndoRowMove { get; set; } = "Satır taşıma";

    /// <summary>Geri al/yinele geçmişi boşken gösterilen metin.</summary>
    public string UndoHistoryEmpty { get; set; } = "Henüz değişiklik yok";

    partial void EnglishUndo()
    {
        Redo = "Redo";
        UndoFormat = "Undo: {0}";
        RedoFormat = "Redo: {0}";
        UndoChangeFormat = "{0} change";
        UndoRowMove = "Row move";
        UndoHistoryEmpty = "No changes yet";
    }
}
