using System.ComponentModel;

namespace Onda;

public enum OndaLabelStyle { Body, Strong, Muted, Caption, Title, Header, Code }

/// <summary>Temaya uyan yazı. Style ile başlık, alt yazı vb. seçilir.</summary>
[ToolboxItem(true)]
public class OndaLabel : Label
{
    OndaLabelStyle _style = OndaLabelStyle.Body;

    public OndaLabel()
    {
        BackColor = Color.Transparent;
        AutoSize = true;
        UseMnemonic = false;
        OndaTheme.Changed += ThemeChanged;
        Apply();
    }

    [Category("Onda"), DefaultValue(OndaLabelStyle.Body)]
    public OndaLabelStyle Style { get => _style; set { _style = value; Apply(); } }

    void ThemeChanged(object? s, EventArgs e) { if (!IsDisposed) Apply(); }

    void Apply()
    {
        var c = OndaTheme.Colors;
        Font = _style switch
        {
            OndaLabelStyle.Header => OndaTheme.FontHeader,
            OndaLabelStyle.Title => OndaTheme.FontTitle,
            OndaLabelStyle.Strong => OndaTheme.FontSemibold,
            OndaLabelStyle.Caption => OndaTheme.FontSmall,
            OndaLabelStyle.Code => OndaTheme.FontMono,
            _ => OndaTheme.Font,
        };
        ForeColor = _style is OndaLabelStyle.Muted or OndaLabelStyle.Caption ? c.TextMuted : c.Text;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
