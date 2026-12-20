namespace Onda.Stok;

/// <summary>Sayfaların ortak tabanı: ana pencereyi dolduran, tema zemin rengini izleyen UserControl.</summary>
public class SayfaTabani : UserControl
{
    /// <summary>Boş sayfa.</summary>
    public SayfaTabani()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        BackColor = OndaTheme.Colors.Background;
        OndaTheme.Changed += TemaDegisti;
    }

    void TemaDegisti(object? sender, EventArgs e)
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) BeginInvoke(new Action(() => BackColor = OndaTheme.Colors.Background));
        else BackColor = OndaTheme.Colors.Background;
    }

    bool _aynali;

    /// <summary>Sayfa görünür olunca çağrılır: pencere yönü değiştiyse mutlak konumlu kontrolleri aynalar.</summary>
    public void YonDenetle()
    {
        bool rtl = RightToLeft == RightToLeft.Yes;
        if (rtl == _aynali) return;
        _aynali = rtl;
        Yon.Aynala(this);
    }

    /// <summary>Sayfa menüden her seçildiğinde çağrılır.</summary>
    public virtual void Gosterildi() { }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= TemaDegisti;
        base.Dispose(disposing);
    }
}
