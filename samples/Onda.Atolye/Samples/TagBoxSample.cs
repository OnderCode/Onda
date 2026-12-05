namespace Onda.Atolye.Samples;

sealed class TagBoxSample : Sample<OndaTagBox>
{
    public override string Title => "Etiket kutusu";
    public override string Group => "Giriş alanları";
    public override string Summary => "Yazılan ya da önerilerden seçilen değerleri çip olarak biriktiren kutu. Etiket, alıcı e-postası ve anahtar sözcük girişlerinde kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Tags", "Placeholder", "AllowCustom", "MaxTags", "AutoColor", "AllowReorder", "ReadOnly" };

    protected override OndaTagBox Create(OndaPanel stage)
    {
        var tags = new OndaTagBox
        {
            Placeholder = "Etiket yazıp Enter'a basın",
            Location = new Point(24, 24),
            Width = 520,
        };
        tags.AddSuggestions(new[] { "Acil", "Müşteri", "Fatura", "İade", "Teklif", "Sevkiyat" });
        tags.SetTags(new[] { "Müşteri", "Fatura" });
        stage.Controls.Add(tags);
        return tags;
    }

    [Senaryo("Etiketleri oku ve yaz", "Tags metin listesi verir; SetTags hepsini değiştirir, AddTag ve RemoveTag tek tek işler.")]
    void ReadWrite()
    {
        C.SetTags(new[] { "Acil", "Teklif" });
        C.AddTag("İade");
        OndaToast.Info(string.Join(", ", C.Tags), "Etiketler");
    }

    [Senaryo("Etiketler değişince", "TagsChanged ekleme, silme ve sıra değişiminde tetiklenir.")]
    void TagsChangedEvent()
    {
        C.TagsChanged += (s, e) => OndaToast.Info($"{C.Tags.Count} etiket: {string.Join(", ", C.Tags)}", "Değişti");
        OndaToast.Success("Şimdi bir etiket ekleyin ya da silin.");
    }

    [Senaryo("Doğrulama: e-posta", "TagValidator false dönerse çip hatalı görünür; HasInvalidTags toplu kontrol içindir.")]
    void ValidateTags()
    {
        C.ClearTags();
        C.Placeholder = "E-posta adresleri";
        C.TagValidator = OndaRules.Email;
        C.SetTags(new[] { "ayse@ornek.com", "hatali-adres" });
        OndaToast.Info(C.HasInvalidTags ? "Geçersiz adres var" : "Hepsi geçerli", "Kontrol");
    }

    [Senaryo("Yalnız öneriler ve sınır", "AllowCustom = false listede olmayan yazıyı reddeder; MaxTags çip sayısını sınırlar.")]
    void OnlySuggestions()
    {
        C.ClearTags();
        C.AllowCustom = false;
        C.MaxTags = 3;
        C.Placeholder = "Listeden seçin (en çok 3)";
    }

    [Senaryo("Renkli ve sıralanabilir", "AutoColor her çipe renk verir; AllowReorder çipleri sürükleyerek sıralatır.")]
    void ColorAndReorder()
    {
        C.AutoColor = true;
        C.AllowReorder = true;
        C.SetTags(new[] { "Acil", "Müşteri", "Fatura", "Sevkiyat" });
    }

    [Senaryo("Salt okunur", "ReadOnly çipleri gösterir ama düzenlenmesine izin vermez.")]
    void ReadOnlyTags()
    {
        C.ReadOnly = true;
    }
}
