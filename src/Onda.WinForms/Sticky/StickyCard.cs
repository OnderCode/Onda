namespace Onda;

/// <summary>
/// Not kartı. Okurken odağı almaz (fareyle üstüne gelince ya da alana girince açılır); kısayolla açılınca ve yazarken etkin penceredir.
/// </summary>
internal sealed class StickyCard : Form
{
    const int PageSize = 4, MaxLines = 10;

    readonly StickyEngine _engine;
    readonly int _dpi;
    readonly bool _rtl;
    readonly List<(Rectangle R, string Text, Font Font, Color Color)> _texts = new();
    readonly List<int> _lines = new();
    Rectangle _box;
    OndaStickyNote? _old;       // düzenlenen not
    DateTime?[] _untils = Array.Empty<DateTime?>();
    TextBox? _input;
    OndaSegmented? _until;
    OndaButton? _save;
    string _text = "", _firstText = "";
    DateTime? _untilDate;
    int _from;
    bool _done, _building;

    public StickyCard(StickyEngine engine, StickySpot spot, bool active, bool edit)
    {
        (_engine, Spot, Active, Editing) = (engine, spot, active, edit);
        _dpi = spot.Host.DeviceDpi;
        _rtl = spot.Host.RightToLeft == RightToLeft.Yes;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        KeyPreview = true;
        RightToLeft = _rtl ? RightToLeft.Yes : RightToLeft.No;
        BackColor = StickyPaint.Paper;
        Font = OndaTheme.Font;
        AccessibleRole = AccessibleRole.Alert;
        TrailEngine.Current.Ignore(this);
        Build();
    }

    public StickySpot Spot { get; }

    /// <summary>Klavye kartta.</summary>
    public bool Active { get; private set; }
    public bool Editing { get; private set; }
    bool Dirty => Editing && !_done && StickyEngine.Tidy(_text).Length > 0 && (_text != _firstText || (_old != null && _untilDate != _old.Until));

    // testler
    internal TextBox? Input => _input;
    internal OndaSegmented? UntilChoice => _until;
    internal IEnumerable<OndaButton> Buttons => Controls.OfType<OndaButton>();

    int Dpi(int px) => OndaDpi.ScaleFor(px, _dpi);

