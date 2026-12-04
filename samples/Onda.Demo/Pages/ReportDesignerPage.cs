#if ONDA_PRO
namespace Onda.Demo.Pages;

/// <summary>
/// Rapor tasarımcısı (OndaReportDesigner): hazır fatura şablonu ve örnek fatura verisiyle açılır.
/// Soldan alan sürükleyin, öğeleri taşıyın/boyutlandırın, "Önizle" ile iki sayfalık faturayı (nakli yekûn, yazıyla tutar) görün.
/// </summary>
sealed class ReportDesignerPage : PageBase
{
    readonly OndaReportDesigner _designer = new();
    readonly OndaPanel _frame = new();

    public ReportDesignerPage() : base("Rapor tasarımcısı",
        "Fatura, irsaliye ve liste raporlarını sürükle-bırak ile tasarlayın; son kullanıcı da kendi şablonunu düzenleyebilir.")
    {
        var invoice = SampleInvoice.Create();
        _designer.DataSource = invoice.Lines;
        _designer.HeaderData = invoice;
        _designer.Report = OndaReport.InvoiceTemplate();
        _frame.Controls.Add(_designer);
        _designer.Dock = DockStyle.Fill;
        _frame.Padding = new Padding(1);
        _frame.Paint += (_, e) =>
        {
            using var p = new Pen(OndaTheme.Colors.Border);
            e.Graphics.DrawRectangle(p, 0, 0, _frame.Width - 1, _frame.Height - 1);
        };
        Controls.Add(_frame);
    }

    protected override void LayoutPage(Rectangle r) => _frame.Bounds = r;

    /// <summary>Ekran turu: genel toplam kutusunu seçer (tutamaçlar ve özellik paneli görünsün).</summary>
    internal void DemoSelect()
    {
        var it = _designer.Report.AllItems.FirstOrDefault(i => i.Text.StartsWith("{Sum:GenelTutar", StringComparison.Ordinal));
        _designer.SelectItem(it);
    }

    /// <summary>Ekran turu: önizlemeyi açar.</summary>
    internal void DemoPreview() => _designer.ShowPreview();
}

/// <summary>Örnek fatura: başlık alanları ve 28 kalem (iki sayfaya taşar).</summary>
sealed class SampleInvoice
{
    public string FaturaNo { get; set; } = "";
    public DateTime Tarih { get; set; }
    public DateTime Vade { get; set; }
    public string Musteri { get; set; } = "";
    public string MusteriAdres { get; set; } = "";
    public string VergiDairesi { get; set; } = "";
    public string VergiNo { get; set; } = "";
    public List<SampleInvoiceLine> Lines { get; } = new();

    public static SampleInvoice Create()
    {
        var inv = new SampleInvoice
        {
            FaturaNo = "FTR-2026-000184",
            Tarih = new DateTime(2026, 12, 5),
            Vade = new DateTime(2027, 1, 4),
            Musteri = "Deniz Yapı Malzemeleri Ltd. Şti.",
            MusteriAdres = "Sanayi Mah. 12. Sok. No: 8, Merkez",
            VergiDairesi = "Merkez",
            VergiNo = "1234567890",
        };
        (string Urun, string Kategori, string Birim, decimal Fiyat, int Kdv)[] products =
        {
            ("Dizüstü bilgisayar 15,6\" i5 / 16 GB / 512 GB SSD", "Bilgisayar", "Adet", 28_450m, 20),
            ("27\" IPS monitör, ayarlanabilir ayak", "Bilgisayar", "Adet", 7_990m, 20),
            ("Kablosuz klavye ve fare seti", "Aksesuar", "Takım", 1_150m, 20),
            ("USB-C yerleştirme istasyonu (dock), 2 ekran desteği", "Aksesuar", "Adet", 3_480m, 20),
            ("Lazer yazıcı, çift taraflı baskı", "Yazıcı", "Adet", 6_250m, 20),
            ("Yazıcı toneri (siyah, 3.000 sayfa)", "Sarf malzeme", "Adet", 1_290m, 20),
            ("A4 fotokopi kâğıdı, 80 g (5 top)", "Sarf malzeme", "Koli", 640m, 20),
            ("Ağ anahtarı (switch) 24 port, yönetilebilir", "Ağ", "Adet", 9_870m, 20),
            ("Cat6 ağ kablosu, 305 m makara", "Ağ", "Makara", 4_150m, 20),
            ("Kurulum ve yapılandırma hizmeti", "Hizmet", "Saat", 950m, 20),
            ("Yıllık bakım sözleşmesi (yerinde destek)", "Hizmet", "Yıl", 18_000m, 20),
            ("Kesintisiz güç kaynağı 1500 VA", "Bilgisayar", "Adet", 5_640m, 20),
            ("Harici disk 2 TB, USB 3.2", "Aksesuar", "Adet", 2_390m, 20),
            ("Web kamerası 1080p, mikrofonlu", "Aksesuar", "Adet", 1_480m, 20),
        };
        int[] qty = { 6, 6, 8, 4, 2, 10, 12, 1, 2, 16, 1, 3, 5, 4, 3, 2, 6, 4, 2, 8, 1, 2, 3, 6, 2, 4, 1, 3 };
        for (int i = 0; i < 28; i++)
        {
            var p = products[i % products.Length];
            decimal q = qty[i];
            decimal tutar = Math.Round(q * p.Fiyat, 2);
            decimal kdv = Math.Round(tutar * p.Kdv / 100m, 2);
            inv.Lines.Add(new SampleInvoiceLine
            {
                Urun = i < products.Length ? p.Urun : p.Urun + " (ek sipariş)",
                Kategori = p.Kategori,
                Miktar = q,
                Birim = p.Birim,
                BirimFiyat = p.Fiyat,
                KdvOrani = p.Kdv,
                Tutar = tutar,
                KdvTutar = kdv,
                GenelTutar = tutar + kdv,
            });
        }
        return inv;
    }
}

sealed class SampleInvoiceLine
{
    public string Urun { get; set; } = "";
    public string Kategori { get; set; } = "";
    public decimal Miktar { get; set; }
    public string Birim { get; set; } = "";
    public decimal BirimFiyat { get; set; }
    public int KdvOrani { get; set; }
    public decimal Tutar { get; set; }
    public decimal KdvTutar { get; set; }
    public decimal GenelTutar { get; set; }
}
#endif
