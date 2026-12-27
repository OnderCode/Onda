using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Forms.Automation;

namespace Onda;

/// <summary>
/// Tabloda Boşluk tuşuna basılı tutunca seçili kaydı kart olarak gösterir, bırakınca kapatır; form açmadan bakmak içindir.
/// Kısa basış kartı açık bırakır. Kart açıkken ok tuşları kayıtlar arasında gezdirir, Enter kaydı açar, Esc kartı kapatır.
/// Boşluk'un başka işi olduğu hücrede (düzenlenebilir onay kutusu) Shift+Boşluk kullanılır.
/// </summary>
/// <example>
/// <code>
/// var peek = new OndaPeek(grid);                       // kart tablonun kolonlarından kurulur
/// peek.Card&lt;Siparis&gt;(s => s.Musteri)                   // ya da kendi kartınız
///     .Badge(s => s.Gecikti ? "Gecikmiş" : null, OndaFormatTone.Danger)
///     .Line("Bakiye", s => s.Bakiye)
///     .LineAsync("Son sipariş", (s, ct) => SonSiparisAsync(s.MusteriId, ct));
/// peek.OpenRequested += (s, e) => SiparisAc(e.Item);
/// </code>
/// </example>
[ToolboxItem(true), DefaultEvent("OpenRequested")]
public sealed partial class OndaPeek : Component, IOndaGridPeek
{
    /// <summary>Bundan uzun basış "basılı tutma" sayılır: bırakınca kart kapanır.</summary>
    internal const int HoldMs = 250;
    /// <summary>Hızlı gezinirken sonradan gelen satırlar için bekleme.</summary>
    internal const int SettleMs = 140;
    const int OpenMs = 170, MoveMs = 130, CloseMs = 90;
    /// <summary>Kolonlardan kurulan kartın en çok satırı.</summary>
    internal const int MaxAutoLines = 12;

    sealed class ItemComparer : IEqualityComparer<object>
    {
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
    }

    static readonly Stopwatch Watch = Stopwatch.StartNew();
    static readonly object PendingItem = new();

    OndaGrid? _grid;
    Form? _form;
    OndaPeekCard? _card;
    bool _enabled = true, _open, _held, _keyDown;
    int _cardWidth = 340;
    long _downAt;
    object? _item;
    PeekContent? _content;
    CancellationTokenSource? _cts;
    readonly Dictionary<object, string?[]> _loaded = new(new ItemComparer()); // kart açıkken gelen değerler: geri dönünce yeniden istenmez
    System.Windows.Forms.Timer? _settle, _anim;

    /// <summary>Kartı oluşturur; <see cref="Grid"/> verin.</summary>
    public OndaPeek() { }

    /// <summary>Kartı tabloya bağlar.</summary>
    public OndaPeek(OndaGrid grid) { Grid = grid ?? throw new ArgumentNullException(nameof(grid)); }

    /// <summary>Tasarımcı için: bileşeni forma ekler, form kapanınca birlikte kapanır.</summary>
    public OndaPeek(IContainer container) { (container ?? throw new ArgumentNullException(nameof(container))).Add(this); }

    /// <summary>Test: saat (ms).</summary>
    internal Func<long> Clock = () => Watch.ElapsedMilliseconds;
    /// <summary>Test: pencere açılmaz.</summary>
    internal bool Headless;
    internal PeekContent? Content => _content;
    internal object? Item => _item == PendingItem ? null : _item;
    internal bool IsHeld => _open && _held;

    // ---------------- Özellikler ----------------

