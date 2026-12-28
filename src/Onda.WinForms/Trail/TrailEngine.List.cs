using System.Drawing.Imaging;
using System.Windows.Forms.Automation;

namespace Onda;

// Kısayol ve son yerler listesi. Liste odak almaz: tuşları ileti süzgeci yakalar, yazılan alan odağını korur.
internal sealed partial class TrailEngine
{
    /// <summary>Kısayol bundan kısa basılırsa liste görünmeden gidilir.</summary>
    internal const int ShowDelayMs = 220;
    const int FadeMs = 110, MaxRows = 7;

    sealed class ListState
    {
        public List<OndaTrailPlace> Items = null!;
        public List<bool> Blocked = null!;
        public int Selected;    // 0: burada kal
        public int Top;         // ilk görünen yer
        public bool Held, Visible;
        public long OpenedAt, ShownAt;
        public Form? Owner;
    }

    ListState? _list;
    TrailListWindow? _window;
    System.Windows.Forms.Timer? _listTimer;
    DateTime _shownNow;

    /// <summary>Test: pencere açılmaz, işler sıraya konmadan yapılır.</summary>
    internal bool Headless;
    internal bool ListOpen => _list != null;
    internal bool ListVisible => _list is { Visible: true };
    internal int Selected => _list?.Selected ?? -1;
    internal string LastAnnounced = "";
    /// <summary>Test: basılı değiştirici tuşlar.</summary>
    internal Func<Keys> Modifiers = () => Control.ModifierKeys;

    Keys HoldKeys => Shortcut & Keys.Modifiers;

    // ---------------- Tuşlar ----------------

    bool FilterKey(ref Message m)
    {
        var key = (Keys)(int)(long)m.WParam;
        switch (m.Msg)
        {
            case 0x100 or 0x104:
                bool repeat = ((long)m.LParam & 0x40000000) != 0;
                if (KeyDown(key, Modifiers(), repeat)) return true;
                // kullanıcı başka işe geçti: sonradan açılan pencere odağı kapmasın
                if (_waiting is { Opening: false } && !IsModifier(key)) StopWaiting();
                return false;
            case 0x101 or 0x105:
                ModifiersChanged();
                return false;
            case 0x20A when ListVisible:
                Move((short)((long)m.WParam >> 16) > 0 ? -1 : 1);
                return true;
        }
        return false;
    }

    static bool IsModifier(Keys k) => k is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin;

    internal bool KeyDown(Keys key, Keys modifiers, bool repeat = false)
    {
        bool shortcut = key == (Shortcut & Keys.KeyCode) && key != Keys.None;
        if (_list == null)
        {
            if (!shortcut || modifiers != HoldKeys) return false;
            if (repeat) return true;
            if (HoldKeys == Keys.None) Post(() => GoBack()); else OpenList(held: true);
            return true;
        }
        if (IsModifier(key)) return false;
        if (shortcut)
        {
            if (repeat) return true; // basılı kalan tuş listeyi savurmasın
            Show(); Move(1, wrap: true);
            return true;
        }
        switch (key)
        {
            case Keys.Down: Show(); Move(1); return true;
            case Keys.Up: Show(); Move(-1); return true;
            case Keys.Home: Show(); Select(0); return true;
            case Keys.End: Show(); Move(int.MaxValue); return true;
            case Keys.Enter: Commit(); return true;
            case Keys.Escape: CloseList(); return true;
        }
        CloseList(); // başka tuş: kullanıcı vazgeçti, tuş yerine ulaşsın
        return false;
    }

    internal void ModifiersChanged()
    {
        if (_list is { Held: true } && (Modifiers() & HoldKeys) != HoldKeys) Commit();
    }

    void FilterMouse(int msg, Control? target)
    {
        if (!IsMouseDown(msg)) return;
        if (_list != null && target != _window) CloseList();
        if (_waiting is { Opening: false }) StopWaiting();
    }

    // ---------------- Açma, seçme, kapama ----------------

    public void OpenList(bool held)
    {
        CloseList();
        var items = Reachable();
        if (items.Count == 0) { OndaToast.Info(OndaStrings.Current.TrailEmpty, OndaStrings.Current.TrailTitle); return; }
        var blocked = items.Select(IsBlocked).ToList();
        int next = NextIndex(items);
        _list = new ListState { Items = items, Blocked = blocked, Held = held, Owner = Form.ActiveForm, OpenedAt = Clock.ElapsedMilliseconds };
        Select(next + 1);
        if (!held) Show();
        if (Headless) return;
        if (_listTimer == null) { _listTimer = new System.Windows.Forms.Timer { Interval = 15 }; _listTimer.Tick += (_, _) => ListTick(); }
        _listTimer.Start();
    }

