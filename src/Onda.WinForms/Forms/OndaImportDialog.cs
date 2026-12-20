using System.Data;
using System.Globalization;

namespace Onda;

/// <summary>
/// CSV / Excel içe aktarma penceresi: dosya seç ya da sürükle, Excel'de sayfa seç, ilk 50 satırı önizle,
/// her sütunu hedef özelliğe eşle (başlıklara göre otomatik önerilir), hatalı satırları kırmızı gör ve aktar.
/// <code>
/// var list = OndaImportDialog.Show&lt;Product&gt;(this);
/// if (list != null) grid.DataSource = list.ToList();
/// </code>
/// Hatalı satırlar (sayı/tarih çevrilemedi, zorunlu alan boş, doğrulama kuralı tutmadı) aktarılmaz; sayıları pencerede görünür.
/// </summary>
public static class OndaImportDialog
{
    /// <summary>İçe aktarma penceresini gösterir. Kullanıcı vazgeçerse null, aktarırsa hatasız satırlardan üretilen kayıtlar döner.</summary>
    public static IReadOnlyList<T>? Show<T>(IWin32Window? owner) where T : new() => Show<T>(owner, null, null);

    /// <summary>
    /// İçe aktarma penceresini gösterir; <paramref name="configure"/> ile eşleştiriciye zorunlu alan ve doğrulama kuralları eklenir:
    /// <c>m =&gt; m.Require("Name").Validate("Tckn", OndaRules.Tckn)</c>.
    /// </summary>
    public static IReadOnlyList<T>? Show<T>(IWin32Window? owner, Action<OndaImportMapper<T>>? configure) where T : new() => Show<T>(owner, configure, null);

    /// <summary>
    /// İçe aktarma penceresini gösterir ve <paramref name="initialFile"/> verilmişse onu hazır açar (kullanıcı başka dosya seçebilir).
    /// </summary>
    public static IReadOnlyList<T>? Show<T>(IWin32Window? owner, Action<OndaImportMapper<T>>? configure, string? initialFile) where T : new()
    {
        using var f = new ImportForm<T>(configure);
        f.DimOwner = OndaMessageBox.DimOwner && owner is not null;
        f.AnimateOpen = true;
        f.StartPosition = owner is null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        if (!string.IsNullOrEmpty(initialFile)) f.Shown += (_, _) => f.LoadFile(initialFile!);
        var r = owner is null ? f.ShowDialog() : f.ShowDialog(owner);
        return r == DialogResult.OK ? f.Result : null;
    }

    internal sealed class ImportForm<T> : OndaForm where T : new()
    {
        const int PreviewRows = 50;

        sealed class Target(string? name, string caption)
        {
            public string? Name { get; } = name;
            public string Caption { get; } = caption;
            public override string ToString() => Caption;
        }

        readonly OndaImportMapper<T> _mapper = new();
        readonly List<Target> _targets = new();
        readonly Target _skip;
        readonly List<OndaComboBox> _combos = new();
        readonly List<string?> _mapping = new();
        readonly OndaFileDrop _drop = new() { Multiple = false, MaxFileSize = 512L * 1024 * 1024, AllowedExtensions = new[] { ".csv", ".txt", ".tsv", ".xlsx" } };
        readonly OndaComboBox _sheet = new() { Label = OndaStrings.Current.ImportSheet, Compact = true };
        readonly OndaLabel _info = new() { Style = OndaLabelStyle.Muted };
        readonly OndaLabel _previewTitle = new() { Style = OndaLabelStyle.Strong };
        readonly OndaLabel _mapTitle = new() { Style = OndaLabelStyle.Strong };
        readonly OndaLabel _errors = new() { AutoSize = false };
        readonly OndaGrid _grid = new() { AutoGenerateColumns = false, ShowFilterRow = false, ShowFooter = false, AllowEdit = false };
        readonly OndaPanel _mapHost = new() { AutoScroll = true };
        readonly OndaButton _import = new() { Kind = OndaButtonKind.Primary, Enabled = false };
        readonly OndaButton _cancel = new() { Kind = OndaButtonKind.Secondary, DialogResult = DialogResult.Cancel };
        readonly OndaPanel _infoRow = new();
        OndaXlsxReader? _xlsx;
        OndaTable? _table;
        OndaImportResult<T>? _result;
        bool _building;

        /// <summary>Aktarılacak kayıtlar (hatasız satırlar).</summary>
        public IReadOnlyList<T> Result => _result?.Items ?? new List<T>();

