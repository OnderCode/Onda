namespace Onda.Atolye.Samples;

sealed class PrintSample : ActionSample
{
    OndaPanel? _stage;

    public override string Title => "Yazdırma ve önizleme";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "OndaPrintDocument başlık, paragraf, tablo, anahtar-değer ve imza satırlarından A4 belge kurar; OndaPrintPreview sayfaları gösterir, yazdırır ve PDF'e çevirir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaPrintDocument);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("Basit belge", "Title, AddParagraph ve Preview(owner): belge kurulup önizleme açılır.")]
    void Simple()
    {
        var doc = new OndaPrintDocument { Title = "Toplantı notu", Subtitle = "5 Aralık 2026" };
        doc.AddHeading("Gündem").AddParagraph("1. Bütçe gözden geçirmesi\n2. Yeni depo planı");
        doc.Preview(_stage!.FindForm());
    }

    [Senaryo("Fatura: anahtar-değer, tablo, imza", "AddKeyValues, OndaPrintTable (sütun genişliği, hizalama, format, toplam satırı) ve AddSignatureLines.")]
    void Invoice()
    {
        var table = new OndaPrintTable { Zebra = true };
        table.AddColumn("Ürün", 3).AddColumn("Adet", 1, HorizontalAlignment.Right).AddColumn("Tutar", 1.5f, HorizontalAlignment.Right, "N2");
        table.AddRow("Çimento 42,5 kg", 40, 7200m).AddRow("Tuğla (bin)", 3, 10500m).AddRow("Boya 15 L", 6, 3450m);
        table.TotalsRow = new object?[] { "Toplam", 49, 21150m };

        var doc = new OndaPrintDocument { Title = "Satış faturası", Subtitle = "FT-2026-0412" };
        doc.AddKeyValues(("Müşteri", "Ege Yapı Malzemeleri"), ("Vade", "31.12.2026"))
           .AddSpacer(6)
           .AddTable(table)
           .AddSpacer(20)
           .AddSignatureLines("Teslim eden", "Teslim alan");
        doc.Preview(_stage!.FindForm());
    }

    [Senaryo("Yatay sayfa, üst ve alt bilgi", "Landscape, HeaderText, FooterText, ShowPageNumbers ve Margins.")]
    void Landscape()
    {
        var doc = new OndaPrintDocument
        {
            Title = "Stok listesi",
            Landscape = true,
            HeaderText = "Onda Ticaret",
            FooterText = "Gizli – yalnız iç kullanım",
            ShowPageNumbers = true,
            Margins = new Padding(20),
        };
        doc.AddParagraph("Yatay A4, 20 mm kenar boşluğu.");
        doc.Preview(_stage!.FindForm());
    }

    [Senaryo("Çok sayfalı tablo", "Uzun tablo sayfalara bölünür, başlık satırı her sayfada tekrarlanır (RepeatHeader). CountPages sayfa sayısını verir.")]
    void MultiPage()
    {
        var table = new OndaPrintTable { RepeatHeader = true, Zebra = true };
        table.AddColumn("No", 1, HorizontalAlignment.Right).AddColumn("Ürün", 4).AddColumn("Stok", 1.5f, HorizontalAlignment.Right);
        for (int i = 1; i <= 120; i++) table.AddRow(i, "Ürün " + i, i * 3 % 50);
        var doc = new OndaPrintDocument { Title = "Ürün listesi" };
        doc.AddTable(table);
        OndaToast.Info("Sayfa sayısı: " + doc.CountPages());
        doc.Preview(_stage!.FindForm());
    }

    [Senaryo("Sayfa sonu ve doğrudan önizleme", "AddPageBreak yeni sayfa başlatır; OndaPrintPreview.Show da aynı işi yapar.")]
    void PageBreak()
    {
        var doc = new OndaPrintDocument { Title = "İki bölümlü rapor" };
        doc.AddHeading("Bölüm 1").AddParagraph("İlk sayfa.").AddPageBreak()
           .AddHeading("Bölüm 2").AddParagraph("İkinci sayfa.");
        OndaPrintPreview.Show(_stage!.FindForm(), doc);
    }
}