    public void CloseList()
    {
        if (_list == null) return;
        _list = null;
        _listTimer?.Stop();
        if (_window is { IsDisposed: false }) _window.Hide();
    }

    void Commit()
    {
        if (_list is not { } l) return;
        var p = l.Selected > 0 ? l.Items[l.Selected - 1] : null;
        CloseList();
        if (p != null) Post(() => Go(p));
    }

    // İleti süzgecinin içinden pencere açılmaz: iş, ileti bittikten sonra yapılır.
    void Post(Action a)
    {
        if (!Headless && SynchronizationContext.Current is { } ctx) ctx.Post(_ => a(), null); else a();
    }

    void Move(int delta, bool wrap = false)
    {
        if (_list is not { } l) return;
        int n = l.Items.Count, i = l.Selected;
        if (delta == int.MaxValue) { i = n + 1; delta = -1; }
        do
        {
            i += Math.Sign(delta);
            if (wrap && i > n) i = 0;
            if (i < 0 || i > n) return;
        }
        while (i > 0 && l.Blocked[i - 1]); // gidilemeyen yer atlanır
        Select(i);
    }

    internal void Select(int i)
    {
        if (_list is not { } l) return;
        bool changed = l.Selected != i;
        l.Selected = i;
        if (i > 0) l.Top = Math.Max(Math.Min(l.Top, i - 1), i - MaxRows); else l.Top = 0;
        if (!l.Visible) return;
        if (changed) { Redraw(l); Announce(l); }
    }

    void ListTick()
    {
        if (_list is not { } l) { _listTimer?.Stop(); return; }
        if (Form.ActiveForm == null) { CloseList(); return; } // başka programa geçildi
        ModifiersChanged();
        if (_list == null) return;
        long now = Clock.ElapsedMilliseconds;
        if (!l.Visible) { if (now - l.OpenedAt >= ShowDelayMs) Show(); return; }
        if (now - l.ShownAt <= FadeMs + 30) Present(l);
    }

    void Show()
    {
        if (_list is not { Visible: false } l) return;
        l.Visible = true;
        l.ShownAt = Clock.ElapsedMilliseconds;
        _shownNow = Now();
        if (!Headless)
        {
            if (_window == null || _window.IsDisposed)
            {
                _window = new TrailListWindow();
                _window.MouseMove += (_, e) => { if (_window.RowAt(e.Location) is >= 0 and var r) Hover(r); };
                _window.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left && _window.RowAt(e.Location) is >= 0 and var r) { Hover(r); if (_list?.Selected == r) Commit(); } };
            }
            Redraw(l);
            if (!_window.Visible) { if (l.Owner is { IsDisposed: false } o) _window.Show(o); else _window.Show(); }
            Present(l);
        }
        Announce(l);
    }

    void Hover(int row)
    {
        if (_list is not { } l || (row > 0 && l.Blocked[row - 1])) return;
        Select(row);
    }

    void Redraw(ListState l)
    {
        if (_window == null || _window.IsDisposed) return;
        int dpi = l.Owner?.DeviceDpi ?? _window.DeviceDpi;
        bool rtl = l.Owner?.RightToLeft == RightToLeft.Yes;
        _window.Update(RowsOf(l, rtl), l.Selected, l.Top, dpi, rtl, l.Held ? OndaStrings.Current.TrailHintHeld : OndaStrings.Current.TrailHintOpen, l.Owner);
        Present(l);
    }

    void Present(ListState l)
    {
        float t = OndaMotion.On ? MathX.Clamp((Clock.ElapsedMilliseconds - l.ShownAt) / (float)FadeMs, 0f, 1f) : 1f;
        _window!.Present(_window.Target, (int)(255 * OndaMotion.EaseOut(t)));
    }

    List<TrailRow> RowsOf(ListState l, bool rtl)
    {
        var rows = new List<TrailRow> { new(OndaStrings.Current.TrailStay, "", "", "", false) };
        for (int i = 0; i < l.Items.Count; i++)
        {
            var p = l.Items[i];
            rows.Add(new TrailRow(p.Record, p.Field, ValuesOf(p, rtl), OndaTimeline.FormatRelative(p.Time, _shownNow), l.Blocked[i]));
        }
        return rows;
    }

    string ValuesOf(OndaTrailPlace p, bool rtl)
    {
        if (!ShowValues || p.NewText == null || p.OldText == p.NewText) return "";
        string Text(string? s) => string.IsNullOrEmpty(s) ? OndaStrings.Current.TrailBlank : s!;
        return Text(p.OldText) + (rtl ? "  ←  " : "  →  ") + Text(p.NewText);
    }

    void Announce(ListState l)
    {
        string text;
        if (l.Selected == 0) text = OndaStrings.Current.TrailStay;
        else
        {
            var p = l.Items[l.Selected - 1];
            text = string.Join(", ", new[] { p.Record, p.Field, ValuesOf(p, false), l.Selected + " / " + l.Items.Count }.Where(s => s.Length > 0));
        }
        LastAnnounced = text;
        if (!Headless && l.Owner is { IsHandleCreated: true, IsDisposed: false } o)
            o.AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, text);
    }
}

