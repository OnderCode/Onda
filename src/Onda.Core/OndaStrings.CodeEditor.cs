namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Kod düzenleyicinin ekran okuyucu adı.</summary>
    public string CodeEditorName { get; set; } = "Kod düzenleyici";

    /// <summary>Bul kutusundaki ipucu metni.</summary>
    public string CodeFindPlaceholder { get; set; } = "Bul";

    /// <summary>Değiştir kutusundaki ipucu metni.</summary>
    public string CodeReplacePlaceholder { get; set; } = "Değiştir";

    /// <summary>Satıra git kutusundaki ipucu; {0} = son satır numarası.</summary>
    public string CodeGoToPlaceholder { get; set; } = "Satıra git (1–{0})";

    /// <summary>Bul çubuğunda eşleşme yokken görünen metin.</summary>
    public string CodeNoResults { get; set; } = "Sonuç yok";

    /// <summary>Büyük/küçük harf duyarlılığı düğmesinin ipucu.</summary>
    public string CodeMatchCaseTip { get; set; } = "Büyük/küçük harf duyarlı";

    /// <summary>Sonraki eşleşme düğmesinin ipucu.</summary>
    public string CodeNextTip { get; set; } = "Sonraki eşleşme";

    /// <summary>Önceki eşleşme düğmesinin ipucu.</summary>
    public string CodePreviousTip { get; set; } = "Önceki eşleşme";

    /// <summary>Değiştirme satırını açıp kapatan düğmenin ipucu.</summary>
    public string CodeToggleReplaceTip { get; set; } = "Değiştirmeyi aç/kapat";

    /// <summary>Tek eşleşmeyi değiştiren düğmenin yazısı.</summary>
    public string CodeReplace { get; set; } = "Değiştir";

    /// <summary>Bütün eşleşmeleri değiştiren düğmenin yazısı.</summary>
    public string CodeReplaceAll { get; set; } = "Tümü";

    /// <summary>Bütün eşleşmeleri değiştiren düğmenin ipucu.</summary>
    public string CodeReplaceAllTip { get; set; } = "Tümünü değiştir";

    /// <summary>Sağ tık menüsünde "Kes".</summary>
    public string CodeCut { get; set; } = "Kes";

    /// <summary>Sağ tık menüsünde "Yapıştır".</summary>
    public string CodePaste { get; set; } = "Yapıştır";

    /// <summary>Sağ tık menüsünde "Tümünü seç".</summary>
    public string CodeSelectAll { get; set; } = "Tümünü seç";

    /// <summary>Sağ tık menüsünde "Yinele".</summary>
    public string CodeRedo { get; set; } = "Yinele";

    partial void EnglishCodeEditor()
    {
        CodeEditorName = "Code editor";
        CodeFindPlaceholder = "Find";
        CodeReplacePlaceholder = "Replace";
        CodeGoToPlaceholder = "Go to line (1–{0})";
        CodeNoResults = "No results";
        CodeMatchCaseTip = "Match case";
        CodeNextTip = "Next match";
        CodePreviousTip = "Previous match";
        CodeToggleReplaceTip = "Toggle replace";
        CodeReplace = "Replace";
        CodeReplaceAll = "All";
        CodeReplaceAllTip = "Replace all";
        CodeCut = "Cut";
        CodePaste = "Paste";
        CodeSelectAll = "Select all";
        CodeRedo = "Redo";
    }
}
