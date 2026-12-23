using System.ComponentModel;

namespace Onda;

/// <summary><see cref="OndaPage"/> sayfasının durumu.</summary>
public enum OndaPageState
{
    /// <summary>İçerik görünüyor.</summary>
    Ready,
    /// <summary><c>LoadAsync</c> çalışıyor.</summary>
    Loading,
    /// <summary>Gösterilecek kayıt yok (<see cref="OndaPage.ShowEmpty"/>).</summary>
    Empty,
    /// <summary>İlk yükleme başarısız; "Tekrar dene" görünüyor.</summary>
    Error,
}

/// <summary><see cref="OndaPage.LoadFailed"/> olayının bilgisi.</summary>
public sealed class OndaPageErrorEventArgs : EventArgs
{
    /// <summary>Hata bilgisini oluşturur.</summary>
    public OndaPageErrorEventArgs(Exception exception) => Exception = exception;
    /// <summary>Yükleme sırasında oluşan hata.</summary>
    public Exception Exception { get; }
    /// <summary>true yapılırsa Onda kendi bildirimini ya da hata ekranını göstermez.</summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Uygulama sayfası: başlık, alt başlık, sağ üstte işlem düğmeleri ve <see cref="Content"/> içerik alanı.
/// Veriyi <see cref="LoadAsync"/> içinde yükleyin; yükleniyor, boş ve hata görünümleri hazır gelir, üst üste gelen
/// yenileme istekleri sıraya girer (eski veri yeninin üstüne yazamaz). <see cref="OndaShell"/> ile ya da tek başına kullanılır.
/// <code>
/// sealed class OrdersPage : OndaPage
/// {
///     readonly OndaGrid _grid = new() { Dock = DockStyle.Fill };
///     public OrdersPage() { Title = "Siparişler"; Content.Controls.Add(_grid); }
///     protected override async Task LoadAsync(CancellationToken ct) => _grid.DataSource = await Db.OrdersAsync(ct);
/// }
/// </code>
/// </summary>
[ToolboxItem(false), DesignerCategory("Code")]
public class OndaPage : OndaPanel
{
    const int BusyDelayMs = 150;

    readonly OndaLabel _titleLabel = new() { Style = OndaLabelStyle.Header, AutoSize = false, AutoEllipsis = true, TabStop = false };
    readonly OndaLabel _subLabel = new() { Style = OndaLabelStyle.Muted, AutoSize = false, AutoEllipsis = true, TabStop = false };
    readonly OndaButton _back = new() { Icon = "\uE72B", Kind = OndaButtonKind.Ghost, Visible = false };
    readonly OndaProgress _bar = new() { Indeterminate = true, Thickness = 3, Visible = false, TabStop = false };
    readonly OndaEmptyState _message = new() { Visible = false };
    readonly LoadingView _skeleton = new() { Visible = false };
    readonly List<Control> _actions = new();
    readonly System.Windows.Forms.Timer _busyTimer = new() { Interval = BusyDelayMs };

    string _title = "", _subtitle = "";
    bool _dirty, _showHeader = true, _backShown, _contentShown = true;
    int _margin = 28;
    OndaPageState _state = OndaPageState.Ready;

    // yükleme
    bool _loading, _again, _loaded, _stale, _focusPending;
    CancellationTokenSource? _cts;
    TaskCompletionSource<bool>? _loadDone;
    // LoadAsync bir süzgeci doldururken olayı ReloadAsync çağırabilir: kendi yüklemesinin içinden gelen istek sayılmaz (yoksa sonsuza dek yinelenir)
    readonly AsyncLocal<object?> _loadFlow = new();
    object? _activeLoad;
    EmptyInfo? _empty;
    Action? _messageAction;
    Control? _cover;      // içeriğin yerinde görünen (iskelet, boş durum); Visible sayfa gizliyken hep false döner

    sealed record EmptyInfo(string Title, string Description, string? ActionText, Action? Action, string Icon);

    /// <summary>Sayfayı oluşturur.</summary>
    public OndaPage()
    {
        Dock = DockStyle.Fill;
        Content = new OndaPanel();
        Controls.Add(Content);
        Controls.Add(_titleLabel);
        Controls.Add(_subLabel);
        Controls.Add(_back);
        Controls.Add(_message);
        Controls.Add(_skeleton);
        Controls.Add(_bar);
        _bar.BringToFront();

        Content.ClientSizeChanged += (_, _) => RelayoutContent();
        _back.Click += (_, _) => Shell?.GoBack();
        _message.PrimaryClick += (_, _) => _messageAction?.Invoke();
        _busyTimer.Tick += (_, _) => { _busyTimer.Stop(); ShowBusy(); };
    }