/// <summary>Listenin bir satırı.</summary>
internal sealed record TrailRow(string Record, string Field, string Values, string Time, bool Blocked);

/// <summary>Son yerler listesi: saydam, odak almayan pencere; içerik değişince bitmap yeniden çizilir.</summary>
internal sealed class TrailListWindow : OndaLayeredWindow
{
    internal const int WidthPx = 480, MaxRows = 7;
    readonly List<(int Row, Rectangle Bounds)> _hit = new();

    public TrailListWindow() : base(clickThrough: false, topMost: true) { }

    /// <summary>Pencerenin ekrandaki yeri.</summary>
    public Point Target { get; private set; }

    public int RowAt(Point p)
    {
        foreach (var (row, r) in _hit) if (r.Contains(p)) return row;
        return -1;
    }

    public void Update(List<TrailRow> rows, int selected, int top, int dpi, bool rtl, string hint, Form? owner)
    {
        using var bmp = Render(rows, selected, top, dpi, rtl, hint, _hit);
        if (!IsHandleCreated) CreateHandle();
        SetBitmap(bmp);
        var wa = owner != null ? Screen.FromControl(owner).WorkingArea : Screen.PrimaryScreen!.WorkingArea;
        var area = owner != null ? Rectangle.Intersect(owner.Bounds, wa) : wa;
        if (area.IsEmpty) area = wa;
        int x = area.X + (area.Width - bmp.Width) / 2, y = area.Y + (area.Height - bmp.Height) * 2 / 5;
        Target = new Point(Math.Max(wa.Left, Math.Min(x, wa.Right - bmp.Width)), Math.Max(wa.Top, Math.Min(y, wa.Bottom - bmp.Height)));
    }