    /// <summary>Kartın bağlı olduğu tablo. Bir tabloya aynı anda tek kart bağlanır; sonuncusu geçerlidir.</summary>
    [Category("Onda"), DefaultValue(null)]
    public OndaGrid? Grid
    {
        get => _grid;
        set
        {
            if (_grid == value) return;
            Close();
            if (_grid != null)
            {
                _grid.KeyUp -= GridKeyUp; _grid.LostFocus -= GridLeft; _grid.VisibleChanged -= GridLeft; _grid.EnabledChanged -= GridLeft;
                _grid.SelectionChanged -= GridSelectionChanged; _grid.CellValueChanged -= GridCellChanged; _grid.HandleDestroyed -= GridGone; _grid.Disposed -= GridDisposed;
                _grid.DetachPeek(this);
            }
            _grid = value;
            if (_grid != null)
            {
                _grid.KeyUp += GridKeyUp; _grid.LostFocus += GridLeft; _grid.VisibleChanged += GridLeft; _grid.EnabledChanged += GridLeft;
                _grid.SelectionChanged += GridSelectionChanged; _grid.CellValueChanged += GridCellChanged; _grid.HandleDestroyed += GridGone; _grid.Disposed += GridDisposed;
                _grid.AttachPeek(this);
            }
        }
    }

    /// <summary>Kapalıysa Boşluk kart açmaz.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool Enabled
    {
        get => _enabled;
        set { _enabled = value; if (!value) Close(); }
    }

    /// <summary>Kartın genişliği (mantıksal piksel, 220 ile 720 arası).</summary>
    [Category("Onda"), DefaultValue(340)]
    public int CardWidth
    {
        get => _cardWidth;
        set
        {
            value = MathX.Clamp(value, 220, 720);
            if (_cardWidth == value) return;
            _cardWidth = value;
            Redraw();
        }
    }

    /// <summary>Kart açık mı.</summary>
    [Browsable(false)]
    public bool IsOpen => _open;

    /// <summary>
    /// Kart açıkken Enter'a basıldı: kaydın tamamını açın. Dinleyen yoksa Enter, tabloda her zamanki işini yapar.
    /// </summary>
    public event EventHandler<OndaRowEventArgs>? OpenRequested;

    /// <summary>
    /// Kartın içeriğini tanımlar; dönen nesneye satırlar eklenir. Yeniden çağrılırsa önceki tanımın yerine geçer.
    /// Tablodaki satır <typeparamref name="T"/> türünde değilse kart kolonlardan kurulur.
    /// </summary>
    /// <param name="title">Kartın başlığı.</param>
    public OndaPeekCard<T> Card<T>(Func<T, string?> title)
    {
        var c = new OndaPeekCard<T>(title ?? throw new ArgumentNullException(nameof(title)), CardChanged);
        _card = c;
        CardChanged();
        return c;
    }

    // ---------------- Açma ve kapama ----------------

    /// <summary>Seçili kaydın kartını açar ve açık bırakır. Seçili kayıt yoksa bir şey yapmaz.</summary>
    public void Show()
    {
        if (_open) { _held = false; Redraw(); return; }
        Open(held: false);
    }

    /// <summary>Kartı kapatır ve bekleyen istekleri iptal eder.</summary>
    public void Close()
    {
        if (!_open) return;
        _open = _held = false;
        CancelLoads();
        _settle?.Stop();
        _loaded.Clear();
        _item = null;
        _content = null;
        if (_form != null) { _form.Deactivate -= FormLeft; _form.LocationChanged -= FormMoved; _form = null; }
        HideWindow();
    }

    bool Open(bool held)
    {
        if (!_enabled || _grid is not { IsDisposed: false, Enabled: true } g) return false;
        if (CurrentItem() is not { } item) return false;
        _open = true;
        _held = held;
        _form = g.FindForm();
        if (_form != null) { _form.Deactivate += FormLeft; _form.LocationChanged += FormMoved; }
        OndaTooltip.Hide();
        SetItem(item, settleNow: true);
        return true;
    }

    // Seçili kayıt; sunucu kipinde satır henüz gelmediyse PendingItem, grup satırında null.
    object? CurrentItem()
    {
        var g = _grid!;
        if (g.SelectedItem is { } it) return it;
        return g.IsServerMode && g.SelectedIndex >= 0 && !g.SelectedGroup ? PendingItem : null;
    }

