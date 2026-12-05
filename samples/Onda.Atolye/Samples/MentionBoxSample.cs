namespace Onda.Atolye.Samples;

sealed class MentionBoxSample : Sample<OndaMentionBox>
{
    public override string Title => "Anma kutusu";
    public override string Group => "Giriş alanları";
    public override string Summary => "Yorum yazarken @ ile kişi, # ile kayıt etiketlemeyi sağlayan çok satırlı kutu. Etiketler çip olur; not ve yorum akışlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Placeholder", "Required", "MaxLength", "ShowCounter", "ShowSendButton", "SendText" };

    protected override OndaMentionBox Create(OndaPanel stage)
    {
        var box = new OndaMentionBox
        {
            Placeholder = "Yorum yazın; kişi için @, sipariş için # yazın",
            Location = new Point(24, 24),
            Width = 560,
            Height = 120,
        };
        box.AddSource('@', new[]
        {
            new OndaMentionItem("u12", "Ayşe Demir", "Satış müdürü"),
            new OndaMentionItem("u17", "Mehmet Aydın", "Finans"),
            new OndaMentionItem("u21", "İbrahim Kaya", "Depo sorumlusu"),
        });
        box.AddSource('#', new[]
        {
            new OndaMentionItem("SS-1187", "SS-2026-1187", "Satış siparişi"),
            new OndaMentionItem("FTR-4218", "FTR-2026-4218", "Fatura"),
        });
        stage.Controls.Add(box);
        return box;
    }

    [Senaryo("Metni ve etiketleri oku", "PlainText düz yazıyı, Mentions etiketlenen kayıtları, ToMarkup ise saklamaya uygun biçimi verir.")]
    void ReadValue()
    {
        C.FromMarkup("@[Ayşe Demir](u:u12) ve @[Mehmet Aydın](u:u17), #[SS-2026-1187](r:SS-1187) siparişine bakın.");
        OndaToast.Info($"{C.Mentions.Count} etiket: {C.PlainText}", "Değer");
    }

    [Senaryo("Gönderilince", "Submit olayı Ctrl+Enter ya da Gönder düğmesiyle tetiklenir; e.Mentions kimlerin etiketlendiğini verir.")]
    void SubmitEvent()
    {
        C.Submit += (s, e) =>
        {
            OndaToast.Success($"{e.Mentions.Count} kişi/kayıt etiketlendi", "Gönderildi");
            C.Clear();
        };
        OndaToast.Success("Şimdi bir şeyler yazıp Ctrl+Enter'a basın.");
    }

    [Senaryo("Etiket eklenince", "MentionAdded her çip eklendiğinde tetiklenir; bildirim göndermek için uygundur.")]
    void MentionAddedEvent()
    {
        C.MentionAdded += (s, e) => OndaToast.Info(e.Mention.Text, "Etiketlendi");
        OndaToast.Success("Şimdi @ yazıp bir kişi seçin.");
    }

    [Senaryo("Zorunlu alan ve hata", "Required boş gönderimi engeller; SetError kendi mesajınızı gösterir.")]
    void RequiredAndError()
    {
        C.Clear();
        C.Required = true;
        C.ValidateInput();
    }

    [Senaryo("Sayaç ve sınır", "MaxLength ve ShowCounter kalan karakteri gösterir.")]
    void CounterAndLimit()
    {
        C.MaxLength = 280;
        C.ShowCounter = true;
    }

    [Senaryo("Görünüm seçenekleri", "ShowSendButton ve SendText gönder düğmesini ayarlar; ReadOnly yalnız gösterir.")]
    void LookOptions()
    {
        C.ShowSendButton = true;
        C.SendText = "Yorum ekle";
    }
}
