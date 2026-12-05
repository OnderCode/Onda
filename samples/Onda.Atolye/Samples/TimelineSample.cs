namespace Onda.Atolye.Samples;

sealed class TimelineSample : Sample<OndaTimeline>
{
    public override string Title => "Zaman çizgisi";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Bir kaydın geçmişini günlere ayrılmış, renkli işaretli bir etkinlik akışı olarak gösterir (onaylandı, ödendi, hatırlatıldı…). Fatura ve sipariş detay ekranlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Items", "NewestFirst", "ShowUser", "MaxDescriptionLines", "AnimateNewItems" };

    protected override OndaTimeline Create(OndaPanel stage)
    {
        var now = DateTime.Now;
        var timeline = new OndaTimeline { Dock = DockStyle.Fill };
        timeline.Items.Add(new OndaTimelineItem(now.AddDays(-3), "Fatura oluşturuldu", "Satış siparişinden otomatik üretildi.", OndaTimelineKind.Info, "Sistem"));
        timeline.Items.Add(new OndaTimelineItem(now.AddDays(-1), "Onaylandı", "Vade koşulları gözden geçirildi.", OndaTimelineKind.Success, "Mehmet Demir"));
        timeline.Items.Add(new OndaTimelineItem(now.AddHours(-2), "Kısmi ödeme alındı", "92.125,00 ₺ havale ile tahsil edildi.", OndaTimelineKind.Success, "Banka mutabakatı"));
        timeline.Items.Add(new OndaTimelineItem(now.AddMinutes(-25), "Vade hatırlatması", "Kalan bakiye için e-posta gönderildi.", OndaTimelineKind.Warning, "Sistem"));
        stage.Controls.Add(timeline);
        return timeline;
    }

    [Senaryo("Etkinlik ekle", "Items.Add(new OndaTimelineItem(zaman, başlık, açıklama, tür, kullanıcı)) listeye ekler; yeni öğe kayarak belirir.")]
    void AddItem()
    {
        C.Items.Add(new OndaTimelineItem(DateTime.Now, "Not eklendi", "Müşteri ayın 25'inde aranacak.", OndaTimelineKind.Neutral, "Ayşe Kaya"));
        C.ScrollToTop();
    }

    [Senaryo("Etkinlik türleri", "OndaTimelineKind: Info, Success, Warning, Danger, Neutral işaretin rengini belirler.")]
    void Kinds()
    {
        var now = DateTime.Now;
        C.Items.Add(new OndaTimelineItem(now.AddMinutes(-10), "İade talebi", "Hasarlı teslimat bildirildi.", OndaTimelineKind.Danger, "Elif Yıldız"));
        C.Items.Add(new OndaTimelineItem(now.AddMinutes(-5), "Belge görüntülendi", "", OndaTimelineKind.Neutral));
        C.ScrollToTop();
    }

    [Senaryo("Sıralama yönü", "NewestFirst true ise en yeni etkinlik üstte görünür.")]
    void Order() => C.NewestFirst = !C.NewestFirst;

    [Senaryo("Kullanıcı adını gizle", "ShowUser etkinliği yapan kişinin adını gösterir ya da gizler.")]
    void ShowUser() => C.ShowUser = !C.ShowUser;

    [Senaryo("Tıklamayı dinle", "ItemClick tıklanan etkinliği verir; Tag'e kaydın kimliğini koyup ayrıntı açılabilir.")]
    void ItemClick()
    {
        C.ItemClick += (s, e) => OndaToast.Info(e.Item.Description, e.Item.Title);
        OndaToast.Success("Bir etkinliğe tıklayın.");
    }

    [Senaryo("Uzun açıklamayı kısalt", "MaxDescriptionLines uzun açıklamaları keser; \"Devamı\" ile açılır (ToggleExpanded).")]
    void LongText()
    {
        C.MaxDescriptionLines = 1;
        C.Items.Add(new OndaTimelineItem(DateTime.Now, "Uzun not", "Müşteri teslimat tarihinin ertelenmesini, ödemenin ise teslimattan sonra iki parça halinde yapılmasını talep etti; finans onayı bekleniyor.", OndaTimelineKind.Info, "Can Aksoy"));
        C.ScrollToTop();
    }
}
