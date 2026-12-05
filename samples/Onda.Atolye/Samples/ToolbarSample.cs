namespace Onda.Atolye.Samples;

sealed class ToolbarSample : Sample<OndaToolbar>
{
    public override string Title => "Araç çubuğu";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Ekranın üstündeki işlem şeridi: hazır eylemler (Yeni, Kaydet, Sil), ayraçlar, açılır menülü düğmeler ve sığmayan öğeler için taşma menüsü.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Items", "OverflowCount", "VisibleItemCount" };

    protected override OndaToolbar Create(OndaPanel stage)
    {
        var bar = new OndaToolbar { Dock = DockStyle.Top };
        bar.AddAction(OndaAction.New, (s, e) => OndaToast.Info("Yeni kayıt açıldı."));
        bar.AddAction(OndaAction.Save, (s, e) => OndaToast.Success("Kaydedildi."));
        bar.AddAction(OndaAction.Delete, (s, e) => OndaToast.Warning("Silmek için onay gerekir."));
        stage.Controls.Add(bar);
        return bar;
    }

    [Senaryo("Düğme ekle", "AddButton(metin, ikon, tıklama) özel bir düğme ekler.")]
    void AddButton() => C.AddButton("Yenile", "", (s, e) => OndaToast.Info("Liste yenilendi."));

    [Senaryo("Ayraç ve sağa yaslama", "AddSeparator grupları ayırır; AddSpacer sonraki öğeleri sağ kenara iter.")]
    void SeparatorAndSpacer()
    {
        C.AddSeparator();
        C.AddButton("Yazdır", "");
        C.AddSpacer();
        C.AddAction(OndaAction.Excel, (s, e) => OndaToast.Success("Excel'e aktarıldı."));
    }

    [Senaryo("Açılır menülü düğme", "DropDownItems olan düğme tıklanınca alt menü açar; menü klavyeyle de gezilir.")]
    void DropDown()
    {
        var yazdir = C.AddAction(OndaAction.Print);
        yazdir.DropDownItems.Add(new OndaToolbarButton("Ekstre", "", (s, e) => OndaToast.Info("Ekstre hazırlanıyor.")));
        yazdir.DropDownItems.Add(new OndaToolbarButton("Bakiye özeti", "", (s, e) => OndaToast.Info("Bakiye özeti hazırlanıyor.")));
        yazdir.DropDownItems.Add(new OndaToolbarSeparator());
        yazdir.DropDownItems.Add(new OndaToolbarButton("Etiket yazdır", "", (s, e) => OndaToast.Info("Etiket gönderildi.")));
    }

    [Senaryo("Tek yerden dinle", "ItemClicked bütün düğmelerin tıklamasını tek olayda toplar; Hint fare üstünde ipucu gösterir.")]
    void ItemClicked()
    {
        C.ItemClicked += (s, e) => OndaToast.Info(e.Item.Text, "Tıklanan düğme");
        foreach (var item in C.Items.OfType<OndaToolbarButton>()) item.Hint = $"{item.Text} işlemi";
        OndaToast.Success("Şimdi bir düğmeye basın.");
    }

    [Senaryo("Düğmeyi devre dışı bırak", "Enabled = false düğmeyi soluklaştırır; kayıt seçilmeden Sil'i kapatmak gibi durumlarda kullanılır.")]
    void Disable()
    {
        var sil = C.Items.OfType<OndaToolbarButton>().First(b => b.Action == OndaAction.Delete);
        sil.Enabled = !sil.Enabled;
    }

    [Senaryo("Taşma menüsü", "Çok öğe sığmayınca kalanlar \"…\" menüsüne girer; OverflowCount kaç öğenin taşındığını verir.")]
    void Overflow()
    {
        for (int i = 1; i <= 12; i++) C.AddButton($"İşlem {i}", "");
        OndaToast.Info("Atölye penceresini daraltın; sığmayanlar … menüsüne geçer.");
    }
}