        /// <summary>Son eşleştirmedeki hata sayısı (satır olarak).</summary>
        public int ErrorRowCount => _result?.ErrorRows.Count ?? 0;

        /// <summary>Hedef özellik adı (null: atla), sütun sırasına göre.</summary>
        public IReadOnlyList<string?> Mapping => _mapping;

        /// <summary>İçe aktar düğmesi (testler için).</summary>
        public OndaButton ImportButton => _import;

        public ImportForm(Action<OndaImportMapper<T>>? configure)
        {
            configure?.Invoke(_mapper);
            var s = OndaStrings.Current;
            Text = s.ImportTitle;
            TitleIcon = "";
            ShowMinimizeButton = false;
            Size = new Size(980, 700);
            MinimumSize = new Size(820, 580);
            CloseOnEscape = true;
            AccessibleName = s.ImportTitle;

            _skip = new Target(null, s.ImportSkipColumn);
            _targets.Add(_skip);
            foreach (var p in _mapper.Properties)
                _targets.Add(new Target(p.Name, p.Caption + "  ·  " + OndaImportMapper<T>.TypeName(p.Type)));

            BuildLayout(s);
            Wire();
            UpdateSummary();
            ApplyTheme2();
            OndaTheme.Changed += OnThemeChanged2;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                OndaTheme.Changed -= OnThemeChanged2;
                _xlsx?.Dispose();
                _xlsx = null;
            }
            base.Dispose(disposing);
        }

        void OnThemeChanged2(object? sender, EventArgs e) { if (!IsDisposed) ApplyTheme2(); }

        void ApplyTheme2() => _errors.ForeColor = OndaTheme.Colors.Danger;

        // ---------------- Yerleşim ----------------

        void BuildLayout(OndaStrings s)
        {
            int m = 20;
            var root = new OndaPanel { Dock = DockStyle.Fill, Padding = new Padding(m, 8, m, m) };

            // gövde: önizleme (sol) + eşleştirme (sağ)
            var body = new OndaPanel { Dock = DockStyle.Fill };
            var gridHost = new OndaPanel { Dock = DockStyle.Fill };
            _grid.Dock = DockStyle.Fill;
            _previewTitle.Dock = DockStyle.Top; _previewTitle.AutoSize = false; _previewTitle.Height = 30;
            gridHost.Controls.Add(_grid);
            gridHost.Controls.Add(_previewTitle);

            var spacer = new OndaPanel { Dock = DockStyle.Right, Width = 16 };
            var mapHost = new OndaPanel { Dock = DockStyle.Right, Width = 330 };
            _mapHost.Dock = DockStyle.Fill;
            _mapTitle.Dock = DockStyle.Top; _mapTitle.AutoSize = false; _mapTitle.Height = 30;
            _mapTitle.Text = s.ImportMappingTitle;
            mapHost.Controls.Add(_mapHost);
            mapHost.Controls.Add(_mapTitle);

            body.Controls.Add(gridHost);
            body.Controls.Add(spacer);
            body.Controls.Add(mapHost);

            // alt: hata özeti + düğmeler
            var bottom = new OndaPanel { Dock = DockStyle.Bottom, Height = 108 };
            var buttons = new OndaPanel { Dock = DockStyle.Bottom, Height = 44 };
            _import.Text = string.Format(CultureInfo.CurrentCulture, s.ImportButtonFormat, 0);
            _import.Size = new Size(190, 36);
            _cancel.Text = s.Cancel;
            _cancel.Size = new Size(110, 36);
            _import.Location = new Point(0, 4);
            _cancel.Location = new Point(0, 4);
            buttons.Controls.Add(_import);
            buttons.Controls.Add(_cancel);
            buttons.Resize += (_, _) =>
            {
                _import.Left = buttons.Width - _import.Width;
                _cancel.Left = _import.Left - _cancel.Width - 8;
            };
            _errors.Dock = DockStyle.Fill;
            bottom.Controls.Add(_errors);
            bottom.Controls.Add(buttons);

            // üst: dosya alanı + sayfa seçici
            _infoRow.Dock = DockStyle.Top; _infoRow.Height = 62;
            _sheet.Width = 240; _sheet.Location = new Point(0, 0); _sheet.Visible = false;
            _info.AutoSize = false; _info.TextAlign = ContentAlignment.MiddleRight;
            _infoRow.Controls.Add(_sheet);
            _infoRow.Controls.Add(_info);
            _infoRow.Resize += (_, _) => { _info.SetBounds(_sheet.Right + 12, 0, Math.Max(0, _infoRow.Width - _sheet.Right - 12), _infoRow.Height - 8); };

            var dropHost = new OndaPanel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(0, 0, 0, 10) };
            _drop.Dock = DockStyle.Fill;
            dropHost.Controls.Add(_drop);

