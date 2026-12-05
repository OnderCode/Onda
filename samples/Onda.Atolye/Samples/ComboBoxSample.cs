namespace Onda.Atolye.Samples;

sealed class ComboBoxSample : Sample<OndaComboBox>
{
    public override string Title => "Açılır liste";
    public override string Group => "Giriş alanları";
    public override string Summary => "Yazılamayan, yalnız listeden seçtiren kutu. Az sayıda sabit seçenek için uygundur (grup, durum, para birimi); harfe basınca o harfle başlayan öğeye atlar.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Items", "SelectedItem", "Placeholder", "Required", "DataSource" };

    protected override OndaComboBox Create(OndaPanel stage)
    {
        var combo = new OndaComboBox
        {
            Label = "Müşteri grubu",
            Location = new Point(24, 24),
            Width = 260,
        };
        foreach (var g in new[] { "Bireysel", "Kurumsal", "Kamu", "Bayi" }) combo.Items.Add(g);
        combo.SelectedItem = "Kurumsal";
        stage.Controls.Add(combo);
        return combo;
    }

    [Senaryo("Seçimi oku ve yaz", "SelectedItem seçili öğedir; atandığında liste o öğeye geçer.")]
    void ReadWrite()
    {
        C.SelectedItem = "Bayi";
        OndaToast.Info($"SelectedItem: {C.SelectedItem}", "Seçim");
    }

    [Senaryo("Seçim değişince", "SelectedValueChanged her seçimde tetiklenir.")]
    void SelectionChanged()
    {
        C.SelectedValueChanged += (s, e) => OndaToast.Info($"Yeni grup: {C.SelectedItem}", "Değişti");
        OndaToast.Success("Şimdi listeden bir grup seçin.");
    }

    [Senaryo("Öğe ekle", "Items listesine eklenen öğe bir sonraki açılışta görünür.")]
    void AddItem()
    {
        C.Items.Add("İhracat");
        C.SelectedItem = "İhracat";
    }

    [Senaryo("Nesne listesi bağla", "DataSource ile nesneler bağlanır; DisplayMember görünen, ValueMember anahtar alandır.")]
    void BindObjects()
    {
        C.Label = "Para birimi";
        C.DisplayMember = "Ad";
        C.ValueMember = "Kod";
        C.DataSource = new[]
        {
            new { Kod = "TRY", Ad = "Türk lirası" },
            new { Kod = "USD", Ad = "ABD doları" },
            new { Kod = "EUR", Ad = "Euro" },
        };
        C.SelectedValue = "USD";
        OndaToast.Info($"SelectedValue: {C.SelectedValue}", "Anahtar");
    }

    [Senaryo("Zorunlu seçim ve hata", "Required ile işaretlenir; seçim yapılmadan ValidateInput hata gösterir.")]
    void RequiredAndError()
    {
        C.Required = true;
        C.SelectedItem = null;
        C.ValidateInput();
    }

    [Senaryo("Görünüm seçenekleri", "Placeholder, Icon ve Compact kutunun görünümünü ayarlar.")]
    void LookOptions()
    {
        C.Placeholder = "Seçiniz...";
        C.Icon = "";
        C.Compact = true;
    }
}
