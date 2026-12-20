namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Tasarımcı: simge listesinde "simge yok" seçeneği.</summary>
    public string DesignNoIcon { get; set; } = "(yok)";
    /// <summary>Tasarımcı akıllı etiketi: görünüm başlığı.</summary>
    public string DesignAppearance { get; set; } = "Görünüm";
    /// <summary>Tasarımcı akıllı etiketi: davranış başlığı.</summary>
    public string DesignBehavior { get; set; } = "Davranış";
    /// <summary>Tasarımcı akıllı etiketi: veri başlığı.</summary>
    public string DesignData { get; set; } = "Veri";
    /// <summary>Tasarımcı akıllı etiketi: yerleşim başlığı.</summary>
    public string DesignLayout { get; set; } = "Yerleşim";
    /// <summary>Tasarımcı akıllı etiketi: tasarım önizlemesi başlığı.</summary>
    public string DesignPreview { get; set; } = "Tasarım önizlemesi (yalnız tasarımcıda)";
    /// <summary>Tasarımcı: koyu temada göster.</summary>
    public string DesignDarkTheme { get; set; } = "Koyu temada göster";
    /// <summary>Tasarımcı: açık temada göster.</summary>
    public string DesignLightTheme { get; set; } = "Açık temada göster";
    /// <summary>Tasarımcı: üst kapsayıcıyı doldur.</summary>
    public string DesignDockFill { get; set; } = "Üst kapsayıcıyı doldur";
    /// <summary>Tasarımcı: yerleştirmeyi kaldır.</summary>
    public string DesignUndock { get; set; } = "Yerleştirmeyi kaldır";
    /// <summary>Tasarımcı: form yerleşiminde yukarı taşı.</summary>
    public string DesignMoveUp { get; set; } = "Formda yukarı taşı";
    /// <summary>Tasarımcı: form yerleşiminde aşağı taşı.</summary>
    public string DesignMoveDown { get; set; } = "Formda aşağı taşı";
    /// <summary>Tasarımcı: veri sınıfı seçimi.</summary>
    public string DesignDataClass { get; set; } = "Veri sınıfı";
    /// <summary>Tasarımcı: sınıftan kolon üret.</summary>
    public string DesignGenerateColumns { get; set; } = "Sınıftan kolonları üret";
    /// <summary>Tasarımcı: kolon düzenleyicisini aç.</summary>
    public string DesignEditColumns { get; set; } = "Kolonları düzenle…";
    /// <summary>Tasarımcı: bütün kolonları kaldır.</summary>
    public string DesignClearColumns { get; set; } = "Kolonları temizle";
    /// <summary>Tasarımcı: grid'i örnek satırlarla göster.</summary>
    public string DesignSampleData { get; set; } = "Örnek satırlarla göster";
    /// <summary>Tasarımcı: sınıftan form alanları üret.</summary>
    public string DesignGenerateFields { get; set; } = "Sınıftan form alanlarını üret";
    /// <summary>Tasarımcı: alan üretirken BindingSource oluşturup bağla.</summary>
    public string DesignBindFields { get; set; } = "Alanları BindingSource ile bağla";
    /// <summary>Tasarımcı: sınıf seçilmeden üretim istendiğinde.</summary>
    public string DesignPickClassFirst { get; set; } = "Önce \"Veri sınıfı\" listesinden bir sınıf seçin. Liste, projede derlenmiş public sınıfları gösterir (projeyi bir kez derleyin).";
    /// <summary>Tasarımcı: örnek veri metni.</summary>
    public string DesignSampleText { get; set; } = "Örnek";
    /// <summary>Tasarımcı: akıllı etiket işlemi geri alma adı (kolon üretimi).</summary>
    public string DesignUndoColumns { get; set; } = "Onda kolonları";
    /// <summary>Tasarımcı: akıllı etiket işlemi geri alma adı (form alanları).</summary>
    public string DesignUndoFields { get; set; } = "Onda form alanları";

    partial void EnglishDesign()
    {
        DesignNoIcon = "(none)";
        DesignAppearance = "Appearance";
        DesignBehavior = "Behavior";
        DesignData = "Data";
        DesignLayout = "Layout";
        DesignPreview = "Design preview (designer only)";
        DesignDarkTheme = "Preview in dark theme";
        DesignLightTheme = "Preview in light theme";
        DesignDockFill = "Dock in parent container";
        DesignUndock = "Undock in parent container";
        DesignMoveUp = "Move up in form";
        DesignMoveDown = "Move down in form";
        DesignDataClass = "Data class";
        DesignGenerateColumns = "Generate columns from class";
        DesignEditColumns = "Edit columns…";
        DesignClearColumns = "Clear columns";
        DesignSampleData = "Preview with sample rows";
        DesignGenerateFields = "Generate form fields from class";
        DesignBindFields = "Bind fields with a BindingSource";
        DesignPickClassFirst = "Pick a class from the \"Data class\" list first. The list shows public classes compiled in the project (build the project once).";
        DesignSampleText = "Sample";
        DesignUndoColumns = "Onda columns";
        DesignUndoFields = "Onda form fields";
    }
}
