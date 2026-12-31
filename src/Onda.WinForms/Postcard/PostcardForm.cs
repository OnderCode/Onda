using System.ComponentModel;
using System.Windows.Forms.Automation;

namespace Onda;

/// <summary>Resmin önizlemesi: üstte kolonlar, ortada resim, altta kopyala ve kaydet.</summary>
[ToolboxItem(false)]
internal sealed class PostcardForm : OndaForm
{
    readonly OndaPostcard _owner;
    readonly OndaGrid _grid;
    readonly IReadOnlyList<object> _items;
    readonly List<OndaGridColumn> _all;
    readonly HashSet<OndaGridColumn> _off = new();
    readonly string? _mixed;
    string _title;

    internal readonly PostcardChips Chips;
    internal readonly PostcardView View = new();
    readonly OndaLabel _info = new() { Style = OndaLabelStyle.Muted, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    internal readonly OndaButton CopyButton = new() { Kind = OndaButtonKind.Primary, Icon = "\uE8C8" };
    internal readonly OndaButton SaveButton = new() { Kind = OndaButtonKind.Secondary, Icon = OndaIcons.Save, Shortcut = Keys.Control | Keys.S };

    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);

    public PostcardForm(OndaPostcard owner, OndaGrid grid, IReadOnlyList<object> items, string title)
    {
        _owner = owner; _grid = grid; _items = items; _title = title;
        _all = grid.ShownColumns.ToList();
        _mixed = owner.MixedWarning(grid, items);
        var s = OndaStrings.Current;
        RightToLeft = grid.RightToLeft;
        Text = s.PostcardWindow;
        TitleIcon = "\uE72D";
        CloseOnEscape = true;
        ShowInTaskbar = false;
        ShowMinimizeButton = false;
        StartPosition = FormStartPosition.CenterParent;
        Chips = new PostcardChips(_all.Select(c => (PostcardCard.Caption(c), owner.IsLocked(c))).ToArray());
        CopyButton.Text = s.PostcardCopy;
        SaveButton.Text = s.PostcardSave;
        View.TitleHint = s.PostcardAddTitle;
        View.Warning = _mixed;

        Controls.AddRange(new Control[] { Chips, View, SaveButton, CopyButton, _info });
        Chips.TabIndex = 1; View.TabIndex = 2; SaveButton.TabIndex = 3; CopyButton.TabIndex = 0;
        AcceptButton = CopyButton;
        Chips.Toggled += (_, i) => Toggle(_all[i]);
        View.ColumnClicked += (_, c) => Toggle(c);
        View.TitleEdited += (_, t) => { if (t == _title) return; _title = t; Reload(); };
        CopyButton.Click += (_, _) => Share(false);
        SaveButton.Click += (_, _) => Share(true);

        Reload();
        FitToCard();
    }

    internal string Title => _title;
    internal IReadOnlyList<OndaGridColumn> InImage => _all.Where(c => !_owner.IsLocked(c) && !_off.Contains(c)).ToList();
    /// <summary>Test: ekran okuyucuya son bildirilen metin.</summary>
    internal string LastAnnounced = "";

    // Pencere resme göre açılır; uzun listede ekrana sığar ve resim kaydırılır.
    void FitToCard()
    {
        var wa = Screen.FromControl(_grid).WorkingArea;
        int w = Math.Min(Dpi(680), wa.Width - Dpi(40));
        int chrome = CaptionPx + Dpi(12) + Chips.HeightFor(w - Dpi(32)) + Dpi(12) + Dpi(64) + Dpi(4);
        int h = MathX.Clamp(chrome + (int)View.WantedHeight(w), Dpi(420), Math.Max(Dpi(420), (int)(wa.Height * 0.9)));
        MinimumSize = new Size(Math.Min(Dpi(520), w), Math.Min(Dpi(380), h));
        Size = new Size(w, h);
    }

    void Reload()
    {
        var card = new PostcardCard(_owner.Read(_grid, _items, InImage, _title, OndaStrings.Current.PostcardAddTitle));
        View.SetCard(card, _title);
        for (int i = 0; i < _all.Count; i++) Chips.SetOn(i, !_owner.IsLocked(_all[i]) && !_off.Contains(_all[i]));
        // başlık boşken önizlemede duran öneri yazısı resimde yer tutmaz: ölçü gerçek resimden
        var real = _title.Length > 0 ? card : new PostcardCard(_owner.Read(_grid, _items, InImage, ""));
        var px = real.PixelSize(2f);
        _info.Text = OndaStrings.Format(OndaStrings.Current.PostcardInfoFormat, OndaStrings.Format(OndaStrings.Current.RecordsFormat, _items.Count), px.Width, px.Height);
    }

