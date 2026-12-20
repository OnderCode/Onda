using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>
/// Bölünmüş düğme: solda ana eylem, sağdaki ok ile açılan menü ("Kaydet ▾ → Kaydet ve kapat / Kaydet ve yeni").
/// Görünüm, boyut, ikon, kısayol gösterimi ve yükleniyor durumu <see cref="OndaButton"/> ile aynıdır; menü <see cref="OndaContextMenu"/> ile açılır.
/// Alt+↓ ya da F4 menüyü klavyeyle açar. <see cref="RememberLast"/> açıksa son seçilen öğe ana eylem olur.
/// </summary>
[ToolboxItem(true), DefaultEvent("ButtonClick")]
[System.Drawing.ToolboxBitmap(typeof(OndaSplitButton))]
public class OndaSplitButton : OndaButton, IOndaAccessible
{
    readonly Collection<OndaContextMenuItem> _items = new();
    OndaContextMenu? _menu;
    OndaContextMenuItem? _last;
    string? _origText, _origIcon, _moreText;
    bool _rememberLast, _arrowHover, _pressArrow, _openOnDown, _tipShown;

    /// <summary>Ana düğmeye (okun solundaki bölüme) basılınca. <see cref="Control.Click"/> ile birlikte tetiklenir.</summary>
    public event EventHandler? ButtonClick;

    /// <summary>Menüden bir öğe seçilince (öğenin kendi <see cref="OndaContextMenuItem.Click"/> olayından sonra).</summary>
    public event EventHandler<OndaContextMenuItemEventArgs>? ItemClick;

    /// <summary>Bölünmüş düğmeyi oluşturur.</summary>
    public OndaSplitButton()
    {
        Size = new Size(Dpi(150), Dpi(36));
        Text = "";
    }

    /// <summary>Ok ile açılan menünün öğeleri.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Collection<OndaContextMenuItem> Items => _items;

    /// <summary>Menüye metin, ikon ve eylemle öğe ekler.</summary>
    public OndaContextMenuItem AddItem(string text, string icon = "", Action? onClick = null, string shortcut = "")
    {
        var it = new OndaContextMenuItem(text, icon, onClick, shortcut);
        _items.Add(it);
        return it;
    }

    /// <summary>Menüye ayırıcı çizgi ekler.</summary>
    public void AddSeparator() => _items.Add(OndaContextMenuItem.Separator());

    /// <summary>Son seçilen menü öğesi ana eylem olur: düğmenin metni ve ikonu o öğeye döner, ana bölüme basmak onu çalıştırır.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool RememberLast
    {
        get => _rememberLast;
        set { if (_rememberLast == value) return; _rememberLast = value; if (!value) ResetLast(); }
    }

    /// <summary><see cref="RememberLast"/> ile ana eylem yapılmış öğe (yoksa null).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaContextMenuItem? LastItem => _last;

    /// <summary>Hatırlanan öğeyi unutur; düğme özgün metnine ve ikonuna döner.</summary>
    public void ResetLast()
    {
        if (_last == null) return;
        foreach (var it in _items) it.Checked = false;
        _last = null;
        if (_origText != null) Text = _origText;
        if (_origIcon != null) Icon = _origIcon;
        _origText = _origIcon = null;
        Invalidate();
    }

    /// <summary>Ok düğmesinin ipucu ve ekran okuyucu adı (boşsa dil metni).</summary>
    [Category("Onda")]
    public string MoreText { get => _moreText ?? OndaStrings.Current.SplitButtonMore; set => _moreText = value; }
    bool ShouldSerializeMoreText() => _moreText != null;
    void ResetMoreText() => _moreText = null;

    /// <summary>Menü açık mı.</summary>
    [Browsable(false)]
    public bool IsMenuOpen => _menu is { IsOpen: true };

    // ---------------- Yerleşim ----------------

    /// <summary>Ok bölümünün genişliği (piksel).</summary>
    internal int ArrowWidth => Dpi(30);

    /// <summary>Ok bölümünün dikdörtgeni.</summary>
    internal Rectangle ArrowRect => new(Width - ArrowWidth, 0, ArrowWidth, Height);

    /// <summary>Ana bölümün dikdörtgeni.</summary>
    internal Rectangle MainRect => new(0, 0, Math.Max(0, Width - ArrowWidth), Height);

    private protected override int ContentReserve => ArrowWidth;

    // ok bölümü sağda sabit: bu düğme henüz yerleşimi yansıtmaz, yalnız metin okuma yönü sağdan sola olur
    private protected override bool SupportsRtl => false;

    // ---------------- Menü ----------------

    /// <summary>Menüyü düğmenin altında açar.</summary>
    public void ShowMenu() => OpenMenu(false);

    internal void OpenMenu(bool selectFirst)
    {
        if (IsMenuOpen || !Enabled || Busy || _items.Count == 0) return;
        _menu = new OndaContextMenu();
        foreach (var it in _items) _menu.Items.Add(it);
        _menu.ItemClicked += (_, e) => ItemChosen(e.Item);
        _menu.Closed += (_, _) => { Invalidate(); };
        _menu.OpenBelow(this, new Rectangle(0, 0, Width, Height), selectFirst);
        Invalidate();
    }

