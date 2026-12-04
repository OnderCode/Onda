namespace Onda;

/// <summary>
/// Yazdırılabilir belge: başlık, üst/alt bilgi ve akıcı API ile eklenen bloklar (başlık, paragraf, bilgi kutusu, tablo, resim, imza çizgileri).
/// Bağımlılıksızdır; <see cref="OndaPrintPreview.Show"/> ile önizlenir, oradan yazıcıya ya da PDF'e gider.
/// <code>
/// var doc = new OndaPrintDocument { Title = "Fatura", HeaderText = "Örnek A.Ş." }
///     .AddKeyValues(("Fatura no", "FTR-001"), ("Tarih", "01.03.2026"))
///     .AddTable(table)
///     .AddSignatureLines("Teslim eden", "Teslim alan");
/// OndaPrintPreview.Show(this, doc);
/// </code>
/// </summary>
public sealed class OndaPrintDocument
{
    internal readonly List<PrintBlock> Blocks = new();

    /// <summary>Doluysa bloklar yerine sayfaları bu üretir (rapor motoru); parametre yatay sayfa isteğidir.</summary>
    internal Func<bool, PrintLayout>? LayoutProvider;

    /// <summary>Belge başlığı (ilk sayfanın başında büyük yazılır; sonraki sayfalarda küçük üst bilgi olur).</summary>
    public string Title { get; set; } = "";

    /// <summary>Başlığın altındaki açıklama satırı.</summary>
    public string Subtitle { get; set; } = "";

    /// <summary>Her sayfanın sağ üstünde görünen metin (ör. şirket adı).</summary>
    public string HeaderText { get; set; } = "";

    /// <summary>Her sayfanın sol altında görünen metin.</summary>
    public string FooterText { get; set; } = "";

    /// <summary>Yatay (A4 297 × 210 mm) sayfa.</summary>
    public bool Landscape { get; set; }

    /// <summary>Kenar boşlukları, milimetre. Varsayılan: sol/sağ 15, üst/alt 20 (üst ve alt bilgi bu boşluklara yazılır).</summary>
    public Padding Margins { get; set; } = new Padding(15, 20, 15, 20);

    /// <summary>Altbilgide "Sayfa 3 / 7" yazılsın.</summary>
    public bool ShowPageNumbers { get; set; } = true;

    /// <summary>Altbilgide yazdırma tarihi ve saati yazılsın.</summary>
    public bool ShowPrintDate { get; set; }

    /// <summary>Yazdırma tarihi; boşsa sayfalama anındaki saat kullanılır (testler ve yeniden üretilebilir çıktılar için).</summary>
    public DateTime? PrintedAt { get; set; }

    /// <summary>Başlık ekler (sayfa sonunda tek başına kalmaz).</summary>
    public OndaPrintDocument AddHeading(string text) { Blocks.Add(new HeadingBlock(text ?? "")); return this; }

    /// <summary>Paragraf ekler; uzunsa sayfalara bölünür, satır sonları (\n) korunur.</summary>
    public OndaPrintDocument AddParagraph(string text) { Blocks.Add(new ParagraphBlock(text ?? "")); return this; }

    /// <summary>İki sütunlu bilgi kutusu ekler (ör. fatura başlığı: Müşteri, Tarih, Vade…).</summary>
    public OndaPrintDocument AddKeyValues(params (string Key, string Value)[] items) { Blocks.Add(new KeyValuesBlock(items ?? Array.Empty<(string, string)>())); return this; }

    /// <summary>Tablo ekler; sayfaya sığmazsa bölünür ve başlık satırı yinelenir.</summary>
    public OndaPrintDocument AddTable(OndaPrintTable table)
    {
        if (table == null) throw new ArgumentNullException(nameof(table));
        Blocks.Add(new TableBlock(table));
        return this;
    }

    /// <summary>Boşluk ekler (milimetre); sayfanın başına düşerse yok sayılır.</summary>
    public OndaPrintDocument AddSpacer(float mm) { Blocks.Add(new SpacerBlock(mm)); return this; }

    /// <summary>Zorunlu sayfa sonu ekler.</summary>
    public OndaPrintDocument AddPageBreak() { Blocks.Add(new PageBreakBlock()); return this; }

    /// <summary>Resim ekler; genişlik milimetredir, oran korunur, sayfadan büyükse küçültülür. Resmin sahibi çağıran koddur: önizleme kapanana kadar yok etmeyin.</summary>
    public OndaPrintDocument AddImage(Image image, float widthMm)
    {
        if (image == null) throw new ArgumentNullException(nameof(image));
        Blocks.Add(new ImageBlock(image, widthMm));
        return this;
    }

