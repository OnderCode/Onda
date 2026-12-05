namespace Onda.Atolye.Samples;

sealed class CalendarHeatmapSample : Sample<OndaCalendarHeatmap>
{
    public override string Title => "Takvim ısı haritası";
    public override string Group => "Yapı taşları";
    public override string Summary => "Günlük değerleri yıl ya da ay takviminde renk yoğunluğuyla gösterir: işlem sayısı, devam çizgisi, günlük satış. Gün ve aralık seçimi yapılabilir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Mode", "StartDate", "EndDate", "ValueUnit", "Accent", "AllowRangeSelect", "CellSize" };

    protected override OndaCalendarHeatmap Create(OndaPanel stage)
    {
        var heat = new OndaCalendarHeatmap { Dock = DockStyle.Fill, ValueUnit = "sipariş" };
        var rnd = new Random(7);
        var today = DateTime.Today;
        var data = new Dictionary<DateTime, double>();
        for (int i = 0; i < 300; i++)
        {
            var day = today.AddDays(-i);
            if (rnd.Next(4) > 0) data[day] = rnd.Next(1, 20);
        }
        heat.SetValues(data);
        stage.Controls.Add(heat);
        return heat;
    }

    [Senaryo("Veri yükle", "SetValues tarih/değer çiftlerini alır; yoğunluk renkleri otomatik hesaplanır.")]
    void LoadData()
    {
        var rnd = new Random(3);
        var data = Enumerable.Range(0, 120).Select(i => new KeyValuePair<DateTime, double>(DateTime.Today.AddDays(-i), rnd.Next(0, 30)));
        C.SetValues(data);
    }

    [Senaryo("Ay görünümü", "Mode = Month tek ayı büyük hücrelerle gösterir; ViewMonth ayı belirler.")]
    void MonthMode()
    {
        C.Mode = OndaHeatmapMode.Month;
        C.ViewMonth = DateTime.Today;
    }

    [Senaryo("Renk ölçeği", "Accent tek renkten ölçek üretir; ColorScale ile beş rengi elle verebilirsiniz.")]
    void Colors() => C.Accent = Color.FromArgb(139, 92, 246);

    [Senaryo("Güne tıklamayı dinle", "DayClick tarih ve o günün değerini verir; ayrıntı sayfası açmak için.")]
    void HandleDayClick()
    {
        C.DayClick += (s, e) => OndaToast.Info($"{e.Value} sipariş", e.Date.ToString("dd MMMM yyyy"));
        OndaToast.Success("Şimdi bir günün üzerine tıklayın.");
    }

    [Senaryo("Aralık seç ve topla", "AllowRangeSelect ile sürükleyerek seçilen aralığın toplamı RangeSelected olayıyla gelir.")]
    void RangeSelect()
    {
        C.AllowRangeSelect = true;
        C.RangeSelected += (s, e) =>
            OndaToast.Info($"{e.From:dd.MM} - {e.To:dd.MM}: toplam {e.Total}", "Seçili aralık");
        OndaToast.Success("Şimdi sürükleyerek bir aralık seçin.");
    }

    [Senaryo("Animasyonu tekrarla", "Replay hücrelerin açılış animasyonunu yeniden oynatır.")]
    void Replay() => C.Replay();
}
