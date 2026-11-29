namespace Onda.Demo.Pages;

sealed class CustomersPage : PageBase
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ara: ünvan, şehir, temsilci… (birden çok kelime yazabilirsiniz)" };
    readonly OndaSegmented _status = new() { Items = new[] { "Tümü", "Aktif", "Riskli", "Pasif" } };
    readonly OndaButton _new = new() { Action = OndaAction.New, Shortcut = Keys.Control | Keys.N, Width = 130 };
    readonly OndaButton _edit = new() { Action = OndaAction.Edit, Width = 120 };
    readonly OndaButton _delete = new() { Action = OndaAction.Delete, Kind = OndaButtonKind.Ghost, CustomColor = Color.FromArgb(220, 38, 38), Width = 90 };
    readonly OndaButton _excel = new() { Action = OndaAction.Excel, Kind = OndaButtonKind.Soft, Shortcut = Keys.Control | Keys.E, Width = 140 };
    readonly OndaGrid _grid = new();

    public CustomersPage() : base("Müşteriler", "")
    {
        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 100));
        _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 300));
        _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 120));
        _grid.Columns.Add(new OndaGridColumn("Group", "Grup", 110, OndaColumnKind.Badge));
        _grid.Columns.Add(new OndaGridColumn("RepName", "Temsilci", 150));
        _grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Limit", "Kredi limiti", 150, OndaColumnKind.Money) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Risk", "Risk", 150, OndaColumnKind.Progress)
        {
            ProgressColor = r => r >= 0.85 ? OndaTheme.Colors.Danger : r >= 0.6 ? OndaTheme.Colors.Warning : OndaTheme.Colors.Success,
        });
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
        _grid.Columns.Add(new OndaGridColumn("EInvoice", "E-fatura", 90, OndaColumnKind.Check));
        _grid.Columns.Add(new OndaGridColumn("Created", "Kayıt tarihi", 120, OndaColumnKind.Date));
        _grid.RowTint = it => ((Customer)it).Status == "Riskli" ? ColorX.Alpha(OndaTheme.Colors.Danger, 14) : null;

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _status.SelectedIndexChanged += (_, _) => Reload();
        _grid.ViewChanged += (_, _) => UpdateSubtitle();
        _grid.RowActivated += (_, e) => Edit((Customer)e.Item);
        _new.Click += (_, _) => Create();
        _edit.Click += (_, _) => { if (_grid.SelectedItem is Customer c) Edit(c); else OndaToast.Warning("Önce bir müşteri seçin."); };
        _delete.Click += (_, _) => Delete();
#if ONDA_PRO
        _excel.Click += (_, _) =>
        {
            var path = _grid.ExportExcelWithDialog("Musteriler");
            if (path != null) OndaToast.Success($"{_grid.RowCount:N0} kayıt Excel'e aktarıldı.", "Excel hazır");
        };
#else
        _excel.Visible = false; // Excel'e aktarma Onda Pro'da
#endif

        Controls.AddRange(new Control[] { _search, _status, _new, _edit, _delete, _excel, _grid });
        Reload();
    }

    void Reload()
    {
        string? s = _status.SelectedIndex == 0 ? null : _status.SelectedText;
        _grid.DataSource = s == null ? DemoData.Customers : DemoData.Customers.Where(c => c.Status == s).ToList();
    }

    void UpdateSubtitle()
    {
        int risky = DemoData.Customers.Count(c => c.Status == "Riskli");
        Subtitle = $"{_grid.RowCount:N0} kayıt gösteriliyor  •  {risky} riskli müşteri  •  Çift tık / Enter: düzenle  •  Ctrl+N: yeni  •  Ctrl+E: Excel  •  Ctrl+F: filtre";
    }

    void Create()
    {
        var c = new Customer
        {
            Code = $"C-{DemoData.Customers.Count + 1:00000}",
            Created = DateTime.Today,
            Rep = DemoData.Reps[0],
            City = "İstanbul",
            Group = "Perakende",
        };
        using var f = new CustomerEditForm(c, isNew: true);
        if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
        DemoData.Customers.Insert(0, c);
        Reload();
        _grid.SelectedItem = c;
        OndaToast.Success($"{c.Name} eklendi.", "Yeni müşteri");
    }

    void Edit(Customer c)
    {
        using var f = new CustomerEditForm(c, isNew: false);
        if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
        Reload();
        _grid.SelectedItem = c;
        OndaToast.Success($"{c.Name} güncellendi.");
    }

    void Delete()
    {
        if (_grid.SelectedItem is not Customer c) { OndaToast.Warning("Önce bir müşteri seçin."); return; }
        if (!OndaMessageBox.Ask(FindForm(), $"\"{c.Name}\" kaydı silinsin mi?\nBu işlem geri alınamaz.", "Silme onayı")) return;
        int i = _grid.SelectedIndex;
        DemoData.Customers.Remove(c);
        Reload();
        _grid.SelectedIndex = Math.Min(i, _grid.RowCount - 1);
        OndaToast.Warning($"{c.Name} silindi.");
    }

    /// <summary>Ekran görüntüsü modu için arama kutusunu doldurur.</summary>
    public void DemoSearch(string text) => _search.Text = text;

    public override void OnShown()
    {
        base.OnShown();
        _search.FocusInput();
    }

    protected override void LayoutPage(Rectangle r)
    {
        RightAlign(r.Right, r.Y - 1, _excel, _delete, _edit, _new);
        // Arama + durum seçici, düğmelere çarpmadan kalan alanı paylaşır (dar pencerede önce arama kısalır)
        int avail = _excel.Left - 24 - r.X;
        int segW = Math.Clamp(avail - 200, 220, 300);
        int searchW = Math.Clamp(avail - segW - 14, 160, 440);
        _search.SetBounds(r.X, r.Y, searchW, 0);
        _status.SetBounds(_search.Right + 14, r.Y, segW, 34);
        int y = r.Y + 34 + 16;
        _grid.SetBounds(r.X, y, r.Width, r.Bottom - y);
    }
}
