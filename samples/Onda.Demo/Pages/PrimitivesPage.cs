namespace Onda.Demo.Pages;

/// <summary>Yapı taşları: avatar, rozet, ilerleme, boş durum ve puanlama.</summary>
sealed class PrimitivesPage : PageBase
{
    static readonly (string Name, string Role, OndaPresence Presence, string State, OndaBadgeKind Kind)[] Team =
    {
        ("İlker Şahin", "Satın alma müdürü", OndaPresence.Online, "Çevrimiçi", OndaBadgeKind.Success),
        ("Ayşe Yılmaz", "Muhasebe", OndaPresence.Busy, "Toplantıda", OndaBadgeKind.Danger),
        ("Mehmet Demir", "Depo sorumlusu", OndaPresence.Away, "Uzakta", OndaBadgeKind.Warning),
        ("Zeynep Kaya", "Satış temsilcisi", OndaPresence.Offline, "Çevrimdışı", OndaBadgeKind.Neutral),
        ("Burak Çelik", "Lojistik", OndaPresence.Online, "Sevkiyatta", OndaBadgeKind.Info),
    };

    static readonly (string Name, float Score)[] Suppliers =
    {
        ("Anadolu Metal Sanayi", 4.5f), ("Ege Ambalaj Ltd.", 3.5f), ("Marmara Lojistik A.Ş.", 5f), ("Karadeniz Plastik", 2f),
    };

    readonly OndaCard _team = new() { Title = "Ekip", Icon = "" };
    readonly OndaCard _stock = new() { Title = "Depo doluluk ve hedefler", Icon = "" };
    readonly OndaCard _rate = new() { Title = "Tedarikçi puanları", Icon = "" };
    readonly OndaCard _empty = new() { Title = "Boş durumlar", Icon = "" };

    readonly OndaAvatar[] _avatars;
    readonly OndaLabel[] _names, _roles;
    readonly OndaBadge[] _states;
    readonly OndaAvatarGroup _group;
    readonly OndaBadge _live, _unread, _dot;
    readonly OndaProgress[] _bars;
    readonly OndaProgress[] _rings;
    readonly OndaProgress _busy;
    readonly OndaButton _bump;
    readonly OndaLabel[] _supNames;
    readonly OndaRating[] _stars;
    readonly OndaRating _readOnly;
    readonly OndaEmptyState _noOrders, _noResult;

    public PrimitivesPage() : base("Yapı taşları", "Avatar, rozet, ilerleme, boş durum ve puanlama. Üzerlerine gelin, tıklayın, yön tuşlarını deneyin.")
    {
        // ---- ekip ----
        _avatars = Team.Select(t => new OndaAvatar { FullName = t.Name, Presence = t.Presence, AvatarSize = 36 }).ToArray();
        _names = Team.Select(t => new OndaLabel { Text = t.Name, AutoSize = true }).ToArray();
        _roles = Team.Select(t => new OndaLabel { Text = t.Role, Style = OndaLabelStyle.Muted, AutoSize = true }).ToArray();
        _states = Team.Select(t => new OndaBadge { Text = t.State, Kind = t.Kind, ShowDot = true }).ToArray();
        _group = new OndaAvatarGroup { Names = Team.Select(t => t.Name).Concat(new[] { "Elif Öztürk", "Can Aksoy" }).ToArray(), MaxVisible = 5, AvatarSize = 34 };
        _live = new OndaBadge { Text = "Canlı", Kind = OndaBadgeKind.Success, ShowDot = true, Pulse = true };
        _unread = new OndaBadge { Count = 128, Kind = OndaBadgeKind.Danger, BadgeStyle = OndaBadgeStyle.Solid };
        _dot = new OndaBadge { Text = "Onay bekliyor", Kind = OndaBadgeKind.Warning, BadgeStyle = OndaBadgeStyle.Outline };
        foreach (Control c in _avatars.Cast<Control>().Concat(_names).Concat(_roles).Concat(_states).Concat(new Control[] { _group, _live, _unread, _dot }))
            _team.Controls.Add(c);

        // ---- depo ----
        _bars = new[]
        {
            new OndaProgress { Caption = "Merkez depo doluluğu", Value = 64, Kind = OndaProgressKind.Auto, Height = 44 },
            new OndaProgress { Caption = "Soğuk hava deposu", Value = 86, Kind = OndaProgressKind.Auto, Height = 44 },
            new OndaProgress { Caption = "Yedek parça rafı", Value = 97, Kind = OndaProgressKind.Auto, Height = 44 },
        };
        _busy = new OndaProgress { Indeterminate = true, Kind = OndaProgressKind.Info, ShowText = false, Height = 20 };
        _rings = new[]
        {
            new OndaProgress { ProgressStyle = OndaProgressStyle.Ring, Caption = "Aylık hedef", Value = 72, Size = new Size(104, 104) },
            new OndaProgress { ProgressStyle = OndaProgressStyle.Ring, Caption = "Tahsilat", Value = 100, Kind = OndaProgressKind.Success, Size = new Size(104, 104) },
            new OndaProgress { ProgressStyle = OndaProgressStyle.Ring, Caption = "Kota", Value = 93, Kind = OndaProgressKind.Auto, Size = new Size(104, 104) },
        };
        _bump = new OndaButton { Text = "Hedefi artır", Kind = OndaButtonKind.Soft, ButtonSize = OndaButtonSize.Small, Width = 120 };
        _bump.Click += (_, _) => _rings[0].Value = _rings[0].Value >= 100 ? 10 : _rings[0].Value + 15;
        foreach (var c in _bars.Cast<Control>().Concat(_rings).Concat(new Control[] { _busy, _bump })) _stock.Controls.Add(c);

        // ---- puanlar ----
        _supNames = Suppliers.Select(s => new OndaLabel { Text = s.Name, AutoSize = true }).ToArray();
        _stars = Suppliers.Select(s => new OndaRating { Value = s.Score, AllowHalf = true, ShowValue = true, AccessibleName = s.Name + " puanı" }).ToArray();
        for (int i = 0; i < _stars.Length; i++)
        {
            string n = Suppliers[i].Name;
            var r = _stars[i];
            r.ValueChanged += (_, _) => OndaToast.Info($"{n}: {r.Value.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))} puan verildi.", "Puanlama");
        }
        _readOnly = new OndaRating { Value = 4.5f, AllowHalf = true, ReadOnly = true, StarSize = 16, ShowValue = true };
        foreach (var c in _supNames.Cast<Control>().Concat(_stars).Concat(new Control[] { _readOnly })) _rate.Controls.Add(c);

        // ---- boş durumlar ----
        _noOrders = new OndaEmptyState
        {
            Title = "Henüz sipariş yok",
            Description = "Bu müşteri için kayıtlı bir sipariş bulunamadı. İlk siparişi oluşturarak başlayabilirsiniz.",
            PrimaryText = "Yeni sipariş", PrimaryIcon = "", SecondaryText = "İçe aktar",
        };
        _noOrders.PrimaryClick += (_, _) => OndaToast.Success("Yeni sipariş formu açılırdı.");
        _noResult = new OndaEmptyState
        {
            Icon = "", Title = "Sonuç bulunamadı", ShowBorder = true,
            Description = "Filtreleri temizleyin ya da farklı bir arama deneyin.", SecondaryText = "Filtreleri temizle",
        };
        _empty.Controls.Add(_noOrders);
        _empty.Controls.Add(_noResult);

        Controls.Add(_team);
        Controls.Add(_stock);
        Controls.Add(_rate);
        Controls.Add(_empty);
    }

