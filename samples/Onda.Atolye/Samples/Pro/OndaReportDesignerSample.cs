#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaReportDesignerSample : Sample<OndaReportDesigner>
{
    sealed class Invoice
    {
        public string FaturaNo { get; set; } = "FTR-2026-000184";
        public DateTime Tarih { get; set; } = new DateTime(2026, 12, 5);
        public DateTime Vade { get; set; } = new DateTime(2027, 1, 4);
        public string Musteri { get; set; } = "Deniz Yapı Malzemeleri Ltd. Şti.";
        public string MusteriAdres { get; set; } = "Sanayi Mah. 12. Sok. No: 8, Merkez";
        public string VergiDairesi { get; set; } = "Merkez";
        public string VergiNo { get; set; } = "1234567890";
    }

    sealed class Line
    {
        public string Urun { get; set; } = "";
        public string Kategori { get; set; } = "";
        public decimal Miktar { get; set; }
        public string Birim { get; set; } = "Adet";
        public decimal BirimFiyat { get; set; }
        public int KdvOrani { get; set; } = 20;
        public decimal Tutar => Miktar * BirimFiyat;
        public decimal KdvTutar => Tutar * KdvOrani / 100;
        public decimal GenelTutar => Tutar + KdvTutar;
    }

    public override string Title => "Rapor tasarımcısı";
    public override string Group => "Onda Pro";
    public override string Summary => "Fatura, irsaliye ve liste raporlarını sürükle-bırak ile tasarlatan bantlı rapor tasarımcısı; önizleme, geri al, .ondarpt dosyası. Son kullanıcıya şablon düzenletmek için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Report", "DataSource", "HeaderData", "Zoom", "FileName", "IsDirty" };

    protected override OndaReportDesigner Create(OndaPanel stage)
    {
        var lines = new List<Line>
        {
            new() { Urun = "Dizüstü bilgisayar 15,6\"", Kategori = "Bilgisayar", Miktar = 2, BirimFiyat = 28_450m },
            new() { Urun = "27\" IPS monitör", Kategori = "Bilgisayar", Miktar = 4, BirimFiyat = 7_990m },
            new() { Urun = "Kablosuz klavye ve fare seti", Kategori = "Aksesuar", Miktar = 6, BirimFiyat = 1_150m, Birim = "Takım" },
            new() { Urun = "Yazıcı toneri (siyah)", Kategori = "Sarf malzeme", Miktar = 10, BirimFiyat = 1_290m },
        };
        var designer = new OndaReportDesigner { Dock = DockStyle.Fill };
        designer.DataSource = lines;
        designer.HeaderData = new Invoice();
        designer.Report = OndaReport.InvoiceTemplate();
        stage.Controls.Add(designer);
        return designer;
    }

    [Senaryo("Önizleme aç", "ShowPreview raporu örnek veriyle A4 sayfalara basıp önizleme penceresinde gösterir.")]
    void Preview() => C.ShowPreview();

    [Senaryo("Öğe seç", "SelectItem bir öğeyi seçer; tutamaçlar ve özellik paneli o öğeyi gösterir.")]
    void SelectTotal()
    {
        var total = C.Report.AllItems.FirstOrDefault(i => i.Text.StartsWith("{Sum:GenelTutar", StringComparison.Ordinal));
        C.SelectItem(total);
    }

    [Senaryo("Öğe ekle", "Bandın Items listesine OndaReportItem eklenir; metinde [Alan] ve {Sum:Alan} ifadeleri kullanılır.")]
    void AddItem()
    {
        var report = C.Report;
        report[OndaReportBandKind.ReportHeader].Items.Add(new OndaReportItem
        {
            Kind = OndaReportItemKind.Text,
            Text = "Düzenleyen: [Musteri]",
            X = 4, Y = 30, Width = 90, Height = 6,
            Bold = true,
        });
        C.Report = report;
    }

    [Senaryo("Yatay sayfa", "Landscape A4 yatay yapar; Report atanınca tasarım yüzeyi yeni genişliğe göre kurulur.")]
    void Landscape()
    {
        var report = C.Report;
        report.Landscape = !report.Landscape;
        C.Report = report;
    }

    [Senaryo("Gruplama", "GroupField ve görünür GroupHeader bandıyla satırlar kategoriye göre bölünür; GroupPageBreak her grubu yeni sayfaya alır.")]
    void GroupByCategory()
    {
        var report = C.Report;
        report.GroupField = "Kategori";
        report[OndaReportBandKind.GroupHeader].Visible = true;
        report[OndaReportBandKind.GroupHeader].Height = 8;
        report[OndaReportBandKind.GroupHeader].Items.Add(new OndaReportItem
        {
            Text = "[Kategori]", X = 1.5f, Y = 1, Width = 100, Height = 6, Bold = true,
        });
        C.Report = report;
    }

    [Senaryo("Kaydetmeyi yakala", "SaveRequested olayında Handled = true yapılırsa dosya penceresi açılmaz; rapor JSON'u veritabanına yazılabilir.")]
    void HandleSave()
    {
        C.SaveRequested += (s, e) =>
        {
            string json = e.Report.ToJson();
            e.Handled = true;
            OndaToast.Success($"{json.Length:N0} karakterlik şablon kaydedildi.", "Rapor");
        };
        OndaToast.Success("Şimdi tasarımcıdaki Kaydet düğmesine basın.");
    }

    [Senaryo("Yakınlaştır", "Zoom tasarım yüzeyinin ölçeğidir; 1 yüzde yüzdür.")]
    void ZoomIn() => C.Zoom = C.Zoom >= 1.5f ? 1f : C.Zoom + 0.25f;
}
#endif
