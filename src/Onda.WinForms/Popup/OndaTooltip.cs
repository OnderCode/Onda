using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>İpucunun öğeye göre yeri.</summary>
public enum OndaTooltipPlacement
{
    /// <summary>Balon öğenin altında ya da üstünde, sığdığı yerde açılır.</summary>
    Auto,
    /// <summary>Balon öğenin sağında açılır; sığmazsa otomatik yerleşime döner.</summary>
    Right,
}

/// <summary>
/// Modern ipucu: koyu yuvarlak balon, küçük ok, ~500 ms bekleme sonrası fade; isteğe bağlı başlık, açıklama ve kısayol.
/// Aynı anda tek ipucu görünür; standart ToolTip kullanılmaz.
/// </summary>
public static class OndaTooltip
{
    internal sealed record Request(Control Owner, Rectangle Area, string Text, string? Title, string? Shortcut, OndaTooltipPlacement Side);

    sealed class Info
    {
        public string Text = "", Title = "", Shortcut = "";
        public Control? Control;
        public EventHandler? Enter, Leave, Disposed;
        public MouseEventHandler? Down;
    }

    const int DefaultDelay = 500, FadeMs = 120;
    static readonly ConditionalWeakTable<Control, Info> Infos = new();
    // Durum arayüz iş parçacığına özeldir: zamanlayıcı ve pencere o iş parçacığına bağlıdır, başka bir iş parçacığındaki
    // kontrolün Hide çağrısı buradaki ipucunu kapatmamalı
    [ThreadStatic] static System.Windows.Forms.Timer? _showTimer, _fadeTimer;
    [ThreadStatic] static Request? _pending, _shown;
    [ThreadStatic] static OndaTooltipWindow? _win;
    [ThreadStatic] static long _lastHide;
    static readonly Stopwatch Clock = Stopwatch.StartNew();

    /// <summary>Test: gerçek pencere açmaz, fare/etkin pencere denetimi yapmaz.</summary>
    [ThreadStatic] internal static bool Headless;
    internal static Request? Pending => _pending;
    internal static Request? Shown => _shown;

    /// <summary>Kontrolün üzerine gelinince ipucu gösterir. Boş metin ipucunu kaldırır.</summary>
    public static void Set(Control control, string text, string? title = null, string? shortcut = null)
    {
        if (control == null) throw new ArgumentNullException(nameof(control));
        if (string.IsNullOrEmpty(text)) { Remove(control); return; }
        if (Infos.TryGetValue(control, out var info)) { info.Text = text; info.Title = title ?? ""; info.Shortcut = shortcut ?? ""; return; }
        info = new Info { Text = text, Title = title ?? "", Shortcut = shortcut ?? "", Control = control };
        var i = info;
        info.Enter = (_, _) => Show(control, control.ClientRectangle, i.Text, i.Title.Length > 0 ? i.Title : null, shortcut: i.Shortcut.Length > 0 ? i.Shortcut : null);
        info.Leave = (_, _) => HideFor(control);
        info.Down = (_, _) => HideFor(control);
        info.Disposed = (_, _) => Remove(control);
        control.MouseEnter += info.Enter; control.MouseLeave += info.Leave; control.MouseDown += info.Down; control.Disposed += info.Disposed;
        Infos.Add(control, info);
    }

    /// <summary><see cref="Set"/> ile verilen ipucunu kaldırır.</summary>
    public static void Remove(Control control)
    {
        if (control == null || !Infos.TryGetValue(control, out var info)) return;
        control.MouseEnter -= info.Enter; control.MouseLeave -= info.Leave; control.MouseDown -= info.Down; control.Disposed -= info.Disposed;
        Infos.Remove(control);
        HideFor(control);
    }

