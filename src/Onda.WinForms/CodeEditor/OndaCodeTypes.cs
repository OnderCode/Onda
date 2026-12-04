namespace Onda;

/// <summary>Kod düzenleyicinin sözdizimi renklendirme dili.</summary>
public enum OndaCodeLanguage
{
    /// <summary>Renklendirme yok.</summary>
    PlainText,
    /// <summary>SQL (anahtar sözcükler büyük/küçük harf duyarsız).</summary>
    Sql,
    /// <summary>JSON (açıklama satırlarına da izin verir).</summary>
    Json,
    /// <summary>C#.</summary>
    CSharp,
    /// <summary>XML / HTML.</summary>
    Xml,
}

/// <summary>Tanı (hata, uyarı, bilgi) önem derecesi.</summary>
public enum OndaMarkerSeverity
{
    /// <summary>Hata (kırmızı).</summary>
    Error,
    /// <summary>Uyarı (turuncu).</summary>
    Warning,
    /// <summary>Bilgi (mavi).</summary>
    Info,
}

/// <summary>
/// Kod düzenleyicide altı dalgalı çizilen tanı. Satır ve sütunlar 1 tabanlıdır; bitiş sütunu dâhil değildir.
/// </summary>
public sealed class OndaCodeMarker
{
    /// <summary>Tek satırlık tanı: <paramref name="column"/>'dan başlayıp <paramref name="length"/> karakter.</summary>
    public OndaCodeMarker(int line, int column, int length, string message)
        : this(line, column, line, column + Math.Max(0, length), message, OndaMarkerSeverity.Error) { }

    /// <summary>Tek satırlık tanı, önem derecesiyle.</summary>
    public OndaCodeMarker(int line, int column, int length, string message, OndaMarkerSeverity severity)
        : this(line, column, line, column + Math.Max(0, length), message, severity) { }

    /// <summary>Çok satırlı olabilen tanı.</summary>
    public OndaCodeMarker(int line, int column, int endLine, int endColumn, string message)
        : this(line, column, endLine, endColumn, message, OndaMarkerSeverity.Error) { }

    /// <summary>Çok satırlı olabilen tanı, önem derecesiyle.</summary>
    public OndaCodeMarker(int line, int column, int endLine, int endColumn, string message, OndaMarkerSeverity severity)
    {
        Line = line; Column = column; EndLine = endLine; EndColumn = endColumn;
        Message = message ?? ""; Severity = severity;
    }

    /// <summary>Başlangıç satırı (1 tabanlı).</summary>
    public int Line { get; }
    /// <summary>Başlangıç sütunu (1 tabanlı).</summary>
    public int Column { get; }
    /// <summary>Bitiş satırı (1 tabanlı).</summary>
    public int EndLine { get; }
    /// <summary>Bitiş sütunu (1 tabanlı, dâhil değil).</summary>
    public int EndColumn { get; }
    /// <summary>Üzerine gelince gösterilen mesaj.</summary>
    public string Message { get; }
    /// <summary>Önem derecesi.</summary>
    public OndaMarkerSeverity Severity { get; }
}

/// <summary>Otomatik tamamlama önerisinin türü (rozet harfi ve rengi buna göre).</summary>
public enum OndaCompletionKind
{
    /// <summary>Düz metin.</summary>
    Text,
    /// <summary>Anahtar sözcük.</summary>
    Keyword,
    /// <summary>Tablo.</summary>
    Table,
    /// <summary>Kolon.</summary>
    Column,
    /// <summary>İşlev.</summary>
    Function,
    /// <summary>Değişken ya da parametre.</summary>
    Variable,
    /// <summary>Kod parçası.</summary>
    Snippet,
    /// <summary>Özellik.</summary>
    Property,
}

/// <summary>Otomatik tamamlama listesindeki bir öneri.</summary>
public sealed class OndaCompletionItem
{
    /// <summary>Öneri oluşturur.</summary>
    public OndaCompletionItem(string label, OndaCompletionKind kind = OndaCompletionKind.Text, string detail = "")
    {
        Label = label ?? "";
        Kind = kind;
        Detail = detail ?? "";
    }

    /// <summary>Listede görünen ve süzmede kullanılan metin.</summary>
    public string Label { get; set; }
    /// <summary>Kabul edilince eklenen metin; null ise <see cref="Label"/>.</summary>
    public string? InsertText { get; set; }
    /// <summary>Sağda soluk yazılan ek bilgi (ör. "tablo · 12 kolon", "varchar(50)").</summary>
    public string Detail { get; set; }
    /// <summary>Önerinin türü.</summary>
    public OndaCompletionKind Kind { get; set; }
}

/// <summary>Otomatik tamamlama sağlayıcısına verilen durum.</summary>
public sealed class OndaCompletionContext
{
    internal OndaCompletionContext(OndaCodeEditor editor, int line, int column, string lineText, string word, bool isExplicit)
    {
        Editor = editor; Line = line; Column = column; LineText = lineText; Word = word; Explicit = isExplicit;
    }

    /// <summary>Düzenleyici (tüm metne <see cref="OndaCodeEditor.Lines"/> ile ulaşılır).</summary>
    public OndaCodeEditor Editor { get; }
    /// <summary>İmlecin satırı (1 tabanlı).</summary>
    public int Line { get; }
    /// <summary>İmlecin sütunu (1 tabanlı).</summary>
    public int Column { get; }
    /// <summary>İmlecin bulunduğu satırın tamamı.</summary>
    public string LineText { get; }
    /// <summary>İmlecin hemen solundaki yazılmakta olan sözcük (harf, rakam, alt çizgi); boş olabilir.</summary>
    public string Word { get; }
    /// <summary>true: kullanıcı Ctrl+Space ile istedi; false: yazarken kendiliğinden açılıyor.</summary>
    public bool Explicit { get; }
    /// <summary>Satırın imlece kadar olan kısmı (ör. "SELECT * FROM mus" ya da "m.").</summary>
    public string TextBeforeCaret => LineText.Substring(0, Math.Min(LineText.Length, Column - 1));
    /// <summary>Düzenleyicinin dili.</summary>
    public OndaCodeLanguage Language => Editor.Language;
}