    void SetItem(object? item, bool settleNow)
    {
        CancelLoads();
        _settle?.Stop();
        _item = item;
        if (item == null) { _content = null; HideWindow(); return; } // grup satırı: gezinme sürerken kart gizlenir
        _content = BuildContent(item);
        ShowContent(moved: true);
        if (settleNow) { Settle(); return; }
        if (_settle == null) { _settle = new System.Windows.Forms.Timer { Interval = SettleMs }; _settle.Tick += (_, _) => Settle(); }
        _settle.Start();
    }

    // ---------------- İçerik ----------------

    PeekContent BuildContent(object item)
    {
        if (item == PendingItem) return new PeekContent { Pending = true };
        PeekContent c;
        if (_card != null && _card.Accepts(item))
        {
            c = _card.Build(item);
            if (_grid!.IsRewound) c.Note = OndaStrings.Current.PeekTodayNote;
        }
        else c = FromColumns(_grid!, item);
        if (_loaded.TryGetValue(item, out var have) && have.Length == c.Lines.Count)
            for (int i = 0; i < have.Length; i++)
                if (have[i] is { } t && c.Lines[i].Load != null) { c.Lines[i].Text = t; c.Lines[i].Loading = false; }
        return c;
    }

    // Tanım verilmemişse: ilk metin kolonu başlık, ilk rozet kolonu etiket, kalanlar (gizliler dahil) satır olur.
    internal static PeekContent FromColumns(OndaGrid g, object item)
    {
        var c = new PeekContent();
        OndaGridColumn? title = null, badge = null;
        foreach (var col in g.Columns)
        {
            if (title == null && col.Kind == OndaColumnKind.Text && col.Visible && g.GetValue(col, item) is string { Length: > 0 }) title = col;
            if (badge == null && col.Kind == OndaColumnKind.Badge) badge = col;
        }
        title ??= g.Columns.FirstOrDefault(x => x.Visible && x != badge);
        if (title != null) c.Title = g.GetText(title, item);
        if (badge != null)
        {
            c.Badge = g.GetText(badge, item);
            c.BadgeColor = badge.BadgeColor?.Invoke(g.GetValue(badge, item));
        }
        int skipped = 0;
        foreach (var col in g.Columns)
        {
            if (col == title || col == badge) continue;
            if (c.Lines.Count >= MaxAutoLines) { skipped++; continue; }
            string t = g.GetText(col, item);
            c.Lines.Add(new PeekLine { Label = col.Caption.Length > 0 ? col.Caption : col.Field, Text = t.Trim().Length == 0 ? OndaStrings.Current.PeekBlank : t });
        }
        if (skipped > 0) c.More = string.Format(OndaStrings.Current.PeekMoreFormat, skipped);
        return c;
    }

    // Kullanıcı bir kayıtta durdu: sonradan gelen satırları iste ve ekran okuyucuya kartı oku.
    internal void Settle()
    {
        _settle?.Stop();
        if (!_open || _content == null || _item == null) return;
        Announce();
        if (_content.Lines.Any(l => l.Loading)) _ = LoadLines(_item, _content);
    }

    async Task LoadLines(object item, PeekContent content)
    {
        CancelLoads();
        var cts = _cts = new CancellationTokenSource();
        async Task One(PeekLine l, int i)
        {
            string text; bool failed = false;
            try { text = await l.Load!(cts.Token); }
            catch (Exception) when (cts.IsCancellationRequested) { return; }
            catch (Exception) { text = OndaStrings.Current.PeekFailed; failed = true; } // kart bir bakış ekranı: hata yerinde yazılır, uygulamayı durdurmaz
            if (cts.IsCancellationRequested || !ReferenceEquals(_cts, cts) || _content == null) return;
            if (!failed)
            {
                if (!_loaded.TryGetValue(item, out var have)) _loaded[item] = have = new string?[content.Lines.Count];
                if (i < have.Length) have[i] = text;
            }
            if (i >= _content.Lines.Count) return;
            var line = _content.Lines[i]; // içerik bu sırada yenilenmiş olabilir: güncel satıra yaz
            line.Text = text; line.Failed = failed; line.Loading = false;
            Redraw();
        }
        var work = new List<Task>();
        for (int i = 0; i < content.Lines.Count; i++) if (content.Lines[i].Loading) work.Add(One(content.Lines[i], i));
        await Task.WhenAll(work);
        if (!cts.IsCancellationRequested && ReferenceEquals(_cts, cts)) Announce();
    }

