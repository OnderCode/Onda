namespace Onda.Atolye.Samples;

sealed class StatusFlowSample : Sample<OndaStatusFlow>
{
    public override string Title => "Durum akışı";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Bir kaydın süreçteki yerini adımlarla gösterir (Teklif → Onay → Sevk → Fatura → Kapandı). Tamamlanan adımlar dolar, süren adım vurgulanır; dar alanda dikey olur.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Steps", "CurrentIndex", "Orientation", "AllowStepClick", "MinStepWidth" };

    protected override OndaStatusFlow Create(OndaPanel stage)
    {
        var flow = new OndaStatusFlow { Location = new Point(24, 40), Size = new Size(900, 90) };
        flow.AddStep("Teklif", "3 Ara · Ayşe K.", "", OndaStepState.Done);
        flow.AddStep("Onay", "5 Ara · Mehmet D.", "", OndaStepState.Done);
        flow.AddStep("Sevk", "", "", OndaStepState.Current);
        flow.AddStep("Fatura", "", "");
        flow.AddStep("Kapandı", "", "");
        stage.Controls.Add(flow);
        return flow;
    }

    [Senaryo("Adımı ilerlet", "Advance süren adımı tamamlayıp sıradakini başlatır; akış bitmişse false döner.")]
    void Advance()
    {
        if (!C.Advance()) OndaToast.Info("Akış tamamlandı.");
    }

    [Senaryo("Geri al ve hata ver", "GoBack bir adım geri alır; Fail süren adımı hatalı (kırmızı) işaretler.")]
    void BackAndFail()
    {
        if (!C.Fail()) C.GoBack();
    }

    [Senaryo("Sıfırla", "Reset bütün adımları bekleyen durumuna döndürür.")]
    void Reset() => C.Reset();

    [Senaryo("Adım ekle", "AddStep(metin, alt yazı, ikon, durum) yeni adım ekler; OndaStepState.Skipped atlanan adımı gösterir.")]
    void AddStep() => C.AddStep("Tahsilat", "Atlandı", "", OndaStepState.Skipped);

    [Senaryo("Adıma tıklama", "AllowStepClick adımları tıklanabilir yapar; StepClick adım ve sırasını bildirir.")]
    void StepClick()
    {
        C.AllowStepClick = true;
        C.StepClick += (s, e) => OndaToast.Info($"{e.Index + 1}. adım: {e.Step.Text} ({e.Step.State})");
        OndaToast.Success("Bir adıma tıklayın.");
    }

    [Senaryo("Dikey görünüm", "Orientation Vertical adımları alt alta dizer; Auto, alan daralınca kendiliğinden dikeye geçer.")]
    void Vertical()
    {
        C.Orientation = OndaFlowOrientation.Vertical;
        C.Size = new Size(320, 300);
    }
}
