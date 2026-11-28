#if ONDA_PRO
namespace Onda.Demo.Pages;

/// <summary>İş panosu: teknik servis talepleri. Kartları sürükleyin, Ctrl+oklarla taşıyın, arayın.</summary>
sealed class KanbanPage : PageBase
{
    const string Me = "Selin Aksoy";

    readonly OndaKanban _board = new();
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", Placeholder = "Talep, müşteri veya etiket ara…", ShowClearButton = true };
    readonly OndaSwitch _mine = new() { Text = "Yalnız benim kartlarım", Width = 240 };
    int _nextId = 1062;

    public KanbanPage() : base("İş panosu", "Teknik servis talepleri. Kartı sürükleyip kolonlar arasında taşıyın; seçili kartta Ctrl+←/→ kolon, Ctrl+↑/↓ sıra değiştirir.")
    {
        var gray = Color.FromArgb(120, 130, 148);
        _board.Columns.Add(new OndaKanbanColumn("new", "Yeni", gray));
        _board.Columns.Add(new OndaKanbanColumn("review", "İnceleniyor", Color.FromArgb(79, 124, 201)));
        _board.Columns.Add(new OndaKanbanColumn("parts", "Parça bekleniyor", Color.FromArgb(214, 140, 52)) { WipLimit = 4 });
        _board.Columns.Add(new OndaKanbanColumn("repair", "Onarımda", Color.FromArgb(140, 98, 198)) { WipLimit = 3 });
        _board.Columns.Add(new OndaKanbanColumn("ready", "Teslime hazır", Color.FromArgb(86, 166, 96)));
        _board.Columns.Add(new OndaKanbanColumn("done", "Teslim edildi", Color.FromArgb(104, 120, 142)) { Collapsed = true });
        Seed();

        _search.TextChanged += (_, _) => _board.SearchText = _search.Text.Trim();
        _mine.CheckedChanged += (_, _) =>
        {
            _board.Filter = _mine.Checked ? c => c.Assignee == Me : null;
        };

        _board.AddCardRequested += (_, e) =>
        {
            var card = new OndaKanbanCard("SRV-" + _nextId++, "Yeni servis talebi", e.Column.Key) { Description = "Müşteri ve arıza bilgisini girin", Order = -1 };
            _board.Cards.Add(card);
            _board.MoveCard(card, e.Column.Key, 0);
            _board.SelectedCard = card;
            _board.EnsureVisible(card);
            OndaToast.Info("Yeni talep oluşturuldu: " + card.Id);
        };
        _board.CardMoving += (_, e) =>
        {
            if (e.FromColumnKey == "done" && e.ToColumnKey != "done")
            {
                e.Cancel = true;
                OndaToast.Warning("Teslim edilen talep yeniden açılamaz.", e.Card.Id);
            }
        };
        _board.CardMoveRejected += (_, e) =>
        {
            if (e.Reason == OndaKanbanRejectReason.WipLimit)
                OndaToast.Warning($"“{e.Target.Title}” kolonunun iş sınırı ({e.Target.WipLimit}) dolu.", "İş sınırı");
            else
                OndaToast.Warning("Bu kolona kart bırakılamaz.", e.Target.Title);
        };
        _board.CardMoved += (_, e) =>
        {
            if (e.FromColumnKey != e.ToColumnKey)
                OndaToast.Success(e.Card.Id + " → " + _board.FindColumn(e.ToColumnKey)?.Title);
        };
        _board.CardActivated += (_, e) => ShowDetail(e.Card);

        Controls.Add(_search);
        Controls.Add(_mine);
        Controls.Add(_board);
    }