    // ---------------- Başlık ----------------

    /// <summary>Sayfa başlığı. <see cref="OndaShell"/>, boş bırakılan başlığı menüdeki adla doldurur.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Title
    {
        get => _title;
        set { _title = value ?? ""; AccessibleName = _title; UpdateTitle(); }
    }

    /// <summary>Başlığın altındaki soluk yazı (kayıt sayısı, ipucu); boşsa yeri içeriğe kalır.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Subtitle
    {
        get => _subtitle;
        set
        {
            bool had = _subtitle.Length > 0;
            _subtitle = value ?? "";
            _subLabel.Text = _subtitle;
            if (had != _subtitle.Length > 0) PerformLayout();
        }
    }

    /// <summary>Başlık alanı gösterilsin mi? Kapalıyken içerik sayfanın tamamını kaplar.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowHeader { get => _showHeader; set { _showHeader = value; PerformLayout(); } }

    /// <summary>İçeriğin ve başlığın kenar boşluğu (mantıksal piksel). İçeriği kenara dayamak için 0 verin.</summary>
    [Category("Onda"), DefaultValue(28)]
    public int ContentMargin { get => _margin; set { _margin = Math.Max(0, value); PerformLayout(); } }

    /// <summary>Kontrollerin ekleneceği içerik alanı. Yükleme ve hata görünümleri yalnız bu alanı kaplar.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaPanel Content { get; }

    /// <summary>Başlığın sağına düğme (ya da başka bir kontrol) ekler; verilen sırayla soldan sağa dizilir.</summary>
    public void AddHeaderActions(params Control[] controls)
    {
        if (controls == null) throw new ArgumentNullException(nameof(controls));
        foreach (var c in controls)
        {
            _actions.Add(c);
            c.VisibleChanged += (_, _) => { if (Visible) PerformLayout(); };
            c.SizeChanged += (_, _) => PerformLayout();
            Controls.Add(c);
        }
        PerformLayout();
    }

    void UpdateTitle() => _titleLabel.Text = _dirty ? _title + "  •" : _title;

    // ---------------- Durum ----------------

    /// <summary>Sayfanın şu anki durumu.</summary>
    [Browsable(false)]
    public OndaPageState State => _state;

    /// <summary><see cref="State"/> değişince.</summary>
    public event EventHandler? StateChanged;

    /// <summary><see cref="LoadAsync"/> hata verince (iptal hata sayılmaz).</summary>
    public event EventHandler<OndaPageErrorEventArgs>? LoadFailed;

