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
        Text = "Çift tık ya da yazmaya başla: düzenle  •  Ctrl/Shift+tık: çoklu seçim  •  Başlığa sağ tık: sırala, gizle, sabitle  •  Kolon düzeni kendiliğinden saklanır",
    };
    readonly OndaButton _columns = new() { Icon = "", Text = "Kolonlar", Kind = OndaButtonKind.Secondary, Width = 124 };
    readonly OndaGrid _grid = new() { AllowEdit = true, FrozenColumnCount = 1, MultiSelect = true };
    static readonly string LayoutFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onda", "grid-urunler.txt");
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
        OndaGridColumn stock = _grid.Columns.First(c => c.Field == "Stock");
        // Koşullu biçim: tükenen ürünün satırı kırmızı, kritik stok hücresi sarı ve kalın, satışta olmayan soluk
        _grid.FormatRules.Add(OndaFormatRule.Row(it => !((Product)it).Active, OndaFormatTone.Muted));
        _grid.FormatRules.Add(OndaFormatRule.Row(it => ((Product)it).Stock == 0, OndaFormatTone.Danger));
        _grid.FormatRules.Add(new OndaFormatRule { Column = stock, WhenRow = it => it is Product { Stock: > 0 } p && p.Stock <= p.Critical, Tone = OndaFormatTone.Warning, Bold = true });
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
        // Kolon düzeni (sıra, genişlik, gizli kolonlar, sıralama) uygulama kapanıp açılınca geri gelir
        try { if (File.Exists(LayoutFile)) _grid.LoadLayout(File.ReadAllText(LayoutFile)); } catch (IOException) { }
        _grid.LayoutChanged += (_, _) =>
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(LayoutFile)!); File.WriteAllText(LayoutFile, _grid.SaveLayout()); } catch (IOException) { }
        };
        _grid.SelectionChanged += (_, _) => UpdateState();
        _columns.Click += (_, _) => _grid.ShowColumnChooser();
        OndaTooltip.Set(_columns, "Kolonları göster ya da gizle. Başlığa sağ tıklayarak da açılır.", "Kolonlar");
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

        Controls.AddRange(new Control[] { _search, _group, _columns, _expand, _collapse, _save, _hint, _grid });
        UpdateState();
    }

    void UpdateState()
    {
        _save.Enabled = _grid.HasChanges;
        _save.Badge = _grid.HasChanges ? _grid.ChangeCount.ToString() : "";
        int critical = DemoData.Products.Count(p => p.Stock <= p.Critical);
        Subtitle = $"{_grid.RowCount:N0} ürün  •  {critical} üründe stok kritik seviyede  •  Kaydedilmemiş değişiklik: {_grid.ChangeCount}"
            + (_grid.SelectedCount > 1 ? $"  •  {_grid.SelectedCount} satır seçili" : "");
    }

    public override void OnShown()
    {
        base.OnShown();
        _grid.Focus();
        if (_grid.SelectedIndex < 0) _grid.SelectedIndex = 1;
    }

    /// <summary>Ekran turu: birkaç satırı çoklu seçer ve kolon seçiciyi açar.</summary>
    internal void DemoSelectAndChoose()
    {
        // ekranda görünen ilk grubun satırlarından birer atlayarak seç (gruplu görünümde sıra kategoriye göre)
        _grid.SelectedIndex = 1;
        if (_grid.SelectedItem is not Product first) return;
        var same = _grid.VisibleRows.Cast<Product>().Where(p => p.Category == first.Category).ToList();
        for (int i = 2; i < Math.Min(same.Count, 8); i += 2) _grid.SetSelected(same[i], true);
        _grid.ShowColumnChooser();
    }

    internal void DemoCloseChooser() => _grid.CloseColumnChooser();

    /// <summary>Site görüntüsü: stok durumuna göre grupla (kritik ve tükenen satırlar renkli görünsün), üç satır seç, kolon seçiciyi aç.</summary>
    internal void DemoSiteShot()
    {
#if ONDA_PRO
        _group.SelectedIndex = 3;
        _grid.ExpandAll();
#endif
        _grid.Focus();
        // seçimi "Yeterli" grubundan yap: kritik satırların renkli stok hücresi seçim rengine karışmasın
        var ok = _grid.VisibleRows.Cast<Product>().Where(p => p.Stock > p.Critical && p.Active).ToList();
        if (ok.Count > 4)
        {
            _grid.SelectedItem = ok[0];
            _grid.SetSelected(ok[2], true);
            _grid.SetSelected(ok[3], true);
        }
        _grid.ShowColumnChooser();
    }

    protected override void LayoutPage(Rectangle r)
    {
        // dar pencerede "Kolonlar" yalnız simge olur, segmentler biraz daralır; arama kutusu en az 180
        bool narrow = r.Width < 1100;
        _columns.Text = narrow ? "" : "Kolonlar";
        _columns.Width = narrow ? 40 : 124;
        RightAlign(r.Right, r.Y - 1, _columns, _expand, _collapse, _save);
        int avail = _columns.Left - r.X - 28;
        int segW = Math.Clamp(avail - 200, 300, 380);
        int searchW = Math.Clamp(avail - segW, 180, 360);
        _search.SetBounds(r.X, r.Y, searchW, 0);
        _group.SetBounds(_search.Right + 14, r.Y, segW, 34);
        _hint.Location = new Point(r.X, r.Y + 44);
        int y = r.Y + 70;
        _grid.SetBounds(r.X, y, r.Width, r.Bottom - y);
    }
}
