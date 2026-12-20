using System.Globalization;

namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>İçe aktarma penceresinin başlığı.</summary>
    public string ImportTitle { get; set; } = "İçe aktar";

    /// <summary>Dosya seçme alanının yönergesi.</summary>
    public string ImportDropHint { get; set; } = "CSV ya da Excel (.xlsx) dosyasını bırakın veya seçin";

    /// <summary>Dosya seçme penceresinin süzgeci.</summary>
    public string ImportFileFilter { get; set; } = "Tablo dosyaları (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx|Tüm dosyalar (*.*)|*.*";

    /// <summary>Excel sayfası seçicisinin etiketi.</summary>
    public string ImportSheet { get; set; } = "Sayfa";

    /// <summary>Önizleme bölümünün başlığı. {0}: gösterilen satır, {1}: toplam satır.</summary>
    public string ImportPreviewFormat { get; set; } = "Önizleme (ilk {0} / {1} satır)";

    /// <summary>Eşleştirme bölümünün başlığı.</summary>
    public string ImportMappingTitle { get; set; } = "Sütun eşleştirme";

    /// <summary>Eşleştirme listesinde "bu sütunu alma" seçeneği.</summary>
    public string ImportSkipColumn { get; set; } = "(atla)";

    /// <summary>İçe aktar düğmesi. {0}: aktarılacak satır sayısı.</summary>
    public string ImportButtonFormat { get; set; } = "İçe aktar ({0} satır)";

    /// <summary>Hatalı satır özeti. {0}: hatalı satır sayısı.</summary>
    public string ImportErrorSummaryFormat { get; set; } = "{0} satırda hata var; bu satırlar aktarılmaz.";

    /// <summary>Tek hata satırı. {0}: satır no, {1}: sütun, {2}: ileti.</summary>
    public string ImportErrorLineFormat { get; set; } = "Satır {0}, {1}: {2}";

    /// <summary>Çevrilemeyen değer iletisi. {0}: değer, {1}: hedef tür adı.</summary>
    public string ImportBadValueFormat { get; set; } = "'{0}' değeri {1} olarak okunamadı.";

    /// <summary>Zorunlu alan boş iletisi.</summary>
    public string ImportRequired { get; set; } = "Bu alan boş bırakılamaz.";

    /// <summary>Doğrulama kuralı iletisi (özel ileti verilmediyse).</summary>
    public string ImportInvalid { get; set; } = "Geçersiz değer.";

    /// <summary>Dosya okunamadı iletisi. {0}: ayrıntı.</summary>
    public string ImportReadFailedFormat { get; set; } = "Dosya okunamadı: {0}";

    /// <summary>Desteklenmeyen dosya türü iletisi.</summary>
    public string ImportUnsupported { get; set; } = "Bu dosya türü desteklenmiyor. CSV, TXT ya da XLSX seçin.";

    /// <summary>Dosyada veri yok iletisi.</summary>
    public string ImportNoRows { get; set; } = "Dosyada aktarılacak satır yok.";

    /// <summary>Dosya özeti. {0}: satır, {1}: sütun.</summary>
    public string ImportFileInfoFormat { get; set; } = "{0} satır, {1} sütun";

    /// <summary>Başlığı olmayan sütunun adı. {0}: sıra numarası.</summary>
    public string ImportColumnFormat { get; set; } = "Sütun {0}";

    /// <summary>Metin türünün adı.</summary>
    public string ImportTypeText { get; set; } = "metin";

    /// <summary>Tam sayı türünün adı.</summary>
    public string ImportTypeInteger { get; set; } = "tam sayı";

    /// <summary>Ondalıklı sayı türünün adı.</summary>
    public string ImportTypeNumber { get; set; } = "sayı";

    /// <summary>Tarih türünün adı.</summary>
    public string ImportTypeDate { get; set; } = "tarih";

    /// <summary>Evet/Hayır türünün adı.</summary>
    public string ImportTypeBool { get; set; } = "evet/hayır";

    /// <summary>Diğer türlerin adı.</summary>
    public string ImportTypeOther { get; set; } = "değer";

    /// <summary>Hedef alan seçicisinin ipucu.</summary>
    public string ImportTargetHint { get; set; } = "Alan seç";

    /// <summary>"Sütun N" adını üretir.</summary>
    public string ImportColumnName(int number) => string.Format(CultureInfo.CurrentCulture, ImportColumnFormat, number);

    partial void EnglishImport()
    {
        ImportTitle = "Import";
        ImportDropHint = "Drop a CSV or Excel (.xlsx) file here, or pick one";
        ImportFileFilter = "Table files (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx|All files (*.*)|*.*";
        ImportSheet = "Sheet";
        ImportPreviewFormat = "Preview (first {0} of {1} rows)";
        ImportMappingTitle = "Column mapping";
        ImportSkipColumn = "(skip)";
        ImportButtonFormat = "Import ({0} rows)";
        ImportErrorSummaryFormat = "{0} rows have errors and will not be imported.";
        ImportErrorLineFormat = "Row {0}, {1}: {2}";
        ImportBadValueFormat = "'{0}' could not be read as {1}.";
        ImportRequired = "This field is required.";
        ImportInvalid = "Invalid value.";
        ImportReadFailedFormat = "The file could not be read: {0}";
        ImportUnsupported = "This file type is not supported. Pick a CSV, TXT or XLSX file.";
        ImportNoRows = "The file has no rows to import.";
        ImportFileInfoFormat = "{0} rows, {1} columns";
        ImportColumnFormat = "Column {0}";
        ImportTypeText = "text";
        ImportTypeInteger = "integer";
        ImportTypeNumber = "number";
        ImportTypeDate = "date";
        ImportTypeBool = "yes/no";
        ImportTypeOther = "value";
        ImportTargetHint = "Pick a field";
    }
}
