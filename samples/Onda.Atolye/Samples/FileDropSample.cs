namespace Onda.Atolye.Samples;

sealed class FileDropSample : Sample<OndaFileDrop>
{
    public override string Title => "Dosya bırakma alanı";
    public override string Group => "Giriş alanları";
    public override string Summary => "Dosyaların sürüklenip bırakıldığı ya da gözatılarak seçildiği alan. Tür, boyut ve adet sınırı koyar; ek, belge ve içe aktarma ekranlarında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Multiple", "AllowedExtensions", "MaxFiles", "MaxFileSize", "DropText", "BrowseText" };

    protected override OndaFileDrop Create(OndaPanel stage)
    {
        var drop = new OndaFileDrop
        {
            Location = new Point(24, 24),
            Size = new Size(520, 200),
        };
        stage.Controls.Add(drop);
        return drop;
    }

    [Senaryo("Seçilen dosyaları oku", "Files seçilen dosyaların tam yollarını verir.")]
    void ReadFiles()
    {
        OndaToast.Info(C.Files.Count == 0 ? "Henüz dosya yok" : string.Join("\n", C.Files.Select(Path.GetFileName)), "Dosyalar");
    }

    [Senaryo("Liste değişince", "FilesChanged dosya eklenince, silinince ya da temizlenince tetiklenir.")]
    void FilesChangedEvent()
    {
        C.FilesChanged += (s, e) => OndaToast.Info($"{C.Files.Count} dosya", "Değişti");
        OndaToast.Success("Şimdi alana bir dosya sürükleyin ya da gözatın.");
    }

    [Senaryo("Yalnız belirli türler", "AllowedExtensions dışındaki dosyalar reddedilir; FileRejected nedenini bildirir.")]
    void AllowedTypes()
    {
        C.AllowedExtensions = new[] { ".pdf", ".png", ".jpg" };
        C.FileRejected += (s, e) => OndaToast.Warning(e.Message, e.Name);
        OndaToast.Info("Yalnız PDF, PNG ve JPG kabul edilir.");
    }

    [Senaryo("Boyut ve adet sınırı", "MaxFileSize bayt cinsindendir; MaxFiles en çok kaç dosya alınacağını belirler.")]
    void SizeAndCountLimits()
    {
        C.Multiple = true;
        C.MaxFiles = 3;
        C.MaxFileSize = 5 * 1024 * 1024;
    }

    [Senaryo("Tek dosya", "Multiple = false yeni dosya gelince eskisinin yerine geçer; profil resmi gibi alanlar içindir.")]
    void SingleFile()
    {
        C.Multiple = false;
        C.Clear();
    }

    [Senaryo("Metinleri özelleştir", "DropText ve BrowseText alandaki yönergeleri değiştirir; hata metinleri de aynı şekilde ayarlanır.")]
    void CustomTexts()
    {
        C.DropText = "Faturaları buraya bırakın";
        C.BrowseText = "ya da bilgisayardan seçin";
    }
}
