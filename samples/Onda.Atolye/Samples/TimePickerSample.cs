namespace Onda.Atolye.Samples;

sealed class TimePickerSample : Sample<OndaTimePicker>
{
    public override string Title => "Saat seçici";
    public override string Group => "Giriş alanları";
    public override string Summary => "Listeden ya da elle saat girişi. Dakika adımı, saat aralığı ve saniye gösterimi ayarlanır; randevu ve vardiya saatlerinde kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Value", "MinuteStep", "MinTime", "MaxTime", "ShowSeconds" };

    protected override OndaTimePicker Create(OndaPanel stage)
    {
        var time = new OndaTimePicker
        {
            Label = "Randevu saati",
            Value = new TimeSpan(9, 30, 0),
            Location = new Point(24, 24),
            Width = 220,
        };
        stage.Controls.Add(time);
        return time;
    }

    [Senaryo("Değeri oku ve yaz", "Value TimeSpan? döner; seçim yoksa null olur.")]
    void ReadWrite()
    {
        C.Value = new TimeSpan(14, 15, 0);
        OndaToast.Info($"Value: {C.Value:hh\\:mm}", "Saat");
    }

    [Senaryo("Saat değişince", "ValueChanged listeden seçimde ve elle yazıp çıkınca tetiklenir.")]
    void ValueChangedEvent()
    {
        C.ValueChanged += (s, e) => OndaToast.Info($"{C.Value:hh\\:mm}", "Seçilen saat");
        OndaToast.Success("Şimdi listeden bir saat seçin.");
    }

    [Senaryo("Mesai saatleriyle sınırla", "MinTime ve MaxTime listeyi daraltır; MinuteStep seçeneklerin sıklığını belirler.")]
    void WorkingHours()
    {
        C.MinTime = new TimeSpan(9, 0, 0);
        C.MaxTime = new TimeSpan(18, 0, 0);
        C.MinuteStep = 30;
        C.Value = new TimeSpan(10, 0, 0);
        C.HelperText = "09:00 - 18:00, yarım saatlik";
    }

    [Senaryo("Saniye göster", "ShowSeconds saat:dakika:saniye biçimine geçer; kayıt zamanı gibi alanlarda gerekir.")]
    void WithSeconds()
    {
        C.ShowSeconds = true;
        C.Value = new TimeSpan(8, 45, 30);
    }

    [Senaryo("Zorunlu alan ve hata", "Required boş bırakılamaz yapar; ValidateInput hatayı gösterir.")]
    void RequiredAndError()
    {
        C.Required = true;
        C.Value = null;
        C.ValidateInput();
    }
}
