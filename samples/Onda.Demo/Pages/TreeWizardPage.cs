namespace Onda.Demo.Pages;

/// <summary>Ağaç (hesap planı + arama) ve 3 adımlı "Yeni cari kaydı" sihirbazı.</summary>
sealed class TreeWizardPage : PageBase
{
    readonly OndaCard _treeCard = new() { Title = "Hesap planı", Icon = "" };
    readonly OndaCard _wizCard = new() { Title = "Yeni cari kaydı", Icon = "" };
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", Placeholder = "Hesap ara: kod ya da ad…", ShowClearButton = true };
    readonly OndaTreeView _tree = new();
    readonly OndaButton _expand = new() { Text = "Tümünü aç", Kind = OndaButtonKind.Soft, ButtonSize = OndaButtonSize.Small, Width = 112 };
    readonly OndaButton _collapse = new() { Text = "Tümünü kapat", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small, Width = 124 };
    readonly OndaSwitch _checks = new() { Text = "Onay kutuları", Width = 150 };
    readonly OndaLabel _selected = new() { Style = OndaLabelStyle.Muted, Text = "Bir hesap seçin." };

    readonly OndaWizard _wizard = new() { ShowCancel = true, FinishText = "Kaydı oluştur" };
    readonly OndaTextBox _title = new() { Label = "Ünvan", Required = true, Placeholder = "Örn. Yıldız Gıda San. ve Tic. A.Ş." };
    readonly OndaTextBox _vkn = new() { Label = "Vergi kimlik no (VKN)", Kind = OndaInputKind.Vkn, Required = true, HelperText = "10 hane; sağlama basamağı denetlenir" };
    readonly OndaComboBox _type = new() { Label = "Cari türü" };
    readonly OndaTextBox _taxOffice = new() { Label = "Vergi dairesi", Placeholder = "Örn. Kadıköy" };
    readonly OndaTextBox _phone = new() { Label = "Telefon", Kind = OndaInputKind.Phone, Icon = "" };
    readonly OndaTextBox _email = new() { Label = "E-posta", Kind = OndaInputKind.Email, Icon = "" };
    readonly OndaTextBox _city = new() { Label = "Şehir", Placeholder = "Örn. İzmir" };
    readonly OndaTextBox _address = new() { Label = "Adres" };
    readonly (OndaLabel Key, OndaLabel Value)[] _summary;

    readonly OndaWizardStep _s1 = new("Kimlik", "Carinin resmî bilgileri");
    readonly OndaWizardStep _s2 = new("İletişim", "Ulaşılabilecek telefon, e-posta ve adres");
    readonly OndaWizardStep _s3 = new("Özet", "Bilgileri gözden geçirip kaydı oluşturun");

    public TreeWizardPage() : base("Ağaç ve sihirbaz", "Hesap planında arayın, açıp kapatın, işaretleyin; hesapları sürükleyerek yeniden düzenleyin; sağdaki sihirbazla adım adım cari kaydı açın.")
    {
        BuildTree();
        _tree.AllowNodeDrag = true;
        _tree.NodeDropped += (_, e) => OndaToast.Success($"{e.Node.Text} taşındı.", "Hesap planı");
        _search.TextChanged += (_, _) => _tree.FilterText = _search.Text.Trim();
        _expand.Click += (_, _) => _tree.ExpandAll();
        _collapse.Click += (_, _) => _tree.CollapseAll();
        _checks.CheckedChanged += (_, _) => _tree.CheckBoxes = _checks.Checked;
        _tree.SelectedNodeChanged += (_, _) =>
            _selected.Text = _tree.SelectedNode is { } n ? $"Seçili: {n.Text}" + (n.Badge.Length > 0 ? $"  ·  {n.Badge}" : "") : "Bir hesap seçin.";
        _tree.NodeActivated += (_, e) => OndaToast.Info($"“{e.Node.Text}” hesabı açıldı.", "Hesap");
        _tree.NodeChecked += (_, e) => _selected.Text = $"{_tree.CheckedNodes().Count(n => n.Children.Count == 0)} hesap işaretli";

        foreach (var t in new[] { "Alıcı", "Satıcı", "Alıcı ve satıcı" }) _type.Items.Add(t);
        _type.SelectedItem = "Alıcı";
        BuildWizard();

        _treeCard.Controls.AddRange(new Control[] { _search, _expand, _collapse, _checks, _tree, _selected });
        _wizCard.Controls.Add(_wizard);
        Controls.AddRange(new Control[] { _treeCard, _wizCard });
        _summary = BuildSummary();
    }

