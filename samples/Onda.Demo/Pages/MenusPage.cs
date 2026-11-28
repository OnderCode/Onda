namespace Onda.Demo.Pages;

/// <summary>Sağ tıklanabilir dosya kartı (demo için).</summary>
sealed class FileCardControl : OndaControl
{
    public string FileName = "Satış sözleşmesi 2026.pdf";
    public string Info = "PDF belgesi  •  1,2 MB  •  Dün 17:42";
    public bool Favorite;
    public string Status = "Sağ tıklayın ya da Menü tuşuna basın";

    public FileCardControl() { TabStop = true; Cursor = Cursors.Hand; Height = 84; }

    protected override bool IsInputKey(Keys keyData) => false;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Smooth();
        var c = C;
        var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        Gfx.FillRound(g, ColorX.Blend(c.Surface, c.SurfaceAlt, HoverT), r, 10);
        Gfx.DrawRound(g, ShowFocusRing ? c.Primary : c.Border, r, 10);
        var ic = new RectangleF(16, (Height - 48) / 2f, 48, 48);
        Gfx.FillRound(g, ColorX.Alpha(c.Danger, 30), ic, 10);
        Gfx.Text(g, "", OndaTheme.IconFontLarge, Rectangle.Round(ic), c.Danger, Gfx.Center);
        Gfx.Text(g, FileName, OndaTheme.FontTitle, new Rectangle(78, 14, Width - 130, 24), c.Text);
        Gfx.Text(g, Info, OndaTheme.FontSmall, new Rectangle(78, 38, Width - 130, 18), c.TextMuted);
        Gfx.Text(g, Status, OndaTheme.FontSmall, new Rectangle(78, 56, Width - 130, 18), ColorX.Blend(c.TextMuted, c.Surface, 0.3f));
        if (Favorite) Gfx.Text(g, "", OndaTheme.IconFont, new Rectangle(Width - 44, 0, 28, Height), c.Warning, Gfx.Center);
    }
}

/// <summary>Menü ve ipuçları: bağlam menüsü, alt menü, kısayol gösteren ipuçları.</summary>
sealed class MenusPage : PageBase
{
    readonly OndaCard _menuCard = new() { Title = "Bağlam menüsü", Icon = "" };
    readonly OndaCard _tipCard = new() { Title = "İpuçları", Icon = "" };
    readonly FileCardControl _file = new();
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Karta sağ tıklayın. Klavyeyle: Menü tuşu, ↑↓ gezinir, → alt menüyü açar, harfe basarak atlayın." };
    readonly OndaLabel _result = new() { Style = OndaLabelStyle.Muted, Text = "" };
    readonly OndaButton _b1 = new() { Text = "Kaydet", Kind = OndaButtonKind.Primary, Icon = "" };
    readonly OndaButton _b2 = new() { Text = "Paylaş", Kind = OndaButtonKind.Secondary, Icon = "" };
    readonly OndaButton _b3 = new() { Text = "Sil", Kind = OndaButtonKind.Danger, Icon = "" };
    readonly OndaLabel _tipHint = new() { Style = OndaLabelStyle.Muted, Text = "Düğmelerin üzerinde yarım saniye bekleyin; başlık, açıklama ve kısayol gösterilir." };

    public MenusPage() : base("Menü ve ipuçları", "Web uygulamalarındaki gibi bağlam menüsü (ikon, kısayol, alt menü, onay, tehlikeli öğe) ve modern ipuçları.")
    {
        OndaContextMenu.Attach(_file, BuildMenu);

        OndaTooltip.Set(_b1, "Değişiklikleri kaydeder.", "Kaydet", "Ctrl+S");
        OndaTooltip.Set(_b2, "Bağlantıyı e-postayla gönderir.", "Paylaş");
        OndaTooltip.Set(_b3, "Seçili dosyayı çöp kutusuna taşır.", "Sil", "Del");

        _menuCard.Controls.AddRange(new Control[] { _file, _hint, _result });
        _tipCard.Controls.AddRange(new Control[] { _b1, _b2, _b3, _tipHint });
        Controls.Add(_menuCard);
        Controls.Add(_tipCard);
    }

    OndaContextMenu BuildMenu()
    {
        var m = new OndaContextMenu();
        m.AddHeader("Dosya");
        m.Add("Aç", "", () => Say("Açıldı"), "Enter");
        m.AddKeyed("Yeniden adlandır", "", () => Say("Yeniden adlandırılıyor"), Keys.F2);
        m.AddKeyed("Kopyala", "", () => Say("Kopyalandı"), Keys.Control | Keys.C);
        var move = m.AddSubMenu("Taşı", "");
        move.SubItems.Add(new OndaContextMenuItem("Arşiv", "", () => Say("Arşive taşındı")));
        move.SubItems.Add(new OndaContextMenuItem("Muhasebe", "", () => Say("Muhasebe klasörüne taşındı")));
        move.SubItems.Add(new OndaContextMenuItem("İK", "", () => Say("İK klasörüne taşındı")));
        m.AddSeparator();
        var fav = m.Add("Sık kullanılanlara ekle", "", () => { _file.Favorite = !_file.Favorite; _file.Invalidate(); Say(_file.Favorite ? "Sık kullanılanlara eklendi" : "Sık kullanılanlardan çıkarıldı"); });
        fav.Checked = _file.Favorite;
        m.Add("Sürüm geçmişi", "", null).Enabled = false;
        m.AddSeparator();
        var del = m.AddKeyed("Sil", "", () => Say("Çöp kutusuna taşındı"), Keys.Delete);
        del.Danger = true;
        return m;
    }

    void Say(string s) { _file.Status = s; _file.Invalidate(); _result.Text = s; }

    protected override void LayoutPage(Rectangle r)
    {
        int h1 = 230, h2 = 190;
        _menuCard.SetBounds(r.X, r.Y, r.Width, h1);
        _tipCard.SetBounds(r.X, r.Y + h1 + Gap, r.Width, h2);
        int inner = _menuCard.Width - 36, y = _menuCard.ContentTop;
        _file.SetBounds(18, y, Math.Min(inner, 560), 84);
        _hint.Location = new Point(18, y + 96);
        _result.Location = new Point(18, y + 120);
        _b1.Location = new Point(18, _tipCard.ContentTop);
        _b2.Location = new Point(18 + _b1.Width + 10, _tipCard.ContentTop);
        _b3.Location = new Point(18 + _b1.Width + _b2.Width + 20, _tipCard.ContentTop);
        _tipHint.Location = new Point(18, _tipCard.ContentTop + 54);
    }
}
