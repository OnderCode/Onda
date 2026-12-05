namespace Onda.Atolye.Samples;

sealed class EmptyStateSample : Sample<OndaEmptyState>
{
    public override string Title => "Boş durum";
    public override string Group => "Yapı taşları";
    public override string Summary => "Liste ya da sayfa boşken gösterilen açıklayıcı ekran: ikon, başlık, açıklama ve en çok iki eylem düğmesi. Kullanıcıya sıradaki adımı söyler.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Icon", "Title", "Description", "PrimaryText", "SecondaryText", "ShowBorder" };

    protected override OndaEmptyState Create(OndaPanel stage)
    {
        var empty = new OndaEmptyState
        {
            Dock = DockStyle.Fill,
            Icon = "",
            Title = "Henüz fatura yok",
            Description = "İlk faturanızı oluşturarak başlayın.",
        };
        stage.Controls.Add(empty);
        return empty;
    }

    [Senaryo("Birincil eylem", "PrimaryText ve PrimaryIcon ile düğme eklenir; PrimaryClick olayı çalışır.")]
    void PrimaryAction()
    {
        C.PrimaryText = "Fatura oluştur";
        C.PrimaryIcon = "";
        C.PrimaryClick += (s, e) => OndaToast.Success("Fatura sihirbazı açılacak");
    }

    [Senaryo("İkinci eylem", "SecondaryText ikinci, daha sönük bir bağlantı düğmesi ekler.")]
    void SecondaryAction()
    {
        C.PrimaryText = "İçe aktar";
        C.SecondaryText = "Yardım al";
        C.SecondaryClick += (s, e) => OndaToast.Info("Yardım sayfası açılacak");
    }

    [Senaryo("Arama sonucu yok", "Aynı bileşen filtre sonucu boşken farklı ikon ve metinle kullanılır.")]
    void NoResults()
    {
        C.Icon = "";
        C.Title = "Sonuç bulunamadı";
        C.Description = "Arama sözcüğünü değiştirmeyi ya da filtreleri temizlemeyi deneyin.";
        C.PrimaryText = "Filtreleri temizle";
    }

    [Senaryo("Çerçeveli", "ShowBorder kutuyu kesik çizgili çerçeveyle sarar; bırakma alanı gibi görünür.")]
    void Bordered() => C.ShowBorder = true;

    [Senaryo("Hata durumu", "Bağlantı koparsa boş ekran yeniden deneme düğmesiyle hata ekranına dönüşür.")]
    void ErrorState()
    {
        C.Icon = "";
        C.Title = "Veriler yüklenemedi";
        C.Description = "Sunucuya ulaşılamadı. Bağlantınızı kontrol edip tekrar deneyin.";
        C.PrimaryText = "Tekrar dene";
    }
}
