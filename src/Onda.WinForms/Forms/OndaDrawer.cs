using System.ComponentModel;
using System.Diagnostics;

namespace Onda;

/// <summary>Çekmecenin açıldığı kenar.</summary>
public enum OndaDrawerSide
{
    /// <summary>Sağ kenar (varsayılan).</summary>
    Right,
    /// <summary>Sol kenar.</summary>
    Left,
    /// <summary>Alt kenar; çekmecenin yüksekliği kullanılır.</summary>
    Bottom
}

/// <summary>
/// Kayan yan panel (detay çekmecesi): sahip formun kenarından kayarak açılır, arkası kararır,
/// dışarı tıklama ya da Esc kapatır. Başlık, alt başlık, kaydırılabilir <see cref="Content"/> ve
/// altta sabit düğme şeridi (<see cref="AddButton"/>) içerir. İç kenarından sürüklenerek boyutlanır.
/// <see cref="Pinned"/> kipinde karartmasız, formun içeriğini daraltarak yanında durur
/// (formdaki ana içerik <c>Dock = Fill</c> olmalı).
/// </summary>
public sealed class OndaDrawer : IDisposable
{
    readonly DrawerSurface _surface = new();
    readonly Tween _t = new(0);
    readonly System.Windows.Forms.Timer _timer = new() { Interval = OndaMotion.FrameMs };
    readonly Stopwatch _sw = new();
    DrawerHost? _host;
    Form? _owner;
    Control? _prevFocus;
    int _last;
    bool _closing, _disposed, _pinned, _closeOutside = true, _closeEsc = true;
    OndaDrawerSide _side = OndaDrawerSide.Right;
    int _width = 480, _height = 360, _minWidth = 320, _maxWidth = 960, _minHeight = 160, _maxHeight = 720;
    string _title = "", _subtitle = "";

    /// <summary>Yeni çekmece oluşturur.</summary>
    public OndaDrawer()
    {
        _timer.Tick += (_, _) => Tick();
        _surface.CloseRequested += (_, _) => Close();
        _surface.PinRequested += (_, _) => Pinned = !Pinned;
        _surface.SizeRequested += (_, p) => OnSizeRequested(p);
        _surface.SizeStepRequested += (_, d) => StepSize(d);
    }

    // ---------------- Özellikler ----------------

    /// <summary>Açıldığı kenar. Açıkken değiştirilemez.</summary>
    [DefaultValue(OndaDrawerSide.Right)]
    public OndaDrawerSide Side
    {
        get => _side;
        set { if (IsOpen) return; _side = value; _surface.Side = value; }
    }

    /// <summary>Başlık.</summary>
    public string Title { get => _title; set { _title = value ?? ""; _surface.Title = _title; } }

    /// <summary>Başlığın altındaki ikincil satır.</summary>
    public string Subtitle { get => _subtitle; set { _subtitle = value ?? ""; _surface.Subtitle = _subtitle; } }

    /// <summary>İçerik alanı: kontrolleri buraya ekleyin; sığmazsa dikey kaydırılır.</summary>
    public OndaPanel Content => _surface.Content;

    /// <summary>Sol/sağ çekmecede genişlik (mantıksal piksel).</summary>
    [DefaultValue(480)]
    public int Width
    {
        get => _width;
        set => SetLogical(ref _width, MathX.Clamp(value, _minWidth, Math.Max(_minWidth, _maxWidth)), false);
    }

    /// <summary>Alt çekmecede yükseklik (mantıksal piksel).</summary>
    [DefaultValue(360)]
    public int Height
    {
        get => _height;
        set => SetLogical(ref _height, MathX.Clamp(value, _minHeight, Math.Max(_minHeight, _maxHeight)), false);
    }

    /// <summary>En küçük genişlik.</summary>
    [DefaultValue(320)] public int MinWidth { get => _minWidth; set { _minWidth = Math.Max(120, value); Width = _width; } }

    /// <summary>En büyük genişlik.</summary>
    [DefaultValue(960)] public int MaxWidth { get => _maxWidth; set { _maxWidth = Math.Max(_minWidth, value); Width = _width; } }

