using Onda;

namespace SirketApp.Pages;

/// <summary>Görünüm ayarları: tema, vurgu rengi, köşe yuvarlaklığı ve animasyonlar. Seçimler hemen uygulanır ve saklanır.</summary>
sealed class SettingsPage : OndaPage
{
    const int Gap = 20;
    static readonly (string Name, Color Color)[] Accents =
    {
        ("Mavi", Color.FromArgb(37, 99, 235)),
        ("Mor", Color.FromArgb(124, 58, 237)),
        ("Yeşil", Color.FromArgb(5, 150, 105)),
        ("Turuncu", Color.FromArgb(234, 88, 12)),
        ("Pembe", Color.FromArgb(219, 39, 119)),
    };
    static readonly (string Name, int Radius)[] Corners = { ("Keskin", 2), ("Orta", 8), ("Yuvarlak", 14) };

    readonly OndaCard _look = new() { Title = "Görünüm", Icon = "" };
    readonly OndaLabel _themeLabel = new() { Text = "Tema", Style = OndaLabelStyle.Strong };
    readonly OndaSegmented _theme = new() { Items = new[] { "Açık", "Koyu" } };
    readonly OndaLabel _accentLabel = new() { Text = "Vurgu rengi", Style = OndaLabelStyle.Strong };
    readonly OndaSegmented _accent = new() { Items = Accents.Select(a => a.Name).ToArray() };
    readonly OndaLabel _cornerLabel = new() { Text = "Köşeler", Style = OndaLabelStyle.Strong };
    readonly OndaSegmented _corner = new() { Items = Corners.Select(c => c.Name).ToArray() };
    readonly OndaSwitch _animations = new() { Text = "Animasyonlar" };

    readonly OndaCard _about = new() { Title = "Hakkında", Icon = "" };
    readonly OndaLabel _aboutText = new() { Style = OndaLabelStyle.Muted, AutoSize = false };

    bool _loading;

    public SettingsPage()
    {
        Subtitle = "Seçimleriniz hemen uygulanır ve bir sonraki açılışta hatırlanır.";
        _look.Controls.AddRange(new Control[] { _themeLabel, _theme, _accentLabel, _accent, _cornerLabel, _corner, _animations });
        _about.Controls.Add(_aboutText);
        Content.Controls.AddRange(new Control[] { _look, _about });

        _aboutText.Text =
            "SirketApp, Onda bileşen çatısıyla oluşturuldu.\n\n" +
            "Yeni bir sayfa eklemek için Pages klasörüne OndaPage sınıfından türeyen bir sınıf yazın, " +
            "Program.cs içindeki BuildShell yöntemine bir satır ekleyin.\n\n" +
            "Kılavuz: github.com/OnderCode/Onda/tree/main/docs";

        _theme.SelectedIndexChanged += (_, _) => Apply();
        _accent.SelectedIndexChanged += (_, _) => Apply();
        _corner.SelectedIndexChanged += (_, _) => Apply();
        _animations.CheckedChanged += (_, _) => { if (!_loading) OndaTheme.Animations = _animations.Checked; };
    }

    protected override void OnNavigatedTo(object? parameter)
    {
        // Tema yan menüden de değişebilir; seçimleri güncel hâle getir
        _loading = true;
        _theme.SelectedIndex = OndaTheme.Mode == OndaThemeMode.Dark ? 1 : 0;
        int a = Array.FindIndex(Accents, x => x.Color.ToArgb() == OndaTheme.Accent.ToArgb());
        _accent.SelectedIndex = a < 0 ? 0 : a;
        int c = Array.FindIndex(Corners, x => x.Radius == OndaTheme.Radius);
        _corner.SelectedIndex = c < 0 ? 1 : c;
        _animations.Checked = OndaTheme.Animations;
        _loading = false;
    }

    void Apply()
    {
        if (_loading || _theme.SelectedIndex < 0 || _accent.SelectedIndex < 0 || _corner.SelectedIndex < 0) return;
        // Seçimi OndaApp saklar (RememberTheme)
        OndaTheme.Radius = Corners[_corner.SelectedIndex].Radius;
        OndaTheme.Apply(_theme.SelectedIndex == 1 ? OndaThemeMode.Dark : OndaThemeMode.Light, Accents[_accent.SelectedIndex].Color);
    }

    protected override void LayoutContent(Rectangle r)
    {
        int lookW = Math.Min(560, r.Width);
        int x = 18, w = lookW - 36, y = _look.ContentTop + 4;
        foreach (var (label, input) in new (Control, Control)[] { (_themeLabel, _theme), (_accentLabel, _accent), (_cornerLabel, _corner) })
        {
            label.SetBounds(x, y, w, 22);
            input.SetBounds(x, y + 26, w, input.Height);
            y += 26 + input.Height + 18;
        }
        _animations.SetBounds(x, y, w, _animations.Height);
        y += _animations.Height + 20;
        _look.SetBounds(r.X, r.Y, lookW, y);

        int aboutX = r.X + lookW + Gap, aboutW = r.Right - aboutX;
        if (aboutW >= 260)
            _about.SetBounds(aboutX, r.Y, aboutW, y);
        else
            _about.SetBounds(r.X, r.Y + y + Gap, lookW, Math.Max(120, Math.Min(220, r.Bottom - (r.Y + y + Gap))));
        _aboutText.SetBounds(18, _about.ContentTop, _about.Width - 36, _about.Height - _about.ContentTop - 16);
    }
}