    void SetState(OndaPageState s)
    {
        if (_state == s) return;
        _state = s;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// İçerik yerine boş durum gösterir. <see cref="LoadAsync"/> içinden çağrılabilir; sonraki yükleme çağırmazsa içerik geri gelir.
    /// Arama sonucu boşsa bunu değil listenin kendi boş yazısını kullanın: arama kutusu da içerikle birlikte gizlenir.
    /// </summary>
    /// <param name="title">Başlık ("Henüz sipariş yok").</param>
    /// <param name="description">Açıklama.</param>
    /// <param name="actionText">Düğme metni; verilmezse düğme çıkmaz.</param>
    /// <param name="action">Düğmeye basılınca çalışacak iş.</param>
    /// <param name="icon">Büyük simge; verilmezse genel bir simge kullanılır.</param>
    public void ShowEmpty(string title, string description = "", string? actionText = null, Action? action = null, string icon = "")
    {
        _empty = new EmptyInfo(title, description, actionText, action, icon);
        if (!_loading) ShowEmptyNow();
    }

    /// <summary>Boş ya da hata görünümünü kaldırıp içeriği gösterir.</summary>
    public void ShowContent()
    {
        _empty = null;
        if (_loading) return;
        ShowBody(null);
        SetState(OndaPageState.Ready);
    }

    void ShowEmptyNow()
    {
        var x = _empty!;
        ShowMessage(x.Icon.Length > 0 ? x.Icon : "\uE7B8", x.Title, x.Description, x.ActionText, x.Action);
        SetState(OndaPageState.Empty);
    }

    void ShowMessage(string icon, string title, string description, string? actionText, Action? action)
    {
        _message.Icon = icon;
        _message.Title = title;
        _message.Description = description;
        _message.PrimaryText = actionText ?? "";
        _messageAction = action;
        ShowBody(_message);
    }

    /// <summary>İçeriği ya da yerine geçen görünümü gösterir (null: içerik).</summary>
    void ShowBody(Control? cover)
    {
        _busyTimer.Stop();
        _bar.Visible = false;
        bool focus = ContainsFocus;
        _cover = cover;
        if (cover != null) { cover.Visible = true; cover.BringToFront(); }
        if (cover != _message) _message.Visible = false;
        if (cover != _skeleton) _skeleton.Visible = false;
        // içerik altta kalmasın: Tab ile gezilir, ekran okuyucu okur
        ShowContentArea(cover == null);
        PerformLayout();
        if (cover == _skeleton) _focusPending |= focus;
        else if (focus || _focusPending) FocusFirst();
    }

    void ShowContentArea(bool show)
    {
        if (_contentShown == show) return;
        _contentShown = show;
        Content.Visible = show;
        // LayoutContent kontrollerin Visible'ına bakıyorsa gizliyken yanlış yerleşmiştir
        if (show) RelayoutContent();
    }

    // ---------------- Yükleme ----------------

    /// <summary>
    /// Sayfanın verisini yükler; arayüz iş parçacığında başlar. Yeni bir yenileme istenirse <paramref name="cancellationToken"/> iptal edilir
    /// ve bu çağrı bittikten sonra yöntem yeniden çalışır: iki yükleme hiçbir zaman aynı anda yürümez.
    /// </summary>
    protected virtual Task LoadAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Veriyi yeniden yükler. Yükleme sürüyorsa onu iptal eder ve bitince bir kez daha yükler.
    /// Dönen görev son yükleme bitince tamamlanır; hata fırlatmaz (<see cref="LoadFailed"/> ve <see cref="State"/> bildirir).
    /// <see cref="LoadAsync"/> içinden (ya da orada doldurulan bir süzgecin olayından) çağrılırsa bir şey yapmaz.
    /// </summary>
    public Task ReloadAsync()
    {
        if (IsDisposed || Disposing) return Task.CompletedTask;
        if (_activeLoad != null && _loadFlow.Value == _activeLoad) return Task.CompletedTask;
        if (_loading)
        {
            _again = true;
            _cts?.Cancel();
            return _loadDone!.Task;
        }
        _loading = true;
        var done = _loadDone = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = RunLoadAsync(done);
        return done.Task;
    }

    async Task RunLoadAsync(TaskCompletionSource<bool> done)
    {
        var before = _state;
        try
        {
            Exception? error;
            bool cancelled;
            SetState(OndaPageState.Loading);
            if (_cover != _skeleton) _busyTimer.Start();
            // ilk veri gelene kadar boş liste "kayıt yok" demesin; yükleme hemen biterse arada hiçbir şey çizilmez
            if (!_loaded && _cover == null)
            {
                _focusPending |= Content.ContainsFocus;
                ShowContentArea(false);
            }
            do
            {
                _again = false;
                _empty = null;
                error = null;
                cancelled = false;
                using var cts = new CancellationTokenSource();
                _cts = cts;
                _loadFlow.Value = _activeLoad = new object();
                try { await LoadAsync(cts.Token); }
                catch (OperationCanceledException) when (cts.IsCancellationRequested) { cancelled = true; }
                catch (Exception ex) { error = ex; }
                _cts = null;
                _activeLoad = null;
            }
            while (_again && !IsDisposed && !Disposing);

            _loading = false;
            if (IsDisposed || Disposing) return;
            if (error != null) LoadFailure(error, before);
            else if (cancelled) Restore(before);
            else
            {
                _loaded = true;
                _stale = false;
                if (_empty != null) ShowEmptyNow();
                else { ShowBody(null); SetState(OndaPageState.Ready); }
            }
        }
        finally
        {
            _loading = false;
            _activeLoad = null;
            done.TrySetResult(true);
        }
    }

    void Restore(OndaPageState before)
    {
        ShowBody(before is OndaPageState.Empty or OndaPageState.Error ? _message : null);
        SetState(before);
    }

    void LoadFailure(Exception error, OndaPageState before)
    {
        OndaApp.Current?.Log(error);
        var args = new OndaPageErrorEventArgs(error);
        LoadFailed?.Invoke(this, args);
        if (IsDisposed || _loading) return;       // olayın içinden yeniden yüklendi
        var s = OndaStrings.Current;
        if (_loaded || args.Handled)
        {
            Restore(before == OndaPageState.Loading ? OndaPageState.Ready : before);
            // ekrandaki eski veri dursun: kullanıcı yazdığı aramayı ve yerini kaybetmesin
            if (!args.Handled && Visible)
                OndaToast.Show(error.Message, OndaMessageKind.Error, s.PageRefreshFailed, (s.Retry, () => _ = ReloadAsync()));
            return;
        }
        ShowMessage("\uE783", s.PageLoadFailed, error.Message, s.Retry, () => _ = ReloadAsync());
        SetState(OndaPageState.Error);
    }

    void ShowBusy()
    {
        if (!_loading || IsDisposed) return;
        if (_loaded) { _bar.Visible = true; _bar.BringToFront(); }
        else ShowBody(_skeleton);
    }

    // ---------------- Gezinme ----------------

    /// <summary>Sayfanın içinde bulunduğu kabuk; kabuk dışında null.</summary>
    [Browsable(false)]
    public OndaShell? Shell => FindForm() as OndaShell;

    /// <summary>Sayfaya geçilirken verilen değer (örneğin açılacak siparişin numarası).</summary>
    [Browsable(false)]
    public object? Parameter { get; private set; }

    /// <summary>Sayfa her gösterildiğinde veri yenilensin mi? Kapalıyken yalnız ilk gösterimde ve <see cref="Parameter"/> değişince yüklenir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool RefreshOnShow { get; set; } = true;

    /// <summary>
    /// Kaydedilmemiş değişiklik var mı? Başlığa nokta koyar; başka sayfaya geçerken ve program kapanırken sorulur.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool HasUnsavedChanges
    {
        get => _dirty;
        set { if (_dirty == value) return; _dirty = value; UpdateTitle(); }
    }

    /// <summary>Sayfa gösterilirken, veri yüklenmeden önce çağrılır.</summary>
    /// <param name="parameter"><see cref="OndaShell.Navigate(string, object?)"/> ile verilen değer.</param>
    protected virtual void OnNavigatedTo(object? parameter) { }

    /// <summary>Sayfadan başka bir sayfaya geçilince çağrılır.</summary>
    protected virtual void OnNavigatedFrom() { }

    /// <summary>
    /// Sayfadan çıkılabilir mi? Varsayılan: <see cref="HasUnsavedChanges"/> ise "çıkılsın mı" diye sorar. false dönerse sayfada kalınır.
    /// </summary>
    protected virtual bool ConfirmLeave() =>
        !HasUnsavedChanges || OndaMessageBox.Ask(FindForm(), OndaStrings.Current.UnsavedChanges);

    /// <summary>Pencere kapanırken yalnız sorar: kapanmaktan sonra vazgeçilirse değişiklik işareti yerinde kalmalı.</summary>
    internal bool CanClose() => ConfirmLeave();

    internal bool TryLeave()
    {
        if (!ConfirmLeave()) return false;
        if (HasUnsavedChanges)
        {
            HasUnsavedChanges = false;
            _stale = true;          // vazgeçilen değişiklik sonraki gösterimde ekranda kalmasın
        }
        return true;
    }

    internal void NavigateTo(object? parameter, bool showBack)
    {
        bool changed = _loaded && !Equals(Parameter, parameter);
        Parameter = parameter;
        if (_backShown != showBack) { _backShown = showBack; _back.Visible = showBack; }
        _back.AccessibleName = OndaStrings.Current.ShellBack;
        PerformLayout();
        RelayoutContent();
        OnNavigatedTo(parameter);
        if (changed)
        {
            // başka kaydın verisi bir an bile görünmesin
            _loaded = false;
            ShowBody(_skeleton);
        }
        if (RefreshOnShow || !_loaded || _stale) _ = ReloadAsync();
    }

    internal void NavigateAway() { _focusPending = false; OnNavigatedFrom(); }

    /// <summary>Klavye odağını içeriğin ilk kontrolüne verir; içerik daha gelmediyse gelince verir.</summary>
    internal void FocusFirst()
    {
        bool ready = _cover != _skeleton && (_loaded || _cover == _message);
        _focusPending = !ready;
        if (!ready) return;
        if (_cover == _message) { if (_message.PrimaryText.Length > 0) _message.SelectNextControl(null, true, true, true, false); return; }
        if (!Content.ContainsFocus) Content.SelectNextControl(null, true, true, true, false);
    }

    // ---------------- Yerleşim ----------------

    /// <summary>
    /// İçeriğin kontrollerini elle yerleştirir; <see cref="Content"/> her boyutlandığında çağrılır.
    /// Dock ya da <see cref="OndaFormLayout"/> kullanıyorsanız gerekmez.
    /// </summary>
    /// <param name="area">Content'in kullanılabilir alanı (cihaz pikseli, sol üst köşe 0,0).</param>
    protected virtual void LayoutContent(Rectangle area) { }

    /// <summary>İçeriği yeniden yerleştirir (bir kontrolün görünürlüğü ya da boyutu değişince çağırın).</summary>
    protected void RelayoutContent()
    {
        // alt sınıfın yapıcısı bitmeden sanal yöntem çağrılmasın: tutamak ancak sayfa gösterilirken oluşur
        if (!IsHandleCreated || Content.ClientSize.Width <= 0 || Content.ClientSize.Height <= 0) return;
        Content.SuspendLayout();
        try { LayoutContent(Content.ClientRectangle); }
        finally { Content.ResumeLayout(); }
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RelayoutContent();
    }

    /// <inheritdoc />
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) PerformLayout();
    }