    void Toggle(OndaGridColumn col)
    {
        var s = OndaStrings.Current;
        if (_owner.IsLocked(col)) { Say(OndaStrings.Format(s.PostcardLockedFormat, PostcardCard.Caption(col))); return; }
        bool hide = !_off.Contains(col);
        if (hide && InImage.Count == 1) { Say(s.PostcardLastColumn); _info.Text = s.PostcardLastColumn; return; }
        if (hide) _off.Add(col); else _off.Remove(col);
        Reload();
        Say(OndaStrings.Format(hide ? s.PostcardHiddenFormat : s.PostcardShownFormat, PostcardCard.Caption(col)));
    }

    void Say(string text)
    {
        LastAnnounced = text;
        if (IsHandleCreated)
            AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, text);
    }

    internal void Share(bool toFile)
    {
        View.EndTitleEdit(true);
        if (_owner.Share(this, _items, InImage, _title, _mixed, toFile)) Close();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CopyButton.Focus();
        if (_mixed != null) Say(_mixed);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (View.EditingTitle && keyData is Keys.Enter or Keys.Escape) { View.EndTitleEdit(keyData == Keys.Enter); return true; }
        if (keyData == Keys.F2) { View.BeginTitleEdit(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Chips == null) return; // taban kurucu çalışırken
        var r = DisplayRectangle;
        bool rtl = RightToLeft == RightToLeft.Yes;
        Rectangle M(Rectangle x) => rtl ? new Rectangle(r.Left + r.Right - x.Right, x.Y, x.Width, x.Height) : x;
        int pad = Dpi(16), foot = Dpi(64), bh = Dpi(36), by = r.Bottom - foot + (foot - bh) / 2;
        int ch = Chips.HeightFor(r.Width - pad * 2);
        Chips.SetBounds(r.X + pad, r.Y + Dpi(12), r.Width - pad * 2, ch);
        int top = Chips.Bottom + Dpi(12);
        View.SetBounds(r.X, top, r.Width, Math.Max(0, r.Bottom - foot - top));
        int cw = Gfx.Measure(CopyButton.Text, OndaTheme.FontSemibold).Width + Dpi(58), sw = Gfx.Measure(SaveButton.Text, OndaTheme.FontSemibold).Width + Dpi(110);
        CopyButton.Bounds = M(new Rectangle(r.Right - pad - cw, by, cw, bh));
        SaveButton.Bounds = M(new Rectangle(r.Right - pad - cw - Dpi(8) - sw, by, sw, bh));
        _info.Bounds = M(new Rectangle(r.X + pad, by, Math.Max(0, r.Width - pad * 2 - cw - sw - Dpi(24)), bh));
    }
}

/// <summary>Önizlemedeki resim: kolonların üstüne tıklanınca çıkar, başlığa tıklanınca yerinde düzenlenir.</summary>
[ToolboxItem(false)]
internal sealed class PostcardView : PrintScrollSurface
{
    PostcardCard? _card;
    Bitmap? _image;
    string _title = "";
    TextBox? _edit;
    int _hover = -1;       // Hits içindeki sıra; TitleHover: başlık
    const int TitleHover = -2;

    public event EventHandler<OndaGridColumn>? ColumnClicked;
    public event EventHandler<string>? TitleEdited;

    public string TitleHint = "";
    public string? Warning;

