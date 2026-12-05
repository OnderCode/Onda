#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaChartSample : Sample<OndaChart>
{
    public override string Title => "Çizgi / alan / çubuk grafik";
    public override string Group => "Onda Pro";
    public override string Summary => "Animasyonlu çizgi, alan ve çubuk grafik: birden çok seri, lejant, üzerine gelince balon. Gösterge panellerinde trend ve karşılaştırma için kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "Subtitle", "ChartType", "ShowLegend", "ShowCard" };

    protected override OndaChart Create(OndaPanel stage)
    {
        var chart = new OndaChart
        {
            Dock = DockStyle.Fill,
            Title = "Aylık satış",
            Subtitle = "2025 ile 2026 karşılaştırması (₺)",
            ChartType = OndaChartType.Area,
            Labels = new[] { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu" },
        };
        chart.Series.Add(new OndaSeries("2025", new double[] { 820e3, 760e3, 910e3, 980e3, 1.05e6, 1.1e6, 1.0e6, 1.15e6 }, Color.FromArgb(148, 163, 184)));
        chart.Series.Add(new OndaSeries("2026", new double[] { 900e3, 880e3, 1.02e6, 1.15e6, 1.26e6, 1.31e6, 1.28e6, 1.46e6 }));
        stage.Controls.Add(chart);
        return chart;
    }

    [Senaryo("Grafik türünü değiştir", "ChartType ile aynı veri çizgi, alan ya da çubuk olarak gösterilir.")]
    void ChangeType()
    {
        C.ChartType = C.ChartType == OndaChartType.Bar ? OndaChartType.Line : OndaChartType.Bar;
        C.Replay();
    }

    [Senaryo("Seri ekle", "Series listesine OndaSeries eklenir; değer sayısı Labels ile aynı olmalı.")]
    void AddSeries()
    {
        C.Series.Add(new OndaSeries("Hedef", new double[] { 850e3, 850e3, 950e3, 1.0e6, 1.2e6, 1.2e6, 1.3e6, 1.4e6 }, Color.FromArgb(20, 184, 166)));
        C.Replay();
    }

    [Senaryo("Yeni veri yükle", "Labels ve Series baştan kurulur; Replay büyüme animasyonunu yeniden oynatır.")]
    void ReplaceData()
    {
        C.Title = "Kategori bazında";
        C.Subtitle = "Bu ay, bin ₺";
        C.Labels = new[] { "Gıda", "Tekstil", "Yapı", "Elektronik", "Otomotiv" };
        C.Series.Clear();
        C.Series.Add(new OndaSeries("Bu ay", new double[] { 820, 640, 710, 930, 560 }));
        C.ChartType = OndaChartType.Bar;
        C.Replay();
    }

    [Senaryo("Değer biçimi", "ValueFormat eksen ve balon metnini belirler; burada tam sayı ve ₺ simgesi.")]
    void FormatValues()
    {
        C.ValueFormat = v => "₺" + v.ToString("N0");
        C.Invalidate();
    }

    [Senaryo("Kartsız ve lejantsız", "ShowCard ve ShowLegend kapatılınca grafik başka bir yüzeyin içine yalın yerleşir.")]
    void Minimal()
    {
        C.ShowCard = false;
        C.ShowLegend = false;
        C.Invalidate();
    }

    [Senaryo("Animasyonu tekrarla", "Replay, grafiğin soldan sağa büyümesini baştan oynatır.")]
    void Replay() => C.Replay();
}
#endif