    internal void OnClickForTest() => OnClick(EventArgs.Empty);

    internal void ItemChosen(OndaContextMenuItem item)
    {
        if (_rememberLast)
        {
            _origText ??= Text;
            _origIcon ??= Icon;
            _last = item;
            foreach (var it in _items) it.Checked = ReferenceEquals(it, item);
            if (item.Text.Length > 0) Text = item.Text;
            if (item.Icon.Length > 0) Icon = item.Icon;
        }
        ItemClick?.Invoke(this, new OndaContextMenuItemEventArgs(item));
        Invalidate();
    }

    // ---------------- Davranış ----------------

    /// <summary>İmleç ok bölümünde mi.</summary>
    internal bool InArrow(Point p) => ArrowRect.Contains(p);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool a = InArrow(e.Location);
        if (a != _arrowHover)
        {
            _arrowHover = a;
            Invalidate();
            if (a && Enabled) { OndaTooltip.Show(this, ArrowRect, MoreText); _tipShown = true; }
            else HideTip();
        }
    }

    void HideTip()
    {
        if (!_tipShown) return;
        _tipShown = false;
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_arrowHover) { _arrowHover = false; Invalidate(); }
        HideTip();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressArrow = InArrow(e.Location);
            _openOnDown = IsMenuOpen;
            HideTip();
        }
        base.OnMouseDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        bool arrow = _pressArrow;
        bool wasOpen = _openOnDown;
        _pressArrow = _openOnDown = false;
        if (Busy) return;
        if (arrow)
        {
            if (!wasOpen) OpenMenu(false);
            return;
        }
        if (_rememberLast && _last != null)
        {
            _last.RaiseClick();
            ItemClick?.Invoke(this, new OndaContextMenuItemEventArgs(_last));
            return;
        }
        base.OnClick(e);
        ButtonClick?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        if (k == Keys.F4 || ((keyData & Keys.Alt) != 0 && k == Keys.Down)) return true;
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down))
        {
            e.Handled = e.SuppressKeyPress = true;
            OpenMenu(true);
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _menu?.Close();
        base.Dispose(disposing);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Smooth();
        var (bg, fg, _) = Colors();
        var ar = ArrowRect;
        bool hot = Enabled && (_arrowHover || IsMenuOpen);

        if (hot)
        {
            int a = IsFilled ? 46 : 26;
            Gfx.FillRound(g, ColorX.Alpha(IsFilled ? Color.White : fg, a),
                new RectangleF(ar.X + Dpi(2.5f), Dpi(3.5f), ar.Width - Dpi(5f), Height - Dpi(7f)), Math.Max(Dpi(3f), Radius - Dpi(3f)));
        }

        // ayırıcı çizgi
        int dy = Dpi(8);
        using (var pen = new Pen(ColorX.Alpha(IsFilled ? Color.White : fg, IsFilled ? 90 : 70)))
            g.DrawLine(pen, ar.X, dy, ar.X, Height - dy);

        Gfx.Text(g, "", OndaTheme.IconFontSmall, ar, fg, Gfx.Center);
    }

    // ---------------- Erişilebilirlik ----------------

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    int IOndaAccessible.A11yChildCount => 2;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => ChildInfo(i);
    void IOndaAccessible.A11yChildAction(int i) => ChildAction(i);
#else
    int IOndaAccessible.A11yChildCount => 2;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => ChildInfo(i);
    void IOndaAccessible.A11yChildAction(int i) => ChildAction(i);
#endif

    OndaA11yChild ChildInfo(int i) => i == 0
        ? new OndaA11yChild(Text, AccessibleRole.PushButton, AccessibleStates.Focusable, MainRect, null, OndaStrings.Current.ActionClick)
        : new OndaA11yChild(MoreText, AccessibleRole.ButtonDropDown, AccessibleStates.Focusable | (IsMenuOpen ? AccessibleStates.Expanded : AccessibleStates.Collapsed), ArrowRect, null, OndaStrings.Current.ActionClick);

    void ChildAction(int i)
    {
        if (i == 0) PerformClick();
        else OpenMenu(true);
    }

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.SplitButton;
    string IOndaAccessible.A11yName => Text.Length > 0 ? Text : Action != OndaAction.None ? OndaActions.Get(Action).Text : "";
    string? IOndaAccessible.A11yValue => null;
    AccessibleStates IOndaAccessible.A11yState => (Busy ? AccessibleStates.Busy : AccessibleStates.None) | (IsMenuOpen ? AccessibleStates.Expanded : AccessibleStates.Collapsed);
    string? IOndaAccessible.A11yDefaultAction => OndaStrings.Current.ActionClick;
    void IOndaAccessible.A11yDoDefaultAction() => PerformClick();
}