    int Margin_ => Dpi(20);
    float Zoom => Math.Min(Dpi(1f), (Width - Margin_ * 2) / Math.Max(1f, _card?.Size.Width ?? 1f));
    int WarnHeight(int width) => Warning == null ? 0
        : TextRenderer.MeasureText(Warning, OndaTheme.FontSemiboldSmall, new Size(Math.Max(1, width - Margin_ * 2 - Dpi(48)), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Dpi(20);
    float CardTop => Margin_ + (Warning == null ? 0 : WarnHeight(Width) + Dpi(14));

    protected override float ContentHeight => _card == null ? 0 : CardTop + _card.Size.Height * Zoom + Margin_;
    protected override string SurfaceName => _title.Length > 0 ? OndaStrings.Current.PostcardWindow + ": " + _title : OndaStrings.Current.PostcardWindow;
    private protected override bool SupportsRtl => true;

    internal PostcardCard? Card => _card;
    internal bool EditingTitle => _edit != null;
    internal TextBox? Editor => _edit;

    public float WantedHeight(int width)
        => _card == null ? 0 : Margin_ * 2 + (Warning == null ? 0 : WarnHeight(width) + Dpi(14)) + _card.Size.Height * Math.Min(Dpi(1f), (width - Margin_ * 2) / _card.Size.Width);

    public void SetCard(PostcardCard card, string title)
    {
        _card = card; _title = title;
        _hover = -1;
        DropImage();
        ClampScroll();
        Invalidate();
    }

    void DropImage() { _image?.Dispose(); _image = null; }

    RectangleF CardRect()
    {
        float z = Zoom, w = _card!.Size.Width * z;
        return new RectangleF((float)Math.Round((Width - w) / 2), (float)Math.Round(CardTop - ScrollY), w, _card.Size.Height * z);
    }

    RectangleF ToView(RectangleF r)
    {
        var c = CardRect(); float z = Zoom;
        return new RectangleF(c.X + r.X * z, c.Y + r.Y * z, r.Width * z, r.Height * z);
    }

    internal int HitAt(Point p)
    {
        if (_card == null) return -1;
        if (ToView(_card.TitleBounds).Contains(p)) return TitleHover;
        for (int i = 0; i < _card.Hits.Count; i++) if (ToView(_card.Hits[i].Bounds).Contains(p)) return i;
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        g.Clear(c.Background);
        if (_card == null) return;
        if (Warning != null)
        {
            var w = new Rectangle(Margin_, Margin_ - (int)ScrollY, Width - Margin_ * 2, WarnHeight(Width));
            Gfx.FillRound(g, ColorX.Alpha(c.Warning, 34), w, Dpi(6f));
            Gfx.DrawRound(g, ColorX.Alpha(c.Warning, 110), w, Dpi(6f));
            var color = ColorX.Readable(ColorX.Shade(c.Warning, OndaTheme.Mode == OndaThemeMode.Light ? -0.25f : 0));
            Gfx.Text(g, "\uE7BA", OndaTheme.IconFont, RtlRect(new Rectangle(w.X + Dpi(8), w.Y, Dpi(28), w.Height)), color, Gfx.Center);
            Gfx.Text(g, Warning, OndaTheme.FontSemiboldSmall, RtlRect(new Rectangle(w.X + Dpi(40), w.Y + Dpi(10), w.Width - Dpi(48), w.Height - Dpi(16))), color, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left);
        }
        var r = CardRect();
        _image ??= _card.Render(Zoom);
        for (int i = 3; i >= 1; i--) Gfx.FillRound(g, Color.FromArgb(OndaTheme.Mode == OndaThemeMode.Light ? 9 : 34, 0, 0, 0), new RectangleF(r.X - Dpi(1f) * i, r.Y + Dpi(1f), r.Width + Dpi(2f) * i, r.Height + Dpi(1f) * i), Dpi(4f));
        g.DrawImage(_image, new Rectangle((int)r.X, (int)r.Y, _image.Width, _image.Height));
        if (_hover >= 0 && _hover < _card.Hits.Count)
        {
            // çıkarılacak yer: resmin kendisi hep açık olduğu için renk de açık temadan
            var h = ToView(_card.Hits[_hover].Bounds);
            var red = OndaTheme.LightColors.Danger;
            Gfx.FillRound(g, ColorX.Alpha(red, 26), h, Dpi(4f));
            Gfx.DrawRound(g, ColorX.Alpha(red, 150), h, Dpi(4f), Dpi(1f));
        }
        else if (_hover == TitleHover && _edit == null)
            Gfx.DrawRound(g, ColorX.Alpha(OndaTheme.LightColors.Primary, 140), RectangleF.Inflate(ToView(_card.TitleBounds), Dpi(5f), Dpi(3f)), Dpi(4f), Dpi(1f));
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 160), new RectangleF(1, 1, Width - 2, Height - 2), Dpi(4f), Dpi(1.5f));
        PaintScrollbar(g);
    }

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = DraggingBar ? -1 : HitAt(e.Location);
        if (h == _hover) return;
        _hover = h;
        Cursor = h == TitleHover ? Cursors.IBeam : h >= 0 ? Cursors.Hand : Cursors.Default;
        var s = OndaStrings.Current;
        if (h == TitleHover) OndaTooltip.Show(this, Rectangle.Round(ToView(_card!.TitleBounds)), s.PostcardEditTitle);
        else if (h >= 0) OndaTooltip.Show(this, Rectangle.Round(ToView(_card!.Hits[h].Bounds)), OndaStrings.Format(s.PostcardHideFormat, PostcardCard.Caption(_card.Hits[h].Column)));
        else OndaTooltip.Hide();
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover == -1) return;
        _hover = -1;
        OndaTooltip.Hide();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || DraggingBar) return;
        if (_edit != null) EndTitleEdit(true);
        int h = HitAt(e.Location);
        if (h == TitleHover) { BeginTitleEdit(); return; }
        if (h < 0) return;
        OndaTooltip.Hide();
        ColumnClicked?.Invoke(this, _card!.Hits[h].Column);
    }

    protected override void OnScrolled() { if (_edit != null) EndTitleEdit(true); }

    protected override bool IsInputKey(Keys k) => k is Keys.Up or Keys.Down || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        float? to = e.KeyCode switch
        {
            Keys.Down => TargetY + WheelStep, Keys.Up => TargetY - WheelStep,
            Keys.PageDown => TargetY + Height * 0.9f, Keys.PageUp => TargetY - Height * 0.9f,
            Keys.Home => 0, Keys.End => MaxScroll, _ => null,
        };
        if (to is { } y) { SetScroll(y, true); e.Handled = true; }
    }

    // ---------------- Başlık ----------------

    public void BeginTitleEdit()
    {
        if (_edit != null || _card == null) return;
        SetScroll(0, false);
        OndaTooltip.Hide();
        var light = OndaTheme.LightColors;
        var r = Rectangle.Round(ToView(_card.TitleBounds));
        var t = new TextBox
        {
            Text = _title, BorderStyle = BorderStyle.None, BackColor = light.Surface, ForeColor = light.Text, MaxLength = 200,
            Font = new Font(OndaTheme.FontSemibold.FontFamily, 21 * Zoom, OndaTheme.FontSemibold.Style, GraphicsUnit.Pixel),
            AccessibleName = OndaStrings.Current.PostcardEditTitle, RightToLeft = RightToLeft,
        };
        t.SetBounds(r.X, r.Y, r.Width, r.Height);
        t.LostFocus += (_, _) => { if (_edit == t && IsHandleCreated) BeginInvoke(new Action(() => { if (_edit == t && !t.Focused) EndTitleEdit(true); })); };
        _edit = t;
        Controls.Add(t);
        t.Focus();
        t.SelectAll();
        Invalidate();
    }

    public void EndTitleEdit(bool keep)
    {
        if (_edit is not { } t) return;
        _edit = null;
        string text = t.Text.Trim();
        bool focused = t.Focused;
        if (focused) Focus();
        Controls.Remove(t);
        t.Font.Dispose();
        t.Dispose();
        Invalidate();
        if (keep) TitleEdited?.Invoke(this, text);
    }

    protected override void OnSizeChanged(EventArgs e) { DropImage(); base.OnSizeChanged(e); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) DropImage();
        base.Dispose(disposing);
    }
}

