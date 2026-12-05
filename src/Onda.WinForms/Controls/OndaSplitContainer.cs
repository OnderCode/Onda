using System.ComponentModel;
using System.Globalization;

namespace Onda;

/// <summary>Pencere büyüyüp küçülünce hangi bölmenin boyutunun sabit kalacağı.</summary>
public enum OndaFixedPanel
{
    /// <summary>Hiçbiri sabit değil; boyut iki bölmeye orantılı dağılır.</summary>
    None,
    /// <summary>Birinci bölme (sol/üst) sabit kalır.</summary>
    Panel1,
    /// <summary>İkinci bölme (sağ/alt) sabit kalır.</summary>
    Panel2,
}

/// <summary>Ayraç ve daraltma düğmesi olan iki bölmeli kap (sol|sağ ya da üst/alt).</summary>
[ToolboxItem(true), DefaultEvent("SplitterMoved")]
[System.Drawing.ToolboxBitmap(typeof(OndaSplitContainer))]
public class OndaSplitContainer : OndaControl
{
    readonly OndaPanel _p1 = new(), _p2 = new();
    readonly Bar _bar;
    readonly Chevron _chev;
    Orientation _orient = Orientation.Vertical;
    int _distPx;                       // aygıt pikseli; yerleşimde sınırlanır
    int _lastTotal, _lastDpi;
    int _min1 = 120, _min2 = 120;
    int? _default;
    OndaFixedPanel _fixed = OndaFixedPanel.None;
    int _collapsed;                    // 0 yok, 1 Panel1, 2 Panel2
    float _eff;                        // animasyonlu gerçek ayraç konumu (aygıt pikseli)
    bool _animating, _showChevron = true;
    string? _autoKey, _txSplitter, _txCollapse, _txExpand;
    int _lastReported = -1;

