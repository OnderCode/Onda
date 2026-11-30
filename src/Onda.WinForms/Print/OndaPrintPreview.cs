using System.ComponentModel;

namespace Onda;

/// <summary>
/// Baskı önizleme penceresi: gri zemin üzerinde gölgeli A4 sayfalar, solda sayfa küçük resimleri, üstte araç çubuğu
/// (Yazdır, PDF olarak kaydet, Dikey/Yatay, yakınlaştırma, sayfa gezinme). Sayfa kâğıdı temadan bağımsız beyazdır.
/// Klavye: PageUp/PageDown, Home/End, Ctrl+P, Ctrl + tekerlek yakınlaştırma, Esc kapatır.
/// <code>OndaPrintPreview.Show(this, doc);</code>
/// </summary>
[ToolboxItem(false)]
public sealed class OndaPrintPreview : OndaForm
{
    readonly OndaPrintDocument _doc;
    PrintLayout _layout;

    readonly BarPanel _bar = new();
    readonly PrintThumbStrip _thumbs = new();
    readonly PrintPageView _view = new();
    readonly OndaButton _print = new() { Kind = OndaButtonKind.Primary, Icon = "", Shortcut = Keys.Control | Keys.P, ShowShortcut = false };
    readonly OndaButton _pdf = new() { Kind = OndaButtonKind.Secondary, Icon = "" };
    readonly OndaSegmented _orient = new();
    readonly OndaSegmented _zoom = new();
    readonly OndaLabel _zoomText = new() { Style = OndaLabelStyle.Muted, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    readonly OndaButton _prev = new() { Kind = OndaButtonKind.Ghost, Icon = "", Text = "" };
    readonly OndaButton _next = new() { Kind = OndaButtonKind.Ghost, Icon = "", Text = "" };
    readonly OndaLabel _pageText = new() { Style = OndaLabelStyle.Strong, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter };

    /// <summary>Belge için önizleme penceresi oluşturur (<see cref="Show"/> doğrudan açar).</summary>
    public OndaPrintPreview(OndaPrintDocument doc)
    {
        _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        var S = OndaStrings.Current;
        _layout = PrintPaginator.Layout(doc);

        Text = S.PrintPreviewTitle + (string.IsNullOrWhiteSpace(doc.Title) ? "" : " · " + doc.Title);
        TitleIcon = "";
        CloseOnEscape = true;
        ShowMinimizeButton = true;
        StartPosition = FormStartPosition.CenterParent;
        var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min(Dpi(1220), wa.Width - Dpi(40)), Math.Min(Dpi(840), wa.Height - Dpi(40)));
        MinimumSize = new Size(Math.Min(Dpi(1060), wa.Width), Math.Min(Dpi(560), wa.Height));

        _print.Text = S.Print;
        _pdf.Text = S.PrintSavePdf;
        _orient.Items = new[] { S.PrintPortrait, S.PrintLandscape };
        _orient.SelectedIndex = _layout.Landscape ? 1 : 0;
        _zoom.Items = new[] { S.PrintFitPage, S.PrintFitWidth, S.PrintActualSize };
        _zoom.SelectedIndex = 0;
        OndaTooltip.Set(_prev, S.PrintPrevPageTip);
        OndaTooltip.Set(_next, S.PrintNextPageTip);
        _prev.AccessibleName = S.PrintPrevPageTip;
        _next.AccessibleName = S.PrintNextPageTip;

        _view.Dock = DockStyle.Fill;
        _thumbs.Dock = DockStyle.Left;
        _bar.Dock = DockStyle.Top;
        Controls.Add(_view);
        Controls.Add(_thumbs);
        Controls.Add(_bar);
        _bar.Controls.AddRange(new Control[] { _print, _pdf, _orient, _zoom, _zoomText, _prev, _pageText, _next });
        ApplySizes();

        _thumbs.SetLayout(_layout);
        _view.SetLayout(_layout);

        _print.Click += (_, _) => DoPrint();
        _pdf.Click += (_, _) => SavePdf();
        _orient.SelectedIndexChanged += (_, _) => Repaginate(_orient.SelectedIndex == 1);
        _zoom.SelectedIndexChanged += (_, _) =>
        {
            _view.ZoomMode = _zoom.SelectedIndex switch { 1 => PrintZoomMode.FitWidth, 2 => PrintZoomMode.Actual, _ => PrintZoomMode.FitPage };
            SyncStatus();
        };
        _prev.Click += (_, _) => _view.PrevPage();
        _next.Click += (_, _) => _view.NextPage();
        _view.CurrentPageChanged += (_, _) => SyncStatus();
        _view.ZoomChanged += (_, _) => SyncStatus();
        _thumbs.PageClicked += (_, i) => { _view.GoToPage(i); _view.Focus(); };
        _bar.Layout += (_, _) => LayoutBar();
        SyncStatus();
    }

    /// <summary>Önizlemeyi modal olarak açar. Kapanınca ne yazdırma ne de PDF kaydı zorunludur.</summary>
    /// <param name="owner">Sahip pencere (boş olabilir).</param>
    /// <param name="doc">Önizlenecek belge.</param>
    public static void Show(IWin32Window? owner, OndaPrintDocument doc)
    {
        using var f = new OndaPrintPreview(doc);
        f.DimOwner = owner is not null;
        f.AnimateOpen = true;
        if (owner is null) { f.StartPosition = FormStartPosition.CenterScreen; f.ShowDialog(); }
        else f.ShowDialog(owner);
    }

