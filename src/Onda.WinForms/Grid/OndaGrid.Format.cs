using System.ComponentModel;

namespace Onda;

// Koşullu biçim: kurallar (FormatRules) ve hücre başına CellFormatting olayı.
public partial class OndaGrid
{
    /// <summary>
    /// Koşullu biçim kuralları: koşulu tutan hücre (ya da <see cref="OndaFormatRule.ApplyToRow"/> ile bütün satır)
    /// renklenir/kalınlaşır. Kurallar sırayla uygulanır; sonra gelen öncekinin rengini ezer.
    /// Listeyi değiştirdikten sonra <see cref="Control.Invalidate()"/> çağırın.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaFormatRule> FormatRules { get; } = new();

    /// <summary>
    /// Her görünen hücre çizilmeden önce: kurallardan gelen biçim önceden doldurulmuş olarak gelir, değiştirilebilir.
    /// Sık tetiklenir; içinde ağır iş yapmayın.
    /// </summary>
    public event EventHandler<OndaCellFormatEventArgs>? CellFormatting;

    bool HasFormatting => FormatRules.Count > 0 || CellFormatting != null || _past != null;

    readonly record struct Fmt(Color? Back, Color? Fore, bool Bold);

    // Satır kuralları (ApplyToRow ya da kolonsuz kurallar)
    Fmt RowFormat(object item, OndaPalette c)
    {
        Color? back = null, fore = null; bool bold = false;
        foreach (var r in FormatRules)
        {
            if (!r.IsRowRule || !r.Matches(item, this)) continue;
            Apply(r, c, ref back, ref fore, ref bold);
        }
        if (_past?.IsRemoved(item) == true) { back = ToneColors(OndaFormatTone.Danger, c).back; fore = c.TextMuted; }
        return new Fmt(back, fore, bold);
    }

    // Hücre: satır biçimi + o kolonun kuralları + olay. Back yalnız hücre zemini (satır zemini ayrıca çizilir).
    Fmt CellFormat(object item, OndaGridColumn col, int rowIndex, Fmt row, OndaPalette c)
    {
        Color? back = null, fore = row.Fore; bool bold = row.Bold;
        foreach (var r in FormatRules)
        {
            if (r.IsRowRule || r.Column != col || !r.Matches(item, this)) continue;
            Apply(r, c, ref back, ref fore, ref bold);
        }
        if (CellFormatting is { } h)
        {
            var e = new OndaCellFormatEventArgs(item, col, GetValue(col, item), rowIndex) { BackColor = back, ForeColor = fore, Bold = bold };
            h(this, e);
            back = e.BackColor; fore = e.ForeColor; bold = e.Bold;
        }
        PastCellFormat(item, col, c, ref back, ref fore);
        return new Fmt(back, fore, bold);
    }

    // Test yardımcısı: hücrenin görünen biçimi (zemin: hücre zemini, yoksa satır zemini).
    internal (Color? back, Color? fore, bool bold) TestCellFormat(object item, OndaGridColumn col)
    {
        var c = C;
        var row = RowFormat(item, c);
        var cell = CellFormat(item, col, IndexOfItem(item), row, c);
        return (cell.Back ?? row.Back, cell.Fore, cell.Bold);
    }

    static void Apply(OndaFormatRule r, OndaPalette c, ref Color? back, ref Color? fore, ref bool bold)
    {
        if (r.Tone != OndaFormatTone.None)
        {
            var (tb, tf) = ToneColors(r.Tone, c);
            if (tb != null) back = tb;
            fore = tf;
        }
        if (r.BackColor is { } b) back = b;
        if (r.ForeColor is { } f) fore = f;
        if (r.Bold) bold = true;
    }

    /// <summary>Tonun zemin ve yazı renkleri (açık/koyu temaya göre; Muted'da zemin yok).</summary>
    internal static (Color? back, Color fore) ToneColors(OndaFormatTone tone, OndaPalette c)
    {
        if (tone == OndaFormatTone.Muted) return (null, c.TextMuted);
        var baseColor = tone switch
        {
            OndaFormatTone.Success => c.Success,
            OndaFormatTone.Warning => c.Warning,
            OndaFormatTone.Danger => c.Danger,
            OndaFormatTone.Info => c.Info,
            _ => c.Primary,
        };
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        var back = ColorX.Alpha(baseColor, light ? 30 : 46);
        var fore = light ? ColorX.Readable(ColorX.Shade(baseColor, -0.25f)) : ColorX.Shade(baseColor, 0.25f);
        return (back, fore);
    }
}

/// <summary>Koşullu biçim tonu: renk temadan alınır, açık ve koyu temada okunur kalır.</summary>
public enum OndaFormatTone
{
    /// <summary>Ton yok (yalnız açık renkler/kalınlık).</summary>
    None,
    /// <summary>Tema ana rengi.</summary>
    Primary,
    /// <summary>Başarı (yeşil).</summary>
    Success,
    /// <summary>Uyarı (sarı/turuncu).</summary>
    Warning,
    /// <summary>Tehlike (kırmızı).</summary>
    Danger,
    /// <summary>Bilgi (mavi).</summary>
    Info,
    /// <summary>Soluk yazı, zemin yok (pasif kayıtlar için).</summary>
    Muted,
}

