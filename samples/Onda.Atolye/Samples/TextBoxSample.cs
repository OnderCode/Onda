namespace Onda.Atolye.Samples;

sealed class TextBoxSample : Sample<OndaTextBox>
{
    public override string Title => "Metin kutusu";
    public override string Group => "Giriş alanları";
    public override string Summary => "Etiketli, yardım metinli ve doğrulamalı giriş kutusu. T.C. kimlik no, IBAN, e-posta, tutar ve parola türleri, çok satır ve maske desteği vardır; formların temel yapı taşıdır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "Kind", "Required", "HelperText", "Placeholder", "Mask", "ShowClearButton" };

    protected override OndaTextBox Create(OndaPanel stage)
    {
        var box = new OndaTextBox
        {
            Label = "Ad soyad",
            Placeholder = "Adınızı yazın",
            HelperText = "Kimlikte yazdığı gibi",
            Location = new Point(24, 24),
            Width = 320,
        };
        stage.Controls.Add(box);
        return box;
    }

    [Senaryo("Değeri oku ve yaz", "Text ile değer okunur ve atanır; CleanText biçim karakterlerinden arınmış halini verir.")]
    void ReadWrite()
    {
        C.Text = "Ayşe Demir";
        OndaToast.Info($"Text: \"{C.Text}\"", "Değer");
    }

    [Senaryo("Metin değişince", "TextChanged her tuşta tetiklenir; canlı arama ve önizleme için kullanılır.")]
    void TextChangedEvent()
    {
        C.TextChanged += (s, e) => OndaToast.Info($"{C.Text.Length} karakter", "Değişti");
        OndaToast.Success("Şimdi kutuya bir şeyler yazın.");
    }

    [Senaryo("Giriş türü: T.C. kimlik no", "Kind = Tckn rakam dışını engeller, 11 hane ve sağlama toplamını kontrol eder; hata kutudan çıkınca görünür.")]
    void KindTckn()
    {
        C.Kind = OndaInputKind.Tckn;
        C.Label = "T.C. kimlik no";
        C.Placeholder = "11 haneli numara";
        C.HelperText = "Yanlış bir numara yazıp kutudan çıkın";
        C.Text = "";
    }

    [Senaryo("Giriş türü: tutar", "Kind = Money binlik ayracı ve iki ondalık ekler; Number değeri decimal olarak verir.")]
    void KindMoney()
    {
        C.Kind = OndaInputKind.Money;
        C.Label = "Tutar";
        C.Placeholder = "0,00";
        C.HelperText = "";
        C.Number = 125000.5m;
        OndaToast.Info($"Number: {C.Number}", "Sayısal değer");
    }

    [Senaryo("Zorunlu alan ve hata gösterme", "Required işaret koyar; ValidateInput boşsa hata yazar, SetError ile kendi mesajınız gösterilir.")]
    void RequiredAndError()
    {
        C.Kind = OndaInputKind.Text;
        C.Label = "Ad soyad";
        C.Required = true;
        C.Text = "";
        C.ValidateInput();
    }

    [Senaryo("Özel doğrulama", "ValidateValue olayında e.Error doldurulursa kutu hata durumuna geçer.")]
    void CustomValidation()
    {
        C.Kind = OndaInputKind.Text;
        C.Label = "Kullanıcı adı";
        C.HelperText = "Boşluk içeremez";
        C.ValidateValue += (s, e) =>
        {
            if (e.Value.Contains(' ')) e.Error = "Kullanıcı adında boşluk olamaz.";
        };
        OndaToast.Success("Boşluklu bir ad yazıp kutudan çıkın.");
    }

    [Senaryo("Çok satır ve sayaç", "Multiline, MinLines ve ShowCounter uzun notlar içindir; MaxLength sayaçla birlikte sınırı gösterir.")]
    void MultilineBox()
    {
        C.Kind = OndaInputKind.Text;
        C.Label = "Açıklama";
        C.Multiline = true;
        C.MinLines = 4;
        C.MaxLength = 200;
        C.ShowCounter = true;
    }

    [Senaryo("Maske ve görünüm", "Mask yazarken biçim uygular (L harf, 0 rakam); ShowClearButton ve Icon görünümü zenginleştirir.")]
    void MaskAndLook()
    {
        C.Multiline = false;
        C.Label = "Fatura no";
        C.Mask = "LLL-0000000";
        C.Placeholder = "ABC-1234567";
        C.Icon = "";
        C.ShowClearButton = true;
    }
}
