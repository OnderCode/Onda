namespace Onda.Atolye.Samples;

sealed class TooltipSample : ActionSample
{
    OndaButton _save = null!, _delete = null!, _help = null!;

    public override string Title => "İpucu (tooltip)";
    public override string Group => "Geri bildirim";
    public override string Summary => "Üzerine gelince açılan temalı ipucu: kısa metin, başlık ve kısayol gösterimi. Simge düğmeleri ve dar alanlar için açıklama sağlar.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaTooltip);

    public override void Build(OndaPanel stage)
    {
        _save = new OndaButton { Text = "Kaydet", Kind = OndaButtonKind.Primary, Width = 120, Location = new Point(24, 24) };
        _delete = new OndaButton { Text = "Sil", Kind = OndaButtonKind.Danger, Width = 120, Location = new Point(164, 24) };
        _help = new OndaButton { Text = "Yardım", Kind = OndaButtonKind.Soft, Width = 120, Location = new Point(304, 24) };
        stage.Controls.AddRange(new Control[]
        {
            _save, _delete, _help,
            new OndaLabel { Text = "Düğmelerin üzerine gelin; senaryolar ipuçlarını ekler.", Style = OndaLabelStyle.Muted, Location = new Point(24, 76), AutoSize = true },
        });
    }

    [Senaryo("Basit ipucu", "Set(kontrol, metin): kontrolün üzerine gelince görünür.")]
    void Simple() => OndaTooltip.Set(_save, "Değişiklikleri kaydeder.");

    [Senaryo("Başlık ve kısayol", "title ve shortcut parametreleri ipucuna başlık ve kısayol rozeti ekler.")]
    void WithShortcut() => OndaTooltip.Set(_delete, "Seçili kaydı kalıcı olarak siler.", "Sil", "Del");

    [Senaryo("Çok satırlı metin", "Metindeki satır sonları korunur.")]
    void MultiLine() => OndaTooltip.Set(_help, "Kısayollar:\nCtrl+S  Kaydet\nCtrl+K  Komut paleti\nF1  Yardım", "Yardım");

    [Senaryo("Kodla göster", "Show ile ipucu bir alan için, gecikme vererek elle açılır; Hide kapatır.")]
    void ShowManual() => OndaTooltip.Show(_save, _save.ClientRectangle, "Kod ile açıldı.", "Elle", delayMs: 0);

    [Senaryo("İpuçlarını kaldır", "Remove tek kontrolün ipucunu siler.")]
    void Remove()
    {
        OndaTooltip.Remove(_save);
        OndaTooltip.Remove(_delete);
        OndaTooltip.Remove(_help);
        OndaToast.Info("İpuçları kaldırıldı.");
    }
}
