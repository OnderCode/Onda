namespace Onda.Atolye.Samples;

sealed class NumericUpDownSample : Sample<OndaNumericUpDown>
{
    public override string Title => "Sayı kutusu";
    public override string Group => "Giriş alanları";
    public override string Summary => "Okla ya da klavyeyle artırılıp azaltılan sayı girişi. Aralık, adım, ondalık basamak ve boş bırakma ayarlanır; adet, oran ve miktar alanlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Value", "Minimum", "Maximum", "Increment", "DecimalPlaces", "AllowEmpty" };

    protected override OndaNumericUpDown Create(OndaPanel stage)
    {
        var num = new OndaNumericUpDown
        {
            Label = "Adet",
            Minimum = 0,
            Maximum = 100,
            Value = 10,
            Location = new Point(24, 24),
            Width = 200,
        };
        stage.Controls.Add(num);
        return num;
    }

    [Senaryo("Değeri oku ve yaz", "Value decimal? döner; boşsa null olur.")]
    void ReadWrite()
    {
        C.Value = 42;
        OndaToast.Info($"Value: {C.Value}", "Değer");
    }

    [Senaryo("Değer değişince", "ValueChanged ok, tekerlek ve yazı ile her değişimde tetiklenir.")]
    void ValueChangedEvent()
    {
        C.ValueChanged += (s, e) => OndaToast.Info($"Yeni değer: {C.Value}", "Değişti");
        OndaToast.Success("Şimdi okları ya da yön tuşlarını deneyin.");
    }

    [Senaryo("Aralık ve adım", "Minimum, Maximum ve Increment sınırı ve artış miktarını belirler; değer sınırın dışına çıkmaz.")]
    void RangeAndStep()
    {
        C.Minimum = 0;
        C.Maximum = 1000;
        C.Increment = 50;
        C.Value = 500;
    }

    [Senaryo("Ondalık ve binlik ayracı", "DecimalPlaces ve ThousandsSeparator tutar gibi değerleri okunur gösterir.")]
    void DecimalsAndThousands()
    {
        C.Label = "Birim fiyat";
        C.Maximum = 1000000;
        C.DecimalPlaces = 2;
        C.ThousandsSeparator = true;
        C.Increment = 0.25m;
        C.Value = 12345.5m;
    }

    [Senaryo("Boş bırakılabilir", "AllowEmpty açıkken kutu temizlenebilir ve Value null olur; kapalıyken en yakın geçerli değere döner.")]
    void AllowEmptyValue()
    {
        C.AllowEmpty = true;
        C.Value = null;
        C.Placeholder = "İsteğe bağlı";
    }

    [Senaryo("Zorunlu ve hata", "Required ile işaretlenir; SetError ile iş kuralınıza göre hata gösterilir.")]
    void RequiredAndError()
    {
        C.Required = true;
        C.Value = 0;
        C.SetError("Adet sıfırdan büyük olmalı.");
    }
}
