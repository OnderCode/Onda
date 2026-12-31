namespace Onda;

// OndaTrail: düzenlenen hücreyi haber verme ve hücreye geri dönme.
public partial class OndaGrid
{
    internal enum CellGoResult { Done, Loading, Filtered, Gone }

    /// <summary>
    /// Koşula uyan satırın hücresini seçer, görünür alana getirir ve tabloya odaklanır. Filtreye dokunmaz; kapalı gruptaysa grubu açar.
    /// </summary>
    internal CellGoResult GoToCell(Func<object, bool> match, string field)
    {
        if (ServerMode) return CellGoResult.Gone;
        _past?.Exit(); // düzenlenen yer bugündedir
        SyncLive();
        var item = _all.FirstOrDefault(match);
        if (item == null) return IsLoading ? CellGoResult.Loading : CellGoResult.Gone;
        int i = IndexOfItem(item);
        if (i < 0)
        {
            if (!_view.Contains(item)) return CellGoResult.Filtered;
            i = OpenGroupOf(item);
            if (i < 0) return CellGoResult.Filtered;
        }
        SelectCell(i, ColumnOf(field));
        return CellGoResult.Done;
    }

    /// <summary>Koşula uyan satır var mı (filtreyle elenmiş olabilir). Sunucu kipinde bakılmaz.</summary>
    internal bool HasRow(Func<object, bool> match) => !ServerMode && _all.Any(match);

    void SelectCell(int row, OndaGridColumn? col)
    {
        SelectedIndex = row;
        EnsureVisible(row, false);
        if (col != null && VisCols.IndexOf(col) is >= 0 and var c)
        {
            _curCol = c;
            EnsureColumnVisible(col);
        }
        Focus();
        Invalidate();
    }

    // Satır kapalı bir grubun içinde: doğru grubu bulana kadar açar, yanlış olanları geri kapatır.
    int OpenGroupOf(object item)
    {
        foreach (var g in _rows.Where(r => r.Group is { Collapsed: true }).Select(r => r.Group!).ToList())
        {
            // aç/kapa satırları yeniden kurar: grup nesnesi yerine adıyla bul
            GroupInfo? Find() => _rows.FirstOrDefault(r => r.Group != null && r.Group.Text == g.Text).Group;
            if (Find() is not { Collapsed: true } shut) continue;
            ToggleGroup(shut);
            int i = IndexOfItem(item);
            if (i >= 0) return i;
            if (Find() is { Collapsed: false } open) ToggleGroup(open);
        }
        return -1;
    }

    /// <summary>Satırı kullanıcıya anlatan metin: ilk dolu yazı kolonu.</summary>
    internal string TitleOf(object item)
    {
        foreach (var c in VisCols)
        {
            if (c.Kind is OndaColumnKind.Check or OndaColumnKind.Progress) continue;
            var s = FormatValue(c, LiveValue(c, item)).Trim();
            if (s.Length > 0) return s;
        }
        return "";
    }
}
