namespace Onda.Atolye.Samples;

sealed class SplitButtonSample : Sample<OndaSplitButton>
{
    public override string Title => "Bölünmüş düğme";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Ana eylemi olan düğme ile yanında açılan alternatif eylem menüsü. \"Kaydet\" ile \"Farklı kaydet / Dışa aktar\" gibi ilişkili işleri tek yerde toplar.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Kind", "RememberLast", "MoreText" };

    protected override OndaSplitButton Create(OndaPanel stage)
    {
        var split = new OndaSplitButton { Text = "Dışa aktar", Location = new Point(24, 24), Width = 180 };
        split.AddItem("Excel olarak", "");
        split.AddItem("PDF olarak", "");
        split.AddItem("CSV olarak", "");
        stage.Controls.Add(split);
        return split;
    }

    [Senaryo("Menüye eylem ekle", "AddItem metin, ikon ve tıklanınca çalışacak kodu alır.")]
    void AddMenuItem()
    {
        C.AddItem("E-postayla gönder", "", () => OndaToast.Success("E-posta hazırlanıyor"));
    }

    [Senaryo("Ayırıcı ekle", "AddSeparator menüdeki eylemleri gruplar.")]
    void AddSeparator()
    {
        C.AddSeparator();
        C.AddItem("Yazdır", "", () => OndaToast.Info("Yazdırma açılıyor"));
    }

    [Senaryo("Ana düğmeyi dinle", "ButtonClick yalnız sol (ana) bölüme tıklanınca gelir.")]
    void HandleButtonClick()
    {
        C.ButtonClick += (s, e) => OndaToast.Info("Ana eylem: varsayılan dışa aktarma");
        OndaToast.Success("Şimdi düğmenin sol bölümüne tıklayın.");
    }

    [Senaryo("Menü seçimini dinle", "ItemClick hangi öğenin seçildiğini bildirir; Text ile öğe adı okunur.")]
    void HandleItemClick()
    {
        C.ItemClick += (s, e) => OndaToast.Info($"Seçilen: {e.Item.Text}");
        OndaToast.Success("Şimdi oka basıp bir öğe seçin.");
    }

    [Senaryo("Son seçimi hatırla", "RememberLast açıkken ana düğme en son seçilen eylemi tekrar eder ve adını gösterir.")]
    void Remember()
    {
        C.RememberLast = true;
        C.ShowMenu();
    }
}