    void ShowDetail(OndaKanbanCard c)
    {
        var col = _board.FindColumn(c.ColumnKey)?.Title ?? "";
        string due = c.DueDate is { } d ? d.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) : "—";
        string who = c.Assignee.Length > 0 ? c.AssigneeName : "Atanmadı";
        OndaMessageBox.Info(this, $"{c.Description}\n\nDurum: {col}\nTeknisyen: {who}\nSon tarih: {due}\nÖncelik: {c.Priority}", c.Id + "  " + c.Title);
    }

    void Seed()
    {
        var tags = new Dictionary<string, Color>
        {
            ["Garanti"] = Color.FromArgb(86, 166, 96),
            ["Acil"] = Color.FromArgb(198, 80, 104),
            ["Kurumsal"] = Color.FromArgb(79, 124, 201),
            ["Bireysel"] = Color.FromArgb(104, 120, 142),
            ["Yedek parça"] = Color.FromArgb(214, 112, 78),
            ["Veri yedeği"] = Color.FromArgb(140, 98, 198),
        };
        int n = 1020;
        void Add(string col, string title, string desc, string who, int dueDays, OndaKanbanPriority pr, string[] tg, int com = 0, int att = 0, double? prog = null)
        {
            var card = new OndaKanbanCard("SRV-" + n++, title, col)
            {
                Description = desc,
                Assignee = who,
                Priority = pr,
                CommentCount = com,
                AttachmentCount = att,
                Progress = prog,
                Tags = tg.Select(t => new OndaKanbanTag(t, tags[t])).ToArray(),
            };
            if (dueDays > -100) card.DueDate = DateTime.Today.AddDays(dueDays);
            _board.Cards.Add(card);
        }
        const OndaKanbanPriority N = OndaKanbanPriority.Normal, L = OndaKanbanPriority.Low, H = OndaKanbanPriority.High, U = OndaKanbanPriority.Urgent;
        var none = Array.Empty<string>();
        const int NoDue = -999;

        // Yeni
        Add("new", "Lenovo ThinkPad E14 — ekran titriyor", "Ege Yapı Malzemeleri · Açılışta ve pil modunda titreme var", "", 3, H, new[] { "Garanti", "Kurumsal" }, 2);
        Add("new", "HP LaserJet Pro M404 — kağıt sıkıştırıyor", "Mavi Eczanesi · Arka kapak açılınca düzeliyor", "", 5, N, new[] { "Kurumsal" });
        Add("new", "Dell OptiPlex 3080 — açılmıyor", "Karaca Hukuk Bürosu · Güç ışığı yanıyor, görüntü yok", "", 0, U, new[] { "Acil", "Kurumsal" }, 1, 1);
        Add("new", "Asus ROG Strix — fan sesi", "Burak Demirtaş · Oyun sırasında yüksek ses", "", NoDue, L, new[] { "Bireysel" });
        Add("new", "MacBook Air M1 — pil şişmiş", "Elif Yıldırım · Alt kapak kalkmış, kullanılmamalı", "", 1, U, new[] { "Acil", "Bireysel" }, 3, 2);
        Add("new", "Epson L3250 — kafa temizleme", "Güneş Kırtasiye · Çıktılarda renk bantları", "", 6, L, none);
        Add("new", "Canon MF445dw — tarama hatası", "Doğan Mimarlık · E-posta ile tarama gönderilmiyor", "", 4, N, new[] { "Kurumsal" }, 0, 1);

        // İnceleniyor
        Add("review", "Samsung 970 EVO — disk görünmüyor", "Yılmaz Dişçilik · Hasta kayıtları bu diskte", "Murat Kaya", 1, H, new[] { "Veri yedeği", "Acil" }, 4, 2, 0.2);
        Add("review", "Acer Aspire 5 — Wi-Fi kopuyor", "Tuna Danışmanlık · Her 10 dakikada bir bağlantı düşüyor", "Selin Aksoy", 2, N, new[] { "Kurumsal" }, 1);
        Add("review", "Lenovo IdeaPad 3 — klavye çalışmıyor", "Aylin Şahin · Sıvı teması olabilir", "Zeynep Demir", 4, N, new[] { "Bireysel" });
        Add("review", "Brother HL-L2350DW — toner hatası", "Ay Optik · Yeni toner takıldı, hata sürüyor", "Selin Aksoy", 3, L, new[] { "Kurumsal" });
        Add("review", "HP EliteBook 840 — şarj olmuyor", "Orhan Nakliyat · Adaptör ışığı yanıyor, pil yüzdesi sabit", "Ahmet Yılmaz", -1, H, new[] { "Garanti", "Kurumsal" }, 2, 1, 0.45);
        Add("review", "Xiaomi Mi Monitor 27\" — çizgiler", "Ceren Avcı · Dikey renkli çizgiler", "Emre Çelik", 7, N, new[] { "Bireysel" });

        // Parça bekleniyor (WIP 4)
        Add("parts", "Dell Latitude 5420 — menteşe kırık", "Anadolu Sigorta Acentesi · Sol menteşe sipariş edildi", "Emre Çelik", 5, N, new[] { "Yedek parça", "Kurumsal" }, 1, 1, 0.55);
        Add("parts", "Asus VivoBook — SSD yükseltme", "Kerem Aydın · 1 TB NVMe geldiğinde kurulacak", "Murat Kaya", 2, L, new[] { "Yedek parça", "Bireysel" }, 0, 0, 0.7);
        Add("parts", "HP ProDesk 400 — anakart", "Tekin Ambalaj · Tedarikçi 4 iş günü dedi", "Ahmet Yılmaz", -2, H, new[] { "Yedek parça", "Garanti" }, 5, 3, 0.4);
        Add("parts", "Lenovo Legion 5 — ekran paneli", "Mert Özkan · Panel stokta yok, ithalat bekleniyor", "Selin Aksoy", 9, N, new[] { "Yedek parça" }, 2);

        // Onarımda (WIP 3, bir fazla)
        Add("repair", "MSI Modern 14 — sıvı teması temizliği", "Pınar Koç · Ultrasonik temizlik yapılıyor", "Selin Aksoy", 0, H, new[] { "Bireysel" }, 3, 2, 0.6);
        Add("repair", "Dell XPS 13 — pil değişimi", "Hukuk ve Danışmanlık A.Ş. · Orijinal pil takıldı, test sürüyor", "Zeynep Demir", 1, N, new[] { "Kurumsal", "Garanti" }, 0, 1, 0.85);
        Add("repair", "Apple iMac 24\" — macOS yeniden kurulum", "Studio Nokta · Veriler yedeklendi", "Murat Kaya", 2, N, new[] { "Kurumsal", "Veri yedeği" }, 2, 0, 0.3);
        Add("repair", "Monster Abra A5 — termal macun", "Cem Tuncer · Sıcaklık 95 dereceye çıkıyor", "Emre Çelik", 3, L, new[] { "Bireysel" }, 0, 0, 0.5);

        // Teslime hazır
        Add("ready", "HP Pavilion 15 — toz temizliği", "Selma Ergün · Teslim için aranacak", "Ahmet Yılmaz", 0, N, new[] { "Bireysel" }, 1);
        Add("ready", "Lenovo ThinkCentre M70 — RAM yükseltme", "Başkent Muhasebe · 8 GB'tan 16 GB'a", "Selin Aksoy", 1, N, new[] { "Kurumsal" }, 0, 1);
        Add("ready", "Epson L805 — kafa değişimi", "Fotoğraf Evi Ayça · Test baskısı onaylandı", "Zeynep Demir", 2, L, new[] { "Kurumsal" });
        Add("ready", "Samsung Galaxy Tab S7 — ekran değişimi", "Deniz Kaplan · Cam ve dokunmatik yenilendi", "Emre Çelik", NoDue, N, new[] { "Bireysel" });
        Add("ready", "Dell P2422H — güç kartı", "Bilgi Kurs Merkezi · 3 adet monitör", "Murat Kaya", -1, N, new[] { "Kurumsal", "Garanti" }, 2, 2);

        // Teslim edildi
        string[] done =
        {
            "HP LaserJet 1018 — merdane değişimi", "Lenovo V15 — Windows kurulumu", "Asus TUF A15 — fan temizliği", "Canon PIXMA G3410 — emici sünger",
            "Acer Nitro 5 — RAM takılması", "Dell Vostro 3510 — şarj girişi", "HP Envy 13 — klavye değişimi", "Epson EB-X06 — lamba değişimi", "Brother DCP-T520W — tank temizliği",
        };
        string[] who = { "Murat Kaya", "Selin Aksoy", "Emre Çelik", "Ahmet Yılmaz", "Zeynep Demir" };
        for (int i = 0; i < done.Length; i++) Add("done", done[i], "Teslim edildi · Müşteri onayı alındı", who[i % who.Length], NoDue, N, i % 3 == 0 ? new[] { "Kurumsal" } : none);
    }

    protected override void LayoutPage(Rectangle r)
    {
        int rowH = _search.Height;
        _search.SetBounds(r.X, r.Y, Math.Min(360, r.Width / 2), rowH);
        _mine.Location = new Point(_search.Right + 24, r.Y + (rowH - _mine.Height) / 2);
        int top = r.Y + rowH + 14;
        _board.SetBounds(r.X - 8, top, r.Width + 16, Math.Max(120, r.Bottom - top));
    }
}
#endif
