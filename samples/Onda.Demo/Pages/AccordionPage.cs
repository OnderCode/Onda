namespace Onda.Demo.Pages;

/// <summary>Akordeon ve zaman çizgisi: solda bölümlere ayrılmış tedarikçi kartı formu, sağda faturanın geçmişi.</summary>
sealed class AccordionPage : PageBase
{
    readonly OndaAccordion _acc = new() { Name = "accordion" };
    readonly OndaTimeline _timeline = new() { Name = "timeline" };
    readonly OndaCard _historyCard = new() { Title = "Fatura geçmişi · FTR-2026-004218", Icon = "" };
    readonly OndaButton _expandAll = new() { Text = "Tümünü aç", Kind = OndaButtonKind.Soft, Width = 120 };
    readonly OndaButton _collapseAll = new() { Text = "Tümünü kapat", Kind = OndaButtonKind.Soft, Width = 130 };
    readonly OndaSwitch _single = new() { Text = "Tek seferde bir bölüm", Width = 230 };
    readonly OndaButton _add = new() { Text = "Etkinlik ekle", Icon = "", Kind = OndaButtonKind.Soft, Width = 140 };
    readonly OndaButton _many = new() { Text = "1.000 kayıt", Kind = OndaButtonKind.Soft, Width = 112 };
    readonly OndaButton _clear = new() { Text = "Temizle", Kind = OndaButtonKind.Soft, Width = 92 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    int _seq;

    public AccordionPage() : base("Açılır bölümler ve zaman akışı",
        "Bölüm başlığına tıklayın (Space/Enter, ↑/↓). Başlığı tutup sürükleyerek sıralayın; klavyede Ctrl+Shift+↑/↓. Sağda faturanın etkinlik akışı.")
    {
        _acc.Sections.Add(new OndaAccordionSection("Genel bilgiler", Form(2,
            new OndaTextBox { Label = "Tedarikçi kodu", Text = "320.01.0017" },
            new OndaTextBox { Label = "Unvan", Text = "Ege Yapı Malzemeleri Ltd. Şti." },
            new OndaTextBox { Label = "Vergi no", Text = "1234567890" },
            new OndaTextBox { Label = "Vergi dairesi", Text = "Konak" }), expanded: true)
        { Subtitle = "Unvan, vergi bilgileri ve kategori", Icon = "" });

        _acc.Sections.Add(new OndaAccordionSection("Adres bilgileri", Form(2,
            new OndaTextBox { Label = "Fatura adresi", Text = "Kemeraltı Cd. No:18" },
            new OndaTextBox { Label = "İlçe / Şehir", Text = "Konak / İzmir" },
            new OndaTextBox { Label = "Telefon", Kind = OndaInputKind.Phone, Text = "02324445566" },
            new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email, Text = "muhasebe@egeyapi.example" }))
        { Subtitle = "Fatura ve sevkiyat adresleri", Icon = "" });

        _acc.Sections.Add(new OndaAccordionSection("Banka bilgileri", Form(1,
            new OndaTextBox { Label = "IBAN (TL)", Kind = OndaInputKind.Iban, Text = "TR330006100519786457841326" },
            new OndaTextBox { Label = "IBAN (EUR)", Kind = OndaInputKind.Iban, Text = "TR640001500158007294128834" }))
        { Subtitle = "Ödeme yapılacak hesaplar", Icon = "", Badge = "2 hesap" });

        _acc.Sections.Add(new OndaAccordionSection("Notlar", Form(1,
            new OndaTextBox { Label = "Dahili not", Text = "Vadesi geçen iki fatura için ödeme sözü alındı. Ayın 25'inde yeniden aranacak." }))
        { Subtitle = "Yalnız ekip içinde görünür", Icon = "" });

        _acc.SectionExpandedChanged += (_, e) => _hint.Text = $"“{e.Section.Title}” bölümü {(e.Section.Expanded ? "açıldı" : "kapandı")}.";
        _acc.SectionsReordered += (_, e) => _hint.Text = $"“{e.Section.Title}” bölümü {e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya taşındı.";
        _single.CheckedChanged += (_, _) => _acc.SingleExpand = _single.Checked;
        _expandAll.Click += (_, _) => _acc.ExpandAll();
        _collapseAll.Click += (_, _) => _acc.CollapseAll();

        FillTimeline();
        _timeline.ItemClick += (_, e) => _hint.Text = $"“{e.Item.Title}” seçildi.";
        _add.Click += (_, _) => AddEvent();
        _many.Click += (_, _) => LoadMany();
        _clear.Click += (_, _) => { _timeline.Items.Clear(); _hint.Text = "Akış temizlendi."; };

        _historyCard.Controls.AddRange(new Control[] { _timeline, _add, _many, _clear });
        Controls.AddRange(new Control[] { _expandAll, _collapseAll, _single, _hint, _acc, _historyCard });
    }

