namespace Onda.Atolye.Samples;

sealed class FormLayoutSample : Sample<OndaFormLayout>
{
    public override string Title => "Form yerleşimi";
    public override string Group => "Veri";
    public override string Summary => "Etiket + alan çiftlerini kolonlara kendiliğinden dizer: etiketler hizalanır, gruplar daralıp açılır, zorunlu alanlar doğrulanır. Elle konum vermeden form kurmak için kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Columns", "LabelPosition", "MinColumnWidth", "MaxLabelWidth", "ContentPadding" };

    protected override OndaFormLayout Create(OndaPanel stage)
    {
        var form = new OndaFormLayout { Dock = DockStyle.Fill, Columns = 2, ContentPadding = new Padding(24) };
        form.AddGroup("Kimlik");
        form.AddField("Ad", new OndaTextBox(), required: true);
        form.AddField("Soyad", new OndaTextBox(), required: true);
        form.AddField("E-posta", new OndaTextBox { Kind = OndaInputKind.Email }, hint: "Fatura bu adrese gönderilir");
        form.AddField("Doğum tarihi", new OndaDatePicker());
        form.AddGroup("Adres").Collapsible = true;
        form.AddField("Şehir", new OndaTextBox());
        form.AddField("Telefon", new OndaTextBox { Kind = OndaInputKind.Phone });
        form.AddField("Açık adres", new OndaTextBox(), span: 2);
        stage.Controls.Add(form);
        return form;
    }

    [Senaryo("Kolon sayısı", "Columns alanları 1–3 kolona dizer; pencere daralırsa kolon sayısı kendiliğinden azalır (EffectiveColumns).")]
    void ColumnCount()
    {
        C.Columns = C.Columns == 2 ? 1 : 2;
        OndaToast.Info($"{C.Columns} kolon");
    }

    [Senaryo("Etiket konumu", "LabelPosition etiketi alanın solunda ya da üstünde gösterir.")]
    void LabelPos() => C.LabelPosition = C.LabelPosition == OndaLabelPosition.Left ? OndaLabelPosition.Top : OndaLabelPosition.Left;

    [Senaryo("Zorunlu alan doğrulama", "AddField(required: true) ile işaretlenen alanlar ValidateAll ile denetlenir; boşsa hata gösterilir.")]
    void Validate()
    {
        bool ok = C.ValidateAll();
        if (ok) OndaToast.Success("Form geçerli.");
        else OndaToast.Warning("Eksik alanlar var.", "Doğrulama");
    }

    [Senaryo("Elle hata mesajı", "OndaFormItem.Error herhangi bir alanın altına kendi hata metninizi yazar; boş bırakınca silinir.")]
    void CustomError()
    {
        var mail = C.Items.First(i => i.Label == "E-posta");
        mail.Error = "Bu e-posta adresi başka bir müşteride kayıtlı.";
    }

    [Senaryo("Alan ekle", "AddField(etiket, kontrol, span, required, hint) yeni satır ekler; span birden çok kolonu kaplar.")]
    void AddField()
    {
        C.AddField("Not", new OndaTextBox { Multiline = true, MinLines = 3 }, span: 2, hint: "Yalnız ekip içinde görünür");
    }

    [Senaryo("Grubu daralt", "Collapsible grup başlığına tıklanınca daralır; Collapsed ile kodla da kontrol edilir.")]
    void CollapseGroup()
    {
        var grup = C.Entries.OfType<OndaFormGroup>().First(g => g.Title == "Adres");
        grup.Collapsed = !grup.Collapsed;
    }

    [Senaryo("Düğme satırı", "AddButtons düğmeleri sağa yaslı tek satıra koyar; AddSeparator üstüne çizgi çeker.")]
    void Buttons()
    {
        var kaydet = new OndaButton { Text = "Kaydet", Width = 120 };
        kaydet.Click += (s, e) => OndaToast.Info(C.ValidateAll() ? "Kaydedildi." : "Önce eksikleri tamamlayın.");
        C.AddSeparator();
        C.AddButtons(kaydet, new OndaButton { Text = "Vazgeç", Kind = OndaButtonKind.Secondary, Width = 110 });
    }
}
