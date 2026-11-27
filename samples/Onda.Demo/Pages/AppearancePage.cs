namespace Onda.Demo.Pages;

sealed class AppearancePage : PageBase
{
    static readonly (string name, Color color)[] Accents =
    {
        ("Mavi", Color.FromArgb(37, 99, 235)), ("Mor", Color.FromArgb(124, 58, 237)), ("Pembe", Color.FromArgb(219, 39, 119)),
        ("Kırmızı", Color.FromArgb(220, 38, 38)), ("Turuncu", Color.FromArgb(234, 88, 12)), ("Yeşil", Color.FromArgb(5, 150, 105)),
        ("Turkuaz", Color.FromArgb(13, 148, 136)), ("Grafit", Color.FromArgb(71, 85, 105)),
    };

    readonly OndaCard _themeCard = new() { Title = "Tema", Icon = "" };
    readonly OndaCard _accentCard = new() { Title = "Vurgu rengi", Icon = "" };
    readonly OndaCard _shapeCard = new() { Title = "Köşeler", Icon = "" };
    readonly OndaCard _codeCard = new() { Title = "Kodla aynısı", Icon = "" };
    readonly OndaCard _preview = new() { Title = "Canlı önizleme", Icon = "" };

    readonly OndaSegmented _mode = new() { Items = new[] { "Açık", "Koyu" } };
    readonly OndaSegmented _radius = new() { Items = new[] { "Keskin", "Normal", "Yuvarlak" }, SelectedIndex = 1 };
    readonly List<OndaButton> _swatches = new();
    readonly OndaLabel _code = new() { AutoSize = false, Style = OndaLabelStyle.Code };

#if ONDA_PRO
    readonly OndaStatCard _pvStat = new() { Title = "Aylık ciro", Prefix = "₺", Value = 3_950_000, Delta = 16.2, Icon = "", Sparkline = DemoData.Sales2026 };
#else
    readonly OndaCard _pvStat = new() { Title = "Aylık ciro" };
#endif
    readonly OndaTextBox _pvText = new() { Label = "E-posta", Kind = OndaInputKind.Email, Text = "info@ondaticaret.com.tr" };
    readonly OndaSwitch _pvSwitch = new() { Text = "Bildirimleri aç", Checked = true };
    readonly OndaButton _pvSave = new() { Action = OndaAction.Save };
    readonly OndaButton _pvCancel = new() { Action = OndaAction.Cancel };

    public AppearancePage() : base("Görünüm", "Tema motoru: tek satır kodla bütün ekranlar anında değişir.")
    {
        foreach (var (name, color) in Accents)
        {
            var b = new OndaButton { Text = "", CustomColor = color, Shape = OndaButtonShape.Pill, Size = new Size(44, 44), Tag = name };
            b.Click += (_, _) => { OndaTheme.Apply(OndaTheme.Mode, color); UpdateSwatches(); UpdateCode(); };
            _swatches.Add(b);
            _accentCard.Controls.Add(b);
        }
        _mode.SelectedIndex = OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0;
        _mode.SelectedIndexChanged += (_, _) => { OndaTheme.Apply(_mode.SelectedIndex == 1 ? OndaThemeMode.Dark : OndaThemeMode.Light); UpdateCode(); };
        _radius.SelectedIndexChanged += (_, _) => { OndaTheme.Radius = _radius.SelectedIndex switch { 0 => 3, 2 => 14, _ => 8 }; UpdateCode(); };
        OndaTheme.Changed += (_, _) => { if (!IsDisposed) { _mode.SelectedIndex = OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0; UpdateSwatches(); UpdateCode(); } };

        _themeCard.Controls.Add(_mode);
        _shapeCard.Controls.Add(_radius);
        _codeCard.Controls.Add(_code);
        _preview.Controls.AddRange(new Control[] { _pvStat, _pvText, _pvSwitch, _pvSave, _pvCancel });
        Controls.AddRange(new Control[] { _themeCard, _accentCard, _shapeCard, _codeCard, _preview });
        UpdateSwatches();
        UpdateCode();
    }

    void UpdateSwatches()
    {
        foreach (var b in _swatches)
            b.Icon = b.CustomColor.ToArgb() == OndaTheme.Accent.ToArgb() ? "" : "";
    }

    void UpdateCode()
    {
        var a = OndaTheme.Accent;
        _code.Text = $"OndaTheme.Apply(\n    OndaThemeMode.{OndaTheme.Mode},\n    Color.FromArgb({a.R}, {a.G}, {a.B}));\n\nOndaTheme.Radius = {OndaTheme.Radius};";
    }

    protected override void LayoutPage(Rectangle r)
    {
        int leftW = Math.Min(520, (r.Width - Gap) / 2);
        _themeCard.SetBounds(r.X, r.Y, leftW, 128);
        _mode.SetBounds(18, _themeCard.ContentTop, leftW - 36, 38);

        _accentCard.SetBounds(r.X, _themeCard.Bottom + Gap, leftW, 128);
        int sx = 18;
        foreach (var b in _swatches) { b.Location = new Point(sx, _accentCard.ContentTop - 2); sx += 54; }

        _shapeCard.SetBounds(r.X, _accentCard.Bottom + Gap, leftW, 128);
        _radius.SetBounds(18, _shapeCard.ContentTop, leftW - 36, 38);

        _codeCard.SetBounds(r.X, _shapeCard.Bottom + Gap, leftW, Math.Max(150, r.Bottom - _shapeCard.Bottom - Gap));
        _code.SetBounds(18, _codeCard.ContentTop, leftW - 36, _codeCard.Height - _codeCard.ContentTop - 12);

        int px = r.X + leftW + Gap, pw = r.Width - leftW - Gap;
        _preview.SetBounds(px, r.Y, pw, r.Height);
        int iw = pw - 36, y = _preview.ContentTop;
        _pvStat.SetBounds(18, y, iw, 150); y += 150 + 20;
        _pvText.SetBounds(18, y, iw, 0); y += _pvText.Height + 6;
        _pvSwitch.SetBounds(18, y, iw, 28); y += 44;
        _pvCancel.SetBounds(iw + 18 - 120 - 10 - 140, y, 120, 36);
        _pvSave.SetBounds(iw + 18 - 140, y, 140, 36);
    }
}
