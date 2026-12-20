using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Onda;

/// <summary>
/// .xlsx okuyucu (harici paket yok: yalnız System.IO.Compression ve System.Xml).
/// Sayfa listesi, paylaşılan metinler, sayı/metin/mantıksal/tarih hücreleri (stil biçiminden tarih algılanır; 1900 ve 1904 tarih sistemi) ve boş hücreler desteklenir.
/// Birleşik hücreler açılmaz (değer yalnız sol üst hücrede kalır); formüllerin son hesaplanan değeri okunur.
/// </summary>
public sealed class OndaXlsxReader : IDisposable
{
    readonly ZipArchive _zip;
    readonly List<(string Name, string Path)> _sheets = new();
    List<string>? _shared;
    HashSet<int>? _dateStyles;
    bool _date1904;

    OndaXlsxReader(ZipArchive zip)
    {
        _zip = zip;
        LoadWorkbook();
    }

    /// <summary>Dosyayı açar (Excel açıkken de okunabilir). Kullanım bitince <see cref="Dispose"/> çağırın.</summary>
    public static OndaXlsxReader Open(string path)
    {
        if (path == null) throw new ArgumentNullException(nameof(path));
        var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        try { return new OndaXlsxReader(new ZipArchive(fs, ZipArchiveMode.Read, false)); }
        catch { fs.Dispose(); throw; }
    }

    /// <summary>Akıştan açar; akış okuyucu ile birlikte kapatılır.</summary>
    public static OndaXlsxReader Open(Stream stream)
    {
        if (stream == null) throw new ArgumentNullException(nameof(stream));
        return new OndaXlsxReader(new ZipArchive(stream, ZipArchiveMode.Read, false));
    }

    /// <summary>Tek çağrıyla ilk sayfayı okur.</summary>
    public static OndaTable Read(string path) => Read(path, 0);

    /// <summary>Tek çağrıyla bir sayfayı okur.</summary>
    public static OndaTable Read(string path, int sheetIndex)
    {
        using var r = Open(path);
        return r.ReadSheet(sheetIndex);
    }

    /// <summary>Çalışma kitabındaki sayfa adları (sıralı).</summary>
    public IReadOnlyList<string> SheetNames
    {
        get
        {
            var l = new List<string>(_sheets.Count);
            foreach (var s in _sheets) l.Add(s.Name);
            return l;
        }
    }

    /// <summary>İlk sayfayı okur.</summary>
    public OndaTable ReadSheet() => ReadSheet(0, 0);

    /// <summary>Sayfayı sıra numarasıyla okur (hepsi).</summary>
    public OndaTable ReadSheet(int index) => ReadSheet(index, 0);

    /// <summary>Sayfayı sıra numarasıyla okur. İlk satır başlık sayılır. <paramref name="maxRows"/>: en çok kaç veri satırı (0 = hepsi).</summary>
    public OndaTable ReadSheet(int index, int maxRows)
    {
        if (index < 0 || index >= _sheets.Count) throw new ArgumentOutOfRangeException(nameof(index));
        return ReadSheetCore(_sheets[index].Path, maxRows);
    }

    /// <summary>Sayfayı adıyla okur (büyük/küçük harf duyarsız).</summary>
    public OndaTable ReadSheet(string name) => ReadSheet(name, 0);

    /// <summary>Sayfayı adıyla okur; en çok <paramref name="maxRows"/> veri satırı (0 = hepsi).</summary>
    public OndaTable ReadSheet(string name, int maxRows)
    {
        if (name == null) throw new ArgumentNullException(nameof(name));
        for (int i = 0; i < _sheets.Count; i++)
            if (string.Equals(_sheets[i].Name, name, StringComparison.OrdinalIgnoreCase)) return ReadSheet(i, maxRows);
        throw new ArgumentException("Sayfa bulunamadı: " + name, nameof(name));
    }

    /// <inheritdoc />
    public void Dispose() => _zip.Dispose();

    // ---------------- Paket ----------------

    ZipArchiveEntry? Entry(string path)
    {
        path = path.TrimStart('/');
        foreach (var e in _zip.Entries)
            if (string.Equals(e.FullName, path, StringComparison.OrdinalIgnoreCase)) return e;
        return null;
    }

