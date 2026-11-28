namespace Onda.Demo.Pages;

/// <summary>Sekmeler ve araç çubuğu: ERP "Cari kart" ekranı örneği.</summary>
sealed class TabsPage : PageBase
{
    readonly OndaToolbar _bar = new();
    readonly OndaTabs _tabs = new();
    readonly OndaTabPage _general = new("Genel") { Icon = "" };
    readonly OndaTabPage _addresses = new("Adresler") { Icon = "" };
    readonly OndaTabPage _moves = new("Hareketler") { Icon = "", Badge = "12" };
    readonly OndaTabPage _notes = new("Notlar") { Icon = "", Closable = true };
    readonly OndaTextBox _note = new() { Label = "Not" };

    public TabsPage() : base("Sekmeler ve araç çubuğu", "ERP ekranlarının iskeleti: üstte işlem şeridi, altında sekmeli cari kartı. Ctrl+Tab ile sekmeler arasında gezin; sekmeleri sürükleyerek sıralayın (klavyede Ctrl+Shift+←/→).")
    {
        _bar.AddAction(OndaAction.New, (_, _) => OndaToast.Info("Yeni cari kartı açıldı."));
        _bar.AddAction(OndaAction.Save, (_, _) => OndaToast.Success("Cari kart kaydedildi.")).Hint = "Kaydet (Ctrl+S)";
        var del = _bar.AddAction(OndaAction.Delete, (_, _) => OndaToast.Warning("Silme için onay gerekir."));
        del.Hint = "Seçili kartı sil";
        _bar.AddSeparator();
        var print = _bar.AddAction(OndaAction.Print);
        print.DropDownItems.Add(new OndaToolbarButton("Cari ekstre", "", (_, _) => OndaToast.Info("Cari ekstre hazırlanıyor.")));
        print.DropDownItems.Add(new OndaToolbarButton("Bakiye özeti", "", (_, _) => OndaToast.Info("Bakiye özeti hazırlanıyor.")));
        print.DropDownItems.Add(new OndaToolbarSeparator());
        print.DropDownItems.Add(new OndaToolbarButton("Etiket yazdır", "", (_, _) => OndaToast.Info("Etiket yazıcıya gönderildi.")));
        _bar.AddSpacer();
        _bar.AddAction(OndaAction.Excel, (_, _) => OndaToast.Success("Excel'e aktarıldı.")).Hint = "Hareketleri Excel'e aktar";

        Fill(_general,
            new OndaTextBox { Label = "Cari kodu", Text = "120.01.0042" },
            new OndaTextBox { Label = "Unvan", Text = "Ege Yapı Malzemeleri Ltd. Şti." },
            new OndaTextBox { Label = "Vergi no", Kind = OndaInputKind.Text, Text = "1234567890" },
            new OndaDatePicker { Label = "Açılış tarihi", Value = new DateTime(2021, 3, 15) });
        Fill(_addresses,
            new OndaTextBox { Label = "Fatura adresi", Text = "Kemeraltı Cd. No:18" },
            new OndaTextBox { Label = "İlçe / Şehir", Text = "Konak / İzmir" },
            new OndaTextBox { Label = "Telefon", Kind = OndaInputKind.Phone, Text = "02324445566" },
            new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email, Text = "muhasebe@egeyapi.example" });
        Fill(_moves,
            new OndaTextBox { Label = "Dönem borcu", Kind = OndaInputKind.Money, Text = "184250" },
            new OndaTextBox { Label = "Dönem alacağı", Kind = OndaInputKind.Money, Text = "96400" });
        _note.Text = "Vadesi geçen iki fatura için ödeme sözü alındı. Ayın 25'inde yeniden aranacak.";
        _note.Location = new Point(18, 18);
        _notes.Controls.Add(_note);
        _notes.Resize += (_, _) => _note.Width = Math.Max(100, _notes.ClientSize.Width - 36);

        _tabs.TabPages.Add(_general);
        _tabs.TabPages.Add(_addresses);
        _tabs.TabPages.Add(_moves);
        _tabs.TabPages.Add(_notes);
        foreach (var (title, icon, badge) in new[] { ("Belgeler", "", ""), ("Siparişler", "", "5"), ("Teklifler", "", ""), ("Kişiler", "", "3"), ("Tahsilatlar", "", "") })
            _tabs.TabPages.Add(new OndaTabPage(title) { Icon = icon, Badge = badge, Closable = title == "Teklifler" });
        _tabs.TabsReordered += (_, e) => OndaToast.Info($"{e.Page.Text} sekmesi {e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya taşındı.", "Sekme sırası");
        _tabs.TabClosing += (_, e) =>
        {
            if (_note.Text.Length > 0 && !OndaMessageBox.Ask(this, "Notlar sekmesi kapatılsın mı?", "Sekmeyi kapat"))
                e.Cancel = true;
        };

        Controls.Add(_bar);
        Controls.Add(_tabs);
    }

    static void Fill(OndaTabPage page, params Control[] fields)
    {
        int y = 18;
        foreach (var f in fields)
        {
            f.Location = new Point(18, y);
            f.Width = 360;
            page.Controls.Add(f);
            y += f.Height + 12;
        }
    }

    protected override void LayoutPage(Rectangle r)
    {
        _bar.SetBounds(r.X, r.Y, r.Width, 44);
        _tabs.SetBounds(r.X, r.Y + 44 + Gap, r.Width, Math.Max(120, r.Height - 44 - Gap));
    }
}
