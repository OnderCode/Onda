#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaPieChartSample : Sample<OndaPieChart>
{
    public override string Title => "Pasta / halka grafiği";
    public override string Group => "Onda Pro";
    public override string Summary => "Animasyonlu pasta ve halka grafiği: lejant, ortada toplam, üzerine gelince dışa çıkan dilim. Pay ve dağılım göstermek için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "Donut", "HoleRatio", "MaxSlices", "LegendPosition", "ValuePrefix", "CenterText" };

    protected override OndaPieChart Create(OndaPanel stage)
    {
        var pie = new OndaPieChart
        {
            Dock = DockStyle.Fill,
            Title = "Satış kanalları",
            ValuePrefix = "₺",
        };
        pie.SetData(new[] { ("Mağaza", 1_240_000.0), ("Web", 860_000.0), ("Bayi", 540_000.0), ("Telefon", 210_000.0), ("Kurumsal", 120_000.0) });
        stage.Controls.Add(pie);
        return pie;
    }

    [Senaryo("Halka / dolu pasta", "Donut false olunca ortası dolu pasta çizilir; true iken HoleRatio delik büyüklüğünü ayarlar.")]
    void ToggleDonut()
    {
        C.Donut = !C.Donut;
        C.Replay();
    }

    [Senaryo("Veri yükle", "SetData etiket/değer çiftlerini alır, grafiği kurar ve açılış animasyonunu oynatır.")]
    void LoadData() => C.SetData(new[] { ("Gıda", 820.0), ("Tekstil", 640.0), ("Yapı", 710.0), ("Elektronik", 930.0), ("Otomotiv", 560.0) });

    [Senaryo("Dilim renkleri", "SetItems ile OndaPieSlice verilir; Color atanan dilim kendi rengini kullanır.")]
    void CustomColors()
    {
        C.SetItems(new[]
        {
            new OndaPieSlice("Ödendi", 62, Color.FromArgb(34, 197, 94)),
            new OndaPieSlice("Bekliyor", 25, Color.FromArgb(245, 158, 11)),
            new OndaPieSlice("Gecikti", 13, Color.FromArgb(239, 68, 68)),
        });
        C.ValuePrefix = "";
        C.ValueSuffix = " fatura";
    }

    [Senaryo("Çok dilimi grupla", "MaxSlices'ı aşan küçük dilimler \"Diğer\" altında toplanır.")]
    void GroupSmall() => C.MaxSlices = C.MaxSlices == 3 ? 6 : 3;

    [Senaryo("Lejant ve ortadaki yazı", "LegendPosition lejantı alta alır ya da gizler; CenterText halkanın ortasına özel metin yazar.")]
    void LegendAndCenter()
    {
        C.LegendPosition = OndaLegendPosition.Bottom;
        C.CenterText = "3,0 Mn";
        C.CenterSubText = "Yıllık ciro";
    }

    [Senaryo("Dilime tıklanınca", "SliceClick olayı tıklanan dilimi ve sırasını verir; lejant satırı da aynı olayı tetikler.")]
    void HandleClick()
    {
        C.SliceClick += (s, e) => OndaToast.Info($"{e.Slice.Label}: {e.Slice.Value:N0}", $"{e.Index + 1}. dilim");
        OndaToast.Success("Şimdi bir dilime tıklayın.");
    }
}
#endif
