namespace Onda.Demo.Pages;

/// <summary>Hareket ve geri bildirim: toast yığını, karartmalı diyalog, hover kartları, mikro etkileşimler, iskelet.</summary>
sealed class MotionPage : PageBase
{
    readonly OndaCard _notify = new() { Title = "Bildirimler ve diyalog", Icon = "" };
    readonly OndaCard _micro = new() { Title = "Mikro etkileşimler", Icon = "" };
    readonly OndaCard _skel = new() { Title = "Yükleme iskeleti", Icon = "" };
    readonly OndaCard _hover = new() { Title = "Hover ve tıklanabilir kartlar", Icon = "" };

    readonly OndaButton _ok = new() { Text = "Başarılı", Kind = OndaButtonKind.Soft, CustomColor = OndaTheme.Colors.Success, ButtonSize = OndaButtonSize.Small };
    readonly OndaButton _err = new() { Text = "Hata", Kind = OndaButtonKind.Soft, CustomColor = OndaTheme.Colors.Danger, ButtonSize = OndaButtonSize.Small };
    readonly OndaButton _undo = new() { Text = "Kayıt silindi — Geri al", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small };
    readonly OndaButton _many = new() { Text = "6 bildirim yağdır", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small };
    readonly OndaButton _dialog = new() { Text = "Karartmalı diyalog", Kind = OndaButtonKind.Primary, ButtonSize = OndaButtonSize.Small };

    readonly OndaSwitch _sw = new() { Text = "Otomatik yedek" };
    readonly OndaCheckBox _chk = new() { Text = "Şartları kabul ediyorum" };
    readonly OndaTextBox _name = new() { Label = "Ad soyad", Required = true, Placeholder = "Zorunlu alan: boş bırakıp çıkın" };
    readonly OndaButton _validate = new() { Text = "Boş geç ve doğrula", Kind = OndaButtonKind.Soft, ButtonSize = OndaButtonSize.Small };
    readonly OndaSwitch _off = new() { Text = "Animasyonları kapat" };

    readonly OndaButton _load = new() { Text = "Yükle", Icon = "", Kind = OndaButtonKind.Primary, ButtonSize = OndaButtonSize.Small };
    readonly OndaSkeleton _avatar = new() { Shape = OndaSkeletonShape.Circle, Size = new Size(52, 52) };
    readonly OndaSkeleton _lines = new() { Shape = OndaSkeletonShape.Text, Lines = 3 };
    readonly OndaSkeleton _block = new() { Shape = OndaSkeletonShape.Rect, Height = 72 };
    readonly OndaLabel _name2 = new() { Text = "Ege Yapı Malzemeleri Ltd. Şti.", Style = OndaLabelStyle.Title };
    readonly OndaLabel _meta = new() { Text = "Cari kodu 120.01.0042 · Konak / İzmir\nBakiye: 184.250,00 ₺ · Vade: 45 gün\nSon hareket: 3 gün önce", Style = OndaLabelStyle.Muted };
    readonly OndaLabel _note = new() { Text = "Vadesi geçen iki fatura için ödeme sözü alındı;\nayın 25'inde yeniden aranacak.", Style = OndaLabelStyle.Body };
    readonly OndaCard[] _tiles;
    bool _loading;

    public MotionPage() : base("Hareket ve geri bildirim", "Bildirimler sağdan kayar, diyaloglar karartmayla açılır, kartlar üzerine gelince yükselir, yükleme iskeletle beklenir.")
    {
        _ok.Click += (_, _) => OndaToast.Success("Fatura kaydedildi.");
        _err.Click += (_, _) => OndaToast.Error("Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.");
        _undo.Click += (_, _) => OndaToast.Undo("Kayıt silindi.", () => OndaToast.Success("Kayıt geri alındı."));
        _many.Click += async (_, _) =>
        {
            var kinds = new[] { OndaMessageKind.Info, OndaMessageKind.Success, OndaMessageKind.Warning, OndaMessageKind.Info, OndaMessageKind.Success, OndaMessageKind.Warning };
            for (int i = 0; i < kinds.Length; i++)
            {
                OndaToast.Show($"{i + 1}. bildirim: sipariş #{1040 + i} güncellendi.", kinds[i], null, 7000);
                await Task.Delay(220);
            }
        };
        _dialog.Click += (_, _) =>
        {
            if (OndaMessageBox.Ask(FindForm(), "Seçili 3 fatura silinecek. Bu işlem geri alınamaz. Devam edilsin mi?", "Faturaları sil"))
                OndaToast.Undo("3 fatura silindi.", () => OndaToast.Success("Faturalar geri yüklendi."));
        };
        foreach (Control c in new Control[] { _ok, _err, _undo, _many, _dialog }) _notify.Controls.Add(c);

        _validate.Click += (_, _) => { _name.Text = ""; _name.ValidateInput(); };
        _off.CheckedChanged += (_, _) =>
        {
            OndaTheme.Animations = !_off.Checked;
            OndaToast.Info(_off.Checked ? "Animasyonlar kapalı: her şey anında olur." : "Animasyonlar açık.");
        };
        foreach (Control c in new Control[] { _sw, _chk, _name, _validate, _off }) _micro.Controls.Add(c);

        foreach (Control c in new Control[] { _load, _avatar, _lines, _block, _name2, _meta, _note }) _skel.Controls.Add(c);
        _load.Click += async (_, _) => await ReloadAsync();
        SetLoaded(true);

        var tiles = new (string Title, string Icon, string Text)[]
        {
            ("Açık siparişler", "", "24 sipariş sevk bekliyor"),
            ("Tahsilat", "", "Bu hafta 312.400 ₺"),
            ("Stok uyarıları", "", "7 ürün kritik seviyede"),
            ("Teklifler", "", "5 teklif yanıt bekliyor"),
            ("Raporlar", "", "Aylık özet hazır"),
            ("Ayarlar", "", "Firma ve kullanıcılar"),
        };
        _tiles = tiles.Select(t =>
        {
            var card = new OndaCard { Title = t.Title, Icon = t.Icon, Hoverable = true, Clickable = true };
            card.Controls.Add(new OndaLabel { Text = t.Text, Style = OndaLabelStyle.Muted, Location = new Point(16, 52 + 6), Enabled = true });
            card.Click += (_, _) => OndaToast.Info($"\"{t.Title}\" kartı açıldı.");
            foreach (Control ch in card.Controls) ch.Click += (_, _) => OndaToast.Info($"\"{t.Title}\" kartı açıldı.");
            return card;
        }).ToArray();
        foreach (var t in _tiles) _hover.Controls.Add(t);

        Controls.Add(_notify);
        Controls.Add(_micro);
        Controls.Add(_skel);
        Controls.Add(_hover);
    }