    protected override void LayoutPage(Rectangle r)
    {
        int leftW = (int)(r.Width * 0.42), rightW = r.Width - leftW - Gap;
        int topH = 372, botH = Math.Max(240, r.Height - topH - Gap);
        _team.SetBounds(r.X, r.Y, leftW, topH);
        _stock.SetBounds(r.X + leftW + Gap, r.Y, rightW, topH);
        _rate.SetBounds(r.X, r.Y + topH + Gap, leftW, botH);
        _empty.SetBounds(r.X + leftW + Gap, r.Y + topH + Gap, rightW, botH);

        // ekip
        int y = _team.ContentTop + 4;
        for (int i = 0; i < Team.Length; i++)
        {
            _avatars[i].Location = new Point(18, y);
            _names[i].Location = new Point(64, y + 1);
            _roles[i].Location = new Point(64, y + 19);
            _states[i].Location = new Point(_team.Width - 18 - _states[i].Width, y + 7);
            y += 46;
        }
        _group.Location = new Point(18, y + 4);
        int bx = _team.Width - 18;
        bx -= _unread.Width; _unread.Location = new Point(bx, y + 10);
        bx -= _dot.Width + 8; _dot.Location = new Point(bx, y + 10);
        bx -= _live.Width + 8; _live.Location = new Point(bx, y + 10);

        // depo
        int inner = _stock.Width - 36;
        y = _stock.ContentTop + 2;
        foreach (var b in _bars) { b.SetBounds(18, y, inner, 44); y += 50; }
        _busy.SetBounds(18, y + 2, inner, 20);
        y += 36;
        int rw = 104, gap = Math.Max(12, (inner - rw * 3) / 2);
        int rx = 18 + (inner - (rw * 3 + gap * 2)) / 2;
        for (int i = 0; i < _rings.Length; i++) _rings[i].Location = new Point(rx + i * (rw + gap), y);
        _bump.Location = new Point(_stock.Width - 18 - _bump.Width, (_stock.ContentTop - _stock.Padding.Top - _bump.Height) / 2); // başlık satırında dikeyde ortalı

        // puanlar
        y = _rate.ContentTop + 6;
        for (int i = 0; i < _stars.Length; i++)
        {
            _supNames[i].Location = new Point(18, y + 5);
            _stars[i].Location = new Point(_rate.Width - 18 - _stars[i].Width, y);
            y += 42;
        }
        _readOnly.Location = new Point(18, y + 4);

        // boş durumlar
        int ew = (_empty.Width - 36 - 14) / 2;
        int eh = _empty.Height - _empty.ContentTop - 18;
        _noOrders.SetBounds(18, _empty.ContentTop, ew, eh);
        _noResult.SetBounds(18 + ew + 14, _empty.ContentTop, ew, eh);
    }
}
