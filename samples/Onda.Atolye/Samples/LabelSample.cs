namespace Onda.Atolye.Samples;

sealed class LabelSample : Sample<OndaLabel>
{
    public override string Title => "Etiket";
    public override string Group => "Yapı taşları";
    public override string Summary => "Temaya uyumlu metin etiketi. Style ile başlık, gövde, soluk açıklama ya da kod yazısı gibi hazır tipografi seçilir; tema değişince renk kendiliğinden uyar.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Style", "AutoSize", "TextAlign" };

    protected override OndaLabel Create(OndaPanel stage)
    {
        var label = new OndaLabel { Text = "Aylık satış özeti", Style = OndaLabelStyle.Title, AutoSize = true, Location = new Point(24, 24) };
        stage.Controls.Add(label);
        return label;
    }

    [Senaryo("Yazı stilleri", "Style değeri başlıktan koda kadar hazır görünümü seçer.")]
    void Styles()
    {
        C.Style = OndaLabelStyle.Header;
        C.Text = "Bölüm başlığı";
    }

    [Senaryo("Soluk açıklama", "Muted ve Caption ikincil bilgi için daha sönük ve küçük yazıdır.")]
    void Muted()
    {
        C.Style = OndaLabelStyle.Muted;
        C.Text = "Son güncelleme: bugün 14:30";
    }

    [Senaryo("Kod yazısı", "Code stili sabit genişlikli yazı tipiyle kimlik, komut ya da dosya yolu gösterir.")]
    void Code()
    {
        C.Style = OndaLabelStyle.Code;
        C.Text = "INV-2026-000184";
    }

    [Senaryo("Stil galerisi", "Bütün stiller alt alta eklenerek karşılaştırılır.")]
    void Gallery()
    {
        int y = 70;
        foreach (var style in Enum.GetValues<OndaLabelStyle>())
        {
            C.Parent!.Controls.Add(new OndaLabel { Text = style + ": Hızlı kahverengi tilki", Style = style, AutoSize = true, Location = new Point(24, y) });
            y += 28;
        }
    }

    [Senaryo("Koyu temada", "Etiket rengi temadan gelir; tema değişince elle renk vermeye gerek kalmaz.")]
    void ThemeAware() => OndaTheme.Toggle();
}
