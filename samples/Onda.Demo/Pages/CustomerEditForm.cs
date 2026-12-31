namespace Onda.Demo.Pages;

/// <summary>Müşteri kartı: sekmeler, akıllı alanlar, lookup, tarih ve doğrulama.</summary>
sealed class CustomerEditForm : OndaForm
{
    const int M = 28;
    readonly Customer _c;

    readonly OndaSegmented _tabs = new() { Items = new[] { "Genel bilgiler", "Finans ve iletişim" } };
    readonly OndaPanel _general = new();
    readonly OndaPanel _finance = new();
    readonly OndaCard _genCard = new();
    readonly OndaCard _finCard = new();

    readonly OndaTextBox _name = new() { Label = "Ünvan", Required = true, Icon = "" };
    readonly OndaTextBox _code = new() { Label = "Müşteri kodu", ReadOnly = true };
    readonly OndaTextBox _tax = new() { Label = "Vergi no", Kind = OndaInputKind.Vkn, HelperText = "10 hane, GİB algoritmasıyla doğrulanır" };
    readonly OndaComboBox _group = new() { Label = "Müşteri grubu", Required = true };
    readonly OndaLookup _city = new() { Label = "Şehir", Required = true, Placeholder = "Yazın: ist, ank…" };
    readonly OndaLookup _rep = new() { Label = "Satış temsilcisi", Required = true, DisplayMember = "Name", ValueMember = "Code", PopupWidth = 560, HelperText = "Kod, ad veya bölgeyle arayın" };
    readonly OndaDatePicker _created = new() { Label = "Kayıt tarihi", Required = true, HelperText = "İpucu: \"5\" yazın → bu ayın 5'i, ↑↓ gün değiştirir" };

    readonly OndaTextBox _iban = new() { Label = "IBAN", Kind = OndaInputKind.Iban, HelperText = "Demo verisinde boş; doğrulamayı denemek için yazın" };
    readonly OndaTextBox _limit = new() { Label = "Kredi limiti", Kind = OndaInputKind.Money, Required = true };
    readonly OndaTextBox _due = new() { Label = "Vade", Kind = OndaInputKind.Integer, Suffix = "gün" };
    readonly OndaTextBox _mail = new() { Label = "E-posta", Kind = OndaInputKind.Email };
    readonly OndaTextBox _contact = new() { Label = "Yetkili kişi", Icon = "\uE77B" };
    readonly OndaSwitch _active = new() { Text = "Aktif müşteri" };
    readonly OndaSwitch _einv = new() { Text = "E-fatura mükellefi" };
    readonly OndaCheckBox _sms = new() { Text = "SMS ile bilgilendirme" };
    readonly OndaCheckBox _mailOk = new() { Text = "E-posta ile bilgilendirme" };

    readonly OndaButton _cancel = new() { Action = OndaAction.Cancel, DialogResult = DialogResult.Cancel, Width = 120 };
    readonly OndaButton _save = new() { Action = OndaAction.Save, Shortcut = Keys.F2, Width = 150 };

    public CustomerEditForm(Customer c, bool isNew)
    {
        _c = c;
        Text = isNew ? "Yeni müşteri" : $"Müşteri kartı  •  {c.Code}";
        TitleIcon = "";
        ShowMinimizeButton = ShowMaximizeButton = false;
        Resizable = false;
        CloseOnEscape = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(820, 660);

        foreach (var g in DemoData.Groups) _group.Items.Add(g);
        _city.DataSource = DemoData.Cities;
        _rep.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
        _rep.Columns.Add(new OndaGridColumn("Name", "Ad soyad", 170));
        _rep.Columns.Add(new OndaGridColumn("Region", "Bölge", 130));
        _rep.Columns.Add(new OndaGridColumn("Target", "Aylık hedef", 160, OndaColumnKind.Money));
        _rep.DataSource = DemoData.Reps;

        // değerleri yükle
        _name.Text = c.Name; _code.Text = c.Code; _tax.Text = c.TaxNo;
        _group.SelectedItem = c.Group; _city.SelectedItem = c.City; _rep.SelectedItem = c.Rep; _created.Value = c.Created;
        _iban.Text = c.Iban; _limit.Number = c.Limit; _due.Text = c.DueDays.ToString();
        _mail.Text = c.Email; _contact.Text = c.Contact;
        _active.Checked = c.Status != "Pasif"; _einv.Checked = c.EInvoice; _sms.Checked = c.SmsOk; _mailOk.Checked = c.MailOk;

        _genCard.Dock = _finCard.Dock = DockStyle.Fill;
        _general.Padding = _finance.Padding = new Padding(0);
        _general.Controls.Add(_genCard);
        _finance.Controls.Add(_finCard);
        Controls.AddRange(new Control[] { _tabs, _general, _finance, _cancel, _save });

        _tabs.SelectedIndexChanged += (_, _) => ShowTab(_tabs.SelectedIndex);
        _save.Click += (_, _) => Save();
        Resize += (_, _) => DoLayout();
        DoLayout();
        ShowTab(0);
        OndaTrail.SetRecord(this, c); // geri dönünce hangi müşterinin kartı açılacak
        OndaFind.Include(_general); OndaFind.Include(_finance); // sayfaları bu form gösterip gizliyor
    }

