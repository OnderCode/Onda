using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Onda;

/// <summary>
/// RFC 4180 uyumlu CSV okuyucu ve yazıcı: tırnaklı alanlar, "" ile kaçış, satır içi yeni satır,
/// ayraç (; , sekme |) ve kodlama (UTF-8, BOM'lu UTF-8/UTF-16, Windows-1254) otomatik algılama.
/// </summary>
public static class OndaCsv
{
    static readonly char[] Candidates = { ';', ',', '\t', '|' };

    static OndaCsv()
    {
#if NET8_0_OR_GREATER
        // Windows-1254 gibi kod sayfaları .NET Core'da kayıt gerektirir
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif
    }

    /// <summary>Windows-1254 (Türkçe). Kullanılamıyorsa UTF-8 döner.</summary>
    public static Encoding Turkish1254
    {
        get
        {
            try { return Encoding.GetEncoding(1254); }
            catch (ArgumentException) { return new UTF8Encoding(false); }
            catch (NotSupportedException) { return new UTF8Encoding(false); }
        }
    }

    // ---------------- Okuma ----------------

    /// <summary>
    /// Baytları çözer: BOM varsa ona göre, yoksa geçerli UTF-8 ise UTF-8, değilse Windows-1254.
    /// Baştaki BOM metne dahil edilmez.
    /// </summary>
    public static string Decode(byte[] bytes, out Encoding encoding)
    {
        if (bytes == null) throw new ArgumentNullException(nameof(bytes));
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            encoding = new UTF8Encoding(true);
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            encoding = new UnicodeEncoding(false, true);
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            encoding = new UnicodeEncoding(true, true);
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }
        try
        {
            var strict = new UTF8Encoding(false, true);
            var s = strict.GetString(bytes);
            encoding = new UTF8Encoding(false);
            return s;
        }
        catch (ArgumentException)
        {
            encoding = Turkish1254;
            return encoding.GetString(bytes);
        }
    }

    /// <summary>Metindeki en olası ayracı bulur (; , sekme |). Alan sayısı satırlar arasında tutarlı olan seçilir; bulunamazsa ','.</summary>
    public static char DetectDelimiter(string text)
    {
        if (string.IsNullOrEmpty(text)) return ',';
        char best = ',';
        long bestScore = 0;
        foreach (var d in Candidates)
        {
            var rows = ParseRows(text, d, 20);
            if (rows.Count == 0) continue;
            int first = rows[0].Length;
            if (first < 2 && rows.Count == 1) continue;
            bool consistent = true;
            long total = 0;
            foreach (var r in rows) { if (r.Length != first) consistent = false; total += r.Length - 1; }
            if (total == 0) continue;
            long score = (consistent ? 1_000_000L : 0) + (consistent ? first : total);
            if (score > bestScore) { bestScore = score; best = d; }
        }
        return best;
    }

    /// <summary>Metni alan dizilerine böler (başlık ayrımı yapmaz). <paramref name="maxRows"/>: en çok kaç kayıt (0 = hepsi).</summary>
    public static List<string[]> ParseRows(string text, char delimiter, int maxRows = 0)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));
        var rows = new List<string[]>();
        var fields = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false, wasQuoted = false, any = false;
        int i = 0;
        if (text.Length > 0 && text[0] == '﻿') i = 1;

        void EndField() { fields.Add(sb.ToString()); sb.Length = 0; wasQuoted = false; }
        void EndRow()
        {
            EndField();
            // tamamen boş satır (tek boş alan) atlanır
            if (!(fields.Count == 1 && fields[0].Length == 0 && !any)) rows.Add(fields.ToArray());
            fields.Clear();
            any = false;
        }

        for (; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
                continue;
            }
            if (c == '"' && sb.Length == 0 && !wasQuoted) { inQuotes = true; wasQuoted = true; any = true; continue; }
            if (c == delimiter) { EndField(); any = true; continue; }
            if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                EndRow();
                if (maxRows > 0 && rows.Count >= maxRows) return rows;
                continue;
            }
            sb.Append(c);
            any = true;
        }
        if (sb.Length > 0 || fields.Count > 0 || wasQuoted) EndRow();
        // Excel'in "sep=;" ipucu satırı veri değildir
        if (rows.Count > 0 && rows[0].Length <= 2 && rows[0][0].StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && (rows[0].Length == 1 || rows[0][1].Length == 0)) rows.RemoveAt(0);
        return rows;
    }

    /// <summary>Metni tabloya çevirir. <paramref name="delimiter"/> null ise algılanır; <paramref name="hasHeader"/> false ise başlıklar "Sütun N" olur.</summary>
    public static OndaTable Parse(string text, char? delimiter = null, bool hasHeader = true)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));
        char d = delimiter ?? DetectDelimiter(text);
        var raw = ParseRows(text, d);
        return ToTable(raw, hasHeader);
    }

    /// <summary>Baytları (kodlamayı algılayarak) tabloya çevirir.</summary>
    public static OndaTable ParseBytes(byte[] bytes, char? delimiter = null, bool hasHeader = true, Encoding? encoding = null)
    {
        if (bytes == null) throw new ArgumentNullException(nameof(bytes));
        string text = encoding != null ? StripBom(encoding.GetString(bytes)) : Decode(bytes, out _);
        return Parse(text, delimiter, hasHeader);
    }

    /// <summary>Dosyayı (Excel açıkken de) okuyup tabloya çevirir.</summary>
    public static OndaTable ReadFile(string path, char? delimiter = null, bool hasHeader = true, Encoding? encoding = null)
    {
        if (path == null) throw new ArgumentNullException(nameof(path));
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var ms = new MemoryStream();
        fs.CopyTo(ms);
        return ParseBytes(ms.ToArray(), delimiter, hasHeader, encoding);
    }

    static string StripBom(string s) => s.Length > 0 && s[0] == '﻿' ? s.Substring(1) : s;

    static OndaTable ToTable(List<string[]> raw, bool hasHeader)
    {
        if (raw.Count == 0) return new OndaTable(new string[0], new List<object?[]>());
        int width = 0;
        foreach (var r in raw) if (r.Length > width) width = r.Length;
        var headers = new string[width];
        int start = 0;
        if (hasHeader)
        {
            for (int i = 0; i < width; i++) headers[i] = i < raw[0].Length ? raw[0][i] : "";
            start = 1;
        }
        var rows = new List<object?[]>(raw.Count - start);
        for (int r = start; r < raw.Count; r++)
        {
            var src = raw[r];
            var row = new object?[width];
            for (int c = 0; c < src.Length; c++) row[c] = src[c].Length == 0 ? null : src[c];
            rows.Add(row);
        }
        return new OndaTable(headers, rows);
    }

    // ---------------- Yazma ----------------

    /// <summary>Tabloyu CSV metnine yazar (başlık satırı + satırlar, CRLF). Alan ayraç, tırnak ya da satır sonu içeriyorsa tırnaklanır.</summary>
    public static string Write(OndaTable table, char delimiter = ';')
    {
        if (table == null) throw new ArgumentNullException(nameof(table));
        var sb = new StringBuilder();
        WriteRow(sb, table.Headers, delimiter);
        foreach (var r in table.Rows)
        {
            var cells = new string[r.Length];
            for (int i = 0; i < r.Length; i++) cells[i] = OndaTable.CellText(r[i]);
            WriteRow(sb, cells, delimiter);
        }
        return sb.ToString();
    }

    /// <summary>Tabloyu dosyaya yazar. <paramref name="bom"/>: Excel'in Türkçe karakterleri doğru açması için UTF-8 BOM (varsayılan açık).</summary>
    public static void WriteFile(string path, OndaTable table, char delimiter = ';', bool bom = true)
        => File.WriteAllText(path, Write(table, delimiter), new UTF8Encoding(bom));

    static void WriteRow(StringBuilder sb, IReadOnlyList<string> cells, char delimiter)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            if (i > 0) sb.Append(delimiter);
            sb.Append(Quote(cells[i], delimiter));
        }
        sb.Append("\r\n");
    }

    static string Quote(string s, char delimiter)
    {
        if (s.Length == 0) return s;
        bool need = s.IndexOf(delimiter) >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\r') >= 0 || s.IndexOf('\n') >= 0 || s[0] == ' ' || s[s.Length - 1] == ' ';
        return need ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }
}
