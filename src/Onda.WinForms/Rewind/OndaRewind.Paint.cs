using System.Globalization;

namespace Onda;

// Çubuğun yerleşimi, çizimi ve girişi. Soldan sağa hesaplanır; sağdan sola kipinde bütünüyle yansıtılır.
public partial class OndaRewind
{
    static readonly TimeSpan MinSpan = TimeSpan.FromMinutes(1);

    DateTime? _viewFrom, _viewTo; // yakınlaştırılmışsa görünen aralık
    bool _dragging;
    int _hot = -1;                // 0 önceki, 1 sonraki, 2 şimdiye dön

    private protected override bool SupportsRtl => true;
    private protected override bool MirrorByTransform => true;

    // ---------------- Yerleşim ----------------

    Rectangle PrevRect => new(Dpi(12), Dpi(9), Dpi(26), Dpi(26));
    Rectangle NextRect => new(Dpi(40), Dpi(9), Dpi(26), Dpi(26));
    Rectangle NowRect
    {
        get
        {
            int w = Gfx.Measure(OndaStrings.Current.RewindBackToNow, OndaTheme.FontSemiboldSmall).Width + Dpi(24);
            return new Rectangle(Width - Dpi(12) - w, Dpi(9), w, Dpi(26));
        }
    }
    Rectangle Track => new(Dpi(16), Dpi(40), Math.Max(1, Width - Dpi(32)), Dpi(24));

    /// <summary>Görünen aralık: yakınlaştırılmamışsa ilk değişiklikten bugüne.</summary>
    internal (DateTime From, DateTime To) View
    {
        get
        {
            var (a, b) = Full();
            return (_viewFrom ?? a, _viewTo ?? b);
        }
    }

    (DateTime From, DateTime To) Full()
    {
        var now = Clock();
        if (_log is not { Count: > 0 } log) return (now.AddDays(-1), now);
        var first = log.Changes[0].Time;
        var last = log.Changes[log.Count - 1].Time;
        if (last > now) now = last;
        var span = now - first;
        if (span < MinSpan) span = MinSpan;
        // ilk değişikliğin öncesi de seçilebilsin diye solda küçük pay
        return (first - TimeSpan.FromTicks(span.Ticks / 50), now);
    }

    int XOf(DateTime t)
    {
        var (a, b) = View;
        var r = Track;
        double k = (t - a).Ticks / (double)Math.Max(1, (b - a).Ticks);
        return r.X + (int)Math.Round(MathX.Clamp(k, -1d, 2d) * r.Width);
    }

    DateTime TimeOf(int x)
    {
        var (a, b) = View;
        var r = Track;
        double k = MathX.Clamp((x - r.X) / (double)r.Width, 0d, 1d);
        return a + TimeSpan.FromTicks((long)((b - a).Ticks * k));
    }

    int ThumbX => IsRewound ? MathX.Clamp(XOf(_time), Track.Left, Track.Right) : Track.Right;

    void Zoom(float factor, DateTime around)
    {
        if (!Usable) return;
        var (fa, fb) = Full();
        var (a, b) = View;
        long span = (long)((b - a).Ticks * (double)factor);
        long full = (fb - fa).Ticks;
        if (span >= full) { _viewFrom = _viewTo = null; Invalidate(); return; }
        span = Math.Max(MinSpan.Ticks, span);
        double k = (around - a).Ticks / (double)Math.Max(1, (b - a).Ticks);
        SetView(around - TimeSpan.FromTicks((long)(span * k)), span);
    }

    void SetView(DateTime from, long span)
    {
        var (fa, fb) = Full();
        if (from + TimeSpan.FromTicks(span) > fb) from = fb - TimeSpan.FromTicks(span);
        if (from < fa) from = fa;
        _viewFrom = from; _viewTo = from + TimeSpan.FromTicks(span);
        Invalidate();
    }

    // Yakınlaştırılmışken gidilen an görünen aralığın dışındaysa aralık kaydırılır.
    void KeepInView()
    {
        if (_viewFrom is not { } a || _viewTo is not { } b) return;
        var t = IsRewound ? _time : Full().To;
        if (t >= a && t <= b) return;
        long span = (b - a).Ticks;
        SetView(t - TimeSpan.FromTicks(span / 2), span);
    }

