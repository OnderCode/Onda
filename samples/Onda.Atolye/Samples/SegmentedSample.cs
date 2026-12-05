namespace Onda.Atolye.Samples;

sealed class SegmentedSample : Sample<OndaSegmented>
{
    public override string Title => "Bölümlü seçici";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Yan yana birkaç seçenekten birini seçtiren kompakt anahtar: Gün/Hafta/Ay, Liste/Kart gibi görünüm geçişleri için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Items", "SelectedIndex", "Width" };

    protected override OndaSegmented Create(OndaPanel stage)
    {
        var seg = new OndaSegmented { Items = new[] { "Gün", "Hafta", "Ay" }, SelectedIndex = 1, Location = new Point(24, 24), Width = 280 };
        stage.Controls.Add(seg);
        return seg;
    }

    [Senaryo("Seçenekleri değiştir", "Items dizisi atanınca bölümler yeniden kurulur.")]
    void SetItems()
    {
        C.Items = new[] { "Liste", "Kart", "Tablo", "Harita" };
        C.SelectedIndex = 0;
        C.Width = 380;
    }

    [Senaryo("Seçimi oku", "SelectedIndex sıra numarasını, SelectedText seçili yazıyı verir.")]
    void ReadSelection() => OndaToast.Info($"{C.SelectedIndex}: {C.SelectedText}", "Seçili bölüm");

    [Senaryo("Kodla seç", "SelectedIndex atanınca seçim kayar ve olay tetiklenir.")]
    void SelectByCode() => C.SelectedIndex = C.Items.Length - 1;

    [Senaryo("Seçim olayını dinle", "SelectedIndexChanged ile görünüm değiştirilir; burada seçilen yazı gösterilir.")]
    void HandleChange()
    {
        C.SelectedIndexChanged += (s, e) => OndaToast.Info(C.SelectedText ?? "", "Görünüm");
        OndaToast.Success("Şimdi başka bir bölüm seçin.");
    }

    [Senaryo("Seçimle içerik değiştir", "Seçime göre alttaki etiket güncellenir; sekmesiz basit görünüm geçişi.")]
    void SwitchContent()
    {
        var info = new OndaLabel { Text = "Seçili: " + C.SelectedText, Location = new Point(24, 80), AutoSize = true };
        C.Parent!.Controls.Add(info);
        C.SelectedIndexChanged += (s, e) => info.Text = "Seçili: " + C.SelectedText;
    }
}
