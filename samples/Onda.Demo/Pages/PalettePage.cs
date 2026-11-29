namespace Onda.Demo.Pages;

/// <summary>Komut paleti (Ctrl+K) gösterimi.</summary>
sealed class PalettePage : PageBase
{
    readonly OndaCard _card = new() { Title = "Komut paleti", Icon = "" };
    readonly OndaLabel _info = new()
    {
        AutoSize = false,
        Text = "Ctrl+K'ya basın (ya da düğmeye tıklayın). Sayfa adı, eylem ya da müşteri yazın: harfler Türkçe duyarsız aranır " +
               "(\"isik\" → \"Işık\"). Yönetim, \"koyu\" ya da bir müşteri kodu deneyin; boş aramada son kullandıklarınız üstte çıkar.",
    };
    readonly OndaButton _open = new() { Text = "Paleti aç (Ctrl+K)", Icon = "", Kind = OndaButtonKind.Primary };
    readonly OndaCommandPalette _palette = new();
    bool _attached;

    public PalettePage() : base("Komut paleti", "VS Code / Linear tarzı hızlı arama: sayfalar, eylemler ve kayıtlar tek kutuda.")
    {
        Controls.Add(_card);
        _card.Controls.Add(_info);
        _card.Controls.Add(_open);
        _open.Click += (_, _) => _palette.Show(FindForm()!);

        foreach (var (name, icon, kw) in new[]
        {
            ("Panel", "", "ana sayfa özet"), ("Müşteriler", "", "cari"), ("Ürünler", "", "stok"),
            ("Bileşenler", "", "kontroller"), ("Görünüm", "", "tema renk"),
        })
        {
            var n = name;
            _palette.Commands.Add(new OndaCommand { Text = $"{n} sayfasına git", Group = "Sayfalar", Icon = icon, Keywords = kw, Hint = "Sayfa",
                Execute = () => OndaToast.Info($"{n} açılıyor…") });
        }
        _palette.Commands.Add(new OndaCommand { Text = "Yeni müşteri", Group = "Eylemler", Icon = "", Shortcut = Keys.Control | Keys.N,
            Keywords = "ekle oluştur cari", Execute = () => OndaToast.Success("Yeni müşteri formu açılıyor…") });
        _palette.Commands.Add(new OndaCommand { Text = "Koyu temaya geç", Group = "Eylemler", Icon = "", Keywords = "gece karanlık görünüm",
            Execute = () => OndaTheme.Apply(OndaThemeMode.Dark) });
        _palette.Commands.Add(new OndaCommand { Text = "Açık temaya geç", Group = "Eylemler", Icon = "", Keywords = "gündüz aydınlık görünüm",
            Execute = () => OndaTheme.Apply(OndaThemeMode.Light) });

        // yazdıkça müşteri kayıtlarında ara
        _palette.Provider = q =>
        {
            var words = OndaText.Words(q);
            return DemoData.Customers
                .Where(c => OndaText.MatchesAll(words, new[] { c.Name, c.Code, c.City }))
                .Take(8)
                .Select(c => new OndaCommand
                {
                    Text = c.Name, Group = "Kayıtlar", Icon = "", Hint = $"{c.Code} · {c.City}", Keywords = $"{c.Code} {c.City}",
                    Execute = () => OndaToast.Info($"{c.Name} kartı açılıyor…"),
                });
        };
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!_attached && FindForm() is { IsHandleCreated: true } f) { _palette.Attach(f); _attached = true; }
    }

    protected override void LayoutPage(Rectangle r)
    {
        // kart yüksekliği içerikten hesaplanır (düğme kartın altına taşmasın)
        _card.SetBounds(r.X, r.Y, Math.Min(r.Width, 760), 400);
        int inner = _card.Width - 36;
        _info.SetBounds(18, _card.ContentTop, inner, 64);
        _open.SetBounds(18, _info.Bottom + 12, 220, _open.Height);
        _card.Height = _open.Bottom + 22;
    }
}
