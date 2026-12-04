namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Durum akışı: tamamlanan adımın durum metni.</summary>
    public string StatusFlowDone { get; set; } = "Tamamlandı";

    /// <summary>Durum akışı: süren adımın durum metni.</summary>
    public string StatusFlowCurrent { get; set; } = "Sürüyor";

    /// <summary>Durum akışı: sırası gelmemiş adımın durum metni.</summary>
    public string StatusFlowPending { get; set; } = "Bekliyor";

    /// <summary>Durum akışı: atlanan adımın durum metni.</summary>
    public string StatusFlowSkipped { get; set; } = "Atlandı";

    /// <summary>Durum akışı: hata veren adımın durum metni.</summary>
    public string StatusFlowFailed { get; set; } = "Başarısız";

    /// <summary>Durum akışı: ekran okuyucular için kontrol adı.</summary>
    public string StatusFlowName { get; set; } = "İş akışı";

    partial void EnglishStatusFlow()
    {
        StatusFlowDone = "Completed";
        StatusFlowCurrent = "In progress";
        StatusFlowPending = "Waiting";
        StatusFlowSkipped = "Skipped";
        StatusFlowFailed = "Failed";
        StatusFlowName = "Workflow";
    }
}
