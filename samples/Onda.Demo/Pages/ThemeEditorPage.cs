using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda.Demo.Pages;

/// <summary>Tema düzenleyici: belirteçleri düzenle, canlı önizle, JSON olarak kopyala / kaydet / yükle; kontrast uyarısı.</summary>
sealed class ThemeEditorPage : PageBase
{
    /// <summary>Renk örneği karesi.</summary>
    sealed class Swatch : Control
    {
        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color Fill { get => _fill; set { _fill = value; Invalidate(); } }
        Color _fill = Color.Gray;

        public Swatch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(26, 26);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using var path = new GraphicsPath();
            int d = 10;
            path.AddArc(r.X, r.Y, d, d, 180, 90); path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            using var b = new SolidBrush(_fill);
            using var p = new Pen(OndaTheme.Colors.BorderStrong);
            g.FillPath(b, path);
            g.DrawPath(p, path);
        }
    }

    sealed class TokenRow
    {
        public string Token = "";
        public OndaLabel Name = null!;
        public Swatch Sw = null!;
        public OndaTextBox Hex = null!;
        public OndaBadge Warn = null!;
    }

    sealed class Line(string product, int quantity, decimal amount)
    {
        public string Product { get; set; } = product;
        public int Quantity { get; set; } = quantity;
        public decimal Amount { get; set; } = amount;
    }

    static readonly (string Token, string Caption)[] Tokens =
    {
        ("background", "Zemin"), ("surface", "Yüzey"), ("surfaceAlt", "İkincil yüzey"), ("border", "Kenarlık"),
        ("borderStrong", "Belirgin kenarlık"), ("text", "Metin"), ("textMuted", "Soluk metin"), ("primary", "Vurgu"),
        ("onPrimary", "Vurgu üstü yazı"), ("success", "Başarı"), ("warning", "Uyarı"), ("danger", "Tehlike"), ("info", "Bilgi"),
    };

    static readonly string[] PresetNames = { "Onda", "Gece mavisi", "Orman", "Kurumsal gri", "Yüksek kontrast" };

    readonly OndaCard _editor = new() { Title = "Belirteçler", Icon = "" };
    readonly OndaCard _preview = new() { Title = "Canlı önizleme", Icon = "" };
    readonly OndaComboBox _preset = new() { Label = "Hazır tema" };
    readonly OndaSegmented _mode = new() { Items = new[] { "Açık", "Koyu" } };
    readonly OndaNumericUpDown _radius = new() { Label = "Köşe (px)", Minimum = 0, Maximum = 20, DecimalPlaces = 0, Increment = 1 };
    readonly OndaNumericUpDown _fontSize = new() { Label = "Yazı boyutu", Minimum = 8, Maximum = 14, DecimalPlaces = 2, Increment = 0.25m };
    readonly OndaSegmented _density = new() { Items = new[] { "Sıkı", "Normal", "Ferah" } };
    readonly OndaPanel _list = new() { AutoScroll = true };
    readonly OndaLabel _contrast = new() { Style = OndaLabelStyle.Caption };
    readonly List<TokenRow> _rows = new();

    readonly OndaButton _copy = new() { Text = "JSON'u kopyala", Icon = "", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly OndaButton _save = new() { Text = "Dosyaya kaydet", Icon = "", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly OndaButton _load = new() { Text = "Dosyadan yükle", Icon = "", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly OndaButton _reset = new() { Text = "Varsayılana dön", Icon = "", Kind = OndaButtonKind.Secondary, Width = 150 };

    // önizleme
    readonly OndaButton _pvPrimary = new() { Text = "Kaydet", Width = 100 };
    readonly OndaButton _pvSecondary = new() { Text = "Vazgeç", Kind = OndaButtonKind.Secondary, Width = 100 };
    readonly OndaButton _pvDanger = new() { Text = "Sil", Kind = OndaButtonKind.Danger, Width = 90 };
    readonly OndaTextBox _pvText = new() { Label = "Ünvan", Text = "Ege Yapı Malzemeleri Ltd. Şti.", HelperText = "Fatura üzerinde görünür" };
    readonly OndaComboBox _pvCombo = new() { Label = "Şehir" };
    readonly OndaSwitch _pvSwitch = new() { Text = "Aktif", Checked = true, Width = 110 };
    readonly OndaCheckBox _pvCheck = new() { Text = "E-fatura", Checked = true, Width = 120 };
    readonly OndaBadge[] _pvBadges =
    {
        new() { Text = "Birincil", Kind = OndaBadgeKind.Primary }, new() { Text = "Ödendi", Kind = OndaBadgeKind.Success },
        new() { Text = "Bekliyor", Kind = OndaBadgeKind.Warning }, new() { Text = "İptal", Kind = OndaBadgeKind.Danger },
        new() { Text = "Bilgi", Kind = OndaBadgeKind.Info },
    };
    readonly OndaGrid _pvGrid = new() { ShowFilterRow = false };
    readonly OndaCard _pvCard = new() { Title = "Kart başlığı", Icon = "" };
    readonly OndaLabel _pvCardText = new() { Style = OndaLabelStyle.Muted, Text = "Kartlar yüzey rengini, ince kenarlığı ve köşe yuvarlaklığını kullanır." };

    OndaThemeTokens _t = OndaThemeTokens.Default();
    bool _loading;

    public ThemeEditorPage() : base("Tema düzenleyici",
        "Renkleri, köşe yuvarlaklığını ve yazı boyutunu değiştirin; bütün uygulama anında yeni temaya geçer. Temayı JSON dosyası olarak saklayın.")
    {
        foreach (var n in PresetNames) _preset.Items.Add(n);
        _pvCombo.Items.Add("İzmir"); _pvCombo.Items.Add("İstanbul"); _pvCombo.Items.Add("Ankara"); _pvCombo.SelectedItem = "İzmir";
        _fontSize.Value = 9.75m; _radius.Value = 8;

        foreach (var (tok, cap) in Tokens)
        {
            var row = new TokenRow
            {
                Token = tok,
                Name = new OndaLabel { Text = cap, Width = 130 },
                Sw = new Swatch(),
                Hex = new OndaTextBox { Compact = true, Width = 104, Placeholder = "#RRGGBB" },
                Warn = new OndaBadge { Kind = OndaBadgeKind.Warning, Visible = false },
            };
            row.Hex.TextChanged += (_, _) => HexEdited(row);
            _list.Controls.AddRange(new Control[] { row.Name, row.Sw, row.Hex, row.Warn });
            _rows.Add(row);
        }

        _preset.SelectedValueChanged += (_, _) => { if (!_loading && _preset.SelectedItem is string s) ApplyPreset(s); };
        _mode.SelectedIndexChanged += (_, _) => { if (_loading) return; _t.IsDark = _mode.SelectedIndex == 1; Push(true); };
        _radius.ValueChanged += (_, _) => { if (_loading) return; _t.Radius = (int)(_radius.Value ?? 8); Push(false); };
        _fontSize.ValueChanged += (_, _) => { if (_loading) return; _t.FontSize = (float)(_fontSize.Value ?? 9.75m); Push(false); };
        _density.SelectedIndexChanged += (_, _) => { if (_loading) return; _t.Density = (OndaDensity)Math.Max(0, _density.SelectedIndex); Push(false); };

        _copy.Click += (_, _) => { Clipboard.SetText(_t.ToJson()); OndaToast.Info(OndaStrings.Current.ThemeCopied); };
        _save.Click += (_, _) => SaveFile();
        _load.Click += (_, _) => LoadFile();
        _reset.Click += (_, _) => { _t = OndaThemeTokens.Default(); Push(true); };

        _pvGrid.Columns.Add(new OndaGridColumn("Product", "Ürün", 170));
        _pvGrid.Columns.Add(new OndaGridColumn("Quantity", "Adet", 70, OndaColumnKind.Number));
        _pvGrid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 110, OndaColumnKind.Money));
        _pvGrid.DataSource = new List<Line> { new("Paslanmaz vida M8", 1200, 4380m), new("Galvaniz kelepçe", 340, 1275.5m), new("Dübel seti 6 mm", 90, 612m) };

        _pvCard.Controls.Add(_pvCardText);
        _editor.Controls.AddRange(new Control[] { _preset, _mode, _radius, _fontSize, _density, _list, _contrast });
        _preview.Controls.AddRange(new Control[] { _pvPrimary, _pvSecondary, _pvDanger, _pvText, _pvCombo, _pvSwitch, _pvCheck, _pvGrid, _pvCard });
        foreach (var b in _pvBadges) _preview.Controls.Add(b);
        Controls.AddRange(new Control[] { _editor, _preview, _copy, _save, _load, _reset });
    }

    public override void OnShown()
    {
        _t = OndaTheme.Export();
        LoadUi();
        base.OnShown();
    }

    // ---------------- Düzenleme ----------------

    void HexEdited(TokenRow row)
    {
        if (_loading) return;
        if (!OndaThemeColor.TryParse(row.Hex.Text, out int rgb)) return;
        _t.Active[row.Token] = rgb;
        row.Sw.Fill = Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        OndaTheme.Apply(_t);
        RefreshContrast();
    }

    void ApplyPreset(string name)
    {
        var t = Preset(name);
        t.IsDark = _t.IsDark && name != "Yüksek kontrast" ? _t.IsDark : t.IsDark;
        _t = t;
        Push(true);
    }

    /// <summary>Kuramı uygular; <paramref name="reload"/> true ise düzenleyici alanlarını belirteçlerden yeniden doldurur.</summary>
    void Push(bool reload)
    {
        OndaTheme.Apply(_t);
        if (reload) LoadUi();
        RefreshContrast();
    }

    void LoadUi()
    {
        _loading = true;
        try
        {
            var p = _t.Active;
            foreach (var r in _rows)
            {
                int rgb = p[r.Token];
                r.Hex.Text = OndaThemeColor.ToHex(rgb);
                r.Sw.Fill = Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            }
            _mode.SelectedIndex = _t.IsDark ? 1 : 0;
            _radius.Value = _t.Radius;
            _fontSize.Value = (decimal)_t.FontSize;
            _density.SelectedIndex = (int)_t.Density;
            _preset.SelectedItem = PresetNames.Contains(_t.Name) ? _t.Name : null;
        }
        finally { _loading = false; }
        RefreshContrast();
    }

    void RefreshContrast()
    {
        var issues = _t.Active.ContrastIssues();
        foreach (var r in _rows)
        {
            var worst = issues.Where(i => i.ForegroundToken == r.Token).OrderBy(i => i.Ratio).FirstOrDefault();
            r.Warn.Visible = worst != null;
            if (worst != null) r.Warn.Text = worst.Ratio.ToString("0.0", CultureInfo.CurrentCulture) + ":1";
        }
        if (issues.Count == 0)
        {
            _contrast.Text = "Metin kontrastı yeterli (WCAG 4,5:1).";
            _contrast.ForeColor = OndaTheme.Colors.Success;
        }
        else
        {
            var w = issues.OrderBy(i => i.Ratio).First();
            _contrast.Text = string.Format(OndaStrings.Current.ThemeContrastLow, w.Ratio.ToString("0.0", CultureInfo.CurrentCulture));
            _contrast.ForeColor = OndaTheme.Colors.Warning;
        }
        LayoutRows();
    }

    // ---------------- Dosya ----------------

    void SaveFile()
    {
        using var dlg = new SaveFileDialog { Filter = OndaStrings.Current.ThemeFileFilter, FileName = "onda-tema.json" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, _t.ToJson(), new System.Text.UTF8Encoding(false));
        OndaToast.Info(OndaStrings.Current.ThemeSaved);
    }

    void LoadFile()
    {
        using var dlg = new OpenFileDialog { Filter = OndaStrings.Current.ThemeFileFilter };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        string json;
        try { json = File.ReadAllText(dlg.FileName); }
        catch (Exception ex) { OndaToast.Error(ex.Message, OndaStrings.Current.ThemeLoadFailed); return; }
        if (!OndaThemeTokens.TryFromJson(json, out var t)) { OndaToast.Error(OndaStrings.Current.ThemeLoadFailed); return; }
        _t = t;
        Push(true);
    }

    // ---------------- Hazır temalar ----------------

    static OndaThemePalette Pal(int bg, int surface, int alt, int border, int strong, int text, int muted, int primary, int onPrimary,
        int success, int warning, int danger, int info) => new()
    {
        Background = bg, Surface = surface, SurfaceAlt = alt, Border = border, BorderStrong = strong, Text = text, TextMuted = muted,
        Primary = primary, OnPrimary = onPrimary, Success = success, Warning = warning, Danger = danger, Info = info,
    };

    static OndaThemeTokens Preset(string name)
    {
        var t = OndaThemeTokens.Default();
        t.Name = name;
        switch (name)
        {
            case "Gece mavisi":
                t.IsDark = true; t.Radius = 10;
                t.Light = Pal(0xEEF2FA, 0xFFFFFF, 0xE7EDF8, 0xD3DCEE, 0xA9B8D6, 0x0B1220, 0x55637F, 0x1D4ED8, 0xFFFFFF, 0x16A34A, 0xD97706, 0xDC2626, 0x2563EB);
                t.Dark = Pal(0x0B1220, 0x111A2E, 0x182340, 0x24324F, 0x3A4D75, 0xE6ECF8, 0x93A4C4, 0x4C8DFF, 0x08111F, 0x34D399, 0xFBBF24, 0xF87171, 0x60A5FA);
                break;
            case "Orman":
                t.Radius = 10;
                t.Light = Pal(0xF1F5F0, 0xFFFFFF, 0xE8EFE6, 0xD3DFCF, 0xA7BBA1, 0x14231A, 0x5B6B60, 0x15803D, 0xFFFFFF, 0x16A34A, 0xB45309, 0xB91C1C, 0x2563EB);
                t.Dark = Pal(0x0E1511, 0x151F19, 0x1D2A22, 0x2A3A30, 0x47604F, 0xE6F0E8, 0x9DB0A2, 0x1F8A4C, 0xFFFFFF, 0x22C55E, 0xF59E0B, 0xEF4444, 0x3B82F6);
                break;
            case "Kurumsal gri":
                t.Radius = 4;
                t.Light = Pal(0xF2F3F5, 0xFFFFFF, 0xECEEF1, 0xD5D9DF, 0xA4ABB6, 0x1F2933, 0x616E7C, 0x334E68, 0xFFFFFF, 0x2F855A, 0xB7791F, 0xC53030, 0x2B6CB0);
                t.Dark = Pal(0x121417, 0x1A1D21, 0x23272C, 0x30353B, 0x4B525B, 0xE4E7EB, 0x9AA5B1, 0x7B93AD, 0x10151A, 0x48BB78, 0xECC94B, 0xFC8181, 0x63B3ED);
                break;
            case "Yüksek kontrast":
                t.IsDark = true; t.Radius = 2;
                t.Light = Pal(0xFFFFFF, 0xFFFFFF, 0xF0F0F0, 0x404040, 0x000000, 0x000000, 0x2B2B2B, 0x0000CC, 0xFFFFFF, 0x006400, 0x8A4B00, 0xA00000, 0x00439A);
                t.Dark = Pal(0x000000, 0x0A0A0A, 0x141414, 0x8C8C8C, 0xFFFFFF, 0xFFFFFF, 0xD0D0D0, 0xFFD60A, 0x000000, 0x4ADE80, 0xFFB020, 0xFF6B6B, 0x6CB6FF);
                break;
        }
        return t;
    }

    // ---------------- Yerleşim ----------------

    const int RowH = 36;

    void LayoutRows()
    {
        int y = 0;
        foreach (var r in _rows)
        {
            r.Name.Location = new Point(4, y + (RowH - r.Name.Height) / 2);
            r.Sw.Location = new Point(138, y + (RowH - r.Sw.Height) / 2);
            r.Hex.Location = new Point(172, y + (RowH - r.Hex.Height) / 2);
            r.Warn.Location = new Point(286, y + (RowH - r.Warn.Height) / 2);
            y += RowH;
        }
    }

    protected override void LayoutPage(Rectangle r)
    {
        int btnY = r.Bottom - 40;
        int cardsH = Math.Max(300, btnY - r.Y - 12);
        int editW = Math.Min(480, Math.Max(400, r.Width / 2 - 20));
        _editor.SetBounds(r.X, r.Y, editW, cardsH);
        _preview.SetBounds(r.X + editW + Gap, r.Y, r.Width - editW - Gap, cardsH);

        // düzenleyici
        int top = _editor.ContentTop, inner = _editor.Width - 36;
        int half = (inner - 14) / 2;
        _preset.SetBounds(18, top, half, _preset.Height);
        _mode.Location = new Point(18 + half + 14, top + _preset.Height - _mode.Height - 4);
        _mode.Width = Math.Min(half, 180);
        _radius.SetBounds(18, top + _preset.Height + 6, 110, _radius.Height);
        _fontSize.SetBounds(18 + 124, top + _preset.Height + 6, 120, _fontSize.Height);
        _density.Location = new Point(18 + 258, top + _preset.Height + 6 + _radius.Height - _density.Height - 4);
        _density.Width = Math.Max(120, inner - 258);
        int listTop = top + _preset.Height + _radius.Height + 18;
        _contrast.MaximumSize = new Size(inner, 0);
        _contrast.Location = new Point(18, _editor.Height - 18 - _contrast.Height);
        _list.SetBounds(18, listTop, inner, Math.Max(80, _contrast.Top - listTop - 8));
        LayoutRows();

        // önizleme
        int pw = _preview.Width - 36, py = _preview.ContentTop;
        _pvPrimary.Location = new Point(18, py);
        _pvSecondary.Location = new Point(18 + 108, py);
        _pvDanger.Location = new Point(18 + 216, py);
        py += _pvPrimary.Height + 14;
        int fw = (pw - 14) * 2 / 3;
        _pvText.SetBounds(18, py, fw, _pvText.Height);
        _pvCombo.SetBounds(18 + fw + 14, py, pw - fw - 14, _pvCombo.Height);
        py += Math.Max(_pvText.Height, _pvCombo.Height) + 4;
        _pvSwitch.Location = new Point(18, py);
        _pvCheck.Location = new Point(18 + 130, py);
        py += 34;
        int bx = 18;
        foreach (var b in _pvBadges) { b.Location = new Point(bx, py); bx += b.Width + 8; }
        py += 34;
        int cardH = 86;
        int gridH = Math.Max(110, _preview.Height - py - cardH - 30);
        _pvGrid.SetBounds(18, py, pw, gridH);
        py += gridH + 12;
        _pvCard.SetBounds(18, py, pw, cardH);
        _pvCardText.MaximumSize = new Size(pw - 36, 0);
        _pvCardText.Location = new Point(18, _pvCard.ContentTop);

        RightAlign(r.Right, btnY, _copy, _save, _load, _reset);
    }
}
