using System.ComponentModel;

namespace Onda;

public enum OndaLabelStyle
{
    /// <summary>Normal gövde yazısı.</summary>
    Body,
    /// <summary>Yarı kalın vurgulu yazı.</summary>
    Strong,
    /// <summary>Soluk (ikincil) renkte yazı.</summary>
    Muted,
    /// <summary>Küçük, soluk açıklama yazısı.</summary>
    Caption,
    /// <summary>Başlık yazı tipi.</summary>
    Title,
    /// <summary>Büyük sayfa başlığı yazı tipi.</summary>
    Header,
    /// <summary>Sabit aralıklı (kod) yazı tipi.</summary>
    Code,
}

/// <summary>Temaya uyan yazı. Style ile başlık, alt yazı vb. seçilir.</summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaLabel))]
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

    /// <summary>Etiketin görünümü: yazı tipi ve rengi temadan bu stile göre seçilir.</summary>
    [Category("Onda"), DefaultValue(OndaLabelStyle.Body)]
    public OndaLabelStyle Style { get => _style; set { _style = value; Apply(); } }

    readonly ThemeGate _themeGate = new();

    void ThemeChanged(object? s, EventArgs e) { if (!_themeGate.Defer(this, ApplyIfAlive)) ApplyIfAlive(); }

    void ApplyIfAlive() { if (!IsDisposed) Apply(); }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_themeGate.TakeDirty()) ApplyIfAlive();
    }

    void Apply()
    {
        base.Font = StyleFont;
        base.ForeColor = StyleColor;
    }

    Font StyleFont => _style switch
    {
        OndaLabelStyle.Header => OndaTheme.FontHeader,
        OndaLabelStyle.Title => OndaTheme.FontTitle,
        OndaLabelStyle.Strong => OndaTheme.FontSemibold,
        OndaLabelStyle.Caption => OndaTheme.FontSmall,
        OndaLabelStyle.Code => OndaTheme.FontMono,
        _ => OndaTheme.Font,
    };

    Color StyleColor => _style is OndaLabelStyle.Muted or OndaLabelStyle.Caption ? OndaTheme.Colors.TextMuted : OndaTheme.Colors.Text;

    // ---------------- Tasarımcı ----------------
    // Yazı tipi ve renk Style ile temadan gelir; Visual Studio bunları koda yazarsa uygulama koyu temada
    // açıldığında etiket açık temanın rengiyle kalırdı. Yalnız elle değiştirilmişse yazılır.

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override Font Font { get => base.Font; set => base.Font = value; }

    bool ShouldSerializeFont() => !OndaDesign.SameFont(base.Font, StyleFont);

    /// <inheritdoc />
    public override void ResetFont() => base.Font = StyleFont;

    /// <inheritdoc />
    public override Color ForeColor { get => base.ForeColor; set => base.ForeColor = value; }

    bool ShouldSerializeForeColor() => base.ForeColor != StyleColor;

    /// <inheritdoc />
    public override void ResetForeColor() => base.ForeColor = StyleColor;

    /// <inheritdoc />
    public override Color BackColor { get => base.BackColor; set => base.BackColor = value; }

    bool ShouldSerializeBackColor() => base.BackColor != Color.Transparent;

    /// <inheritdoc />
    public override void ResetBackColor() => base.BackColor = Color.Transparent;

    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= ThemeChanged;
        base.Dispose(disposing);
    }
}
