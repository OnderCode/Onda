namespace Onda.Atolye.Samples;

sealed class EditFormSample : ActionSample
{
    sealed class Musteri
    {
        public string Unvan { get; set; } = "Örnek Yapı Market Ltd. Şti.";
        public string Eposta { get; set; } = "muhasebe@ornekyapi.example";
        public string Sehir { get; set; } = "İzmir";
        public decimal Limit { get; set; } = 150000;
        public DateTime Kayit { get; set; } = new DateTime(2024, 3, 15);
        public bool Aktif { get; set; } = true;
    }

    readonly Musteri _musteri = new();

    public override string Title => "Kayıt düzenleme penceresi";
    public override string Group => "Veri";
    public override string Summary => "Bir nesneyi düzenlemek için hazır pencere: alanlar Bind ile özelliklere bağlanır, değişiklik takip edilir, Kaydet'te doğrulanıp nesneye yazılır, Vazgeç'te nesneye dokunulmaz.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaEditForm<Musteri>);
    public override string[] KeyProperties => new[] { "Title", "IsNew", "IsDirty", "AutoHeight", "EnableUndo", "UnsavedMessage" };

    [Senaryo("Temel kullanım", "Edit(owner, nesne, başlık, build): alanlar Bind ile bağlanır; Kaydet'e basılırsa true döner ve nesne güncellenir.")]
    void Basic()
    {
        bool saved = OndaEditForm<Musteri>.Edit(Form.ActiveForm, _musteri, "Müşteri kartı", f =>
        {
            f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan", Required = true }, x => x.Unvan, (x, v) => x.Unvan = v ?? ""));
            f.AddRow(f.Bind(new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email }, x => x.Eposta, (x, v) => x.Eposta = v ?? ""));
        });
        OndaToast.Info(saved ? $"Kaydedildi: {_musteri.Unvan}" : "Vazgeçildi, nesne değişmedi.");
    }

    [Senaryo("Yan yana alanlar", "AddRow birden çok alanı aynı satıra koyar: tarih, tutar, seçim ve anahtar için ayrı Bind aşırı yüklemeleri vardır.")]
    void Rows()
    {
        OndaEditForm<Musteri>.Edit(Form.ActiveForm, _musteri, "Müşteri kartı", f =>
        {
            var sehir = new OndaComboBox { Label = "Şehir" };
            foreach (var s in new[] { "İstanbul", "Ankara", "İzmir", "Bursa" }) sehir.Items.Add(s);

            f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan", Required = true }, x => x.Unvan, (x, v) => x.Unvan = v ?? ""));
            f.AddRow(
                f.Bind(sehir, x => x.Sehir, (x, v) => x.Sehir = v ?? ""),
                f.Bind(new OndaDatePicker { Label = "Kayıt tarihi" }, x => x.Kayit, (x, v) => x.Kayit = v ?? x.Kayit));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Kredi limiti", Kind = OndaInputKind.Money }, x => x.Limit, (x, v) => x.Limit = v ?? 0),
                f.Bind(new OndaSwitch { Text = "Aktif müşteri" }, x => x.Aktif, (x, v) => x.Aktif = v));
        });
    }

    [Senaryo("Yeni kayıt", "isNew: true yeni kayıt olduğunu bildirir (başlık ve metinler için); mantık aynıdır, eklemeyi siz yaparsınız.")]
    void NewRecord()
    {
        var yeni = new Musteri { Unvan = "", Eposta = "", Sehir = "" };
        bool ok = OndaEditForm<Musteri>.Edit(Form.ActiveForm, yeni, "Yeni müşteri", f =>
        {
            f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan", Required = true }, x => x.Unvan, (x, v) => x.Unvan = v ?? ""));
            f.AddRow(f.Bind(new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email, Required = true }, x => x.Eposta, (x, v) => x.Eposta = v ?? ""));
        }, isNew: true);
        if (ok) OndaToast.Success($"{yeni.Unvan} eklendi.", "Yeni müşteri");
    }

    [Senaryo("Kaydetmeden önce denetle", "Saving olayı doğrulamadan sonra gelir; e.Cancel = true ile kayıt durdurulur ve pencere açık kalır.")]
    void SavingCheck()
    {
        using var f = new OndaEditForm<Musteri>(_musteri) { Title = "Müşteri kartı" };
        f.AddRow(f.Bind(new OndaTextBox { Label = "Kredi limiti", Kind = OndaInputKind.Money }, x => x.Limit, (x, v) => x.Limit = v ?? 0));
        f.Saving += (s, e) =>
        {
            if (f.IsDirty && !OndaMessageBox.Ask(f, "Limit değişikliği kaydedilsin mi?", "Onay"))
                e.Cancel = true;
        };
        f.ShowDialog(Form.ActiveForm);
    }

    [Senaryo("Değişiklik takibi", "IsDirty ilk değerden fark olup olmadığını söyler; başlıkta • görünür, kapatırken kayıp uyarısı çıkar (UnsavedMessage).")]
    void Dirty()
    {
        using var f = new OndaEditForm<Musteri>(_musteri) { Title = "Müşteri kartı", UnsavedMessage = "Değişiklikler kaybolacak. Çıkılsın mı?" };
        f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan" }, x => x.Unvan, (x, v) => x.Unvan = v ?? ""));
        f.FormClosed += (s, e) => OndaToast.Info(f.IsDirty ? "Kapatıldı; değişiklik vardı." : "Değişiklik yoktu.");
        f.ShowDialog(Form.ActiveForm);
    }

    [Senaryo("Geri al / yinele", "EnableUndo açıkken alan değişiklikleri kaydedilir; Ctrl+Z / Ctrl+Y formun her yerinde çalışır.")]
    void Undo()
    {
        using var f = new OndaEditForm<Musteri>(_musteri) { Title = "Ctrl+Z ile geri alın", EnableUndo = true };
        f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan" }, x => x.Unvan, (x, v) => x.Unvan = v ?? ""));
        f.AddRow(f.Bind(new OndaTextBox { Label = "Şehir" }, x => x.Sehir, (x, v) => x.Sehir = v ?? ""));
        f.ShowDialog(Form.ActiveForm);
    }
}
