namespace Onda.Atolye.Samples;

sealed class TourSample : ActionSample
{
    OndaPanel? _stage;
    OndaButton _new = null!, _search = null!, _settings = null!;
    OndaTextBox _name = null!;

    public override string Title => "Ürün turu";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Ekranı karartıp kontrolleri sırayla vurgulayan, balonla anlatan tur. İlk kullanımda yeni özellikleri tanıtmak için kullanılır.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaTour);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        _new = new OndaButton { Text = "Yeni kayıt", Kind = OndaButtonKind.Primary, Width = 130, Location = new Point(24, 24) };
        _search = new OndaButton { Text = "Ara", Kind = OndaButtonKind.Soft, Width = 100, Location = new Point(174, 24) };
        _settings = new OndaButton { Text = "Ayarlar", Kind = OndaButtonKind.Secondary, Width = 110, Location = new Point(294, 24) };
        _name = new OndaTextBox { Label = "Müşteri adı", Width = 300, Location = new Point(24, 90) };
        stage.Controls.AddRange(new Control[] { _new, _search, _settings, _name });
    }

    [Senaryo("Üç adımlı tur", "Steps listesine OndaTourStep (hedef kontrol, başlık, metin) eklenir; Start(form) başlatır.")]
    void Basic()
    {
        var tour = new OndaTour();
        tour.Steps.Add(new OndaTourStep(_new, "Yeni kayıt", "Buradan müşteri ya da fatura oluşturursunuz."));
        tour.Steps.Add(new OndaTourStep(_search, "Arama", "Kayıtlar arasında hızlıca arayın."));
        tour.Steps.Add(new OndaTourStep(_settings, "Ayarlar", "Tema ve bildirim tercihleri burada."));
        tour.Start(_stage!.FindForm()!);
    }

    [Senaryo("Balon yönü ve boşluk", "Placement ile balonun yeri, Padding ile vurgunun kontrolden uzaklığı seçilir.")]
    void Placement()
    {
        var tour = new OndaTour();
        tour.Steps.Add(new OndaTourStep(_name, "Müşteri adı", "Balon sağda görünür.", OndaTourPlacement.Right) { Padding = 10 });
        tour.Steps.Add(new OndaTourStep(_new, "Yeni kayıt", "Balon altta görünür.", OndaTourPlacement.Bottom));
        tour.Start(_stage!.FindForm()!);
    }

    [Senaryo("Düğme metinleri", "NextText, BackText, SkipText ve FinishText Türkçe etiketleri değiştirir; ShowProgress ilerlemeyi gösterir.")]
    void Texts()
    {
        var tour = new OndaTour { NextText = "İleri", BackText = "Geri", SkipText = "Atla", FinishText = "Bitir", ShowProgress = true };
        tour.Steps.Add(new OndaTourStep(_new, "Başlangıç", "Turu istediğiniz zaman atlayabilirsiniz."));
        tour.Steps.Add(new OndaTourStep(_search, "Son adım", "Bitir'e basın."));
        tour.Start(_stage!.FindForm()!);
    }

    [Senaryo("Hedefle etkileşim", "AllowTargetInteraction = true: vurgulanan kontrole tur sürerken tıklanabilir.")]
    void Interact()
    {
        _new.Click -= NewClick;
        _new.Click += NewClick;
        var tour = new OndaTour { AllowTargetInteraction = true };
        tour.Steps.Add(new OndaTourStep(_new, "Deneyin", "Düğmeye tıklayın, tur devam eder."));
        tour.Steps.Add(new OndaTourStep(_name, "Yazın", "Bir ad yazın."));
        tour.Start(_stage!.FindForm()!);

        static void NewClick(object? s, EventArgs e) => OndaToast.Success("Düğmeye tıklandı");
    }

    [Senaryo("Bitiş olayı", "Finished: tamamlandı mı, atlandı mı bilgisini verir.")]
    void Finished()
    {
        var tour = new OndaTour();
        tour.Steps.Add(new OndaTourStep(_new, "Birinci", "Atla ya da bitir."));
        tour.Steps.Add(new OndaTourStep(_search, "İkinci", "Son adım."));
        tour.Finished += (_, e) => OndaToast.Info(e.Completed ? "Tur tamamlandı" : "Tur atlandı");
        tour.Start(_stage!.FindForm()!);
    }

    [Senaryo("Yalnız bir kez göster", "ShowOnce(form, anahtar) turu bir kullanıcıya bir kez gösterir; Reset(anahtar) tekrar açar.")]
    void Once()
    {
        OndaTour.Reset("atolye-tur");
        var tour = new OndaTour();
        tour.Steps.Add(new OndaTourStep(_new, "Hoş geldiniz", "Bu tur yalnız ilk açılışta görünür."));
        tour.ShowOnce(_stage!.FindForm()!, "atolye-tur");
    }
}
