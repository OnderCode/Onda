namespace Onda.Demo.Pages;

sealed class ComponentsPage : PageBase
{
    readonly OndaCard _buttons = new() { Title = "Butonlar", Icon = "" };
    readonly OndaCard _inputs = new() { Title = "Giriş alanları", Icon = "" };
    readonly OndaCard _choices = new() { Title = "Seçimler", Icon = "" };
    readonly OndaCard _notify = new() { Title = "Bildirimler", Icon = "" };

    readonly Control[] _kinds, _actions, _specials;
    readonly Control[][] _inputRows, _choiceRows, _notifyRows;

    public ComponentsPage() : base("Bileşenler", "Onda'nın bütün parçaları tek ekranda. Üzerlerine gelin, tıklayın, yazın; hepsi canlı.")
    {
        _kinds = Enum.GetValues<OndaButtonKind>().Select(k => (Control)new OndaButton { Text = k.ToString(), Kind = k }).ToArray();
        _actions = new[] { OndaAction.Save, OndaAction.New, OndaAction.Edit, OndaAction.Delete, OndaAction.Print, OndaAction.Excel, OndaAction.Search, OndaAction.Refresh }
            .Select(a => (Control)new OndaButton { Action = a }).ToArray();

        var busy = new OndaButton { Text = "Tıkla: yükleniyor", Icon = "", Kind = OndaButtonKind.Soft };
        busy.Click += async (_, _) => { busy.Busy = true; await Task.Delay(1800); busy.Busy = false; OndaToast.Success("İşlem tamamlandı."); };
        var mail = new OndaButton { Icon = "", Text = "", Kind = OndaButtonKind.Secondary, Badge = "3", Width = 44 };
        mail.Click += (_, _) => { mail.Badge = ""; OndaToast.Info("3 yeni mesaj okundu."); };
        _specials = new Control[]
        {
            new OndaButton { Text = "Degrade", Icon = "", Gradient = true, Shape = OndaButtonShape.Pill },
            new OndaButton { Text = "Hap şekli", Kind = OndaButtonKind.Outline, Shape = OndaButtonShape.Pill },
            new OndaButton { Text = "Keskin", Kind = OndaButtonKind.Secondary, Shape = OndaButtonShape.Sharp },
            new OndaButton { Text = "Pembe", CustomColor = Color.FromArgb(219, 39, 119), Icon = "" },
            new OndaButton { Text = "Kısayol", Kind = OndaButtonKind.Soft, Shortcut = Keys.F9, Icon = "" },
            new OndaButton { Text = "Pasif", Enabled = false },
            busy,
            mail,
        };
        ((OndaButton)_specials[4]).Click += (_, _) => OndaToast.Info("F9 tuşu bu butonu formun her yerinden tıklar.", "Klavye kısayolu");

        // giriş alanları
        var city = new OndaLookup { Label = "Şehir (Lookup)", DataSource = DemoData.Cities, Placeholder = "Yazın: iz, ant…" };
        var rep = new OndaLookup { Label = "Temsilci (çok kolonlu)", DisplayMember = "Name", PopupWidth = 520 };
        rep.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
        rep.Columns.Add(new OndaGridColumn("Name", "Ad soyad", 160));
        rep.Columns.Add(new OndaGridColumn("Region", "Bölge", 120));
        rep.Columns.Add(new OndaGridColumn("Target", "Aylık hedef", 150, OndaColumnKind.Money));
        rep.DataSource = DemoData.Reps;
        var group = new OndaComboBox { Label = "Grup (ComboBox)" };
        foreach (var g in DemoData.Groups) group.Items.Add(g);
        group.SelectedItem = "Kurumsal";
        _inputRows = new[]
        {
            Row(new OndaTextBox { Label = "Ad soyad", Required = true, Icon = "", Placeholder = "Zorunlu alan" },
                new OndaTextBox { Label = "Parola", Kind = OndaInputKind.Password, Text = "onda1234" }),
            Row(new OndaTextBox { Label = "T.C. kimlik no", Kind = OndaInputKind.Tckn, HelperText = "Yanlış yazıp çıkın, görün" },
                new OndaTextBox { Label = "Tutar", Kind = OndaInputKind.Money, Text = "125000" }),
            Row(city, rep),
            Row(group, new OndaDatePicker { Label = "Tarih", Value = DateTime.Today }),
            Row(new OndaTextBox { Label = "Açıklama (çok satır, sayaçlı)", Multiline = true, MinLines = 4, MaxLength = 200, ShowCounter = true, Placeholder = "Kısa bir not yazın…", HelperText = "Enter yeni satır, Ctrl+Enter formu gönderir" }),
            Row(new OndaTextBox { Label = "Fatura no (maske)", Mask = "LLL-0000000", Placeholder = "ABC-1234567", HelperText = "L harf, 0 rakam; yazarken - kendiliğinden gelir" },
                new OndaTextBox { Label = "Doğum tarihi (maske)", Mask = "00.00.0000", Icon = "", Placeholder = "GG.AA.YYYY", HelperText = "Eksik bırakıp çıkın, hatayı görün" }),
        };

        // seçimler
        var seg = new OndaSegmented { Items = new[] { "Günlük", "Haftalık", "Aylık" }, SelectedIndex = 1 };
        _choiceRows = new[]
        {
            Row(new OndaSwitch { Text = "Bildirimler", Checked = true }, new OndaSwitch { Text = "Otomatik yedek" }),
            Row(new OndaCheckBox { Text = "Beni hatırla", Checked = true }, new OndaCheckBox { Text = "Bülten" }),
            Row(new OndaRadio { Text = "TL", GroupName = "pb", Checked = true }, new OndaRadio { Text = "USD", GroupName = "pb" }, new OndaRadio { Text = "EUR", GroupName = "pb" }),
            Row(seg),
        };

        // bildirimler
        var t1 = new OndaButton { Text = "Başarılı", Kind = OndaButtonKind.Soft, CustomColor = OndaTheme.Colors.Success, ButtonSize = OndaButtonSize.Small, Icon = "" };
        var t2 = new OndaButton { Text = "Hata", Kind = OndaButtonKind.Soft, CustomColor = OndaTheme.Colors.Danger, ButtonSize = OndaButtonSize.Small, Icon = "" };
        var m1 = new OndaButton { Text = "Onay sor", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small, Icon = "" };
        var m2 = new OndaButton { Text = "Bilgi kutusu", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small, Icon = "" };
        t1.Click += (_, _) => OndaToast.Success("Fatura FTR2026001245 kaydedildi.");
        t2.Click += (_, _) => OndaToast.Error("Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.");
        m1.Click += (_, _) =>
        {
            bool yes = OndaMessageBox.Ask(FindForm(), "Seçili 12 fatura e-arşive gönderilsin mi?", "Gönderim onayı");
            OndaToast.Show(yes ? "Faturalar gönderildi." : "Gönderim iptal edildi.", yes ? OndaMessageKind.Success : OndaMessageKind.Warning);
        };
        m2.Click += (_, _) => OndaMessageBox.Info(FindForm(), "Mesaj kutuları da temaya uyar, Esc ile kapanır, Enter ile onaylanır.", "Bilgi");
        _notifyRows = new[] { Row(t1, t2), Row(m1, m2) };

        Controls.AddRange(new Control[] { _buttons, _inputs, _choices, _notify });
    }

    protected override void LayoutPage(Rectangle r)
    {
        _buttons.SetBounds(r.X, r.Y, r.Width, 10);
        _buttons.Height = Rows(_buttons, _kinds, _actions, _specials);

        int y = _buttons.Bottom + Gap;
        int leftW = (int)((r.Width - Gap) * 0.62);
        _inputs.SetBounds(r.X, y, leftW, 10);
        _inputs.Height = Rows(_inputs, _inputRows);

        int rx = r.X + leftW + Gap, rw = r.Width - leftW - Gap;
        _choices.SetBounds(rx, y, rw, 10);
        _choices.Height = Rows(_choices, _choiceRows);
        _notify.SetBounds(rx, _choices.Bottom + Gap, rw, 10);
        _notify.Height = Rows(_notify, _notifyRows);
    }
}
