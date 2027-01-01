using System;
using System.Globalization;

namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>
    /// Takvim, pano, Gantt ve pivot gibi bileşenlerin ay ve gün adlarını, sayılarını yazdığı kültür.
    /// Metinleri başka bir dile çeviriyorsanız bunu da o dile alın (ör. "de-DE").
    /// </summary>
    public string CultureName { get; set; } = "tr-TR";

    /// <summary>Yüzde yazımı: Türkçede %25, İngilizcede 25%.</summary>
    public string PercentFormat { get; set; } = "%{0}";

    /// <summary>Gösterge kartı: değişim yüzdesinin yanındaki açıklama.</summary>
    public string StatCardDeltaText { get; set; } = "geçen aya göre";

    /// <summary>Grafik ekseni: milyon kısaltması.</summary>
    public string ChartMillionSuffix { get; set; } = " Mn";

    /// <summary>Grafik ekseni: bin kısaltması.</summary>
    public string ChartThousandSuffix { get; set; } = " B";

    /// <summary>
    /// <see cref="CultureName"/> karşılığı. Programın kültürü aynı dildeyse o kullanılır (ör. en-GB); böylece
    /// kullanıcının bölge ayarı korunur ama metinle tarih ayrı dillerde çıkmaz.
    /// </summary>
    public CultureInfo GetCulture()
    {
        if (CultureName.StartsWith("tr", StringComparison.OrdinalIgnoreCase)) return OndaFormat.Tr;
        try
        {
            var c = CultureInfo.GetCultureInfo(CultureName);
            return CultureInfo.CurrentCulture.TwoLetterISOLanguageName == c.TwoLetterISOLanguageName ? CultureInfo.CurrentCulture : c;
        }
        catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
    }

    partial void EnglishFormat()
    {
        CultureName = "en-US";
        PercentFormat = "{0}%";
        StatCardDeltaText = "vs last month";
        ChartMillionSuffix = "M";
        ChartThousandSuffix = "K";
    }
}