            root.Controls.Add(body);
            root.Controls.Add(_infoRow);
            root.Controls.Add(dropHost);
            root.Controls.Add(bottom);
            Controls.Add(root);

            AcceptButton = _import;
            CancelButton = _cancel;
        }

        void Wire()
        {
            _drop.FilesChanged += (_, _) =>
            {
                var files = _drop.Files;
                if (files.Count > 0) LoadFile(files[files.Count - 1]);
            };
            _sheet.SelectedValueChanged += (_, _) =>
            {
                if (_building || _xlsx == null || _sheet.SelectedItem == null) return;
                int idx = _xlsx.SheetNames.ToList().IndexOf(_sheet.SelectedItem.ToString() ?? "");
                if (idx >= 0) ReadXlsxSheet(idx);
            };
            _import.Click += (_, _) =>
            {
                if (_result == null || _result.Items.Count == 0) return;
                DialogResult = DialogResult.OK;
                Close();
            };
        }

        // ---------------- Dosya ----------------

        /// <summary>Dosyayı okur, önizlemeyi ve eşleştirmeyi kurar. Okunamazsa hata gösterir ve false döner.</summary>
        public bool LoadFile(string path)
        {
            var s = OndaStrings.Current;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                _xlsx?.Dispose();
                _xlsx = null;
                _sheet.Visible = false;
                if (ext == ".xlsx")
                {
                    _xlsx = OndaXlsxReader.Open(path);
                    var names = _xlsx.SheetNames;
                    if (names.Count == 0) throw new InvalidDataException(s.ImportNoRows);
                    _building = true;
                    _sheet.Items.Clear();
                    foreach (var n in names) _sheet.Items.Add(n);
                    _sheet.SelectedItem = _sheet.Items[0];
                    _building = false;
                    _sheet.Visible = names.Count > 1;
                    ReadXlsxSheet(0);
                }
                else if (ext is ".csv" or ".txt" or ".tsv")
                {
                    SetTable(OndaCsv.ReadFile(path));
                }
                else
                {
                    ShowReadError(s.ImportUnsupported);
                    return false;
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Xml.XmlException or ArgumentException or NotSupportedException)
            {
                _building = false;
                ShowReadError(string.Format(CultureInfo.CurrentCulture, s.ImportReadFailedFormat, ex.Message));
                SetTable(null);
                return false;
            }
        }

        void ShowReadError(string message)
        {
            if (IsHandleCreated && Visible) OndaMessageBox.Error(this, message);
            else _errors.Text = message;
        }

        void ReadXlsxSheet(int index) => SetTable(_xlsx!.ReadSheet(index));

        /// <summary>Tabloyu yükler (testler ve kod ile kullanım için).</summary>
        public void SetTable(OndaTable? table)
        {
            _table = table;
            _building = true;
            try
            {
                BuildPreview();
                BuildMapping();
            }
            finally { _building = false; }
            Recompute();
        }

        // ---------------- Önizleme ve eşleştirme ----------------

        void BuildPreview()
        {
            var s = OndaStrings.Current;
            _grid.DataSource = null;
            _grid.Columns.Clear();
            _grid.FormatRules.Clear();
            if (_table == null)
            {
                _previewTitle.Text = "";
                _info.Text = "";
                return;
            }

            var dt = new DataTable();
            dt.Columns.Add("rowno", typeof(int));
            dt.Columns.Add("__err", typeof(bool));
            for (int c = 0; c < _table.ColumnCount; c++) dt.Columns.Add("c" + c, typeof(string));
            int n = Math.Min(PreviewRows, _table.Rows.Count);
            for (int r = 0; r < n; r++)
            {
                var row = dt.NewRow();
                row["rowno"] = r + 2;
                row["__err"] = false;
                for (int c = 0; c < _table.ColumnCount; c++) row["c" + c] = Display(_table.Rows[r][c]);
                dt.Rows.Add(row);
            }

            _grid.Columns.Add(new OndaGridColumn("rowno", "#", 56) { Align = HorizontalAlignment.Right, Sortable = false, Filterable = false });
            for (int c = 0; c < _table.ColumnCount; c++)
                _grid.Columns.Add(new OndaGridColumn("c" + c, _table.Headers[c], 150) { Sortable = false, Filterable = false });
            _grid.DataSource = dt;

            _previewTitle.Text = string.Format(CultureInfo.CurrentCulture, s.ImportPreviewFormat, n, _table.Rows.Count);
            _info.Text = string.Format(CultureInfo.CurrentCulture, s.ImportFileInfoFormat, _table.Rows.Count, _table.ColumnCount);
        }

        static string Display(object? v) => v switch
        {
            null => "",
            DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("d", CultureInfo.CurrentCulture) : d.ToString("g", CultureInfo.CurrentCulture),
            double x => x.ToString("0.############", CultureInfo.CurrentCulture),
            bool b => b ? "✓" : "✗",
            _ => OndaTable.CellText(v),
        };

        void BuildMapping()
        {
            foreach (var c in _combos) c.Dispose();
            _combos.Clear();
            _mapHost.Controls.Clear();
            _mapping.Clear();
            if (_table == null) return;

            var auto = _mapper.AutoMap(_table.Headers);
            int y = 0, w = Math.Max(160, _mapHost.ClientSize.Width - 8);
            for (int i = 0; i < _table.ColumnCount; i++)
            {
                int col = i;
                var combo = new OndaComboBox { Label = _table.Headers[i], Compact = true, Location = new Point(0, y), Width = w, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                foreach (var t in _targets) combo.Items.Add(t);
                var pick = auto[i] == null ? _skip : _targets.FirstOrDefault(t => t.Name == auto[i]) ?? _skip;
                combo.SelectedItem = pick;
                _mapping.Add(pick.Name);
                combo.SelectedValueChanged += (_, _) => OnTargetChanged(col, combo);
                _mapHost.Controls.Add(combo);
                _combos.Add(combo);
                y += combo.Height + 6;
            }
        }

        void OnTargetChanged(int col, OndaComboBox combo)
        {
            if (_building) return;
            var t = combo.SelectedItem as Target ?? _skip;
            _mapping[col] = t.Name;
            if (t.Name != null)
            {
                // aynı özellik tek sütuna bağlanır: öncekini atla yap
                _building = true;
                for (int j = 0; j < _mapping.Count; j++)
                    if (j != col && _mapping[j] == t.Name) { _mapping[j] = null; _combos[j].SelectedItem = _skip; }
                _building = false;
            }
            Recompute();
        }

        /// <summary>Tüm tabloyu geçerli eşleştirmeyle çevirir; önizleme renklerini, özeti ve düğmeyi günceller.</summary>
        void Recompute()
        {
            var s = OndaStrings.Current;
            if (_table == null) { _result = null; UpdateSummary(); return; }
            _result = _mapper.Map(_table, _mapping);

            var bad = _result.ErrorRows;
            if (_grid.DataSource is DataTable dt)
                for (int r = 0; r < dt.Rows.Count; r++) dt.Rows[r]["__err"] = bad.Contains(r + 2);

            _grid.FormatRules.Clear();
            _grid.FormatRules.Add(OndaFormatRule.Row(x => x is DataRowView v && v["__err"] is true, OndaFormatTone.Danger));
            for (int c = 0; c < _mapping.Count && c + 1 < _grid.Columns.Count; c++)
                if (_mapping[c] == null)
                    _grid.FormatRules.Add(OndaFormatRule.Where(_grid.Columns[c + 1], _ => true, OndaFormatTone.Muted));
            _grid.Invalidate();
            UpdateSummary();
        }

        void UpdateSummary()
        {
            var s = OndaStrings.Current;
            int ok = _result?.Items.Count ?? 0;
            _import.Text = string.Format(CultureInfo.CurrentCulture, s.ImportButtonFormat, ok);
            _import.Enabled = ok > 0;
            if (_table != null && _table.Rows.Count == 0) { _errors.Text = s.ImportNoRows; return; }
            if (_result == null) { if (_table == null && _errors.Text.Length == 0) _errors.Text = ""; return; }

            var errs = _result.Errors;
            if (errs.Count == 0) { _errors.Text = ""; return; }
            var lines = new List<string> { string.Format(CultureInfo.CurrentCulture, s.ImportErrorSummaryFormat, _result.ErrorRows.Count) };
            for (int i = 0; i < Math.Min(2, errs.Count); i++) lines.Add(errs[i].ToString());
            if (errs.Count > 2) lines.Add("…");
            _errors.Text = string.Join("\n", lines);
        }
    }
}
