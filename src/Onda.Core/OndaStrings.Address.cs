namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Adres kutusu: il alanının başlığı.</summary>
    public string AddressProvince { get; set; } = "İl";
    /// <summary>Adres kutusu: ilçe alanının başlığı.</summary>
    public string AddressDistrict { get; set; } = "İlçe";
    /// <summary>Adres kutusu: mahalle/semt alanının başlığı.</summary>
    public string AddressNeighborhood { get; set; } = "Mahalle / Semt";
    /// <summary>Adres kutusu: cadde, sokak, numara alanının başlığı.</summary>
    public string AddressLine { get; set; } = "Adres";
    /// <summary>Adres kutusu: posta kodu alanının başlığı.</summary>
    public string AddressPostalCode { get; set; } = "Posta kodu";
    /// <summary>Adres kutusu: il alanı boşken görünen ipucu.</summary>
    public string AddressProvincePlaceholder { get; set; } = "İl seçin veya yazın";
    /// <summary>Adres kutusu: ilçe alanı boşken görünen ipucu.</summary>
    public string AddressDistrictPlaceholder { get; set; } = "İlçe seçin veya yazın";
    /// <summary>Adres kutusu: il seçilmeden ilçe alanında görünen ipucu.</summary>
    public string AddressDistrictFirst { get; set; } = "Önce il seçin";
    /// <summary>Adres kutusu: mahalle alanı boşken görünen ipucu.</summary>
    public string AddressNeighborhoodPlaceholder { get; set; } = "Mahalle adı";
    /// <summary>Adres kutusu: adres satırı boşken görünen ipucu.</summary>
    public string AddressLinePlaceholder { get; set; } = "Cadde, sokak, bina ve daire no";
    /// <summary>Adres kutusu: posta kodu boşken görünen ipucu.</summary>
    public string AddressPostalPlaceholder { get; set; } = "5 haneli";
    /// <summary>Posta kodu 5 haneli ve geçerli bir il koduyla başlamıyorsa hata metni.</summary>
    public string AddressPostalInvalid { get; set; } = "Geçerli bir posta kodu girin (5 hane).";
    /// <summary>Posta kodu seçili ille uyuşmuyorsa hata metni; {0} = il adı.</summary>
    public string AddressPostalMismatchFormat { get; set; } = "Bu posta kodu {0} iline ait değil.";
    /// <summary>Biçimlenmiş adres metninde mahalle adından sonra gelen ek.</summary>
    public string AddressNeighborhoodSuffix { get; set; } = "Mah.";

    partial void EnglishAddress()
    {
        AddressProvince = "Province";
        AddressDistrict = "District";
        AddressNeighborhood = "Neighborhood";
        AddressLine = "Address";
        AddressPostalCode = "Postal code";
        AddressProvincePlaceholder = "Select or type a province";
        AddressDistrictPlaceholder = "Select or type a district";
        AddressDistrictFirst = "Select a province first";
        AddressNeighborhoodPlaceholder = "Neighborhood name";
        AddressLinePlaceholder = "Street, building and flat no.";
        AddressPostalPlaceholder = "5 digits";
        AddressPostalInvalid = "Enter a valid postal code (5 digits).";
        AddressPostalMismatchFormat = "This postal code does not belong to {0} province.";
        AddressNeighborhoodSuffix = "Nbhd.";
    }
}