    // ---------------- Yerleşim ----------------

    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
    int BarH => Dpi(58);
    int Ctl => Dpi(36);

    void ApplySizes()
    {
        _bar.Height = BarH;
        _thumbs.Width = Dpi(150);
        _print.Size = new Size(Dpi(112), Ctl);
        _pdf.Size = new Size(Dpi(172), Ctl);
        _orient.Size = new Size(Dpi(150), Ctl);
        _zoom.Size = new Size(Dpi(340), Ctl);
        _zoomText.Size = new Size(Dpi(56), Ctl);
        _prev.Size = new Size(Dpi(36), Ctl);
        _next.Size = new Size(Dpi(36), Ctl);
        _pageText.Size = new Size(Dpi(72), Ctl);
        LayoutBar();
    }

    void LayoutBar()
    {
        int y = (_bar.Height - Ctl) / 2, x = Dpi(16), gap = Dpi(10);
        _print.Location = new Point(x, y); x = _print.Right + gap;
        _pdf.Location = new Point(x, y); x = _pdf.Right + Dpi(22);
        _orient.Location = new Point(x, y); x = _orient.Right + Dpi(22);
        _zoom.Location = new Point(x, y); x = _zoom.Right + Dpi(6);
        _zoomText.Location = new Point(x, y);

        int r = _bar.Width - Dpi(16);
        _next.Location = new Point(r - _next.Width, y);
        _pageText.Location = new Point(_next.Left - _pageText.Width, y);
        _prev.Location = new Point(_pageText.Left - _prev.Width, y);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplySizes();
    }

    // ---------------- Durum ----------------

    void SyncStatus()
    {
        int n = _view.PageCount, cur = Math.Max(0, _view.CurrentPage);
        _pageText.Text = n == 0 ? "–" : $"{cur + 1} / {n}";
        _prev.Enabled = cur > 0;
        _next.Enabled = cur < n - 1;
        _thumbs.Selected = cur;
        _zoomText.Text = OndaStrings.Format(OndaStrings.Current.PrintZoomFormat, _view.ZoomPercent);
    }

    void Repaginate(bool landscape)
    {
        _layout = PrintPaginator.Layout(_doc, landscape);
        _thumbs.SetLayout(_layout);
        _view.SetLayout(_layout);
        SyncStatus();
    }

    // ---------------- Klavye ----------------

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ActiveControl is not OndaSegmented)
        {
            switch (keyData)
            {
                case Keys.PageDown: _view.NextPage(); return true;
                case Keys.PageUp: _view.PrevPage(); return true;
                case Keys.Home: _view.FirstPage(); return true;
                case Keys.End: _view.LastPage(); return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _view.Focus();
    }

    // ---------------- Yazdırma ----------------

    void DoPrint()
    {
        var S = OndaStrings.Current;
        if (!PrintOutput.HasPrinter()) { OndaMessageBox.Warning(this, S.PrintNoPrinter); return; }
        try
        {
            var pd = PrintOutput.Create(_layout, _doc.DisplayName);
            pd.PrinterSettings.MinimumPage = 1;
            pd.PrinterSettings.MaximumPage = _layout.Count;
            pd.PrinterSettings.FromPage = 1;
            pd.PrinterSettings.ToPage = _layout.Count;
            using var dlg = new PrintDialog { Document = pd, AllowSomePages = true, UseEXDialog = true };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            pd.Print();
        }
        catch (Exception ex)
        {
            OndaMessageBox.Error(this, OndaStrings.Format(S.PrintFailedFormat, ex.Message));
        }
    }

    void SavePdf()
    {
        var S = OndaStrings.Current;
        string? printer = PrintOutput.FindPdfPrinter();
        if (printer == null) { OndaMessageBox.Warning(this, S.PrintNoPdfPrinter); return; }
        using var dlg = new SaveFileDialog
        {
            Title = S.PrintSavePdf,
            Filter = S.PrintPdfFilter,
            DefaultExt = "pdf",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = SafeFileName(_doc.DisplayName) + ".pdf",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var pd = PrintOutput.Create(_layout, _doc.DisplayName, printer, dlg.FileName);
            pd.Print();
            OndaToast.Success(OndaStrings.Format(S.PrintPdfSavedFormat, Path.GetFileName(dlg.FileName)));
        }
        catch (Exception ex)
        {
            OndaMessageBox.Error(this, OndaStrings.Format(S.PrintFailedFormat, ex.Message));
        }
    }

    /// <summary>Dosya adında geçemeyen karakterleri atar; boş kalırsa "belge" döner.</summary>
    internal static string SafeFileName(string name)
    {
        var bad = Path.GetInvalidFileNameChars();
        var s = new string(name.Where(ch => Array.IndexOf(bad, ch) < 0).ToArray()).Trim();
        return s.Length == 0 ? "belge" : s;
    }

    // ---------------- Araç çubuğu zemini ----------------

    sealed class BarPanel : OndaPanel
    {
        public BarPanel() { UseSurface = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(OndaTheme.Colors.Border);
            e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }
    }
}
