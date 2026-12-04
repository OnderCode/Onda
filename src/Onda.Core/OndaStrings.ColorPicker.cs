namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Renk seçici: renk yokken kutuda görünen ipucu.</summary>
    public string ColorPickerPlaceholder { get; set; } = "Renk seçin";

    /// <summary>Renk seçici: hazır renkler başlığı.</summary>
    public string ColorPickerSwatches { get; set; } = "Hazır renkler";

    /// <summary>Renk seçici: uygulamanın eklediği özel renkler başlığı.</summary>
    public string ColorPickerCustom { get; set; } = "Özel renkler";

    /// <summary>Renk seçici: son kullanılan renkler başlığı.</summary>
    public string ColorPickerRecent { get; set; } = "Son kullanılanlar";

    /// <summary>Renk seçici: damlalık düğmesinin ipucu.</summary>
    public string ColorPickerEyedropper { get; set; } = "Ekrandan renk al";

    /// <summary>Renk seçici: damlalık açıkken ekranda görünen yönerge.</summary>
    public string ColorPickerEyedropperHint { get; set; } = "Rengi almak için tıklayın · Esc ile vazgeçin";

    /// <summary>Renk seçici: saydamlık alanının adı.</summary>
    public string ColorPickerOpacity { get; set; } = "Saydamlık";

    /// <summary>Renk seçici: ekran okuyucular için kontrol adı.</summary>
    public string ColorPickerName { get; set; } = "Renk seçici";

    /// <summary>Renk seçici: geçersiz renk yazıldığında hata metni.</summary>
    public string ColorPickerInvalid { get; set; } = "Geçerli bir renk girin (örn. #2563EB)";

    partial void EnglishColorPicker()
    {
        ColorPickerPlaceholder = "Choose a color";
        ColorPickerSwatches = "Swatches";
        ColorPickerCustom = "Custom colors";
        ColorPickerRecent = "Recent";
        ColorPickerEyedropper = "Pick a color from the screen";
        ColorPickerEyedropperHint = "Click to pick a color · Esc to cancel";
        ColorPickerOpacity = "Opacity";
        ColorPickerName = "Color picker";
        ColorPickerInvalid = "Enter a valid color (e.g. #2563EB)";
    }
}
