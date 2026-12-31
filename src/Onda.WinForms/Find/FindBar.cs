using System.Runtime.InteropServices;
using System.Windows.Forms.Automation;

namespace Onda;

/// <summary>Pencerede arama çubuğu: kutu, "2 / 7" sayacı, önceki, sonraki ve kapat düğmeleri.</summary>
internal sealed class FindBar : OndaControl
{
    const int Prev = 0, Next = 1, CloseBtn = 2;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, string lParam);

    readonly TextBox _box = new() { BorderStyle = BorderStyle.None, CausesValidation = false };
    bool _none, _any;
    int _hot = -1;

    public event Action? QueryChanged, CloseRequested, Entered;
    public event Action<int>? StepRequested;

    public FindBar()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        CausesValidation = false; // ararken yarım kalan alan için hata çıkmasın
        AccessibleRole = AccessibleRole.Grouping;
        AccessibleName = _box.AccessibleName = OndaStrings.Current.FindPlaceholder;
        _box.Font = OndaTheme.Font;
        _box.HandleCreated += (_, _) => SendMessage(_box.Handle, 0x1501, (IntPtr)1, OndaStrings.Current.FindPlaceholder);
        _box.TextChanged += (_, _) => QueryChanged?.Invoke();
        _box.GotFocus += (_, _) => { Invalidate(); Entered?.Invoke(); };
        _box.LostFocus += (_, _) => Invalidate();
        Controls.Add(_box);
        ApplyColors();
    }

    private protected override bool SupportsRtl => true;

    public string Query => _box.Text;
    public string Status { get; private set; } = "";
    internal TextBox Box => _box;
    internal string LastAnnounced = "";

    /// <summary>Metni yazar; değiştiyse arama başlar.</summary>
    public void SetQuery(string text)
    {
        if (_box.Text == text) return;
        _box.Text = text;
    }

    public void FocusField() { _box.Focus(); _box.SelectAll(); }

    public void SetStatus(string text, bool none, bool any)
    {
        if (Status == text && _none == none && _any == any) return;
        (Status, _none, _any) = (text, none, any);
        PlaceBox();
        Invalidate();
        if (none) Announce(text);
    }

    /// <summary>Ekran okuyucuya söyler: odak kutuda kaldığı için sonuç kendiliğinden okunmaz.</summary>
    public void Announce(string text)
    {
        LastAnnounced = text;
        if (_box.IsHandleCreated)
            _box.AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, text);
    }

    void ApplyColors() { _box.BackColor = C.Surface; _box.ForeColor = C.Text; }

    protected override void OnThemeChanged() => ApplyColors();

    // ---------------- Yerleşim ----------------

    Rectangle ButtonRect(int id) => RtlRect(new Rectangle(Width - Dpi(6) - Dpi(28) * (3 - id), (Height - Dpi(28)) / 2, Dpi(28), Dpi(28)));

    int StatusW => Status.Length == 0 ? 0 : Gfx.Measure(Status, OndaTheme.FontSmall).Width + Dpi(10);

    Rectangle StatusRect => RtlRect(new Rectangle(Width - Dpi(6) - Dpi(28) * 3 - StatusW, 0, StatusW, Height));

    void PlaceBox()
    {
        int x = Dpi(36), h = _box.PreferredHeight;
        _box.Bounds = RtlRect(new Rectangle(x, (Height - h) / 2, Math.Max(Dpi(40), Width - Dpi(6) - Dpi(28) * 3 - StatusW - x), h));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        PlaceBox();
        using var path = Gfx.Round(new RectangleF(-0.5f, -0.5f, Width + 1, Height + 1), Dpi(10f));
        var old = Region;
        Region = new Region(path); // altındaki kontroller köşelerde görünsün
        old?.Dispose();
    }

    protected override void OnDpiScaleChanged() => PlaceBox();

    // ---------------- Klavye ----------------

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Enter or Keys.F3 or Keys.Down: StepRequested?.Invoke(1); return true;
            case Keys.Shift | Keys.Enter or Keys.Shift | Keys.F3 or Keys.Up: StepRequested?.Invoke(-1); return true;
            case Keys.Escape: CloseRequested?.Invoke(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------- Fare ----------------

    int HitAt(Point p)
    {
        for (int i = 0; i < 3; i++) if (ButtonRect(i).Contains(p)) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitAt(e.Location);
        if (h == _hot) return;
        _hot = h;
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
        var s = OndaStrings.Current;
        if (h < 0) OndaTooltip.Hide();
        else OndaTooltip.Show(this, ButtonRect(h), h == Prev ? s.CodePreviousTip : h == Next ? s.CodeNextTip : s.CloseWithEsc, null, 450,
            h == Prev ? "Shift+Enter" : h == Next ? "Enter" : "");
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        OndaTooltip.Hide();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        OndaTooltip.Hide();
        switch (HitAt(e.Location))
        {
            case Prev: StepRequested?.Invoke(-1); break;
            case Next: StepRequested?.Invoke(1); break;
            case CloseBtn: _box.Focus(); CloseRequested?.Invoke(); break;
            default: _box.Focus(); break;
        }
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var r = new RectangleF(0, 0, Width, Height);
        Gfx.FillRound(g, c.Surface, r, Dpi(10f));
        Gfx.DrawRound(g, _box.Focused ? c.Primary : c.BorderStrong, r, Dpi(10f), Dpi(1.4f));
        Gfx.Text(g, "\uE721", OndaTheme.IconFont, RtlRect(new Rectangle(Dpi(8), 0, Dpi(24), Height)), c.TextMuted, Gfx.Center);
        if (Status.Length > 0) Gfx.Text(g, Status, OndaTheme.FontSmall, StatusRect, _none ? c.Danger : c.TextMuted, Gfx.Center);
        for (int i = 0; i < 3; i++)
        {
            var b = ButtonRect(i);
            bool on = i == CloseBtn || _any;
            if (_hot == i && on) Gfx.FillRound(g, ColorX.Alpha(c.Text, 18), b, Dpi(6f));
            Gfx.Text(g, i == Prev ? "\uE70E" : i == Next ? "\uE70D" : "\uE711", OndaTheme.IconFontSmall, b, on ? c.Text : ColorX.Alpha(c.TextMuted, 100), Gfx.Center);
        }
    }
}
