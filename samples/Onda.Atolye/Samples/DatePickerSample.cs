namespace Onda.Atolye.Samples;

sealed class DatePickerSample : Sample<OndaDatePicker>
{
    public override string Title => "Tarih seçici";
    public override string Group => "Giriş alanları";
    public override string Summary => "Takvim açılır penceresiyle ya da elle tarih girişi. Alt ve üst sınır konabilir; fatura, vade ve doğum tarihi alanlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Value", "MinDate", "MaxDate", "Required", "Placeholder" };

    protected override OndaDatePicker Create(OndaPanel stage)
    {
        var date = new OndaDatePicker
        {
            Label = "Fatura tarihi",
            Value = DateTime.Today,
            Location = new Point(24, 24),
            Width = 240,
        };
        stage.Controls.Add(date);
        return date;
    }

    [Senaryo("Değeri oku ve yaz", "Value DateTime? döner; seçim yoksa null olur.")]
    void ReadWrite()
    {
        C.Value = new DateTime(2026, 12, 31);
        OndaToast.Info($"Value: {C.Value:dd.MM.yyyy}", "Tarih");
    }

    [Senaryo("Tarih değişince", "ValueChanged takvimden seçimde ve elle yazıp çıkınca tetiklenir.")]
    void ValueChangedEvent()
    {
        C.ValueChanged += (s, e) =>
            OndaToast.Info(C.Value?.ToString("dd MMMM yyyy, dddd") ?? "(boş)", "Seçilen tarih");
        OndaToast.Success("Şimdi takvimden bir gün seçin.");
    }

    [Senaryo("Boş bırakma", "Value = null kutuyu temizler; Placeholder boşken ne yazılacağını söyler.")]
    void EmptyValue()
    {
        C.Value = null;
        C.Placeholder = "gg.aa.yyyy";
    }

    [Senaryo("Tarih aralığını sınırla", "MinDate ve MaxDate dışındaki günler seçilemez; burada yalnız önümüzdeki 30 gün açık.")]
    void LimitRange()
    {
        C.MinDate = DateTime.Today;
        C.MaxDate = DateTime.Today.AddDays(30);
        C.Value = DateTime.Today.AddDays(7);
        C.Label = "Teslim tarihi";
    }

    [Senaryo("Zorunlu alan ve hata", "Required ile işaretlenir; ValidateInput boş bırakılmışsa hata yazar.")]
    void RequiredAndError()
    {
        C.Required = true;
        C.Value = null;
        C.ValidateInput();
    }

    [Senaryo("Görünüm seçenekleri", "Icon, Compact ve ShowClearButton alanın görünümünü değiştirir.")]
    void LookOptions()
    {
        C.Compact = true;
        C.ShowClearButton = true;
        C.HelperText = "Sağdaki çarpı tarihi siler";
    }
}