/// <summary>Kolon düğmeleri: açık olanlar resimdedir. Oklarla gezilir, Boşluk açar ve kapatır.</summary>
[ToolboxItem(false)]
internal sealed class PostcardChips : OndaControl, IOndaAccessible
{
    readonly (string Text, bool Locked)[] _items;
    readonly bool[] _on;
    int _focus, _hover = -1;

    public event EventHandler<int>? Toggled;

    public PostcardChips((string, bool)[] items)
    {
        _items = items;
        _on = new bool[items.Length];
        TabStop = true;
        AccessibleName = OndaStrings.Current.PostcardColumns;
    }

    private protected override bool SupportsRtl => true;

    public void SetOn(int i, bool on) { if (_on[i] == on) return; _on[i] = on; Invalidate(); A11yNotify(AccessibleEvents.StateChange, i); }

    int ChipH => Dpi(28);

    List<Rectangle> Rects(int width)
    {
        var list = new List<Rectangle>(_items.Length);
        int x = 0, y = 0, gap = Dpi(6);
        foreach (var it in _items)
        {
            int w = Math.Min(width, Gfx.Measure(it.Text, OndaTheme.FontSemiboldSmall).Width + Dpi(38));
            if (x > 0 && x + w > width) { x = 0; y += ChipH + gap; }
            list.Add(new Rectangle(x, y, w, ChipH));
            x += w + gap;
        }
        return list;
    }

