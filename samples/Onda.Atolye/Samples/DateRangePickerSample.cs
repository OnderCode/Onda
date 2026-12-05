namespace Onda.Atolye.Samples;

sealed class DateRangePickerSample : Sample<OndaDateRangePicker>
{
    public override string Title => "Tarih aralığı seçici";
    public override string Group => "Giriş alanları";
    public override string Summary => "İki tarihli takvim ve hazır dönemlerle (bu hafta, geçen ay...) aralık seçimi. Rapor filtrelerinde ve dönem sorgularında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Start", "End", "ShowPresets", "MinDate", "MaxDate" };

    protected override OndaDateRangePicker Create(OndaPanel stage)
    {
        var range = new OndaDateRangePicker
        {
            Label = "Dönem",
            Location = new Point(24, 24),
            Width = 320,
        };
        range.SetPreset(OndaDateRangePreset.ThisMonth);
        stage.Controls.Add(range);
        return range;
    }

    [Senaryo("Aralığı oku", "Start ve End DateTime? döner; ikisi de seçilince aralık tamamdır.")]
    void ReadRange()
    {
        OndaToast.Info($"{C.Start:dd.MM.yyyy} - {C.End:dd.MM.yyyy}", "Seçili dönem");
    }

    [Senaryo("Aralığı kodla ayarla", "SetRange iki tarihi birlikte atar ve tek RangeChanged tetikler.")]
    void SetRangeByCode()
    {
        C.SetRange(new DateTime(2026, 1, 1), new DateTime(2026, 3, 31));
    }

    [Senaryo("Aralık değişince", "RangeChanged takvimde \"Uygula\"ya basılınca ya da hazır dönem seçilince tetiklenir.")]
    void RangeChangedEvent()
    {
        C.RangeChanged += (s, e) =>
            OndaToast.Info($"{C.Start:dd.MM.yyyy} - {C.End:dd.MM.yyyy}", "Yeni dönem");
        OndaToast.Success("Şimdi takvimi açıp bir aralık seçin.");
    }

    [Senaryo("Hazır dönemler", "SetPreset bu hafta, geçen ay, bu yıl gibi dönemleri tek satırda atar; ShowPresets listeyi açar kapatır.")]
    void Presets()
    {
        C.ShowPresets = true;
        C.SetPreset(OndaDateRangePreset.Last30Days);
        OndaToast.Info($"Preset: {C.Preset}", "Dönem türü");
    }

    [Senaryo("Hazır dönemleri gizle", "ShowPresets = false yalnız takvimi bırakır.")]
    void HidePresets()
    {
        C.ShowPresets = false;
    }

    [Senaryo("Tarih sınırı", "MinDate ve MaxDate dışındaki günler seçilemez; geçmiş bir döneme kısıtlamak için uygundur.")]
    void LimitDates()
    {
        C.MinDate = new DateTime(2026, 1, 1);
        C.MaxDate = DateTime.Today;
        C.HelperText = "Yalnız bu yıl içinde";
    }
}