    /// <summary>En küçük yükseklik (alt çekmece).</summary>
    [DefaultValue(160)] public int MinHeight { get => _minHeight; set { _minHeight = Math.Max(80, value); Height = _height; } }

    /// <summary>En büyük yükseklik (alt çekmece).</summary>
    [DefaultValue(720)] public int MaxHeight { get => _maxHeight; set { _maxHeight = Math.Max(_minHeight, value); Height = _height; } }

    /// <summary>İç kenardan sürükleyerek (ya da Ctrl+ok) boyut değiştirme.</summary>
    [DefaultValue(true)] public bool Resizable { get => _surface.Resizable; set => _surface.Resizable = value; }

    /// <summary>Karartmaya (panelin dışına) tıklayınca kapanır.</summary>
    [DefaultValue(true)] public bool CloseOnOutsideClick { get => _closeOutside; set => _closeOutside = value; }

    /// <summary>Esc ile kapanır.</summary>
    [DefaultValue(true)] public bool CloseOnEscape { get => _closeEsc; set { _closeEsc = value; _surface.EscapeCloses = value; } }

    /// <summary>Başlıktaki kapat düğmesi.</summary>
    [DefaultValue(true)] public bool ShowCloseButton { get => _surface.ShowClose; set => _surface.ShowClose = value; }

    /// <summary>Başlıkta sabitle/çöz düğmesi.</summary>
    [DefaultValue(false)] public bool ShowPinButton { get => _surface.ShowPin; set => _surface.ShowPin = value; }

