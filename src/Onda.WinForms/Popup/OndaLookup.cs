using System.Collections;
using System.ComponentModel;
using System.Data;
using System.Globalization;

namespace Onda;

/// <summary>
/// Aramalı, çok kolonlu açılır seçim kutusu. Yazdıkça bütün kolonlarda arar,
/// ok tuşları ve Enter ile seçilir. DataSource: List&lt;T&gt;, DataTable, dizi…
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedValueChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaLookup))]
public class OndaLookup : OndaDropDownBase
{
    protected readonly OndaGrid Grid = new()
    {
        ShowFilterRow = false, ShowFooter = false, ShowBorder = false, HoverSelect = true,
        AutoSelectFirst = true, TabStop = false, RowHeight = 34, HeaderHeight = 32, Striped = false,
    };

    object? _source, _selected;
    bool _syncing;

    /// <summary>Seçili kayıt değişince.</summary>
    public event EventHandler? SelectedValueChanged;
    /// <summary>Seçili kayıt değişince (<c>DataBindings.Add("SelectedItem", ...)</c> için <see cref="SelectedItem"/> özelliğinin değişim olayı).</summary>
    public event EventHandler? SelectedItemChanged;

    private protected override string DefaultPlaceholder => OndaStrings.Current.LookupPlaceholder;