    /// <summary>Kalıcılık dosyasının yolu (boşsa %LOCALAPPDATA%\Onda\layout.txt).</summary>
    public static string? LayoutFilePath { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal OndaLayoutStore? StoreOverride { get; set; }
    OndaLayoutStore Store => StoreOverride ?? OndaLayoutStore.ForPath(LayoutFilePath);

    /// <summary>Ayraç sürüklenince, klavyeyle ya da kodla değişince.</summary>
    public event EventHandler? SplitterMoved;

    /// <summary>Bir bölme daraltılınca ya da açılınca.</summary>
    public event EventHandler? CollapsedChanged;

    public OndaSplitContainer()
    {
        _lastDpi = DeviceDpi;
        _distPx = Dpi(200);
        _bar = new Bar(this);
        _chev = new Chevron(this);
        Controls.Add(_p1);
        Controls.Add(_p2);
        Controls.Add(_bar);
        Controls.Add(_chev);
        _bar.BringToFront();
        _chev.BringToFront();
        Size = new Size(Dpi(480), Dpi(300));
        _lastTotal = Axis;
        UpdateCursor();
        LayoutPanes();
    }

    // ---------------- Genel API ----------------

    /// <summary>Sol (ya da üst) bölme.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public OndaPanel Panel1 => _p1;

    /// <summary>Sağ (ya da alt) bölme.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public OndaPanel Panel2 => _p2;

    /// <summary>Vertical: sol|sağ, Horizontal: üst/alt.</summary>
    [Category("Onda"), DefaultValue(Orientation.Vertical)]
    public Orientation Orientation
    {
        get => _orient;
        set { if (_orient == value) return; _orient = value; _lastTotal = Axis; UpdateCursor(); LayoutPanes(); Invalidate(true); }
    }

    /// <summary>Ayracın konumu (mantıksal piksel; DPI'a göre ölçeklenir).</summary>
    [Category("Onda"), DefaultValue(200)]
    public int SplitterDistance
    {
        get => OndaDpi.Unscale(ClampedPx(), DeviceDpi);
        set
        {
            int old = SplitterDistance;
            _distSet = true;
            _distPx = Dpi(Math.Max(0, value));
            LayoutPanes();
            if (SplitterDistance != old) RaiseMoved();
        }
    }

    /// <summary>
    /// Başlangıç konumu ve çift tıklayınca dönülen konum (mantıksal piksel); boşsa ortaya döner.
    /// <see cref="SplitterDistance"/> ayrıca verilmediyse ayraç bu konumda açılır.
    /// </summary>
    [Category("Onda"), DefaultValue(null)]
    public int? DefaultSplitterDistance
    {
        get => _default;
        set
        {
            _default = value;
            if (value is int v && !_distSet) { _distPx = Dpi(Math.Max(0, v)); LayoutPanes(); }
        }
    }
    bool _distSet;

    /// <summary>Panel1'in en küçük boyutu (mantıksal piksel).</summary>
    [Category("Onda"), DefaultValue(120)]
    public int Panel1MinSize { get => _min1; set { _min1 = Math.Max(0, value); LayoutPanes(); } }

    /// <summary>Panel2'nin en küçük boyutu (mantıksal piksel).</summary>
    [Category("Onda"), DefaultValue(120)]
    public int Panel2MinSize { get => _min2; set { _min2 = Math.Max(0, value); LayoutPanes(); } }

    /// <summary>Boyut değişince hangi bölme sabit kalır.</summary>
    [Category("Onda"), DefaultValue(OndaFixedPanel.None)]
    public OndaFixedPanel FixedPanel { get => _fixed; set => _fixed = value; }

    /// <summary>Panel1 daraltıldı mı.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Panel1Collapsed { get => _collapsed == 1; set => SetCollapsed(value ? 1 : (_collapsed == 1 ? 0 : _collapsed), false); }

    /// <summary>Panel2 daraltıldı mı.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Panel2Collapsed { get => _collapsed == 2; set => SetCollapsed(value ? 2 : (_collapsed == 2 ? 0 : _collapsed), false); }

    /// <summary>Ayracın ortasındaki daraltma okunu gösterir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowCollapseButton { get => _showChevron; set { _showChevron = value; LayoutPanes(); } }

    /// <summary>Doluysa konum ve daraltma durumu kaydedilip açılışta geri yüklenir.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? AutoSaveKey
    {
        get => _autoKey;
        set { _autoKey = string.IsNullOrWhiteSpace(value) ? null : value; if (IsHandleCreated) RestoreState(); }
    }

    /// <summary>Ayracın ekran okuyucudaki adı.</summary>
    [Category("Onda")]
    public string SplitterText { get => _txSplitter ?? OndaStrings.Current.Splitter; set => _txSplitter = value; }
    bool ShouldSerializeSplitterText() => _txSplitter != null;

    /// <summary>Daraltma düğmesi adı.</summary>
    [Category("Onda")]
    public string CollapseText { get => _txCollapse ?? OndaStrings.Current.CollapsePanel; set => _txCollapse = value; }
    bool ShouldSerializeCollapseText() => _txCollapse != null;

    /// <summary>Açma düğmesi adı.</summary>
    [Category("Onda")]
    public string ExpandText { get => _txExpand ?? OndaStrings.Current.ExpandPanel; set => _txExpand = value; }
    bool ShouldSerializeExpandText() => _txExpand != null;

    /// <summary>Ayracı varsayılan konuma (yoksa ortaya) döndürür.</summary>
    public void ResetSplitter()
    {
        int total = Axis - BarPx;
        int px = _default is int d ? Dpi(d) : Math.Max(0, total / 2);
        int old = SplitterDistance;
        _distPx = px;
        LayoutPanes();
        if (SplitterDistance != old) RaiseMoved();
    }

    // ---------------- Saf hesaplar (test edilebilir) ----------------

    /// <summary>Ayraç konumunu bölme en küçük boyutlarına göre sınırlar (hepsi aynı birimde).</summary>
    internal static int ClampDistance(int d, int total, int bar, int min1, int min2)
    {
        int max = total - bar - min2;
        if (max < min1)
        {
            int avail = Math.Max(0, total - bar);
            int sum = min1 + min2;
            return sum <= 0 ? 0 : (int)((long)min1 * avail / sum);
        }
        return MathX.Clamp(d, min1, max);
    }

    /// <summary>Boyut değişince yeni ayraç konumu (sınırlama dahil değil).</summary>
    internal static int ResizeDistance(int d, int oldTotal, int newTotal, int bar, OndaFixedPanel fixedPanel)
    {
        if (oldTotal <= 0 || oldTotal == newTotal) return d;
        switch (fixedPanel)
        {
            case OndaFixedPanel.Panel1: return d;
            case OndaFixedPanel.Panel2: return newTotal - bar - (oldTotal - bar - d);
            default:
                int oldAvail = oldTotal - bar;
                if (oldAvail <= 0) return d;
                return (int)Math.Round(d * (double)(newTotal - bar) / oldAvail);
        }
    }

    // ---------------- Yerleşim ----------------

    int Axis => _orient == Orientation.Vertical ? Width : Height;
    int BarPx => Dpi(6);

    int ClampedPx() => Axis > 0 ? ClampDistance(_distPx, Axis, BarPx, Dpi(_min1), Dpi(_min2)) : _distPx;

    int Target(int total) => _collapsed == 1 ? 0 : _collapsed == 2 ? Math.Max(0, total - BarPx) : ClampedPx();

    void LayoutPanes()
    {
        int total = Axis, bar = BarPx;
        if (total <= 0 || Width <= 0 || Height <= 0) return;
        if (!_animating) _eff = Target(total);
        int e = MathX.Clamp((int)Math.Round(_eff), 0, Math.Max(0, total - bar));
        int rest = Math.Max(0, total - e - bar);
        if (_orient == Orientation.Vertical)
        {
            _p1.SetBounds(0, 0, e, Height);
            _bar.SetBounds(e, 0, bar, Height);
            _p2.SetBounds(e + bar, 0, rest, Height);
        }
        else
        {
            _p1.SetBounds(0, 0, Width, e);
            _bar.SetBounds(0, e, Width, bar);
            _p2.SetBounds(0, e + bar, Width, rest);
        }
        _p1.Visible = e > 0;
        _p2.Visible = rest > 0;

        int cw = _orient == Orientation.Vertical ? Dpi(14) : Dpi(40), ch = _orient == Orientation.Vertical ? Dpi(40) : Dpi(14);
        int bx = _bar.Left + _bar.Width / 2, by = _bar.Top + _bar.Height / 2;
        _chev.SetBounds(bx - cw / 2, by - ch / 2, cw, ch);
        _chev.Visible = _showChevron && Width > cw && Height > ch;
        _chev.Invalidate();
        _bar.Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        int total = Axis;
        if (total > 0)
        {
            // İstenen konum kırpılmadan saklanır; kırpma yalnız yerleşimde (ClampedPx) uygulanır.
            // Yoksa kontrol ilk oluşturulduğu küçük boyutta konumu kalıcı olarak daraltıyordu.
            if (_lastTotal > 0) _distPx = ResizeDistance(_distPx, _lastTotal, total, BarPx, _fixed);
            _lastTotal = total;
        }
        LayoutPanes();
    }


    protected override void OnDpiScaleChanged()
    {
        if (_lastDpi > 0 && DeviceDpi != _lastDpi) _distPx = (int)Math.Round(_distPx * (double)DeviceDpi / _lastDpi);
        _lastDpi = DeviceDpi;
        _lastTotal = Axis;
        base.OnDpiScaleChanged();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_autoKey != null && !DesignMode) RestoreState();
    }

