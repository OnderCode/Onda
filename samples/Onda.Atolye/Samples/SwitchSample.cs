namespace Onda.Atolye.Samples;

sealed class SwitchSample : Sample<OndaSwitch>
{
    public override string Title => "Anahtar";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Açık/kapalı anahtar: seçeneğin hemen etkili olduğu ayarlar için (bildirimler, koyu tema, otomatik kayıt). Onay kutusundan farkı anlık etki beklenmesidir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Checked", "Enabled" };

    protected override OndaSwitch Create(OndaPanel stage)
    {
        var sw = new OndaSwitch { Text = "Bildirimleri aç", Checked = true, Location = new Point(24, 24), Width = 240 };
        stage.Controls.Add(sw);
        return sw;
    }

    [Senaryo("Durumu çevir", "Checked ile anahtar kodla açılıp kapatılır.")]
    void Toggle() => C.Checked = !C.Checked;

    [Senaryo("Değişimi dinle", "CheckedChanged anında çalışır; ayarı hemen kaydetmek için doğru yerdir.")]
    void HandleChange()
    {
        C.CheckedChanged += (s, e) => OndaToast.Info(C.Checked ? "Açıldı" : "Kapatıldı", C.Text);
        OndaToast.Success("Şimdi anahtara tıklayın.");
    }

    [Senaryo("Temayı anahtara bağla", "Anahtar OndaTheme.Apply ile koyu ve açık tema arasında geçiş yapar.")]
    void BindTheme()
    {
        C.Text = "Koyu tema";
        C.Checked = OndaTheme.Mode == OndaThemeMode.Dark;
        C.CheckedChanged += (s, e) => OndaTheme.Apply(C.Checked ? OndaThemeMode.Dark : OndaThemeMode.Light);
    }

    [Senaryo("Ayar listesi", "Alt alta birkaç anahtar tipik bir ayarlar ekranı oluşturur.")]
    void SettingsList()
    {
        var names = new[] { "Otomatik kayıt", "Sesli uyarı", "Haftalık özet e-postası" };
        for (int i = 0; i < names.Length; i++)
            C.Parent!.Controls.Add(new OndaSwitch { Text = names[i], Checked = i == 0, Location = new Point(24, 70 + i * 36), Width = 260 });
    }

    [Senaryo("Kilitli anahtar", "Enabled = false yönetici tarafından değiştirilemeyen ayarı gösterir.")]
    void Locked()
    {
        C.Enabled = false;
        C.Text = "Yönetici tarafından kilitli";
    }
}