    /// <summary>true: karartmasız, formun içeriğini daraltarak yanında durur.</summary>
    [DefaultValue(false)]
    public bool Pinned
    {
        get => _pinned;
        set
        {
            if (_pinned == value) return;
            _pinned = value;
            _surface.Pinned = value;
            if (IsOpen && !_closing) SwitchMode();
            PinnedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Açık mı (kapanış animasyonu bitene kadar true).</summary>
    public bool IsOpen => _owner != null;

    /// <summary>Kapat düğmesinin adı.</summary>
    public string CloseText { get => _surface.CloseText; set => _surface.CloseText = value; }

    /// <summary>Sabitle düğmesinin adı.</summary>
    public string PinText { get => _surface.PinText; set => _surface.PinText = value; }

    /// <summary>Sabitlemeyi kaldır düğmesinin adı.</summary>
    public string UnpinText { get => _surface.UnpinText; set => _surface.UnpinText = value; }

    /// <summary>Boyutlandırma tutamacının erişilebilirlik adı.</summary>
    public string ResizeText { get => _surface.ResizeText; set => _surface.ResizeText = value; }

    // ---------------- Olaylar ----------------

    /// <summary>Genişlik kullanıcı (ya da kod) tarafından değişince.</summary>
    public event EventHandler? WidthChanged;

    /// <summary>Alt çekmecede yükseklik değişince.</summary>
    public event EventHandler? HeightChanged;

    /// <summary>Sabitleme kipi değişince.</summary>
    public event EventHandler? PinnedChanged;

    /// <summary>Panel görünür olunca.</summary>
    public event EventHandler? Shown;

    /// <summary>Kapanmadan önce; <see cref="CancelEventArgs.Cancel"/> ile engellenebilir (kaydedilmemiş değişiklik uyarısı).</summary>
    public event EventHandler<CancelEventArgs>? Closing;

    /// <summary>Panel kapanıp kaldırıldıktan sonra.</summary>
    public event EventHandler? Closed;

    // ---------------- Düğmeler ----------------

    /// <summary>Alt şeride düğme ekler (soldan sağa, şerit sağa yaslı).</summary>
    public OndaButton AddButton(string text, OndaButtonKind kind = OndaButtonKind.Secondary, EventHandler? onClick = null)
    {
        var b = new OndaButton { Text = text, Kind = kind };
        b.Width = Math.Max(OndaDpi.ScaleFor(88, 96), Gfx.Measure(text, OndaTheme.FontSemibold).Width + OndaDpi.ScaleFor(44, 96));
        if (onClick != null) b.Click += onClick;
        _surface.AddButton(b);
        return b;
    }

    /// <summary>Alt şeritteki bütün düğmeleri kaldırır.</summary>
    public void ClearButtons() => _surface.ClearButtons();

    // ---------------- Aç / kapat ----------------

    /// <summary>Çekmeceyi <paramref name="owner"/> formunun üzerinde kayarak açar.</summary>
    public void Show(Form owner)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (_disposed) throw new ObjectDisposedException(nameof(OndaDrawer));
        if (IsOpen && !_closing) return;
        if (_closing) FinishClose(raise: false);

        _owner = owner;
        _prevFocus = FocusedOf(owner);
        owner.FormClosed += OwnerClosed;
        owner.Resize += OwnerResized;
        _surface.Modal = !_pinned;
        _surface.EscapeCloses = _closeEsc;
        Attach();
        _t.Snap(0);
        Apply(0f);
        StartTween(1f, 220, OndaMotion.EaseOut);
        _surface.FocusFirst();
        Shown?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Kapatır (önce <see cref="Closing"/>; iptal edilirse açık kalır).</summary>
    public void Close()
    {
        if (!IsOpen || _closing) return;
        var a = new CancelEventArgs();
        Closing?.Invoke(this, a);
        if (a.Cancel) return;
        _closing = true;
        StartTween(0f, 170, OndaMotion.EaseIn);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        if (IsOpen) FinishClose(raise: false);
        _timer.Dispose();
        _surface.Dispose();
    }

    // ---------------- İç işleyiş ----------------

    static Control? FocusedOf(Form f)
    {
        Control? c = f.ActiveControl;
        while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl;
        return c;
    }

    void StartTween(float target, int ms, Func<float, float> ease)
    {
        _t.To(target, ms, ease);
        if (_t.Done) { _timer.Stop(); Apply(_t.Value); AnimDone(); return; }
        _sw.Restart();
        _last = 0;
        _timer.Start();
    }

    void Tick()
    {
        int now = (int)_sw.ElapsedMilliseconds;
        int dt = Math.Max(1, now - _last);
        _last = now;
        bool more = _t.Advance(dt);
        Apply(_t.Value);
        if (!more) { _timer.Stop(); AnimDone(); }
    }

    void AnimDone()
    {
        if (_closing) FinishClose(raise: true);
    }

    /// <summary>Açıklık değerini (0..1) panele uygular.</summary>
    void Apply(float t)
    {
        if (_owner == null) return;
        if (_host != null) { _host.Open = t; return; }
        // sabit kip: panelin kalınlığı açıklıkla büyür
        int px = EffectivePx(_owner.ClientSize);
        int thick = Math.Max(1, (int)Math.Round(px * MathX.Clamp(t, 0f, 1f)));
        if (_side == OndaDrawerSide.Bottom) _surface.Height = thick; else _surface.Width = thick;
    }

    int LogicalSize => _side == OndaDrawerSide.Bottom ? _height : _width;
    int Dpi => _owner?.DeviceDpi ?? 96;

    /// <summary>Panelin etkin piksel boyutu (sahibin alanına göre sınırlı).</summary>
    int EffectivePx(Size area)
    {
        bool bottom = _side == OndaDrawerSide.Bottom;
        int min = OndaDpi.ScaleFor(bottom ? _minHeight : _minWidth, Dpi);
        int max = OndaDpi.ScaleFor(bottom ? _maxHeight : _maxWidth, Dpi);
        return DrawerLayout.Clamp(OndaDpi.ScaleFor(LogicalSize, Dpi), min, max, bottom ? area.Height : area.Width);
    }

    void SetLogical(ref int field, int value, bool user)
    {
        if (field == value) return;
        field = value;
        if (IsOpen && !_closing && _t.Done) Apply(1f);
        if (_host != null && _t.Done) _host.Place();
        if (_side == OndaDrawerSide.Bottom) HeightChanged?.Invoke(this, EventArgs.Empty);
        else WidthChanged?.Invoke(this, EventArgs.Empty);
    }

    void SetPixelSize(int px)
    {
        if (_owner == null) return;
        bool bottom = _side == OndaDrawerSide.Bottom;
        var area = _host != null ? _host.ClientSize : _owner.ClientSize;
        int min = OndaDpi.ScaleFor(bottom ? _minHeight : _minWidth, Dpi);
        int max = OndaDpi.ScaleFor(bottom ? _maxHeight : _maxWidth, Dpi);
        int clamped = DrawerLayout.Clamp(px, min, max, bottom ? area.Height : area.Width);
        int logical = OndaDpi.Unscale(clamped, Dpi);
        if (bottom) SetLogical(ref _height, logical, true); else SetLogical(ref _width, logical, true);
    }

    void OnSizeRequested(Point screen)
    {
        Control? rel = _host ?? (Control?)_owner;
        if (rel == null) return;
        var p = rel.PointToClient(screen);
        SetPixelSize(DrawerLayout.SizeFromPointer(_side, p, rel.ClientSize));
    }

    void StepSize(int delta)
    {
        if (_owner == null) return;
        int cur = LogicalSize;
        SetPixelSize(OndaDpi.ScaleFor(cur + delta, Dpi));
    }

    void Attach()
    {
        if (_owner == null) return;
        if (_pinned) AttachPinned(); else AttachOverlay();
    }

    void AttachOverlay()
    {
        var owner = _owner!;
        var snap = Capture(owner);
        _host = new DrawerHost(_surface)
        {
            Side = _side,
            SizePx = EffectivePx,
            CaptureFunc = () => _owner == null ? null : Capture(_owner),
            Bounds = owner.ClientRectangle,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        _host.SetSnapshot(snap);
        _host.OutsideClick += (_, _) => { if (_closeOutside) Close(); };
        owner.Controls.Add(_host);
        _host.BringToFront();
        _host.Place();
    }

    void AttachPinned()
    {
        var owner = _owner!;
        _surface.Dock = _side switch
        {
            OndaDrawerSide.Left => DockStyle.Left,
            OndaDrawerSide.Bottom => DockStyle.Bottom,
            _ => DockStyle.Right,
        };
        owner.Controls.Add(_surface);
        _surface.SendToBack(); // önce yerleşir: diğer içerik kalan alanı doldurur
    }

    void Detach()
    {
        var owner = _owner;
        if (_host != null)
        {
            _host.Controls.Remove(_surface);
            owner?.Controls.Remove(_host);
            _host.Dispose();
            _host = null;
        }
        else owner?.Controls.Remove(_surface);
        _surface.Dock = DockStyle.None;
    }

    void SwitchMode()
    {
        _timer.Stop();
        Detach();
        _surface.Modal = !_pinned;
        Attach();
        _t.Snap(1);
        Apply(1f);
        _surface.FocusFirst();
    }

    void OwnerResized(object? s, EventArgs e)
    {
        if (!IsOpen) return;
        if (_host != null) _host.Place(); else if (_t.Done) Apply(_t.Value);
    }

    void OwnerClosed(object? s, FormClosedEventArgs e)
    {
        if (IsOpen) FinishClose(raise: true, restoreFocus: false);
    }

    void FinishClose(bool raise, bool restoreFocus = true)
    {
        _timer.Stop();
        var owner = _owner;
        if (owner != null)
        {
            owner.FormClosed -= OwnerClosed;
            owner.Resize -= OwnerResized;
        }
        Detach();
        _owner = null;
        _closing = false;
        _t.Snap(0);
        var focus = _prevFocus;
        _prevFocus = null;
        if (restoreFocus && focus != null && !focus.IsDisposed && focus.CanFocus) focus.Focus();
        if (raise) Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Sahibin istemci alanının görüntüsünü alır (karartmanın arkasında gösterilir).</summary>
    static Bitmap? Capture(Form f)
    {
        try
        {
            if (f.ClientSize.Width <= 0 || f.ClientSize.Height <= 0 || !f.IsHandleCreated) return null;
            using var full = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(full, new Rectangle(0, 0, f.Width, f.Height));
            var o = f.PointToScreen(Point.Empty);
            var rect = new Rectangle(o.X - f.Left, o.Y - f.Top, f.ClientSize.Width, f.ClientSize.Height);
            rect.Intersect(new Rectangle(0, 0, full.Width, full.Height));
            return rect.Width <= 0 ? null : full.Clone(rect, full.PixelFormat);
        }
        catch { return null; }
    }
}

