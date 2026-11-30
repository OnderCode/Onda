namespace Onda.Demo.Pages;

/// <summary>Ürün turu: gerçekçi bir müşteri listesi ekranı ve onu adım adım tanıtan 5 adımlık tur.</summary>
sealed class TourPage : PageBase
{
    readonly OndaButton _start = new() { Text = "Turu başlat", Icon = "", Kind = OndaButtonKind.Primary, Width = 150 };
    readonly OndaSwitch _overlayClose = new() { Text = "Karartmaya tıklayınca kapat", Width = 260 };
    readonly OndaSwitch _interact = new() { Text = "Vurgulanan alana tıklanabilsin", Width = 270 };
    readonly OndaLabel _status = new() { Style = OndaLabelStyle.Muted, Text = "Tur sürerken →, Enter ileri · ← geri · Esc kapatır." };

    readonly OndaCard _screen = new() { Title = "Müşteriler", Icon = "" };
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true, Placeholder = "Ara: ünvan, şehir, kod…" };
    readonly OndaButton _new = new() { Text = "Yeni müşteri", Icon = "", Kind = OndaButtonKind.Primary, Width = 140 };
    readonly OndaButton _export = new() { Text = "Dışa aktar", Icon = "", Kind = OndaButtonKind.Soft, Width = 130 };
    readonly OndaSegmented _filter = new() { Items = new[] { "Tümü", "Aktif", "Riskli", "Pasif" } };
    readonly OndaLabel _count = new() { Style = OndaLabelStyle.Caption };
    readonly OndaGrid _grid = new();

    readonly OndaTour _tour = new();

    /// <summary>Ekran turu (--tour) için: turu başlatır.</summary>
    internal OndaTour DemoTour => _tour;

    public TourPage() : base("Ürün turu",
        "Yeni kullanıcıya ekranı adım adım tanıtır: karartma, yuvarlak vurgu deliği ve oklu balon. Adımlar arasında delik ve balon kayar.")
    {
        _grid.Columns.Add(new OndaGridColumn("Code", "Kod", 100));
        _grid.Columns.Add(new OndaGridColumn("Name", "Ünvan", 300));
        _grid.Columns.Add(new OndaGridColumn("City", "Şehir", 120));
        _grid.Columns.Add(new OndaGridColumn("Group", "Grup", 110, OndaColumnKind.Badge));
        _grid.Columns.Add(new OndaGridColumn("Balance", "Bakiye", 150, OndaColumnKind.Money));
        _grid.Columns.Add(new OndaGridColumn("Status", "Durum", 110, OndaColumnKind.Badge) { BadgeColor = DemoData.StatusColor });
        _grid.ViewChanged += (_, _) => { _count.Text = $"{_grid.RowCount:N0} müşteri"; Relayout(); };
        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _filter.SelectedIndexChanged += (_, _) => Reload();
        _export.Click += (_, _) => OndaToast.Success("Liste dışa aktarıldı (örnek).", "Hazır");
        _new.Click += (_, _) => OndaToast.Success("Yeni müşteri formu açılırdı (örnek).");
        Reload();

        _screen.Controls.AddRange(new Control[] { _search, _new, _export, _filter, _count, _grid });
        Controls.AddRange(new Control[] { _start, _overlayClose, _interact, _status, _screen });

        _tour.Steps.Add(new OndaTourStep(null, "Müşteriler ekranına hoş geldiniz",
            "Bu kısa tur, listeyi bulmanın, süzmenin ve dışa aktarmanın en hızlı yollarını gösterir. İstediğiniz an Esc ile çıkabilirsiniz.")
        { Icon = "" });
        _tour.Steps.Add(new OndaTourStep(_search, "Arama",
            "Ünvan, şehir ya da müşteri kodunun bir parçasını yazın; liste siz yazdıkça daralır. Birden çok kelime yazabilirsiniz.",
            OndaTourPlacement.Bottom)
        { Icon = "" });
        _tour.Steps.Add(new OndaTourStep(_filter, "Hızlı filtre",
            "Riskli ya da pasif müşterilere tek tıkla geçin. Arama ve filtre birlikte çalışır.")
        { Icon = "" });
        _tour.Steps.Add(new OndaTourStep(_grid, "Müşteri listesi",
            "Sütun başlığına tıklayarak sıralayın, satıra çift tıklayarak müşteri kartını açın. Başlık sınırından sürükleyerek sütunu genişletebilirsiniz.",
            OndaTourPlacement.Top)
        { Icon = "", Padding = 4 });
        _tour.Steps.Add(new OndaTourStep(_export, "Dışa aktarma",
            "Görünen listeyi (filtre ve arama uygulanmış hâliyle) tek tıkla dışa aktarın. Tur bu kadar, iyi çalışmalar!",
            OndaTourPlacement.Left)
        { Icon = "" });

        _tour.StepChanged += (_, e) => _status.Text = $"Adım {e.Index + 1} / {_tour.Steps.Count}: {e.Step.Title}";
        _tour.Finished += (_, e) => _status.Text = e.Completed ? "Tur tamamlandı." : "Tur kapatıldı.";

        _start.Click += (_, _) =>
        {
            var form = FindForm();
            if (form == null) return;
            _tour.CloseOnOverlayClick = _overlayClose.Checked;
            _tour.AllowTargetInteraction = _interact.Checked;
            _tour.Start(form);
        };
    }

    void Reload()
    {
        string? s = _filter.SelectedIndex <= 0 ? null : _filter.SelectedText;
        var all = DemoData.Customers.Take(120);
        _grid.DataSource = (s == null ? all : all.Where(c => c.Status == s)).ToList();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tour.Dispose();
        base.Dispose(disposing);
    }

    protected override void LayoutPage(Rectangle r)
    {
        _start.Location = new Point(r.X, r.Y);
        _overlayClose.Location = new Point(_start.Right + 24, r.Y + 6);
        _interact.Location = new Point(_overlayClose.Right + 12, r.Y + 6);
        _status.Location = new Point(r.X + 2, r.Y + 52);

        int top = r.Y + 84;
        _screen.SetBounds(r.X, top, r.Width, Math.Max(240, r.Height - 84));

        int pad = 18, y = _screen.ContentTop, w = _screen.Width - pad * 2;
        int rowH = Math.Max(Math.Max(_search.Height, _new.Height), _export.Height);
        _export.Location = new Point(pad + w - _export.Width, y + (rowH - _export.Height) / 2);
        _new.Location = new Point(_export.Left - 10 - _new.Width, y + (rowH - _new.Height) / 2);
        _search.SetBounds(pad, y + (rowH - _search.Height) / 2, Math.Max(160, _new.Left - 16 - pad), _search.Height);

        int y2 = y + rowH + 14;
        _filter.SetBounds(pad, y2, Math.Min(380, w - 140), _filter.Height);
        _count.Location = new Point(pad + w - _count.Width, y2 + (_filter.Height - _count.Height) / 2);

        int y3 = y2 + _filter.Height + 14;
        _grid.SetBounds(pad, y3, w, Math.Max(120, _screen.Height - y3 - pad));
    }
}
