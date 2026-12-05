namespace Onda.Atolye.Samples;

sealed class ThemeSample : ActionSample
{
    OndaThemeMode _mode;
    Color _accent;
    int _radius;
    bool _animations;

    public override string Title => "Tema";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Uygulamanın tamamının açık/koyu kipini, vurgu rengini, köşe yuvarlaklığını ve animasyonlarını yöneten statik sınıf. Değişiklik bütün pencere ve kontrollere anında yansır.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaTheme);

    public override void Build(OndaPanel stage)
    {
        // senaryo sonunda geri dönebilmek için başlangıç durumu
        _mode = OndaTheme.Mode;
        _accent = OndaTheme.Accent;
        _radius = OndaTheme.Radius;
        _animations = OndaTheme.Animations;
        base.Build(stage);
    }

    [Senaryo("Açık / koyu geçişi", "Toggle kipi tersine çevirir; Apply(mode) belirli kipi seçer.")]
    void Toggle() => OndaTheme.Toggle();

    [Senaryo("Koyu kipi seç", "Apply(OndaThemeMode.Dark): vurgu rengi korunur.")]
    void Dark() => OndaTheme.Apply(OndaThemeMode.Dark);

    [Senaryo("Vurgu rengi", "Apply'ın ikinci parametresi vurgu rengidir; düğme, seçim ve bağlantılar bu renge döner.")]
    void Accent() => OndaTheme.Apply(OndaTheme.Mode, Color.FromArgb(0x7C, 0x3A, 0xED));

    [Senaryo("Köşe yuvarlaklığı", "Radius: 0 keskin köşe, büyük değer yumuşak köşe verir.")]
    void Radius() => OndaTheme.Radius = OndaTheme.Radius < 8 ? 14 : 2;

    [Senaryo("Animasyonları kapat", "Animations = false: geçişler, kayan paneller ve toast animasyonları kapanır (hareket hassasiyeti için).")]
    void Animations()
    {
        OndaTheme.Animations = false;
        OndaToast.Info("Animasyonlar kapalı.");
    }

    [Senaryo("Değişimi dinle", "Changed olayı tema her değiştiğinde gelir; özel çizim yapan kontroller Invalidate eder.")]
    void Changed()
    {
        OndaTheme.Changed += (_, _) => OndaToast.Info("Tema: " + OndaTheme.Mode);
        OndaToast.Success("Şimdi tema geçişini deneyin.");
    }

    [Senaryo("Başlangıca dön", "Bu sayfa açıldığında kayıtlı kip, vurgu, yuvarlaklık ve animasyon ayarını geri yükler.")]
    void Restore()
    {
        OndaTheme.Apply(_mode, _accent);
        OndaTheme.Radius = _radius;
        OndaTheme.Animations = _animations;
    }
}
