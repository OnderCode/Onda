using System.ComponentModel;

namespace Onda;

/// <summary>Titremesiz, temaya uyan düz kapsayıcı. Ekranın zemini için idealdir.</summary>
[ToolboxItem(true)]
public class OndaPanel : Panel
{
    bool _surface;

    public OndaPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        OndaTheme.Changed += ThemeChanged;
        Apply();
    }

    /// <summary>true: kart rengi (Surface), false: zemin rengi (Background).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool UseSurface { get => _surface; set { _surface = value; Apply(); } }

    void ThemeChanged(object? s, EventArgs e) { if (!IsDisposed) { Apply(); Invalidate(true); } }
    void Apply() => BackColor = _surface ? OndaTheme.Colors.Surface : OndaTheme.Colors.Background;

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
