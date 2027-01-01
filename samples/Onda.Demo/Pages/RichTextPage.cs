namespace Onda.Demo.Pages;

/// <summary>Zengin metin düzenleyici: biçimlendir, RTF ve HTML çıktısını canlı gör.</summary>
sealed class RichTextPage : PageBase
{
    readonly OndaCard _editCard = new() { Title = "Düzenleyici", Icon = "" };
    readonly OndaCard _outCard = new() { Title = "Çıktı (HTML)", Icon = "" };
    readonly OndaRichTextEditor _editor = new();
    readonly OndaTextBox _html = new() { Multiline = true, ReadOnly = true, MinLines = 8 };
    readonly OndaSwitch _readOnly = new() { Text = "Salt okunur", Width = 150 };
    readonly OndaSwitch _toolbar = new() { Text = "Araç çubuğu", Checked = true, Width = 160 };
    readonly OndaButton _load = new() { Text = "Örnek metin", Kind = OndaButtonKind.Secondary, Width = 130 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, AutoSize = false };

    public RichTextPage() : base("Zengin metin",
        "Kalın, italik, altı çizili, renk, boyut, madde işareti ve hizalama. İçerik RTF olarak saklanır; HTML çıktısı basit bir dışa aktarmadır.")
    {
        _hint.Text = "Kısayollar: Ctrl+B, Ctrl+I, Ctrl+U. HTML çıktısı paragraf, kalın/italik/altı çizili/üstü çizili, renk, boyut, hizalama ve madde işaretini içerir; yazı tipi, tablo ve resim aktarılmaz.";
        _editor.ContentChanged += (_, _) => _html.Text = _editor.Html;
        _readOnly.CheckedChanged += (_, _) => _editor.ReadOnly = _readOnly.Checked;
        _toolbar.CheckedChanged += (_, _) => _editor.ToolbarVisible = _toolbar.Checked;
        _load.Click += (_, _) => Sample();
        _editCard.Controls.AddRange(new Control[] { _editor, _readOnly, _toolbar, _load });
        _outCard.Controls.AddRange(new Control[] { _html, _hint });
        Controls.AddRange(new Control[] { _editCard, _outCard });
        Sample();
    }

    void Sample()
    {
        _editor.Text = "Haftalık ürün notu\nStok sayımı cuma günü yapılacak.\nKritik ürünler: boru, vana, silikon\nSorular için depo sorumlusuna ulaşın.";
        _editor.Select(0, _editor.Text.IndexOf('\n'));
        _editor.ToggleStyle(FontStyle.Bold);
        _editor.ChangeFontSize(4);
        _editor.Select(_editor.Text.IndexOf("Kritik", StringComparison.Ordinal), "Kritik ürünler: boru, vana, silikon".Length);
        _editor.ToggleBullet();
        _editor.Select(0, 0);
        _html.Text = _editor.Html;
    }

    protected override void LayoutPage(Rectangle r)
    {
        int top = _editCard.ContentTop;
        int half = (r.Width - Gap) * 3 / 5;
        int h = r.Height;
        _editCard.SetBounds(r.X, r.Y, half, h);
        _editor.SetBounds(18, top, half - 36, Math.Max(120, h - top - 70));
        int by = _editor.Bottom + 14;
        _readOnly.Location = new Point(18, by + 4);
        _toolbar.Location = new Point(_readOnly.Right + 10, by + 4);
        _load.Location = new Point(half - 18 - _load.Width, by);

        int ow = r.Width - half - Gap;
        _outCard.SetBounds(r.X + half + Gap, r.Y, ow, h);
        int ot = _outCard.ContentTop;
        _html.SetBounds(18, ot, ow - 36, Math.Max(100, h - ot - 120));
        _hint.SetBounds(18, _html.Bottom + 12, ow - 36, 80);
    }
}