    public OndaLookup()
    {
        Grid.AutoGenerateColumns = false;
        Grid.RowActivated += (_, e) => { Commit(e.Item); MoveNext(); };
        Grid.ViewChanged += (_, _) => RefreshPopupBounds();
        Placeholder = OndaStrings.Current.LookupPlaceholder;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Seçilecek kayıtların kaynağı (liste, <c>DataTable</c> vb.).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? DataSource
    {
        get => _source;
        set { _source = value; if (_searchProvider == null) Grid.DataSource = value; SyncText(); }
    }

    /// <summary>Kutuda görünecek özellik. Boşsa nesnenin ToString() değeri.</summary>
    [Category("Onda"), DefaultValue("")] public string DisplayMember { get; set; } = "";
    /// <summary>SelectedValue'nun okunacağı özellik (örn. Id).</summary>
    [Category("Onda"), DefaultValue("")] public string ValueMember { get; set; } = "";
    /// <summary>Listede en fazla kaç satır görünsün.</summary>
    [Category("Onda"), DefaultValue(8)] public int MaxVisibleRows { get; set; } = 8;
    /// <summary>Liste genişliği (0: otomatik).</summary>
    [Category("Onda"), DefaultValue(0)] public int PopupWidth { get; set; }

    /// <summary>Listede gösterilecek kolonlar. Boşsa yalnızca DisplayMember gösterilir.</summary>
    [Browsable(false)] public List<OndaGridColumn> Columns => Grid.Columns;

    /// <summary>Seçili kayıt; seçim yoksa null. Değişince <see cref="SelectedValueChanged"/> oluşur.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => _selected;
        set
        {
            if (Equals(_selected, value)) { SyncText(); return; }
            _selected = value;
            SyncText();
            SetError(null);
            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
            SelectedItemChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Seçili kaydın <see cref="ValueMember"/> değeri (boşsa kaydın kendisi); atanınca eşleşen kayıt seçilir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue
    {
        get => _selected == null ? null : ValueMember.Length == 0 ? _selected : Read(_selected, ValueMember);
        set => SelectedItem = value == null ? null : SourceItems().FirstOrDefault(it => Equals(ValueMember.Length == 0 ? it : Read(it, ValueMember), value));
    }

    // ---------------- Uzaktan arama ----------------

    CancellationTokenSource? _searchCts;
    List<object>? _remote;

    /// <summary>
    /// Uzaktan arama: dolu olduğunda yazdıkça (<see cref="SearchDelay"/> kadar bekleyip) sağlayıcı çağrılır, önceki arama iptal edilir,
    /// dönen kayıtlar listede gösterilir; beklerken listede "Aranıyor…" yazar. null ise yerel süzme (<see cref="DataSource"/>) çalışır.
    /// Sağlayıcı sonuçları kendisi süzer; grid bir daha süzmez. Sağlayıcıdaki hata listeyi boşaltır.
    /// </summary>
    /// <example>
    /// <code>
    /// lookup.SearchProvider = (metin, ct) =&gt; servis.MusteriAraAsync(metin, ct);
    /// </code>
    /// </example>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string, CancellationToken, Task<IEnumerable>>? SearchProvider
    {
        get => _searchProvider;
        set
        {
            if (_searchProvider == value) return;
            CancelSearch();
            _searchProvider = value;
            _remote = null;
            Grid.EmptyText = "";
            Grid.DataSource = value == null ? _source : Array.Empty<object>();
        }
    }
    Func<string, CancellationToken, Task<IEnumerable>>? _searchProvider;

    /// <summary>Yazmayı bırakınca sağlayıcıyı çağırmadan önce beklenen süre (ms).</summary>
    [Category("Onda"), DefaultValue(300)] public int SearchDelay { get; set; } = 300;
    /// <summary>Sağlayıcının çağrılması için yazılması gereken en az karakter sayısı.</summary>
    [Category("Onda"), DefaultValue(1)] public int MinSearchLength { get; set; } = 1;

    void CancelSearch()
    {
        var c = _searchCts;
        _searchCts = null;
        if (c == null) return;
        try { c.Cancel(); } catch (ObjectDisposedException) { }
    }

    /// <summary>Aramayı sıraya koyar; öncekini iptal eder (son çağrı kazanır). Test için de açık.</summary>
    internal void QueueSearch(string text)
    {
        var provider = _searchProvider;
        if (provider == null) return;
        CancelSearch();
        text ??= "";
        if (text.Trim().Length < MinSearchLength) { ShowResults(null); return; }
        var cts = _searchCts = new CancellationTokenSource();
        ShowSearching();
        _ = RunSearchAsync(provider, text, cts);
    }

    async Task RunSearchAsync(Func<string, CancellationToken, Task<IEnumerable>> provider, string text, CancellationTokenSource cts)
    {
        var token = cts.Token;
        try
        {
            if (SearchDelay > 0) await Task.Delay(SearchDelay, token);
            var found = await provider(text, token);
            await OnUi(() => { if (!token.IsCancellationRequested && !IsDisposed) ShowResults(found); });
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) await OnUi(() => { if (!token.IsCancellationRequested && !IsDisposed) ShowResults(null); });
        }
        finally
        {
            if (ReferenceEquals(_searchCts, cts)) _searchCts = null;
            cts.Dispose();
        }
    }

    void ShowSearching()
    {
        _remote = new List<object>();
        Grid.EmptyText = OndaStrings.Current.Searching;
        Grid.DataSource = _remote;
        RefreshPopupBounds();
    }

    void ShowResults(IEnumerable? found)
    {
        _remote = found?.Cast<object>().ToList() ?? new List<object>();
        Grid.EmptyText = "";
        Grid.DataSource = _remote;
        RefreshPopupBounds();
    }

    Task OnUi(Action a)
    {
        if (!IsHandleCreated || !InvokeRequired) { a(); return Task.CompletedTask; }
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try { BeginInvoke(new Action(() => { try { a(); tcs.TrySetResult(true); } catch (Exception ex) { tcs.TrySetException(ex); } })); }
        catch (InvalidOperationException) { tcs.TrySetResult(true); }
        return tcs.Task;
    }

    /// <summary>Test: sağlayıcı sonucunun gösterildiği kayıtlar.</summary>
    internal IReadOnlyList<object> RemoteItems => (IReadOnlyList<object>?)_remote ?? Array.Empty<object>();
    /// <summary>Test: listenin beklerken gösterdiği yazı.</summary>
    internal string ListEmptyText => Grid.EmptyText;

    protected override void Dispose(bool disposing)
    {
        if (disposing) CancelSearch();
        base.Dispose(disposing);
    }

    // ---------------- Yardımcılar ----------------

    protected IEnumerable<object> SourceItems()
    {
        if (_searchProvider != null) return _remote ?? Enumerable.Empty<object>();
        IEnumerable? list = _source switch
        {
            DataTable dt => dt.DefaultView,
            IListSource ls => ls.GetList(),
            string => null,
            IEnumerable e => e,
            _ => null,
        };
        return list?.Cast<object>() ?? Enumerable.Empty<object>();
    }

    static object? Read(object item, string member)
        => TypeDescriptor.GetProperties(item).Find(member, true)?.GetValue(item);

    /// <summary>Kaydın kutuda görünecek metnini döndürür (<see cref="DisplayMember"/>, boşsa ToString).</summary>
    public string DisplayOf(object? item)
    {
        if (item == null) return "";
        if (DisplayMember.Length == 0) return Convert.ToString(item, CultureInfo.CurrentCulture) ?? "";
        return Convert.ToString(Read(item, DisplayMember), CultureInfo.CurrentCulture) ?? "";
    }

    void SyncText()
    {
        _syncing = true;
        Text = DisplayOf(_selected);
        _syncing = false;
        Invalidate();
    }

    void Commit(object? item)
    {
        SelectedItem = item;
        ClosePopup();
        Input.SelectAll();
    }

    // ---------------- Açılır liste ----------------

    protected override Control CreatePopupContent() => Grid;

    protected override void OnPopupOpening()
    {
        Grid.RightToLeft = RightToLeft; // açılır liste sahibinin yönünü izler
        if (Grid.Columns.Count == 0 && DisplayMember.Length > 0)
            Grid.Columns.Add(new OndaGridColumn(DisplayMember, DisplayMember, Math.Max(OndaDpi.Unscale(Width, DeviceDpi), 200)));
        Grid.AutoGenerateColumns = Grid.Columns.Count == 0;
        Grid.ShowHeader = Grid.Columns.Count > 1;
        Grid.RefreshData();
        bool showAll = Text == DisplayOf(_selected);
        Grid.SearchText = showAll || _searchProvider != null ? "" : Text;
        Grid.SelectedItem = _selected;
        if (Grid.SelectedIndex < 0 && Grid.RowCount > 0) Grid.SelectedIndex = 0;
        Grid.EnsureVisible(Grid.SelectedIndex);
    }

    protected override Size PopupSize
    {
        get
        {
            // Sütun genişlikleri mantıksal; açılır pencere sahibinin DPI'ına göre ölçeklenir
            int cols = Dpi(Grid.Columns.Where(c => c.Visible).Sum(c => c.Width) + 16);
            int w = Math.Max(PopupWidth > 0 ? Dpi(PopupWidth) : Width, Grid.Columns.Count > 1 ? cols : Width);
            if (Grid.Columns.Count == 1) Grid.Columns[0].Width = OndaDpi.Unscale(w, DeviceDpi) - 16; // tek kolon: tam genişlik
            int h = Grid.RowCount == 0 ? Dpi(130) : Grid.PreferredHeightFor(MaxVisibleRows, DeviceDpi) + Dpi(4);
            return new Size(w, h + Dpi(2));
        }
    }

    protected override void OnInputTextChanged()
    {
        if (_syncing || !Input.Focused) return;
        if (!IsOpen) OpenPopup();
        if (_searchProvider != null) QueueSearch(Text); else Grid.SearchText = Text;
    }

    protected override bool OnPopupKey(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Down: Grid.MoveSelection(1); return true;
            case Keys.Up: Grid.MoveSelection(-1); return true;
            case Keys.PageDown: Grid.MoveSelection(MaxVisibleRows - 1); return true;
            case Keys.PageUp: Grid.MoveSelection(-(MaxVisibleRows - 1)); return true;
            case Keys.Enter:
                if (Grid.SelectedItem is { } it) Commit(it); else ClosePopup();
                if (EnterMovesNext) MoveNext();
                return true;
            default: return false;
        }
    }

