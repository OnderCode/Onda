using System.ComponentModel;

namespace Onda;

/// <summary>Odak çalmayan, gölgeli açılır pencere.</summary>
internal sealed class OndaPopup : Form
{
    public OndaPopup(Control content)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        Padding = new Padding(1);
        BackColor = OndaTheme.Colors.Border;
        content.Dock = DockStyle.Fill;
        Controls.Add(content);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x80; // NOACTIVATE | TOOLWINDOW
            cp.ClassStyle |= 0x20000;        // gölge
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } // WM_MOUSEACTIVATE → MA_NOACTIVATE
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 3); }

    public void ShowAt(Control anchor, Rectangle anchorRect, Size size)
    {
        var scr = anchor.RectangleToScreen(anchorRect);
        var wa = Screen.FromControl(anchor).WorkingArea;
        int gap = OndaDpi.ScaleFor(4, anchor.DeviceDpi);
        int y = scr.Bottom + gap;
        if (y + size.Height > wa.Bottom && scr.Top - gap - size.Height >= wa.Top) y = scr.Top - gap - size.Height;
        // sağdan sola kontrolde açılır pencere, sağ kenarı kontrolün sağ kenarına denk gelecek şekilde açılır
        int want = anchor.RightToLeft == RightToLeft.Yes ? scr.Right - size.Width : scr.Left;
        int x = Math.Max(wa.Left, Math.Min(want, wa.Right - size.Width));
        BackColor = OndaTheme.Colors.Border;
        var target = new Rectangle(x, y, size.Width, size.Height);
        Bounds = target;
        if (!Visible)
        {
            var owner = anchor.FindForm();
            if (owner != null) Show(owner); else Show();
            // Farklı DPI'lı ekranda gösterimde pencere yeniden ölçeklenebilir; hedef boyutu geri ver
            if (Bounds != target) Bounds = target;
        }
    }
}

/// <summary>Açılır listeli giriş kontrollerinin tabanı (Lookup, ComboBox, DatePicker).</summary>
[ToolboxItem(false)]
public abstract class OndaDropDownBase : OndaInputBase, IMessageFilter
{
    OndaPopup? _popup;
    Form? _hookedForm;

    protected bool IsOpen => _popup is { Visible: true };
    protected override int DropButtonWidth => Dpi(36);
    protected override AccessibleRole A11yInputRole => AccessibleRole.ComboBox;
    protected override AccessibleStates A11yExtraState => IsOpen ? AccessibleStates.Expanded : AccessibleStates.Collapsed;
    protected override bool IsActive => base.IsActive || IsOpen;

    /// <summary>Kapalıyken aşağı ok tuşu listeyi açsın mı.</summary>
    protected virtual bool OpenOnDownKey => true;

    protected abstract Control CreatePopupContent();
    protected abstract Size PopupSize { get; }
    protected virtual void OnPopupOpening() { }
    protected virtual void OnPopupClosed() { }
    /// <summary>Liste açıkken gelen tuş. İşlendiyse true.</summary>
    protected virtual bool OnPopupKey(KeyEventArgs e) => false;

    /// <summary>Açılır pencereyi açar; kontrol devre dışıysa ya da salt okunursa açmaz.</summary>
    public void OpenPopup()
    {
        if (IsOpen || !Enabled || (ReadOnly && !LooksEditableWhenReadOnly)) return;
        _popup ??= new OndaPopup(CreatePopupContent());
        OnPopupOpening();
        _popup.ShowAt(this, BoxRect, PopupSize);
        Application.AddMessageFilter(this);
        _hookedForm = FindForm();
        if (_hookedForm != null)
        {
            _hookedForm.Deactivate += OwnerChanged;
            _hookedForm.Move += OwnerChanged;
            _hookedForm.Resize += OwnerChanged;
        }
        Invalidate();
    }

    /// <summary>Açıkken boyutu içeriğe göre yeniler.</summary>
    protected void RefreshPopupBounds()
    {
        if (IsOpen) _popup!.ShowAt(this, BoxRect, PopupSize);
    }

    /// <summary>Açılır pencereyi kapatır.</summary>
    public void ClosePopup()
    {
        if (_popup == null || !_popup.Visible) return;
        _popup.Hide();
        Application.RemoveMessageFilter(this);
        if (_hookedForm != null)
        {
            _hookedForm.Deactivate -= OwnerChanged;
            _hookedForm.Move -= OwnerChanged;
            _hookedForm.Resize -= OwnerChanged;
            _hookedForm = null;
        }
        OnPopupClosed();
        Invalidate();
    }

    /// <summary>Açılır pencere açıksa kapatır, kapalıysa açar.</summary>
    public void TogglePopup() { if (IsOpen) ClosePopup(); else OpenPopup(); }

    void OwnerChanged(object? s, EventArgs e) => ClosePopup();

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        // dışarıya tıklanınca kapat
        if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
        {
            var c = FromHandle(m.HWnd);
            bool inside = c != null && (c == this || Contains(c) || c == _popup || (_popup != null && _popup.Contains(c)));
            if (!inside && IsHandleCreated) BeginInvoke(ClosePopup);
        }
        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (IsOpen && keyData == Keys.Escape) { ClosePopup(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnDropButtonClick() => TogglePopup();

    protected override void OnInputLeave()
    {
        ClosePopup();
        base.OnInputLeave();
    }

    protected override void OnInputKeyDown(KeyEventArgs e)
    {
        if (IsOpen)
        {
            if (OnPopupKey(e)) e.SuppressKeyPress = e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down) || (OpenOnDownKey && e.KeyCode == Keys.Down && !e.Alt && !e.Control))
        {
            OpenPopup();
            e.SuppressKeyPress = e.Handled = true;
            return;
        }
        base.OnInputKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ClosePopup();
            _popup?.Dispose();
        }
        base.Dispose(disposing);
    }
}