/// <summary>
/// Koşullu biçim kuralı. Örnek: <c>OndaFormatRule.LessThan(stokKolonu, 1, OndaFormatTone.Danger)</c>,
/// <c>OndaFormatRule.Row(x =&gt; ((Urun)x).Pasif, OndaFormatTone.Muted)</c>.
/// </summary>
public sealed class OndaFormatRule
{
    /// <summary>Koşulun değerini okuyacağı ve (satıra uygulanmıyorsa) biçimlenecek kolon.</summary>
    public OndaGridColumn? Column { get; set; }
    /// <summary>Kolonun ham değeri üzerinde koşul.</summary>
    public Func<object?, bool>? When { get; set; }
    /// <summary>Satır nesnesi üzerinde koşul (When ile birlikte verilirse ikisi de tutmalı).</summary>
    public Func<object, bool>? WhenRow { get; set; }
    /// <summary>Temadan gelen renk tonu.</summary>
    public OndaFormatTone Tone { get; set; }
    /// <summary>Açık zemin rengi (tonu ezer).</summary>
    public Color? BackColor { get; set; }
    /// <summary>Açık yazı rengi (tonu ezer).</summary>
    public Color? ForeColor { get; set; }
    /// <summary>Yazı kalın.</summary>
    public bool Bold { get; set; }
    /// <summary>Koşul tutunca bütün satır biçimlenir (yalnız <see cref="Column"/> değil).</summary>
    public bool ApplyToRow { get; set; }

    internal bool IsRowRule => ApplyToRow || Column == null;

    internal bool Matches(object item, OndaGrid grid)
    {
        if (When == null && WhenRow == null) return false;
        try
        {
            if (WhenRow != null && !WhenRow(item)) return false;
            if (When != null)
            {
                if (Column == null) return false;
                if (!When(grid.GetValue(Column, item))) return false;
            }
            return true;
        }
        catch { return false; } // kullanıcı koşulundaki hata çizimi bozmasın
    }

    /// <summary>Kolon değeri koşulu tutunca o hücreyi (ya da satırı) biçimler.</summary>
    public static OndaFormatRule Where(OndaGridColumn column, Func<object?, bool> when, OndaFormatTone tone, bool applyToRow = false) =>
        new() { Column = column ?? throw new ArgumentNullException(nameof(column)), When = when ?? throw new ArgumentNullException(nameof(when)), Tone = tone, ApplyToRow = applyToRow };

    /// <summary>Satır nesnesi koşulu tutunca bütün satırı biçimler.</summary>
    public static OndaFormatRule Row(Func<object, bool> when, OndaFormatTone tone) =>
        new() { WhenRow = when ?? throw new ArgumentNullException(nameof(when)), Tone = tone, ApplyToRow = true };

    /// <summary>Sayısal değer <paramref name="limit"/>'ten küçükse.</summary>
    public static OndaFormatRule LessThan(OndaGridColumn column, double limit, OndaFormatTone tone, bool applyToRow = false) =>
        Where(column, v => OndaValues.ToNumber(v) is double d && d < limit, tone, applyToRow);

    /// <summary>Sayısal değer <paramref name="limit"/>'ten büyükse.</summary>
    public static OndaFormatRule GreaterThan(OndaGridColumn column, double limit, OndaFormatTone tone, bool applyToRow = false) =>
        Where(column, v => OndaValues.ToNumber(v) is double d && d > limit, tone, applyToRow);

    /// <summary>Değer verilen değere eşitse (metinde büyük/küçük harf duyarsız).</summary>
    public static OndaFormatRule EqualTo(OndaGridColumn column, object? value, OndaFormatTone tone, bool applyToRow = false) =>
        Where(column, v => value is string s ? string.Equals(v?.ToString(), s, StringComparison.CurrentCultureIgnoreCase) : Equals(v, value), tone, applyToRow);
}

/// <summary>Hücre biçimleme bilgisi (<see cref="OndaGrid.CellFormatting"/>).</summary>
public sealed class OndaCellFormatEventArgs : EventArgs
{
    /// <summary>Olay bilgisini oluşturur.</summary>
    public OndaCellFormatEventArgs(object item, OndaGridColumn column, object? value, int rowIndex)
    {
        Item = item; Column = column; Value = value; RowIndex = rowIndex;
    }

    /// <summary>Satır nesnesi.</summary>
    public object Item { get; }
    /// <summary>Kolon.</summary>
    public OndaGridColumn Column { get; }
    /// <summary>Hücrenin ham değeri.</summary>
    public object? Value { get; }
    /// <summary>Satırın ekrandaki sırası.</summary>
    public int RowIndex { get; }
    /// <summary>Hücre zemini (null: yok). Satır kuralının zemini ayrıca altta çizilir.</summary>
    public Color? BackColor { get; set; }
    /// <summary>Yazı rengi (null: varsayılan).</summary>
    public Color? ForeColor { get; set; }
    /// <summary>Yazı kalın.</summary>
    public bool Bold { get; set; }
}