    // ---------------- Çizim ----------------

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        BeginMirror(g);
        var c = C;
        bool past = IsRewound, on = Enabled && Usable;
        if (!past) UpdateInfo(); // dil, kip ve sayı güncel kalsın
        var accent = past ? c.Warning : c.Primary;
        var all = new RectangleF(0, 0, Width, Height);
        float rad = Dpi((float)OndaTheme.Radius + 2);
        Gfx.FillRound(g, past ? ColorX.Blend(c.Surface, c.Warning, 0.07f) : c.Surface, all, rad);
        Gfx.DrawRound(g, ShowFocusRing ? ColorX.Alpha(c.Primary, 150) : past ? ColorX.Alpha(c.Warning, 150) : c.Border, all, rad, ShowFocusRing ? Dpi(1.5f) : 1f);

        PaintButton(g, c, PrevRect, 0, OndaIcons.ChevronLeft, on && _pos > 0);
        PaintButton(g, c, NextRect, 1, OndaIcons.ChevronRight, on && past);
        int right = Width - Dpi(16);
        if (past)
        {
            var r = NowRect;
            Gfx.FillRound(g, _hot == 2 ? ColorX.Shade(c.Primary, -0.1f) : c.Primary, r, Dpi(6f));
            Gfx.Text(g, OndaStrings.Current.RewindBackToNow, OndaTheme.FontSemiboldSmall, r, c.OnPrimary, Gfx.Center);
            right = r.Left - Dpi(12);
        }

        int x = NextRect.Right + Dpi(12), h = PrevRect.Height;
        int tw = Math.Min(Gfx.Measure(_infoTime, OndaTheme.FontSemibold).Width + Dpi(4), Math.Max(0, right - x));
        Gfx.Text(g, _infoTime, OndaTheme.FontSemibold, new Rectangle(x, PrevRect.Y, tw, h), past ? OndaGrid.ToneColors(OndaFormatTone.Warning, c).fore : c.Text);
        x += tw + Dpi(8);
        if (right > x) Gfx.Text(g, _infoText, Font, new Rectangle(x, PrevRect.Y, right - x, h), past ? c.Text : c.TextMuted);

