using System.ComponentModel;

namespace Onda;

/// <summary>
/// Hazır liste ekranı: başlık, arama kutusu, Yeni / Düzenle / Sil / Excel düğmeleri ve altında <see cref="OndaGrid"/>.
/// Çift tık ve Enter düzenleme olayını çağırır; silmeden önce onay sorulur.
/// </summary>
[ToolboxItem(true), DefaultEvent("EditRequested")]
[System.Drawing.ToolboxBitmap(typeof(OndaListView))]
public class OndaListView : OndaPanel
{
    int Gap => Dpi(12);

    readonly OndaLabel _title = new() { Style = OndaLabelStyle.Header };
    readonly OndaTextBox _search = new() { Compact = true, Icon = "", ShowClearButton = true };
    readonly OndaButton _new = new() { Action = OndaAction.New, Shortcut = Keys.Control | Keys.N };
    readonly OndaButton _edit = new() { Action = OndaAction.Edit, Enabled = false };
    readonly OndaButton _delete = new() { Action = OndaAction.Delete, Kind = OndaButtonKind.Ghost, CustomColor = Color.FromArgb(220, 38, 38), Enabled = false };
    readonly OndaButton _excel = new() { Action = OndaAction.Excel, Kind = OndaButtonKind.Soft, Shortcut = Keys.Control | Keys.E };
    readonly OndaGrid _grid = new() { Dock = DockStyle.None };

#if ONDA_PRO
    const bool HasExcel = true;
#else
    const bool HasExcel = false;
#endif

    /// <summary>"Yeni" düğmesine basıldığında.</summary>
    public event EventHandler? NewRequested;

    /// <summary>Çift tık, Enter veya "Düzenle" ile; seçili kayıt gelir.</summary>
    public event EventHandler<OndaRowEventArgs>? EditRequested;

    /// <summary>Silme onaylandıktan sonra; kaydı listeden/kaynaktan kaldırmak olayı dinleyenin işidir.</summary>
    public event EventHandler<OndaRowEventArgs>? DeleteRequested;

    public OndaListView()
    {
        _new.Width = Dpi(120); _edit.Width = Dpi(120); _delete.Width = Dpi(100); _excel.Width = Dpi(130);
        _search.Placeholder = OndaStrings.Current.SearchPlaceholder;
        _excel.Visible = HasExcel; // Excel'e aktarma Onda Pro'da

        _search.TextChanged += (_, _) => _grid.SearchText = _search.Text;
        _grid.SelectionChanged += (_, _) => UpdateButtons();
        _grid.ViewChanged += (_, _) => UpdateButtons();
        _grid.RowActivated += (_, _) => PerformEdit();
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && !_grid.AllowEdit) { e.Handled = true; PerformDelete(); }
        };
        _new.Click += (_, _) => PerformNew();
        _edit.Click += (_, _) => PerformEdit();
        _delete.Click += (_, _) => PerformDelete();
#if ONDA_PRO
        _excel.Click += (_, _) =>
        {
            var path = _grid.ExportExcelWithDialog(ExcelFileName);
            if (path != null) OndaToast.Success(OndaStrings.Format(OndaStrings.Current.ExcelExportedFormat, _grid.RowCount), OndaStrings.Current.ExcelReady);
        };