    async Task ReloadAsync()
    {
        if (_loading) return;
        _loading = true;
        _load.Busy = true;
        SetLoaded(false);
        await Task.Delay(1500);
        SetLoaded(true);
        _load.Busy = false;
        _loading = false;
    }

    void SetLoaded(bool loaded)
    {
        foreach (Control c in new Control[] { _avatar, _lines, _block }) c.Visible = !loaded;
        foreach (Control c in new Control[] { _name2, _meta, _note }) c.Visible = loaded;
    }

    protected override void LayoutPage(Rectangle r)
    {
        int colW = (r.Width - Gap) / 2;
        var left = new Rectangle(r.X, r.Y, colW, r.Height);
        var right = new Rectangle(r.X + colW + Gap, r.Y, r.Width - colW - Gap, r.Height);

        // sol sütun: bildirimler / mikro etkileşimler / iskelet
        int notifyH = 52 + 16 + 30 + 12 + 30 + 20;
        int microH = 52 + 16 + 62 + 8 + 28 + 8 + 28 + 16 + 30;
        _notify.SetBounds(left.X, left.Y, left.Width, notifyH);
        _micro.SetBounds(left.X, left.Y + notifyH + Gap, left.Width, microH);
        int skelY = left.Y + notifyH + microH + Gap * 2;
        _skel.SetBounds(left.X, skelY, left.Width, Math.Max(190, left.Bottom - skelY));

        // bildirimler
        int x = 18, y = 52 + 14, inner = _notify.Width - 36;
        foreach (var b in new[] { _ok, _err, _undo })
        {
            b.Width = Math.Max(88, Gfx.Measure(b.Text, OndaTheme.FontSemiboldSmall).Width + 36);
            b.Location = new Point(x, y);
            x += b.Width + 10;
        }
        x = 18; y += 30 + 12;
        foreach (var b in new[] { _many, _dialog })
        {
            b.Width = Math.Max(88, Gfx.Measure(b.Text, OndaTheme.FontSemiboldSmall).Width + 36);
            b.Location = new Point(x, y);
            x += b.Width + 10;
        }

        // mikro etkileşimler
        int mw = _micro.Width - 36;
        y = 52 + 14;
        _name.SetBounds(18, y, mw - 170, _name.Height);
        _validate.Width = 150;
        _validate.Location = new Point(18 + mw - 150, y + 24 + 3);
        y += _name.Height + 8;
        _sw.SetBounds(18, y, mw / 2 - 6, 28);
        _chk.SetBounds(18 + mw / 2, y, mw / 2, 28);
        y += 36;
        _off.SetBounds(18, y, mw, 28);

        // iskelet
        _load.Width = 96;
        _load.Location = new Point(_skel.Width - 18 - _load.Width, 14);
        int sx = 18, sy = 52 + 14, sw = _skel.Width - 36;
        _avatar.SetBounds(sx, sy, 52, 52);
        _lines.SetBounds(sx + 52 + 16, sy + 6, Math.Max(80, sw - 68), _lines.Height);
        _block.SetBounds(sx, sy + 52 + 16, sw, Math.Min(90, Math.Max(40, _skel.Height - sy - 52 - 16 - 18)));
        // gerçek içerik aynı yerde
        _name2.Location = new Point(sx + 52 + 16, sy);
        _meta.Location = new Point(sx + 52 + 16, sy + 28);
        _note.Location = new Point(sx, sy + 52 + 16 + 24);

        // sağ sütun: 3 x 2 hover kartı
        _hover.SetBounds(right.X, right.Y, right.Width, right.Height);
        int cols = 2, rows = 3;
        int gap = 14, top = 52 + 14;
        int tw = (_hover.Width - 36 - gap * (cols - 1)) / cols;
        int th = Math.Min(130, (_hover.Height - top - 18 - gap * (rows - 1)) / rows);
        for (int i = 0; i < _tiles.Length; i++)
        {
            int cx = 18 + (i % cols) * (tw + gap), cy = top + (i / cols) * (th + gap);
            _tiles[i].SetBounds(cx, cy, tw, th);
        }
    }
}