    void BuildTree()
    {
        _tree.BeginUpdate();
        const string folder = "", doc = "", coin = "", bank = "", cart = "", people = "";

        var cash = _tree.Nodes.Add("100 Kasa", coin, badge: "₺ 84.250");
        cash.Children.Add("100.01 TL Kasası", doc, badge: "₺ 61.400");
        cash.Children.Add("100.02 Döviz Kasası (USD)", doc, badge: "₺ 22.850");
        var banks = _tree.Nodes.Add("102 Bankalar", bank, badge: "₺ 1.920.600");
        banks.Children.Add("102.01 Ziraat Bankası Vadesiz", doc, badge: "₺ 1.240.000");
        banks.Children.Add("102.02 İş Bankası Vadesiz", doc, badge: "₺ 512.300");
        banks.Children.Add("102.03 Garanti BBVA Vadesiz", doc, badge: "₺ 168.300");
        var recv = _tree.Nodes.Add("120 Alıcılar", people, badge: "₺ 3.405.000");
        recv.Children.Add("120.01 Yurt içi alıcılar", folder).Children.AddRange(new[]
        {
            new OndaTreeNode("120.01.001 Anadolu Yapı Market", doc) { Badge = "₺ 1.180.000" },
            new OndaTreeNode("120.01.002 Işık Elektrik Ltd.", doc) { Badge = "₺ 745.500" },
            new OndaTreeNode("120.01.003 Çınar Toptan Gıda", doc) { Badge = "₺ 612.300" },
        });
        recv.Children.Add("120.02 Yurt dışı alıcılar", folder).Children.Add("120.02.001 Berlin Handel GmbH", doc, badge: "₺ 867.200");
        var stock = _tree.Nodes.Add("153 Ticari mallar", cart, badge: "₺ 2.760.400");
        stock.Children.Add("153.01 Hırdavat", doc, badge: "₺ 1.104.000");
        stock.Children.Add("153.02 Elektrik malzemeleri", doc, badge: "₺ 1.388.400");
        stock.Children.Add("153.03 Ambalaj", doc, badge: "₺ 268.000");
        var pay = _tree.Nodes.Add("320 Satıcılar", people, badge: "₺ 2.118.900");
        pay.Children.Add("320.01 Yurt içi satıcılar", folder).Children.AddRange(new[]
        {
            new OndaTreeNode("320.01.001 Özdemir Metal Sanayi", doc) { Badge = "₺ 934.000" },
            new OndaTreeNode("320.01.002 Şahin Plastik A.Ş.", doc) { Badge = "₺ 488.900" },
        });
        pay.Children.Add("320.02 Yurt dışı satıcılar", folder).Children.Add("320.02.001 Shenzhen Parts Co.", doc, badge: "₺ 696.000");
        var vat = _tree.Nodes.Add("360 Ödenecek vergi ve fonlar", folder);
        vat.Children.Add("360.01 Hesaplanan KDV", doc, badge: "₺ 412.600");
        vat.Children.Add("360.02 Muhtasar ve prim hizmet", doc, badge: "₺ 96.300");
        var sales = _tree.Nodes.Add("600 Yurt içi satışlar", folder);
        sales.Children.Add("600.01 Hırdavat satışları", doc);
        sales.Children.Add("600.02 Elektrik satışları", doc);
        var exp = _tree.Nodes.Add("621 Satılan ticari mallar maliyeti", folder);
        exp.Children.Add("621.01 Mal maliyeti", doc);
        _tree.Nodes.Add("770 Genel yönetim giderleri", folder).Children.Add("770.01 Kira giderleri", doc);

        cash.Expanded = true;
        _tree.EndUpdate();
        _tree.SelectedNode = cash.Children[0];
    }

