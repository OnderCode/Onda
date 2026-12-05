#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaPivotGridSample : Sample<OndaPivotGrid>
{
    sealed class Sale
    {
        public DateTime Date { get; set; }
        public string Region { get; set; } = "";
        public string Category { get; set; } = "";
        public int Qty { get; set; }
        public decimal Amount { get; set; }
    }

    OndaPivotField _region = null!, _category = null!, _quarter = null!, _qty = null!, _amount = null!;

    public override string Title => "Çapraz tablo (Pivot)";
    public override string Group => "Onda Pro";
    public override string Summary => "Excel PivotTable gibi çapraz tablo: alanları satır, sütun ve değer olarak yerleştirir; toplam, ortalama, yüzde ve ısı haritası verir. Satış ve maliyet analizi için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "HeatMap", "ShowFieldPanel", "Definition", "Result" };

    protected override OndaPivotGrid Create(OndaPanel stage)
    {
        var regions = new[] { "Marmara", "Ege", "İç Anadolu", "Akdeniz" };
        var categories = new[] { "Yapı malzemesi", "Elektrik", "Boya" };
        var rnd = new Random(7);
        var sales = new List<Sale>();
        for (int i = 0; i < 400; i++)
        {
            int qty = rnd.Next(1, 20);
            sales.Add(new Sale
            {
                Date = new DateTime(2026, 1, 1).AddDays(rnd.Next(0, 330)),
                Region = regions[rnd.Next(regions.Length)],
                Category = categories[rnd.Next(categories.Length)],
                Qty = qty,
                Amount = qty * rnd.Next(80, 900),
            });
        }

        _region = new OndaPivotField<Sale>("Region", "Bölge", s => s.Region);
        _category = new OndaPivotField<Sale>("Category", "Kategori", s => s.Category);
        _quarter = new OndaPivotField<Sale>("Quarter", "Tarih (Çeyrek)", s => s.Date) { Group = OndaPivotGroup.Quarter };
        _qty = new OndaPivotField<Sale>("Qty", "Adet", s => s.Qty);
        _amount = new OndaPivotField<Sale>("Amount", "Tutar", s => s.Amount) { Unit = OndaPivotUnit.Money };

        var pivot = new OndaPivotGrid { Dock = DockStyle.Fill, HeatMap = true };
        pivot.SetSource(sales, new[] { _region, _category, _quarter, _qty, _amount });
        pivot.Definition.Rows.Add(_region);
        pivot.Definition.Columns.Add(_quarter);
        pivot.Definition.Values.Add(new OndaPivotValue(_amount));
        pivot.Recompute();
        stage.Controls.Add(pivot);
        return pivot;
    }

    [Senaryo("Satır ve sütunları değiştir", "Definition.Rows ve Columns'a alan eklenip Recompute çağrılır; tablo yeniden hesaplanır.")]
    void ChangeLayout()
    {
        C.Definition.Rows.Clear();
        C.Definition.Columns.Clear();
        C.Definition.Rows.Add(_category);
        C.Definition.Columns.Add(_region);
        C.Recompute();
    }

    [Senaryo("Birden çok değer", "Values'a ikinci bir OndaPivotValue eklenince her sütun altında iki ölçü yan yana gösterilir.")]
    void AddMeasure()
    {
        C.Definition.Values.Add(new OndaPivotValue(_qty));
        C.Recompute();
    }

    [Senaryo("Ortalama ve yüzde", "Aggregate toplama yerine ortalama alır; ShowAs değeri satır ya da genel toplam yüzdesi yapar.")]
    void AverageAndPercent()
    {
        C.Definition.Values.Clear();
        C.Definition.Values.Add(new OndaPivotValue(_amount, OndaPivotAggregate.Average) { Caption = "Ortalama satış" });
        C.Definition.Values.Add(new OndaPivotValue(_amount) { ShowAs = OndaPivotShowAs.PercentOfGrand, Caption = "Pay" });
        C.Recompute();
    }

    [Senaryo("İç içe satırlar", "İki alan satıra eklenince ilki üst grup olur; ExpandAll ve CollapseAll düğümleri açıp kapatır.")]
    void NestedRows()
    {
        C.Definition.Rows.Clear();
        C.Definition.Rows.Add(_region);
        C.Definition.Rows.Add(_category);
        C.Recompute();
        C.ExpandAll();
    }

    [Senaryo("Isı haritası ve alan paneli", "HeatMap hücreleri değere göre boyar; ShowFieldPanel kullanıcıya alanları sürükleme paneli açar.")]
    void HeatAndPanel()
    {
        C.HeatMap = !C.HeatMap;
        C.ShowFieldPanel = true;
    }

    [Senaryo("Hücreye çift tıklayınca", "CellActivated hücrenin kaynak satırlarını verir; burada kaç satırdan oluştuğu gösterilir.")]
    void HandleCell()
    {
        C.CellActivated += (s, e) => OndaToast.Info($"{e.Text} = {e.SourceRows.Count} satış satırı", $"{e.Row.Text} / {e.Column.Text}");
        OndaToast.Success("Şimdi bir hücreye çift tıklayın.");
    }
}
#endif
