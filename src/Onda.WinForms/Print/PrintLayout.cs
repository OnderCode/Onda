namespace Onda;

// ---------------- Çizim komutları (milimetre, sayfanın sol-üst köşesinden) ----------------

/// <summary>Bir sayfadaki tek çizim komutu. Önizleme ve yazıcı aynı komutları çizer.</summary>
internal abstract class PrintCmd
{
    /// <summary>Komutun kaydırılmış kopyası.</summary>
    public abstract PrintCmd Shift(float dx, float dy);
}

/// <summary>Tek satırlık metin; kutunun içinde hizalanır (satır sarma yapılmaz, sarma sayfalama sırasında yapılmıştır).</summary>
internal sealed class PrintText : PrintCmd
{
    public PrintText(float x, float y, float w, float h, string text, PrintFont font, PrintInk ink, StringAlignment align)
    { X = x; Y = y; W = w; H = h; Text = text; Font = font; Ink = ink; Align = align; }
    public float X, Y, W, H;
    public string Text;
    public PrintFont Font;
    public PrintInk Ink;
    public StringAlignment Align;
    public override PrintCmd Shift(float dx, float dy) => new PrintText(X + dx, Y + dy, W, H, Text, Font, Ink, Align);
}

/// <summary>Düz çizgi.</summary>
internal sealed class PrintLine : PrintCmd
{
    public PrintLine(float x1, float y1, float x2, float y2, float width, PrintInk ink) { X1 = x1; Y1 = y1; X2 = x2; Y2 = y2; Width = width; Ink = ink; }
    public float X1, Y1, X2, Y2, Width;
    public PrintInk Ink;
    public override PrintCmd Shift(float dx, float dy) => new PrintLine(X1 + dx, Y1 + dy, X2 + dx, Y2 + dy, Width, Ink);
}

/// <summary>Dolgulu ve/veya kenarlıklı (isteğe bağlı yuvarlak köşeli) dikdörtgen.</summary>
internal sealed class PrintBox : PrintCmd
{
    public PrintBox(float x, float y, float w, float h, PrintInk? fill, PrintInk? stroke, float strokeWidth = 0.2f, float radius = 0f)
    { X = x; Y = y; W = w; H = h; Fill = fill; Stroke = stroke; StrokeWidth = strokeWidth; Radius = radius; }
    public float X, Y, W, H, StrokeWidth, Radius;
    public PrintInk? Fill, Stroke;
    public override PrintCmd Shift(float dx, float dy) => new PrintBox(X + dx, Y + dy, W, H, Fill, Stroke, StrokeWidth, Radius);
}

/// <summary>
/// Serbest çizim: koordinatlar komutun sol-üst köşesine (mm) taşınmış Graphics ile çağrılır. Rapor motoru gibi
/// sabit yazı tipi/renk kümesine sığmayan içerik için. Çizim önizlemede ve yazıcıda aynı şekilde yapılır.
/// </summary>
internal sealed class PrintDraw : PrintCmd
{
    public PrintDraw(float x, float y, float w, float h, Action<Graphics> draw) { X = x; Y = y; W = w; H = h; Draw = draw; }
    public float X, Y, W, H;
    public Action<Graphics> Draw;
    /// <summary>Çizilen metin (varsa): testler ve metin arama için; çizim anında hesaplanır.</summary>
    public Func<string>? Text;
    public override PrintCmd Shift(float dx, float dy) => new PrintDraw(X + dx, Y + dy, W, H, Draw) { Text = Text };
}

/// <summary>Resim (belgeyi hazırlayanın nesnesi; sahipliği ona aittir).</summary>
internal sealed class PrintPicture : PrintCmd
{
    public PrintPicture(float x, float y, float w, float h, Image image) { X = x; Y = y; W = w; H = h; Image = image; }
    public float X, Y, W, H;
    public Image Image;
    public override PrintCmd Shift(float dx, float dy) => new PrintPicture(X + dx, Y + dy, W, H, Image);
}

