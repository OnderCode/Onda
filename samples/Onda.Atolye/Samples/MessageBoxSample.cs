namespace Onda.Atolye.Samples;

sealed class MessageBoxSample : ActionSample
{
    OndaPanel? _stage;

    public override string Title => "Mesaj kutusu";
    public override string Group => "Geri bildirim";
    public override string Summary => "Temalı, sahibini karartan modal mesaj kutusu. Bilgi, uyarı, hata ve onay sorusu için MessageBox yerine kullanılır; sonuç DialogResult ya da bool olarak okunur.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaMessageBox);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("Bilgi ve başarı", "Info ve Success: tek düğmeli, sonuç beklemeyen iletiler.")]
    void InfoSuccess()
    {
        var form = _stage!.FindForm();
        OndaMessageBox.Info(form, "Yedekleme saat 02:00'de başlayacak.", "Planlandı");
        OndaMessageBox.Success(form, "Fatura kaydedildi.");
    }

    [Senaryo("Uyarı ve hata", "Warning ve Error: başlık verilmezse türe göre varsayılan başlık kullanılır.")]
    void WarnError()
    {
        var form = _stage!.FindForm();
        OndaMessageBox.Warning(form, "Disk alanı %90 doldu.");
        OndaMessageBox.Error(form, "Sunucuya bağlanılamadı.\nAğ ayarlarınızı kontrol edin.");
    }

    [Senaryo("Onay sorusu (Evet/Hayır)", "Ask: kullanıcı Evet derse true döner.")]
    void Ask()
    {
        if (OndaMessageBox.Ask(_stage!.FindForm(), "3 kayıt silinecek. Devam edilsin mi?", "Silme onayı"))
            OndaToast.Success("Kayıtlar silindi.");
        else
            OndaToast.Info("Vazgeçildi.");
    }

    [Senaryo("Üç düğmeli sonuç", "Show ile MessageBoxButtons seçilir; dönen DialogResult okunur.")]
    void ThreeButtons()
    {
        var result = OndaMessageBox.Show(_stage!.FindForm(), "Değişiklikleri kaydetmeden kapatmak üzeresiniz.",
            "Kaydedilmemiş değişiklik", OndaMessageKind.Warning, MessageBoxButtons.YesNoCancel);
        OndaToast.Info("Seçiminiz: " + result);
    }

    [Senaryo("Soru türü ve Tamam/İptal", "OndaMessageKind.Question ve OKCancel birleşimi.")]
    void Question()
    {
        var result = OndaMessageBox.Show(_stage!.FindForm(), "Veriler dışa aktarılacak.", "Dışa aktar",
            OndaMessageKind.Question, MessageBoxButtons.OKCancel);
        OndaToast.Info(result == DialogResult.OK ? "Aktarılıyor…" : "İptal edildi.");
    }

    [Senaryo("Sahibi karartmayı kapat", "DimOwner = false ise arka pencere kararmaz. Uygulama genelinde bir kez ayarlanır.")]
    void NoDim()
    {
        var old = OndaMessageBox.DimOwner;
        OndaMessageBox.DimOwner = false;
        OndaMessageBox.Info(_stage!.FindForm(), "Arka plan kararmadı.");
        OndaMessageBox.DimOwner = old;
    }
}
