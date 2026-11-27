namespace Onda.Demo.Pages;

/// <summary>Satır içi düzenleme, gruplama ve değişiklik takibi vitrini.</summary>
sealed class ProductsPage : PageBase
{
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ürün, kategori, depo ara…" };
    readonly OndaSegmented _group = new() { Items = new[] { "Grupsuz", "Kategori", "Depo", "Stok durumu" }, SelectedIndex = 1 };
    readonly OndaButton _expand = new() { Icon = "", Text = "", Kind = OndaButtonKind.Secondary, Width = 40 };
    readonly OndaButton _collapse = new() { Icon = "", Text = "", Kind = OndaButtonKind.Secondary, Width = 40 };
    readonly OndaButton _save = new() { Action = OndaAction.Save, Text = "Değişiklikleri kaydet", Shortcut = Keys.Control | Keys.S, Width = 250, Enabled = false };
    readonly OndaLabel _hint = new()
    {
        Style = OndaLabelStyle.Caption,
        Text = "Düzenlemek için hücreye çift tıklayın ya da yazmaya başlayın  •  Enter: kaydet  •  Tab: sonraki hücre  •  Esc: vazgeç  •  Değişen hücreler köşesinden işaretlenir",
    };
    readonly OndaGrid _grid = new() { AllowEdit = true, FrozenColumnCount = 1 };
    readonly OndaGridColumn _cat, _depot, _state;

    public ProductsPage() : base("Ürünler", "")
    {
        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 90) { ReadOnly = true });
        _grid.Columns.Add(new OndaGridColumn("Name", "Ürün adı", 290));
        _grid.Columns.Add(_cat = new OndaGridColumn("Category", "Kategori", 120, OndaColumnKind.Badge) { ReadOnly = true });
        _grid.Columns.Add(_depot = new OndaGridColumn("Depot", "Depo", 100) { ReadOnly = true });
        _grid.Columns.Add(new OndaGridColumn("Price", "Birim fiyat", 140, OndaColumnKind.Money));
        _grid.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number) { ShowTotal = true });
        _grid.Columns.Add(new OndaGridColumn("Critical", "Kritik", 80, OndaColumnKind.Number));
        _grid.Columns.Add(_state = new OndaGridColumn("StockState", "Durum", 110, OndaColumnKind.Badge)
        {
            BadgeColor = v => (v as string) switch { "Tükendi" => OndaTheme.Colors.Danger, "Kritik" => OndaTheme.Colors.Warning, _ => OndaTheme.Colors.Success },
        });
        _grid.Columns.Add(new OndaGridColumn("Active", "Satışta", 80, OndaColumnKind.Check));
        _grid.Columns.Add(new OndaGridColumn("StockValue", "Stok değeri", 160, OndaColumnKind.Money) { ShowTotal = true });
        _grid.RowTint = it => ((Product)it) switch
        {
            { Stock: 0 } => ColorX.Alpha(OndaTheme.Colors.Danger, 16),
            var p when p.Stock <= p.Critical => ColorX.Alpha(OndaTheme.Colors.Warning, 20),
            _ => null,
        };
        _grid.CellValidating += (_, e) =>
        {
            switch (e.Column.Field)
            {
                case "Price" when e.NewValue is decimal d && d <= 0: e.Cancel = true; e.Error = "Fiyat sıfırdan büyük olmalı."; break;
                case "Stock" or "Critical" when e.NewValue is int n && n < 0: e.Cancel = true; e.Error = "Stok eksi olamaz."; break;
                case "Name" when string.IsNullOrWhiteSpace(e.NewValue as string): e.Cancel = true; e.Error = "Ürün adı boş olamaz."; break;
            }
        };
        _grid.CellValueChanged += (_, _) => UpdateState();
        _grid.ViewChanged += (_, _) => UpdateState();
        _grid.DataSource = DemoData.Products;
#if ONDA_PRO
        _grid.GroupBy(_cat);
        _group.SelectedIndexChanged += (_, _) => _grid.GroupBy(_group.SelectedIndex switch { 1 => _cat, 2 => _depot, 3 => _state, _ => null });
        _expand.Click += (_, _) => _grid.ExpandAll();
        _collapse.Click += (_, _) => _grid.CollapseAll();
#else
        _group.Visible = _expand.Visible = _collapse.Visible = false; // gruplama Onda Pro'da
#endif

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _save.Click += async (_, _) =>
        {
            int n = _grid.ChangeCount;
            _save.Busy = true;
            await Task.Delay(700); // veritabanına yazıyormuş gibi
            _save.Busy = false;
            _grid.AcceptChanges();
            UpdateState();
            OndaToast.Success($"{n} hücre değişikliği kaydedildi.", "Kaydedildi");
        };

        Controls.AddRange(new Control[] { _search, _group, _expand, _collapse, _save, _hint, _grid });
        UpdateState();
    }

    void UpdateState()
    {
        _save.Enabled = _grid.HasChanges;
        _save.Badge = _grid.HasChanges ? _grid.ChangeCount.ToString() : "";
        int critical = DemoData.Products.Count(p => p.Stock <= p.Critical);
        Subtitle = $"{_grid.RowCount:N0} ürün  •  {critical} üründe stok kritik seviyede  •  Kaydedilmemiş değişiklik: {_grid.ChangeCount}";
    }

    public override void OnShown()
    {
        base.OnShown();
        _grid.Focus();
        if (_grid.SelectedIndex < 0) _grid.SelectedIndex = 1;
    }

    protected override void LayoutPage(Rectangle r)
    {
        RightAlign(r.Right, r.Y - 1, _expand, _collapse, _save);
        int segW = 380;
        int searchW = Math.Clamp(_expand.Left - r.X - segW - 28, 180, 360);
        _search.SetBounds(r.X, r.Y, searchW, 0);
        _group.SetBounds(_search.Right + 14, r.Y, segW, 34);
        _hint.Location = new Point(r.X, r.Y + 44);
        int y = r.Y + 70;
        _grid.SetBounds(r.X, y, r.Width, r.Bottom - y);
    }
}
