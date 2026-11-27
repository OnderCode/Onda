using System.ComponentModel;

namespace Onda;

/// <summary>Switch, CheckBox ve Radio için ortak taban.</summary>
[DefaultEvent("CheckedChanged"), DefaultProperty("Checked"), ToolboxItem(false)]
public abstract class OndaCheckableControl : OndaControl
{
    bool _checked;

    public event EventHandler? CheckedChanged;

    protected OndaCheckableControl()
    {
        Size = new Size(160, 28);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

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

    protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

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
        Gfx.Text(g, Text, Font, new Rectangle(x, 0, Width - x, Height), col);
    }

    protected void DrawFocus(Graphics g, RectangleF around, float radius)
    {
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(C.Primary, 110), RectangleF.Inflate(around, 3, 3), radius + 3, 2f);
    }
}
