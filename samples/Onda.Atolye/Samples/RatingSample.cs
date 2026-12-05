namespace Onda.Atolye.Samples;

sealed class RatingSample : Sample<OndaRating>
{
    public override string Title => "Puanlama";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Yıldızla puan alma ve gösterme. Müşteri değerlendirmesi, ürün puanı ve memnuniyet anketlerinde kullanılır; salt okunur kipte ortalama gösterir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Value", "MaxStars", "AllowHalf", "ReadOnly", "ShowValue", "StarSize" };

    protected override OndaRating Create(OndaPanel stage)
    {
        var rating = new OndaRating { Value = 3, Location = new Point(24, 24) };
        stage.Controls.Add(rating);
        return rating;
    }

    [Senaryo("Puanı oku ve ata", "Value yıldız sayısını verir; atanınca yıldızlar dolar.")]
    void ReadAndSet()
    {
        C.Value = 4;
        OndaToast.Info($"{C.Value} yıldız", "Puan");
    }

    [Senaryo("Yarım yıldız", "AllowHalf açıkken 3,5 gibi değerler seçilebilir.")]
    void Half()
    {
        C.AllowHalf = true;
        C.Value = 3.5f;
    }

    [Senaryo("Değeri göster", "ShowValue yıldızların yanına sayıyı, MaxStars yıldız adedini ayarlar.")]
    void ShowNumber()
    {
        C.MaxStars = 10;
        C.ShowValue = true;
        C.Value = 7;
    }

    [Senaryo("Salt okunur ortalama", "ReadOnly seçtirmez; bir ürünün ortalama puanını göstermek için uygundur.")]
    void AverageView()
    {
        C.AllowHalf = true;
        C.Value = 4.5f;
        C.ReadOnly = true;
        C.ShowValue = true;
    }

    [Senaryo("Büyük yıldızlar, silinebilir", "StarSize boyutu büyütür; AllowClear aynı yıldıza tekrar tıklayınca puanı sıfırlar.")]
    void BigClearable()
    {
        C.StarSize = 40;
        C.AllowClear = true;
    }

    [Senaryo("Puan değişimini dinle", "ValueChanged kullanıcı yıldıza tıkladığında çalışır.")]
    void HandleChange()
    {
        C.ValueChanged += (s, e) => OndaToast.Info($"{C.Value} yıldız verildi");
        OndaToast.Success("Şimdi bir yıldıza tıklayın.");
    }
}