    /// <summary>İmza çizgileri ekler (ör. "Teslim eden", "Teslim alan"): her etiket için çizgi ve altında ad.</summary>
    public OndaPrintDocument AddSignatureLines(params string[] labels) { Blocks.Add(new SignatureBlock(labels ?? Array.Empty<string>())); return this; }

    /// <summary>Belgenin sayfa sayısı (A4, <see cref="Landscape"/> ayarına göre). Her çağrıda yeniden sayfalar; sık çağırmayın.</summary>
    public int CountPages() => PrintPaginator.Layout(this).Count;

    /// <summary>
    /// Bir sayfayı beyaz zeminli küçük resim olarak çizer (önizleme kartları, e-posta ekleri için). Çağıran bitmap'i yok eder.
    /// </summary>
    /// <param name="pageIndex">0 tabanlı sayfa; aralık dışıysa en yakın sayfa.</param>
    /// <param name="widthPx">Resmin piksel genişliği (yükseklik sayfa oranından gelir).</param>
    public Bitmap RenderPage(int pageIndex, int widthPx)
    {
        var layout = PrintPaginator.Layout(this);
        int i = MathX.Clamp(pageIndex, 0, layout.Count - 1);
        return PrintRenderer.Thumbnail(layout, layout.Pages[i], Math.Max(16, widthPx));
    }

    /// <summary>Önizleme penceresini açar (<see cref="OndaPrintPreview.Show"/> kısayolu).</summary>
    public void Preview(IWin32Window? owner = null) => OndaPrintPreview.Show(owner, this);

    // ---------------- Tablodan belge ----------------

    /// <summary>
    /// Grid'in o anki görünümünden belge üretir: görünen kolonlar (sıralarıyla), filtre ve aramadan geçmiş, sıralanmış satırlar,
    /// ekrandaki biçimlerle (para, sayı, tarih) ve alt satırda toplam varsa toplam satırıyla. Kolonlar çoksa sayfa yatay olur.
    /// </summary>
    /// <param name="grid">Kaynak tablo.</param>
    /// <param name="title">Belge başlığı.</param>
    /// <param name="landscape">Sayfa yönü; boşsa kolon sayısına göre seçilir.</param>
    public static OndaPrintDocument FromGrid(OndaGrid grid, string title, bool? landscape = null)
    {
        if (grid == null) throw new ArgumentNullException(nameof(grid));
        var cols = grid.Columns.Where(c => c.Visible).ToList();
        var table = new OndaPrintTable();
        foreach (var c in cols)
        {
            // Grid kolon genişliği (piksel) oransal ağırlık olur
            table.Columns.Add(new OndaPrintColumn(c.Caption, Math.Max(24, c.Width), c.EffectiveAlign));
        }
        foreach (var item in grid.VisibleRows)
        {
            var cells = new object?[cols.Count];
            for (int i = 0; i < cols.Count; i++) cells[i] = grid.GetText(cols[i], item);
            table.Rows.Add(cells);
        }
        if (cols.Any(c => c.ShowTotal))
        {
            var totals = new object?[cols.Count];
            for (int i = 0; i < cols.Count; i++) totals[i] = cols[i].ShowTotal ? grid.FormatTotalText(cols[i]) : "";
            if (!cols[0].ShowTotal) totals[0] = OndaStrings.Current.Total;
            table.TotalsRow = totals;
        }

        var S = OndaStrings.Current;
        var doc = new OndaPrintDocument
        {
            Title = title ?? "",
            Subtitle = grid.RowCount == grid.TotalCount
                ? OndaStrings.Format(S.RecordsFormat, grid.RowCount)
                : OndaStrings.Format(S.FilteredRecordsFormat, grid.RowCount, grid.TotalCount),
            ShowPrintDate = true,
            Landscape = landscape ?? ShouldBeLandscape(cols),
        };
        return doc.AddTable(table);
    }

    /// <summary>Hazır liste ekranının tablosundan belge üretir (<see cref="FromGrid"/>).</summary>
    public static OndaPrintDocument FromListView(OndaListView list, bool? landscape = null)
    {
        if (list == null) throw new ArgumentNullException(nameof(list));
        return FromGrid(list.Grid, list.Title, landscape);
    }

    /// <summary>Çok kolonlu tablolar yatay basılır: 7 ya da daha çok kolon, ya da toplam genişlik 760 pikseli geçerse.</summary>
    internal static bool ShouldBeLandscape(IReadOnlyList<OndaGridColumn> cols) => cols.Count >= 7 || cols.Sum(c => c.Width) > 760;

    /// <summary>Önizleme başlığı ve PDF dosya adı için belge adı.</summary>
    internal string DisplayName => string.IsNullOrWhiteSpace(Title) ? OndaStrings.Current.PrintUntitled : Title;
}