    protected override bool ShowWithoutActivation => !Active;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80;        // TOOLWINDOW: Alt+Tab'da görünmez
            cp.ClassStyle |= 0x20000;  // gölge
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21 && !Active) { m.Result = (IntPtr)3; return; } // WM_MOUSEACTIVATE → MA_NOACTIVATE
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 3); }

    public void Open()
    {
        if (Spot.ScreenBounds() is { } at) Place(at);
        var bounds = Bounds;
        if (Spot.Host.FindForm() is { } owner) Show(owner); else Show();
        if (Bounds != bounds) Bounds = bounds; // farklı ölçekli ekranda yeniden boyutlanabilir
        if (Active) { Activate(); FocusFirst(); }
        else AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
    }

    void FocusFirst()
    {
        if (_input != null) { _input.Focus(); _input.SelectionStart = _input.TextLength; }
        else Controls.OfType<OndaButton>().OrderBy(b => b.TabIndex).FirstOrDefault()?.Focus();
    }

    // ---------------- Yer ----------------

    public void Place(Rectangle anchor)
    {
        var r = Place(Size, anchor, Screen.FromRectangle(anchor).WorkingArea, Dpi(8), _rtl);
        if (Location != r) Location = r;
    }

    /// <summary>Alanın yanında: soldan sağa sağında, yer yoksa öbür yanında, o da yoksa altında ya da üstünde.</summary>
    internal static Point Place(Size card, Rectangle at, Rectangle wa, int gap, bool rtl)
    {
        int right = at.Right + gap, left = at.Left - gap - card.Width;
        bool fitsRight = right + card.Width <= wa.Right, fitsLeft = left >= wa.Left;
        if (fitsRight || fitsLeft)
        {
            int x = rtl ? (fitsLeft ? left : right) : fitsRight ? right : left;
            return new Point(x, MathX.Clamp(at.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - card.Height)));
        }
        int y = at.Bottom + gap + card.Height <= wa.Bottom ? at.Bottom + gap : Math.Max(wa.Top, at.Top - gap - card.Height);
        return new Point(MathX.Clamp(rtl ? at.Left : at.Right - card.Width, wa.Left, Math.Max(wa.Left, wa.Right - card.Width)), y);
    }

    // ---------------- İçerik ----------------

    void Build()
    {
        _building = true;
        SuspendLayout();
        foreach (var c in Controls.Cast<Control>().ToList()) c.Dispose();
        Controls.Clear();
        _texts.Clear(); _lines.Clear();
        _box = Rectangle.Empty; _input = null; _until = null; _save = null;
        int height = Editing ? BuildEdit() : BuildView();
        ClientSize = new Size(Dpi(304), height);
        if (_rtl) foreach (Control c in Controls) c.Left = ClientSize.Width - c.Right;
        ResumeLayout(false);
        _building = false;
        Invalidate();
    }

    int BuildView()
    {
        var c = OndaTheme.Colors;
        var s = OndaStrings.Current;
        int pad = Dpi(14), w = Dpi(304) - pad * 2, y = Dpi(12), tab = 0;
        var notes = _engine.NotesAt(Spot);
        if (_from >= notes.Count) _from = 0;
        var add = Button(s.StickyAdd, OndaButtonKind.Ghost, () => Write(null));
        add.Text = ""; add.Icon = "\uE710"; add.AccessibleName = s.StickyAdd; add.Width = Dpi(30);
        add.Location = new Point(pad + w - add.Width + Dpi(6), y - Dpi(6));
        OndaTooltip.Set(add, s.StickyAdd);
        _texts.Add((new Rectangle(pad, y, w - Dpi(34), Dpi(18)), Spot.Label, OndaTheme.FontSemiboldSmall, StickyPaint.Muted));
        y += Dpi(26);
        var spoken = new List<string>();
        int shown = 0;
        foreach (var n in notes.Skip(_from).Take(PageSize))
        {
            if (shown++ > 0) { _lines.Add(y); y += Dpi(12); }
            int h = TextHeight(n.Text, w);
            _texts.Add((new Rectangle(pad, y, w, h), n.Text, OndaTheme.Font, c.Text));
            y += h + Dpi(6);
            string meta = Meta(n);
            int mh = Math.Min(TextRenderer.MeasureText(meta, OndaTheme.FontSmall, new Size(w, 0), Wrap).Height, Dpi(36));
            _texts.Add((new Rectangle(pad, y, w, mh), meta, OndaTheme.FontSmall, StickyPaint.Muted));
            y += mh + Dpi(8);
            spoken.Add(string.Format(s.StickyReadFormat, n.Label.Length > 0 ? n.Label : Spot.Label, n.Text, meta));
            int x = pad;
            if (_engine.MayRemove(n))
            {
                var b = Button(s.StickyDone, OndaButtonKind.Secondary, () => Done(n));
                b.Icon = "\uE73E"; b.Location = new Point(x, y); b.TabIndex = tab++;
                OndaTooltip.Set(b, s.StickyDoneHint);
                x = b.Right + Dpi(6);
            }
            if (_engine.IsMine(n))
            {
                var b = Button(s.StickyEdit, OndaButtonKind.Ghost, () => Write(n));
                b.Location = new Point(x, y); b.TabIndex = tab++;
                x = b.Right;
            }
            y += x > pad ? Dpi(30 + 12) : Dpi(6);
        }
        if (notes.Count > PageSize)
        {
            int next = _from + PageSize < notes.Count ? _from + PageSize : 0;
            var more = Button(string.Format(s.StickyMoreFormat, notes.Count - PageSize), OndaButtonKind.Ghost, () => { _from = next; Rebuild(); });
            more.Location = new Point(pad - Dpi(6), y - Dpi(4)); more.TabIndex = tab++;
            y += Dpi(34);
        }
        add.TabIndex = tab;
        AccessibleName = string.Join(" ", spoken);
        return y;
    }

    string Meta(OndaStickyNote n)
    {
        var parts = new List<string>();
        if (n.Label.Length > 0 && !string.Equals(n.Label, Spot.Label, StringComparison.CurrentCultureIgnoreCase)) parts.Add(n.Label);
        if (n.Author.Length > 0) parts.Add(n.Author);
        parts.Add(OndaTimeline.FormatRelative(n.CreatedAt, _engine.Now()));
        if (n.Until is { } u) parts.Add(string.Format(OndaStrings.Current.StickyUntilFormat, u.ToString("d")));
        return string.Join("  ·  ", parts);
    }

    const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    static int TextHeight(string text, int w) =>
        Math.Min(TextRenderer.MeasureText(text, OndaTheme.Font, new Size(w, 0), Wrap).Height, OndaTheme.Font.Height * MaxLines);

    int BuildEdit()
    {
        var c = OndaTheme.Colors;
        var s = OndaStrings.Current;
        int pad = Dpi(14), w = Dpi(304) - pad * 2, y = Dpi(12);
        string title = string.Format(_old == null ? s.StickyNewFormat : s.StickyEditFormat, Spot.Label);
        AccessibleName = title;
        _texts.Add((new Rectangle(pad, y, w, Dpi(18)), title, OndaTheme.FontSemiboldSmall, StickyPaint.Muted));
        y += Dpi(26);

        _box = new Rectangle(pad, y, w, OndaTheme.Font.Height * 4 + Dpi(18));
        _input = new TextBox
        {
            Multiline = true, AcceptsReturn = true, BorderStyle = BorderStyle.None, MaxLength = OndaStickyNote.MaxTextLength, Font = OndaTheme.Font,
            BackColor = c.Surface, ForeColor = c.Text, Text = _text, AccessibleName = s.StickyTextName, AccessibleDescription = s.StickyKeys, TabIndex = 0,
            Bounds = Rectangle.Inflate(_box, -Dpi(10), -Dpi(9)),
        };
        _input.TextChanged += (_, _) => { _text = _input.Text; _save!.Enabled = StickyEngine.Tidy(_text).Length > 0; };
        _input.GotFocus += (_, _) => Invalidate(_box);
        _input.LostFocus += (_, _) => Invalidate(_box);
        _input.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || e.Shift || e.Alt) return;
            e.SuppressKeyPress = e.Handled = true;
            Commit();
        };
        Controls.Add(_input);
        y = _box.Bottom + Dpi(10);

        var today = _engine.Now().Date;
        var items = new List<string> { s.StickyForever, s.StickyTomorrow, s.StickyWeek, s.StickyMonth };
        var dates = new List<DateTime?> { null, today.AddDays(1), today.AddDays(7), today.AddMonths(1) };
        if (_untilDate is { } u && !dates.Contains(u)) { items.Add(u.ToString("M").Length > 8 ? u.ToString("dd.MM") : u.ToString("M")); dates.Add(u); }
        _untils = dates.ToArray();
        _until = new OndaSegmented { Items = items.ToArray(), SelectedIndex = dates.IndexOf(_untilDate), Bounds = new Rectangle(pad, y, w, Dpi(32)), TabIndex = 1, AccessibleName = s.StickyUntilName };
        _until.SelectedIndexChanged += (_, _) => { if (!_building) _untilDate = _untils[_until.SelectedIndex]; };
        Controls.Add(_until);
        y += Dpi(32 + 10);

        _save = Button(s.Save, OndaButtonKind.Primary, Commit);
        _save.TabIndex = 2; _save.Enabled = StickyEngine.Tidy(_text).Length > 0;
        _save.Location = new Point(pad + w - _save.Width, y);
        var cancel = Button(s.Cancel, OndaButtonKind.Ghost, Cancel);
        cancel.TabIndex = 3;
        cancel.Location = new Point(_save.Left - Dpi(6) - cancel.Width, y);
        y += Dpi(30 + 8);
        _texts.Add((new Rectangle(pad, y, w, Dpi(16)), s.StickyKeys, OndaTheme.FontSmall, StickyPaint.Muted));
        return y + Dpi(26);
    }

    OndaButton Button(string text, OndaButtonKind kind, Action click)
    {
        // okuma kipinde düğme odak almaz: alsaydı kart etkinleşir, kullanıcının bulunduğu alan odağı yitirirdi
        var b = new OndaButton { Text = text, Kind = kind, ButtonSize = OndaButtonSize.Small, TabStop = Active, CausesValidation = false };
        b.Width = Gfx.Measure(text, OndaTheme.FontSemibold).Width + Dpi(kind == OndaButtonKind.Secondary ? 46 : 26);
        b.Click += (_, _) => click();
        Controls.Add(b);
        return b;
    }

    // Düğmenin kendi tıklaması bitmeden onu yok etme
    void Rebuild() => BeginInvoke(new Action(() => { if (!IsDisposed) { Build(); Replace(); if (Active) FocusFirst(); } }));

    void Replace() { if (Spot.ScreenBounds() is { } at) Place(at); }

    // ---------------- İşler ----------------

    void Done(OndaStickyNote n)
    {
        if (!_engine.Remove(n)) return;
        if (_engine.NotesAt(Spot).Count == 0) Close(); else Rebuild();
    }

    void Write(OndaStickyNote? n)
    {
        _old = n;
        _text = _firstText = n?.Text ?? "";
        _untilDate = n?.Until?.Date;
        Editing = Active = true;
        Activate();
        Rebuild();
    }

    void Cancel()
    {
        _done = true;
        Close();
    }

    void Commit()
    {
        if (StickyEngine.Tidy(_text).Length == 0) return;
        if (!Store()) return;
        _done = true;
        Close();
    }

    bool Store()
    {
        if (_old == null) return _engine.Save(_engine.NewNote(Spot, _text, _untilDate));
        var n = _old.Clone();
        n.Text = StickyEngine.Tidy(_text);
        n.Until = _untilDate;
        n.CreatedAt = _engine.Now();
        return _engine.Save(n);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Cancel(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        // yazılmış not kaybolmasın: kullanıcı başka yere bakıp dönebilir
        if (Active && IsHandleCreated && !_done && !Dirty) BeginInvoke(new Action(() => { if (!IsDisposed && ActiveForm != this && !Dirty) Close(); }));
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        // form, not yazılırken kaydedilip kapatıldı: yazılan not da kaydedilir
        if (!RecreatingHandle && Dirty) { _done = true; Store(); }
        _engine.CardClosing(this);
        base.OnHandleDestroyed(e);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = OndaTheme.Colors;
        Rectangle R(Rectangle r) => _rtl ? Gfx.Mirror(r, ClientSize.Width) : r;
        if (!_box.IsEmpty)
        {
            Gfx.FillRound(g, c.Surface, R(_box), Dpi(6));
            Gfx.DrawRound(g, _input!.Focused ? c.Primary : c.Border, R(_box), Dpi(6), _input.Focused ? 1.6f * _dpi / 96f : 1f);
        }
        using var line = new Pen(StickyPaint.Edge);
        foreach (int y in _lines) g.DrawLine(line, Dpi(14), y, ClientSize.Width - Dpi(14), y);
        foreach (var (r, text, font, color) in _texts)
            Gfx.TextRtl(g, text, font, R(r), color, font == OndaTheme.FontSemiboldSmall ? Gfx.Left : Wrap, _rtl);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        g.DrawRectangle(line, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        using var top = new SolidBrush(c.Warning);
        g.FillRectangle(top, 0, 0, ClientSize.Width, Dpi(3));
    }
}