    /// <inheritdoc />
    protected override void OnRightToLeftChanged(EventArgs e)
    {
        base.OnRightToLeftChanged(e);
        PerformLayout();
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (Content == null || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

        bool rtl = RightToLeft == RightToLeft.Yes;
        int w = ClientSize.Width, h = ClientSize.Height, pad = Dpi(_margin);
        void Place(Control c, Rectangle r) => c.Bounds = rtl ? Gfx.Mirror(r, w) : r;

        int top = pad;
        if (_showHeader)
        {
            int hp = Math.Max(pad, Dpi(16));                 // içerik kenara dayansa da başlık nefes alsın
            int x = hp, right = w - hp;
            for (int i = _actions.Count - 1; i >= 0; i--)
            {
                var c = _actions[i];
                if (Visible && !c.Visible) continue;          // sayfa gizliyken Visible hep false döner
                right -= c.Width;
                Place(c, new Rectangle(right, Dpi(26) + (Dpi(36) - c.Height) / 2, c.Width, c.Height));
                right -= Dpi(10);
            }
            if (_backShown)
            {
                Place(_back, new Rectangle(x - Dpi(8), Dpi(24), Dpi(36), Dpi(36)));
                x += Dpi(36);
            }
            Place(_titleLabel, new Rectangle(x - Dpi(3), Dpi(20), Math.Max(0, right - x), Dpi(40)));
            Place(_subLabel, new Rectangle(hp - Dpi(1), Dpi(62), Math.Max(0, w - hp * 2), Dpi(24)));
            top = _subtitle.Length > 0 ? Dpi(100) : Dpi(76);
        }
        _titleLabel.TextAlign = rtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
        _titleLabel.Visible = _showHeader;
        _subLabel.Visible = _showHeader && _subtitle.Length > 0;

        var body = new Rectangle(pad, top, Math.Max(0, w - pad * 2), Math.Max(0, h - top - pad));
        Content.Bounds = body;
        _message.Bounds = body;
        _skeleton.Bounds = body;
        _bar.Bounds = new Rectangle(0, 0, w, Dpi(3));
    }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged()
    {
        base.OnDpiScaleChanged();
        RelayoutContent();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _busyTimer.Dispose();
            _cts?.Cancel();
        }
        base.Dispose(disposing);
    }

    /// <summary>İlk yüklemenin iskeleti: arama şeridi ve altında liste satırları.</summary>
    sealed class LoadingView : OndaPanel
    {
        readonly OndaSkeleton _search = new() { Shape = OndaSkeletonShape.Rect };
        readonly OndaSkeleton _body = new() { Shape = OndaSkeletonShape.Text };

        public LoadingView()
        {
            Controls.Add(_search);
            Controls.Add(_body);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_body == null) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            _search.SetBounds(RightToLeft == RightToLeft.Yes ? w - Math.Min(w, Dpi(300)) : 0, 0, Math.Min(w, Dpi(300)), Dpi(36));
            _body.Lines = MathX.Clamp((h - Dpi(60)) / Dpi(28), 1, 14);
            _body.SetBounds(0, Dpi(60), w, Math.Max(0, h - Dpi(60)));
        }
    }
}
