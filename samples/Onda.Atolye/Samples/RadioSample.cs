namespace Onda.Atolye.Samples;

sealed class RadioSample : Sample<OndaRadio>
{
    public override string Title => "Radyo düğmesi";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Bir gruptan yalnız birinin seçildiği radyo düğmesi. Aynı GroupName'e sahip düğmeler birbirini dışlar; ödeme tipi, boyut gibi kısa seçimler için uygundur.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Checked", "GroupName" };

    protected override OndaRadio Create(OndaPanel stage)
    {
        var first = new OndaRadio { Text = "Kredi kartı", GroupName = "odeme", Checked = true, Location = new Point(24, 24), Width = 200 };
        var second = new OndaRadio { Text = "Havale / EFT", GroupName = "odeme", Location = new Point(24, 58), Width = 200 };
        var third = new OndaRadio { Text = "Kapıda ödeme", GroupName = "odeme", Location = new Point(24, 92), Width = 200 };
        stage.Controls.Add(second);
        stage.Controls.Add(third);
        stage.Controls.Add(first);
        return first;
    }

    IEnumerable<OndaRadio> Radios() => C.Parent!.Controls.OfType<OndaRadio>().Where(r => r.GroupName == "odeme").OrderBy(r => r.Top);

    [Senaryo("Seçimi oku", "Aynı gruptaki düğmelerden Checked olanı seçilen değerdir.")]
    void ReadSelection()
    {
        var selected = Radios().FirstOrDefault(r => r.Checked);
        OndaToast.Info(selected?.Text ?? "Hiçbiri seçili değil", "Ödeme yöntemi");
    }

    [Senaryo("Kodla seç", "Bir düğmenin Checked = true yapılması gruptaki diğerlerini otomatik kapatır.")]
    void SelectByCode() => Radios().Last().Checked = true;

    [Senaryo("Seçim değişimini dinle", "Her düğmenin CheckedChanged olayı gelir; yalnız seçilen için Checked true olur.")]
    void HandleChange()
    {
        foreach (var r in Radios())
            r.CheckedChanged += (s, e) =>
            {
                if (r.Checked) OndaToast.Info($"Seçildi: {r.Text}");
            };
        OndaToast.Success("Şimdi başka bir seçenek seçin.");
    }

    [Senaryo("Yeni grup", "Farklı GroupName ayrı bir seçim grubu oluşturur; iki grup birbirini etkilemez.")]
    void NewRadios()
    {
        var a = new OndaRadio { Text = "Hızlı kargo", GroupName = "kargo", Checked = true, Location = new Point(300, 24), Width = 200 };
        var b = new OndaRadio { Text = "Standart kargo", GroupName = "kargo", Location = new Point(300, 58), Width = 200 };
        C.Parent!.Controls.Add(b);
        C.Parent!.Controls.Add(a);
    }

    [Senaryo("Seçeneği devre dışı bırak", "Enabled = false ilgili seçeneği gösterir ama seçtirmez.")]
    void DisableOne() => Radios().Last().Enabled = false;
}