    /// <summary>Müşteri kartını açar (OndaTrail kapanmış kartı da bununla açar).</summary>
    public static void OpenCard(string code)
    {
        if (DemoData.Customers.FirstOrDefault(c => c.Code == code) is not { } c) return;
        using var f = new CustomerEditForm(c, isNew: false);
        f.ShowDialog(ActiveForm);
    }

    /// <summary>Kontrolün bulunduğu bölümü gösterir.</summary>
    public void Reveal(Control c) => ShowTab(_finance.Contains(c) ? 1 : 0);

    /// <summary>Ekran turu: vadeyi değiştirip kaydeder.</summary>
    public async Task DemoCall()
    {
        ShowTab(1);
        TrailPage.SelectText(_due);
        await TrailPage.Keyboard("45");
        _c.DueDays = 45;
        DialogResult = DialogResult.OK;
    }

    void ShowTab(int i)
    {
        _general.Visible = i == 0;
        _finance.Visible = i == 1;
        _tabs.SelectedIndex = i;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _name.FocusInput();
    }

    void DoLayout()
    {
        int w = ClientSize.Width - M * 2;
        int top = CaptionHeight + 22;
        _tabs.SetBounds(M, top, 360, 38);
        int panelTop = top + 38 + 16;
        int panelH = ClientSize.Height - panelTop - 36 - 24 - 16;
        _general.SetBounds(M, panelTop, w, panelH);
        _finance.SetBounds(M, panelTop, w, panelH);
        RightAlign(ClientSize.Width - M, ClientSize.Height - 36 - 22, _cancel, _save);

        Rows(_genCard, new Control[] { _name }, new Control[] { _code, _tax }, new Control[] { _group, _city }, new Control[] { _rep, _created });
        Rows(_finCard, new Control[] { _iban }, new Control[] { _limit, _due }, new Control[] { _mail, _contact }, new Control[] { _active, _einv }, new Control[] { _sms, _mailOk });
    }

    static void Rows(OndaCard card, params Control[][] rows)
    {
        int inner = card.Width - 40, y = 20;
        foreach (var row in rows)
        {
            int cw = (inner - 16 * (row.Length - 1)) / row.Length, x = 20, rowH = 0;
            foreach (var ctl in row)
            {
                if (ctl.Parent != card) card.Controls.Add(ctl);
                ctl.SetBounds(x, y, cw, ctl.Height);
                x += cw + 16;
                rowH = Math.Max(rowH, ctl.Height);
            }
            y += rowH + 6;
        }
    }

    static void RightAlign(int right, int y, params Control[] items)
    {
        int x = right;
        for (int i = items.Length - 1; i >= 0; i--) { x -= items[i].Width; items[i].Location = new Point(x, y); x -= 10; }
    }

    async void Save()
    {
        if (!OndaValidate.All(this, out var bad))
        {
            if (bad != null && _finance.Contains(bad)) ShowTab(1);
            else if (bad != null) ShowTab(0);
            bad?.FocusInput();
            OndaToast.Error("Kırmızı işaretli alanları düzeltin.", "Kaydedilemedi");
            return;
        }
        _save.Busy = true;
        await Task.Delay(700); // veritabanına yazıyormuş gibi
        _save.Busy = false;

        _c.Name = _name.CleanText; _c.TaxNo = _tax.CleanText;
        _c.Group = _group.SelectedItem as string ?? ""; _c.City = _city.SelectedItem as string ?? "";
        _c.Rep = _rep.SelectedItem as Representative; _c.Created = _created.Value ?? DateTime.Today;
        _c.Iban = _iban.Text; _c.Limit = _limit.Number ?? 0; _c.DueDays = int.TryParse(_due.Text, out var d) ? d : 0;
        _c.Email = _mail.CleanText; _c.Contact = _contact.CleanText;
        _c.EInvoice = _einv.Checked; _c.SmsOk = _sms.Checked; _c.MailOk = _mailOk.Checked;
        _c.Status = !_active.Checked ? "Pasif" : _c.Risk >= 85 ? "Riskli" : "Aktif";
        DialogResult = DialogResult.OK;
    }
}
