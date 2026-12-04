using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Bul çubuğunun metin kutusu: Enter ve Esc tuşları forma gitmez, kutunun KeyDown'una gelir.</summary>
[ToolboxItem(false)]
internal sealed class CodeBarTextBox : TextBox
{
    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        return k == Keys.Enter || k == Keys.Escape || base.IsInputKey(keyData);
    }
}

/// <summary>
/// Düzenleyicinin sağ üstünde açılan küçük çubuk: Bul (sonraki/önceki, büyük/küçük harf, "3 / 12"), Değiştir ve Satıra git.
/// Yalnız arayüzdür; arama mantığı düzenleyicidedir.
/// </summary>
[ToolboxItem(false)]
internal sealed class CodeFindBar : OndaControl
{
    internal enum BarMode { Find, Replace, GoTo }

    const int Toggle = 0, Case = 1, Prev = 2, Next = 3, Close = 4, Replace = 5, ReplaceAll = 6;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, string lParam);

    readonly CodeBarTextBox _find = new() { BorderStyle = BorderStyle.None };
    readonly CodeBarTextBox _repl = new() { BorderStyle = BorderStyle.None };
    readonly List<(Rectangle Rect, int Id)> _hits = new();
    Rectangle _findField, _replField, _statusRect;
    BarMode _mode = BarMode.Find;
    bool _case, _noResult;
    string _status = "";
    int _hot = -1;

    public event Action? QueryChanged, CaseChanged, ModeChanged, CloseRequested, ReplaceRequested, ReplaceAllRequested;
    public event Action<bool>? FindRequested;
    public event Action<int>? GoToRequested;

    public CodeFindBar()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        foreach (var t in new[] { _find, _repl })
        {
            t.Font = OndaTheme.Font;
            t.HandleCreated += (_, _) => ApplyCues();
            Controls.Add(t);
        }
        _find.TextChanged += (_, _) => { if (_mode != BarMode.GoTo) QueryChanged?.Invoke(); };
        _find.KeyDown += (_, e) => FieldKey(e, true);
        _repl.KeyDown += (_, e) => FieldKey(e, false);
        _find.KeyPress += (_, e) => { if (_mode == BarMode.GoTo && !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
        _find.Enter += (_, _) => Invalidate();
        _find.Leave += (_, _) => Invalidate();
        _repl.Enter += (_, _) => Invalidate();
        _repl.Leave += (_, _) => Invalidate();
        ApplyColors();
        LayoutBar();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public BarMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value) return;
            var old = _mode;
            _mode = value;
            if (old == BarMode.GoTo || value == BarMode.GoTo) _find.Text = "";
            LayoutBar();
            ApplyCues();
            ModeChanged?.Invoke();
            Invalidate();
        }
    }

    public string Query => _find.Text;
    public string Replacement => _repl.Text;
    public bool MatchCase => _case;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int GoToMax { get; set; } = 1;

    public void SetQuery(string text) { _find.Text = text ?? ""; }

    public void FocusField(bool selectAll)
    {
        _find.Focus();
        if (selectAll) _find.SelectAll();
    }

    public void SetStatus(string text, bool noResult)
    {
        if (_status == text && _noResult == noResult) return;
        _status = text; _noResult = noResult;
        Invalidate();
    }

    void ApplyColors()
    {
        var c = C;
        foreach (var t in new[] { _find, _repl }) { t.BackColor = c.SurfaceAlt; t.ForeColor = c.Text; }
    }

    void ApplyCues()
    {
        var s = OndaStrings.Current;
        if (_find.IsHandleCreated) SendMessage(_find.Handle, 0x1501, (IntPtr)1, _mode == BarMode.GoTo ? string.Format(s.CodeGoToPlaceholder, GoToMax) : s.CodeFindPlaceholder);
        if (_repl.IsHandleCreated) SendMessage(_repl.Handle, 0x1501, (IntPtr)1, s.CodeReplacePlaceholder);
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() { ApplyColors(); }

    // ---------------- yerleşim ----------------

    int RowH => Dpi(28);
    int PadB => Dpi(6);

    /// <summary>Çubuğu en çok <paramref name="maxWidth"/> genişliğinde boyutlandırır.</summary>
    public void FitTo(int maxWidth)
    {
        int w = _mode == BarMode.GoTo ? Dpi(250) : Dpi(396);
        int h = PadB * 2 + RowH + (_mode == BarMode.Replace ? RowH + Dpi(4) : 0);
        Size = new Size(Math.Min(w, maxWidth), h);
        LayoutBar();
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutBar(); }

    void LayoutBar()
    {
        _hits.Clear();
        int pad = PadB, rowH = RowH, w = Width, btn = Dpi(26);
        int x = pad;
        int right = w - pad;
        if (_mode != BarMode.GoTo)
        {
            _hits.Add((new Rectangle(pad, pad, Dpi(22), rowH), Toggle));
            x = pad + Dpi(24);
        }
        _hits.Add((new Rectangle(right - btn, pad, btn, rowH), Close));
        right -= btn;
        if (_mode != BarMode.GoTo)
        {
            _hits.Add((new Rectangle(right - btn, pad, btn, rowH), Next)); right -= btn;
            _hits.Add((new Rectangle(right - btn, pad, btn, rowH), Prev)); right -= btn;
            _statusRect = new Rectangle(right - Dpi(66), pad, Dpi(66), rowH); right -= Dpi(66);
            _hits.Add((new Rectangle(right - Dpi(28), pad, Dpi(28), rowH), Case)); right -= Dpi(28);
        }
        else _statusRect = Rectangle.Empty;

        _findField = new Rectangle(x, pad + Dpi(1), Math.Max(Dpi(40), right - Dpi(4) - x), rowH - Dpi(2));
        PlaceBox(_find, _findField);

        if (_mode == BarMode.Replace)
        {
            int y2 = pad + rowH + Dpi(4);
            int rr = w - pad;
            _hits.Add((new Rectangle(rr - Dpi(46), y2, Dpi(46), rowH), ReplaceAll)); rr -= Dpi(46) + Dpi(4);
            _hits.Add((new Rectangle(rr - Dpi(76), y2, Dpi(76), rowH), Replace)); rr -= Dpi(76) + Dpi(6);
            _replField = new Rectangle(x, y2 + Dpi(1), Math.Max(Dpi(40), rr - x), rowH - Dpi(2));
            PlaceBox(_repl, _replField);
            _repl.Visible = true;
        }
        else
        {
            _replField = Rectangle.Empty;
            _repl.Visible = false;
        }
    }

    void PlaceBox(TextBox t, Rectangle field)
    {
        int h = t.PreferredHeight;
        t.SetBounds(field.X + Dpi(9), field.Y + (field.Height - h) / 2, Math.Max(10, field.Width - Dpi(18)), h);
    }

    // ---------------- klavye ----------------

    void FieldKey(KeyEventArgs e, bool isFind)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter:
                if (_mode == BarMode.GoTo)
                {
                    if (int.TryParse(_find.Text, out int line)) GoToRequested?.Invoke(MathX.Clamp(line, 1, Math.Max(1, GoToMax)));
                }
                else if (!isFind) { if (e.Control && e.Alt) ReplaceAllRequested?.Invoke(); else ReplaceRequested?.Invoke(); }
                else FindRequested?.Invoke(!e.Shift);
                break;
            case Keys.Escape: CloseRequested?.Invoke(); break;
            case Keys.F3: if (_mode != BarMode.GoTo) FindRequested?.Invoke(!e.Shift); break;
            case Keys.C when e.Alt && _mode != BarMode.GoTo: ToggleCase(); break;
            case Keys.Down when _mode != BarMode.GoTo && isFind: FindRequested?.Invoke(true); break;
            case Keys.Up when _mode != BarMode.GoTo && isFind: FindRequested?.Invoke(false); break;
            default: return;
        }
        e.Handled = e.SuppressKeyPress = true;
    }

    void ToggleCase() { _case = !_case; Invalidate(); CaseChanged?.Invoke(); }

    // ---------------- fare ----------------

    int HitAt(Point p)
    {
        foreach (var (r, id) in _hits) if (r.Contains(p)) return id;
        return -1;
    }

    string TipFor(int id)
    {
        var s = OndaStrings.Current;
        return id switch
        {
            Toggle => s.CodeToggleReplaceTip,
            Case => s.CodeMatchCaseTip,
            Prev => s.CodePreviousTip,
            Next => s.CodeNextTip,
            Close => s.CloseWithEsc,
            ReplaceAll => s.CodeReplaceAllTip,
            _ => "",
        };
    }

    string ShortcutFor(int id) => id switch
    {
        Toggle => "Ctrl+H",
        Case => "Alt+C",
        Prev => "Shift+Enter",
        Next => "Enter",
        ReplaceAll => "Ctrl+Alt+Enter",
        _ => "",
    };

    Rectangle RectOf(int id)
    {
        foreach (var (r, i) in _hits) if (i == id) return r;
        return Rectangle.Empty;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitAt(e.Location);
        if (h == _hot) return;
        _hot = h;
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
        Invalidate();
        string tip = h >= 0 ? TipFor(h) : "";
        if (tip.Length > 0) OndaTooltip.Show(this, RectOf(h), tip, null, 450, ShortcutFor(h));
        else OndaTooltip.Hide();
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
            case Toggle: Mode = _mode == BarMode.Replace ? BarMode.Find : BarMode.Replace; break;
            case Case: ToggleCase(); break;
            case Prev: FindRequested?.Invoke(false); break;
            case Next: FindRequested?.Invoke(true); break;
            case Close: CloseRequested?.Invoke(); break;
            case Replace: ReplaceRequested?.Invoke(); break;
            case ReplaceAll: ReplaceAllRequested?.Invoke(); break;
        }
    }

    // ---------------- çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var full = new RectangleF(0, 0, Width, Height);
        float rad = Dpi(10f);
        Gfx.FillRound(g, c.Surface, full, rad);
        Gfx.DrawRound(g, c.BorderStrong, full, rad, 1f);

        PaintField(g, _findField, _find.Focused, _noResult && _mode != BarMode.GoTo && _find.Text.Length > 0);
        if (_mode == BarMode.Replace) PaintField(g, _replField, _repl.Focused, false);

        foreach (var (r, id) in _hits)
        {
            bool hot = _hot == id;
            switch (id)
            {
                case Toggle:
                    Icon(g, r, _mode == BarMode.Replace ? "\uE70D" : "\uE76C", hot, false);
                    break;
                case Case:
                    Pill(g, r, hot, _case);
                    Gfx.Text(g, "Aa", OndaTheme.FontSemiboldSmall, r, _case ? c.Primary : c.TextMuted, Gfx.Center);
                    break;
                case Prev: Icon(g, r, "\uE70E", hot, false); break;
                case Next: Icon(g, r, "\uE70D", hot, false); break;
                case Close: Icon(g, r, "\uE711", hot, false); break;
                case Replace:
                case ReplaceAll:
                    {
                        var rr = Rectangle.Inflate(r, 0, -Dpi(1));
                        Gfx.FillRound(g, hot ? ColorX.Alpha(c.Primary, 30) : c.SurfaceAlt, rr, Dpi(7f));
                        Gfx.DrawRound(g, hot ? ColorX.Alpha(c.Primary, 120) : c.Border, rr, Dpi(7f), 1f);
                        var s = OndaStrings.Current;
                        Gfx.Text(g, id == Replace ? s.CodeReplace : s.CodeReplaceAll, OndaTheme.FontSemiboldSmall, rr, c.Text, Gfx.Center);
                        break;
                    }
            }
        }

        if (!_statusRect.IsEmpty && _status.Length > 0)
        {
            const TextFormatFlags rightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            Gfx.Text(g, _status, OndaTheme.FontSmall, new Rectangle(_statusRect.X, _statusRect.Y, _statusRect.Width - Dpi(4), _statusRect.Height),
                _noResult ? c.Danger : c.TextMuted, rightFlags);
        }
    }

    void PaintField(Graphics g, Rectangle field, bool focused, bool error)
    {
        if (field.IsEmpty) return;
        var c = C;
        float rad = Dpi(7f);
        Gfx.FillRound(g, c.SurfaceAlt, field, rad);
        Gfx.DrawRound(g, error ? ColorX.Alpha(c.Danger, 200) : focused ? ColorX.Alpha(c.Primary, 190) : c.Border, field, rad, focused || error ? 1.5f : 1f);
    }

    void Pill(Graphics g, Rectangle r, bool hot, bool on)
    {
        var c = C;
        var rr = Rectangle.Inflate(r, -Dpi(1), -Dpi(2));
        if (on) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 40), rr, Dpi(6f));
        else if (hot) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), rr, Dpi(6f));
    }

    void Icon(Graphics g, Rectangle r, string glyph, bool hot, bool on)
    {
        Pill(g, r, hot, on);
        Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, hot ? C.Text : C.TextMuted, Gfx.Center);
    }
}
