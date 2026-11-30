namespace Onda.Demo.Pages;

/// <summary>Bildirim merkezi: üst çubukta zil ve açılır panel; solda bildirim üreten düğmeler, sağda olay günlüğü.</summary>
sealed class NotificationsPage : PageBase
{
    const int BarH = 64;

    readonly OndaNotificationCenter _center = new() { MaxItems = 60 };
    readonly OndaNotificationBell _bell = new() { Name = "bell" };

    /// <summary>Ekran turu (--tour) için zil.</summary>
    internal OndaNotificationBell DemoBell => _bell;
    readonly OndaCard _bar = new() { Name = "topBar" };
    readonly OndaLabel _barTitle = new() { Text = "Satın alma portalı", Style = OndaLabelStyle.Title };
    readonly OndaLabel _barHint = new() { Text = "Siparişler  ·  Faturalar  ·  Depo", Style = OndaLabelStyle.Muted };
    readonly OndaAvatar _me = new() { FullName = "İlker Şahin", AvatarSize = 34, Presence = OndaPresence.Online };

    readonly OndaCard _gen = new() { Title = "Bildirim üret", Icon = "" };
    readonly OndaButton _order = new() { Text = "Yeni sipariş geldi", Kind = OndaButtonKind.Soft };
    readonly OndaButton _payment = new() { Text = "Ödeme gecikti", Kind = OndaButtonKind.Soft };
    readonly OndaButton _stock = new() { Text = "Stok azaldı", Kind = OndaButtonKind.Soft };
    readonly OndaButton _leave = new() { Text = "İzin talebi onay bekliyor", Kind = OndaButtonKind.Soft };
    readonly OndaSwitch _toast = new() { Text = "Yeni bildirimde toast da göster" };
    readonly OndaButton _markAll = new() { Text = "Hepsini okundu say", Kind = OndaButtonKind.Outline };
    readonly OndaButton _clear = new() { Text = "Listeyi temizle", Kind = OndaButtonKind.Outline };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };

    readonly OndaCard _logCard = new() { Title = "Olay günlüğü", Icon = "" };
    readonly OndaTimeline _log = new() { Name = "log", ShowUser = false, MaxDescriptionLines = 2 };

    int _orderSeq = 1224, _paySeq = 4103, _stockSeq, _leaveSeq;
    int _lastUnread = -1;

    public NotificationsPage() : base("Bildirim merkezi",
        "Sağ üstteki zile tıklayın (ya da Enter/Boşluk). Panelde ↑/↓ ile gezin, Enter tıklar, Delete kaldırır, Boşluk okundu/okunmadı yapar, Esc kapatır.")
    {
        _bell.Center = _center;
        SeedSamples();
        _lastUnread = _center.UnreadCount;

        _order.Click += (_, _) => _center.Add(NewOrder());
        _payment.Click += (_, _) => _center.Add(NewPayment());
        _stock.Click += (_, _) => _center.Add(NewStock());
        _leave.Click += (_, _) => _center.Add(NewLeave());
        _toast.CheckedChanged += (_, _) => _center.ShowToastOnAdd = _toast.Checked;
        _markAll.Click += (_, _) => _center.MarkAllRead();
        _clear.Click += (_, _) => { _center.Clear(); Log("Liste temizlendi", "", OndaTimelineKind.Neutral); };

        _center.Added += (_, e) => Log("Bildirim geldi: " + e.Notification.Title, e.Notification.Text, ToTimeline(e.Notification.Kind));
        _center.ItemClick += (_, e) => Log("Tıklandı: " + e.Notification.Title, "Bildirim okundu olarak işaretlendi; uygulama ilgili kayda gidebilir.", OndaTimelineKind.Info);
        _center.ActionClick += (_, e) => Log(e.Notification.ActionText + ": " + e.Notification.Title, "Eylem düğmesine basıldı.", OndaTimelineKind.Success);
        _center.Changed += (_, _) =>
        {
            int n = _center.UnreadCount;
            if (n == _lastUnread) return;
            Log("Okunmamış sayısı değişti", _lastUnread + " → " + n, OndaTimelineKind.Neutral);
            _lastUnread = n;
        };
        _bell.PanelOpened += (_, _) => _hint.Text = "Panel açık.";
        _bell.PanelClosed += (_, _) => _hint.Text = "Panel kapandı.";

        _log.Items.Add(new OndaTimelineItem(DateTime.Now, "Günlük başladı", "Zilin ve panelin olayları burada sıralanır.", OndaTimelineKind.Neutral));

        _bar.Controls.AddRange(new Control[] { _barTitle, _barHint, _bell, _me });
        _gen.Controls.AddRange(new Control[] { _order, _payment, _stock, _leave, _toast, _markAll, _clear });
        _logCard.Controls.Add(_log);
        Controls.AddRange(new Control[] { _bar, _gen, _logCard, _hint });
    }

    // ---------------- Örnek veri ----------------

    void SeedSamples()
    {
        var now = DateTime.Now;
        DateTime Yesterday(int h, int m) => now.Date.AddDays(-1).AddHours(h).AddMinutes(m);
        _center.Items.Add(new OndaNotification("Yeni sipariş: SS-2026-001224", "Anadolu Metal Sanayi 48 kalem sipariş verdi. Genel toplam 312.480,00 ₺.", OndaMessageKind.Info, now.AddMinutes(-2)) { Sender = "Ayşe Kaya" });
        _center.Items.Add(new OndaNotification("Ödeme gecikti", "FTR-2026-004102 faturasının vadesi 6 gün geçti. Kalan bakiye 92.125,00 ₺.", OndaMessageKind.Error, now.AddMinutes(-40)) { Sender = "Muhasebe", ActionText = "Hatırlat" });
        _center.Items.Add(new OndaNotification("Stok azaldı", "M8×40 cıvata stoğu asgari seviyenin altına düştü (120 / 500 adet).", OndaMessageKind.Warning, now.AddHours(-3)) { Sender = "Depo" });
        _center.Items.Add(new OndaNotification("İzin talebi onay bekliyor", "Zeynep Kaya 15–19 Aralık arasında yıllık izin talep etti.", OndaMessageKind.Info, now.AddHours(-5)) { Sender = "Zeynep Kaya", ActionText = "Onayla" });
        _center.Items.Add(new OndaNotification("Fatura onaylandı", "FTR-2026-004218 Finans Müdürü tarafından onaylandı ve GİB'e iletildi.", OndaMessageKind.Success, Yesterday(16, 20)) { Sender = "Mehmet Demir", IsRead = true });
        _center.Items.Add(new OndaNotification("Sevkiyat teslim edildi", "İzmir deposundan çıkan 3 palet, Karadeniz Plastik'e teslim edildi.", OndaMessageKind.Success, Yesterday(9, 5)) { IsRead = true });
        _center.Items.Add(new OndaNotification("Tedarikçi sözleşmesi yenilendi", "Ege Ambalaj Ltd. ile 12 aylık fiyat anlaşması 1 Ocak'tan itibaren geçerli.", OndaMessageKind.Info, now.AddDays(-4)) { Sender = "Elif Yıldız", IsRead = true });
        _center.Items.Add(new OndaNotification("Sistem bakımı tamamlandı", "Gece 02:00 bakımı sorunsuz tamamlandı; kesinti yaşanmadı.", OndaMessageKind.Info, now.AddDays(-12)) { IsRead = true });
    }

    OndaNotification NewOrder()
    {
        string[] firms = { "Anadolu Metal Sanayi", "Ege Ambalaj Ltd.", "Marmara Lojistik A.Ş.", "Karadeniz Plastik" };
        int n = _orderSeq++;
        return new OndaNotification("Yeni sipariş: SS-2026-00" + n, $"{firms[n % firms.Length]} {12 + n % 40} kalem sipariş verdi.", OndaMessageKind.Info) { Sender = "Ayşe Kaya", ActionText = "Siparişi aç" };
    }

    OndaNotification NewPayment()
    {
        int n = _paySeq++;
        return new OndaNotification("Ödeme gecikti", $"FTR-2026-00{n} faturasının vadesi {2 + n % 9} gün geçti. Kalan bakiye {(40 + n % 90) * 1000:N0} ₺.", OndaMessageKind.Error) { Sender = "Muhasebe", ActionText = "Hatırlat" };
    }

    OndaNotification NewStock()
    {
        string[] parts = { "M8×40 cıvata", "Hidrolik hortum 1/2\"", "Rulman 6204-2RS", "Koli bandı 48 mm" };
        int n = _stockSeq++;
        return new OndaNotification("Stok azaldı", $"{parts[n % parts.Length]} stoğu asgari seviyenin altına düştü ({40 + n * 7} / 500 adet).", OndaMessageKind.Warning) { Sender = "Depo" };
    }

    OndaNotification NewLeave()
    {
        string[] people = { "Zeynep Kaya", "Can Aksoy", "Burak Çelik", "Elif Yıldız" };
        int n = _leaveSeq++;
        string who = people[n % people.Length];
        return new OndaNotification("İzin talebi onay bekliyor", $"{who} {10 + n} Aralık'tan başlayarak 3 gün yıllık izin talep etti.", OndaMessageKind.Info) { Sender = who, ActionText = "Onayla" };
    }

    static OndaTimelineKind ToTimeline(OndaMessageKind k) => k switch
    {
        OndaMessageKind.Success => OndaTimelineKind.Success,
        OndaMessageKind.Warning => OndaTimelineKind.Warning,
        OndaMessageKind.Error => OndaTimelineKind.Danger,
        _ => OndaTimelineKind.Info,
    };

    void Log(string title, string text, OndaTimelineKind kind)
    {
        _log.Items.Add(new OndaTimelineItem(DateTime.Now, title, text, kind));
        _log.ScrollToTop();
    }

    // ---------------- Yerleşim ----------------

    protected override void LayoutPage(Rectangle r)
    {
        _bar.SetBounds(r.X, r.Y, r.Width, BarH);
        _barTitle.Location = new Point(20, (BarH - _barTitle.Height) / 2);
        _barHint.Location = new Point(_barTitle.Right + 22, (BarH - _barHint.Height) / 2 + 1);
        _me.Location = new Point(_bar.Width - 18 - _me.Width, (BarH - _me.Height) / 2);
        _bell.Location = new Point(_me.Left - 12 - _bell.Width, (BarH - _bell.Height) / 2);

        int top = r.Y + BarH + Gap;
        int leftW = 330;
        int h = Math.Max(240, r.Height - BarH - Gap - 28);
        _gen.SetBounds(r.X, top, leftW, h);
        _logCard.SetBounds(r.X + leftW + Gap, top, r.Width - leftW - Gap, h);
        _hint.Location = new Point(r.X + 2, r.Bottom - 20);

        int y = _gen.ContentTop;
        int w = leftW - 36;
        foreach (var b in new[] { _order, _payment, _stock, _leave })
        {
            b.SetBounds(18, y, w, b.Height);
            y += b.Height + 8;
        }
        y += 6;
        _toast.SetBounds(18, y, w, _toast.Height);
        y += _toast.Height + 16;
        int half = (w - 10) / 2;
        _markAll.SetBounds(18, y, half, _markAll.Height);
        _clear.SetBounds(18 + half + 10, y, w - half - 10, _clear.Height);

        int lt = _logCard.ContentTop;
        _log.SetBounds(6, lt, _logCard.Width - 12, Math.Max(120, _logCard.Height - lt - 10));
    }
}
