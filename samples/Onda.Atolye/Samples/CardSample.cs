namespace Onda.Atolye.Samples;

sealed class CardSample : Sample<OndaCard>
{
    public override string Title => "Kart";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Başlıklı, gölgeli, yuvarlak köşeli içerik kutusu. İçeriği gruplamak ve ekranı bölümlere ayırmak için kullanılır; tıklanabilir kart olarak da çalışır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "Icon", "Clickable", "Hoverable", "ContentTop" };

    protected override OndaCard Create(OndaPanel stage)
    {
        var card = new OndaCard { Title = "Müşteri özeti", Icon = "", Location = new Point(24, 24), Size = new Size(420, 200) };
        card.Controls.Add(new OndaLabel { Text = "Açık bakiye: 184.250,00 ₺", Location = new Point(20, card.ContentTop + 12), AutoSize = true });
        stage.Controls.Add(card);
        return card;
    }

    [Senaryo("Başlık ve ikon", "Title ve Icon kartın üst şeridini belirler; boş bırakılırsa başlıksız kart olur.")]
    void TitleAndIcon()
    {
        C.Title = "Sipariş özeti";
        C.Icon = "";
    }

    [Senaryo("Başlıksız kart", "Title boşsa içerik kartın en üstünden başlar; içeriği ContentTop'a göre konumlayın.")]
    void NoTitle()
    {
        C.Title = "";
        C.Icon = "";
    }

    [Senaryo("Tıklanabilir kart", "Clickable kartı düğme gibi yapar (el imleci, odak, Enter); Click olayıyla bağlanır.")]
    void Clickable()
    {
        C.Clickable = true;
        C.Click += (s, e) => OndaToast.Info("Kart tıklandı: ayrıntı sayfası açılacak.");
        OndaToast.Success("Karta tıklayın.");
    }

    [Senaryo("Üstüne gelince yüksel", "Hoverable fare üstüne gelince kartı hafifçe vurgular.")]
    void Hoverable() => C.Hoverable = true;

    [Senaryo("İçine kontrol koy", "Kart bir kapsayıcıdır: Controls.Add ile alan, düğme ya da başka bileşen eklenir.")]
    void AddContent()
    {
        var kaydet = new OndaButton { Text = "Kaydet", Width = 110, Location = new Point(20, C.ContentTop + 56) };
        kaydet.Click += (s, e) => OndaToast.Success("Kaydedildi.");
        C.Controls.Add(kaydet);
    }
}
