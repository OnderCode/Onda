using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Onda.Web.Core;

/// <summary>Excel'e aktarılacak bir kolon.</summary>
public sealed record XlsxColumn(string Caption, double WidthPx, bool IsMoney, bool ShowTotal);

/// <summary>
/// Bağımlılıksız, minimal xlsx yazıcı (Onda.WinForms ile aynı): dondurulmuş başlık, otomatik filtre,
/// sayı/tarih biçimleri ve filtreye duyarlı ALTTOPLAM satırı. Hücre değerleri sayı, tarih ya da metin olabilir.
/// </summary>
public static class Xlsx
{
    const string Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    const string PkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static byte[] Build(string sheetName, IReadOnlyList<XlsxColumn> cols, IReadOnlyList<object?[]> rows, string accentHex = "2563EB")
    {
        sheetName = new string(sheetName.Where(ch => !"[]:*?/\\'".Contains(ch)).ToArray());
        if (sheetName.Length == 0) sheetName = "Sayfa1";
        if (sheetName.Length > 31) sheetName = sheetName[..31];

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            Add(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "</Types>");
            Add(zip, "_rels/.rels",
                $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{PkgRel}\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");

            int lastRow = rows.Count + 1;
            string lastCol = ColName(Math.Max(1, cols.Count));
            Add(zip, "xl/workbook.xml",
                $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"{Ns}\" xmlns:r=\"{RelNs}\">" +
                $"<sheets><sheet name=\"{Esc(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                $"<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">'{Esc(sheetName)}'!$A$1:${lastCol}${lastRow}</definedName></definedNames>" +
                "<calcPr fullCalcOnLoad=\"1\"/></workbook>");
            Add(zip, "xl/_rels/workbook.xml.rels",
                $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{PkgRel}\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");

            string accent = "FF" + accentHex.TrimStart('#').ToUpperInvariant();
            Add(zip, "xl/styles.xml",
                $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"{Ns}\">" +
                "<numFmts count=\"2\"><numFmt numFmtId=\"164\" formatCode=\"#,##0.00\"/><numFmt numFmtId=\"165\" formatCode=\"dd.mm.yyyy\"/></numFmts>" +
                "<fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
                "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
                "<fills count=\"4\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
                $"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"{accent}\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFF1F3F7\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
                "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                "<cellXfs count=\"8\">" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +                                        // 0 normal
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +       // 1 başlık
                "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +             // 2 tutar
                "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +             // 3 tarih
                "<xf numFmtId=\"3\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +               // 4 tam sayı
                "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +       // 5 toplam metin
                "<xf numFmtId=\"164\" fontId=\"2\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyNumberFormat=\"1\"/>" + // 6 toplam sayı
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyFill=\"1\"/>" +                       // 7 toplam boş
                "</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");

            var sb = new StringBuilder(rows.Count * cols.Count * 40 + 1024);
            sb.Append($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"{Ns}\">");
            sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
            sb.Append("<sheetFormatPr defaultRowHeight=\"15\"/><cols>");
            for (int i = 0; i < cols.Count; i++)
                sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{Math.Clamp(cols[i].WidthPx / 7.0, 8, 80).ToString("0.0", CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
            sb.Append("</cols><sheetData>");

            sb.Append("<row r=\"1\">");
            for (int i = 0; i < cols.Count; i++) Str(sb, $"{ColName(i + 1)}1", cols[i].Caption, 1);
            sb.Append("</row>");

            for (int r = 0; r < rows.Count; r++)
            {
                int rn = r + 2;
                sb.Append($"<row r=\"{rn}\">");
                for (int i = 0; i < cols.Count; i++)
                {
                    var col = cols[i];
                    string cell = $"{ColName(i + 1)}{rn}";
                    var v = i < rows[r].Length ? rows[r][i] : null;
                    if (v is null) continue;
                    if (v is DateTime d) Num(sb, cell, d.ToOADate(), 3);
                    else if (v is DateOnly dd) Num(sb, cell, dd.ToDateTime(TimeOnly.MinValue).ToOADate(), 3);
                    else if (IsNumber(v))
                    {
                        double n = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                        bool integral = v is int or long or short or byte;
                        Num(sb, cell, n, col.IsMoney || !integral ? 2 : 4);
                    }
                    else Str(sb, cell, Convert.ToString(v, OndaFormat.Tr) ?? "", 0);
                }
                sb.Append("</row>");
            }

            // toplam satırı (ALTTOPLAM: Excel'de filtre uygulayınca da doğru)
            if (cols.Any(c => c.ShowTotal) && rows.Count > 0)
            {
                int tr = rows.Count + 2;
                sb.Append($"<row r=\"{tr}\">");
                for (int i = 0; i < cols.Count; i++)
                {
                    string cn = ColName(i + 1);
                    if (cols[i].ShowTotal) sb.Append($"<c r=\"{cn}{tr}\" s=\"6\"><f>SUBTOTAL(9,{cn}2:{cn}{tr - 1})</f></c>");
                    else if (i == 0) Str(sb, $"{cn}{tr}", OndaStrings.Current.Total, 5);
                    else sb.Append($"<c r=\"{cn}{tr}\" s=\"7\"/>");
                }
                sb.Append("</row>");
            }

            sb.Append($"</sheetData><autoFilter ref=\"A1:{lastCol}{lastRow}\"/></worksheet>");
            Add(zip, "xl/worksheets/sheet1.xml", sb.ToString());
        }
        return ms.ToArray();
    }

    static bool IsNumber(object v) => v is int or long or short or byte or decimal or double or float;

    static void Num(StringBuilder sb, string cell, double v, int style)
        => sb.Append($"<c r=\"{cell}\" s=\"{style}\"><v>{v.ToString("R", CultureInfo.InvariantCulture)}</v></c>");

    static void Str(StringBuilder sb, string cell, string text, int style)
        => sb.Append($"<c r=\"{cell}\" s=\"{style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Esc(text)}</t></is></c>");

    static string ColName(int n)
    {
        string s = "";
        while (n > 0) { int m = (n - 1) % 26; s = (char)('A' + m) + s; n = (n - 1) / 26; }
        return s;
    }

    static string Esc(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            switch (ch)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default: if (ch >= 0x20 || ch is '\t' or '\n' or '\r') sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    static void Add(ZipArchive zip, string name, string content)
    {
        var e = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var w = new StreamWriter(e.Open(), new UTF8Encoding(false));
        w.Write(content);
    }
}
