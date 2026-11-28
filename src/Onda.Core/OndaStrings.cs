using System;

namespace Onda;

/// <summary>
/// Onda bileşenlerinin ekranda gösterdiği bütün metinler. Varsayılan Türkçedir; uygulama başında tek satırla değiştirilir:
/// <code>
/// OndaStrings.Current = OndaStrings.English();                       // hazır İngilizce
/// OndaStrings.Current = OndaStrings.Turkish().With(s => s.Save = "Kaydet ve kapat");   // tek metni değiştir
/// </code>
/// WinForms ve Blazor bileşenleri aynı metinleri kullanır.
/// </summary>
public sealed class OndaStrings
{
    static OndaStrings _current = new OndaStrings();

    /// <summary>Bileşenlerin kullandığı metinler. null verilirse Türkçeye döner.</summary>
    public static OndaStrings Current
    {
        get => _current;
        set => _current = value ?? new OndaStrings();
    }

    /// <summary>Türkçe metinlerin yeni bir kopyası (varsayılan).</summary>
    public static OndaStrings Turkish() => new OndaStrings();

    /// <summary>İngilizce metinlerin yeni bir kopyası.</summary>
    public static OndaStrings English() => new OndaStrings
    {
        Save = "Save", New = "New", Edit = "Edit", Delete = "Delete", Cancel = "Cancel", Close = "Close", Ok = "OK",
        Search = "Search", Refresh = "Refresh", Print = "Print", Export = "Export", Excel = "Excel", Filter = "Filter",
        Back = "Back", Next = "Next", Send = "Send", Upload = "Upload", Download = "Download", Settings = "Settings", Copy = "Copy",
        Yes = "Yes", No = "No", Retry = "Retry", Clear = "Clear", CloseWithEsc = "Close (Esc)",

        Info = "Information", Confirm = "Confirm", Success = "Success", Warning = "Warning", Error = "Error", Question = "Question",
        OperationFailed = "Something went wrong",

        Required = "This field is required.",
        InvalidTckn = "Enter a valid Turkish ID number.",
        InvalidVkn = "Enter a valid tax number.",
        InvalidIban = "Enter a valid IBAN.",
        InvalidPhone = "Enter a valid phone number.",
        InvalidEmail = "Enter a valid e-mail address.",
        InvalidInteger = "Enter a whole number.",
        InvalidNumber = "Enter a valid number.",
        InvalidDate = "Enter a valid date (dd.mm.yyyy).",
        DateMinFormat = "Date must be {0:dd.MM.yyyy} or later.",
        DateMaxFormat = "Date must be {0:dd.MM.yyyy} or earlier.",

        Today = "Today",
        DayNamesShort = new[] { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" },
        LookupPlaceholder = "Select or type to search…",
        SelectPlaceholder = "Select",

        Total = "Total",
        NoRecords = "No records",
        NoMatches = "No records match your search",
        NoMatchesForFormat = "No results for “{0}”.",
        RecordsFormat = "{0:N0} records",
        FilteredRecordsFormat = "{0:N0} / {1:N0} records",
        RecordsSuffix = "records",
        ChangesFormat = "{0:N0} changes",
        FilterHint = "Filter",
        NumericFilterHint = "e.g. >1000",
        Value = "Value",
        EmptyGroup = "(Empty)",
        WriteFailed = "Could not write the value",
        SearchPlaceholder = "Search…",
        ExportVisibleRows = "Export visible rows to Excel",
        SheetName = "Sheet1",

        Finish = "Finish",
        UnsavedChanges = "You have unsaved changes. Close anyway?",
        FixInvalidFields = "Fix the fields marked in red.",
        SaveFailed = "Could not save",
        DeleteConfirm = "Delete the selected record?\nThis cannot be undone.",
        DeleteConfirmTitle = "Confirm delete",
        ListFileName = "List",
        ExcelExportedFormat = "{0:N0} records exported to Excel.",
        ExcelReady = "Excel ready",

        PalettePlaceholder = "Search commands, pages or records…",
        NoResults = "No results",
        RecentGroup = "Recent",
        PaletteFooter = "↑↓ navigate    Enter select    Esc close",

        Undo = "Undo",
        ToastOverflowFormat = "+{0} notifications",
        ToastOverflowHint = "Click to dismiss",
        Loading = "Loading",
        RowReorderBlocked = "Rows can't be reordered while sorting, filtering or searching.",

        CollapseMenu = "Collapse menu",
        ExpandMenu = "Expand menu",
        ToggleTheme = "Light / dark theme",

        StepAnnouncementFormat = "Step {0} of {1}: {2}",
        ActionClick = "Click", ActionSelect = "Select", ActionOpen = "Open", ActionExpand = "Expand",
        ActionCollapse = "Collapse", ActionRun = "Run", ActionToggle = "Expand/collapse",
        A11yMenu = "Menu", A11yTabs = "Tabs", A11yToolbar = "Toolbar", A11yTree = "Tree", A11yTable = "Table",

        InvalidTime = "Enter a valid time (e.g. 09:30)",
        TimeRangeFormat = "Time must be between {0} and {1}",
        NoMatchingTime = "No matching time",
        TimePlaceholder = "hh:mm",

        Apply = "Apply",
        RangePresets = "Presets",
        RangeCalendar = "Date range calendar",
        RangeStart = "start",
        RangeEnd = "end",
        InvalidRange = "Enter a valid date range (dd.mm.yyyy – dd.mm.yyyy).",
        RangePlaceholder = "dd.mm.yyyy – dd.mm.yyyy",
        RangeYesterday = "Yesterday", RangeThisWeek = "This week", RangeLastWeek = "Last week",
        RangeThisMonth = "This month", RangeLastMonth = "Last month", RangeLast7Days = "Last 7 days",
        RangeLast30Days = "Last 30 days", RangeThisQuarter = "This quarter", RangeThisYear = "This year",
        RangeLastYear = "Last year", RangeCustom = "Custom",

        FileDropText = "Drag files here or ",
        FileDropPick = "browse",
        FileDropMaxSize = "up to {0}",
        SelectFiles = "Select files",
        SupportedFiles = "Supported files",
        AllFiles = "All files",
        Remove = "Remove",
        FileTypeRejected = "This file type is not supported",
        FileTooLarge = "File is too large (max {0})",
        FileTooMany = "At most {0} files can be added",
        FolderRejected = "Folders cannot be added",
        FileNotFound = "File not found",

        Splitter = "Splitter",
        CollapsePanel = "Collapse panel",
        ExpandPanel = "Expand panel",

        KanbanEmptyTitle = "No cards",
        KanbanEmptyHint = "Drag cards here",
        KanbanNoMatch = "No matching cards",
        KanbanEmptyBoard = "No columns yet",
        KanbanWipFull = "Limit reached",
        KanbanBlocked = "Can't drop here",
        KanbanPriorityLow = "Low priority",
        KanbanPriorityHigh = "High priority",
        KanbanPriorityUrgent = "Urgent priority",
        KanbanDueFormat = "due {0}",
        KanbanPositionFormat = "in {0}, {1} of {2}",
        KanbanColumnA11yFormat = "{0}, {1} cards",
        KanbanBoardA11yName = "Task board",
        SchedulerDayView = "Day",
        SchedulerWeekView = "Week",
        SchedulerMonthView = "Month",
        SchedulerTimelineView = "Resources",
        SchedulerAllDay = "All day",
        SchedulerMoreFormat = "+{0} more",
        SchedulerPrevious = "Previous",
        SchedulerNext = "Next",
        SchedulerCalendar = "Calendar",
        SchedulerEmptyTitle = "No appointments in this period",
        SchedulerEmptyHint = "Drag across an empty time range to add one.",
        SchedulerUnassigned = "Unassigned",
        SchedulerResourceHeader = "Resources",
        PivotGrandTotal = "Grand total",
        PivotSum = "Sum",
        PivotCount = "Count",
        PivotAverage = "Average",
        PivotMin = "Min",
        PivotMax = "Max",
        PivotDistinctCount = "Distinct count",
        PivotPercentOfRow = "% of row",
        PivotPercentOfColumn = "% of column",
        PivotPercentOfGrand = "% of total",
        PivotQuarterFormat = "Q{0} {1}",
        PivotEmptyTitle = "Pivot table is empty",
        PivotEmptyText = "Drag fields into the Rows and Values zones to build the summary table.",
        PivotEmptyHint = "Press Ctrl+Space to open the field panel.",
        PivotNoData = "No data to display",
        PivotNoDataText = "The filters excluded every record or the source is empty.",
        PivotFieldsTitle = "Fields",
        PivotFiltersTitle = "Filters",
        PivotColumnsTitle = "Columns",
        PivotRowsTitle = "Rows",
        PivotValuesTitle = "Values",
        PivotDropHere = "Drop a field here",
        PivotDropToRemove = "Drop here to remove",
        PivotSelectAll = "Select all",
        PivotClearSelection = "Clear",
        PivotSelectedCountFormat = "{0:N0} / {1:N0} selected",
        PivotShowAsHeader = "Show as",
        PivotShowAsValue = "Value",
        PivotShowAsPercentOfRow = "% of row total",
        PivotShowAsPercentOfColumn = "% of column total",
        PivotShowAsPercentOfGrand = "% of grand total",
        PivotSummarizeHeader = "Summarize by",
        PivotClosePanel = "Close field panel",
        PivotA11yName = "Pivot",
        PivotFieldPanelA11yName = "Field panel",
    };

    /// <summary>Kopyayı değiştirip döner: <c>OndaStrings.Turkish().With(s => s.Save = "Kaydet ve kapat")</c>.</summary>
    public OndaStrings With(Action<OndaStrings> change)
    {
        var copy = (OndaStrings)MemberwiseClone();
        copy.DayNamesShort = (string[])DayNamesShort.Clone();
        change?.Invoke(copy);
        return copy;
    }

    // ---------------- Düğmeler (OndaAction) ----------------
    public string Save { get; set; } = "Kaydet";
    public string New { get; set; } = "Yeni";
    public string Edit { get; set; } = "Düzenle";
    public string Delete { get; set; } = "Sil";
    public string Cancel { get; set; } = "Vazgeç";
    public string Close { get; set; } = "Kapat";
    public string Ok { get; set; } = "Tamam";
    public string Search { get; set; } = "Ara";
    public string Refresh { get; set; } = "Yenile";
    public string Print { get; set; } = "Yazdır";
    public string Export { get; set; } = "Dışa aktar";
    public string Excel { get; set; } = "Excel";
    public string Filter { get; set; } = "Filtrele";
    public string Back { get; set; } = "Geri";
    public string Next { get; set; } = "İleri";
    public string Send { get; set; } = "Gönder";
    public string Upload { get; set; } = "Yükle";
    public string Download { get; set; } = "İndir";
    public string Settings { get; set; } = "Ayarlar";
    public string Copy { get; set; } = "Kopyala";
    public string Yes { get; set; } = "Evet";
    public string No { get; set; } = "Hayır";
    public string Retry { get; set; } = "Tekrar dene";
    public string Clear { get; set; } = "Temizle";
    public string CloseWithEsc { get; set; } = "Kapat (Esc)";

    // ---------------- Mesaj başlıkları ----------------
    public string Info { get; set; } = "Bilgi";
    public string Confirm { get; set; } = "Onay";
    public string Success { get; set; } = "Başarılı";
    public string Warning { get; set; } = "Uyarı";
    public string Error { get; set; } = "Hata";
    public string Question { get; set; } = "Soru";
    public string OperationFailed { get; set; } = "İşlem yapılamadı";

    // ---------------- Doğrulama ----------------
    public string Required { get; set; } = "Bu alan zorunludur.";
    public string InvalidTckn { get; set; } = "Geçerli bir T.C. kimlik numarası girin.";
    public string InvalidVkn { get; set; } = "Geçerli bir vergi numarası girin.";
    public string InvalidIban { get; set; } = "Geçerli bir IBAN girin.";
    public string InvalidPhone { get; set; } = "Geçerli bir telefon numarası girin.";
    public string InvalidEmail { get; set; } = "Geçerli bir e-posta adresi girin.";
    public string InvalidInteger { get; set; } = "Tam sayı girin.";
    public string InvalidNumber { get; set; } = "Geçerli bir sayı girin.";
    public string InvalidDate { get; set; } = "Geçerli bir tarih girin (gg.aa.yyyy).";
    /// <summary>{0}: en erken tarih.</summary>
    public string DateMinFormat { get; set; } = "Tarih {0:dd.MM.yyyy} veya sonrası olmalı.";
    /// <summary>{0}: en geç tarih.</summary>
    public string DateMaxFormat { get; set; } = "Tarih {0:dd.MM.yyyy} veya öncesi olmalı.";

    // ---------------- Tarih ve seçim ----------------
    public string Today { get; set; } = "Bugün";
    /// <summary>Pazartesiden başlayarak 7 kısa gün adı.</summary>
    public string[] DayNamesShort { get; set; } = { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" };
    public string LookupPlaceholder { get; set; } = "Seçin veya yazıp arayın…";
    public string SelectPlaceholder { get; set; } = "Seçin";

    // ---------------- Grid ----------------
    public string Total { get; set; } = "Toplam";
    public string NoRecords { get; set; } = "Kayıt bulunamadı";
    public string NoMatches { get; set; } = "Aramaya uyan kayıt yok";
    /// <summary>{0}: arama metni.</summary>
    public string NoMatchesForFormat { get; set; } = "“{0}” için sonuç bulunamadı.";
    /// <summary>{0}: kayıt sayısı.</summary>
    public string RecordsFormat { get; set; } = "{0:N0} kayıt";
    /// <summary>{0}: görünen, {1}: toplam kayıt.</summary>
    public string FilteredRecordsFormat { get; set; } = "{0:N0} / {1:N0} kayıt";
    public string RecordsSuffix { get; set; } = "kayıt";
    /// <summary>{0}: kaydedilmemiş değişiklik sayısı.</summary>
    public string ChangesFormat { get; set; } = "{0:N0} değişiklik";
    public string FilterHint { get; set; } = "Filtre";
    public string NumericFilterHint { get; set; } = "örn. >1000";
    public string Value { get; set; } = "Değer";
    public string EmptyGroup { get; set; } = "(Boş)";
    public string WriteFailed { get; set; } = "Değer yazılamadı";
    public string SearchPlaceholder { get; set; } = "Ara…";
    public string ExportVisibleRows { get; set; } = "Görünen satırları Excel'e aktar";
    public string SheetName { get; set; } = "Sayfa1";

    // ---------------- Liste, form, sihirbaz ----------------
    public string Finish { get; set; } = "Bitir";
    public string UnsavedChanges { get; set; } = "Kaydedilmemiş değişiklikler var. Çıkılsın mı?";
    public string FixInvalidFields { get; set; } = "Kırmızı işaretli alanları düzeltin.";
    public string SaveFailed { get; set; } = "Kaydedilemedi";
    public string DeleteConfirm { get; set; } = "Seçili kayıt silinsin mi?\nBu işlem geri alınamaz.";
    public string DeleteConfirmTitle { get; set; } = "Silme onayı";
    public string ListFileName { get; set; } = "Liste";
    /// <summary>{0}: aktarılan kayıt sayısı.</summary>
    public string ExcelExportedFormat { get; set; } = "{0:N0} kayıt Excel'e aktarıldı.";
    public string ExcelReady { get; set; } = "Excel hazır";

    // ---------------- Komut paleti ----------------
    public string PalettePlaceholder { get; set; } = "Komut, sayfa ya da kayıt arayın…";
    public string NoResults { get; set; } = "Sonuç yok";
    public string RecentGroup { get; set; } = "Son kullanılanlar";
    public string PaletteFooter { get; set; } = "↑↓ gezin    Enter seç    Esc kapat";

    // ---------------- Bildirim, yükleme, satır sürükleme ----------------
    public string Undo { get; set; } = "Geri al";
    /// <summary>{0}: gizlenen bildirim sayısı.</summary>
    public string ToastOverflowFormat { get; set; } = "+{0} bildirim";
    public string ToastOverflowHint { get; set; } = "Kapatmak için tıklayın";
    public string Loading { get; set; } = "Yükleniyor";
    public string RowReorderBlocked { get; set; } = "Sıralama, filtre veya arama açıkken satırlar yeniden sıralanamaz.";

    // ---------------- Uygulama kabuğu ----------------
    public string CollapseMenu { get; set; } = "Menüyü daralt";
    public string ExpandMenu { get; set; } = "Menüyü genişlet";
    public string ToggleTheme { get; set; } = "Açık / koyu tema";

    // ---------------- Sihirbaz ve erişilebilirlik ----------------
    /// <summary>Ekran okuyucunun okuduğu adım metni: {0} sıra, {1} toplam, {2} adım adı.</summary>
    public string StepAnnouncementFormat { get; set; } = "Adım {0} / {1}: {2}";
    /// <summary>Erişilebilirlik varsayılan eylem adı: tıklama.</summary>
    public string ActionClick { get; set; } = "Tıkla";
    /// <summary>Erişilebilirlik varsayılan eylem adı: seçme.</summary>
    public string ActionSelect { get; set; } = "Seç";
    /// <summary>Erişilebilirlik varsayılan eylem adı: açma.</summary>
    public string ActionOpen { get; set; } = "Aç";
    /// <summary>Erişilebilirlik varsayılan eylem adı: genişletme.</summary>
    public string ActionExpand { get; set; } = "Genişlet";
    /// <summary>Erişilebilirlik varsayılan eylem adı: daraltma.</summary>
    public string ActionCollapse { get; set; } = "Daralt";
    /// <summary>Erişilebilirlik varsayılan eylem adı: çalıştırma.</summary>
    public string ActionRun { get; set; } = "Çalıştır";
    /// <summary>Erişilebilirlik varsayılan eylem adı: grubu aç/kapat.</summary>
    public string ActionToggle { get; set; } = "Aç/kapat";
    /// <summary>Başlığı olmayan menünün erişilebilirlik adı.</summary>
    public string A11yMenu { get; set; } = "Menü";
    /// <summary>Sekme kontrolünün erişilebilirlik adı.</summary>
    public string A11yTabs { get; set; } = "Sekmeler";
    /// <summary>Araç çubuğunun erişilebilirlik adı.</summary>
    public string A11yToolbar { get; set; } = "Araç çubuğu";
    /// <summary>Ağaç görünümünün erişilebilirlik adı.</summary>
    public string A11yTree { get; set; } = "Ağaç";
    /// <summary>Adı verilmemiş tablonun erişilebilirlik adı.</summary>
    public string A11yTable { get; set; } = "Tablo";

    // ---------------- Saat seçici ----------------
    public string InvalidTime { get; set; } = "Geçerli bir saat girin (örn. 09:30)";
    /// <summary>{0}: en erken, {1}: en geç saat.</summary>
    public string TimeRangeFormat { get; set; } = "Saat {0} ile {1} arasında olmalı";
    public string NoMatchingTime { get; set; } = "Eşleşen saat yok";
    public string TimePlaceholder { get; set; } = "ss:dd";

    // ---------------- Tarih aralığı seçici ----------------
    public string Apply { get; set; } = "Uygula";
    public string RangePresets { get; set; } = "Hazır aralıklar";
    public string RangeCalendar { get; set; } = "Tarih aralığı takvimi";
    public string RangeStart { get; set; } = "başlangıç";
    public string RangeEnd { get; set; } = "bitiş";
    public string InvalidRange { get; set; } = "Geçerli bir tarih aralığı girin (gg.aa.yyyy – gg.aa.yyyy).";
    public string RangePlaceholder { get; set; } = "gg.aa.yyyy – gg.aa.yyyy";
    public string RangeYesterday { get; set; } = "Dün";
    public string RangeThisWeek { get; set; } = "Bu hafta";
    public string RangeLastWeek { get; set; } = "Geçen hafta";
    public string RangeThisMonth { get; set; } = "Bu ay";
    public string RangeLastMonth { get; set; } = "Geçen ay";
    public string RangeLast7Days { get; set; } = "Son 7 gün";
    public string RangeLast30Days { get; set; } = "Son 30 gün";
    public string RangeThisQuarter { get; set; } = "Bu çeyrek";
    public string RangeThisYear { get; set; } = "Bu yıl";
    public string RangeLastYear { get; set; } = "Geçen yıl";
    public string RangeCustom { get; set; } = "Özel";

    // ---------------- Dosya bırakma alanı ----------------
    public string FileDropText { get; set; } = "Dosyaları buraya sürükleyin ya da ";
    public string FileDropPick { get; set; } = "seçin";
    /// <summary>{0}: en büyük dosya boyutu.</summary>
    public string FileDropMaxSize { get; set; } = "en fazla {0}";
    public string SelectFiles { get; set; } = "Dosya seç";
    public string SupportedFiles { get; set; } = "Desteklenen dosyalar";
    public string AllFiles { get; set; } = "Tüm dosyalar";
    public string Remove { get; set; } = "Kaldır";
    public string FileTypeRejected { get; set; } = "Bu dosya türü desteklenmiyor";
    /// <summary>{0}: en büyük dosya boyutu.</summary>
    public string FileTooLarge { get; set; } = "Dosya çok büyük (en fazla {0})";
    /// <summary>{0}: en fazla dosya sayısı.</summary>
    public string FileTooMany { get; set; } = "En fazla {0} dosya eklenebilir";
    public string FolderRejected { get; set; } = "Klasörler eklenemez";
    public string FileNotFound { get; set; } = "Dosya bulunamadı";

    // ---------------- Bölmeli kapsayıcı ----------------
    public string Splitter { get; set; } = "Ayraç";
    public string CollapsePanel { get; set; } = "Paneli daralt";
    public string ExpandPanel { get; set; } = "Paneli genişlet";

    // ---------------- Pro bileşenleri (kanban, takvim, pivot) ----------------
    public string KanbanEmptyTitle { get; set; } = "Kart yok";
    public string KanbanEmptyHint { get; set; } = "Buraya sürükleyin";
    public string KanbanNoMatch { get; set; } = "Eşleşen kart yok";
    public string KanbanEmptyBoard { get; set; } = "Henüz kolon eklenmedi";
    public string KanbanWipFull { get; set; } = "Limit dolu";
    public string KanbanBlocked { get; set; } = "Buraya bırakılamaz";
    public string KanbanPriorityLow { get; set; } = "Düşük öncelik";
    public string KanbanPriorityHigh { get; set; } = "Yüksek öncelik";
    public string KanbanPriorityUrgent { get; set; } = "Acil öncelik";
    public string KanbanDueFormat { get; set; } = "son tarih {0}";
    public string KanbanPositionFormat { get; set; } = "{0} kolonunda {1}/{2}";
    public string KanbanColumnA11yFormat { get; set; } = "{0}, {1} kart";
    public string KanbanBoardA11yName { get; set; } = "İş panosu";
    public string SchedulerDayView { get; set; } = "Gün";
    public string SchedulerWeekView { get; set; } = "Hafta";
    public string SchedulerMonthView { get; set; } = "Ay";
    public string SchedulerTimelineView { get; set; } = "Kaynak";
    public string SchedulerAllDay { get; set; } = "Tüm gün";
    public string SchedulerMoreFormat { get; set; } = "+{0} daha";
    public string SchedulerPrevious { get; set; } = "Önceki";
    public string SchedulerNext { get; set; } = "Sonraki";
    public string SchedulerCalendar { get; set; } = "Takvim";
    public string SchedulerEmptyTitle { get; set; } = "Bu dönemde randevu yok";
    public string SchedulerEmptyHint { get; set; } = "Eklemek için boş bir zaman aralığını sürükleyerek seçin.";
    public string SchedulerUnassigned { get; set; } = "Atanmamış";
    public string SchedulerResourceHeader { get; set; } = "Kaynaklar";
    public string PivotGrandTotal { get; set; } = "Genel toplam";
    public string PivotSum { get; set; } = "Toplam";
    public string PivotCount { get; set; } = "Adet";
    public string PivotAverage { get; set; } = "Ortalama";
    public string PivotMin { get; set; } = "En az";
    public string PivotMax { get; set; } = "En çok";
    public string PivotDistinctCount { get; set; } = "Benzersiz";
    public string PivotPercentOfRow { get; set; } = "satır %";
    public string PivotPercentOfColumn { get; set; } = "kolon %";
    public string PivotPercentOfGrand { get; set; } = "genel %";
    public string PivotQuarterFormat { get; set; } = "Ç{0} {1}";
    public string PivotEmptyTitle { get; set; } = "Pivot tablosu boş";
    public string PivotEmptyText { get; set; } = "Satırlar ve Değerler bölgelerine alan sürükleyerek özet tabloyu oluşturun.";
    public string PivotEmptyHint { get; set; } = "Alan panelini Ctrl+Boşluk ile açabilirsiniz.";
    public string PivotNoData { get; set; } = "Gösterilecek veri yok";
    public string PivotNoDataText { get; set; } = "Filtreler tüm kayıtları eledi ya da kaynak boş.";
    public string PivotFieldsTitle { get; set; } = "Alanlar";
    public string PivotFiltersTitle { get; set; } = "Filtreler";
    public string PivotColumnsTitle { get; set; } = "Kolonlar";
    public string PivotRowsTitle { get; set; } = "Satırlar";
    public string PivotValuesTitle { get; set; } = "Değerler";
    public string PivotDropHere { get; set; } = "Alanı buraya bırakın";
    public string PivotDropToRemove { get; set; } = "Kaldırmak için buraya bırakın";
    public string PivotSelectAll { get; set; } = "Tümünü seç";
    public string PivotClearSelection { get; set; } = "Temizle";
    public string PivotSelectedCountFormat { get; set; } = "{0:N0} / {1:N0} seçili";
    public string PivotShowAsHeader { get; set; } = "Göster";
    public string PivotShowAsValue { get; set; } = "Değer";
    public string PivotShowAsPercentOfRow { get; set; } = "Satır toplamının %'si";
    public string PivotShowAsPercentOfColumn { get; set; } = "Kolon toplamının %'si";
    public string PivotShowAsPercentOfGrand { get; set; } = "Genel toplamın %'si";
    public string PivotSummarizeHeader { get; set; } = "Özetle";
    public string PivotClosePanel { get; set; } = "Alan panelini kapat";
    public string PivotA11yName { get; set; } = "Pivot";
    public string PivotFieldPanelA11yName { get; set; } = "Alan paneli";

    /// <summary>Biçim metnini o anki kültürle doldurur.</summary>
    public static string Format(string format, params object?[] args) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);
}
