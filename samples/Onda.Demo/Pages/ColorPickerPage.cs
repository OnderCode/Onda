namespace Onda.Demo.Pages;

/// <summary>Renk seçici ve bölünmüş düğme: etiket rengi seçimi, kayıt düğmesi.</summary>
sealed class ColorPickerPage : PageBase
{
    readonly OndaCard _colors = new() { Title = "Etiket rengi", Icon = "" };
    readonly OndaCard _save = new() { Title = "Kaydet düğmesi", Icon = "" };

    readonly OndaColorPicker _label = new() { Label = "Etiket rengi", Value = Color.FromArgb(37, 99, 235), HelperText = "Kutuya #hex yazabilir ya da paneli açabilirsiniz." };
    readonly OndaColorPicker _fill = new() { Label = "Arka plan (saydamlıklı)", AllowAlpha = true, Value = Color.FromArgb(160, 5, 150, 105) };
    readonly OndaColorPicker _brand = new() { Label = "Kurumsal palet", HelperText = "Panele özel renkler eklenmiş." };
    readonly OndaLabel _preview = new() { Text = "VIP müşteri", Style = OndaLabelStyle.Strong, TextAlign = ContentAlignment.MiddleCenter, AutoSize = false };
    readonly OndaLabel _previewHint = new() { Style = OndaLabelStyle.Muted, AutoSize = false };
    readonly OndaLabel _keys = new() { Style = OndaLabelStyle.Muted, AutoSize = false };

    readonly OndaSplitButton _split = new() { Text = "Kaydet", Icon = "", Width = 170 };
    readonly OndaSplitButton _splitMem = new() { Text = "Kaydet", Icon = "", Kind = OndaButtonKind.Soft, Width = 220, RememberLast = true };
    readonly OndaSplitButton _splitOut = new() { Text = "Dışa aktar", Kind = OndaButtonKind.Secondary, Icon = "", Width = 170 };
    readonly OndaLabel _result = new() { Style = OndaLabelStyle.Caption, AutoSize = false };
    readonly OndaLabel _saveHint = new() { Style = OndaLabelStyle.Muted, AutoSize = false };

    public ColorPickerPage() : base("Renk seçici ve bölünmüş düğme",
        "Renk seçici: kare, ton ve saydamlık çubukları, hex/RGB/HSL, hazır ve son kullanılan renkler, ekrandan renk alma. Bölünmüş düğme: ana eylem + menü.")
    {
        _brand.CustomColors = new[]
        {
            Color.FromArgb(0, 83, 156), Color.FromArgb(0, 122, 204), Color.FromArgb(255, 183, 0), Color.FromArgb(232, 17, 35),
            Color.FromArgb(0, 153, 188), Color.FromArgb(104, 33, 122), Color.FromArgb(16, 124, 16), Color.FromArgb(118, 118, 118),
        };
        _brand.Value = Color.FromArgb(0, 83, 156);
        _label.ValueChanged += (_, _) => UpdatePreview();
        _fill.ValueChanged += (_, _) => UpdatePreview();
        UpdatePreview();
        _keys.Text = "Klavye (panel açıkken): oklar kare üzerinde, Shift ×10, Ctrl+←/→ ton, Ctrl+↑/↓ saydamlık, Enter kapatır. Damlalık: tıkla, Esc vazgeç, oklar 1 piksel.";

        _split.AddItem("Kaydet ve kapat", "", () => _result.Text = "Kaydedildi ve kapatıldı.", "Ctrl+Enter");
        _split.AddItem("Kaydet ve yeni", "", () => _result.Text = "Kaydedildi, yeni kayıt açıldı.", "Ctrl+Shift+N");
        _split.AddSeparator();
        _split.AddItem("Taslak olarak kaydet", "", () => _result.Text = "Taslak olarak kaydedildi.");
        _split.ButtonClick += (_, _) => _result.Text = "Kaydedildi.";

        _splitMem.AddItem("Kaydet", "");
        _splitMem.AddItem("Kaydet ve kapat", "");
        _splitMem.AddItem("Kaydet ve yeni", "");
        _splitMem.AddItem("Taslak olarak kaydet", "");
        _splitMem.ItemClick += (_, e) => _result.Text = $"“{e.Item.Text}” çalıştı (son seçim ana eylem oldu).";

        _splitOut.AddItem("PDF olarak", "");
        _splitOut.AddItem("Excel olarak", "");
        _splitOut.AddItem("CSV olarak", "");
        _splitOut.ButtonClick += (_, _) => _result.Text = "Dışa aktarma penceresi açıldı.";
        _splitOut.ItemClick += (_, e) => _result.Text = $"{e.Item.Text} dışa aktarıldı.";

        _saveHint.Text = "Alt+↓ ya da F4 menüyü açar. Ortadaki düğmede son seçilen öğe ana eylem olur (RememberLast).";
        _result.Text = "";

        _colors.Controls.AddRange(new Control[] { _label, _fill, _brand, _preview, _previewHint, _keys });
        _save.Controls.AddRange(new Control[] { _split, _splitMem, _splitOut, _result, _saveHint });
        Controls.AddRange(new Control[] { _colors, _save });
    }

    void UpdatePreview()
    {
        var back = _label.Value.IsEmpty ? C(Color.Gray) : _label.Value;
        _preview.BackColor = back;
        _preview.ForeColor = 0.299 * back.R + 0.587 * back.G + 0.114 * back.B > 150 ? Color.FromArgb(30, 30, 30) : Color.White;
        _previewHint.Text = $"Etiket {OndaColorMathHex(_label.Value)} · arka plan {OndaColorMathHex(_fill.Value)}";
        _fill.Invalidate();
    }

    static Color C(Color c) => c;
    static string OndaColorMathHex(Color c) => c.IsEmpty ? "—" : c.A < 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}{c.A:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    protected override void LayoutPage(Rectangle r)
    {
        int cw = Math.Min(560, r.Width);
        int top = _colors.ContentTop;
        int iw = cw - 36;
        _colors.SetBounds(r.X, r.Y, cw, top + 3 * (_label.Height + 6) + 120);
        _label.SetBounds(18, top, iw, _label.Height);
        _fill.SetBounds(18, _label.Bottom + 6, iw, _fill.Height);
        _brand.SetBounds(18, _fill.Bottom + 6, iw, _brand.Height);
        _preview.SetBounds(18, _brand.Bottom + 8, 160, 34);
        _previewHint.SetBounds(190, _brand.Bottom + 16, iw - 172, 20);
        _keys.SetBounds(18, _preview.Bottom + 8, iw, 40);
        _colors.Height = _keys.Bottom + 18;

        int sx = r.X + cw + Gap;
        int sw = Math.Max(300, r.Width - cw - Gap);
        int st = _save.ContentTop;
        _save.SetBounds(sx, r.Y, sw, st + 240);
        _split.Location = new Point(18, st);
        _splitMem.Location = new Point(18, st + 56);
        _splitOut.Location = new Point(18, st + 112);
        _result.SetBounds(18, st + 160, sw - 36, 20);
        _saveHint.SetBounds(18, st + 184, sw - 36, 40);
        _save.Height = _saveHint.Bottom + 18;
    }
}
