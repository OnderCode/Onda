namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Zengin metin düzenleyicisi: ekran okuyucu adı.</summary>
    public string RichEditorName { get; set; } = "Zengin metin düzenleyici";

    /// <summary>Kalın düğmesinin ipucu.</summary>
    public string RichBold { get; set; } = "Kalın (Ctrl+B)";

    /// <summary>İtalik düğmesinin ipucu.</summary>
    public string RichItalic { get; set; } = "İtalik (Ctrl+I)";

    /// <summary>Altı çizili düğmesinin ipucu.</summary>
    public string RichUnderline { get; set; } = "Altı çizili (Ctrl+U)";

    /// <summary>Üstü çizili düğmesinin ipucu.</summary>
    public string RichStrikeout { get; set; } = "Üstü çizili";

    /// <summary>Yazıyı büyüt düğmesinin ipucu.</summary>
    public string RichFontLarger { get; set; } = "Yazıyı büyüt";

    /// <summary>Yazıyı küçült düğmesinin ipucu.</summary>
    public string RichFontSmaller { get; set; } = "Yazıyı küçült";

    /// <summary>Yazı rengi seçicisinin ipucu.</summary>
    public string RichTextColor { get; set; } = "Yazı rengi";

    /// <summary>Madde işareti düğmesinin ipucu.</summary>
    public string RichBullet { get; set; } = "Madde işaretli liste";

    /// <summary>Sola hizala düğmesinin ipucu.</summary>
    public string RichAlignLeft { get; set; } = "Sola hizala";

    /// <summary>Ortala düğmesinin ipucu.</summary>
    public string RichAlignCenter { get; set; } = "Ortala";

    /// <summary>Sağa hizala düğmesinin ipucu.</summary>
    public string RichAlignRight { get; set; } = "Sağa hizala";

    /// <summary>Geri al düğmesinin ipucu.</summary>
    public string RichUndo { get; set; } = "Geri al (Ctrl+Z)";

    /// <summary>Yinele düğmesinin ipucu.</summary>
    public string RichRedo { get; set; } = "Yinele (Ctrl+Y)";

    partial void EnglishRichText()
    {
        RichEditorName = "Rich text editor";
        RichBold = "Bold (Ctrl+B)";
        RichItalic = "Italic (Ctrl+I)";
        RichUnderline = "Underline (Ctrl+U)";
        RichStrikeout = "Strikethrough";
        RichFontLarger = "Increase font size";
        RichFontSmaller = "Decrease font size";
        RichTextColor = "Text color";
        RichBullet = "Bulleted list";
        RichAlignLeft = "Align left";
        RichAlignCenter = "Center";
        RichAlignRight = "Align right";
        RichUndo = "Undo (Ctrl+Z)";
        RichRedo = "Redo (Ctrl+Y)";
    }
}