// ---------------- Sayfalamanın bölünmez parçaları ----------------

/// <summary>Sayfalamanın bölünmez parçası (bir paragraf satırı, bir tablo satırı, bir başlık…). Komutlar parçanın üst kenarına (y = 0) ve içerik alanının sol kenarına (x = 0) göredir.</summary>
internal sealed class PrintAtom
{
    public float Height;
    /// <summary>Önceki içerikle arasındaki boşluk; sayfanın başında yok sayılır.</summary>
    public float SpaceBefore;
    /// <summary>Sonraki parçayla aynı sayfada kalmalıdır (başlıklar, tablo başlığı…).</summary>
    public bool KeepWithNext;
    /// <summary>Sayfanın başına düşerse hiç çizilmez (boşluk parçaları).</summary>
    public bool DropAtPageTop;
    /// <summary>Zorunlu sayfa sonu.</summary>
    public bool ForcedBreak;
    public bool IsTableHeader;
    /// <summary>Sayfa değişince bu tablonun başlığı yinelenecekse başlık parçası.</summary>
    public PrintAtom? RepeatHeader;
    public bool InTable;
    public readonly List<PrintCmd> Cmds = new();
}

/// <summary>Parçaları üretirken kullanılan ölçüler.</summary>
internal sealed class PrintContext
{
    public PrintContext(float contentW, float contentH) { ContentW = contentW; ContentH = contentH; }
    public float ContentW { get; }
    public float ContentH { get; }
}

/// <summary>Belge bloğu; sayfalama için parçalara açılır.</summary>
internal abstract class PrintBlock
{
    public abstract void Build(PrintContext ctx, List<PrintAtom> atoms);
}

internal sealed class HeadingBlock : PrintBlock
{
    readonly string _text;
    public HeadingBlock(string text) { _text = text; }
    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        const PrintFont f = PrintFont.Heading;
        var lines = PrintMetrics.Wrap(_text, f, ctx.ContentW);
        float lh = PrintMetrics.LineHeight(f);
        var a = new PrintAtom { Height = lines.Count * lh + 1.4f, SpaceBefore = 5f, KeepWithNext = true };
        for (int i = 0; i < lines.Count; i++)
            a.Cmds.Add(new PrintText(0, i * lh, ctx.ContentW, lh, lines[i], f, PrintInk.Text, StringAlignment.Near));
        atoms.Add(a);
    }
}

internal sealed class ParagraphBlock : PrintBlock
{
    readonly string _text;
    public ParagraphBlock(string text) { _text = text; }
    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        const PrintFont f = PrintFont.Body;
        var lines = PrintMetrics.Wrap(_text, f, ctx.ContentW);
        float lh = PrintMetrics.LineHeight(f);
        int n = lines.Count;
        for (int i = 0; i < n; i++)
        {
            var a = new PrintAtom { Height = lh + (i == n - 1 ? 2.4f : 0f) };
            if (lines[i].Length > 0) a.Cmds.Add(new PrintText(0, 0, ctx.ContentW, lh, lines[i], f, PrintInk.Text, StringAlignment.Near));
            // yetim/dul satır denetimi: ilk iki ve son iki satır birlikte kalır
            a.KeepWithNext = (i == 0 && n >= 2) || (n >= 3 && i == n - 2 && n > 3) || (n == 3 && i == 1);
            atoms.Add(a);
        }
    }
}

