namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Etiketleme kutusu: boşken görünen ipucu.</summary>
    public string MentionPlaceholder { get; set; } = "Yorum yazın… @ ile kişi, # ile kayıt etiketleyin";

    /// <summary>Etiketleme kutusu: gönder düğmesinin metni.</summary>
    public string MentionSend { get; set; } = "Gönder";

    /// <summary>Etiketleme kutusu: gönder düğmesinin ipucu (kısayol dahil).</summary>
    public string MentionSendTip { get; set; } = "Gönder (Ctrl+Enter)";

    /// <summary>Etiketleme kutusu: öneri listesinde eşleşme yoksa görünen metin.</summary>
    public string MentionNoResults { get; set; } = "Eşleşen sonuç yok";

    /// <summary>Etiketleme kutusu: karakter sayacı; {0} yazılan, {1} en çok.</summary>
    public string MentionCounterFormat { get; set; } = "{0} / {1}";

    /// <summary>Etiketleme kutusu: ekran okuyucular için kontrol adı.</summary>
    public string MentionName { get; set; } = "Yorum kutusu";

    partial void EnglishMention()
    {
        MentionPlaceholder = "Write a comment… use @ to mention a person, # to tag a record";
        MentionSend = "Send";
        MentionSendTip = "Send (Ctrl+Enter)";
        MentionNoResults = "No matching results";
        MentionCounterFormat = "{0} of {1}";
        MentionName = "Comment box";
    }
}
