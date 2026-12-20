using System.ComponentModel;

namespace Onda;

/// <summary>Titremesiz, temaya uyan düz kapsayıcı. Ekranın zemini için idealdir.</summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaPanel))]
[Designer(typeof(Onda.Design.OndaContainerDesigner))]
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

    /// <summary>Mantıksal (96 DPI) pikseli bu kapsayıcının DPI'ına göre ölçekler.</summary>
    protected int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
    protected float Dpi(float px) => OndaDpi.ScaleFor(px, DeviceDpi);
    protected float DpiScale => DeviceDpi / 96f;

    /// <summary>DPI değişince çağrılır (alt sınıflar önbellek sıfırlar).</summary>
    protected virtual void OnDpiScaleChanged() { }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        OnDpiScaleChanged();
        PerformLayout();
        Invalidate();
    }

    readonly ThemeGate _themeGate = new();

    void ThemeChanged(object? s, EventArgs e) { if (!_themeGate.Defer(this, ApplyThemeAll)) ApplyThemeAll(); }

    void ApplyThemeAll() { if (!IsDisposed) { Apply(); ApplyScrollBarTheme(); Invalidate(true); } }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyScrollBarTheme();
        if (_themeGate.TakeDirty()) ApplyThemeAll();
    }

    // AutoScroll'un Windows kaydırma çubukları koyu temada da açık renkli kalıyordu: pencere temasını moda göre seç
    void ApplyScrollBarTheme()
    {
        if (!IsHandleCreated || !AutoScroll) return;
        // SetWindowTheme pencereye eşzamanlı mesaj gönderir: başka iş parçacığından çağrılırsa (tema arka planda
        // değişirse) o iş parçacığının mesaj döngüsünü bekleyip kilitlenebilir; bu yüzden yalnız kendi iş parçacığında
        if (InvokeRequired) { try { BeginInvoke(new Action(ApplyScrollBarTheme)); } catch (InvalidOperationException) { } return; }
        try { SetWindowTheme(Handle, OndaTheme.Mode == OndaThemeMode.Dark ? "DarkMode_Explorer" : "Explorer", null); }
        catch (EntryPointNotFoundException) { }
        catch (DllNotFoundException) { }
    }

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);
    void Apply() => base.BackColor = ThemeBack;

    Color ThemeBack => _surface ? OndaTheme.Colors.Surface : OndaTheme.Colors.Background;

    /// <inheritdoc />
    public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

    // Zemin rengi temadan gelir: tasarımcı yazarsa uygulama koyu temada açılınca panel açık renkte kalırdı
    bool ShouldSerializeBackColor() => base.BackColor != ThemeBack;

    /// <inheritdoc />
    public override void ResetBackColor() => Apply();

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