internal sealed class KeyValuesBlock : PrintBlock
{
    readonly (string Key, string Value)[] _items;
    public KeyValuesBlock((string Key, string Value)[] items) { _items = items; }

    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        if (_items.Length == 0) return;
        const float pad = 3.5f, gap = 6f, rowGap = 1.8f;
        float inner = ctx.ContentW - pad * 2;
        float colW = (inner - gap) / 2f;
        float keyH = PrintMetrics.LineHeight(PrintFont.Small), valH = PrintMetrics.LineHeight(PrintFont.BodyBold);
        var a = new PrintAtom { SpaceBefore = 1f };
        float y = pad;
        for (int i = 0; i < _items.Length; i += 2)
        {
            float rowH = 0f;
            for (int k = 0; k < 2 && i + k < _items.Length; k++)
            {
                var (key, value) = _items[i + k];
                float x = pad + k * (colW + gap);
                var keyLines = PrintMetrics.Wrap(key, PrintFont.Small, colW);
                var valLines = PrintMetrics.Wrap(value, PrintFont.BodyBold, colW);
                float cy = y;
                foreach (var l in keyLines) { a.Cmds.Add(new PrintText(x, cy, colW, keyH, l, PrintFont.Small, PrintInk.Muted, StringAlignment.Near)); cy += keyH; }
                foreach (var l in valLines) { a.Cmds.Add(new PrintText(x, cy, colW, valH, l, PrintFont.BodyBold, PrintInk.Text, StringAlignment.Near)); cy += valH; }
                rowH = Math.Max(rowH, cy - y);
            }
            y += rowH + rowGap;
        }
        float h = y - rowGap + pad;
        a.Cmds.Insert(0, new PrintBox(0, 0, ctx.ContentW, h, PrintInk.BoxFill, PrintInk.Rule, 0.25f, 1.6f));
        a.Height = h + 3f;
        atoms.Add(a);
    }
}

internal sealed class TableBlock : PrintBlock
{
    readonly OndaPrintTable _t;
    public TableBlock(OndaPrintTable t) { _t = t; }

    /// <summary>Blok olarak yerleştirilen tablo.</summary>
    internal OndaPrintTable Table => _t;

    /// <summary>Kolon genişlikleri (mm): oransal ağırlıklar toplam genişliğe dağıtılır.</summary>
    internal static float[] ColumnWidths(IReadOnlyList<OndaPrintColumn> cols, float total)
    {
        var w = new float[cols.Count];
        float sum = 0f;
        for (int i = 0; i < w.Length; i++) { w[i] = cols[i].Width > 0f ? cols[i].Width : 1f; sum += w[i]; }
        for (int i = 0; i < w.Length; i++) w[i] = total * w[i] / sum;
        return w;
    }

    static StringAlignment ToAlign(HorizontalAlignment a) => a switch
    {
        HorizontalAlignment.Right => StringAlignment.Far,
        HorizontalAlignment.Center => StringAlignment.Center,
        _ => StringAlignment.Near,
    };

    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        int n = _t.Columns.Count;
        if (n == 0) return;
        const float padX = 1.8f, padY = 1.3f;
        var widths = ColumnWidths(_t.Columns, ctx.ContentW);
        var xs = new float[n];
        for (int i = 1; i < n; i++) xs[i] = xs[i - 1] + widths[i - 1];
        var aligns = new StringAlignment[n];
        for (int i = 0; i < n; i++) aligns[i] = ToAlign(_t.AlignOf(i));

        PrintAtom MakeRow(IList<string> texts, PrintFont font, PrintInk? fill, float bottomWidth, PrintInk bottomInk, float? topWidth = null)
        {
            float lh = PrintMetrics.LineHeight(font);
            var wrapped = new List<string>[n];
            int maxLines = 1;
            for (int c = 0; c < n; c++)
            {
                wrapped[c] = PrintMetrics.Wrap(c < texts.Count ? texts[c] : "", font, Math.Max(2f, widths[c] - padX * 2));
                maxLines = Math.Max(maxLines, wrapped[c].Count);
            }
            float h = maxLines * lh + padY * 2;
            var a = new PrintAtom { Height = h, InTable = true };
            if (fill != null) a.Cmds.Add(new PrintBox(0, 0, ctx.ContentW, h, fill, null));
            for (int c = 0; c < n; c++)
                for (int k = 0; k < wrapped[c].Count; k++)
                    if (wrapped[c][k].Length > 0)
                        a.Cmds.Add(new PrintText(xs[c] + padX, padY + k * lh, widths[c] - padX * 2, lh, wrapped[c][k], font, PrintInk.Text, aligns[c]));
            if (topWidth is { } tw) a.Cmds.Add(new PrintLine(0, tw / 2f, ctx.ContentW, tw / 2f, tw, PrintInk.RuleStrong));
            a.Cmds.Add(new PrintLine(0, h - bottomWidth / 2f, ctx.ContentW, h - bottomWidth / 2f, bottomWidth, bottomInk));
            return a;
        }

