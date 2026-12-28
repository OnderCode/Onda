using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Onda;

// Kartın çizimi, yeri ve hareketi. Kart saydam bir pencereye bitmap olarak basılır; içerik değişmedikçe yeniden çizilmez.
public sealed partial class OndaPeek
{
    /// <summary>Okun kartın hangi kenarında olduğu.</summary>
    internal enum ArrowSide { Left, Right }

    OndaLayeredWindow? _win;
    Bitmap? _bmp, _inWindow;    // _inWindow: pencereye yüklenmiş olan (taşırken yeniden yüklenmez)
    Size _cardSize;             // gölgesiz kart (cihaz pikseli)
    ArrowSide _side;
    int _arrow = -1;
    OndaPalette? _drawnWith;
    Point _target;              // pencerenin varacağı yer
    float _fromY;
    readonly Tween _show = new(), _move = new(1f);
    bool _hiding;

    static int Margin(int dpi) => OndaDpi.ScaleFor(18, dpi);

    /// <summary>Kartın ekrandaki yeri: tablo genişse satırın son kolonlarının üstünde, darsa tablonun yanında.</summary>
    internal static (Rectangle Card, ArrowSide Side, int Arrow) Place(Size card, Rectangle data, int rowY, Rectangle wa, int gap, bool rtl)
    {
        // sağdan sola: aynı hesap yansıtılmış koordinatta yapılır
        if (rtl)
        {
            Rectangle M(Rectangle r) => new(-r.Right, r.Y, r.Width, r.Height);
            var p = Place(card, M(data), rowY, M(wa), gap, false);
            return (M(p.Card), p.Side == ArrowSide.Left ? ArrowSide.Right : ArrowSide.Left, p.Arrow);
        }
        int x; var side = ArrowSide.Left;
        if (data.Width >= card.Width * 8 / 5) x = data.Right - card.Width - gap;
        else if (data.Right + gap + card.Width <= wa.Right) x = data.Right + gap;
        else if (data.Left - gap - card.Width >= wa.Left) { x = data.Left - gap - card.Width; side = ArrowSide.Right; }
        else x = data.Right - card.Width - gap;
        x = Math.Max(wa.Left, Math.Min(x, wa.Right - card.Width));
        int y = rowY - card.Height / 2;
        if (card.Height <= data.Height) y = MathX.Clamp(y, data.Top, data.Bottom - card.Height);
        y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - card.Height));
        return (new Rectangle(x, y, card.Width, card.Height), side, rowY - y);
    }

    // ---------------- Pencere ve hareket ----------------

    // Kart, sahibi olan formla birlikte atılır (WinForms sahip olunan pencereleri kapatır): atılmış pencere yeniden kullanılmaz.
    void DropDeadWindow()
    {
        if (_win is not { IsDisposed: true }) return;
        _win = null;
        _inWindow = null;
        _hiding = false;
        _anim?.Stop();
    }

    void ShowContent(bool moved)
    {
        DropDeadWindow();
        if (Headless || _content == null || _grid is not { IsHandleCreated: true } g || !g.Visible) return;
        bool fresh = _win is not { Visible: true } || _hiding;
        float y = CurrentY();
        _arrow = -1; // yeniden çiz
        if (!Locate()) return;
        _win ??= new OndaLayeredWindow(clickThrough: false, topMost: false);
        if (fresh)
        {
            _hiding = false;
            _show.Snap(0f); _show.To(1f, OpenMs);
            _move.Snap(1f);
            if (!_win.Visible) { if (_form != null) _win.Show(_form); else _win.Show(); }
        }
        else if (moved && Math.Abs(y - _target.Y) > 1) { _fromY = y; _move.Snap(0f); _move.To(1f, MoveMs); }
        Frame();
        if (!_show.Done || !_move.Done) StartAnim();
    }

    float CurrentY() => _move.Done ? _target.Y : OndaMotion.Lerp(_fromY, _target.Y, _move.Value);

    // Satır kaydıysa kart da kayar.
    void Follow()
    {
        DropDeadWindow();
        if (Headless || _content == null || _win is not { Visible: true } || _hiding) return;
        var before = _target; var arrow = _arrow;
        if (Locate() && (before != _target || arrow != _arrow)) Frame();
    }

    void Redraw() { if (_open) ShowContent(moved: false); }

    // Yeri hesaplar; okun yeri, tema ya da içerik değiştiyse kartı yeniden çizer.
    bool Locate()
    {
        var g = _grid!;
        if (g.SelectedRowBounds() is not { } row) return false;
        int dpi = g.DeviceDpi;
        bool rtl = g.RightToLeft == RightToLeft.Yes;
        bool stale = _bmp == null || _arrow < 0 || !ReferenceEquals(_drawnWith, OndaTheme.Colors);
        if (stale) _cardSize = Measure(_content!, OndaDpi.ScaleFor(_cardWidth, dpi), dpi, Hint()).Size;
        var data = g.RectangleToScreen(g.DataArea);
        int rowY = g.PointToScreen(new Point(0, row.Y + row.Height / 2)).Y;
        var p = Place(_cardSize, data, rowY, Screen.FromControl(g).WorkingArea, OndaDpi.ScaleFor(14, dpi), rtl);
        if (stale || p.Arrow != _arrow || p.Side != _side)
        {
            _bmp?.Dispose();
            _bmp = Render(_content!, OndaDpi.ScaleFor(_cardWidth, dpi), dpi, rtl, p.Side, p.Arrow, Hint());
            _drawnWith = OndaTheme.Colors;
            _inWindow = null;
        }
        _side = p.Side; _arrow = p.Arrow;
        int m = Margin(dpi);
        _target = new Point(p.Card.X - m, p.Card.Y - m);
        return true;
    }

    void StartAnim()
    {
        if (_anim == null) { _anim = new System.Windows.Forms.Timer { Interval = 15 }; _anim.Tick += (_, _) => Tick(); }
        _last = Watch.ElapsedMilliseconds;
        _anim.Start();
    }

    long _last;

    void Tick()
    {
        DropDeadWindow();
        if (_win == null) { _anim!.Stop(); return; }
        long now = Watch.ElapsedMilliseconds;
        int ms = (int)Math.Max(1, now - _last);
        _last = now;
        bool more = _show.Advance(ms) | _move.Advance(ms);
        Frame();
        if (more) return;
        _anim!.Stop();
        if (_hiding) { _hiding = false; _win.Hide(); }
    }

    // Açılırken kart okun ucundan büyür; sonrasında yalnız taşınır.
    void Frame()
    {
        if (_win == null || _bmp == null) return;
        float t = _show.Value;
        var at = new Point(_target.X, (int)Math.Round(CurrentY()));
        if (_hiding || t >= 1f)
        {
            if (!ReferenceEquals(_inWindow, _bmp)) _win.SetBitmap(_bmp);
            _inWindow = _bmp;
        }
        else
        {
            using var f = new Bitmap(_bmp.Width, _bmp.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(f))
            {
                float s = 0.88f + 0.12f * t;
                float ax = _side == ArrowSide.Left ? 0 : _bmp.Width, ay = Margin(_grid?.DeviceDpi ?? 96) + _arrow;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(_bmp, new RectangleF(ax - ax * s, ay - ay * s, _bmp.Width * s, _bmp.Height * s),
                    new RectangleF(0, 0, _bmp.Width, _bmp.Height), GraphicsUnit.Pixel);
            }
            _win.SetBitmap(f);
            _inWindow = null;
        }
        _win.Present(at, (int)(255 * MathX.Clamp(t, 0f, 1f)));
    }

    void HideWindow()
    {
        DropDeadWindow();
        if (_win is not { Visible: true } || _hiding) return;
        _show.To(0f, CloseMs, OndaMotion.Linear);
        if (_show.Done) { _anim?.Stop(); _win.Hide(); return; }
        _hiding = true;
        StartAnim();
    }

    void DisposeWindow()
    {
        _anim?.Dispose(); _win?.Dispose(); _bmp?.Dispose();
        _anim = null; _win = null; _bmp = null;
    }

    string Hint()
    {
        var s = OndaStrings.Current;
        const string dot = "  ·  ";
        if (_held) return s.PeekHintMove + dot + s.PeekHintRelease;
        return s.PeekHintMove + dot + (OpenRequested != null ? s.PeekHintOpen + dot : "") + s.PeekHintClose;
    }

    // ---------------- Çizim ----------------

    internal sealed class PeekLayout
    {
        public Size Size;
        public Rectangle Title, Subtitle, Badge, Note, More, Hint;
        public int Divider, HintDivider;
        public List<(Rectangle Label, Rectangle Value)> Lines = new();
    }

    internal static Graphics TextGraphics(Bitmap bmp, int dpi)
    {
        bmp.SetResolution(dpi, dpi);
        var g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; // saydam bitmap'te ClearType kenarları bozar
        return g;
    }

    internal static StringFormat TextFormat(bool rtl, bool wrap)
    {
        var f = (StringFormat)StringFormat.GenericTypographic.Clone(); // paylaşılan GDI+ nesnesi: değiştirmeden önce kopyala
        f.Trimming = StringTrimming.EllipsisCharacter;
        if (!wrap) f.FormatFlags |= StringFormatFlags.NoWrap;
        if (rtl) f.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
        return f;
    }

    /// <summary>Yerleşim (soldan sağa; kart sol üst köşesi 0,0).</summary>
    internal static PeekLayout Measure(PeekContent c, int width, int dpi, string hint)
    {
        int S(int px) => OndaDpi.ScaleFor(px, dpi);
        using var bmp = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
        using var g = TextGraphics(bmp, dpi);
        using var wrap = TextFormat(false, true);
        using var single = TextFormat(false, false);
        int LineH(Font f) => (int)Math.Ceiling(f.GetHeight(g));
        Size Fit(string s, Font f, int w, int maxLines)
        {
            if (s.Length == 0) return new Size(0, LineH(f));
            var z = g.MeasureString(s, f, new SizeF(w, LineH(f) * maxLines + 1), maxLines == 1 ? single : wrap);
            return new Size(Math.Min(w, (int)Math.Ceiling(z.Width) + 2), Math.Max(LineH(f), (int)Math.Ceiling(z.Height)));
        }

        var L = new PeekLayout();
        int pad = S(16), inner = width - pad * 2, y = S(14);
        int titleW = inner;
        if (c.Badge.Length > 0)
        {
            var b = Fit(c.Badge, OndaTheme.FontSemiboldSmall, inner / 2, 1);
            int bw = b.Width + S(16), bh = b.Height + S(6);
            L.Badge = new Rectangle(width - pad - bw, y, bw, bh);
            titleW = inner - bw - S(10);
        }
        var t = Fit(c.Pending ? " " : c.Title, OndaTheme.FontTitle, titleW, 2);
        L.Title = new Rectangle(pad, y + S(1), titleW, t.Height);
        y = Math.Max(L.Title.Bottom, L.Badge.Bottom);
        if (c.Subtitle.Length > 0)
        {
            L.Subtitle = new Rectangle(pad, y + S(2), inner, LineH(OndaTheme.FontSmall));
            y = L.Subtitle.Bottom;
        }
        if (c.Lines.Count > 0 || c.Pending)
        {
            L.Divider = y + S(11);
            y = L.Divider + S(11);
            if (c.Pending)
                for (int i = 0; i < 3; i++) { L.Lines.Add((new Rectangle(pad, y, inner * 3 / 10, LineH(OndaTheme.Font)), new Rectangle(pad + inner * 2 / 5, y, inner * 3 / 5, LineH(OndaTheme.Font)))); y += LineH(OndaTheme.Font) + S(8); }
            else
            {
                int labelW = 0;
                foreach (var l in c.Lines) labelW = Math.Max(labelW, Fit(l.Label, OndaTheme.Font, inner * 2 / 5, 1).Width);
                int vx = pad + labelW + S(16);
                foreach (var l in c.Lines)
                {
                    int vw = width - pad - vx;
                    int h = l.Loading ? LineH(OndaTheme.Font) : Fit(l.Text, OndaTheme.Font, vw, 3).Height;
                    L.Lines.Add((new Rectangle(pad, y, labelW, LineH(OndaTheme.Font)), new Rectangle(vx, y, vw, h)));
                    y += h + S(8);
                }
            }
            y -= S(8);
        }
        if (c.More.Length > 0) { L.More = new Rectangle(pad, y + S(8), inner, LineH(OndaTheme.FontSmall)); y = L.More.Bottom; }
        if (c.Note.Length > 0)
        {
            var n = Fit(c.Note, OndaTheme.FontSmall, inner - S(16), 2);
            L.Note = new Rectangle(pad, y + S(12), inner, n.Height + S(10));
            y = L.Note.Bottom;
        }
        L.HintDivider = y + S(12);
        L.Hint = new Rectangle(pad, L.HintDivider + S(7), inner, LineH(OndaTheme.FontSmall));
        L.Size = new Size(width, L.Hint.Bottom + S(9));
        return L;
    }

    /// <summary>Kartı gölgesi ve okuyla saydam bitmap'e çizer; kart (Margin, Margin) noktasında başlar.</summary>
    internal static Bitmap Render(PeekContent c, int width, int dpi, bool rtl, ArrowSide side, int arrow, string hint)
    {
        float S(float px) => OndaDpi.ScaleFor(px, dpi);
        var L = Measure(c, width, dpi, hint);
        var p = OndaTheme.Colors;
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        int m = Margin(dpi);
        var bmp = new Bitmap(L.Size.Width + m * 2, L.Size.Height + m * 2, PixelFormat.Format32bppPArgb);
        using var g = TextGraphics(bmp, dpi);
        g.Smooth();
        float rad = S((float)OndaTheme.Radius + 4);
        var card = new RectangleF(m, m, L.Size.Width, L.Size.Height);

        // gölge: dışa doğru sönen katmanlar
        const int layers = 9;
        for (int i = layers; i >= 1; i--)
        {
            float e = i * m * 0.72f / layers;
            Gfx.FillRound(g, Color.FromArgb(light ? 6 : 13, 0, 0, 0), new RectangleF(card.X - e, card.Y - e + m * 0.24f, card.Width + e * 2, card.Height + e * 2), rad + e);
        }

        // kart + ok tek yol: kenar çizgisi okun altından geçmesin
        var bg = light ? p.Surface : ColorX.Blend(p.Surface, Color.White, 0.045f);
        float ah = S(8f), aw = S(8f);
        float ay = card.Y + MathX.Clamp(arrow, rad + aw, Math.Max(rad + aw, card.Height - rad - aw));
        using (var path = CardPath(card, rad, side, ay, ah, aw))
        using (var b = new SolidBrush(bg))
        using (var pen = new Pen(light ? p.Border : ColorX.Blend(p.Border, Color.White, 0.12f), Math.Max(1f, S(1f))))
        {
            g.FillPath(b, path);
            g.DrawPath(pen, path);
        }

        Rectangle R(Rectangle r) => new(m + (rtl ? L.Size.Width - r.Right : r.X), m + r.Y, r.Width, r.Height);
        using var wrap = TextFormat(rtl, true);
        using var single = TextFormat(rtl, false);
        void Text(string s, Font f, Color col, Rectangle r, bool multi)
        {
            using var br = new SolidBrush(col);
            var rr = R(r);
            g.DrawString(s, f, br, new RectangleF(rr.X, rr.Y, rr.Width, rr.Height + 1), multi ? wrap : single);
        }
        void Bone(Rectangle r, float part)
        {
            var q = r with { Width = (int)(r.Width * part) };
            var rr = R(q);
            float h = rr.Height * 0.56f;
            Gfx.FillRound(g, ColorX.Alpha(p.Text, light ? 22 : 34), new RectangleF(rr.X, rr.Y + (rr.Height - h) / 2, rr.Width, h), S(4f));
        }
        void Rule(int y)
        {
            using var pen = new Pen(ColorX.Alpha(p.Border, light ? 200 : 170), Math.Max(1f, S(1f)));
            g.DrawLine(pen, m + S(16f), m + y + 0.5f, m + L.Size.Width - S(16f), m + y + 0.5f);
        }

        if (c.Pending) Bone(L.Title, 0.6f); else Text(c.Title, OndaTheme.FontTitle, p.Text, L.Title, true);
        if (c.Subtitle.Length > 0) Text(c.Subtitle, OndaTheme.FontSmall, p.TextMuted, L.Subtitle, false);
        if (c.Badge.Length > 0)
        {
            var (back, fore) = OndaGrid.ToneColors(c.BadgeTone, p);
            if (c.BadgeColor is { } bc) { back = ColorX.Alpha(bc, light ? 30 : 46); fore = light ? ColorX.Readable(ColorX.Shade(bc, -0.25f)) : ColorX.Shade(bc, 0.25f); }
            var r = R(L.Badge);
            Gfx.FillRound(g, back ?? ColorX.Alpha(p.TextMuted, 28), r, r.Height / 2f);
            Text(c.Badge, OndaTheme.FontSemiboldSmall, fore, new Rectangle(L.Badge.X + (int)S(8f), L.Badge.Y + (int)S(3f), L.Badge.Width - (int)S(14f), L.Badge.Height - (int)S(6f)), false);
        }
        if (L.Divider > 0) Rule(L.Divider);
        for (int i = 0; i < L.Lines.Count; i++)
        {
            var (label, value) = L.Lines[i];
            if (c.Pending) { Bone(label, 0.8f); Bone(value, 0.75f - i * 0.15f); continue; }
            var l = c.Lines[i];
            Text(l.Label, OndaTheme.Font, p.TextMuted, label, false);
            if (l.Loading) Bone(value, i % 2 == 0 ? 0.62f : 0.45f);
            else Text(l.Text, OndaTheme.Font, l.Failed ? OndaGrid.ToneColors(OndaFormatTone.Danger, p).fore : p.Text, value, true);
        }
        if (c.More.Length > 0) Text(c.More, OndaTheme.FontSmall, p.TextMuted, L.More, false);
        if (c.Note.Length > 0)
        {
            var (back, fore) = OndaGrid.ToneColors(OndaFormatTone.Warning, p);
            Gfx.FillRound(g, back!.Value, R(L.Note), S(6f));
            Text(c.Note, OndaTheme.FontSmall, fore, new Rectangle(L.Note.X + (int)S(8f), L.Note.Y + (int)S(5f), L.Note.Width - (int)S(16f), L.Note.Height - (int)S(10f)), true);
        }
        Rule(L.HintDivider);
        Text(hint, OndaTheme.FontSmall, p.TextMuted, L.Hint, false);
        return bmp;
    }

    static System.Drawing.Drawing2D.GraphicsPath CardPath(RectangleF r, float rad, ArrowSide side, float ay, float ah, float aw)
    {
        var p = new System.Drawing.Drawing2D.GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        if (side == ArrowSide.Right) p.AddLines(new[] { new PointF(r.Right, ay - aw), new PointF(r.Right + ah, ay), new PointF(r.Right, ay + aw) });
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        if (side == ArrowSide.Left) p.AddLines(new[] { new PointF(r.X, ay + aw), new PointF(r.X - ah, ay), new PointF(r.X, ay - aw) });
        p.CloseFigure();
        return p;
    }
}