    void CancelLoads()
    {
        var c = _cts;
        _cts = null;
        c?.Cancel();
    }

    /// <summary>Test: ekran okuyucuya son bildirilen metin.</summary>
    internal string LastAnnounced = "";

    void Announce()
    {
        if (_content == null || _grid is not { } g) return;
        string text = _content.Describe();
        if (text == LastAnnounced && Headless) return;
        LastAnnounced = text;
        if (g.IsHandleCreated)
            g.AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, text);
    }

    void CardChanged() { if (_open && _item != null) Refresh(); }

    // Aynı kaydın değerleri değişti: yalnız ekranda fark varsa yeniden çizilir.
    void Refresh()
    {
        if (!_open || _item == null) return;
        var c = BuildContent(_item);
        if (_content != null && c.LooksLike(_content)) return;
        _content = c;
        ShowContent(moved: false);
        if (c.Lines.Any(l => l.Loading) && _settle is not { Enabled: true }) _ = LoadLines(_item, c);
    }

    // ---------------- Tablodan gelenler ----------------

    bool IOndaGridPeek.KeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && !e.Control && !e.Alt)
        {
            if (_keyDown) return true; // basılı tutunca tekrarlanan tuş
            if (!_open)
            {
                if (_grid!.SelectedGroup || (!e.Shift && _grid.SpaceIsTaken)) return false;
                if (!Open(held: true)) return false;
                _keyDown = true;
                _downAt = Clock();
                return true;
            }
            if (_grid!.SelectedGroup) return false; // kart açıkken de grup açılıp kapanabilsin
            _keyDown = true;
            Close();
            return true;
        }
        if (!_open || e.Control || e.Alt) return false;
        if (e.KeyCode == Keys.Escape) { Close(); return true; }
        if (e.KeyCode == Keys.Enter)
        {
            if (Item is not { } item) return false;
            int index = _grid!.SelectedIndex;
            Close();
            if (OpenRequested == null) return false;
            OpenRequested(this, new OndaRowEventArgs(item, index));
            return true;
        }
        return false;
    }

    void GridKeyUp(object? s, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Space || !_keyDown) return;
        _keyDown = false;
        if (!_open || !_held) return;
        if (Clock() - _downAt >= HoldMs) { Close(); return; }
        _held = false; // kısa basış: açık kalsın
        Redraw();
    }

    void GridSelectionChanged(object? s, EventArgs e) => SyncItem();

    void SyncItem()
    {
        if (!_open) return;
        var now = CurrentItem();
        if (!ReferenceEquals(now, _item)) SetItem(now, settleNow: false);
    }

    void IOndaGridPeek.GridPainted()
    {
        if (!_open) return;
        SyncItem(); // sunucu kipinde satır sonradan gelir, seçim olayı çıkmaz
        Follow();
    }

    void IOndaGridPeek.DataChanged() => Refresh();
    void GridCellChanged(object? s, OndaCellEventArgs e) => Refresh();
    void FormMoved(object? s, EventArgs e) => Follow();
    void FormLeft(object? s, EventArgs e) => Leave();
    void GridGone(object? s, EventArgs e) => Leave();
    void GridDisposed(object? s, EventArgs e) => Grid = null;

    void GridLeft(object? s, EventArgs e)
    {
        if (_grid is { Focused: true, Visible: true, Enabled: true }) return;
        Leave();
    }

    // Odak gidince tuşun bırakıldığı haberi gelmez: kart açık kalmasın.
    void Leave() { _keyDown = false; Close(); }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Grid = null;
            _settle?.Dispose();
            DisposeWindow();
        }
        base.Dispose(disposing);
    }
}
