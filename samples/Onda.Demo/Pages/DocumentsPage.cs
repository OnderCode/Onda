namespace Onda.Demo.Pages;

/// <summary>Belgeler: solda müşteri listesi, sağda seçili müşterinin belgeleri (ayraç + dosya bırakma alanı).</summary>
sealed class DocumentsPage : PageBase
{
    sealed class DocRow
    {
        public string Name { get; set; } = "";
        public string Size { get; set; } = "";
        public DateTime Added { get; set; }
    }

    readonly OndaSplitContainer _split = new()
    {
        AutoSaveKey = "demo.documents",
        DefaultSplitterDistance = 360,
        Panel1MinSize = 240,
        Panel2MinSize = 360,
        FixedPanel = OndaFixedPanel.Panel1,
    };
    readonly OndaGrid _customers = new() { ShowFilterRow = false, ShowFooter = false };
    readonly OndaLabel _caption = new() { Style = OndaLabelStyle.Header };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted };
    readonly OndaFileDrop _drop = new()
    {
        AllowedExtensions = new[] { "pdf", "jpg", "png", "xlsx" },
        MaxFileSize = 10L * 1024 * 1024,
        Multiple = true,
        Height = 230,
    };
    readonly OndaButton _save = new() { Text = "Belgelere ekle", Width = 150 };
    readonly OndaGrid _docs = new() { ShowFilterRow = false, ShowFooter = false };

    // Bellekte tutulan belgeler (müşteri koduna göre)
    readonly Dictionary<string, List<DocRow>> _store = new();
    Customer? _current;

    public DocumentsPage() : base("Belgeler", "Müşteriyi seçin, sözleşme ve faturalarını sürükleyip bırakın. Ayracı sürükleyerek listeyi genişletebilir, ortadaki okla daraltabilirsiniz; düzen bir sonraki açılışta hatırlanır.")
    {
        _customers.Columns.Add(new OndaGridColumn("Code", "Kod", 80));
        _customers.Columns.Add(new OndaGridColumn("Name", "Ünvan", 220));
        _customers.Columns.Add(new OndaGridColumn("City", "Şehir", 100));
        _customers.DataSource = DemoData.Customers;
        _customers.SelectionChanged += (_, _) => Select(_customers.SelectedItem as Customer);

        _docs.Columns.Add(new OndaGridColumn("Name", "Belge", 300));
        _docs.Columns.Add(new OndaGridColumn("Size", "Boyut", 100));
        _docs.Columns.Add(new OndaGridColumn("Added", "Eklenme", 120, OndaColumnKind.Date));

        _drop.FileRejected += (_, e) => OndaToast.Warning($"{e.Name}: {e.Message}.");
        _save.Click += (_, _) => Commit();

        _split.Panel1.Controls.Add(_customers);
        _split.Panel2.Controls.AddRange(new Control[] { _caption, _hint, _drop, _save, _docs });
        _split.Panel1.Resize += (_, _) => _customers.SetBounds(0, 0, _split.Panel1.Width - 14, _split.Panel1.Height);
        _split.Panel2.Resize += (_, _) => LayoutRight();
        Controls.Add(_split);

        Select(null);
    }

    void LayoutRight()
    {
        int w = _split.Panel2.Width, pad = 18;
        int x = pad + 6, iw = Math.Max(100, w - x - pad);
        _caption.Location = new Point(x - 3, 0);
        _hint.Location = new Point(x - 1, 40);
        _drop.SetBounds(x, 72, iw, _drop.Height);
        _save.Location = new Point(x + iw - _save.Width, _drop.Bottom + 12);
        int y = _save.Bottom + 14;
        _docs.SetBounds(x, y, iw, Math.Max(80, _split.Panel2.Height - y - 4));
    }

    void Select(Customer? c)
    {
        _current = c;
        _drop.Clear();
        bool has = c != null;
        _drop.Enabled = _save.Enabled = has;
        _caption.Text = c?.Name ?? "Bir müşteri seçin";
        _hint.Text = has ? $"{c!.Code} · {c.City} — PDF, JPG, PNG ve XLSX eklenebilir." : "Belgeleri görmek için soldaki listeden müşteri seçin.";
        _docs.DataSource = has ? Rows(c!) : new List<DocRow>();
        LayoutRight();
    }

    List<DocRow> Rows(Customer c)
    {
        if (!_store.TryGetValue(c.Code, out var rows)) _store[c.Code] = rows = new List<DocRow>();
        return rows;
    }

    void Commit()
    {
        if (_current == null) return;
        if (_drop.Files.Count == 0) { OndaToast.Warning("Önce dosya ekleyin."); return; }
        var rows = Rows(_current);
        foreach (var path in _drop.Files)
        {
            var fi = new FileInfo(path);
            rows.Add(new DocRow { Name = fi.Name, Size = fi.Length >= 1048576 ? $"{fi.Length / 1048576.0:0.#} MB" : $"{Math.Max(1, fi.Length / 1024)} KB", Added = DateTime.Now });
        }
        int n = _drop.Files.Count;
        _drop.Clear();
        _docs.DataSource = new List<DocRow>(rows);
        OndaToast.Success($"{n} belge eklendi.");
    }

    protected override void LayoutPage(Rectangle r) => _split.SetBounds(r.X, r.Y, r.Width, r.Height);
}
