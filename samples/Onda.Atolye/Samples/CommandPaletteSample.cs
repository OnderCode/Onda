namespace Onda.Atolye.Samples;

sealed class CommandPaletteSample : ActionSample
{
    OndaPanel? _stage;
    readonly OndaCommandPalette _palette = new();

    public override string Title => "Komut paleti";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Ctrl+K ile açılan, yazdıkça süzen arama kutusu: menü komutlarına ve kayıtlara klavyeyle ulaşılır. Komutlar listeyle ya da Provider ile dinamik verilir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaCommandPalette);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("Komut ekle ve aç", "Commands listesine OndaCommand (metin, eylem, grup, ikon) eklenir; Show(form) açar.")]
    void Basic()
    {
        _palette.Commands.Clear();
        _palette.Commands.Add(new OndaCommand("Yeni fatura", () => OndaToast.Success("Yeni fatura"), "Oluştur", ""));
        _palette.Commands.Add(new OndaCommand("Yeni müşteri", () => OndaToast.Success("Yeni müşteri"), "Oluştur", ""));
        _palette.Commands.Add(new OndaCommand("Ayarlar", () => OndaToast.Success("Ayarlar"), "Git", ""));
        _palette.Show(_stage!.FindForm()!);
    }

    [Senaryo("Kısayol tuşu", "Attach(form, tuş): formun her yerinde kısayolla palet açılır. Varsayılan Ctrl+K; Atölye Ctrl+K'yi kendisi kullandığı için burada Ctrl+Shift+K.")]
    void Hotkey()
    {
        _palette.Detach();
        _palette.Attach(_stage!.FindForm()!, Keys.Control | Keys.Shift | Keys.K);
        OndaToast.Success("Şimdi Ctrl+Shift+K'ye basın.");
    }

    public override void Unload() => _palette.Detach();

    [Senaryo("Kısayol, ipucu ve anahtar sözcük", "Shortcut, Hint ve Keywords: sağda tuş, altta ipucu gösterilir; anahtar sözcükler aramada bulunur.")]
    void Details()
    {
        _palette.Commands.Clear();
        _palette.Commands.Add(new OndaCommand("Kaydet", () => OndaToast.Success("Kaydedildi"), "Dosya", "")
        {
            Shortcut = Keys.Control | Keys.S,
            Hint = "Açık kaydı kaydeder",
            Keywords = "sakla yedek",
        });
        _palette.Commands.Add(new OndaCommand("Yazdır", () => OndaToast.Info("Yazdırılıyor"), "Dosya", "") { Shortcut = Keys.Control | Keys.P });
        _palette.Show(_stage!.FindForm()!);
    }

    [Senaryo("Dinamik sonuçlar (Provider)", "Provider yazılan metne göre komut üretir: kayıt aramaları için.")]
    void Provider()
    {
        string[] customers = { "Ege Yapı", "Marmara Hırdavat", "Akdeniz Boya", "Karadeniz Nakliyat" };
        _palette.Commands.Clear();
        _palette.Provider = text => customers
            .Where(c => c.Contains(text ?? "", StringComparison.CurrentCultureIgnoreCase))
            .Select(c => new OndaCommand(c, () => OndaToast.Info(c + " açıldı"), "Müşteriler", ""));
        _palette.Show(_stage!.FindForm()!);
    }

    [Senaryo("Çalışınca olay", "Executed: hangi komutun seçildiğini tek yerden verir; Recent son kullanılanları tutar.")]
    void Executed()
    {
        _palette.Executed += (_, e) => OndaToast.Info("Çalıştı: " + e.Command.Text);
        OndaToast.Success("Paleti açıp bir komut seçin (Komut ekle senaryosu).");
    }

    [Senaryo("Metinleri özelleştir", "Placeholder, FooterText ve EmptyText paletin yazılarını değiştirir.")]
    void Texts()
    {
        _palette.Placeholder = "Ne yapmak istersiniz?";
        _palette.FooterText = "↑↓ gezin  Enter seç  Esc kapat";
        _palette.EmptyText = "Eşleşen komut yok";
        _palette.Show(_stage!.FindForm()!);
    }
}
