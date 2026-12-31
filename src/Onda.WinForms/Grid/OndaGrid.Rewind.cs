using System.ComponentModel;

namespace Onda;

/// <summary>Tablonun geçmişteki bir anı: satırları ve değerleri <see cref="OndaRewind"/> verir.</summary>
internal interface IOndaGridPast
{
    /// <summary>Gösterilen an.</summary>
    DateTime Time { get; }
    /// <summary>Bugünkü satırlardan o anın satırları.</summary>
    List<object> Rows(List<object> live);
    /// <summary>Hücrenin o anki değeri; bugünküyle aynı kaynaktan okunacaksa false.</summary>
    bool TryGetValue(object item, OndaGridColumn col, out object? value);
    /// <summary>Satır bugün silinmiş mi.</summary>
    bool IsRemoved(object item);
    /// <summary>Az önce değişen hücrenin parıltısı (1 → 0).</summary>
    float Glow(object item, OndaGridColumn col);
    /// <summary>Çubukta anlatılan değişikliğin hücresi mi.</summary>
    bool IsFocus(object item, OndaGridColumn col);
    /// <summary>Hücrenin ipucu; söylenecek bir şey yoksa null.</summary>
    string? Tip(object item, OndaGridColumn col);
    /// <summary>Bugüne döner.</summary>
    void Exit();
}

// Geçmiş görünümü: OndaRewind bir an verince değerler GetValue üzerinden o andan okunur; sıralama, filtre, arama ve toplamlar da böylece o ana göre çalışır.
public partial class OndaGrid
{
    IOndaGridPast? _past;
    List<object>? _pastLive; // geçmişteyken bugünkü satırlar

    /// <summary>
    /// Tablo şu an geçmişteki bir anı mı gösteriyor (<see cref="OndaRewind"/>). Bu sırada tablo salt okunurdur ve
    /// <see cref="GetValue"/> o anki değeri döner; satır nesnelerinin kendisi ise bugünkü hâlindedir.
    /// </summary>
    [Browsable(false)]
    public bool IsRewound => _past != null;

    /// <summary>Tablo geçmişteyse gösterdiği an.</summary>
    internal DateTime? PastTime => _past?.Time;

    internal IReadOnlyList<object> LiveRows => _pastLive ?? _all;

    internal void SetPast(IOndaGridPast? past)
    {
        if (past == null && _past == null) return;
        if (_past == null) { EndFilterEdit(); EndEdit(); }
        bool moving = past != null && _past != null && _pastLive != null;
        _past = past;
        if (!moving) { RefreshData(); return; }
        _all = past!.Rows(_pastLive!);
        _data.SetSource(_all);
        ApplyView();
    }

    // RefreshData kaynağı okuduktan sonra çağırır.
    void ApplyPastRows()
    {
        if (_past == null) { _pastLive = null; return; }
        _pastLive = _all;
        _all = _past.Rows(_all);
    }

    /// <summary>Hücrenin bugünkü değeri (geçmişteyken de).</summary>
    internal object? LiveValue(OndaGridColumn col, object item) => col.Prop != null ? col.ReadValue(item) : null;

    internal string TextOf(OndaGridColumn col, object? value) => FormatValue(col, value);

    internal bool CanWrite(OndaGridColumn col) => !ServerMode && col.Prop is { IsReadOnly: false };

    internal bool WriteValue(object item, OndaGridColumn col, object? value) => SetCellValue(item, col, value);

    internal OndaGridColumn? ColumnOf(string field) => Columns.FirstOrDefault(c => string.Equals(c.Field, field, StringComparison.OrdinalIgnoreCase));

    /// <summary>Noktadaki veri hücresi (kontrol koordinatı).</summary>
    internal (object Item, OndaGridColumn Column)? CellAt(Point client)
    {
        var p = RtlPoint(client);
        int row = RowAt(p.Y);
        return row >= 0 && Slot(row).Item is { } item && ColumnAt(p.X) is { } col ? (item, col) : null;
    }

    /// <summary>Klavyenin üstünde durduğu hücre ve ekrandaki yeri.</summary>
    internal (object Item, OndaGridColumn Column, Rectangle Bounds)? CurrentCell()
    {
        var cols = VisCols;
        if (SelectedItem is not { } item || cols.Count == 0) return null;
        var col = cols[MathX.Clamp(_curCol, 0, cols.Count - 1)];
        return (item, col, RtlRect(CellRect(_sel, col)));
    }

    /// <summary>Hücreyi seçmeden görünür alana kaydırır; satır listede yoksa false.</summary>
    internal bool Reveal(object item, OndaGridColumn? col)
    {
        int i = IndexOfItem(item);
        if (i < 0) return false;
        EnsureVisible(i, false);
        if (col != null && VisCols.Contains(col)) EnsureColumnVisible(col);
        return true;
    }

    // Geçmişte: bugünkünden farklı hücre ve bugün silinmiş satır renklenir.
    void PastCellFormat(object item, OndaGridColumn col, OndaPalette c, ref Color? back, ref Color? fore)
    {
        if (_past == null || _past.IsRemoved(item)) return;
        float glow = _past.Glow(item, col);
        bool differs = _past.TryGetValue(item, col, out var v) && !Equals(v, LiveValue(col, item));
        if (!differs && glow <= 0f) return;
        var (tb, tf) = ToneColors(OndaFormatTone.Warning, c);
        int alpha = (differs ? tb!.Value.A : 0) + (int)(130 * glow);
        back = ColorX.Alpha(c.Warning, alpha);
        if (differs) fore = tf;
    }

    void PaintPastFocus(Graphics g, OndaPalette c, object item, OndaGridColumn col, Rectangle cr)
    {
        if (_past?.IsFocus(item, col) == true)
            Gfx.DrawRound(g, c.Warning, new RectangleF(cr.X + Dpi(2), cr.Y + Dpi(2), cr.Width - Dpi(4), cr.Height - Dpi(5)), Dpi(5f), Dpi(1.6f));
    }
}
