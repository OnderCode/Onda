namespace Onda.Demo.Pages;

/// <summary>Sürükle-bırak liste: görevleri tutup sürükleyerek öncelik sırasını değiştirin; Alt+↑/↓ de çalışır. "Yeniden yükle" iskelet gösterimini sergiler.</summary>
sealed class RowDragPage : PageBase
{
    sealed class TaskItem
    {
        public int No { get; set; }
        public string Gorev { get; set; } = "";
        public string Sorumlu { get; set; } = "";
        public DateTime SonTarih { get; set; }
    }

    readonly OndaGrid _grid = new() { AllowRowReorder = true, ShowFilterRow = false };
    readonly OndaButton _reload = new() { Text = "Yeniden yükle", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 1500 };
    List<TaskItem> _items = Make();

    public RowDragPage() : base("Sürükle-bırak liste", "Öncelik sırası: bir görevi tutup sürükleyin ya da Alt+↑/↓ ile taşıyın. Esc sürüklemeyi iptal eder.")
    {
        _grid.Columns.Add(new OndaGridColumn("No", "No", 70));
        _grid.Columns.Add(new OndaGridColumn("Gorev", "Görev", 320));
        _grid.Columns.Add(new OndaGridColumn("Sorumlu", "Sorumlu", 160));
        _grid.Columns.Add(new OndaGridColumn("SonTarih", "Son tarih", 120, OndaColumnKind.Date));
        _grid.DataSource = _items;

        _grid.RowsReordered += (_, e) => _hint.Text = $"“{((TaskItem)e.Item).Gorev}” {e.OldIndex + 1}. sıradan {e.NewIndex + 1}. sıraya taşındı.";
        _reload.Click += (_, _) => Reload();
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            _items = Make();
            _grid.DataSource = _items;
            _grid.IsLoading = false;
            _reload.Enabled = true;
        };
        _hint.Text = "Tutamaç (⠿) satırın solunda belirir.";

        Controls.AddRange(new Control[] { _reload, _hint, _grid });
    }

    void Reload()
    {
        _reload.Enabled = false;
        _grid.IsLoading = true;
        _timer.Start();
    }

    static List<TaskItem> Make()
    {
        var names = new[] { "Selin Aksoy", "Mert Demir", "Zeynep Kaya", "Can Yıldız", "Elif Şahin" };
        var tasks = new[]
        {
            "Aylık stok sayımını tamamla", "Tedarikçi sözleşmelerini gözden geçir", "E-fatura entegrasyon testi", "Yeni depo yerleşim planı",
            "Müşteri bakiye mutabakatları", "Fiyat listesini güncelle", "Sevkiyat raporunu hazırla", "Kasa sayım farkını incele",
            "Satın alma onay akışını düzenle", "Yedekleme politikasını doğrula", "Personel izin takvimi", "Kampanya stok planı",
            "Tahsilat hatırlatma şablonları", "Barkod etiket tasarımı", "Yıl sonu envanter hazırlığı",
        };
        var start = new DateTime(2026, 12, 1);
        return tasks.Select((t, i) => new TaskItem { No = i + 1, Gorev = t, Sorumlu = names[i % names.Length], SonTarih = start.AddDays(i * 3) }).ToList();
    }

    protected override void LayoutPage(Rectangle r)
    {
        _reload.Location = new Point(r.X, r.Y);
        _hint.Location = new Point(r.X + _reload.Width + 16, r.Y + 8);
        int w = Math.Min(r.Width, 820);
        _grid.SetBounds(r.X, r.Y + 52, w, Math.Max(200, r.Height - 52));
    }
}
