namespace Onda.Atolye.Samples;

sealed class ContextMenuSample : ActionSample
{
    OndaCard _area = null!;
    OndaButton _button = null!;

    public override string Title => "Bağlam menüsü";
    public override string Group => "Geri bildirim";
    public override string Summary => "Sağ tıkla ya da koddan açılan temalı menü: simge, kısayol, alt menü, işaretli ve tehlikeli öğeler. Liste satırı, kart ve düğmeye eklenir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaContextMenu);

    public override void Build(OndaPanel stage)
    {
        _area = new OndaCard { Title = "Sağ tıklanacak alan", Icon = "", Size = new Size(420, 200), Location = new Point(24, 24) };
        _button = new OndaButton { Text = "Menüyü aç", Kind = OndaButtonKind.Soft, Width = 140, Location = new Point(468, 24) };
        stage.Controls.AddRange(new Control[] { _area, _button });
    }

    [Senaryo("Sağ tıkla açılan menü", "Attach(kontrol, fabrika): sağ tıklanınca fabrika yeni menü üretir.")]
    void RightClick() => OndaContextMenu.Attach(_area, () =>
    {
        var menu = new OndaContextMenu();
        menu.Add("Kopyala", "", () => OndaToast.Info("Kopyalandı"));
        menu.Add("Yapıştır", "", () => OndaToast.Info("Yapıştırıldı"));
        return menu;
    });

    [Senaryo("Kısayol ve ayırıcı", "AddKeyed kısayol tuşunu hem gösterir hem çalıştırır; AddSeparator ve AddHeader gruplar.")]
    void Shortcuts() => OndaContextMenu.Attach(_area, () =>
    {
        var menu = new OndaContextMenu();
        menu.AddHeader("Düzenle");
        menu.AddKeyed("Kes", "", () => OndaToast.Info("Kesildi"), Keys.Control | Keys.X);
        menu.AddKeyed("Kopyala", "", () => OndaToast.Info("Kopyalandı"), Keys.Control | Keys.C);
        menu.AddSeparator();
        menu.Add("Tümünü seç", "", () => OndaToast.Info("Seçildi"), "Ctrl+A");
        return menu;
    });

    [Senaryo("Alt menü", "AddSubMenu bir öğe döner; SubItems'a alt öğeler eklenir.")]
    void SubMenu() => OndaContextMenu.Attach(_area, () =>
    {
        var menu = new OndaContextMenu();
        var export = menu.AddSubMenu("Dışa aktar", "");
        export.SubItems.Add(new OndaContextMenuItem("Excel", "", () => OndaToast.Info("Excel")));
        export.SubItems.Add(new OndaContextMenuItem("PDF", "", () => OndaToast.Info("PDF")));
        export.SubItems.Add(new OndaContextMenuItem("CSV", "", () => OndaToast.Info("CSV")));
        menu.Add("Yazdır", "", () => OndaToast.Info("Yazdırılıyor"));
        return menu;
    });

    [Senaryo("İşaretli, pasif ve tehlikeli öğe", "Checked + CheckOnClick, Enabled = false ve Danger (kırmızı) özellikleri.")]
    void States() => OndaContextMenu.Attach(_area, () =>
    {
        var menu = new OndaContextMenu();
        menu.Add("Kılavuz çizgileri").CheckOnClick = true;
        menu.Add("Yapıştır", "").Enabled = false;
        menu.AddSeparator();
        menu.Add("Sil", "", () => OndaToast.Error("Silindi")).Danger = true;
        return menu;
    });

    [Senaryo("Düğmenin altında aç", "ShowBelow ile menü bir kontrolün altında, koddan açılır.")]
    void Below()
    {
        var menu = new OndaContextMenu();
        menu.Add("Yeni müşteri", "", () => OndaToast.Info("Yeni müşteri"));
        menu.Add("Yeni fatura", "", () => OndaToast.Info("Yeni fatura"));
        menu.ShowBelow(_button, _button.ClientRectangle);
    }

    [Senaryo("Seçilen öğeyi olayla öğren", "ItemClicked tek yerden bütün tıklamaları verir.")]
    void Clicked() => OndaContextMenu.Attach(_area, () =>
    {
        var menu = new OndaContextMenu();
        menu.Add("Birinci");
        menu.Add("İkinci");
        menu.ItemClicked += (_, e) => OndaToast.Success("Seçildi: " + e.Item.Text);
        return menu;
    });
}