        // başlık
        var header = MakeRow(_t.Columns.Select(c => c.Header).ToList(), PrintFont.CellBold, PrintInk.HeaderFill, 0.4f, PrintInk.RuleStrong);
        header.IsTableHeader = true;
        header.KeepWithNext = true;
        header.SpaceBefore = 1f;
        atoms.Add(header);
        var repeat = _t.RepeatHeader ? header : null;

        int count = _t.Rows.Count;
        bool totals = _t.TotalsRow != null;
        for (int r = 0; r < count; r++)
        {
            var row = _t.Rows[r];
            var texts = new string[n];
            for (int c = 0; c < n; c++) texts[c] = _t.CellText(c, c < row.Length ? row[c] : null);
            var a = MakeRow(texts, PrintFont.Cell, _t.Zebra && r % 2 == 1 ? PrintInk.Zebra : (PrintInk?)null, 0.15f, PrintInk.Rule);
            a.RepeatHeader = repeat;
            // toplam satırı tek başına kalmasın: son veri satırı onunla birlikte gider
            a.KeepWithNext = totals && r == count - 1;
            atoms.Add(a);
        }

        if (totals)
        {
            var tr = _t.TotalsRow!;
            var texts = new string[n];
            for (int c = 0; c < n; c++) texts[c] = _t.CellText(c, c < tr.Length ? tr[c] : null);
            var a = MakeRow(texts, PrintFont.CellBold, PrintInk.HeaderFill, 0.4f, PrintInk.RuleStrong, 0.4f);
            a.RepeatHeader = repeat;
            atoms.Add(a);
        }

        atoms.Add(new PrintAtom { Height = 3f, DropAtPageTop = true });
    }
}

internal sealed class SpacerBlock : PrintBlock
{
    readonly float _mm;
    public SpacerBlock(float mm) { _mm = Math.Max(0f, mm); }
    public override void Build(PrintContext ctx, List<PrintAtom> atoms) => atoms.Add(new PrintAtom { Height = _mm, DropAtPageTop = true });
}

internal sealed class PageBreakBlock : PrintBlock
{
    public override void Build(PrintContext ctx, List<PrintAtom> atoms) => atoms.Add(new PrintAtom { ForcedBreak = true });
}

internal sealed class ImageBlock : PrintBlock
{
    readonly Image _img;
    readonly float _widthMm;
    public ImageBlock(Image img, float widthMm) { _img = img; _widthMm = widthMm; }

    /// <summary>Resmin sayfaya sığan boyutu (mm): genişlik içerik genişliğiyle, yükseklik içerik yüksekliğiyle sınırlanır; oran korunur.</summary>
    internal static SizeF Fit(Size px, float widthMm, float maxW, float maxH)
    {
        if (px.Width <= 0 || px.Height <= 0) return SizeF.Empty;
        float w = Math.Min(widthMm <= 0 ? maxW : widthMm, maxW);
        float h = w * px.Height / px.Width;
        if (h > maxH) { h = maxH; w = h * px.Width / px.Height; }
        return new SizeF(w, h);
    }

    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        var s = Fit(_img.Size, _widthMm, ctx.ContentW, ctx.ContentH - 3f);
        if (s.IsEmpty) return;
        var a = new PrintAtom { Height = s.Height + 3f, SpaceBefore = 1f };
        a.Cmds.Add(new PrintPicture(0, 0, s.Width, s.Height, _img));
        atoms.Add(a);
    }
}

