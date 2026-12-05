namespace Onda.Atolye.Samples;

sealed class ToastSample : ActionSample
{
    public override string Title => "Bildirim (toast)";
    public override string Group => "Geri bildirim";
    public override string Summary => "Ekranın köşesinde kayarak gelen, kendiliğinden kapanan kısa bildirimler. Kaydetme, silme gibi işlemlerin sonucunu kullanıcıyı durdurmadan bildirir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaToast);

    [Senaryo("Başarılı", "İşlem tamamlandığında yeşil bildirim.")]
    void Success() => OndaToast.Success("Fatura kaydedildi.");

    [Senaryo("Hata", "Kullanıcının düzeltmesi gereken bir durum.")]
    void Error() => OndaToast.Error("Bağlantı kurulamadı. Lütfen tekrar deneyin.", "Sunucu hatası");

    [Senaryo("Bilgi, başlıklı", "Başlık ve uzun süre: durationMs milisaniye cinsinden.")]
    void InfoLong() => OndaToast.Show("Yeni sürüm indirildi, uygulama kapanınca kurulacak.", OndaMessageKind.Info, "Güncelleme", 6000);

    [Senaryo("Geri al düğmeli", "Silme gibi işlemlerde kullanıcıya birkaç saniye geri alma şansı verir.")]
    void Undo() => OndaToast.Undo("3 kayıt silindi.", () => OndaToast.Success("Kayıtlar geri getirildi."));

    [Senaryo("Hepsini kapat")]
    void DismissAll() => OndaToast.DismissAll();
}
