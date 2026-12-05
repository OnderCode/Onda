namespace Onda.Atolye.Samples;

sealed class BadgeSample : Sample<OndaBadge>
{
    public override string Title => "Rozet";
    public override string Group => "Yapı taşları";
    public override string Summary => "Durum ya da sayı gösteren küçük etiket: \"Ödendi\", \"Gecikmiş\", okunmamış 12. Tablolarda durum sütunu ve menü sayaçları için kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Kind", "BadgeStyle", "Count", "MaxCount", "ShowDot", "Pulse" };

    protected override OndaBadge Create(OndaPanel stage)
    {
        var badge = new OndaBadge { Text = "Ödendi", Kind = OndaBadgeKind.Success, Location = new Point(24, 24) };
        stage.Controls.Add(badge);
        return badge;
    }

    [Senaryo("Durum rengi", "Kind ile anlam rengi seçilir: başarı, uyarı, tehlike, bilgi.")]
    void ChangeKind()
    {
        C.Kind = OndaBadgeKind.Danger;
        C.Text = "Gecikmiş";
    }

    [Senaryo("Görünüm stili", "BadgeStyle yumuşak zemin, dolu zemin ya da yalnız çerçeve verir.")]
    void ChangeStyle() => C.BadgeStyle = OndaBadgeStyle.Solid;

    [Senaryo("Sayaç", "Count sayı gösterir; MaxCount aşılınca \"99+\" gibi kısaltılır.")]
    void Counter()
    {
        C.Text = "";
        C.Kind = OndaBadgeKind.Primary;
        C.MaxCount = 99;
        C.Count = 128;
    }

    [Senaryo("Durum noktası", "ShowDot metnin önüne renkli nokta koyar; Pulse noktayı canlı olarak nabız gibi atar.")]
    void DotAndPulse()
    {
        C.Text = "Canlı";
        C.Kind = OndaBadgeKind.Success;
        C.ShowDot = true;
        C.Pulse = true;
    }

    [Senaryo("Özel renk", "CustomColor hazır anlam renkleri yerine kendi rengini kullanır.")]
    void CustomColor()
    {
        C.Text = "Öncelikli";
        C.CustomColor = Color.FromArgb(139, 92, 246);
    }
}