    static XmlReaderSettings Settings => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreWhitespace = false,
    };

    XmlReader? OpenXml(string path)
    {
        var e = Entry(path);
        return e == null ? null : XmlReader.Create(e.Open(), Settings);
    }

    void LoadWorkbook()
    {
        var rels = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var rr = OpenXml("xl/_rels/workbook.xml.rels"))
        {
            if (rr != null)
                while (rr.Read())
                    if (rr.NodeType == XmlNodeType.Element && rr.LocalName == "Relationship")
                    {
                        var id = rr.GetAttribute("Id"); var target = rr.GetAttribute("Target");
                        if (id != null && target != null) rels[id] = target;
                    }
        }

        using (var wr = OpenXml("xl/workbook.xml") ?? throw new InvalidDataException("Geçerli bir .xlsx dosyası değil (workbook.xml yok)."))
        {
            while (wr.Read())
            {
                if (wr.NodeType != XmlNodeType.Element) continue;
                if (wr.LocalName == "workbookPr")
                {
                    var d = wr.GetAttribute("date1904");
                    _date1904 = d == "1" || string.Equals(d, "true", StringComparison.OrdinalIgnoreCase);
                }
                else if (wr.LocalName == "sheet")
                {
                    var name = wr.GetAttribute("name") ?? "";
                    var rid = wr.GetAttribute("id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                    if (rid == null || !rels.TryGetValue(rid, out var target)) continue;
                    string full = target.StartsWith("/", StringComparison.Ordinal) ? target.TrimStart('/') : "xl/" + target;
                    _sheets.Add((name, full));
                }
            }
        }
    }

    void LoadShared()
    {
        _shared = new List<string>();
        using var r = OpenXml("xl/sharedStrings.xml");
        if (r == null) return;
        while (r.Read())
            if (r.NodeType == XmlNodeType.Element && r.LocalName == "si")
                _shared.Add(ReadRichText(r));
    }

    /// <summary>&lt;si&gt; / &lt;is&gt; altındaki bütün &lt;t&gt; metinlerini birleştirir (ruby okunuşu &lt;rPh&gt; hariç).</summary>
    static string ReadRichText(XmlReader r)
    {
        var sb = new StringBuilder();
        if (r.IsEmptyElement) return "";
        int depth = r.Depth;
        int skipDepth = -1;
        bool inT = false;
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.EndElement && r.Depth == depth) break;
            if (r.NodeType == XmlNodeType.Element)
            {
                if (r.LocalName == "rPh" && !r.IsEmptyElement) skipDepth = r.Depth;
                else if (skipDepth < 0 && r.LocalName == "t" && !r.IsEmptyElement) inT = true;
            }
            else if (r.NodeType == XmlNodeType.EndElement)
            {
                if (r.Depth == skipDepth) skipDepth = -1;
                else if (r.LocalName == "t") inT = false;
            }
            else if (inT && skipDepth < 0 && (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.Whitespace || r.NodeType == XmlNodeType.SignificantWhitespace || r.NodeType == XmlNodeType.CDATA))
                sb.Append(r.Value);
        }
        return sb.ToString();
    }

    void LoadStyles()
    {
        _dateStyles = new HashSet<int>();
        using var r = OpenXml("xl/styles.xml");
        if (r == null) return;
        var customDate = new HashSet<int>();
        var xfs = new List<int>();
        bool inCellXfs = false;
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element)
            {
                if (r.LocalName == "numFmt")
                {
                    if (int.TryParse(r.GetAttribute("numFmtId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && IsDateFormat(r.GetAttribute("formatCode") ?? ""))
                        customDate.Add(id);
                }
                else if (r.LocalName == "cellXfs") inCellXfs = true;
                else if (r.LocalName == "xf" && inCellXfs)
                {
                    int.TryParse(r.GetAttribute("numFmtId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int fid);
                    xfs.Add(fid);
                }
            }
            else if (r.NodeType == XmlNodeType.EndElement && r.LocalName == "cellXfs") inCellXfs = false;
        }
        for (int i = 0; i < xfs.Count; i++)
            if (IsBuiltInDate(xfs[i]) || customDate.Contains(xfs[i])) _dateStyles.Add(i);
    }

    static bool IsBuiltInDate(int id) => (id >= 14 && id <= 22) || (id >= 27 && id <= 36) || (id >= 45 && id <= 47) || (id >= 50 && id <= 58);

    /// <summary>Biçim kodunda (tırnak, köşeli parantez ve kaçışlar dışında) d/m/y/h/s harfi var mı?</summary>
    internal static bool IsDateFormat(string code)
    {
        bool inQuote = false, inBracket = false;
        for (int i = 0; i < code.Length; i++)
        {
            char c = code[i];
            if (inQuote) { if (c == '"') inQuote = false; continue; }
            if (inBracket) { if (c == ']') inBracket = false; continue; }
            if (c == '"') { inQuote = true; continue; }
            if (c == '[') { inBracket = true; continue; }
            if (c == '\\' || c == '_' || c == '*') { i++; continue; }
            switch (char.ToLowerInvariant(c))
            {
                case 'd': case 'm': case 'y': case 'h': case 's': return true;
                case ';': return false; // yalnız ilk bölüm (pozitif sayı) belirler
            }
        }
        return false;
    }

    // ---------------- Sayfa ----------------

    OndaTable ReadSheetCore(string path, int maxRows)
    {
        if (_shared == null) LoadShared();
        if (_dateStyles == null) LoadStyles();

        var rows = new List<object?[]>();
        using var r = OpenXml(path) ?? throw new InvalidDataException("Sayfa bulunamadı: " + path);
        int nextRow = 1; // 1 tabanlı bir sonraki satır numarası
        int limit = maxRows > 0 ? maxRows + 1 : int.MaxValue; // başlık dahil
        while (r.Read())
        {
            if (r.NodeType != XmlNodeType.Element || r.LocalName != "row") continue;
            int rowNo = nextRow;
            var rattr = r.GetAttribute("r");
            if (rattr != null && int.TryParse(rattr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rn) && rn >= nextRow) rowNo = rn;
            while (nextRow < rowNo && rows.Count < limit) { rows.Add(new object?[0]); nextRow++; }
            if (rows.Count >= limit) break;
            rows.Add(ReadRow(r));
            nextRow = rowNo + 1;
            if (rows.Count >= limit) break;
        }

        if (rows.Count == 0) return new OndaTable(new string[0], new List<object?[]>());
        var head = rows[0];
        var headers = new string[head.Length];
        for (int i = 0; i < head.Length; i++) headers[i] = OndaTable.CellText(head[i]);
        rows.RemoveAt(0);
        return new OndaTable(headers, rows);
    }

    object?[] ReadRow(XmlReader r)
    {
        var cells = new List<object?>();
        if (r.IsEmptyElement) return cells.ToArray();
        int depth = r.Depth;
        int col = 0;
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.EndElement && r.Depth == depth) break;
            if (r.NodeType != XmlNodeType.Element || r.LocalName != "c") continue;

            var refAttr = r.GetAttribute("r");
            int idx = refAttr != null ? ColumnIndex(refAttr) : col;
            if (idx < col) idx = col;
            string type = r.GetAttribute("t") ?? "n";
            int style = 0;
            int.TryParse(r.GetAttribute("s"), NumberStyles.Integer, CultureInfo.InvariantCulture, out style);

            string? v = null, inline = null;
            if (!r.IsEmptyElement)
            {
                int cd = r.Depth;
                bool inV = false;
                while (r.Read())
                {
                    if (r.NodeType == XmlNodeType.EndElement && r.Depth == cd) break;
                    if (r.NodeType == XmlNodeType.Element)
                    {
                        if (r.LocalName == "is") inline = ReadRichText(r);
                        else if (r.LocalName == "v" && !r.IsEmptyElement) { inV = true; v = ""; }
                    }
                    else if (r.NodeType == XmlNodeType.EndElement && r.LocalName == "v") inV = false;
                    else if (inV && (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.Whitespace || r.NodeType == XmlNodeType.SignificantWhitespace))
                        v += r.Value;
                }
            }

            while (cells.Count < idx) cells.Add(null);
            cells.Add(Convert(type, v, inline, style));
            col = idx + 1;
        }
        return cells.ToArray();
    }

    object? Convert(string type, string? v, string? inline, int style)
    {
        switch (type)
        {
            case "s":
                if (v != null && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int si) && si >= 0 && si < _shared!.Count)
                    return NullIfEmpty(_shared[si]);
                return null;
            case "inlineStr": return NullIfEmpty(inline ?? v);
            case "str": return NullIfEmpty(v);
            case "b": return v == "1" || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
            case "e": return v; // #DEĞER! gibi hata metni
            case "d":
                return v != null && DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : NullIfEmpty(v);
        }
        if (string.IsNullOrEmpty(v)) return null;
        if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return v;
        if (_dateStyles!.Contains(style)) return FromSerial(d);
        return d;
    }

    static string? NullIfEmpty(string? s) => string.IsNullOrEmpty(s) ? null : s;

    DateTime FromSerial(double serial)
    {
        if (_date1904) serial += 1462;
        try { return DateTime.FromOADate(serial); }
        catch (ArgumentException) { return DateTime.MinValue; }
    }

    /// <summary>"AB12" → 27 (sıfır tabanlı sütun).</summary>
    static int ColumnIndex(string cellRef)
    {
        int n = 0, i = 0;
        for (; i < cellRef.Length; i++)
        {
            char c = char.ToUpperInvariant(cellRef[i]);
            if (c < 'A' || c > 'Z') break;
            n = n * 26 + (c - 'A' + 1);
        }
        return Math.Max(0, n - 1);
    }
}
