namespace Onda.Atolye.Samples;

sealed class ButtonSample : Sample<OndaButton>
{
    public override string Title => "Düğme";
    public override string Group => "Düğmeler ve seçim";
    public override string Summary => "Tıklanabilir eylem düğmesi: tür, boyut, şekil, ikon, rozet ve meşgul durumu. Hazır OndaAction ile kaydet/sil/yeni gibi düğmeler tek satırda kurulur.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Text", "Kind", "ButtonSize", "Shape", "Icon", "Badge", "Busy", "Action" };

    protected override OndaButton Create(OndaPanel stage)
    {
        var button = new OndaButton { Text = "Kaydet", Icon = "", Location = new Point(24, 24), Width = 140 };
        stage.Controls.Add(button);
        return button;
    }

    [Senaryo("Düğme türleri", "Kind ile birincil, ikincil, tehlike gibi görünümler seçilir; Primary en belirgin olanıdır.")]
    void Kinds()
    {
        C.Kind = C.Kind == OndaButtonKind.Primary ? OndaButtonKind.Danger : OndaButtonKind.Primary;
        C.Text = C.Kind.ToString();
    }

    [Senaryo("Boyut ve şekil", "ButtonSize küçük/orta/büyük, Shape yuvarlak köşe, hap ya da keskin köşe verir.")]
    void SizeAndShape()
    {
        C.ButtonSize = OndaButtonSize.Large;
        C.Shape = OndaButtonShape.Pill;
        C.Width = 200;
    }

    [Senaryo("Hazır eylem", "Action atanınca metin, ikon ve renk yerelleştirilmiş hazır değerlerle gelir.")]
    void ReadyAction()
    {
        C.Action = OndaAction.Delete;
        C.Width = 140;
    }

    [Senaryo("Rozet ve kısayol", "Badge sağ üstte sayı gösterir; Shortcut tuşu düğmeye bağlar, ShowShortcut yazıyla gösterir.")]
    void BadgeAndShortcut()
    {
        C.Badge = "3";
        C.Shortcut = Keys.Control | Keys.S;
        C.ShowShortcut = true;
        C.Width = 190;
    }

    [Senaryo("Meşgul durumu", "Busy = true düğmeyi döner ilerleme ile kilitler; uzun işlem bitince false yapılır.")]
    async void BusyState()
    {
        C.Busy = true;
        await Task.Delay(2000);
        C.Busy = false;
        OndaToast.Success("İşlem tamamlandı");
    }

    [Senaryo("Tıklamayı dinle", "Click olayı normal WinForms gibidir; PerformClick kodla tıklatır.")]
    void HandleClick()
    {
        C.Click += (s, e) => OndaToast.Info("Düğmeye tıklandı", C.Text);
        OndaToast.Success("Şimdi düğmeye tıklayın.");
    }
}
