namespace Onda.Atolye.Samples;

sealed class SignaturePadSample : Sample<OndaSignaturePad>
{
    public override string Title => "İmza alanı";
    public override string Group => "Giriş alanları";
    public override string Summary => "Fare, kalem ya da dokunmatikle imza attıran alan. İmza veri metni, PNG ya da SVG olarak saklanır; teslim tutanağı ve sözleşme onayında kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Caption", "Hint", "PenColor", "MinPenWidth", "MaxPenWidth", "Required", "ReadOnly" };

    protected override OndaSignaturePad Create(OndaPanel stage)
    {
        var pad = new OndaSignaturePad
        {
            Caption = "Teslim alan imzası",
            Hint = "Buraya imzalayın",
            Location = new Point(24, 24),
            Size = new Size(460, 220),
        };
        stage.Controls.Add(pad);
        return pad;
    }

    [Senaryo("İmzayı oku", "IsEmpty boş mu diye bakar, Strokes çizgileri verir, ToData saklamaya uygun metin üretir.")]
    void ReadSignature()
    {
        if (C.IsEmpty) { OndaToast.Warning("Önce imza atın.", "İmza yok"); return; }
        OndaToast.Info($"{C.Strokes.Count} çizgi, {C.ToData().Length} karakter", "İmza");
    }

    [Senaryo("İmza değişince", "SignatureChanged her çizgi sonunda ve temizlemede tetiklenir; StrokeCompleted tek çizgiyi bildirir.")]
    void SignatureChangedEvent()
    {
        C.SignatureChanged += (s, e) =>
            OndaToast.Info(C.IsEmpty ? "İmza temizlendi" : $"{C.Strokes.Count} çizgi", "Değişti");
        OndaToast.Success("Şimdi alana imza atın.");
    }

    [Senaryo("Kaydet ve geri yükle", "ToData metni saklanır, LoadData ile aynı imza geri çizilir; veritabanına yazmak için uygundur.")]
    void SaveAndRestore()
    {
        var data = C.ToData();
        C.Clear();
        C.LoadData(data);
        OndaToast.Info("İmza metne çevrilip geri yüklendi.", "Tamam");
    }

    [Senaryo("Geri al ve temizle", "Undo son çizgiyi siler (CanUndo ile kontrol edilir), Clear hepsini temizler.")]
    void UndoAndClear()
    {
        if (C.CanUndo) C.Undo();
        else OndaToast.Warning("Geri alınacak çizgi yok.");
    }

    [Senaryo("Zorunlu imza ve hata", "Required boş imzayı reddeder; ValidateInput hata yazar, SetError kendi mesajınızı gösterir.")]
    void RequiredAndError()
    {
        C.Clear();
        C.Required = true;
        C.ValidateInput();
    }

    [Senaryo("Kalem görünümü", "PenColor, MinPenWidth ve MaxPenWidth çizgi rengini ve kalınlığını ayarlar.")]
    void PenLook()
    {
        C.PenColor = Color.FromArgb(37, 99, 235);
        C.MinPenWidth = 1.5f;
        C.MaxPenWidth = 4f;
    }
}
