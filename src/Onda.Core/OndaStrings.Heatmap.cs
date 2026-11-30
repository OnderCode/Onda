namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Takvim ısı haritasının erişilebilirlik adı.</summary>
    public string HeatmapName { get; set; } = "Takvim ısı haritası";

    /// <summary>Lejanttaki "az" ucu.</summary>
    public string HeatmapLess { get; set; } = "Az";

    /// <summary>Lejanttaki "çok" ucu.</summary>
    public string HeatmapMore { get; set; } = "Çok";

    /// <summary>Değerlerin varsayılan birimi ("12 kayıt"); <c>OndaCalendarHeatmap.ValueUnit</c> verilmezse kullanılır.</summary>
    public string HeatmapUnit { get; set; } = "kayıt";

    /// <summary>Özet (yıl görünümü). {0} = toplam, {1} = birim.</summary>
    public string HeatmapSummaryFormat { get; set; } = "Son bir yılda {0} {1}";

    /// <summary>Özet (belirli tarih aralığı). {0} = toplam, {1} = birim, {2} = aralık.</summary>
    public string HeatmapSummaryRangeFormat { get; set; } = "{2} arasında {0} {1}";

    /// <summary>Özet (ay görünümü). {0} = toplam, {1} = birim, {2} = ay ve yıl.</summary>
    public string HeatmapSummaryMonthFormat { get; set; } = "{2} ayında {0} {1}";

    /// <summary>Gün ipucu. {0} = değer, {1} = birim, {2} = tarih.</summary>
    public string HeatmapTooltipFormat { get; set; } = "{0} {1} · {2}";

    /// <summary>Değeri olmayan gün için ipucu. {0} = tarih.</summary>
    public string HeatmapNoValueFormat { get; set; } = "Kayıt yok · {0}";

    /// <summary>Tarih metni. {0} = gün, {1} = ay adı, {2} = yıl, {3} = haftanın günü.</summary>
    public string HeatmapDateFormat { get; set; } = "{0} {1} {2} {3}";

    /// <summary>Aralık metni. {0} = başlangıç, {1} = bitiş (kısa tarihler).</summary>
    public string HeatmapRangeFormat { get; set; } = "{0} – {1}";

    /// <summary>Ay görünümünde önceki ay düğmesinin adı.</summary>
    public string HeatmapPreviousMonth { get; set; } = "Önceki ay";

    /// <summary>Ay görünümünde sonraki ay düğmesinin adı.</summary>
    public string HeatmapNextMonth { get; set; } = "Sonraki ay";

    partial void EnglishHeatmap()
    {
        HeatmapName = "Calendar heatmap";
        HeatmapLess = "Less";
        HeatmapMore = "More";
        HeatmapUnit = "records";
        HeatmapSummaryFormat = "{0} {1} in the last year";
        HeatmapSummaryRangeFormat = "{0} {1} between {2}";
        HeatmapSummaryMonthFormat = "{0} {1} in {2}";
        HeatmapTooltipFormat = "{0} {1} on {2}";
        HeatmapNoValueFormat = "No records on {0}";
        HeatmapDateFormat = "{3}, {1} {0}, {2}";
        HeatmapRangeFormat = "{0} to {1}";
        HeatmapPreviousMonth = "Previous month";
        HeatmapNextMonth = "Next month";
    }
}