    protected override void OnInputMouseWheel(MouseEventArgs e)
    {
        if (IsOpen) Grid.ScrollRows(e.Delta > 0 ? -3 : 3);
    }

    protected override void OnInputLeave()
    {
        // yazılan metin seçimle uyuşmuyorsa: tam eşleşeni seç, yoksa eski seçime dön
        string t = Text.Trim();
        if (t.Length == 0) SelectedItem = null;
        else if (t != DisplayOf(_selected))
        {
            var exact = SourceItems().FirstOrDefault(it => string.Equals(DisplayOf(it), t, StringComparison.CurrentCultureIgnoreCase));
            if (exact == null && IsOpen) exact = Grid.SelectedItem; // Tab ile çıkınca vurgulu satırı al
            if (exact != null) SelectedItem = exact; else SyncText();
        }
        base.OnInputLeave();
    }

    protected override bool IsEmpty => _selected == null;

    public override void Clear() { CancelSearch(); SelectedItem = null; base.Clear(); }
}

/// <summary>
/// Yazılamayan, sadece seçilen açılır liste. Items'a eleman ekleyin
/// veya DataSource verin. Harfe basınca o harfle başlayan elemana atlar.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaComboBox))]
public class OndaComboBox : OndaLookup
{
    private protected override string DefaultPlaceholder => OndaStrings.Current.SelectPlaceholder;

    public OndaComboBox()
    {
        ReadOnly = true;
        Placeholder = OndaStrings.Current.SelectPlaceholder;
        DataSource = Items;
        Input.Cursor = Cursors.Hand;
        Input.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) TogglePopup(); };
    }

    /// <summary>Açılır listede gösterilen öğeler.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<object> Items { get; } = new();

    protected override bool LooksEditableWhenReadOnly => true;
    protected override void OnInputEnter() { if (IsHandleCreated) BeginInvoke(() => Input.SelectionLength = 0); }
    protected override void OnBoxClick() { base.OnBoxClick(); TogglePopup(); }

    protected override void OnInputKeyPress(KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar)) return;
        var match = SourceItems().FirstOrDefault(it => DisplayOf(it).StartsWith(e.KeyChar.ToString(), StringComparison.CurrentCultureIgnoreCase));
        if (match != null) { SelectedItem = match; if (IsOpen) Grid.SelectedItem = match; }
        e.Handled = true;
    }
}