        var t = Track;
        if (on) PaintBars(g, c, t, accent);
        int by = t.Bottom;
        int tx = ThumbX;
        using (var line = new Pen(c.BorderStrong, Dpi(2f))) g.DrawLine(line, t.Left, by, t.Right, by);
        if (on)
        {
            using (var line = new Pen(accent, Dpi(2f)))
            {
                g.DrawLine(line, t.Left, by, tx, by);
                g.DrawLine(line, tx, t.Top - Dpi(2), tx, by);
            }
            float d = Dpi(_dragging || IsHover ? 13f : 11f);
            using (var b = new SolidBrush(accent)) g.FillEllipse(b, tx - d / 2, by - d / 2, d, d);
            using (var b = new SolidBrush(c.Surface)) g.FillEllipse(b, tx - d / 5, by - d / 5, d / 2.5f, d / 2.5f);
            PaintAxis(g, c, t);
        }
    }

    void PaintButton(Graphics g, OndaPalette c, Rectangle r, int id, string icon, bool on)
    {
        if (on && _hot == id) Gfx.FillRound(g, ColorX.Alpha(c.Text, 20), r, Dpi(6f));
        // yansıtılmış çizimde simge yazı olduğu için dönmez: yönü elle çevrilir
        if (IsRtl) icon = icon == OndaIcons.ChevronLeft ? OndaIcons.ChevronRight : OndaIcons.ChevronLeft;
        Gfx.Text(g, icon, OndaTheme.IconFontSmall, r, on ? c.Text : ColorX.Alpha(c.TextMuted, 110), Gfx.Center);
    }

    // Değişiklik yoğunluğu: her sütun kendi zaman dilimindeki değişiklik sayısı (karekök ölçek: tek değişiklik de görünsün).
    void PaintBars(Graphics g, OndaPalette c, Rectangle t, Color accent)
    {
        int bw = Dpi(4), step = bw + Dpi(2), n = Math.Max(1, t.Width / step);
        var counts = new int[n];
        int max = 0;
        var (a, b) = View;
        int prev = _log!.PositionAt(a - TimeSpan.FromTicks(1));
        for (int i = 0; i < n; i++)
        {
            int p = _log.PositionAt(i == n - 1 ? b : a + TimeSpan.FromTicks((long)((b - a).Ticks * ((i + 1) * (double)step / t.Width))));
            counts[i] = p - prev; prev = p;
            max = Math.Max(max, counts[i]);
        }
        if (max == 0) return;
        int tx = ThumbX, full = t.Height - Dpi(4);
        for (int i = 0; i < n; i++)
        {
            if (counts[i] == 0) continue;
            int x = t.X + i * step;
            float h = Math.Max(Dpi(3f), full * (float)Math.Sqrt(counts[i] / (double)max));
            Gfx.FillRound(g, x <= tx ? ColorX.Alpha(accent, 150) : ColorX.Alpha(c.TextMuted, 70), new RectangleF(x, t.Bottom - h, bw, h), Dpi(1.5f));
        }
    }

    void PaintAxis(Graphics g, OndaPalette c, Rectangle t)
    {
        var (a, b) = View;
        var f = OndaTheme.FontSmall;
        int y = t.Bottom + Dpi(4), h = Height - y - Dpi(2);
        bool toNow = _viewTo == null || b >= Full().To;
        string end = toNow ? OndaStrings.Current.RewindNow : AxisText(b, a, b);
        int ew = Gfx.Measure(end, f).Width + Dpi(2);
        Gfx.Text(g, end, f, new Rectangle(t.Right - ew, y, ew, h), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        int limit = t.Right - ew - Dpi(16);
        int slots = MathX.Clamp(t.Width / Dpi(150), 1, 8);
        int from = t.Left;
        string? last = null;
        for (int i = 0; i < slots; i++)
        {
            int x = t.Left + t.Width * i / slots;
            string s = AxisText(TimeOf(x), a, b);
            int w = Gfx.Measure(s, f).Width + Dpi(2);
            if (s == last || x < from || x + w > limit) continue;
            Gfx.Text(g, s, f, new Rectangle(x, y, w, h), c.TextMuted, Gfx.Left & ~TextFormatFlags.EndEllipsis);
            from = x + w + Dpi(12);
            last = s;
        }
    }

    static string AxisText(DateTime t, DateTime a, DateTime b)
    {
        double days = (b - a).TotalDays;
        return t.ToString(days > 500 ? "MMM yyyy" : days > 3 ? "d MMM" : days > 0.8 ? "d MMM HH:mm" : "HH:mm", CultureInfo.CurrentCulture);
    }

    // ---------------- Fare ----------------

    int ButtonAt(Point p) => PrevRect.Contains(p) ? 0 : NextRect.Contains(p) ? 1 : IsRewound && NowRect.Contains(p) ? 2 : -1;

    bool OnTrack(Point p) => Usable && p.Y >= Track.Top - Dpi(4);

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var p = LogicalMouse(e).Location;
        OndaTooltip.Hide();
        switch (ButtonAt(p))
        {
            case 0: GoToPrevious(); return;
            case 1: GoToNext(); return;
            case 2: GoToNow(); return;
        }
        if (!OnTrack(p)) return;
        _dragging = true;
        Capture = true;
        DragTo(p.X);
    }

    void DragTo(int x)
    {
        // sağ uç bugündür; birkaç piksellik pay, bugüne dönmeyi kolaylaştırır
        if (x >= Track.Right - Dpi(5) && View.To >= Full().To) { GoToNow(); return; }
        GoTo(TimeOf(x));
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = LogicalMouse(e).Location;
        if (_dragging) { DragTo(p.X); return; }
        int hot = ButtonAt(p);
        if (hot != _hot) { _hot = hot; Invalidate(); }
        Cursor = hot >= 0 || OnTrack(p) ? Cursors.Hand : Cursors.Default;
        var s = OndaStrings.Current;
        if (hot == 0) OndaTooltip.Show(this, RtlRect(PrevRect), s.RewindPrevious, shortcut: "Alt+PgUp");
        else if (hot == 1) OndaTooltip.Show(this, RtlRect(NextRect), s.RewindNext, shortcut: "Alt+PgDn");
        else if (hot == 2) OndaTooltip.Show(this, RtlRect(NowRect), s.RewindBackToNow, shortcut: "Esc");
        else if (OnTrack(p)) ShowBarTip(p.X);
        else OndaTooltip.Hide();
    }

    void ShowBarTip(int x)
    {
        int step = Dpi(6), i = MathX.Clamp((x - Track.X) / step, 0, Track.Width / step);
        int left = Track.X + i * step;
        var from = TimeOf(left);
        int n = _log!.PositionAt(TimeOf(left + step)) - _log.PositionAt(from);
        string text = TimeText(from);
        if (n > 0) text += "\n" + OndaStrings.Format(OndaStrings.Current.RewindCountFormat, n.ToString("N0", Cul));
        OndaTooltip.Show(this, RtlRect(new Rectangle(left, Track.Y, step, Track.Height)), text, delayMs: 250);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging) return;
        _dragging = false;
        Capture = false;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (_dragging && !Capture) { _dragging = false; Invalidate(); }
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hot = -1;
        base.OnMouseLeave(e);
    }

    /// <summary>Tekerlek zaman aralığını farenin altındaki an çevresinde yakınlaştırır.</summary>
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!Usable) return;
        Zoom(e.Delta > 0 ? 0.7f : 1 / 0.7f, TimeOf(LogicalMouse(e).X));
        OndaTooltip.Hide();
        if (e is HandledMouseEventArgs h) h.Handled = true;
    }

    // ---------------- Klavye ----------------

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End
        || (keyData == Keys.Escape && IsRewound) || base.IsInputKey(keyData);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        int dir = IsRtl ? -1 : 1;
        switch (e.KeyCode)
        {
            case Keys.Left when e.Control: Day(-dir); break;
            case Keys.Right when e.Control: Day(dir); break;
            case Keys.Left: Step(-dir); break;
            case Keys.Right: Step(dir); break;
            case Keys.Down: Step(-1); break;
            case Keys.Up: Step(1); break;
            case Keys.PageUp: Step(e.Alt ? -1 : -10); break;
            case Keys.PageDown: Step(e.Alt ? 1 : 10); break;
            case Keys.Home: Step(-(_log?.Count ?? 0)); break;
            case Keys.End: GoToNow(); break;
            case Keys.Escape when IsRewound: GoToNow(); break;
            case Keys.Add or Keys.Oemplus: Zoom(0.7f, IsRewound ? _time : View.To); break;
            case Keys.Subtract or Keys.OemMinus: Zoom(1 / 0.7f, IsRewound ? _time : View.To); break;
            default: return;
        }
        e.SuppressKeyPress = e.Handled = true;
    }

    // Gün başına (geri) ya da ertesi günün başına (ileri) gider.
    void Day(int dir)
    {
        if (!Usable) return;
        var t = IsRewound ? _time : Full().To;
        var to = dir < 0 ? (t.TimeOfDay == TimeSpan.Zero ? t.Date.AddDays(-1) : t.Date) : t.Date.AddDays(1);
        if (to < Full().From) to = Full().From;
        GoTo(to);
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Slider;
    string IOndaAccessible.A11yName => OndaStrings.Current.RewindName;
    string? IOndaAccessible.A11yValue { get { if (!IsRewound) UpdateInfo(); return InfoText; } }
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    int IOndaAccessible.A11yChildCount => IsRewound ? 3 : 2;
    OndaA11yChild IOndaAccessible.A11yChild(int index)
    {
        var s = OndaStrings.Current;
        var (name, r, on) = index switch
        {
            0 => (s.RewindPrevious, PrevRect, Usable && _pos > 0),
            1 => (s.RewindNext, NextRect, IsRewound),
            _ => (s.RewindBackToNow, NowRect, IsRewound),
        };
        return new OndaA11yChild(name, AccessibleRole.PushButton, on ? AccessibleStates.None : AccessibleStates.Unavailable, RtlRect(r), null, name);
    }
    void IOndaAccessible.A11yChildAction(int index)
    {
        if (index == 0) GoToPrevious(); else if (index == 1) GoToNext(); else GoToNow();
    }
#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
}
