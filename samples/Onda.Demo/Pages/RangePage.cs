namespace Onda.Demo.Pages;

/// <summary>Satış raporundaki bir satır (demo için uydurma).</summary>
sealed class SaleRow
{
    public DateTime Date { get; set; }
    public string No { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Rep { get; set; } = "";
    public decimal Amount { get; set; }
}

/// <summary>Tarih aralığı seçici vitrini: rapor ekranının üst çubuğu.</summary>
sealed class RangePage : PageBase
{
    static readonly List<SaleRow> Sales = MakeSales();

    readonly OndaCard _card = new() { Title = "Satış raporu", Icon = "" };
    readonly OndaDateRangePicker _range = new() { Label = "Dönem", MinDate = DateTime.Today.AddYears(-2), MaxDate = DateTime.Today.AddMonths(1) };
    readonly OndaLabel _summary = new() { Style = OndaLabelStyle.Muted };
    readonly OndaLabel _total = new() { Style = OndaLabelStyle.Title };
    readonly OndaGrid _grid = new() { ShowFilterRow = false, RowHeight = 34 };

    public RangePage() : base("Tarih aralığı", "Rapor ekranları için dönem seçici: hazır aralıklar, iki aylık takvim, yazarak giriş (1.11-30.11). Alt+↓ ile açın.")
    {
        _grid.Columns.Add(new OndaGridColumn("Date", "Tarih", 120, OndaColumnKind.Date) { Format = "dd.MM.yyyy" });
        _grid.Columns.Add(new OndaGridColumn("No", "Fatura no", 160));
        _grid.Columns.Add(new OndaGridColumn("Customer", "Müşteri", 200) { Fill = true });
        _grid.Columns.Add(new OndaGridColumn("Rep", "Temsilci", 160));
        _grid.Columns.Add(new OndaGridColumn("Amount", "Tutar", 160, OndaColumnKind.Money) { ShowTotal = true });

        _range.RangeChanged += (_, _) => Refresh_();
        _range.SetPreset(OndaDateRangePreset.ThisMonth);

        _card.Controls.AddRange(new Control[] { _range, _summary, _total, _grid });
        Controls.Add(_card);
        Refresh_();
    }

    void Refresh_()
    {
        if (_range.Start is not { } s || _range.End is not { } e)
        {
            _grid.DataSource = new List<SaleRow>();
            _summary.Text = "Bir dönem seçin.";
            _total.Text = "";
            return;
        }
        var rows = Sales.Where(x => x.Date >= s && x.Date < e.AddDays(1)).OrderByDescending(x => x.Date).ToList();
        _grid.DataSource = rows;
        var name = _range.Preset is { } p && p != OndaDateRangePreset.Custom ? OndaDateRangePicker.PresetText(p) : "Özel dönem";
        _summary.Text = $"{name}  •  {s:dd.MM.yyyy} – {e:dd.MM.yyyy}  •  {(e - s).Days + 1} gün  •  {rows.Count:N0} fatura";
        _total.Text = $"Toplam: ₺{rows.Sum(x => x.Amount):N2}";
    }

    static List<SaleRow> MakeSales()
    {
        var r = new Random(2026);
        var list = new List<SaleRow>();
        for (int i = 0; i < 1400; i++)
        {
            var d = DateTime.Today.AddDays(-r.Next(0, 420));
            list.Add(new SaleRow
            {
                Date = d,
                No = $"FTR{d:yyMMdd}{r.Next(100, 999)}",
                Customer = DemoData.Customers[r.Next(DemoData.Customers.Count)].Name,
                Rep = DemoData.Reps[r.Next(DemoData.Reps.Count)].Name,
                Amount = Math.Round(r.Next(800, 95000) + (decimal)r.NextDouble(), 2),
            });
        }
        return list;
    }

    protected override void LayoutPage(Rectangle r)
    {
        _card.SetBounds(r.X, r.Y, r.Width, Math.Max(300, r.Height));
        int x = 18, y = _card.ContentTop, inner = _card.Width - 36;
        _range.SetBounds(x, y, Math.Min(360, inner), 0);
        _summary.Location = new Point(x + _range.Width + 18, y + 8);
        _total.Location = new Point(x, y + _range.Height + 4);
        int gy = _total.Bottom + 10;
        _grid.SetBounds(x, gy, inner, Math.Max(120, _card.Height - gy - 18));
    }
}
