namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Grid başlık menüsü: artan sırala.</summary>
    public string GridSortAscending { get; set; } = "Artan sırala";
    /// <summary>Grid başlık menüsü: azalan sırala.</summary>
    public string GridSortDescending { get; set; } = "Azalan sırala";
    /// <summary>Grid başlık menüsü: sıralamayı kaldır.</summary>
    public string GridClearSort { get; set; } = "Sıralamayı kaldır";
    /// <summary>Grid başlık menüsü: bu kolonu gizle.</summary>
    public string GridHideColumn { get; set; } = "Bu kolonu gizle";
    /// <summary>Grid başlık menüsü: kolonu içeriğe göre genişlet.</summary>
    public string GridAutoFit { get; set; } = "Genişliği içeriğe sığdır";
    /// <summary>Grid başlık menüsü: kolonu sabitle / sabitlemeyi kaldır.</summary>
    public string GridFreezeColumn { get; set; } = "Buraya kadar sabitle";
    /// <summary>Grid başlık menüsü: sabitlemeyi kaldır.</summary>
    public string GridUnfreeze { get; set; } = "Sabitlemeyi kaldır";
    /// <summary>Grid başlık menüsü: kolon seçicinin başlığı ve alt menüsü.</summary>
    public string GridColumns { get; set; } = "Kolonlar";
    /// <summary>Grid başlık menüsü: varsayılan düzene dön.</summary>
    public string GridResetLayout { get; set; } = "Varsayılan düzene dön";
    /// <summary>Grid başlık menüsü: filtreleri temizle.</summary>
    public string GridClearFilters { get; set; } = "Filtreleri temizle";
    /// <summary>Grid alt çubuğu: çoklu seçimde seçili satır sayısı. {0}: sayı.</summary>
    public string GridSelectedFormat { get; set; } = "{0:N0} seçili";
    /// <summary>Grid kolon seçici: hepsini göster.</summary>
    public string GridShowAllColumns { get; set; } = "Hepsini göster";

    partial void EnglishGridColumns()
    {
        GridSortAscending = "Sort ascending";
        GridSortDescending = "Sort descending";
        GridClearSort = "Clear sorting";
        GridHideColumn = "Hide this column";
        GridAutoFit = "Best fit";
        GridFreezeColumn = "Freeze up to here";
        GridUnfreeze = "Unfreeze columns";
        GridColumns = "Columns";
        GridResetLayout = "Reset layout";
        GridClearFilters = "Clear filters";
        GridSelectedFormat = "{0:N0} selected";
        GridShowAllColumns = "Show all";
    }
}
