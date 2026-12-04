namespace Onda.Demo.Pages;

/// <summary>Etiketleme kutusu: sipariş detayında yorum akışı; @ ile kişi, # ile kayıt etiketlenir.</summary>
sealed class MentionPage : PageBase
{
    readonly OndaCard _card = new() { Title = "Yorumlar · SS-2026-001187", Icon = "" };
    readonly OndaCard _info = new() { Title = "Nasıl çalışır", Icon = "" };
    readonly OndaTimeline _timeline = new() { NewestFirst = true, ShowUser = true, MaxDescriptionLines = 3 };
    readonly OndaMentionBox _box = new() { MaxLength = 400 };
    readonly OndaLabel _help = new() { Style = OndaLabelStyle.Muted, AutoSize = false };
    readonly OndaLabel _markupTitle = new() { Style = OndaLabelStyle.Strong, Text = "Son gönderilenin saklanan biçimi" };
    readonly OndaLabel _markup = new() { Style = OndaLabelStyle.Code, Text = "Henüz yorum gönderilmedi." };
    readonly OndaLabel _mentions = new() { Style = OndaLabelStyle.Caption, Text = "" };
    readonly OndaSwitch _readOnly = new() { Text = "Salt okunur", Width = 160 };
    readonly OndaButton _fill = new() { Text = "Örnek yorum yaz", Kind = OndaButtonKind.Soft, Width = 150 };

    public MentionPage() : base("Yorum ve etiketleme",
        "Kutuya @ yazıp kişi, # yazıp kayıt seçin. Etiket çip olur, Backspace ile tek hamlede silinir. Ctrl+Enter ya da Gönder ile akışa eklenir.")
    {
        _box.AddSource('@', new[]
        {
            new OndaMentionItem("u12", "Ayşe Demir", "Satış müdürü"),
            new OndaMentionItem("u17", "Mehmet Aydın", "Finans"),
            new OndaMentionItem("u21", "İbrahim Kaya", "Depo sorumlusu"),
            new OndaMentionItem("u23", "Elif Yıldız", "Satın alma"),
            new OndaMentionItem("u31", "Can Aksoy", "Muhasebe"),
            new OndaMentionItem("u35", "Işıl Özkan", "Müşteri hizmetleri"),
            new OndaMentionItem("u40", "Özgür Şahin", "Lojistik"),
        });
        _box.AddSource('#', new[]
        {
            new OndaMentionItem("SS-001187", "SS-2026-001187", "Satış siparişi · Ege Yapı", ""),
            new OndaMentionItem("FTR-004218", "FTR-2026-004218", "Fatura · Vade 30 gün", ""),
            new OndaMentionItem("IRS-009911", "IRS-2026-009911", "İrsaliye · Sevk edildi", ""),
            new OndaMentionItem("TKL-000931", "TKL-2026-000931", "Teklif · Kabul edildi", ""),
        });

        var now = DateTime.Now;
        _timeline.Items.AddRange(new[]
        {
            new OndaTimelineItem(now.AddDays(-2).AddHours(-3), "Yorum eklendi", "Teklif TKL-2026-000931 müşteri tarafından onaylandı, siparişe çevirdim.", OndaTimelineKind.Info, "Ayşe Demir"),
            new OndaTimelineItem(now.AddDays(-1).AddHours(-1), "Yorum eklendi", "İrsaliye IRS-2026-009911 için depo çıkışını yarın sabaha alabiliriz.", OndaTimelineKind.Info, "İbrahim Kaya"),
            new OndaTimelineItem(now.AddMinutes(-42), "Yorum eklendi", "Vade koşulu 30 gün olarak kaldı; finans onayı bekliyoruz.", OndaTimelineKind.Neutral, "Can Aksoy"),
        });

        _box.Submit += (_, e) =>
        {
            string who = e.Mentions.Count > 0 ? "Siz · " + string.Join(", ", e.Mentions.Select(m => m.Display).Distinct()) : "Siz";
            _timeline.Items.Add(new OndaTimelineItem(DateTime.Now, "Yorum eklendi", e.PlainText, OndaTimelineKind.Info, who));
            _timeline.ScrollToTop();
            _markup.Text = e.Markup;
            _mentions.Text = e.Mentions.Count == 0 ? "Etiket yok." : e.Mentions.Count + " etiket: " + string.Join(" · ", e.Mentions.Select(m => $"{m.Display} ({m.Id})"));
            _box.Clear();
            Relayout();
        };
        _readOnly.CheckedChanged += (_, _) => _box.ReadOnly = _readOnly.Checked;
        _fill.Click += (_, _) => _box.FromMarkup("@[Mehmet Aydın](u:u17) fatura #[FTR-2026-004218](r:FTR-004218) için onayını bekliyoruz, @[Elif Yıldız](u:u23) da irsaliyeyi kontrol etsin.");

        _help.Text = "• @ → kişi önerileri (avatarlı, “ibrahim” yazınca İbrahim bulunur)\n• # → kayıt önerileri (sipariş, fatura, irsaliye)\n• ↑ ↓ ile gez, Enter / Tab ile seç, Esc ile kapat\n• Ctrl+Enter gönderir, Enter yeni satır açar\n• Ctrl+Z / Ctrl+Y geri al / yinele";

        _card.Controls.AddRange(new Control[] { _timeline, _box });
        _info.Controls.AddRange(new Control[] { _help, _markupTitle, _markup, _mentions, _readOnly, _fill });
        Controls.AddRange(new Control[] { _card, _info });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int left = (int)((r.Width - Gap) * 0.60f);
        int right = r.Width - Gap - left;
        _card.SetBounds(r.X, r.Y, left, r.Height);
        int top = _card.ContentTop;
        int boxH = 150;
        _box.SetBounds(18, _card.Height - boxH - 18, left - 36, boxH);
        _timeline.SetBounds(6, top, left - 12, Math.Max(100, _box.Top - top - 12));

        _info.SetBounds(r.X + left + Gap, r.Y, right, Math.Min(r.Height, 490));
        int it = _info.ContentTop, iw = right - 36;
        _help.SetBounds(18, it, iw, 132);
        _readOnly.Location = new Point(18, it + 144);
        _fill.Location = new Point(18 + 170, it + 140);
        _markupTitle.Location = new Point(18, it + 192);
        _markup.SetBounds(18, it + 218, iw, 90);
        _mentions.SetBounds(18, it + 316, iw, 60);
    }
}
