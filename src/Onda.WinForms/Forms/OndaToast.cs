namespace Onda;

/// <summary>
/// Ekranın sağ altında beliren, odak çalmayan bildirimler.
/// <c>OndaToast.Success("Kayıt başarılı.");</c>
/// </summary>
public static class OndaToast
{
    static readonly List<ToastForm> Open = new();
    const int Gap = 10, Margin = 16;

    public static void Show(string message, OndaMessageKind kind = OndaMessageKind.Info, string? title = null, int durationMs = 3200)
    {
        title ??= kind switch
        {
            OndaMessageKind.Success => "Başarılı",
            OndaMessageKind.Warning => "Uyarı",
            OndaMessageKind.Error => "Hata",
            OndaMessageKind.Question => "Soru",
            _ => "Bilgi",
        };
        var t = new ToastForm(title, message, kind, durationMs);
        t.FormClosed += (_, _) => { Open.Remove(t); Reflow(); };
        Open.Add(t);
        Reflow();
        t.Show();
    }

    public static void Success(string message, string? title = null) => Show(message, OndaMessageKind.Success, title);
    public static void Info(string message, string? title = null) => Show(message, OndaMessageKind.Info, title);
    public static void Warning(string message, string? title = null) => Show(message, OndaMessageKind.Warning, title);
    public static void Error(string message, string? title = null) => Show(message, OndaMessageKind.Error, title, 5000);

    static void Reflow()
    {
        var host = Form.ActiveForm;
        var wa = (host != null ? Screen.FromControl(host) : Screen.PrimaryScreen!).WorkingArea;
        int y = wa.Bottom - Margin;
        for (int i = Open.Count - 1; i >= 0; i--)
        {
            var t = Open[i];
            y -= t.Height;
            t.Location = new Point(wa.Right - Margin - t.Width, y);
            y -= Gap;
        }
    }

    sealed class ToastForm : Form
    {
        const int W = 360, Pad = 14, IconBox = 32;
        readonly string _title, _message;
        readonly OndaMessageKind _kind;
        readonly int _msgH, _duration;
        readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
        int _phase, _elapsed; // 0: beliriyor, 1: bekliyor, 2: kayboluyor

        public ToastForm(string title, string message, OndaMessageKind kind, int duration)
        {
            _title = title; _message = message; _kind = kind; _duration = duration;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Opacity = 0;
            BackColor = OndaTheme.Colors.Surface;

            int textW = W - Pad * 3 - IconBox;
            _msgH = TextRenderer.MeasureText(message, OndaTheme.Font, new Size(textW, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            Size = new Size(W, Math.Max(64, Pad + 20 + _msgH + Pad));

            _timer.Tick += Tick;
            Click += (_, _) => _phase = 2;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80 | 0x8; // NOACTIVATE | TOOLWINDOW | TOPMOST
                cp.ClassStyle |= 0x20000;              // gölge
                return cp;
            }
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); _timer.Start(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 3); }

        void Tick(object? s, EventArgs e)
        {
            switch (_phase)
            {
                case 0:
                    Opacity = Math.Min(1, Opacity + 0.12);
                    if (Opacity >= 1) _phase = 1;
                    break;
                case 1:
                    _elapsed += _timer.Interval;
                    if (_elapsed >= _duration && !Bounds.Contains(Cursor.Position)) _phase = 2;
                    break;
                default:
                    Opacity -= 0.1;
                    if (Opacity <= 0.02) { _timer.Stop(); Close(); }
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Smooth();
            var c = OndaTheme.Colors;
            var (glyph, color) = OndaMessageBox.Visual(_kind);

            using (var p = new Pen(c.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(color)) g.FillRectangle(b, 0, 0, 4, Height);

            Gfx.FillRound(g, ColorX.Alpha(color, 36), new RectangleF(Pad + 2, Pad, IconBox, IconBox), 8);
            Gfx.Text(g, glyph, OndaTheme.IconFont, new Rectangle(Pad + 2, Pad, IconBox, IconBox), color, Gfx.Center);

            int tx = Pad * 2 + IconBox;
            Gfx.Text(g, _title, OndaTheme.FontSemibold, new Rectangle(tx, Pad - 2, Width - tx - Pad, 20), c.Text);
            TextRenderer.DrawText(g, _message, OndaTheme.Font, new Rectangle(tx, Pad + 18, Width - tx - Pad, _msgH + 4), c.TextMuted, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
