namespace Onda.Demo.Pages;

/// <summary>Form yerleşimi: "Müşteri kartı" — etiket hizalama, kolon/span, gruplar, zorunlu alan, doğrulama ve sağa yaslı düğmeler elle konumlandırmadan.</summary>
sealed class FormLayoutPage : PageBase
{
    readonly OndaCard _card = new() { Title = "Müşteri kartı", Icon = "" };
    readonly OndaFormLayout _form = new() { Columns = 2, ContentPadding = new Padding(0, 4, 0, 0) };
    readonly OndaSegmented _cols = new() { Items = new[] { "1 kolon", "2 kolon", "3 kolon" }, SelectedIndex = 1 };
    readonly OndaSegmented _labelPos = new() { Items = new[] { "Etiket solda", "Etiket üstte" }, SelectedIndex = 0 };
    readonly OndaSwitch _showNotes = new() { Text = "Notlar grubu", Checked = true, Width = 160 };
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Muted };
    readonly OndaFormGroup _notesGroup;
    readonly OndaFormItem _notes;

    public FormLayoutPage() : base("Form yerleşimi",
        "Etiket + alan çiftleri kolonlara kendiliğinden dizilir; etiketler hizalanır, dar pencerede kolon sayısı azalır. Pencereyi daraltıp genişletin; grup başlığına tıklayın.")
    {
        var group = new OndaLookup { DataSource = DemoData.Groups };
        var city = new OndaLookup { DataSource = DemoData.Cities };

        _form.AddGroup("Kimlik");
        _form.AddField("Ad", new OndaTextBox(), required: true);
        _form.AddField("Soyad", new OndaTextBox(), required: true);
        _form.AddField("T.C. Kimlik No", new OndaTextBox { Kind = OndaInputKind.Tckn }, required: true, hint: "11 hane, algoritma ile doğrulanır");
        _form.AddField("Doğum tarihi", new OndaDatePicker());
        _form.AddField("Müşteri grubu", group);

        var contact = _form.AddGroup("İletişim");
        contact.Collapsible = true;
        _form.AddField("Telefon", new OndaTextBox { Kind = OndaInputKind.Phone });
        _form.AddField("E-posta", new OndaTextBox { Kind = OndaInputKind.Email });
        _form.AddField("Şehir", city);
        _form.AddField("Adres", new OndaTextBox(), span: 2);

        _notesGroup = _form.AddGroup("Notlar");
        _notesGroup.Collapsible = true;
        _notes = _form.AddField("Dahili not", new OndaMentionBox { Height = 120, ShowSendButton = false, Placeholder = "Yalnız ekip içinde görünür…" }, span: 2);

        _form.EndGroup();
        _form.AddSeparator();
        var save = new OndaButton { Text = "Kaydet", Icon = "", Width = 120 };
        var cancel = new OndaButton { Text = "Vazgeç", Kind = OndaButtonKind.Secondary, Width = 110 };
        _form.AddButtons(save, cancel);

        save.Click += (_, _) =>
        {
            bool ok = _form.ValidateAll();
            _status.Text = ok ? "Kayıt geçerli: Kaydedilebilir." : "Eksik ya da hatalı alanlar var; ilk hatalı alana odaklanıldı.";
        };
        cancel.Click += (_, _) =>
        {
            foreach (var item in _form.Items) { item.Error = ""; if (item.Editor is OndaInputBase ib) ib.Clear(); }
            _status.Text = "Form temizlendi.";
        };

        _cols.SelectedIndexChanged += (_, _) => _form.Columns = _cols.SelectedIndex + 1;
        _labelPos.SelectedIndexChanged += (_, _) => _form.LabelPosition = _labelPos.SelectedIndex == 0 ? OndaLabelPosition.Left : OndaLabelPosition.Top;
        _showNotes.CheckedChanged += (_, _) => { _notesGroup.Visible = _showNotes.Checked; _notes.Visible = _showNotes.Checked; };

        _card.Controls.Add(_form);
        Controls.AddRange(new Control[] { _cols, _labelPos, _showNotes, _status, _card });
    }

    /// <summary>Site görüntüsü: formu doldurur, T.C. kimlik numarasını hatalı bırakıp doğrular.</summary>
    internal void DemoFill()
    {
        void Set(string label, object value)
        {
            var ed = _form.Items.FirstOrDefault(i => i.Label == label)?.Editor;
            switch (ed)
            {
                case OndaTextBox tb: tb.Text = (string)value; break;
                case OndaDatePicker dp: dp.Value = (DateTime)value; break;
                case OndaLookup lk: lk.SelectedItem = value; break;
            }
        }
        Set("Ad", "Elif");
        Set("Soyad", "Yılmaz");
        Set("T.C. Kimlik No", "12345678901");
        Set("Doğum tarihi", new DateTime(1991, 4, 12));
        Set("Müşteri grubu", "Kurumsal");
        Set("Telefon", "5321234567");
        Set("E-posta", "elif.yilmaz@ornek.com.tr");
        Set("Şehir", "İzmir");
        Set("Adres", "Alsancak Mah. Kıbrıs Şehitleri Cad. No: 42");
        bool ok = _form.ValidateAll();
        _status.Text = ok ? "Kayıt geçerli: Kaydedilebilir." : "Eksik ya da hatalı alanlar var; ilk hatalı alana odaklanıldı.";
    }

    protected override void LayoutPage(Rectangle r)
    {
        _cols.SetBounds(r.X, r.Y, 280, 36);
        _labelPos.SetBounds(_cols.Right + 16, r.Y, 260, 36);
        _showNotes.Location = new Point(_labelPos.Right + 20, r.Y + 5);
        _status.SetBounds(_showNotes.Right + 20, r.Y + 8, Math.Max(100, r.Right - _showNotes.Right - 20), 20);
        int y = r.Y + 36 + 16;
        _card.SetBounds(r.X, y, r.Width, Math.Max(240, r.Bottom - y));
        _form.SetBounds(18, _card.ContentTop, _card.Width - 36, _card.Height - _card.ContentTop - 14);
    }
}
