namespace Onda.Atolye.Samples;

sealed class ValidateSample : ActionSample
{
    OndaPanel? _stage;
    OndaTextBox _tckn = null!, _vkn = null!, _iban = null!;

    public override string Title => "Doğrulama";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "TC kimlik, vergi numarası, IBAN, telefon ve e-posta için hazır doğrulayıcılar; ayrıca bir formdaki bütün alanları tek çağrıyla denetler.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaValidate);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        _tckn = new OndaTextBox { Label = "TC kimlik no", Kind = OndaInputKind.Tckn, Required = true, Width = 260, Location = new Point(24, 24) };
        _vkn = new OndaTextBox { Label = "Vergi no", Kind = OndaInputKind.Vkn, Required = true, Width = 260, Location = new Point(304, 24) };
        _iban = new OndaTextBox { Label = "IBAN", Kind = OndaInputKind.Iban, Required = true, Width = 380, Location = new Point(584, 24) };
        stage.Controls.AddRange(new Control[] { _tckn, _vkn, _iban });
    }

    [Senaryo("TC kimlik numarası", "Tckn: 11 hane ve sağlama basamakları denetlenir.")]
    void Tckn()
    {
        OndaToast.Success("10000000146 → " + OndaValidate.Tckn("10000000146"));
        OndaToast.Error("12345678901 → " + OndaValidate.Tckn("12345678901"));
    }

    [Senaryo("Vergi numarası", "Vkn: 10 haneli vergi numarası GİB algoritmasıyla doğrulanır.")]
    void Vkn() => OndaToast.Info("1234567890 → " + OndaValidate.Vkn("1234567890") + ", 1234567891 → " + OndaValidate.Vkn("1234567891"));

    [Senaryo("IBAN ve biçimlendirme", "Iban doğrular; FormatIban dörtlü gruplar, CompactIban boşluksuz yazar.")]
    void Iban()
    {
        var iban = "TR330006100519786457841326";
        OndaToast.Info(OndaValidate.Iban(iban) + "  " + OndaValidate.FormatIban(iban));
    }

    [Senaryo("Telefon ve e-posta", "Phone, Email ve FormatPhone: Türkiye biçimine göre denetler ve düzenler.")]
    void PhoneMail()
    {
        OndaToast.Info(OndaValidate.FormatPhone("05321234567") + " → " + OndaValidate.Phone("05321234567"));
        OndaToast.Info("ad@ornek → " + OndaValidate.Email("ad@ornek"));
    }

    [Senaryo("Sahnedeki alanları doğrula", "All(kök, out ilkGeçersiz): bütün OndaTextBox'ları denetler, hatalıları kırmızı işaretler.")]
    void CheckAll()
    {
        _tckn.Text = "12345678901";
        _vkn.Text = "1234567890";
        _iban.Text = "";
        if (!OndaValidate.All(_stage!, out var first))
        {
            first?.Focus();
            OndaToast.Warning("Geçersiz alan: " + first?.Label);
        }
    }

    [Senaryo("Geçerli değerlerle dene", "Aynı alanlara geçerli değerler yazılınca All true döner.")]
    void AllValid()
    {
        _tckn.Text = "10000000146";
        _vkn.Text = "1234567890";
        _iban.Text = "TR330006100519786457841326";
        OndaToast.Info("Form geçerli: " + OndaValidate.All(_stage!));
    }
}