internal sealed class SignatureBlock : PrintBlock
{
    readonly string[] _labels;
    public SignatureBlock(string[] labels) { _labels = labels; }

    /// <summary>İmza alanlarının (x, genişlik) listesi: alanlar içerik genişliğine eşit aralıkla dağılır, en çok 75 mm olur.</summary>
    internal static (float X, float W)[] Slots(int count, float total)
    {
        if (count <= 0) return Array.Empty<(float, float)>();
        const float gap = 14f, maxW = 75f;
        float w = Math.Min(maxW, (total - gap * (count - 1)) / count);
        w = Math.Max(10f, w);
        var r = new (float, float)[count];
        for (int i = 0; i < count; i++)
            r[i] = (count == 1 ? 0f : i * (total - w) / (count - 1), w);
        return r;
    }

    public override void Build(PrintContext ctx, List<PrintAtom> atoms)
    {
        if (_labels.Length == 0) return;
        float lh = PrintMetrics.LineHeight(PrintFont.Small);
        var slots = Slots(_labels.Length, ctx.ContentW);
        var a = new PrintAtom { SpaceBefore = 16f, Height = 1.6f + lh + 2f };
        for (int i = 0; i < _labels.Length; i++)
        {
            var (x, w) = slots[i];
            a.Cmds.Add(new PrintLine(x, 0, x + w, 0, 0.25f, PrintInk.RuleStrong));
            a.Cmds.Add(new PrintText(x, 1.6f, w, lh, _labels[i], PrintFont.Small, PrintInk.Muted, StringAlignment.Center));
        }
        atoms.Add(a);
    }
}

// ---------------- Sonuç ----------------

/// <summary>Sayfalanmış tek sayfa: sayfanın sol-üstünden milimetre cinsinden çizim komutları.</summary>
internal sealed class PrintPageData
{
    public int Number { get; set; }
    public List<PrintCmd> Cmds { get; } = new();
}

/// <summary>Sayfalama sonucu.</summary>
internal sealed class PrintLayout
{
    public float PageW { get; set; }
    public float PageH { get; set; }
    public bool Landscape { get; set; }
    public List<PrintPageData> Pages { get; } = new();
    public int Count => Pages.Count;

    /// <summary>"Sayfa 3 / 7".</summary>
    public string PageNumberText(int number) => OndaStrings.Format(OndaStrings.Current.PrintPageOfFormat, number, Count);
}

/// <summary>Belgeyi sayfalara bölen, arayüzsüz sayfalayıcı.</summary>
internal static class PrintPaginator
{
    const float Eps = 0.01f;

    /// <summary>Sayfa boyutu (mm).</summary>
    internal static SizeF PageSize(bool landscape) => landscape ? new SizeF(PrintMetrics.A4H, PrintMetrics.A4W) : new SizeF(PrintMetrics.A4W, PrintMetrics.A4H);

    /// <summary>Kenar boşlukları makul sınırlara çekilmiş içerik alanı (mm).</summary>
    internal static RectangleF ContentArea(SizeF page, Padding m)
    {
        float l = Math.Max(0, m.Left), t = Math.Max(0, m.Top), r = Math.Max(0, m.Right), b = Math.Max(0, m.Bottom);
        // içerik en az sayfanın üçte biri kadar kalsın
        if (page.Width - l - r < page.Width / 3f) { l = r = page.Width / 3f; }
        if (page.Height - t - b < page.Height / 3f) { t = b = page.Height / 3f; }
        return new RectangleF(l, t, page.Width - l - r, page.Height - t - b);
    }

