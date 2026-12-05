#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaStatCardSample : Sample<OndaStatCard>
{
    public override string Title => "KPI kartı";
    public override string Group => "Onda Pro";
    public override string Summary => "Gösterge paneli kartı: sayarak artan değer, değişim yüzdesi ve mini grafik. Satış, sipariş, tahsilat gibi özet göstergeler için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "Value", "Prefix", "Suffix", "Decimals", "Delta", "InverseDelta" };

    protected override OndaStatCard Create(OndaPanel stage)
    {
        var card = new OndaStatCard
        {
            Location = new Point(24, 24),
            Size = new Size(300, 160),
            Title = "Bugünkü satış",
            Icon = "",
            Prefix = "₺",
            Value = 184_250,
            Delta = 12.4,
            Sparkline = new double[] { 12, 15, 13, 18, 17, 21, 19, 24, 23, 28 },
        };
        stage.Controls.Add(card);
        return card;
    }

    [Senaryo("Değeri güncelle", "Value değişince kart yeni değere doğru sayar; Replay sayımı baştan oynatır.")]
    void UpdateValue()
    {
        C.Value = C.Value + 25_000;
        C.Replay();
    }

    [Senaryo("Değişim yüzdesi", "Delta pozitifse yeşil, negatifse kırmızı gösterilir; DeltaText karşılaştırma metnidir.")]
    void ShowDelta()
    {
        C.Delta = -3.8;
        C.DeltaText = "geçen haftaya göre";
    }

    [Senaryo("Artış kötüyse", "İade oranı gibi göstergelerde InverseDelta renkleri tersine çevirir: düşüş yeşil olur.")]
    void InverseDelta()
    {
        C.Title = "İade oranı";
        C.Prefix = "%";
        C.Value = 2.1m;
        C.Decimals = 1;
        C.Delta = -0.6;
        C.InverseDelta = true;
        C.Replay();
    }

    [Senaryo("Mini grafik", "Sparkline dizisi kartın altında trend çizgisi olarak çizilir.")]
    void SetSparkline()
    {
        C.Sparkline = new double[] { 3.1, 2.9, 3.0, 2.7, 2.8, 2.5, 2.4, 2.3, 2.2, 2.1 };
        C.Invalidate();
    }

    [Senaryo("Simge rengi ve birim", "IconColor ikonu boyar; Suffix değerin arkasına birim ekler.")]
    void IconAndSuffix()
    {
        C.Title = "Açık siparişler";
        C.IconColor = Color.FromArgb(139, 92, 246);
        C.Prefix = "";
        C.Suffix = " adet";
        C.Value = 128;
        C.Decimals = 0;
        C.Replay();
    }
}
#endif
