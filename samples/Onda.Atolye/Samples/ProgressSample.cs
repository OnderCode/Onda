namespace Onda.Atolye.Samples;

sealed class ProgressSample : Sample<OndaProgress>
{
    public override string Title => "İlerleme";
    public override string Group => "Yapı taşları";
    public override string Summary => "Çubuk ya da halka biçiminde ilerleme göstergesi: yükleme, hedef gerçekleşme, kota doluluğu. Eşik değerlerinde rengi otomatik değişir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Value", "Maximum", "Kind", "ProgressStyle", "Caption", "Indeterminate", "WarnAt", "DangerAt" };

    protected override OndaProgress Create(OndaPanel stage)
    {
        var progress = new OndaProgress { Value = 40, Caption = "Yükleniyor", Location = new Point(24, 24), Width = 360 };
        stage.Controls.Add(progress);
        return progress;
    }

    [Senaryo("Değer ata", "Value Minimum ile Maximum arasında (varsayılan 0-100) ilerlemeyi belirler.")]
    void SetValue() => C.Value = 75;

    [Senaryo("Halka görünümü", "ProgressStyle = Ring dairesel gösterge verir; yükseklik büyütülmelidir.")]
    void Ring()
    {
        C.ProgressStyle = OndaProgressStyle.Ring;
        C.Size = new Size(140, 140);
    }

    [Senaryo("Eşiğe göre renk", "Kind = Auto iken WarnAt ve DangerAt aşılınca renk sarıya, sonra kırmızıya döner.")]
    void AutoColor()
    {
        C.Kind = OndaProgressKind.Auto;
        C.WarnAt = 60;
        C.DangerAt = 85;
        C.Caption = "Disk doluluğu";
        C.Value = 90;
    }

    [Senaryo("Belirsiz bekleme", "Indeterminate süre bilinmeyen işlerde akan çubuk gösterir.")]
    void Waiting()
    {
        C.Indeterminate = true;
        C.Caption = "Sunucuya bağlanılıyor";
    }

    [Senaryo("Canlı ilerleme", "Zamanlayıcı Value'yu artırır; ValueChanged ile tamamlanma duyurulur.")]
    async void Animate()
    {
        C.Indeterminate = false;
        C.Value = 0;
        C.ValueChanged += (s, e) => { if (C.Value >= C.Maximum) OndaToast.Success("Yükleme tamamlandı"); };
        while (C.Value < C.Maximum)
        {
            await Task.Delay(40);
            C.Value += 2;
        }
    }

    [Senaryo("Kalınlık", "Thickness çubuk yüksekliğini piksel olarak değiştirir.")]
    void Thick() => C.Thickness = 18;
}
