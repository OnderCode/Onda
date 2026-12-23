namespace Onda.Atolye.Samples;

sealed class PageSample : Sample<OndaPage>
{
    public override string Title => "Sayfa";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Başlık, sağ üst düğmeler ve içerik alanı hazır sayfa. Veri LoadAsync içinde yüklenir; yükleniyor, boş ve hata görünümleri kendiliğinden gelir, üst üste yenilemeler karışmaz.";
    public override string Icon => "\uE7C3";
    public override string[] KeyProperties => new[] { "Title", "Subtitle", "ShowHeader", "ContentMargin", "RefreshOnShow" };

    protected override OndaPage Create(OndaPanel stage)
    {
        var page = new OrdersPage { Title = "Siparişler", Subtitle = "3 kayıt" };
        stage.Controls.Add(page);
        _ = page.ReloadAsync();
        return page;
    }

    /// <summary>Kendi sayfanız: OndaPage'den türetin, veriyi LoadAsync içinde yükleyin.</summary>
    sealed class OrdersPage : OndaPage
    {
        public Func<CancellationToken, Task> Load = _ => Task.CompletedTask;
        public OrdersPage() => Content.Controls.Add(new OndaLabel { Text = "İçerik alanı: kontroller Content.Controls'a eklenir.", Location = new Point(0, 8) });
        protected override Task LoadAsync(CancellationToken cancellationToken) => Load(cancellationToken);
    }

    [Senaryo("Yavaş yükleme", "LoadAsync sürerken ilk açılışta iskelet, sonraki yenilemelerde üstte ince bir çubuk görünür. Kısa süren yüklemede hiçbiri yanıp sönmez.")]
    void Slow()
    {
        ((OrdersPage)C).Load = token => Task.Delay(1500, token);
        _ = C.ReloadAsync();
    }

    [Senaryo("Boş durum", "ShowEmpty LoadAsync içinden de çağrılabilir; kayıt gelince içerik kendiliğinden döner.")]
    void Empty() => C.ShowEmpty("Henüz sipariş yok", "İlk siparişi ekleyince burada görünür.", "Sipariş ekle", () => C.ShowContent());

    [Senaryo("Yenileme hatası", "Veri daha önce geldiyse ekranda kalır, hata \"Tekrar dene\" düğmeli bir bildirimle söylenir. İlk yükleme hatası sayfanın ortasında görünür.")]
    void Error()
    {
        ((OrdersPage)C).Load = _ => throw new InvalidOperationException("Sunucuya ulaşılamadı.");
        _ = C.ReloadAsync();
        ((OrdersPage)C).Load = _ => Task.CompletedTask;
    }

    [Senaryo("Başlık düğmeleri", "AddHeaderActions: düğmeler sağ üste dizilir, pencere daralınca başlık kısalır.")]
    void Actions() => C.AddHeaderActions(
        new OndaButton { Text = "Yazdır", Icon = OndaIcons.Print, Kind = OndaButtonKind.Outline, Width = 100 },
        new OndaButton { Text = "Yeni", Icon = OndaIcons.Add, Width = 90 });

    [Senaryo("Kaydedilmemiş değişiklik", "HasUnsavedChanges başlığa nokta koyar; OndaShell sayfadan çıkarken ve kapanırken sorar.")]
    void Dirty() => C.HasUnsavedChanges = !C.HasUnsavedChanges;
}
