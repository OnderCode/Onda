using System.Runtime.InteropServices;

namespace Onda;

// Kaşenin formun üstündeki görüntüsü. WinForms'ta bir kontrolün üstüne başka kontrol saydam duramaz: her kaşe, formu izleyen,
// saydam ve tıklanmayan ayrı bir penceredir.
internal sealed partial class StampEngine
{
    const int TickMs = 50, RescanMs = 400, PressMs = 170, TypingMs = 2500;

    /// <summary>Ekrandaki bir kaşe.</summary>
    internal sealed class View : IDisposable
    {
        public Control Root = null!;
        public OndaStampMark Mark = null!;
        public bool Ghost;
        public float Alpha = -1;
        public Bitmap? Full;
        public string Look = "";
        public Rectangle Crop = new(-1, 0, 0, 0); // bitmap'in ekranda görünen parçası
        public OndaLayeredWindow? Window;

        /// <summary>Kaşenin ekrandaki yeri; görünmüyorsa boş.</summary>
        public Rectangle Shown;

        public void Hide() { Shown = Rectangle.Empty; if (Window is { IsDisposed: false, Visible: true }) Window.Hide(); }
        public void Dispose() { Full?.Dispose(); Full = null; if (Window is { IsDisposed: false }) Window.Dispose(); Window = null; Shown = Rectangle.Empty; }
    }

    readonly List<View> _views = new();
    readonly HashSet<Control> _watched = new();
    System.Windows.Forms.Timer? _timer;
    bool _rescan, _syncing;
    int _scannedAt, _typedAt = int.MinValue, _pressedAt;
    string _pressed = "";

    internal IReadOnlyList<View> Views => _views;