#endif

        Controls.AddRange(new Control[] { _title, _search, _new, _edit, _delete, _excel, _grid });
        Size = new Size(Dpi(800), Dpi(480));
        DoLayout();
    }

    // ---------------- Özellikler ----------------

    /// <summary>Alttaki grid; sütunları buradan tanımlayın.</summary>
    [Browsable(false)]
    public OndaGrid Grid => _grid;

    /// <summary>Grid veri kaynağı kısayolu.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource { get => _grid.DataSource; set { _grid.DataSource = value; UpdateButtons(); } }

    /// <summary>Seçili kayıt.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem { get => _grid.SelectedItem; set => _grid.SelectedItem = value; }

    /// <summary>Üstteki başlık; boşsa başlık satırı gösterilmez.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Title { get => _title.Text; set { _title.Text = value ?? ""; DoLayout(); } }

    /// <summary>Arama kutusunun ipucu metni.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string SearchPlaceholder { get => _search.Placeholder; set => _search.Placeholder = value ?? ""; }
    bool ShouldSerializeSearchPlaceholder() => SearchPlaceholder != OndaStrings.Current.SearchPlaceholder;
    void ResetSearchPlaceholder() => SearchPlaceholder = OndaStrings.Current.SearchPlaceholder;

    /// <summary>Silmeden önce onay sorulsun (varsayılan açık).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ConfirmDelete { get; set; } = true;

    /// <summary>Silme onayı metni.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string DeleteMessage { get => _deleteMessage ?? OndaStrings.Current.DeleteConfirm; set => _deleteMessage = value; }
    bool ShouldSerializeDeleteMessage() => _deleteMessage != null;   // varsayılan dil metni koda yazılmasın
    void ResetDeleteMessage() => _deleteMessage = null;
    string? _deleteMessage, _deleteTitle, _excelName;

    /// <summary>Silme onayı başlığı.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string DeleteTitle { get => _deleteTitle ?? OndaStrings.Current.DeleteConfirmTitle; set => _deleteTitle = value; }
    bool ShouldSerializeDeleteTitle() => _deleteTitle != null;   // varsayılan dil metni koda yazılmasın
    void ResetDeleteTitle() => _deleteTitle = null;

    /// <summary>Excel dosyasının varsayılan adı (yalnız Pro).</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string ExcelFileName { get => _excelName ?? OndaStrings.Current.ListFileName; set => _excelName = value; }
    bool ShouldSerializeExcelFileName() => _excelName != null;   // varsayılan dil metni koda yazılmasın
    void ResetExcelFileName() => _excelName = null;

    /// <summary>"Yeni" düğmesi (görünürlük, metin gibi ayarlar için).</summary>
    [Browsable(false)] public OndaButton NewButton => _new;
    /// <summary>"Düzenle" düğmesi.</summary>
    [Browsable(false)] public OndaButton EditButton => _edit;
    /// <summary>"Sil" düğmesi.</summary>
    [Browsable(false)] public OndaButton DeleteButton => _delete;
    /// <summary>Üstteki arama kutusu.</summary>
    [Browsable(false)] public OndaTextBox SearchBox => _search;

    // ---------------- İşlemler ----------------

    /// <summary>"Yeni" düğmesine basılmış gibi olayı çağırır.</summary>
    public void PerformNew() => NewRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Seçili kayıt için düzenleme olayını çağırır; seçim yoksa bir şey yapmaz.</summary>
    public void PerformEdit()
    {
        if (_grid.SelectedItem is { } it) EditRequested?.Invoke(this, new OndaRowEventArgs(it, _grid.SelectedIndex));
    }

    /// <summary>Seçili kaydı (onay sonrası) silme olayını çağırır; seçim yoksa bir şey yapmaz.</summary>
    public void PerformDelete()
    {
        if (_grid.SelectedItem is not { } it) return;
        if (ConfirmDelete && !AskDelete()) return;
        int i = _grid.SelectedIndex;
        DeleteRequested?.Invoke(this, new OndaRowEventArgs(it, i));
        _grid.RefreshData();
        if (_grid.SelectedItem is null && _grid.RowCount > 0) _grid.SelectedIndex = Math.Min(i, _grid.RowCount - 1);
        UpdateButtons();
    }

    /// <summary>Silme onay penceresi; testlerde ezilebilir.</summary>
    protected virtual bool AskDelete() => OndaMessageBox.Ask(FindForm(), DeleteMessage, DeleteTitle);

    void UpdateButtons()
    {
        bool has = _grid.SelectedItem != null;
        _edit.Enabled = has;
        _delete.Enabled = has;
    }

    // ---------------- Yerleşim ----------------

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        DoLayout();
    }

    void DoLayout()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        int w = ClientSize.Width, y = 0;
        bool hasTitle = _title.Text.Length > 0;
        _title.Visible = hasTitle;

        // düğmeler sağda, başlık varsa başlıkla aynı satırda
        const int btnY = 0;
        var btns = HasExcel ? new[] { _new, _edit, _delete, _excel } : new[] { _new, _edit, _delete };
        int x = w;
        for (int i = btns.Length - 1; i >= 0; i--)
        {
            x -= btns[i].Width;
            btns[i].Location = new Point(x, btnY);
            x -= Dpi(10);
        }
        int rowH = _new.Height;

        if (hasTitle)
        {
            _title.Location = new Point(0, Math.Max(0, (rowH - _title.Height) / 2));
            y = rowH + Gap;
            _search.SetBounds(0, y, MathX.Clamp(w / 2, Dpi(180), Dpi(420)), 0);
            y += _search.Height + Gap;
        }
        else
        {
            int sw = MathX.Clamp(x - Gap, Dpi(140), Dpi(420));
            _search.SetBounds(0, Math.Max(0, (rowH - _search.Height) / 2), sw, 0);
            y = rowH + Gap;
        }
        _grid.SetBounds(0, y, w, Math.Max(0, ClientSize.Height - y));
    }

    protected override void OnDpiScaleChanged() => DoLayout();

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _grid.Focus();
    }
}