    protected override void OnPaint(PaintEventArgs e) { }

    void UpdateCursor() => _bar.Cursor = _orient == Orientation.Vertical ? Cursors.VSplit : Cursors.HSplit;

    void RaiseMoved()
    {
        int v = SplitterDistance;
        if (v == _lastReported) return;
        _lastReported = v;
        SplitterMoved?.Invoke(this, EventArgs.Empty);
        _bar.NotifyValue();
    }

    // ---------------- Daraltma ----------------

    void SetCollapsed(int state, bool save)
    {
        if (state == _collapsed) return;
        _collapsed = state;
        _animating = IsHandleCreated && Visible && !DesignMode;
        if (_animating)
        {
            // Hedef daraltmaysa görünürlük animasyon bitince güncellenir; açılırken bölmeler hemen görünür
            _p1.Visible = true; _p2.Visible = true;
            Animate();
        }
        else LayoutPanes();
        _bar.Cursor = _collapsed != 0 ? Cursors.Default : (_orient == Orientation.Vertical ? Cursors.VSplit : Cursors.HSplit);
        CollapsedChanged?.Invoke(this, EventArgs.Empty);
        if (save) SaveState();
    }

    protected override bool OnAnimate()
    {
        if (!_animating) return false;
        float t = Target(Axis);
        float d = t - _eff;
        if (Math.Abs(d) < 1.5f) { _eff = t; _animating = false; LayoutPanes(); return false; }
        _eff += d * 0.3f;
        LayoutPanes();
        return true;
    }

