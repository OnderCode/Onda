using System.ComponentModel;

namespace Onda;

/// <summary>
/// Hazır kayıt düzenleme penceresi: alanlar nesne özelliklerine <c>Bind</c> ile bağlanır,
/// değişiklik takip edilir, Kaydet'te doğrulanır ve değerler nesneye yazılır.
/// Nesneye yalnız Kaydet'te yazılır; Vazgeç'te dokunulmaz.
/// <code>
/// OndaEditForm&lt;Product&gt;.Edit(this, p, "Ürün", f =>
/// {
///     f.AddRow(f.Bind(new OndaTextBox { Label = "Ad", Required = true }, x => x.Name, (x, v) => x.Name = v ?? ""));
/// });
/// </code>
/// </summary>
public class OndaEditForm<T> : OndaForm, IOndaTrailRecord where T : class
{
    int M => Dpi(28);
    int ButtonH => Dpi(36);
    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);

    /// <summary>Bağlı bir alan: değeri nesneden yükler, nesneye yazar, ilk değerinden farkını bilir.</summary>
    sealed class Field(Control control, Action<T> load, Action<T> apply, Func<object?> current)
    {
        public Control Control { get; } = control;
        public object? Original { get; private set; }
        public void Load(T item) { load(item); Original = current(); }
        public void Apply(T item) => apply(item);
        public bool IsDirty => !Equals(Original, current());
    }

    readonly List<Field> _fields = new();
    readonly List<Control[]> _rows = new();
    readonly OndaCard _card = new();
    readonly OndaButton _cancel = new() { Action = OndaAction.Cancel };
    readonly OndaButton _save = new() { Action = OndaAction.Save, Shortcut = Keys.Control | Keys.S };
    string _title = "";
    bool _autoHeight = true, _closing, _enableUndo = true;
    readonly OndaUndoStack _undoStack = new();
    OndaUndoSession? _undo;

    /// <summary>Düzenlenen nesne. Alanlar Kaydet'e kadar buna yazılmaz.</summary>
    public T Item { get; }

    /// <summary>Yeni kayıt mı (başlık/metinler için; mantığı değiştirmez).</summary>
    public bool IsNew { get; }

    /// <summary>Kaydedilmemiş değişiklik uyarısının metni.</summary>
    [Category("Onda"), DefaultValue("Kaydedilmemiş değişiklikler var. Çıkılsın mı?")]
    public string UnsavedMessage { get => _unsaved ?? OndaStrings.Current.UnsavedChanges; set => _unsaved = value; }
    string? _unsaved;

    /// <summary>Kaydet işleminden önce (doğrulama geçtikten sonra) gelir; <see cref="CancelEventArgs.Cancel"/> ile durdurulabilir.</summary>
    public event CancelEventHandler? Saving;

    public OndaEditForm(T item, bool isNew = false)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        IsNew = isNew;
        ShowMinimizeButton = ShowMaximizeButton = false;
        Resizable = false;
        CloseOnEscape = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(Dpi(580), Dpi(260));
        _cancel.Width = Dpi(120); _save.Width = Dpi(150);
        TitleIcon = "";

        Controls.AddRange(new Control[] { _card, _cancel, _save });
        _undo = OndaUndo.Attach(this, _undoStack);
        _save.Click += (_, _) => SaveClicked();
        _cancel.Click += (_, _) => Close();
        Resize += (_, _) => DoLayout();
        DoLayout();
    }

    // ---------------- Başlık ve durum ----------------

    /// <summary>Pencere başlığı. Değişiklik varsa sonuna "•" eklenir.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Title
    {
        get => _title;
        set { _title = value ?? ""; RefreshTitle(); }
    }

    /// <summary>Alanlardan biri ilk değerinden farklıysa true.</summary>
    public bool IsDirty => _fields.Any(f => f.IsDirty);

    /// <summary>Satırlara göre yüksekliği içeriğe uydurur (varsayılan açık).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AutoHeight { get => _autoHeight; set { _autoHeight = value; FitHeight(); } }

    /// <summary>
    /// Formun kendi geri al / yinele yığını açık mı (varsayılan açık): alan değişiklikleri kaydedilir,
    /// Ctrl+Z / Ctrl+Y formun her yerinde çalışır. Kapatınca geçmiş silinir.
    /// </summary>
    [Category("Onda"), DefaultValue(true)]
    public bool EnableUndo
    {
        get => _enableUndo;
        set
        {
            if (_enableUndo == value) return;
            _enableUndo = value;
            if (value) _undo = OndaUndo.Attach(this, _undoStack);
            else { _undo?.Dispose(); _undo = null; _undoStack.Clear(); }
        }
    }

    /// <summary>Formun geri al / yinele yığını (düğmeleri <see cref="OndaUndo.BindButtons(OndaButton, OndaButton, OndaUndoStack)"/> ile bağlayabilirsiniz).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaUndoStack UndoStack => _undoStack;

    /// <summary>Alt çubuktaki Kaydet düğmesi (metin/kısayol ayarı için).</summary>
    public OndaButton SaveButton => _save;

    /// <summary>Alt çubuktaki Vazgeç düğmesi.</summary>
    public OndaButton DiscardButton => _cancel;

    void RefreshTitle() => Text = IsDirty ? _title + "  •" : _title;

    // ---------------- Bağlama ----------------

    /// <summary>Yazı kutusunu metin özelliğine bağlar; değer <see cref="OndaTextBox.CleanText"/> olarak yazılır.</summary>
    public OndaTextBox Bind(OndaTextBox box, Func<T, string?> get, Action<T, string?> set)
    {
        Register(new Field(box, it => box.Text = get(it) ?? "", it => set(it, box.CleanText), () => box.Text));
        box.TextChanged += (_, _) => RefreshTitle();
        return box;
    }

    /// <summary>Sayısal yazı kutusunu (Money/Decimal/Integer) decimal? özelliğine bağlar; boş/geçersiz metin null olur.</summary>
    public OndaTextBox Bind(OndaTextBox box, Func<T, decimal?> get, Action<T, decimal?> set)
    {
        Register(new Field(box, it => box.Number = get(it), it => set(it, box.Number), () => box.Number));
        box.TextChanged += (_, _) => RefreshTitle();
        return box;
    }

    /// <summary>Tarih seçiciyi DateTime? özelliğine bağlar.</summary>
    public OndaDatePicker Bind(OndaDatePicker picker, Func<T, DateTime?> get, Action<T, DateTime?> set)
    {
        Register(new Field(picker, it => picker.Value = get(it), it => set(it, picker.Value), () => picker.Value));
        picker.ValueChanged += (_, _) => RefreshTitle();
        return picker;
    }

    /// <summary>OndaCheckBox / OndaSwitch / OndaRadio'yu bool özelliğine bağlar.</summary>
    public TCheck Bind<TCheck>(TCheck box, Func<T, bool> get, Action<T, bool> set) where TCheck : OndaCheckableControl
    {
        Register(new Field(box, it => box.Checked = get(it), it => set(it, box.Checked), () => box.Checked));
        box.CheckedChanged += (_, _) => RefreshTitle();
        return box;
    }

    /// <summary>OndaLookup / OndaComboBox'ı seçili nesneye bağlar (SelectedItem).</summary>
    public TLookup Bind<TLookup, TValue>(TLookup box, Func<T, TValue?> get, Action<T, TValue?> set)
        where TLookup : OndaLookup where TValue : class
    {
        Register(new Field(box, it => box.SelectedItem = get(it), it => set(it, box.SelectedItem as TValue), () => box.SelectedItem));
        box.SelectedValueChanged += (_, _) => RefreshTitle();
        return box;
    }

    void Register(Field f)
    {
        _fields.Add(f);
        using (_undo?.Suppress()) f.Load(Item);
        RefreshTitle();
    }

    /// <summary>Bütün bağlı alanları nesnenin güncel değerlerinden yeniden yükler ve "değişti" durumunu sıfırlar.</summary>
    public void Reload()
    {
        using (_undo?.Suppress()) foreach (var f in _fields) f.Load(Item);
        _undoStack.Clear();
        _undoStack.MarkSaved();
        RefreshTitle();
    }

    // ---------------- Düzen ----------------

    /// <summary>Kontrolleri bir satıra eşit genişlikte yerleştirir; ilk çağrıda forma eklenir.</summary>
    public void AddRow(params Control[] controls)
    {
        if (controls.Length == 0) return;
        _rows.Add(controls);
        foreach (var c in controls) if (c.Parent != _card) _card.Controls.Add(c);
        DoLayout();
        FitHeight();
    }

    int LayoutRows()
    {
        int inner = _card.Width - Dpi(36), y = _card.ContentTop;
        foreach (var row in _rows)
        {
            int cw = (inner - Dpi(14) * (row.Length - 1)) / row.Length, x = Dpi(18), rowH = 0;
            foreach (var c in row)
            {
                c.SetBounds(x, y, cw, c.Height);
                x += cw + Dpi(14);
                rowH = Math.Max(rowH, c.Height);
            }
            y += rowH + Dpi(8);
        }
        return y + Dpi(8);
    }

    void FitHeight()
    {
        if (!_autoHeight || _rows.Count == 0) return;
        int top = CaptionPx + Dpi(18);
        int need = top + LayoutRows() + Dpi(18) + ButtonH + Dpi(22);
        int max = Screen.PrimaryScreen?.WorkingArea.Height ?? 900;
        ClientSize = new Size(ClientSize.Width, Math.Min(need, max));
    }

    void DoLayout()
    {
        int top = CaptionPx + Dpi(18);
        int bottom = ClientSize.Height - ButtonH - Dpi(22);
        _card.SetBounds(M, top, Math.Max(0, ClientSize.Width - M * 2), Math.Max(0, bottom - Dpi(18) - top));
        LayoutRows();
        int x = ClientSize.Width - M, y = ClientSize.Height - ButtonH - Dpi(22);
        _save.Location = new Point(x -= _save.Width, y);
        _cancel.Location = new Point(x - Dpi(10) - _cancel.Width, y);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) { _undo?.Dispose(); _undo = null; }
        base.Dispose(disposing);
    }

    object? IOndaTrailRecord.Record => Item;
    bool IOndaTrailRecord.IsNewRecord => IsNew;

    /// <inheritdoc />
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        TrailEngine.EditClosed(this, saved: DialogResult == DialogResult.OK);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        foreach (var f in _fields)
            if (f.Control is OndaInputBase input && !input.ReadOnly) { input.FocusInput(); break; }
    }

    // ---------------- Kaydet / Vazgeç ----------------

    void SaveClicked()
    {
        if (!OndaValidate.All(this))
        {
            OndaToast.Error(OndaStrings.Current.FixInvalidFields, OndaStrings.Current.SaveFailed);
            return;
        }
        TrySave();
    }

    /// <summary>Doğrular, <see cref="Saving"/> olayını çağırır, değerleri nesneye yazar ve pencereyi OK ile kapatır.</summary>
    internal bool TrySave()
    {
        if (!OndaValidate.All(this)) return false;
        var args = new CancelEventArgs();
        Saving?.Invoke(this, args);
        if (args.Cancel) return false;
        foreach (var f in _fields) f.Apply(Item);
        _undoStack.MarkSaved();
        _closing = true;
        DialogResult = DialogResult.OK;
        return true;
    }

    /// <summary>Kaydedilmemiş değişiklik varken çıkış onayı; testlerde ezilebilir.</summary>
    protected virtual bool ConfirmDiscard() =>
        OndaMessageBox.Ask(this, UnsavedMessage, OndaStrings.Current.Confirm);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_closing && DialogResult != DialogResult.OK && IsDirty && !ConfirmDiscard())
        {
            e.Cancel = true;
            DialogResult = DialogResult.None;
            return;
        }
        base.OnFormClosing(e);
    }

    // ---------------- Kolay kullanım ----------------

    /// <summary>
    /// Pencereyi kurup modal gösterir; Kaydet'e basıldıysa true. <paramref name="build"/> içinde Bind/AddRow çağrılır.
    /// </summary>
    public static bool Edit(IWin32Window? owner, T item, string title, Action<OndaEditForm<T>> build, bool isNew = false)
    {
        using var f = new OndaEditForm<T>(item, isNew) { Title = title };
        build(f);
        return f.ShowDialog(owner) == DialogResult.OK;
    }
}
