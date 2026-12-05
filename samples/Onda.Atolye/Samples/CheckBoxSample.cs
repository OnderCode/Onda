namespace Onda.Atolye.Samples;

sealed class CheckBoxSample : Sample<OndaCheckBox>
{
    public override string Title => "Onay kutusu";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "İki durumlu işaret kutusu: ayar açma/kapama, koşul onayı, çoklu seçim listeleri için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Checked", "Enabled" };

    protected override OndaCheckBox Create(OndaPanel stage)
    {
        var box = new OndaCheckBox { Text = "Kullanım koşullarını kabul ediyorum", Location = new Point(24, 24), Width = 340 };
        stage.Controls.Add(box);
        return box;
    }

    [Senaryo("İşaretle", "Checked = true kutuyu kodla işaretler.")]
    void Check() => C.Checked = true;

    [Senaryo("Değişimi dinle", "CheckedChanged her işaret değişiminde çalışır; kod ile yapılan değişimde de.")]
    void HandleChange()
    {
        C.CheckedChanged += (s, e) => OndaToast.Info(C.Checked ? "İşaretlendi" : "İşaret kaldırıldı", C.Text);
        OndaToast.Success("Şimdi kutuya tıklayın.");
    }

    [Senaryo("Devre dışı bırak", "Enabled = false kutuyu soluk gösterir ve tıklamayı engeller.")]
    void Disable()
    {
        C.Enabled = false;
        C.Text = "Bu seçenek kilitli";
    }

    [Senaryo("Başka denetimi etkinleştir", "Bir kutu, bağlı düğmeyi açıp kapatabilir; koşul onayı için tipik kalıp.")]
    void EnableButton()
    {
        var send = new OndaButton { Text = "Devam et", Location = new Point(24, 70), Width = 140, Enabled = false };
        C.Parent!.Controls.Add(send);
        C.CheckedChanged += (s, e) => send.Enabled = C.Checked;
        OndaToast.Success("Kutuyu işaretleyince düğme açılır.");
    }

    [Senaryo("Kutu listesi", "Birden çok kutu alt alta dizilip Checked değerleri toplanarak seçim okunur.")]
    void ReadList()
    {
        var names = new[] { "E-posta", "SMS", "Bildirim" };
        var boxes = names.Select((n, i) => new OndaCheckBox { Text = n, Checked = i == 0, Location = new Point(24, 110 + i * 32), Width = 200 }).ToList();
        foreach (var b in boxes) C.Parent!.Controls.Add(b);
        boxes.ForEach(b => b.CheckedChanged += (s, e) =>
            OndaToast.Info(string.Join(", ", boxes.Where(x => x.Checked).Select(x => x.Text)), "Seçili kanallar"));
    }
}