    /// <summary>Alanları <paramref name="cols"/> sütunda dizen, genişlik değişince kendini yeniden yerleştiren içerik paneli.</summary>
    static Control Form(int cols, params OndaTextBox[] fields)
    {
        var p = new OndaPanel { UseSurface = true };
        foreach (var f in fields) p.Controls.Add(f);
        int rows = (fields.Length + cols - 1) / cols;
        int fh = fields[0].Height;
        p.Height = rows * fh + (rows - 1) * 12;
        void Lay()
        {
            int w = (p.Width - 14 * (cols - 1)) / cols;
            for (int i = 0; i < fields.Length; i++)
                fields[i].SetBounds(i % cols * (w + 14), i / cols * (fh + 12), w, fh);
        }
        p.Resize += (_, _) => Lay();
        p.Width = 520;
        Lay();
        return p;
    }

    void FillTimeline()
    {
        var now = DateTime.Now;
        DateTime At(int daysAgo, int h, int m) => now.Date.AddDays(-daysAgo).AddHours(h).AddMinutes(m);
        _timeline.Items.AddRange(new[]
        {
            new OndaTimelineItem(At(17, 10, 30), "Teklif kabul edildi", "Müşteri teklif TKL-2026-000931'i e-posta ile onayladı.", OndaTimelineKind.Success, "Ayşe Kaya"),
            new OndaTimelineItem(At(14, 15, 5), "Satış siparişi oluşturuldu", "SS-2026-001187 · 12 kalem · Genel toplam 184.250,00 ₺", OndaTimelineKind.Info, "Ayşe Kaya"),
            new OndaTimelineItem(At(3, 9, 12), "Fatura oluşturuldu", "Satış siparişinden otomatik üretildi. Vade 30 gün, KDV %20.", OndaTimelineKind.Info, "Sistem"),
            new OndaTimelineItem(At(3, 9, 40), "Onaya gönderildi", "Onaylayıcı: Mehmet Demir (Finans Müdürü).", OndaTimelineKind.Info, "Ayşe Kaya"),
            new OndaTimelineItem(At(1, 11, 5), "Onaylandı", "Vade koşulları gözden geçirildi: 30 gün vadeli, bu fatura için erken ödeme iskontosu uygulanmayacak. Tutar; sipariş mutabakatı ve irsaliye eşleşmesiyle doğrulandı. Muhasebe fişi otomatik oluşturulacak ve cari hesaba işlenecek.", OndaTimelineKind.Success, "Mehmet Demir"),
            new OndaTimelineItem(At(1, 11, 20), "E-fatura gönderildi", "GİB entegratörü üzerinden iletildi. ETTN: 8f3c1d52-77aa-4c0e-9b61-0d2a5e4c91f7", OndaTimelineKind.Success, "Sistem"),
            new OndaTimelineItem(At(1, 16, 48), "Müşteri faturayı görüntüledi", "", OndaTimelineKind.Neutral, ""),
            new OndaTimelineItem(now.AddHours(-2).AddMinutes(-20), "Kısmi ödeme alındı", "92.125,00 ₺ havale ile tahsil edildi. Kalan bakiye 92.125,00 ₺.", OndaTimelineKind.Success, "Banka mutabakatı"),
            new OndaTimelineItem(now.AddMinutes(-25), "Vade hatırlatması gönderildi", "Kalan bakiye için müşteriye e-posta ile hatırlatma yapıldı.", OndaTimelineKind.Warning, "Sistem"),
            new OndaTimelineItem(now.AddMinutes(-3), "İade talebi oluşturuldu", "Müşteri 4. ve 7. kalemlerin hasarlı teslim edildiğini bildirdi. İade kabulü için depo onayı bekleniyor.", OndaTimelineKind.Danger, "Elif Yıldız"),
        });
    }