    public static PrintLayout Layout(OndaPrintDocument doc, bool? landscape = null)
    {
        bool land = landscape ?? doc.Landscape;
        if (doc.LayoutProvider != null) return doc.LayoutProvider(land);
        var page = PageSize(land);
        var area = ContentArea(page, doc.Margins);
        var ctx = new PrintContext(area.Width, area.Height);

        var atoms = new List<PrintAtom>();
        BuildTitle(doc, ctx, atoms);
        foreach (var b in doc.Blocks) b.Build(ctx, atoms);

        var layout = new PrintLayout { PageW = page.Width, PageH = page.Height, Landscape = land };
        Paginate(atoms, area, layout);
        Decorate(doc, layout, area);
        return layout;
    }

    static void BuildTitle(OndaPrintDocument doc, PrintContext ctx, List<PrintAtom> atoms)
    {
        bool hasTitle = !string.IsNullOrWhiteSpace(doc.Title), hasSub = !string.IsNullOrWhiteSpace(doc.Subtitle);
        if (!hasTitle && !hasSub) return;
        var a = new PrintAtom { KeepWithNext = true };
        float y = 0f;
        if (hasTitle)
        {
            float lh = PrintMetrics.LineHeight(PrintFont.Title);
            foreach (var l in PrintMetrics.Wrap(doc.Title, PrintFont.Title, ctx.ContentW)) { a.Cmds.Add(new PrintText(0, y, ctx.ContentW, lh, l, PrintFont.Title, PrintInk.Text, StringAlignment.Near)); y += lh; }
        }
        if (hasSub)
        {
            float lh = PrintMetrics.LineHeight(PrintFont.Subtitle);
            y += 0.6f;
            foreach (var l in PrintMetrics.Wrap(doc.Subtitle, PrintFont.Subtitle, ctx.ContentW)) { a.Cmds.Add(new PrintText(0, y, ctx.ContentW, lh, l, PrintFont.Subtitle, PrintInk.Muted, StringAlignment.Near)); y += lh; }
        }
        y += 2.2f;
        a.Cmds.Add(new PrintLine(0, y, ctx.ContentW, y, 0.5f, PrintInk.RuleStrong));
        a.Height = y + 2.5f;
        atoms.Add(a);
    }

    sealed class PageState
    {
        public PrintPageData Data = new();
        public bool HasContent;
    }

    static void Paginate(List<PrintAtom> atoms, RectangleF area, PrintLayout layout)
    {
        float top = area.Top, bottom = area.Bottom, left = area.Left;
        PageState cur = null!;
        float y = top;
        bool pendingBreak = false;

        void NewPage()
        {
            cur = new PageState();
            cur.Data.Number = layout.Pages.Count + 1;
            layout.Pages.Add(cur.Data);
            y = top;
            pendingBreak = false;
        }

        void Emit(PrintAtom a, float at)
        {
            foreach (var c in a.Cmds) cur.Data.Cmds.Add(c.Shift(left, at));
        }

        // parçayı yerleştirir; sığmazsa yeni sayfaya geçer, tablo başlığını yineler
        void Place(PrintAtom a)
        {
            if (a.DropAtPageTop && (!cur.HasContent || pendingBreak)) return;
            if (pendingBreak) NewPage();
            float sb = cur.HasContent ? a.SpaceBefore : 0f;
            if (cur.HasContent && y + sb + a.Height > bottom + Eps)
            {
                NewPage();
                sb = 0f;
                if (a.DropAtPageTop) return;
            }
            if (!cur.HasContent && a.InTable && !a.IsTableHeader && a.RepeatHeader is { } h)
            {
                Emit(h, y);
                y += h.Height;
                cur.HasContent = true;
            }
            y += sb;
            Emit(a, y);
            y += a.Height;
            if (a.Height > 0f || a.Cmds.Count > 0) cur.HasContent = true;
        }

        NewPage();
        int i = 0;
        while (i < atoms.Count)
        {
            var a = atoms[i];
            if (a.ForcedBreak) { if (cur.HasContent) pendingBreak = true; i++; continue; }

            // birbirine bağlı parçalar zinciri
            int j = i;
            while (atoms[j].KeepWithNext && j + 1 < atoms.Count && !atoms[j + 1].ForcedBreak) j++;
            if (j > i)
            {
                bool atTop = !cur.HasContent || pendingBreak;
                float need = 0f;
                for (int k = i; k <= j; k++) need += (k == i && atTop ? 0f : atoms[k].SpaceBefore) + atoms[k].Height;
                if (!atTop && y + need > bottom + Eps)
                {
                    float full = 0f;
                    for (int k = i; k <= j; k++) full += (k == i ? 0f : atoms[k].SpaceBefore) + atoms[k].Height;
                    if (full <= bottom - top + Eps) NewPage();
                    else j = i; // zincir bir sayfadan uzun: birlikte tutmaya çalışma
                }
            }
            for (int k = i; k <= j; k++) Place(atoms[k]);
            i = j + 1;
        }
    }