    void ToggleCollapse() => SetCollapsed(_collapsed != 0 ? 0 : 1, true);

    // ---------------- Kalıcılık ----------------

    internal string EncodeState() => SplitterDistance.ToString(CultureInfo.InvariantCulture) + "|" + _collapsed.ToString(CultureInfo.InvariantCulture);

    internal void SaveState()
    {
        if (_autoKey == null || DesignMode) return;
        Store.Set(_autoKey, EncodeState());
    }

    /// <summary>Kayıtlı konumu ve daraltma durumunu uygular (olay tetiklemez).</summary>
    internal void RestoreState()
    {
        if (_autoKey == null) return;
        var s = Store.Get(_autoKey);
        if (!TryDecodeState(s, out int dist, out int col)) return;
        _distPx = Dpi(dist);
        _collapsed = col;
        _animating = false;
        LayoutPanes();
        _lastReported = SplitterDistance;
    }

    internal static bool TryDecodeState(string? s, out int dist, out int collapsed)
    {
        dist = 0; collapsed = 0;
        if (string.IsNullOrEmpty(s)) return false;
        var parts = s!.Split('|');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out dist) || dist < 0) return false;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out collapsed) || collapsed < 0 || collapsed > 2) return false;
        return true;
    }

    // ---------------- Sürükleme / klavye (ayraç çağırır) ----------------

    void DragTo(int px)
    {
        if (_collapsed != 0) return;
        int old = SplitterDistance;
        _distPx = Axis > 0 ? ClampDistance(px, Axis, BarPx, Dpi(_min1), Dpi(_min2)) : px;
        LayoutPanes();
        _bar.Update();
        if (SplitterDistance != old) RaiseMoved();
    }

    // ================= Ayraç =================

    sealed class Bar : OndaControl, IOndaAccessible
    {
        readonly OndaSplitContainer _o;
        bool _drag, _moved;
        int _startMouse, _startDist;

        public Bar(OndaSplitContainer o) { _o = o; TabStop = true; }

        public void NotifyValue() => A11yNotify(AccessibleEvents.ValueChange);

        int MouseAxis => _o._orient == Orientation.Vertical ? Cursor.Position.X : Cursor.Position.Y;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _o._collapsed != 0) return;
            _drag = true; _moved = false;
            _startMouse = MouseAxis;
            _startDist = _o.ClampedPx();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_drag) return;
            int delta = MouseAxis - _startMouse;
            if (delta != 0) _moved = true;
            _o.DragTo(_startDist + delta);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_drag) return;
            _drag = false;
            if (_moved) _o.SaveState();
            Invalidate();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            if (_o._collapsed != 0) return;
            _o.ResetSplitter();
            _o.SaveState();
        }

        protected override bool IsInputKey(Keys k)
            => k is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(k);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter) { _o.ToggleCollapse(); e.Handled = true; return; }
            if (_o._collapsed != 0) return;
            bool v = _o._orient == Orientation.Vertical;
            int step = Dpi(e.Shift ? 50 : 10), dir = 0;
            if (e.KeyCode == (v ? Keys.Left : Keys.Up)) dir = -1;
            else if (e.KeyCode == (v ? Keys.Right : Keys.Down)) dir = 1;
            if (dir != 0) _o.DragTo(_o.ClampedPx() + dir * step);
            else if (e.KeyCode == Keys.Home) _o.DragTo(0);
            else if (e.KeyCode == Keys.End) _o.DragTo(int.MaxValue / 2);
            else return;
            e.Handled = true;
            _o.SaveState();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            float t = _drag ? 1f : HoverT;
            bool v = _o._orient == Orientation.Vertical;
            float th = Dpi(1f) + t * Dpi(1f);
            var col = ColorX.Blend(c.Border, c.Primary, t);
            if (t > 0.01f)
            {
                using var br = new SolidBrush(ColorX.Alpha(c.Primary, (int)(22 * t)));
                g.FillRectangle(br, 0, 0, Width, Height);
            }
            using (var br = new SolidBrush(col))
            {
                if (v) g.FillRectangle(br, (Width - th) / 2f, 0, th, Height);
                else g.FillRectangle(br, 0, (Height - th) / 2f, Width, th);
            }
            if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 160), new RectangleF(0, 0, Width, Height), Dpi(2f), Dpi(1.5f));
        }

        protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
        string? IOndaAccessible.A11yDescription => null;
        AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
        string? IOndaAccessible.A11yDefaultAction => null;
        void IOndaAccessible.A11yDoDefaultAction() { }
        int IOndaAccessible.A11yChildCount => 0;
        OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
        void IOndaAccessible.A11yChildAction(int index) { }
