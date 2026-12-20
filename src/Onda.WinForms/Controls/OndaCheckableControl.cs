using System.ComponentModel;

namespace Onda;

/// <summary>Switch, CheckBox ve Radio için ortak taban.</summary>
[DefaultEvent("CheckedChanged"), DefaultProperty("Checked"), ToolboxItem(false)]
public abstract class OndaCheckableControl : OndaControl, IOndaAccessible
{
    bool _checked;

    /// <summary><see cref="Checked"/> değeri değişince.</summary>
    public event EventHandler? CheckedChanged;

    protected OndaCheckableControl()
    {
        Size = new Size(Dpi(160), Dpi(28));
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    /// <summary>İşaretli/açık mı.</summary>
    [Category("Onda"), DefaultValue(false), Bindable(true)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            OnCheckedChanged(EventArgs.Empty);
            Invalidate();
        }
    }

    protected virtual void OnCheckedChanged(EventArgs e)
    {
        CheckedChanged?.Invoke(this, e);
        A11yNotify(AccessibleEvents.StateChange);
        A11yNotify(AccessibleEvents.NameChange);
    }

    // ---------------- Erişilebilirlik ----------------

    private protected override bool SupportsRtl => true;

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    /// <summary>Ekran okuyucudaki rol (CheckBox/Switch: CheckButton, Radio: RadioButton).</summary>
    protected virtual AccessibleRole A11yRole => AccessibleRole.CheckButton;

#if NETFRAMEWORK
    string? IOndaAccessible.A11yValue => null;
    string? IOndaAccessible.A11yDescription => null;
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => default;
    void IOndaAccessible.A11yChildAction(int i) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => A11yRole;
    string IOndaAccessible.A11yName => Text;
    AccessibleStates IOndaAccessible.A11yState => _checked ? AccessibleStates.Checked : AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => _checked && A11yRole == AccessibleRole.CheckButton ? OndaStrings.Current.Close : OndaStrings.Current.ActionSelect;
    void IOndaAccessible.A11yDoDefaultAction() { if (Enabled) Toggle(); }

    /// <summary>Tıklamada ne olacağı (varsayılan: tersine çevir).</summary>
    protected virtual void Toggle() => Checked = !Checked;

    protected override void OnClick(EventArgs e) { Toggle(); base.OnClick(e); }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space) Toggle();
        base.OnKeyUp(e);
    }

    /// <summary>Metni göstergenin sağına çizer.</summary>
    protected void DrawLabel(Graphics g, int x)
    {
        if (Text.Length == 0) return;
        var col = Enabled ? C.Text : C.TextMuted;
        Gfx.Text(g, Text, Font, RtlRect(new Rectangle(x, 0, Width - x, Height)), col);
    }

    protected void DrawFocus(Graphics g, RectangleF around, float radius)
    {
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(C.Primary, 110), RectangleF.Inflate(around, Dpi(3), Dpi(3)), radius + Dpi(3), Dpi(2f));
    }
}
