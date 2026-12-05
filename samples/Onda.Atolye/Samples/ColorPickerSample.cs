namespace Onda.Atolye.Samples;

sealed class ColorPickerSample : Sample<OndaColorPicker>
{
    public override string Title => "Renk seçici";
    public override string Group => "Giriş alanları";
    public override string Summary => "Palet, özel renkler ve onaltılık kod girişiyle renk seçimi. Durum etiketi, grafik serisi ve tema rengi gibi ayarlarda kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Value", "AllowAlpha", "CustomColors", "Icon" };

    protected override OndaColorPicker Create(OndaPanel stage)
    {
        var picker = new OndaColorPicker
        {
            Label = "Etiket rengi",
            Value = Color.FromArgb(37, 99, 235),
            Location = new Point(24, 24),
            Width = 240,
        };
        stage.Controls.Add(picker);
        return picker;
    }

    [Senaryo("Rengi oku ve yaz", "Value bir System.Drawing.Color verir; atandığında kutu ve önizleme güncellenir.")]
    void ReadWrite()
    {
        C.Value = Color.FromArgb(220, 38, 38);
        OndaToast.Info($"R:{C.Value.R} G:{C.Value.G} B:{C.Value.B}", "Renk");
    }

    [Senaryo("Renk değişince", "ValueChanged palette seçimde ve kod girilince tetiklenir.")]
    void ValueChangedEvent()
    {
        C.ValueChanged += (s, e) =>
            OndaToast.Info($"#{C.Value.R:X2}{C.Value.G:X2}{C.Value.B:X2}", "Seçilen renk");
        OndaToast.Success("Şimdi paletten bir renk seçin.");
    }

    [Senaryo("Saydamlık (alfa)", "AllowAlpha açıkken seçici saydamlık kaydırıcısı gösterir; Value.A değeri taşır.")]
    void WithAlpha()
    {
        C.AllowAlpha = true;
        C.Value = Color.FromArgb(128, 22, 163, 74);
        OndaToast.Info($"Alfa: {C.Value.A}", "Saydamlık");
    }

    [Senaryo("Kurumsal renkler", "CustomColors paletin altına şirketinizin renklerini ekler.")]
    void CustomPalette()
    {
        C.CustomColors = new[]
        {
            Color.FromArgb(15, 76, 129),
            Color.FromArgb(0, 150, 136),
            Color.FromArgb(244, 162, 97),
            Color.FromArgb(231, 111, 81),
        };
    }

    [Senaryo("Görünüm seçenekleri", "Icon, Compact ve HelperText kutunun görünümünü ayarlar.")]
    void LookOptions()
    {
        C.Icon = "";
        C.Compact = true;
        C.HelperText = "Takvimde bu renkle görünür";
    }
}
