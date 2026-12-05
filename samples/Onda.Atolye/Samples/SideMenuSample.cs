namespace Onda.Atolye.Samples;

sealed class SideMenuSample : Sample<OndaSideMenu>
{
    public override string Title => "Yan menü";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Uygulamanın ana gezinmesi: başlık, gruplu menü öğeleri, rozetler, kullanıcı alanı ve daraltma. Formun soluna yerleşir; seçilen öğeye göre sayfa değiştirilir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Title", "Subtitle", "Collapsed", "ShowThemeToggle", "UserName", "UserRole" };

    protected override OndaSideMenu Create(OndaPanel stage)
    {
        var menu = new OndaSideMenu
        {
            Dock = DockStyle.Left,
            Title = "Onda Ticaret",
            Subtitle = "Muhasebe",
            UserName = "Ayşe Demir",
            UserRole = "Yönetici",
        };
        menu.Items.Add(OndaMenuItem.Header("Genel"));
        menu.Items.Add(new OndaMenuItem("Gösterge paneli", "", "dash"));
        menu.Items.Add(new OndaMenuItem("Müşteriler", "", "cust"));
        menu.Items.Add(new OndaMenuItem("Faturalar", "", "inv"));
        stage.Controls.Add(menu);
        return menu;
    }

    [Senaryo("Menüye öğe ekle", "Items listesine OndaMenuItem eklenir: metin, Segoe Fluent ikonu ve sayfayı tanımak için Tag.")]
    void AddItem()
    {
        C.Items.Add(new OndaMenuItem("Raporlar", "", "reports"));
        C.Invalidate();
    }

    [Senaryo("Grup başlığı ekle", "OndaMenuItem.Header ile menü bölümlere ayrılır; başlık seçilemez.")]
    void AddGroup()
    {
        C.Items.Add(OndaMenuItem.Header("Ayarlar"));
        C.Items.Add(new OndaMenuItem("Kullanıcılar", "", "users"));
        C.Items.Add(new OndaMenuItem("Tanımlar", "", "settings"));
        C.Invalidate();
    }

    [Senaryo("Rozet göster", "Badge metni öğenin sağında sayı ya da \"Yeni\" gibi bir etiket olarak görünür.")]
    void ShowBadge()
    {
        C.Items.First(i => Equals(i.Tag, "cust")).Badge = "12";
        C.Invalidate();
    }

    [Senaryo("Seçilince sayfa değiştir", "SelectedChanged olayında SelectedItem.Tag'e bakılır; gerçek uygulamada burada sayfa gösterilir.")]
    void HandleSelection()
    {
        C.SelectedChanged += (s, e) =>
        {
            if (C.SelectedItem?.Tag is string page)
                OndaToast.Info($"\"{page}\" sayfası açılacak", C.SelectedItem.Text);
        };
        OndaToast.Success("Şimdi menüden bir öğe seçin.");
    }

    [Senaryo("Daralt / genişlet", "Collapsed yalnız ikonların kaldığı dar menüye geçer; kullanıcı da alttaki düğmeyle değiştirebilir.")]
    void ToggleCollapse() => C.Collapsed = !C.Collapsed;

    [Senaryo("Kodla öğe seç", "SelectedItem atanınca menü o öğeyi seçer ve SelectedChanged tetiklenir.")]
    void SelectByCode() => C.SelectedItem = C.Items.First(i => Equals(i.Tag, "inv"));
}
