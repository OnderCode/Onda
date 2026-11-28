using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>
/// Diyalog hareketi: sahibi pencereyi karartan perde ve açılırken %96 → %100 ölçek + belirme.
/// Ölçek animasyonu gerçek pencereyi yeniden boyutlandırmaz; pencerenin görüntüsü (anlık görüntü)
/// ölçeklenerek gösterilir, bitince gerçek pencere açılır.
/// </summary>
internal static class OndaDialogMotion
{
    public const int DurationMs = 150;
    public const float StartScale = 0.96f;

    /// <summary>t (0..1) anındaki ölçek.</summary>
    public static float Scale(float t) => StartScale + (1f - StartScale) * OndaMotion.EaseOut(t);

    /// <summary>Karartma perdesinin son saydamlığı.</summary>
    public static double DimOpacity(OndaThemeMode mode) => mode == OndaThemeMode.Dark ? 0.50 : 0.32;

    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    static Form? OwnerOf(Form dialog)
    {
        if (dialog.Owner != null) return dialog.Owner;
        var h = GetWindow(dialog.Handle, 4); // GW_OWNER
        if (h == IntPtr.Zero) return null;
        var root = GetAncestor(h, 2);        // GA_ROOT
        return Control.FromHandle(root == IntPtr.Zero ? h : root) as Form;
    }

    /// <summary>Pencere gösterilince çağrılır (OndaForm.OnShown).</summary>
    public static void Begin(OndaForm f)
    {
        bool animate = f.AnimateOpen && f.Opacity < 0.01 && OndaMotion.On;
        DimForm? dim = null;
        if (f.DimOwner && f.Modal && OwnerOf(f) is { } owner && owner.Visible && owner.WindowState != FormWindowState.Minimized)
        {
            dim = new DimForm(owner);
            dim.Show(owner);
            SetWindowPos(dim.Handle, f.Handle, 0, 0, 0, 0, 0x1 | 0x2 | 0x10); // NOSIZE | NOMOVE | NOACTIVATE: diyaloğun hemen altı
            f.FormClosed += (_, _) => dim.FadeOutAndClose();
        }

        if (!animate)
        {
            if (f.AnimateOpen && f.Opacity < 0.01) f.Opacity = 1;
            dim?.FadeIn(false);
            return;
        }

        var full = f.Bounds;
        Bitmap bmp;
        try
        {
            bmp = new Bitmap(full.Width, full.Height);
            f.DrawToBitmap(bmp, new Rectangle(Point.Empty, full.Size));
        }
        catch { f.Opacity = 1; dim?.FadeIn(false); return; }

        var host = new SnapshotForm(bmp, full);
        host.Show(f);
        dim?.FadeIn(true);

        var sw = Stopwatch.StartNew();
        var timer = new System.Windows.Forms.Timer { Interval = 15 };
        void Finish()
        {
            timer.Stop(); timer.Dispose();
            if (!f.IsDisposed) f.Opacity = 1;
            host.Close(); host.Dispose();
        }
        timer.Tick += (_, _) =>
        {
            if (f.IsDisposed) { Finish(); return; }
            float t = MathX.Clamp((float)sw.ElapsedMilliseconds / DurationMs, 0f, 1f);
            float s = Scale(t);
            int w = (int)Math.Round(full.Width * s), h = (int)Math.Round(full.Height * s);
            host.SetBounds(full.X + (full.Width - w) / 2, full.Y + (full.Height - h) / 2, w, h);
            host.Opacity = OndaMotion.EaseOut(t);
            if (t >= 1f) Finish();
        };
        timer.Start();
    }

    /// <summary>Sahibin üstünü örten yarı saydam karartma.</summary>
    sealed class DimForm : Form
    {
        readonly double _target = DimOpacity(OndaTheme.Mode);
        readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
        readonly Stopwatch _sw = new();
        double _from, _to;
        bool _closing;

        public DimForm(Form owner)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = owner.Bounds;
            BackColor = Color.Black;
            Opacity = 0;
            _timer.Tick += (_, _) =>
            {
                double t = Math.Min(1.0, _sw.ElapsedMilliseconds / (double)DurationMs);
                Opacity = _from + (_to - _from) * OndaMotion.EaseOut((float)t);
                if (t >= 1.0) { _timer.Stop(); if (_closing) { Close(); Dispose(); } }
            };
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80; return cp; } // NOACTIVATE | TOOLWINDOW
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 2); }

        public void FadeIn(bool animated)
        {
            if (!animated) { Opacity = _target; return; }
            _from = 0; _to = _target; _sw.Restart(); _timer.Start();
        }

        public void FadeOutAndClose()
        {
            if (_closing || IsDisposed) return;
            _closing = true;
            if (!OndaMotion.On) { Close(); Dispose(); return; }
            _from = Opacity; _to = 0; _sw.Restart(); _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Açılış sırasında ölçeklenerek gösterilen pencere görüntüsü.</summary>
    sealed class SnapshotForm : Form
    {
        readonly Bitmap _bmp;

        public SnapshotForm(Bitmap bmp, Rectangle bounds)
        {
            _bmp = bmp;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            Opacity = 0;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80; cp.ClassStyle |= 0x20000; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 2); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            e.Graphics.DrawImage(_bmp, ClientRectangle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _bmp.Dispose();
            base.Dispose(disposing);
        }
    }
}