    void BuildWizard()
    {
        _s1.Controls.AddRange(new Control[] { _title, _vkn, _type, _taxOffice });
        _s2.Controls.AddRange(new Control[] { _phone, _email, _city, _address });
        _wizard.Steps.Add(_s1);
        _wizard.Steps.Add(_s2);
        _wizard.Steps.Add(_s3);

        _s1.Validate = () => { bool a = _title.ValidateInput(), b = _vkn.ValidateInput(); return a && b; };
        _s2.Validate = () => { bool a = _phone.ValidateInput(), b = _email.ValidateInput(); return a && b; };
        _s1.Resize += (_, _) => LayoutStep(_s1, new[] { Row(_title), Row(_vkn, _type), Row(_taxOffice) });
        _s2.Resize += (_, _) => LayoutStep(_s2, new[] { Row(_phone, _email), Row(_city), Row(_address) });
        _s3.Resize += (_, _) => LayoutSummary();

        _wizard.StepChanged += (_, e) => { if (e.NewIndex == 2) FillSummary(); };
        _wizard.Finished += (_, _) =>
        {
            OndaToast.Success($"{_title.Text.Trim()} cari kaydı oluşturuldu.", "Yeni cari");
            foreach (var t in new[] { _title, _vkn, _taxOffice, _phone, _email, _city, _address }) t.Clear();
            _wizard.CurrentIndex = 0;
        };
        _wizard.Cancelled += (_, _) =>
        {
            foreach (var t in new[] { _title, _vkn, _taxOffice, _phone, _email, _city, _address }) t.Clear();
            _wizard.CurrentIndex = 0;
            OndaToast.Warning("Kayıt iptal edildi.");
        };
    }

    (OndaLabel, OndaLabel)[] BuildSummary()
    {
        var keys = new[] { "Ünvan", "VKN", "Cari türü", "Vergi dairesi", "Telefon", "E-posta", "Şehir", "Adres" };
        var list = new List<(OndaLabel, OndaLabel)>();
        foreach (var k in keys)
        {
            var key = new OndaLabel { Text = k, Style = OndaLabelStyle.Muted, AutoSize = false, Height = 24 };
            var val = new OndaLabel { Style = OndaLabelStyle.Strong, AutoSize = false, Height = 24 };
            _s3.Controls.Add(key);
            _s3.Controls.Add(val);
            list.Add((key, val));
        }
        return list.ToArray();
    }

    void FillSummary()
    {
        string Or(string s) => string.IsNullOrWhiteSpace(s) ? "—" : s.Trim();
        var vals = new[] { _title.Text, _vkn.Text, _type.SelectedItem?.ToString() ?? "", _taxOffice.Text, _phone.Text, _email.Text, _city.Text, _address.Text };
        for (int i = 0; i < vals.Length; i++) _summary[i].Value.Text = Or(vals[i]);
        LayoutSummary();
    }

    void LayoutSummary()
    {
        int y = 8;
        foreach (var (k, v) in _summary)
        {
            k.SetBounds(0, y, 130, 24);
            v.SetBounds(140, y, Math.Max(0, _s3.Width - 140), 24);
            y += 30;
        }
    }

    static void LayoutStep(Control host, Control[][] rows)
    {
        int y = 4;
        foreach (var row in rows)
        {
            int cw = (host.Width - 14 * (row.Length - 1)) / row.Length, x = 0, h = 0;
            foreach (var c in row) { c.SetBounds(x, y, cw, c.Height); x += cw + 14; h = Math.Max(h, c.Height); }
            y += h + 10;
        }
    }

    protected override void LayoutPage(Rectangle r)
    {
        int lw = Math.Clamp(r.Width * 2 / 5, 320, 460);
        _treeCard.SetBounds(r.X, r.Y, lw, r.Height);
        _wizCard.SetBounds(r.X + lw + Gap, r.Y, r.Width - lw - Gap, r.Height);

        int top = _treeCard.ContentTop - 4, w = _treeCard.Width - 32;
        _search.SetBounds(16, top, w, _search.Height);
        int by = top + _search.Height + 10;
        _expand.Location = new Point(16, by);
        _collapse.Location = new Point(16 + _expand.Width + 8, by);
        _checks.Location = new Point(_treeCard.Width - 16 - _checks.Width, by + 1);
        int ty = by + _expand.Height + 10;
        int sh = 26;
        _tree.SetBounds(12, ty, _treeCard.Width - 24, Math.Max(60, _treeCard.Height - ty - sh - 16));
        _selected.AutoSize = false;
        _selected.SetBounds(16, _tree.Bottom + 6, w, sh);

        _wizard.SetBounds(8, _wizCard.ContentTop - 8, _wizCard.Width - 16, Math.Max(200, _wizCard.Height - _wizCard.ContentTop - 6));
    }
}
