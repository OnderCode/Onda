using System.Drawing.Drawing2D;

namespace Onda.Demo.Pages;

/// <summary>Yazdırma ve önizleme: sayfadaki müşteri tablosu (filtreye uyar) ve 2 sayfalık örnek fatura.</summary>
sealed class PrintPage : PageBase
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ara: ünvan, şehir, temsilci…" };
    readonly OndaSegmented _group = new() { Items = new[] { "Tümü", "Perakende", "Toptan", "Kurumsal" } };
    readonly OndaButton _previewList = new() { Text = "Listeyi önizle", Icon = "", Width = 160 };
    readonly OndaGrid _grid = new();
    readonly OndaCard _invoiceCard = new() { Title = "Fatura örneği", Icon = "" };
    readonly ThumbCard _thumb = new();
    readonly OndaLabel _invoiceInfo = new() { Style = OndaLabelStyle.Muted, AutoSize = false, TextAlign = ContentAlignment.TopCenter };
    readonly OndaButton _previewInvoice = new() { Text = "Faturayı önizle", Icon = "" };
    readonly OndaLabel _tips = new() { Style = OndaLabelStyle.Muted, AutoSize = false, Text = "• Yazdır: yazıcıyı ve sayfa aralığını seçin\n• PDF olarak kaydet: \"Microsoft Print to PDF\"\n• Dikey / Yatay, yakınlaştırma ve sayfa küçük resimleri" };
    readonly OndaPrintDocument _invoice;

    public PrintPage() : base("Yazdırma ve önizleme",
        "Tabloyu süzün, sıralayın ve önizleyin; yazıcıya ya da PDF'e gönderin. Önizlemede PageUp/PageDown, Ctrl + tekerlek ve Ctrl+P kullanılır.")
    {
        _invoice = BuildInvoice();
        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 84));
        _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 200));
        _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 92));
        _grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Group", "Grup", 90));
        _grid.Columns.Add(new OndaGridColumn("RepName", "Temsilci", 120));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 80));
        _grid.Columns.Add(new OndaGridColumn("Created", "Kayıt tarihi", 110, OndaColumnKind.Date));
        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _group.SelectedIndexChanged += (_, _) => Reload();
        _grid.ViewChanged += (_, _) => UpdateSubtitle();
        _previewList.Click += (_, _) => OndaPrintPreview.Show(FindForm(), BuildCustomerList());
        _previewInvoice.Click += (_, _) => OndaPrintPreview.Show(FindForm(), _invoice);
        _thumb.Click += (_, _) => OndaPrintPreview.Show(FindForm(), _invoice);

        _thumb.Page = _invoice.RenderPage(0, 420);
        _invoiceInfo.Text = $"FTR-2026-004218 · {_invoice.CountPages()} sayfa · 25 kalem";

        _invoiceCard.Controls.AddRange(new Control[] { _thumb, _invoiceInfo, _previewInvoice, _tips });
        Controls.AddRange(new Control[] { _search, _group, _previewList, _grid, _invoiceCard });
        Reload();
    }

    void Reload()
    {
        string? g = _group.SelectedIndex == 0 ? null : _group.SelectedText;
        var all = DemoData.Customers.Take(120);
        _grid.DataSource = (g == null ? all : all.Where(c => c.Group == g)).ToList();
    }

    void UpdateSubtitle()
    {
        _previewList.Text = _grid.RowCount == _grid.TotalCount ? "Listeyi önizle" : $"Süzülmüş {_grid.RowCount:N0} kaydı önizle";
        _previewList.Width = _grid.RowCount == _grid.TotalCount ? 160 : 230;
        Relayout();
    }

    OndaPrintDocument BuildCustomerList()
    {
        var doc = OndaPrintDocument.FromGrid(_grid, "Müşteri listesi");
        doc.HeaderText = "Örnek Ticaret A.Ş.";
        doc.FooterText = "Örnek veridir";
        return doc;
    }

    // ---------------- Örnek fatura ----------------

    /// <summary>Ekran turu (--tour) için örnek fatura belgesi.</summary>
    internal static OndaPrintDocument DemoInvoice() => BuildInvoice();

    static OndaPrintDocument BuildInvoice()
    {
        string[] names =
        {
            "Çimento 50 kg torba", "İnşaat demiri Ø12 (12 m)", "Tuğla 13,5 delikli", "Alçı levha 12,5 mm", "Boya astarı 15 lt",
            "Seramik 60×60 mat (m²)", "PVC kapı kasası, beyaz", "Cam yünü, 5 cm (rulo)", "Çatı kiremiti, kırmızı", "Elektrik kablosu 3×2,5 mm² (100 m)",
            "Sıhhi tesisat fitingi seti, galvaniz", "Mermer eşik, 120 cm", "Kapı kolu, paslanmaz çelik", "Silikon, şeffaf", "Vidalar ve dübeller, karışık kutu",
            "Çelik kapı, 90×210 cm, kilit sistemi ve montaj dahil", "Parke, meşe 8 mm (m²)", "Lavabo bataryası, krom", "Radyatör 600×1000", "Isı yalıtım levhası 3 cm",
            "Merdiven korkuluğu, paslanmaz", "Çatı membranı 75 m²", "Beton katkı maddesi 20 lt", "Fayans yapıştırıcı 25 kg", "İş eldiveni (12 çift)",
        };
        decimal[] prices = { 189.5m, 1240m, 6.8m, 214m, 1480m, 345m, 2650m, 780m, 14.2m, 3120m, 965m, 1890m, 215m, 68m, 340m, 12400m, 590m, 1120m, 2380m, 189m, 5400m, 2890m, 780m, 215m, 420m };
        int[] qty = { 120, 18, 4000, 60, 6, 220, 14, 12, 900, 5, 22, 8, 40, 96, 30, 3, 140, 16, 12, 85, 4, 6, 24, 70, 5 };

        var t = new OndaPrintTable();
        t.AddColumn("#", 0.45f, HorizontalAlignment.Center);
        t.AddColumn("Kod", 1.15f);
        t.AddColumn("Açıklama", 4.2f);
        t.AddColumn("Miktar", 0.95f, HorizontalAlignment.Right, "N0");
        t.AddColumn("Birim fiyat", 1.4f, HorizontalAlignment.Right, "N2");
        t.AddColumn("KDV", 0.7f, HorizontalAlignment.Right, "0'%'");
        t.AddColumn("Tutar", 1.6f, HorizontalAlignment.Right, "N2");
        decimal total = 0;
        for (int i = 0; i < names.Length; i++)
        {
            decimal line = Math.Round(prices[i] * qty[i], 2);
            total += line;
            t.AddRow(i + 1, $"STK-{1000 + i * 7}", names[i], qty[i], prices[i], 20, line);
        }
        decimal vat = Math.Round(total * 0.20m, 2);
        t.TotalsRow = new object?[] { "", "", "Genel toplam (KDV dahil)", "", "", "", total + vat };

        return new OndaPrintDocument
        {
            Title = "Fatura",
            Subtitle = "FTR-2026-004218",
            HeaderText = "Örnek Ticaret A.Ş.",
            FooterText = "Bu belge örnek veridir.",
            ShowPrintDate = true,
        }
        .AddKeyValues(
            ("Müşteri", "Ege Yapı Malzemeleri Ltd. Şti."),
            ("Fatura tarihi", "03.03.2026"),
            ("Adres", "Kemeraltı Cd. No:18, Konak / İzmir"),
            ("Vade tarihi", "02.04.2026"),
            ("Sipariş no", "SS-2026-001187"),
            ("Ödeme koşulu", "30 gün vadeli havale"))
        .AddHeading("Fatura kalemleri")
        .AddTable(t)
        .AddParagraph($"Ara toplam {total:N2} ₺, KDV (%20) {vat:N2} ₺. Teslimat sipariş mutabakatındaki depo çıkış irsaliyelerine göre yapılmıştır; hasarlı teslimat bildirimi 7 gün içinde yapılmalıdır.")
        .AddSignatureLines("Teslim eden", "Teslim alan");
    }

    // ---------------- Yerleşim ----------------

    protected override void LayoutPage(Rectangle r)
    {
        int right = Math.Clamp((int)(r.Width * 0.30), 250, 330);
        int left = r.Width - right - Gap;

        _previewList.Location = new Point(r.X + left - _previewList.Width, r.Y);
        int avail = _previewList.Left - 14 - r.X;
        int segW = Math.Clamp(avail - 180, 220, 330);
        _search.SetBounds(r.X, r.Y, Math.Clamp(avail - segW - 14, 150, 420), 0);
        _group.SetBounds(_search.Right + 14, r.Y, segW, 34);
        int gy = r.Y + 34 + 14;
        _grid.SetBounds(r.X, gy, left, Math.Max(160, r.Bottom - gy));

        _invoiceCard.SetBounds(r.X + left + Gap, r.Y, right, r.Height);
        int inner = right - 36, top = _invoiceCard.ContentTop;
        int btnH = 36, infoH = 22, gap = 12;
        int maxThumbH = Math.Max(120, r.Height - top - btnH - infoH - gap * 3 - 6);
        int tw = Math.Min(inner, (int)(maxThumbH * 210f / 297f));
        int th = (int)(tw * 297f / 210f);
        _thumb.SetBounds(18 + (inner - tw) / 2, top + 2, tw, th);
        _invoiceInfo.SetBounds(18, _thumb.Bottom + gap, inner, infoH);
        _previewInvoice.SetBounds(18, _invoiceInfo.Bottom + gap, inner, btnH);
        _tips.SetBounds(18, _previewInvoice.Bottom + gap, inner, Math.Max(0, _invoiceCard.Height - _previewInvoice.Bottom - gap - 14));
        _tips.Visible = _tips.Height >= 50;
    }

    /// <summary>Canlı küçük resim kartı: belgenin ilk sayfasını gölgeli kâğıt olarak gösterir, tıklanınca önizler.</summary>
    sealed class ThumbCard : OndaControl
    {
        Bitmap? _page;

        public ThumbCard() { Cursor = Cursors.Hand; TabStop = true; }

        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Bitmap? Page
        {
            get => _page;
            set { _page?.Dispose(); _page = value; Invalidate(); }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            var r = new RectangleF(Dpi(3), Dpi(3), Width - Dpi(6), Height - Dpi(7));
            for (int k = 5; k >= 1; k--)
                Gfx.FillRound(g, Color.FromArgb(OndaTheme.Mode == OndaThemeMode.Dark ? 18 : 9, 0, 0, 0), RectangleF.Inflate(new RectangleF(r.X, r.Y + Dpi(2), r.Width, r.Height), k * Dpi(1), k * Dpi(1)), Dpi(3f) + k);
            if (_page != null)
            {
                float lift = HoverT * Dpi(2);
                var dst = new RectangleF(r.X, r.Y - lift, r.Width, r.Height);
                var state = g.Save();
                using (var clip = Gfx.Round(dst, Dpi(3f))) g.SetClip(clip);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_page, dst);
                g.Restore(state);
                Gfx.DrawRound(g, ColorX.Blend(c.Border, c.Primary, HoverT), dst, Dpi(3f), 1f);
            }
            if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 160), new RectangleF(0, 0, Width, Height), Dpi(5f), 2f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _page?.Dispose(); _page = null; }
            base.Dispose(disposing);
        }
    }
}
