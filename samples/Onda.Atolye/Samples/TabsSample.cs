namespace Onda.Atolye.Samples;

sealed class TabsSample : Sample<OndaTabs>
{
    public override string Title => "Sekmeler";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Bir ekranı sekmelere böler: ikon, rozet, kapatılabilir ve sürüklenerek sıralanabilir sekmeler. Kart, ayarlar ve detay ekranlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "TabPages", "SelectedIndex", "AllowTabReorder", "SelectedTab" };

    protected override OndaTabs Create(OndaPanel stage)
    {
        var tabs = new OndaTabs { Dock = DockStyle.Fill };
        foreach (var (ad, ikon) in new[] { ("Genel", ""), ("Adresler", ""), ("Hareketler", "") })
        {
            var page = new OndaTabPage(ad) { Icon = ikon };
            page.Controls.Add(new OndaLabel { Text = $"{ad} sekmesinin içeriği", Location = new Point(18, 18), AutoSize = true });
            tabs.TabPages.Add(page);
        }
        stage.Controls.Add(tabs);
        return tabs;
    }

    [Senaryo("Sekme ekle", "TabPages.Add ile OndaTabPage eklenir; içerik sekmenin Controls listesine konur.")]
    void AddTab()
    {
        var page = new OndaTabPage("Notlar") { Icon = "" };
        page.Controls.Add(new OndaTextBox { Label = "Not", Location = new Point(18, 18), Width = 360 });
        C.TabPages.Add(page);
        C.SelectedTab = page;
    }

    [Senaryo("Rozet göster", "Badge sekme başlığının yanında sayı ya da kısa metin gösterir (bekleyen kayıt sayısı gibi).")]
    void Badge() => C.TabPages[2].Badge = "12";

    [Senaryo("Kapatılabilir sekme", "Closable sekmeye × düğmesi ekler; TabClosing ile kapatma onaya bağlanır (Cancel).")]
    void Closable()
    {
        C.TabPages[0].Closable = true;
        C.TabClosing += (s, e) =>
        {
            if (!OndaMessageBox.Ask(C.FindForm(), "Sekme kapatılsın mı?", "Sekmeyi kapat"))
                e.Cancel = true;
        };
        OndaToast.Success("İlk sekmenin × düğmesine basın.");
    }

    [Senaryo("Seçimi dinle", "SelectedIndexChanged sekme değişince gelir; SelectedTab seçili sayfayı verir.")]
    void Selection()
    {
        C.SelectedIndexChanged += (s, e) => OndaToast.Info(C.SelectedTab?.Text ?? "", "Seçili sekme");
        OndaToast.Success("Şimdi başka bir sekmeye geçin.");
    }

    [Senaryo("Sekme sırasını değiştir", "AllowTabReorder sekmelerin sürüklenmesine izin verir; TabsReordered yeni sırayı bildirir.")]
    void Reorder()
    {
        C.AllowTabReorder = true;
        C.TabsReordered += (s, e) => OndaToast.Info($"{e.Page.Text}: {e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya");
        OndaToast.Success("Bir sekmeyi tutup sürükleyin.");
    }

    [Senaryo("Kodla sekme seç", "SelectedIndex ya da SelectNext(±1) ile kodla gezilir.")]
    void SelectByCode() => C.SelectNext(1);
}
