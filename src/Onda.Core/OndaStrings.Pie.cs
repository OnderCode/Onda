namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Pasta/halka grafik: sığmayan küçük dilimlerin toplandığı dilimin adı.</summary>
    public string PieOther { get; set; } = "Diğer";

    /// <summary>Pasta/halka grafik: ortadaki toplam yazısının altındaki açıklama.</summary>
    public string PieTotal { get; set; } = "Toplam";

    partial void EnglishPie()
    {
        PieOther = "Other";
        PieTotal = "Total";
    }
}