#endif
        AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Separator;
        string IOndaAccessible.A11yName => _o.SplitterText;
        string? IOndaAccessible.A11yValue => _o.SplitterDistance.ToString(CultureInfo.CurrentCulture);
    }

    // ================= Daraltma düğmesi =================

    sealed class Chevron : OndaControl, IOndaAccessible
    {
        readonly OndaSplitContainer _o;

        public Chevron(OndaSplitContainer o) { _o = o; Cursor = Cursors.Hand; }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location)) _o.ToggleCollapse();
        }

        string Glyph
        {
            get
            {
                // Panel1 daralmışsa ok sağa/aşağı (açar); aksi halde sola/yukarı (Panel1'i daraltır ya da Panel2'yi geri açar)
                bool towardsP1 = _o._collapsed != 1;
                if (_o._orient == Orientation.Vertical) return towardsP1 ? "\uE76B" : "\uE76C";
                return towardsP1 ? "\uE70E" : "\uE70D";
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = C;
            var r = new RectangleF(0, 0, Width, Height);
            float rad = Math.Min(Width, Height) / 2f;
            Gfx.FillRound(g, c.Surface, r, rad);
            Gfx.DrawRound(g, ColorX.Blend(c.Border, c.Primary, HoverT), r, rad);
            Gfx.Text(g, Glyph, OndaTheme.IconFontSmall, ClientRectangle, ColorX.Blend(c.TextMuted, c.Primary, HoverT), Gfx.Center);
        }

        string Name_ => _o._collapsed != 0 ? _o.ExpandText : _o.CollapseText;

        protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
        string? IOndaAccessible.A11yValue => null;
        string? IOndaAccessible.A11yDescription => null;
        AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
        int IOndaAccessible.A11yChildCount => 0;
        OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
        void IOndaAccessible.A11yChildAction(int index) { }
#endif
        AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PushButton;
        string IOndaAccessible.A11yName => Name_;
        string? IOndaAccessible.A11yDefaultAction => Name_;
        void IOndaAccessible.A11yDoDefaultAction() => _o.ToggleCollapse();
    }
}

/// <summary>
/// Küçük "anahtar=değer" satır dosyası: bileşenlerin yerleşim durumunu (ayraç konumu vb.) saklar.
/// Yol enjekte edilebilir; bozuk dosya ve yazma hataları sessizce yok sayılır.
/// </summary>
internal sealed class OndaLayoutStore
{
    static readonly Dictionary<string, OndaLayoutStore> Stores = new(StringComparer.OrdinalIgnoreCase);
    readonly string _path;
    readonly object _lock = new();

    public OndaLayoutStore(string path) => _path = path;

    public string Path => _path;

    static string DefaultPath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onda", "layout.txt");

    /// <summary>Yola göre tek örnek (null: varsayılan dosya).</summary>
    public static OndaLayoutStore ForPath(string? path)
    {
        path = string.IsNullOrWhiteSpace(path) ? DefaultPath : path!;
        lock (Stores)
        {
            if (!Stores.TryGetValue(path, out var s)) Stores[path] = s = new OndaLayoutStore(path);
            return s;
        }
    }

    static string Clean(string s) => s.Replace('=', '_').Replace('\r', ' ').Replace('\n', ' ');

    public string? Get(string key)
    {
        lock (_lock) return Read().TryGetValue(Clean(key), out var v) ? v : null;
    }

    public void Set(string key, string value)
    {
        lock (_lock)
        {
            var d = Read();
            d[Clean(key)] = value.Replace('\r', ' ').Replace('\n', ' ');
            try
            {
                var dir = System.IO.Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllLines(_path, d.Select(kv => kv.Key + "=" + kv.Value));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    Dictionary<string, string> Read()
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (!File.Exists(_path)) return d;
            foreach (var line in File.ReadAllLines(_path))
            {
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                d[line.Substring(0, i)] = line.Substring(i + 1);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return d;
    }
}
