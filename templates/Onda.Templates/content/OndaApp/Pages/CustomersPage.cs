using Onda;
using OndaApp.Data;

namespace OndaApp.Pages;

/// <summary>
/// Kayıt listesi + düzenleme penceresi. Arama, filtre satırı, Yeni / Düzenle / Sil, silme onayı,
/// doğrulama ve kaydedilmemiş değişiklik uyarısı Onda'dan hazır gelir; burada yalnız kolonlar ve alanlar tanımlanır.
/// </summary>
sealed class CustomersPage : Page
{
    readonly OndaListView _list = new() { ExcelFileName = "Musteriler" };

    public CustomersPage() : base("Müşteriler", "Çift tık / Enter: düzenle  •  Ctrl+N: yeni  •  Delete: sil  •  Kolon başlıklarının altındaki satırdan filtreleyin (ör. >10000)")
    {
        var g = _list.Grid;
        g.Columns.Add(new OndaGridColumn("Code", "Kod", 90));
        g.Columns.Add(new OndaGridColumn("Name", "Ünvan", 200) { Fill = true });
        g.Columns.Add(new OndaGridColumn("City", "Şehir", 110));
        g.Columns.Add(new OndaGridColumn("Phone", "Telefon", 135));
        g.Columns.Add(new OndaGridColumn("Status", "Durum", 100, OndaColumnKind.Badge) { BadgeColor = StatusColor });
        g.Columns.Add(new OndaGridColumn("LastOrder", "Son sipariş", 115, OndaColumnKind.Date));
        g.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 130, OndaColumnKind.Money));
        g.RowTint = item => ((Customer)item).Status == "Riskli" ? Color.FromArgb(16, OndaTheme.Colors.Danger) : null;

        _list.DataSource = SampleData.Customers;
        _list.NewRequested += (_, _) => Create();
        _list.EditRequested += (_, e) => Edit((Customer)e.Item);
        _list.DeleteRequested += (_, e) =>
        {
            var c = (Customer)e.Item;
            SampleData.Customers.Remove(c);
            OndaToast.Warning($"{c.Name} silindi.");
        };
        Controls.Add(_list);
    }

    /// <summary>Durum rozetinin rengi.</summary>
    public static Color StatusColor(object? value) => (value as string) switch
    {
        "Aktif" => OndaTheme.Colors.Success,
        "Yeni" => OndaTheme.Accent,
        "Riskli" => OndaTheme.Colors.Danger,
        _ => OndaTheme.Colors.TextMuted,
    };

    /// <summary>Yeni kayıt penceresini açar (ana sayfadaki "Yeni müşteri" düğmesi).</summary>
    public void NewRecord() => _list.PerformNew();

    void Create()
    {
        var c = new Customer { Code = SampleData.NextCode(), City = SampleData.Cities[0], Status = "Yeni" };
        if (!EditCustomer(c, isNew: true)) return;
        SampleData.Customers.Insert(0, c);
        _list.Grid.RefreshData();
        _list.SelectedItem = c;
        OndaToast.Success($"{c.Name} eklendi.", "Yeni müşteri");
    }

    void Edit(Customer c)
    {
        if (!EditCustomer(c, isNew: false)) return;
        _list.Grid.RefreshData();
        _list.SelectedItem = c;
        OndaToast.Success($"{c.Name} güncellendi.");
    }

    bool EditCustomer(Customer c, bool isNew) =>
        OndaEditForm<Customer>.Edit(FindForm(), c, isNew ? "Yeni müşteri" : $"Müşteri kartı  •  {c.Code}", f =>
        {
            var city = new OndaComboBox { Label = "Şehir", Required = true };
            foreach (var x in SampleData.Cities) city.Items.Add(x);
            var status = new OndaComboBox { Label = "Durum", Required = true };
            foreach (var x in SampleData.Statuses) status.Items.Add(x);

            f.AddRow(f.Bind(new OndaTextBox { Label = "Ünvan", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Müşteri kodu", ReadOnly = true }, x => x.Code, (x, v) => x.Code = v ?? ""),
                f.Bind(new OndaTextBox { Label = "Vergi kimlik no", Kind = OndaInputKind.Vkn }, x => x.TaxNo, (x, v) => x.TaxNo = v ?? ""));
            f.AddRow(
                f.Bind(city, x => x.City, (x, v) => x.City = v ?? ""),
                f.Bind(status, x => x.Status, (x, v) => x.Status = v ?? "Aktif"));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Telefon", Kind = OndaInputKind.Phone }, x => x.Phone, (x, v) => x.Phone = v ?? ""),
                f.Bind(new OndaTextBox { Label = "E-posta", Kind = OndaInputKind.Email }, x => x.Email, (x, v) => x.Email = v ?? ""));
            f.AddRow(
                f.Bind(new OndaTextBox { Label = "Bakiye", Kind = OndaInputKind.Money }, x => (decimal?)x.Balance, (x, v) => x.Balance = v ?? 0),
                f.Bind(new OndaDatePicker { Label = "Son sipariş" }, x => x.LastOrder, (x, v) => x.LastOrder = v));
            f.AddRow(f.Bind(new OndaSwitch { Text = "Çalışılıyor" }, x => x.Active, (x, v) => x.Active = v));
        }, isNew);

    public override void OnShown()
    {
        base.OnShown();
        _list.SearchBox.FocusInput();
    }

    protected override void LayoutPage(Rectangle r) => _list.SetBounds(r.X, r.Y, r.Width, r.Height);
}
