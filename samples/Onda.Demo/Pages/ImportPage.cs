using System.ComponentModel.DataAnnotations;

namespace Onda.Demo.Pages;

/// <summary>İçe aktarılan satırın hedef türü: başlıklar ad ve [Display] ile eşleşir.</summary>
sealed class ImportProduct
{
    [Required] public string Kod { get; set; } = "";
    [Display(Name = "Ürün Adı"), Required] public string UrunAdi { get; set; } = "";
    public string Kategori { get; set; } = "";
    [Display(Name = "Birim Fiyat")] public decimal BirimFiyat { get; set; }
    public int Stok { get; set; }
    [Display(Name = "Son Satın Alma")] public DateTime? SonSatinAlma { get; set; }
    public bool Aktif { get; set; } = true;
}

/// <summary>CSV / Excel içe aktarma: dosya seç, sütunları eşleştir, hatalı satırları gör, aktarılanları tabloda göster.</summary>
sealed class ImportPage : PageBase
{
    readonly OndaCard _card = new() { Title = "İçe aktarma penceresi", Icon = "" };
    readonly OndaLabel _text = new() { Style = OndaLabelStyle.Muted, AutoSize = false };
    readonly OndaButton _sample = new() { Text = "Örnek CSV ile aç", Icon = "", Width = 190 };
    readonly OndaButton _pick = new() { Text = "Dosya seç…", Icon = "", Kind = OndaButtonKind.Secondary, Width = 150 };
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Caption, AutoSize = false };
    readonly OndaGrid _grid = new();

    public ImportPage() : base("İçe aktarma",
        "CSV ve Excel dosyasını sürükleyin; sütunlar başlıklardan otomatik eşleşir, hatalı satırlar kırmızı görünür ve aktarılmaz.")
    {
        _text.Text = "Örnek dosyada bilerek hatalı satırlar var: sayı olmayan fiyat, boş zorunlu alan ve geçersiz tarih (31 Şubat). Ayraç ve kodlama (UTF-8 / Windows-1254) otomatik algılanır; sayılar 1.234,50 ve 1,234.50 yazımlarını anlar.";
        _grid.Columns.Add(new OndaGridColumn("Kod", "Kod", 90));
        _grid.Columns.Add(new OndaGridColumn("UrunAdi", "Ürün adı", 230));
        _grid.Columns.Add(new OndaGridColumn("Kategori", "Kategori", 130));
        _grid.Columns.Add(new OndaGridColumn("BirimFiyat", "Birim fiyat", 120, OndaColumnKind.Money));
        _grid.Columns.Add(new OndaGridColumn("Stok", "Stok", 80, OndaColumnKind.Number));
        _grid.Columns.Add(new OndaGridColumn("SonSatinAlma", "Son satın alma", 130, OndaColumnKind.Date));
        _grid.Columns.Add(new OndaGridColumn("Aktif", "Aktif", 70, OndaColumnKind.Check));
        _grid.DataSource = new List<ImportProduct>();
        OndaPersist.Attach(_grid, "demo.import.grid");

        _sample.Click += (_, _) => Run(Path.Combine(AppContext.BaseDirectory, "ornek-urunler.csv"));
        _pick.Click += (_, _) => Run(null);
        _card.Controls.AddRange(new Control[] { _text, _sample, _pick, _status });
        Controls.AddRange(new Control[] { _card, _grid });
    }

    void Run(string? file)
    {
        var list = OndaImportDialog.Show<ImportProduct>(FindForm(), m => m.Validate("Kod", v => !string.IsNullOrWhiteSpace(v), "Kod boş olamaz."), file);
        if (list == null) { _status.Text = "Vazgeçildi."; return; }
        _grid.DataSource = list.ToList();
        _status.Text = $"{list.Count} satır içe aktarıldı.";
    }

    protected override void LayoutPage(Rectangle r)
    {
        int top = _card.ContentTop;
        _card.SetBounds(r.X, r.Y, r.Width, top + 150);
        _text.SetBounds(18, top, r.Width - 36, 54);
        _sample.Location = new Point(18, top + 62);
        _pick.Location = new Point(_sample.Right + 10, top + 62);
        _status.SetBounds(_pick.Right + 16, top + 70, Math.Max(0, r.Width - _pick.Right - 34), 22);
        _grid.SetBounds(r.X, _card.Bottom + Gap, r.Width, Math.Max(120, r.Bottom - _card.Bottom - Gap));
    }
}
