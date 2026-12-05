namespace Onda.Atolye.Samples;

sealed class WizardSample : Sample<OndaWizard>
{
    OndaTextBox _unvan = null!;

    public override string Title => "Sihirbaz";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Uzun bir işi adım adım yaptırır: üstte adım göstergesi, altta Geri / İleri / Bitir düğmeleri. Her adım ilerlemeden önce doğrulanabilir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Steps", "CurrentIndex", "FinishText", "ShowCancel" };

    protected override OndaWizard Create(OndaPanel stage)
    {
        var wizard = new OndaWizard { Dock = DockStyle.Fill };
        _unvan = new OndaTextBox { Label = "Ünvan", Required = true, Location = new Point(24, 16), Width = 380 };
        var adim1 = new OndaWizardStep("Kimlik", "Carinin resmî bilgileri");
        adim1.Controls.Add(_unvan);
        var adim2 = new OndaWizardStep("İletişim", "Telefon ve e-posta");
        adim2.Controls.Add(new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email, Location = new Point(24, 16), Width = 380 });
        var adim3 = new OndaWizardStep("Özet", "Gözden geçirip kaydı oluşturun");
        adim3.Controls.Add(new OndaLabel { Text = "Her şey hazır. Bitir'e basın.", Location = new Point(24, 20), AutoSize = true });
        wizard.Steps.Add(adim1);
        wizard.Steps.Add(adim2);
        wizard.Steps.Add(adim3);
        stage.Controls.Add(wizard);
        return wizard;
    }

    [Senaryo("Adım doğrulama", "Step.Validate false dönerse İleri çalışmaz; doğrulama sonuçları alanlarda gösterilir.")]
    void Validate()
    {
        C.Steps[0].Validate = () => _unvan.ValidateInput();
        C.Back();
        OndaToast.Success("Ünvanı boş bırakıp İleri'ye basın.");
    }

    [Senaryo("Bitir metni ve İptal", "FinishText son düğmenin yazısını, ShowCancel İptal düğmesini belirler.")]
    void Texts()
    {
        C.FinishText = "Kaydı oluştur";
        C.ShowCancel = true;
    }

    [Senaryo("Bitti ve İptal olayları", "Finished son adımda Bitir'e basılınca, Cancelled İptal'e basılınca gelir.")]
    void FinishEvents()
    {
        C.ShowCancel = true;
        C.Finished += (s, e) => OndaToast.Success("Cari kaydı oluşturuldu.");
        C.Cancelled += (s, e) => OndaToast.Warning("Sihirbaz iptal edildi.");
        OndaToast.Success("Adımları ilerleyip Bitir'e basın.");
    }

    [Senaryo("Adım değişince", "StepChanged her geçişte yeni adımı bildirir (ilerleme göstergesi güncellemek için).")]
    void StepChanged()
    {
        C.StepChanged += (s, e) => OndaToast.Info(C.CurrentStep?.Title ?? "", $"{C.CurrentIndex + 1}. adım");
        OndaToast.Success("İleri'ye basın.");
    }

    [Senaryo("Kodla ilerle", "Next, Back ve Finish düğmelere basılmış gibi çalışır; doğrulama başarısızsa false döner.")]
    void Navigate()
    {
        if (!C.Next()) OndaToast.Warning("Bu adım tamamlanmadan ilerlenemez.");
    }
}