    /// <summary>Listeyi gölgesiyle saydam bitmap'e çizer; <paramref name="hit"/> görünen satırların yerini alır.</summary>
    internal static Bitmap Render(List<TrailRow> rows, int selected, int top, int dpi, bool rtl, string hint, List<(int, Rectangle)>? hit = null)
    {
        int S(int px) => OndaDpi.ScaleFor(px, dpi);
        var p = OndaTheme.Colors;
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        int m = S(20), pad = S(8), inset = S(12);
        int width = S(WidthPx);
        int shown = Math.Min(MaxRows, rows.Count - 1);

        int LineH(Font f)
        {
            using var one = new Bitmap(1, 1);
            using var gg = OndaPeek.TextGraphics(one, dpi);
            return (int)Math.Ceiling(f.GetHeight(gg));
        }
        int h1 = LineH(OndaTheme.FontSemibold), h2 = LineH(OndaTheme.FontSmall), hTitle = LineH(OndaTheme.FontTitle);
        int titleH = hTitle + S(20), stayH = h1 + S(14), rowH = h1 + h2 + S(16), hintH = h2 + S(18);
        int height = titleH + stayH + shown * rowH + pad + hintH;

        var bmp = new Bitmap(width + m * 2, height + m * 2, PixelFormat.Format32bppPArgb);
        using var g = OndaPeek.TextGraphics(bmp, dpi);
        g.Smooth();
        using var fmt = OndaPeek.TextFormat(rtl, false);
        using var end = OndaPeek.TextFormat(rtl, false);
        end.Alignment = StringAlignment.Far;

        float rad = S(OndaTheme.Radius + 4);
        var card = new RectangleF(m, m, width, height);
        const int layers = 9;
        for (int i = layers; i >= 1; i--)
        {
            float e = i * m * 0.72f / layers;
            Gfx.FillRound(g, Color.FromArgb(light ? 7 : 14, 0, 0, 0), new RectangleF(card.X - e, card.Y - e + m * 0.24f, card.Width + e * 2, card.Height + e * 2), rad + e);
        }
        var bg = light ? p.Surface : ColorX.Blend(p.Surface, Color.White, 0.045f);
        Gfx.FillRound(g, bg, card, rad);
        Gfx.DrawRound(g, light ? p.Border : ColorX.Blend(p.Border, Color.White, 0.12f), card, rad, Math.Max(1f, S(1)));

        Rectangle R(Rectangle r) => new(m + (rtl ? width - r.Right : r.X), m + r.Y, r.Width, r.Height);
        void Text(string s, Font f, Color col, Rectangle r, StringFormat sf)
        {
            if (s.Length == 0 || r.Width <= 0) return;
            using var b = new SolidBrush(col);
            var q = R(r);
            g.DrawString(s, f, b, new RectangleF(q.X, q.Y, q.Width, q.Height + 1), sf);
        }
        int W(string s, Font f) => s.Length == 0 ? 0 : (int)Math.Ceiling(g.MeasureString(s, f, int.MaxValue, fmt).Width) + 2;

        hit?.Clear();
        Text(OndaStrings.Current.TrailTitle, OndaTheme.FontTitle, p.Text, new Rectangle(pad + inset, S(12), width - (pad + inset) * 2, hTitle), fmt);

        int y = titleH;
        void Row(int index, int h)
        {
            var r = rows[index];
            var box = new Rectangle(pad, y, width - pad * 2, h);
            hit?.Add((index, R(box)));
            bool sel = index == selected;
            if (sel)
            {
                Gfx.FillRound(g, ColorX.Alpha(OndaTheme.Accent, light ? 26 : 56), R(box), S(OndaTheme.Radius));
                Gfx.FillRound(g, OndaTheme.Accent, R(new Rectangle(box.X, box.Y + S(8), S(3), h - S(16))), S(2));
            }
            Color main = r.Blocked ? ColorX.Alpha(p.TextMuted, 130) : p.Text, muted = r.Blocked ? ColorX.Alpha(p.TextMuted, 110) : p.TextMuted;
            int x = box.X + inset, right = box.Right - inset;
            if (index == 0) { Text(r.Record, OndaTheme.Font, muted, new Rectangle(x, y + S(7), right - x, h1), fmt); y += h; return; }

            int tw = W(r.Time, OndaTheme.FontSmall);
            int ty = r.Values.Length > 0 ? y + S(7) : y + (h - h1) / 2;
            Text(r.Time, OndaTheme.FontSmall, muted, new Rectangle(right - tw, ty + (h1 - h2) / 2, tw, h2), fmt);
            int room = right - tw - S(12) - x;
            // alan adı kısalmaz; yer kalmazsa kaydın adı kısalır
            int fw = Math.Min(W(r.Field, OndaTheme.FontSemibold), room * 3 / 5);
            int rw = Math.Min(W(r.Record, OndaTheme.Font), room - fw - S(14));
            if (r.Record.Length == 0) rw = -S(14);
            Text(r.Record, OndaTheme.Font, main, new Rectangle(x, ty, rw, h1), fmt);
            if (r.Record.Length > 0) Text("·", OndaTheme.Font, muted, new Rectangle(x + rw + S(4), ty, S(8), h1), fmt);
            Text(r.Field, OndaTheme.FontSemibold, main, new Rectangle(x + rw + S(14), ty, fw, h1), fmt);
            if (r.Values.Length > 0) Text(r.Values, OndaTheme.FontSmall, muted, new Rectangle(x, ty + h1 + S(2), right - x, h2), fmt);
            y += h;
        }
        Row(0, stayH);
        for (int i = 0; i < shown; i++) Row(top + 1 + i, rowH);

        if (rows.Count - 1 > shown)
        {
            // kaydırma göstergesi
            int track = shown * rowH - S(8), th = Math.Max(S(24), track * shown / (rows.Count - 1));
            int ty = titleH + stayH + S(4) + (track - th) * top / Math.Max(1, rows.Count - 1 - shown);
            Gfx.FillRound(g, ColorX.Alpha(p.TextMuted, 110), R(new Rectangle(width - S(6), ty, S(3), th)), S(2));
        }
        y += pad;
        using (var pen = new Pen(ColorX.Alpha(p.Border, light ? 200 : 170), Math.Max(1f, S(1))))
            g.DrawLine(pen, m + S(16), m + y + 0.5f, m + width - S(16), m + y + 0.5f);
        Text(hint, OndaTheme.FontSmall, p.TextMuted, new Rectangle(pad + inset, y + S(8), width - (pad + inset) * 2, h2), fmt);
        return bmp;
    }
}