    void StartTimer()
    {
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = TickMs };
            _timer.Tick += (_, _) => Tick();
        }
        _timer.Start();
    }

    internal void Tick()
    {
        if (!Enabled) { _timer?.Stop(); return; }
        if (_loading is { IsCompleted: true }) FinishLoad();
        if (_placing is { } p && (p.Root.IsDisposed || !p.Root.Visible || Active() == null)) CancelPlacing();
        if (unchecked(Ticks() - _scannedAt) is < 0 or >= RescanMs) _rescan = true;
        Sync();
        if (_loading == null && _placing == null && _book.Count == 0) _timer?.Stop();
    }

    void ClearViews()
    {
        foreach (var v in _views) v.Dispose();
        _views.Clear();
        foreach (var c in _watched) Unwatch(c);
        _watched.Clear();
        _timer?.Dispose();
        _timer = null;
    }

    // ---------------- Kaydı gösteren yerler ----------------

    /// <summary>Penceredeki görünen kayıt formları. Aynı kaydı gösteren iç panel ayrıca sayılmaz.</summary>
    static IEnumerable<(Control Root, string Type, string Key)> Roots(Control c, (string, string)? outer = null)
    {
        if (TrailEngine.Current.ObjectAt(c) is { } record)
        {
            bool isNew = c is IOndaTrailRecord { IsNewRecord: true };
            var id = isNew ? null : IdOf(record);
            if (id is var (type, key) && id != outer) yield return (c, type, key);
            outer = id;
        }
        if (c is OndaGrid) yield break;
        foreach (Control child in c.Controls)
            if (child.Visible) foreach (var r in Roots(child, outer)) yield return r;
    }

    void Scan()
    {
        _rescan = false;
        _scannedAt = Ticks();
        var want = new List<(Control Root, OndaStampMark Mark)>();
        if (_book.Count > 0)
            // .NET Framework, penceresi yeniden oluşturulan formu (sağdan sola geçiş) OpenForms'tan düşürür: bilinenler de taranır
            foreach (var f in TrailEngine.MyForms().Union(_watched.OfType<Form>().Where(f => !f.IsDisposed)))
                if (f.TopLevel && f.Visible && f is not (OndaPopup or OndaLayeredWindow))
                    foreach (var (root, type, key) in Roots(f))
                        foreach (var m in _book.For(type, key)) want.Add((root, m));
        for (int i = _views.Count - 1; i >= 0; i--)
            if (!want.Any(w => w.Root == _views[i].Root && w.Mark == _views[i].Mark)) { _views[i].Dispose(); _views.RemoveAt(i); }
        foreach (var (root, mark) in want)
        {
            if (_views.Any(v => v.Root == root && v.Mark == mark)) continue;
            _views.Add(new View { Root = root, Mark = mark });
            Watch(root);
            if (root.TopLevelControl is { } top) Watch(top);
            if (mark.Id != _pressed && Active() == root.FindForm()) Say(Read(mark));
        }
        foreach (var c in _watched.Where(c => c.IsDisposed).ToList()) _watched.Remove(c);
        if (_views.Count > 0) StartTimer();
    }

    // Zamanlayıcıyı beklemeden: pencere sürüklenirken kaşe geride kalmasın
    void Watch(Control c)
    {
        if (!_watched.Add(c)) return;
        c.LocationChanged += OnMoved; c.SizeChanged += OnMoved; c.VisibleChanged += OnMoved;
    }

    void Unwatch(Control c) { c.LocationChanged -= OnMoved; c.SizeChanged -= OnMoved; c.VisibleChanged -= OnMoved; }

    void OnMoved(object? sender, EventArgs e) { if (Enabled) Sync(); }

    // ---------------- Yer ----------------

    /// <summary>Kaşenin gezebileceği alan (ekran); kayan formda içeriğin tamamıdır.</summary>
    static Rectangle Area(Control root) => root.RectangleToScreen(root.DisplayRectangle);

    /// <summary>Formun ekranda gerçekten görünen parçası.</summary>
    static Rectangle VisibleArea(Control root)
    {
        var r = root.RectangleToScreen(root.ClientRectangle);
        for (var p = root.Parent; p != null; p = p.Parent) r = Rectangle.Intersect(r, p.RectangleToScreen(p.ClientRectangle));
        return r;
    }

    static (double X, double Y) Clamp(View v, double x, double y)
    {
        var a = Area(v.Root);
        // yarısı dışarıda kalan kaşe okunmaz
        double hx = Math.Min(0.5, (v.Full?.Width ?? 0) / 2.0 / Math.Max(1, a.Width)), hy = Math.Min(0.5, (v.Full?.Height ?? 0) / 2.0 / Math.Max(1, a.Height));
        return (Math.Min(1 - hx, Math.Max(hx, StampBook.Unit(x))), Math.Min(1 - hy, Math.Max(hy, StampBook.Unit(y))));
    }

    /// <summary>Kaşeleri formların şu anki yerine getirir.</summary>
    internal void Sync()
    {
        if (_syncing) return; // pencere açmak ileti işletebilir
        _syncing = true;
        try
        {
            if (_rescan) Scan();
            bool moving = false;
            foreach (var v in _views.ToList()) moving |= Draw(v);
            if (_placing is { } p) Draw(p.Ghost);
            if (_timer != null) _timer.Interval = moving ? OndaMotion.FrameMs : TickMs;
        }
        finally { _syncing = false; }
    }

    /// <summary>Kaşeyi yerleştirir; hareketi sürüyorsa true.</summary>
    bool Draw(View v)
    {
        var root = v.Root;
        if (root.IsDisposed || !root.Visible || root.TopLevelControl is not Form { IsHandleCreated: true } form
            || form.WindowState == FormWindowState.Minimized || form.Opacity < 0.01) { v.Hide(); return false; }
        var area = Area(root);
        if (area.Width < 40 || area.Height < 30) { v.Hide(); return false; }

        bool fresh = Look(v, root, area);
        var full = v.Full!;
        var (x, y) = Clamp(v, v.Mark.X, v.Mark.Y);
        if (root.RightToLeft == RightToLeft.Yes) x = 1 - x;
        var at = new Rectangle((int)Math.Round(area.X + x * area.Width - full.Width / 2.0), (int)Math.Round(area.Y + y * area.Height - full.Height / 2.0), full.Width, full.Height);

        // basılırken büyükten küçüğe iner
        float press = v.Mark.Id == _pressed && OndaMotion.On ? MathX.Clamp(unchecked(Ticks() - _pressedAt) / (float)PressMs, 0f, 1f) : 1f;
        if (press >= 1f && v.Mark.Id == _pressed) _pressed = "";
        var bmp = full;
        Bitmap? big = null;
        if (press < 1f)
        {
            float k = 1.45f - 0.45f * OndaMotion.EaseIn(press);
            big = new Bitmap((int)(full.Width * k), (int)(full.Height * k), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(big)) g.DrawImage(full, 0, 0, big.Width, big.Height);
            at = new Rectangle(at.X - (big.Width - full.Width) / 2, at.Y - (big.Height - full.Height) / 2, big.Width, big.Height);
            bmp = big;
        }
        try
        {
            var seen = Rectangle.Intersect(at, VisibleArea(root));
            if (seen.Width <= 0 || seen.Height <= 0) { v.Hide(); return press < 1f; }
            var crop = new Rectangle(seen.X - at.X, seen.Y - at.Y, seen.Width, seen.Height);
            float alpha = v.Ghost ? 0.8f : Fade(v, at, press);

            if (v.Window is not { IsDisposed: false }) { v.Window = new OndaLayeredWindow(clickThrough: true, topMost: false); _ = v.Window.Handle; v.Crop = new Rectangle(-1, 0, 0, 0); }
            if (fresh || big != null || crop != v.Crop)
            {
                if (crop.Size == bmp.Size) v.Window.SetBitmap(bmp);
                else using (var part = bmp.Clone(crop, bmp.PixelFormat)) v.Window.SetBitmap(part);
                v.Crop = big != null ? new Rectangle(-1, 0, 0, 0) : crop;
            }
            if (!v.Window.Visible || v.Window.Owner != form)
            {
                if (v.Window.Visible) v.Window.Hide();
                v.Window.Show(form);
                // sonradan gelen kaşe, formun üstünde açık duran öteki pencereleri örtmesin: formun hemen üstüne girer
                var above = GetWindow(form.Handle, 3); // GW_HWNDPREV
                if (above != IntPtr.Zero && above != v.Window.Handle) SetWindowPos(v.Window.Handle, above, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); // NOSIZE | NOMOVE | NOACTIVATE
            }
            v.Shown = seen;
            v.Window.Present(seen.Location, (int)(255 * alpha));
            return press < 1f;
        }
        finally { big?.Dispose(); }
    }

    /// <summary>Kaşenin görüntüsünü gerekiyorsa yeniden çizer (tema, ölçek, form boyu değişti).</summary>
    bool Look(View v, Control root, Rectangle area)
    {
        int dpi = root.DeviceDpi;
        bool rtl = root.RightToLeft == RightToLeft.Yes;
        var ink = InkOf(v.Mark.Name);
        string line = ByLine(v.Mark), hint = v.Ghost ? OndaStrings.Current.StampPlaceHint : "";
        // dar formda kaşe küçülür; her pikselde yeniden çizmemek için kademeli
        float fit = Math.Min(1f, Math.Min(area.Width / (float)OndaDpi.ScaleFor(260, dpi), area.Height / (float)OndaDpi.ScaleFor(130, dpi)));
        float scale = Math.Max(0.5f, (float)Math.Floor(fit * 10) / 10);
        string look = string.Join("|", dpi, scale, rtl, ink.ToArgb(), OndaTheme.Mode, OndaTheme.Colors.Surface.ToArgb(), OndaTheme.FontSemibold.Name, v.Mark.Name, line, hint);
        if (v.Full != null && look == v.Look) return false;
        v.Full?.Dispose();
        v.Full = StampPaint.Render(v.Mark.Name, line, ink, dpi, scale, StampPaint.Seed(v.Mark.Id), rtl, hint);
        v.Look = look;
        return true;
    }

    /// <summary>Fare yaklaşınca ya da altındaki alana yazılırken kaşe solar: altındaki okunur.</summary>
    float Fade(View v, Rectangle at, float press)
    {
        if (press < 1f) { v.Alpha = 1f; return 0.35f + 0.65f * press; }
        float to = 1f;
        if (Active() != null && at.Contains(Mouse())) to = 0.12f;
        else if (_typedAt != int.MinValue && unchecked(Ticks() - _typedAt) is >= 0 and < TypingMs
            && TrailEngine.FieldOf(Focused()) is { IsHandleCreated: true } field && v.Root.Contains(field) && field.RectangleToScreen(field.ClientRectangle).IntersectsWith(at)) to = 0.25f;
        v.Alpha = v.Alpha < 0 || !OndaMotion.On || Math.Abs(to - v.Alpha) < 0.05f ? to : v.Alpha + (to - v.Alpha) * 0.45f;
        return v.Alpha;
    }

    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
