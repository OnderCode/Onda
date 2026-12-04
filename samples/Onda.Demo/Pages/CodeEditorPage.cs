using System.Text.Json;
using System.Text.RegularExpressions;

namespace Onda.Demo.Pages;

/// <summary>Kod düzenleyici: rapor sorgusu (SQL, tamamlama + tanı), ayar dosyası (JSON, doğrulama) ve C# örneği.</summary>
sealed class CodeEditorPage : PageBase
{
    sealed class ResultRow
    {
        public string Unvan { get; set; } = "";
        public string Sehir { get; set; } = "";
        public int SiparisSayisi { get; set; }
        public decimal Toplam { get; set; }
    }

    static readonly Dictionary<string, (string Name, string Type)[]> Schema = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Musteriler"] = new[] { ("Id", "int"), ("Unvan", "nvarchar(120)"), ("Sehir", "nvarchar(40)"), ("VergiNo", "varchar(11)"), ("Bakiye", "decimal(18,2)") },
        ["Siparisler"] = new[] { ("Id", "int"), ("MusteriId", "int"), ("Tarih", "date"), ("Tutar", "decimal(18,2)"), ("Durum", "nvarchar(20)") },
        ["Urunler"] = new[] { ("Id", "int"), ("Ad", "nvarchar(120)"), ("Fiyat", "decimal(18,2)"), ("Stok", "int") },
    };

    static readonly string[] Keywords =
    {
        "SELECT", "FROM", "WHERE", "GROUP BY", "ORDER BY", "HAVING", "JOIN", "LEFT JOIN", "INNER JOIN", "ON", "AS", "AND", "OR", "NOT", "IN",
        "LIKE", "BETWEEN", "IS NULL", "DISTINCT", "TOP", "UNION", "INSERT INTO", "UPDATE", "DELETE", "CASE", "WHEN", "THEN", "ELSE", "END", "DESC", "ASC",
    };

    static readonly string[] Functions = { "COUNT", "SUM", "AVG", "MIN", "MAX", "COALESCE", "ISNULL", "DATEADD", "DATEDIFF", "GETDATE", "UPPER", "LOWER", "ROUND" };

    const string SqlSample =
        "-- Aylık müşteri satış raporu\n" +
        "SELECT m.Unvan,\n" +
        "       m.Sehir,\n" +
        "       COUNT(s.Id)  AS SiparisSayisi,\n" +
        "       SUM(s.Tutar) AS Toplam\n" +
        "FROM Musteriler m\n" +
        "JOIN Siparisler s ON s.MusteriId = m.Id\n" +
        "WHERE s.Tarih >= '2026-11-01'\n" +
        "  AND s.Durum <> 'Iptal'\n" +
        "GROUP BY m.Unvan, m.Sehir\n" +
        "HAVING SUM(s.Tutar) > 10000\n" +
        "ORDER BY Toplam DESC;\n";

    const string JsonSample =
        "{\n" +
        "  // Onda tema ayarları\n" +
        "  \"mode\": \"dark\",\n" +
        "  \"accent\": \"#2563EB\",\n" +
        "  \"radius\": 8,\n" +
        "  \"animations\": true,\n" +
        "  \"font\": { \"family\": \"Segoe UI\", \"size\": 9.75 },\n" +
        "  \"palette\": {\n" +
        "    \"success\": \"#16A34A\",\n" +
        "    \"warning\": \"#D97706\",\n" +
        "    \"danger\": \"#DC2626\"\n" +
        "  },\n" +
        "  \"recentFiles\": [\"musteriler.xlsx\", \"rapor-q4.pdf\"],\n" +
        "  \"language\": null\n" +
        "}\n";

    const string CsSample =
        "using System;\n" +
        "using System.Collections.Generic;\n" +
        "using System.Linq;\n\n" +
        "namespace Raporlar;\n\n" +
        "/// <summary>Vadesi geçen faturaları müşteri bazında toplar.</summary>\n" +
        "public static class VadeRaporu\n" +
        "{\n" +
        "    public static IReadOnlyList<(string Musteri, decimal Tutar)> Ozet(IEnumerable<Fatura> faturalar, DateTime bugun)\n" +
        "    {\n" +
        "        var gecen = faturalar\n" +
        "            .Where(f => f.Vade < bugun && !f.Odendi)\n" +
        "            .GroupBy(f => f.Musteri)\n" +
        "            .Select(g => (g.Key, g.Sum(f => f.Tutar)))\n" +
        "            .OrderByDescending(x => x.Item2)\n" +
        "            .ToList();\n\n" +
        "        if (gecen.Count == 0) Console.WriteLine(\"Vadesi geçen fatura yok.\");\n" +
        "        return gecen;\n" +
        "    }\n" +
        "}\n\n" +
        "public record Fatura(string Musteri, decimal Tutar, DateTime Vade, bool Odendi);\n";

    readonly OndaTabs _tabs = new();
    readonly OndaCodeEditor _sql = new() { Language = OndaCodeLanguage.Sql };
    readonly OndaCodeEditor _json = new() { Language = OndaCodeLanguage.Json };
    readonly OndaCodeEditor _cs = new() { Language = OndaCodeLanguage.CSharp };
    readonly OndaButton _run = new() { Text = "Çalıştır", Icon = "", Kind = OndaButtonKind.Primary, Width = 120 };
    readonly OndaLabel _runInfo = new() { Style = OndaLabelStyle.Muted };
    readonly OndaGrid _result = new();
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Muted };
    readonly OndaTabPage _sqlPage = new("SQL") { Icon = "" };
    readonly OndaTabPage _jsonPage = new("JSON") { Icon = "" };
    readonly OndaTabPage _csPage = new("C#") { Icon = "" };

    public CodeEditorPage() : base("Kod düzenleyici",
        "Satır numaraları, renklendirme, bul/değiştir (Ctrl+F / Ctrl+H), satıra git (Ctrl+G), tamamlama (Ctrl+Space), yorum (Ctrl+/), satır taşı (Alt+↑/↓).")
    {
        _sql.Text = SqlSample;
        _json.Text = JsonSample;
        _cs.Text = CsSample;
        foreach (var e in new[] { _sql, _json, _cs }) { e.ClearUndo(); e.CaretMoved += (_, _) => UpdateStatus(); }

        _sql.CompletionProvider = SqlComplete;
        _sql.TextChanged += (_, _) => ValidateSql();
        _json.TextChanged += (_, _) => ValidateJson();
        ValidateSql();
        ValidateJson();

        _result.Columns.Add(new OndaGridColumn("Unvan", "Müşteri", 240));
        _result.Columns.Add(new OndaGridColumn("Sehir", "Şehir", 120));
        _result.Columns.Add(new OndaGridColumn("SiparisSayisi", "Sipariş", 90, OndaColumnKind.Number));
        _result.Columns.Add(new OndaGridColumn("Toplam", "Toplam", 140, OndaColumnKind.Money));
        _result.EmptyText = "Sorguyu çalıştırın";
        _run.Click += (_, _) => RunSql();
        _runInfo.Text = "Bir tablo adını bozun (ör. Siparisler → Siparis): hata işaretlenir.";

        _sqlPage.Controls.AddRange(new Control[] { _sql, _run, _runInfo, _result });
        _sqlPage.Resize += (_, _) => LayoutSql();
        _json.Dock = DockStyle.Fill;
        _cs.Dock = DockStyle.Fill;
        _jsonPage.Controls.Add(_json);
        _csPage.Controls.Add(_cs);
        _tabs.TabPages.Add(_sqlPage);
        _tabs.TabPages.Add(_jsonPage);
        _tabs.TabPages.Add(_csPage);
        _tabs.SelectedIndexChanged += (_, _) => UpdateStatus();
        Controls.AddRange(new Control[] { _tabs, _status });
        UpdateStatus();
    }

    OndaCodeEditor Current => _tabs.SelectedIndex switch { 1 => _json, 2 => _cs, _ => _sql };

    void UpdateStatus()
    {
        var e = Current;
        string lang = e.Language switch
        {
            OndaCodeLanguage.Sql => "SQL",
            OndaCodeLanguage.Json => "JSON",
            OndaCodeLanguage.CSharp => "C#",
            _ => "Düz metin",
        };
        string sel = e.SelectionLength > 0 ? $" · {e.SelectionLength:N0} karakter seçili" : "";
        _status.Text = $"Satır {e.CaretLine}, Kolon {e.CaretColumn} · {lang} · UTF-8{sel}";
    }

    void LayoutSql()
    {
        int w = _sqlPage.Width, h = _sqlPage.Height;
        int editorH = Math.Max(120, (int)(h * 0.52));
        _sql.SetBounds(0, 0, w, editorH);
        int y = editorH + 12;
        _run.Location = new Point(0, y);
        _runInfo.Location = new Point(_run.Width + 14, y + 8);
        int gy = y + _run.Height + 10;
        _result.SetBounds(0, gy, w, Math.Max(60, h - gy));
    }

    protected override void LayoutPage(Rectangle r)
    {
        _tabs.SetBounds(r.X, r.Y, r.Width, Math.Max(200, r.Height - 30));
        _status.Location = new Point(r.X + 4, r.Bottom - 22);
        LayoutSql();
    }

    // ---------------- SQL ----------------

    static string? ResolveAlias(OndaCodeEditor ed, string name)
    {
        if (Schema.ContainsKey(name)) return name;
        string text = string.Join("\n", ed.Lines);
        foreach (Match m in Regex.Matches(text, @"\b(?:FROM|JOIN)\s+(\w+)(?:\s+(?:AS\s+)?(\w+))?", RegexOptions.IgnoreCase))
            if (m.Groups[2].Success && string.Equals(m.Groups[2].Value, name, StringComparison.OrdinalIgnoreCase) && Schema.ContainsKey(m.Groups[1].Value))
                return m.Groups[1].Value;
        return null;
    }

    static IEnumerable<OndaCompletionItem> Columns(string table) =>
        Schema[table].Select(c => new OndaCompletionItem(c.Name, OndaCompletionKind.Column, c.Type));

    static IEnumerable<OndaCompletionItem> Tables() =>
        Schema.Select(t => new OndaCompletionItem(t.Key, OndaCompletionKind.Table, $"tablo · {t.Value.Length} kolon"));

    static IEnumerable<OndaCompletionItem> SqlComplete(OndaCompletionContext c)
    {
        string before = c.TextBeforeCaret;
        var dot = Regex.Match(before, @"(\w+)\.\w*$");
        if (dot.Success)
        {
            var table = ResolveAlias(c.Editor, dot.Groups[1].Value);
            return table == null ? Array.Empty<OndaCompletionItem>() : Columns(table);
        }
        string head = before.Substring(0, before.Length - c.Word.Length);
        if (Regex.IsMatch(head, @"\b(FROM|JOIN|INTO|UPDATE|TABLE)\s+$", RegexOptions.IgnoreCase)) return Tables();
        var all = new List<OndaCompletionItem>();
        all.AddRange(Keywords.Select(k => new OndaCompletionItem(k, OndaCompletionKind.Keyword)));
        all.AddRange(Functions.Select(f => new OndaCompletionItem(f, OndaCompletionKind.Function, "işlev") { InsertText = f + "(" }));
        all.AddRange(Tables());
        all.AddRange(Schema.SelectMany(t => t.Value.Select(col => new OndaCompletionItem(col.Name, OndaCompletionKind.Column, t.Key))));
        return all;
    }

    void ValidateSql()
    {
        var markers = new List<OndaCodeMarker>();
        var lines = _sql.Lines;
        int depth = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            int dash = line.IndexOf("--", StringComparison.Ordinal);
            string code = dash >= 0 ? line.Substring(0, dash) : line;
            foreach (Match m in Regex.Matches(code, @"\b(?:FROM|JOIN)\s+(\w+)", RegexOptions.IgnoreCase))
            {
                var g = m.Groups[1];
                if (!Schema.ContainsKey(g.Value))
                    markers.Add(new OndaCodeMarker(i + 1, g.Index + 1, g.Length, $"'{g.Value}' adlı tablo bulunamadı. Olanlar: {string.Join(", ", Schema.Keys)}."));
            }
            var star = Regex.Match(code, @"\bSELECT\s+(\*)", RegexOptions.IgnoreCase);
            if (star.Success)
                markers.Add(new OndaCodeMarker(i + 1, star.Groups[1].Index + 1, 1, "Bütün kolonları çekmek yerine ihtiyacınız olanları yazın.", OndaMarkerSeverity.Warning));
            foreach (char ch in code) { if (ch == '(') depth++; else if (ch == ')') depth--; }
        }
        if (depth != 0)
            markers.Add(new OndaCodeMarker(lines.Count, 1, Math.Max(1, lines[lines.Count - 1].Length), depth > 0 ? "Kapatılmamış parantez var." : "Fazla kapatma parantezi var."));
        _sql.SetMarkers(markers);
    }

    void RunSql()
    {
        ValidateSql();
        if (_sql.Markers.Any(m => m.Severity == OndaMarkerSeverity.Error))
        {
            OndaToast.Error("Sorguda hata var; kırmızı işaretli yerleri düzeltin.", "Çalıştırılamadı");
            return;
        }
        var rows = new List<ResultRow>
        {
            new() { Unvan = "Ege Yapı Malzemeleri Ltd. Şti.", Sehir = "İzmir", SiparisSayisi = 14, Toplam = 184250m },
            new() { Unvan = "Kuzey Hırdavat A.Ş.", Sehir = "İstanbul", SiparisSayisi = 9, Toplam = 126400m },
            new() { Unvan = "Anadolu İnşaat Tic.", Sehir = "Ankara", SiparisSayisi = 7, Toplam = 98760m },
            new() { Unvan = "Marmara Nalbur", Sehir = "Bursa", SiparisSayisi = 11, Toplam = 54310m },
            new() { Unvan = "Akdeniz Boya ve Yapı", Sehir = "Antalya", SiparisSayisi = 5, Toplam = 21980m },
        };
        _result.DataSource = rows;
        _runInfo.Text = $"{rows.Count} satır · 12 ms";
    }

    // ---------------- JSON ----------------

    void ValidateJson()
    {
        var markers = new List<OndaCodeMarker>();
        try
        {
            using var _ = JsonDocument.Parse(_json.Text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException ex)
        {
            int line = (int)(ex.LineNumber ?? 0) + 1, col = (int)(ex.BytePositionInLine ?? 0) + 1;
            string msg = ex.Message;
            int cut = msg.IndexOf(" Path:", StringComparison.Ordinal);
            if (cut > 0) msg = msg.Substring(0, cut);
            markers.Add(new OndaCodeMarker(Math.Min(line, _json.LineCount), col, 1, "Geçersiz JSON: " + msg));
        }
        _json.SetMarkers(markers);
    }
}