    /// <summary>Üst bilgi (başlık / HeaderText), alt bilgi (FooterText, tarih, sayfa numarası) çizimleri.</summary>
    static void Decorate(OndaPrintDocument doc, PrintLayout layout, RectangleF area)
    {
        float w = area.Width, left = area.Left;
        float hh = PrintMetrics.LineHeight(PrintFont.Small);
        float headY = Math.Max(2.5f, area.Top / 2f - hh / 2f - 1f);
        float footY = Math.Min(layout.PageH - hh - 2.5f, area.Bottom + (layout.PageH - area.Bottom) / 2f - hh / 2f + 1f);
        string date = (doc.PrintedAt ?? DateTime.Now).ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.CurrentCulture);
        foreach (var p in layout.Pages)
        {
            bool runningTitle = p.Number > 1 && !string.IsNullOrWhiteSpace(doc.Title);
            bool hasHeader = runningTitle || !string.IsNullOrWhiteSpace(doc.HeaderText);
            if (runningTitle)
                p.Cmds.Add(new PrintText(left, headY, w * 0.6f, hh, doc.Title, PrintFont.SmallBold, PrintInk.Muted, StringAlignment.Near));
            if (!string.IsNullOrWhiteSpace(doc.HeaderText))
                p.Cmds.Add(new PrintText(left + w * 0.4f, headY, w * 0.6f, hh, doc.HeaderText, PrintFont.Small, PrintInk.Muted, StringAlignment.Far));
            if (hasHeader)
            {
                float ly = headY + hh + 1.2f;
                p.Cmds.Add(new PrintLine(left, ly, left + w, ly, 0.2f, PrintInk.Rule));
            }

            bool hasFooter = doc.ShowPageNumbers || doc.ShowPrintDate || !string.IsNullOrWhiteSpace(doc.FooterText);
            if (!hasFooter) continue;
            float fl = footY - 1.2f;
            p.Cmds.Add(new PrintLine(left, fl, left + w, fl, 0.2f, PrintInk.Rule));
            if (!string.IsNullOrWhiteSpace(doc.FooterText))
                p.Cmds.Add(new PrintText(left, footY, w * 0.45f, hh, doc.FooterText, PrintFont.Small, PrintInk.Muted, StringAlignment.Near));
            if (doc.ShowPrintDate)
                p.Cmds.Add(new PrintText(left + w * 0.3f, footY, w * 0.4f, hh, date, PrintFont.Small, PrintInk.Muted, StringAlignment.Center));
            if (doc.ShowPageNumbers)
                p.Cmds.Add(new PrintText(left + w * 0.6f, footY, w * 0.4f, hh, layout.PageNumberText(p.Number), PrintFont.Small, PrintInk.Muted, StringAlignment.Far));
        }
    }
}
