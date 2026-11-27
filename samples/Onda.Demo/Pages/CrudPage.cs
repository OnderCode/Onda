namespace Onda.Demo.Pages;

/// <summary>Hazır liste (OndaListView) ve hazır düzenleme penceresi (OndaEditForm) ile CRUD ekranı.</summary>
sealed class CrudPage : PageBase
{
    readonly OndaListView _list = new() { ExcelFileName = "Urunler" };

    public CrudPage() : base("Hazır liste ve form", "Yeni / Düzenle / Sil, arama ve Excel hazır gelir; siz yalnız sütunları ve alanları tanımlarsınız  •  Çift tık / Enter: düzenle  •  Ctrl+N: yeni  •  Delete: sil")
    {
        var g = _list.Grid;
        g.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
        g.Columns.Add(new OndaGridColumn("Name", "Ürün adı", 300));
        g.Columns.Add(new OndaGridColumn("Category", "Kategori", 130, OndaColumnKind.Badge));
        g.Columns.Add(new OndaGridColumn("Price", "Birim fiyat", 140, OndaColumnKind.Money));
        g.Columns.Add(new OndaGridColumn("Stock", "Stok", 90, OndaColumnKind.Number));
        g.Columns.Add(new OndaGridColumn("Active", "Satışta", 90, OndaColumnKind.Check));

        _list.DataSource = DemoData.Products;
        _list.NewRequested += (_, _) => Create();
        _list.EditRequested += (_, e) => Edit((Product)e.Item);
        _list.DeleteRequested += (_, e) =>
        {
            DemoData.Products.Remove((Product)e.Item);
            OndaToast.Warning($"{((Product)e.Item).Name} silindi.");
        };
        Controls.Add(_list);
    }

    void Create()
    {
        var p = new Product { Code = $"P-{DemoData.Products.Count + 1:0000}", Category = DemoData.Products[0].Category, Active = true };
        if (!EditProduct(p, isNew: true)) return;
        DemoData.Products.Insert(0, p);
        _list.Grid.RefreshData();
        _list.SelectedItem = p;
        OndaToast.Success($"{p.Name} eklendi.", "Yeni ürün");
    }

    void Edit(Product p)
    {
        if (!EditProduct(p, isNew: false)) return;
        _list.Grid.RefreshData();
        _list.SelectedItem = p;
        OndaToast.Success($"{p.Name} güncellendi.");
    }

    bool EditProduct(Product p, bool isNew) =>
        OndaEditForm<Product>.Edit(FindForm(), p, isNew ? "Yeni ürün" : $"Ürün kartı  •  {p.Code}", f =>
        {
            var category = new OndaComboBox { Label = "Kategori", Required = true };
            foreach (var c in DemoData.Products.Select(x => x.Category).Distinct()) category.Items.Add(c);

            f.AddRow(f.Bind(new OndaTextBox { Label = "Ürün adı", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Ürün kodu", ReadOnly = true }, x => x.Code, (x, v) => x.Code = v ?? ""),
                f.Bind(category, x => x.Category, (x, v) => x.Category = v ?? ""));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Birim fiyat", Kind = OndaInputKind.Money, Required = true }, x => (decimal?)x.Price, (x, v) => x.Price = v ?? 0),
                f.Bind(new OndaTextBox { Label = "Stok", Kind = OndaInputKind.Integer, Suffix = "adet" }, x => (decimal?)x.Stock, (x, v) => x.Stock = (int)(v ?? 0)));
            f.AddRow(f.Bind(new OndaSwitch { Text = "Satışta" }, x => x.Active, (x, v) => x.Active = v));
        }, isNew);

    public override void OnShown()
    {
        base.OnShown();
        _list.SearchBox.FocusInput();
    }

    protected override void LayoutPage(Rectangle r) => _list.SetBounds(r.X, r.Y, r.Width, r.Height);
}