    void AddEvent()
    {
        string[] titles = { "Yorum eklendi", "Belge yüklendi", "Ödeme planı güncellendi", "Hatırlatma gönderildi", "Not düşüldü" };
        string[] users = { "Ayşe Kaya", "Mehmet Demir", "Elif Yıldız", "Can Aksoy" };
        var kinds = new[] { OndaTimelineKind.Info, OndaTimelineKind.Success, OndaTimelineKind.Warning, OndaTimelineKind.Neutral };
        int n = _seq++;
        _timeline.Items.Add(new OndaTimelineItem(DateTime.Now, titles[n % titles.Length], "Yeni kayıt: etkinlik akışının en üstünde kayarak belirir.", kinds[n % kinds.Length], users[n % users.Length]));
        _timeline.ScrollToTop();
    }

    void LoadMany()
    {
        string[] titles = { "Stok hareketi", "Cari bakiye güncellendi", "Fatura satırı düzeltildi", "Belge arşivlendi", "Onay isteği", "Ödeme eşleştirildi" };
        var kinds = new[] { OndaTimelineKind.Info, OndaTimelineKind.Success, OndaTimelineKind.Warning, OndaTimelineKind.Neutral, OndaTimelineKind.Danger };
        var now = DateTime.Now;
        var list = new List<OndaTimelineItem>();
        for (int i = 0; i < 1000; i++)
            list.Add(new OndaTimelineItem(now.AddMinutes(-i * 47 - 5), titles[i % titles.Length] + " #" + (1000 - i),
                i % 4 == 0 ? "Sistem tarafından otomatik işlendi; ayrıntılar belge kaydında tutulur." : "", kinds[i % kinds.Length], i % 3 == 0 ? "Sistem" : "Ayşe Kaya"));
        _timeline.Items.Clear();
        _timeline.Items.AddRange(list);
        _hint.Text = "1.000 kayıt yüklendi; yalnız görünen satırlar çizilir.";
    }

    protected override void LayoutPage(Rectangle r)
    {
        int left = (int)((r.Width - Gap) * 0.56f);
        int right = r.Width - Gap - left;
        _expandAll.Location = new Point(r.X, r.Y);
        _collapseAll.Location = new Point(r.X + _expandAll.Width + 10, r.Y);
        _single.Location = new Point(_collapseAll.Right + 18, r.Y + 5);
        _hint.Location = new Point(r.X + 2, r.Y + 46);
        _acc.SetBounds(r.X, r.Y + 74, left, Math.Max(160, r.Height - 74));
        _historyCard.SetBounds(r.X + left + Gap, r.Y, right, r.Height);
        int top = _historyCard.ContentTop;
        _timeline.SetBounds(6, top, _historyCard.Width - 12, Math.Max(120, _historyCard.Height - top - 64));
        int by = _historyCard.Height - 52;
        _add.Location = new Point(18, by);
        _many.Location = new Point(_add.Right + 10, by);
        _clear.Location = new Point(_many.Right + 10, by);
    }
}