    /// <summary>
    /// Kontrol içindeki bir alan için ipucu ister (sahibi kendi MouseMove'unda çağırır). Aynı alan için tekrar çağrı bekleme süresini sıfırlamaz.
    /// </summary>
    public static void Show(Control owner, Rectangle area, string text, string? title = null, int delayMs = DefaultDelay,
        string? shortcut = null, OndaTooltipPlacement placement = OndaTooltipPlacement.Auto)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (string.IsNullOrEmpty(text)) { Hide(); return; }
        var req = new Request(owner, area, text, title, shortcut, placement);
        Show(req, delayMs);
    }

    static void Show(Request req, int delayMs)
    {
        if (_shown != null && _shown == req) return;
        if (_pending != null && _pending == req) return;
        HideWindow();
        _pending = req;
        bool warm = _lastHide != 0 && Clock.ElapsedMilliseconds - _lastHide < 300;
        int d = warm ? Math.Min(delayMs, 100) : delayMs;
        _showTimer ??= MakeTimer(DefaultDelay, (_, _) => Tick());
        _showTimer.Stop();
        _showTimer.Interval = Math.Max(1, d);
        _showTimer.Start();
    }

    static System.Windows.Forms.Timer MakeTimer(int ms, EventHandler tick)
    {
        var t = new System.Windows.Forms.Timer { Interval = ms };
        t.Tick += tick;
        return t;
    }

    /// <summary>İpucunu gizler ve bekleyen isteği iptal eder.</summary>
    public static void Hide()
    {
        _showTimer?.Stop();
        _pending = null;
        HideWindow();
    }

    static void HideFor(Control c)
    {
        if (_pending?.Owner == c || _shown?.Owner == c) Hide();
    }

    static void HideWindow()
    {
        _fadeTimer?.Stop();
        if (_shown != null) _lastHide = Clock.ElapsedMilliseconds;
        _shown = null;
        if (_win != null) { _win.Hide(); }
    }

    /// <summary>Bekleme dolunca (test için doğrudan çağrılabilir): bekleyen ipucunu gösterir.</summary>
    internal static void Tick()
    {
        _showTimer?.Stop();
        var r = _pending;
        _pending = null;
        if (r == null) return;
        if (!Headless)
        {
            var o = r.Owner;
            if (o.IsDisposed || !o.IsHandleCreated || !o.Visible || Form.ActiveForm == null) return;
            if (!o.RectangleToScreen(r.Area).Contains(Cursor.Position)) return;
        }
        _shown = r;
        if (Headless) return;
        _win ??= new OndaTooltipWindow();
        _win.Present(r);
        _fadeTimer ??= MakeTimer(15, (_, _) => FadeTick());
        _fade0 = Clock.ElapsedMilliseconds;
        _fadeTimer.Start();
    }

    [ThreadStatic] static long _fade0;

    static void FadeTick()
    {
        if (_win == null || _shown == null) { _fadeTimer?.Stop(); return; }
        float t = Math.Min(1f, (Clock.ElapsedMilliseconds - _fade0) / (float)FadeMs);
        _win.SetAlpha(t);
        if (t >= 1f) _fadeTimer?.Stop();
    }

    // ---------------- Yerleşim (saf hesap) ----------------

    internal enum Dir { Top, Bottom, Left }

    /// <summary>Balonun ekran konumu ve okun yeri. Dir.Top: ok balonun üstünde (balon alanın altında).</summary>
    internal static (Rectangle Bubble, int ArrowPos, Dir Dir) Place(Size bubble, Rectangle area, int anchorX, Rectangle wa, int gap, int arrowH, OndaTooltipPlacement side)
    {
        if (side == OndaTooltipPlacement.Right && area.Right + gap + arrowH + bubble.Width <= wa.Right)
        {
            int y = area.Top + (area.Height - bubble.Height) / 2;
            y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - bubble.Height));
            int ay = area.Top + area.Height / 2 - y;
            return (new Rectangle(area.Right + gap + arrowH, y, bubble.Width, bubble.Height), ay, Dir.Left);
        }
        int x = anchorX - bubble.Width / 2;
        x = Math.Max(wa.Left, Math.Min(x, wa.Right - bubble.Width));
        int below = area.Bottom + gap + arrowH;
        bool top = true;
        int by = below;
        if (below + bubble.Height > wa.Bottom && area.Top - gap - arrowH - bubble.Height >= wa.Top)
        { by = area.Top - gap - arrowH - bubble.Height; top = false; }
        int ax = anchorX - x;
        return (new Rectangle(x, by, bubble.Width, bubble.Height), ax, top ? Dir.Top : Dir.Bottom);
    }

    // ---------------- Çizim ----------------

    sealed class Layout
    {
        public Size Bubble;
        public Rectangle Title, Text, Chip;
        public int Pad, Radius, ArrowH, ArrowW, Margin;
    }

    static Layout Measure(Request r, int dpi)
    {
        int S(int px) => OndaDpi.ScaleFor(px, dpi);
        var L = new Layout { Pad = S(10), Radius = S(8), ArrowH = S(6), ArrowW = S(12), Margin = S(12) };
        using var bmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
        bmp.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();   // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala
        int maxW = S(280);
        int y = S(7), w = 0;
        if (!string.IsNullOrEmpty(r.Title))
        {
            var sz = g.MeasureString(r.Title, OndaTheme.FontSemibold, maxW, fmt);
            L.Title = new Rectangle(L.Pad, y, (int)Math.Ceiling(sz.Width) + 1, (int)Math.Ceiling(sz.Height));
            y += L.Title.Height + S(2); w = L.Title.Width;
        }
        var ts = g.MeasureString(r.Text, OndaTheme.Font, maxW, fmt);
        L.Text = new Rectangle(L.Pad, y, (int)Math.Ceiling(ts.Width) + 1, (int)Math.Ceiling(ts.Height));
        y += L.Text.Height; w = Math.Max(w, L.Text.Width);
        if (!string.IsNullOrEmpty(r.Shortcut))
        {
            var ks = g.MeasureString(r.Shortcut, OndaTheme.FontSmall, maxW, fmt);
            y += S(7);
            L.Chip = new Rectangle(L.Pad, y, (int)Math.Ceiling(ks.Width) + S(12), (int)Math.Ceiling(ks.Height) + S(4));
            y += L.Chip.Height; w = Math.Max(w, L.Chip.Width);
        }
        L.Bubble = new Size(w + L.Pad * 2, y + S(7));
        return L;
    }

    /// <summary>Balon + ok + gölgeyi saydam bitmap olarak çizer. Dönüş: bitmap ve balonun bitmap içindeki konumu.</summary>
    internal static Bitmap Render(string text, string? title, string? shortcut, Dir dir, int arrowPos, int dpi, out Point bubbleOrigin, out Size bubbleSize)
    {
        var req = new Request(null!, Rectangle.Empty, text, title, shortcut, OndaTooltipPlacement.Auto);
        var L = Measure(req, dpi);
        return RenderLayout(req, L, dir, arrowPos, dpi, out bubbleOrigin, out bubbleSize);
    }

    static Bitmap RenderLayout(Request r, Layout L, Dir dir, int arrowPos, int dpi, out Point origin, out Size bubbleSize)
    {
        var c = OndaTheme.Colors;
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        var bg = light ? ColorX.Blend(c.Text, Color.Black, 0.12f) : ColorX.Blend(c.Surface, Color.White, 0.16f);
        var fg = light ? Color.FromArgb(246, 247, 249) : c.Text;
        var muted = ColorX.Blend(fg, bg, 0.35f);
        int M = L.Margin, ah = L.ArrowH;
        origin = new Point(M + (dir == Dir.Left ? ah : 0), M + (dir == Dir.Top ? ah : 0));
        bubbleSize = L.Bubble;
        int W = L.Bubble.Width + M * 2 + (dir == Dir.Left ? ah : 0);
        int H = L.Bubble.Height + M * 2 + (dir != Dir.Left ? ah : 0);
        var bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
        bmp.SetResolution(dpi, dpi);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.Smooth();
        var br = new RectangleF(origin.X, origin.Y, L.Bubble.Width, L.Bubble.Height);
        // gölge: büyüyen yarı saydam katmanlar
        int layers = Math.Max(4, M / 2);
        for (int i = layers; i >= 1; i--)
        {
            float e = i * M / (float)layers * 0.9f;
            var sr = new RectangleF(br.X - e, br.Y - e + M * 0.3f, br.Width + e * 2, br.Height + e * 2);
            Gfx.FillRound(g, Color.FromArgb(light ? 7 : 12, 0, 0, 0), sr, L.Radius + e);
        }
        // balon + ok tek yol
        using var path = Gfx.Round(br, L.Radius);
        PointF[]? tri = null;
        float half = L.ArrowW / 2f;
        float ap = dir == Dir.Left ? MathX.Clamp(arrowPos, L.Radius + half, L.Bubble.Height - L.Radius - half) : MathX.Clamp(arrowPos, L.Radius + half, L.Bubble.Width - L.Radius - half);
        if (dir == Dir.Top) tri = new[] { new PointF(br.X + ap - half, br.Y + 0.5f), new PointF(br.X + ap, br.Y - ah), new PointF(br.X + ap + half, br.Y + 0.5f) };
        else if (dir == Dir.Bottom) tri = new[] { new PointF(br.X + ap - half, br.Bottom - 0.5f), new PointF(br.X + ap, br.Bottom + ah), new PointF(br.X + ap + half, br.Bottom - 0.5f) };
        else tri = new[] { new PointF(br.X + 0.5f, br.Y + ap - half), new PointF(br.X - ah, br.Y + ap), new PointF(br.X + 0.5f, br.Y + ap + half) };
        using (var b = new SolidBrush(bg)) { g.FillPath(b, path); g.FillPolygon(b, tri); }
        if (!light) using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255))) g.DrawPath(pen, path);

        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();   // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala
        var org = origin;
        PointF P(Rectangle rc) => new(org.X + rc.X, org.Y + rc.Y);
        if (!string.IsNullOrEmpty(r.Title))
            using (var b = new SolidBrush(fg)) g.DrawString(r.Title, OndaTheme.FontSemibold, b, new RectangleF(P(L.Title), new SizeF(L.Title.Width + 4, L.Title.Height + 2)), fmt);
        using (var b = new SolidBrush(string.IsNullOrEmpty(r.Title) ? fg : ColorX.Blend(fg, bg, 0.12f)))
            g.DrawString(r.Text, OndaTheme.Font, b, new RectangleF(P(L.Text), new SizeF(L.Text.Width + 4, L.Text.Height + 2)), fmt);
        if (!string.IsNullOrEmpty(r.Shortcut))
        {
            var cp = P(L.Chip);
            Gfx.FillRound(g, Color.FromArgb(light ? 38 : 30, 255, 255, 255), new RectangleF(cp.X, cp.Y, L.Chip.Width, L.Chip.Height), OndaDpi.ScaleFor(4f, dpi));
            using var b = new SolidBrush(muted.A == 255 ? ColorX.Blend(fg, bg, 0.1f) : fg);
            g.DrawString(r.Shortcut, OndaTheme.FontSmall, b, new RectangleF(cp.X + OndaDpi.ScaleFor(6, dpi), cp.Y + OndaDpi.ScaleFor(2, dpi), L.Chip.Width, L.Chip.Height), fmt);
        }
        return bmp;
    }

    // ---------------- Pencere ----------------

    sealed class OndaTooltipWindow : Form
    {
        Bitmap? _bmp;
        Point _loc;
        int _alpha;

        public OndaTooltipWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // LAYERED | TRANSPARENT (fareyi geçirir) | NOACTIVATE | TOOLWINDOW | TOPMOST
                cp.ExStyle |= 0x80000 | 0x20 | 0x08000000 | 0x80 | 0x8;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }
            base.WndProc(ref m);
        }

        public void Present(Request r)
        {
            int dpi = r.Owner.DeviceDpi;
            var L = Measure(r, dpi);
            var scr = r.Owner.RectangleToScreen(r.Area);
            var wa = Screen.FromRectangle(scr).WorkingArea;
            int ax = r.Area.Width > OndaDpi.ScaleFor(200, dpi) ? Cursor.Position.X : scr.Left + scr.Width / 2;
            int gap = OndaDpi.ScaleFor(6, dpi);
            var p = Place(L.Bubble, scr, ax, wa, gap, L.ArrowH, r.Side);
            _bmp?.Dispose();
            _bmp = RenderLayout(r, L, p.Dir, p.ArrowPos, dpi, out var origin, out _);
            _loc = new Point(p.Bubble.X - origin.X, p.Bubble.Y - origin.Y);
            _alpha = 0;
            Bounds = new Rectangle(_loc, _bmp.Size);
            if (!Visible) Show();
            Update(0);
        }

        public void SetAlpha(float t) { _alpha = (int)(255 * Animator.EaseOut(t)); Update(_alpha); }

        void Update(int alpha)
        {
            if (_bmp == null || !IsHandleCreated) return;
            IntPtr screenDc = GetDC(IntPtr.Zero), memDc = CreateCompatibleDC(screenDc), hBmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBmp = _bmp.GetHbitmap(Color.FromArgb(0));
                old = SelectObject(memDc, hBmp);
                var size = _bmp.Size; var src = Point.Empty; var dst = _loc;
                var blend = new BLEND { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = (byte)alpha, AlphaFormat = 1 };
                UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, 2);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
                if (hBmp != IntPtr.Zero) { SelectObject(memDc, old); DeleteObject(hBmp); }
                DeleteDC(memDc);
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) _bmp?.Dispose(); base.Dispose(disposing); }

        [StructLayout(LayoutKind.Sequential)] struct BLEND { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, int crKey, ref BLEND pblend, int dwFlags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr ho);
    }
}