    public int HeightFor(int width) => _items.Length == 0 ? 0 : Rects(Math.Max(1, width)).Max(r => r.Bottom);

    int At(Point p) { p = RtlPoint(p); return Rects(Width).FindIndex(r => r.Contains(p)); }

    void Toggle(int i) { if (i >= 0 && i < _items.Length) { _focus = i; Toggled?.Invoke(this, i); Invalidate(); } }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = At(e.Location);
        if (h == _hover) return;
        _hover = h;
        Cursor = h >= 0 && !_items[h].Locked ? Cursors.Hand : Cursors.Default;
        if (h >= 0 && _items[h].Locked) OndaTooltip.Show(this, RtlRect(Rects(Width)[h]), OndaStrings.Format(OndaStrings.Current.PostcardLockedFormat, _items[h].Text));
        else OndaTooltip.Hide();
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; OndaTooltip.Hide(); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Toggle(At(e.Location)); }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_items.Length == 0) return;
        int step = e.KeyCode switch { Keys.Right => IsRtl ? -1 : 1, Keys.Left => IsRtl ? 1 : -1, Keys.Down => 1, Keys.Up => -1, _ => 0 };
        if (step != 0) MoveTo(MathX.Clamp(_focus + step, 0, _items.Length - 1));
        else if (e.KeyCode == Keys.Home) MoveTo(0);
        else if (e.KeyCode == Keys.End) MoveTo(_items.Length - 1);
        else if (e.KeyCode == Keys.Space) Toggle(_focus);
        else return;
        e.Handled = true;
    }

    void MoveTo(int i) { _focus = i; Invalidate(); A11yNotify(AccessibleEvents.Focus, i); }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); A11yNotify(AccessibleEvents.Focus, _focus); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var rects = Rects(Width);
        for (int i = 0; i < _items.Length; i++)
        {
            var (text, locked) = _items[i];
            var at = rects[i];
            var r = RtlRect(at);
            bool on = _on[i], hot = i == _hover && !locked;
            if (on) Gfx.FillRound(g, ColorX.Alpha(c.Primary, hot ? 52 : 34), r, r.Height / 2f);
            else if (hot) Gfx.FillRound(g, c.SurfaceAlt, r, r.Height / 2f);
            Gfx.DrawRound(g, on ? ColorX.Alpha(c.Primary, 120) : c.Border, r, r.Height / 2f);
            var color = on ? ColorX.Readable(c.Primary) : c.TextMuted;
            string icon = locked ? "\uE72E" : on ? "\uE73E" : "\uE710";
            Gfx.Text(g, icon, OndaTheme.IconFontSmall, RtlRect(new Rectangle(at.X + Dpi(9), at.Y, Dpi(16), at.Height)), color, Gfx.Center);
            Gfx.Text(g, text, OndaTheme.FontSemiboldSmall, RtlRect(new Rectangle(at.X + Dpi(28), at.Y, at.Width - Dpi(34), at.Height)), color, Gfx.Left);
            if (i == _focus && ShowFocusRing) Gfx.DrawRound(g, c.Primary, r, r.Height / 2f, Dpi(2f));
        }
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleName ?? "";
    int IOndaAccessible.A11yChildCount => _items.Length;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => new(_items[i].Text, AccessibleRole.CheckButton,
        (_on[i] ? AccessibleStates.Checked : AccessibleStates.None) | (_items[i].Locked ? AccessibleStates.Unavailable : AccessibleStates.Focusable)
        | (i == _focus && Focused ? AccessibleStates.Focused : AccessibleStates.None),
        RtlRect(Rects(Width)[i]), _items[i].Locked ? OndaStrings.Format(OndaStrings.Current.PostcardLockedFormat, _items[i].Text) : null,
        _items[i].Locked ? null : OndaStrings.Current.ActionSelect);
    void IOndaAccessible.A11yChildAction(int i) => Toggle(i);
}
