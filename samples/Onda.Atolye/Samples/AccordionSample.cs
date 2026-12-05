namespace Onda.Atolye.Samples;

sealed class AccordionSample : Sample<OndaAccordion>
{
    public override string Title => "Akordeon";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Başlığa tıklanınca açılıp kapanan bölümler. Uzun formları ve ayar sayfalarını düzenli tutar; başlıkta ikon, alt yazı ve rozet gösterilebilir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Sections", "SingleExpand", "AllowReorder", "FocusedIndex" };

    static OndaPanel Content(string text)
    {
        var p = new OndaPanel { Height = 70 };
        p.Controls.Add(new OndaLabel { Text = text, Location = new Point(18, 12), AutoSize = true });
        return p;
    }

    protected override OndaAccordion Create(OndaPanel stage)
    {
        var acc = new OndaAccordion { Location = new Point(24, 16), Size = new Size(520, 300) };
        acc.Sections.Add(new OndaAccordionSection("Genel bilgiler", Content("Ünvan, vergi no, kategori"), expanded: true) { Subtitle = "Unvan ve vergi bilgileri", Icon = "" });
        acc.Sections.Add(new OndaAccordionSection("Adres bilgileri", Content("Fatura ve sevkiyat adresleri")) { Subtitle = "Adresler", Icon = "" });
        acc.Sections.Add(new OndaAccordionSection("Banka bilgileri", Content("IBAN ve hesap sahibi")) { Subtitle = "Ödeme hesapları", Icon = "" });
        stage.Controls.Add(acc);
        return acc;
    }

    [Senaryo("Bölüm ekle", "Sections.Add(new OndaAccordionSection(başlık, içerik, expanded)) yeni bölüm ekler.")]
    void AddSection() => C.Sections.Add(new OndaAccordionSection("Notlar", Content("Yalnız ekip içinde görünür"), expanded: true) { Icon = "" });

    [Senaryo("Tümünü aç / kapat", "ExpandAll ve CollapseAll hepsini; Expand(i), Collapse(i), Toggle(i) tek bölümü kodla yönetir.")]
    void ExpandCollapse()
    {
        if (C.Sections.Any(s => !s.Expanded)) C.ExpandAll();
        else C.CollapseAll();
    }

    [Senaryo("Tek seferde bir bölüm", "SingleExpand açıkken yeni bir bölüm açılınca diğerleri kapanır.")]
    void Single()
    {
        C.SingleExpand = true;
        C.CollapseAll();
        C.Expand(0);
    }

    [Senaryo("Açılıp kapanmayı dinle", "SectionExpandedChanged hangi bölümün hangi duruma geçtiğini bildirir.")]
    void ExpandedChanged()
    {
        C.SectionExpandedChanged += (s, e) =>
            OndaToast.Info($"\"{e.Section.Title}\" {(e.Section.Expanded ? "açıldı" : "kapandı")}.");
        OndaToast.Success("Şimdi bir başlığa tıklayın.");
    }

    [Senaryo("Rozet göster", "Badge başlığın sağında kısa bir etiket gösterir (kayıt sayısı, \"Yeni\" gibi).")]
    void Badge() => C.Sections[2].Badge = "2 hesap";

    [Senaryo("Bölümleri sürükleyerek sırala", "AllowReorder başlığı sürükleyerek (ya da Ctrl+Shift+↑/↓ ile) sıralamayı açar; SectionsReordered bildirir.")]
    void Reorder()
    {
        C.AllowReorder = true;
        C.SectionsReordered += (s, e) => OndaToast.Info($"{e.Section.Title}: {e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya");
        OndaToast.Success("Bir başlığı tutup sürükleyin.");
    }
}
