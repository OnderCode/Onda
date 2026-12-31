namespace Onda;

// OndaFind: tabloda aranan metni tanıma, işaretleme ve hücreye gitme. İşaret satır çizilirken hesaplanır, liste tutulmaz.
public partial class OndaGrid
{
    /// <summary>Aranan sözcüklerin kolonlara dağılmış hâli: "vade 45" Vade kolonunda 45'i arar.</summary>
    internal sealed class FindQuery
    {
        readonly string[] _words;
        readonly Dictionary<OndaGridColumn, (string[] Need, bool Caption)> _cols = new();

        public FindQuery(string[] words) { _words = words; }

        (string[] Need, bool Caption) For(OndaGridColumn col)
        {
            if (_cols.TryGetValue(col, out var q)) return q;
            var rest = _words.Where(w => !OndaText.Contains(col.Caption, w)).ToArray();
            return _cols[col] = (rest, rest.Length == 0);
        }

        public bool MatchesHeader(OndaGridColumn col) => For(col).Caption;

        public bool MatchesCell(OndaGrid grid, OndaGridColumn col, object item)
        {
            if (col.Kind == OndaColumnKind.Check) return false; // hücrede yazı yok, "Evet" yazıp bütün işaretler parlamasın
            string text = grid.GetText(col, item);
            if (text.Length == 0) return false;
            // başlık bütün sözcükleri içeriyorsa değerin de en az birini içermesi gerekir, yoksa kolonun tamamı parlar
            var (rest, caption) = For(col);
            if (caption) { foreach (var w in _words) if (OndaText.Contains(text, w)) return true; return false; }
            foreach (var w in rest) if (!OndaText.Contains(text, w)) return false;
            return true;
        }
    }

    FindQuery? _find;
    object? _findItem;
    OndaGridColumn? _findCol;

    /// <summary>Aranan metni ve üstünde durulan hücreyi verir (satır null: kolon başlığı); null sorgu işaretleri kaldırır.</summary>
    internal void SetFind(FindQuery? query, object? item = null, OndaGridColumn? col = null)
    {
        if (_find == query && ReferenceEquals(_findItem, item) && _findCol == col) return;
        (_find, _findItem, _findCol) = (query, item, col);
        Invalidate();
    }

    void PaintFind(Graphics g, OndaGridColumn col, object? item, Rectangle cr)
    {
        if (_find == null) return;
        if (item == null ? !_find.MatchesHeader(col) : ServerMode || !_find.MatchesCell(this, col, item)) return;
        bool current = col == _findCol && ReferenceEquals(item, _findItem);
        FindPaint.Mark(g, new RectangleF(cr.X + Dpi(2), cr.Y + Dpi(2), cr.Width - Dpi(4), cr.Height - Dpi(5)), current ? FindMark.Current : FindMark.Match, Dpi(5f), DpiScale, true);
    }

    /// <summary>Aranacak kolonlar, ekrandaki sırayla.</summary>
    internal IReadOnlyList<OndaGridColumn> FindColumns => VisCols;

    /// <summary>
    /// Aranacak satırlar, ekrandaki sırayla. Filtreye takılanlar yoktur; kapalı gruplardakiler sona gelir. Sunucu kipinde boştur:
    /// arama bütün veriyi indirtmez.
    /// </summary>
    internal IReadOnlyList<object> FindRows()
    {
        if (ServerMode) return Array.Empty<object>();
        SyncLive();
        if (_groupCol == null) return _view;
        var rows = _rows.Where(r => r.Item != null).Select(r => r.Item!).ToList();
        if (rows.Count == _view.Count) return rows;
        var seen = new HashSet<object>(rows);
        rows.AddRange(_view.Where(v => !seen.Contains(v)));
        return rows;
    }

    /// <summary>Hücreyi (satır null: başlığı) seçmeden görünür alana getirir; kapalı gruptaysa grubu açar. Satır artık yoksa false.</summary>
    internal bool FindReveal(object? item, OndaGridColumn col)
    {
        if (!VisCols.Contains(col)) return false;
        if (item == null) { EnsureColumnVisible(col); return ShowHeader; }
        if (IndexOfItem(item) < 0 && (!_view.Contains(item) || OpenGroupOf(item) < 0)) return false;
        return Reveal(item, col);
    }

    /// <summary>Hücrenin (satır null: başlığın) ekrandaki yeri, kontrol koordinatı.</summary>
    internal Rectangle FindBounds(object? item, OndaGridColumn col) =>
        RtlRect(item == null ? ColumnRect(col, 0, HeaderH) : CellRect(IndexOfItem(item), col));

    /// <summary>Arama kapandı: bulunan hücreyi seçer ve tabloya odaklanır.</summary>
    internal void FindSelect(object? item, OndaGridColumn col)
    {
        if (item != null && IndexOfItem(item) is >= 0 and var i) SelectCell(i, col); else Focus();
    }

    /// <summary>Ctrl+F'i tablo kendisi kullanacak mı (filtre satırına geçer). Kutu zaten açıksa ikinci basış aramanındır.</summary>
    internal bool FindKeyIsMine => Focused && ShowFilterRow && ShowHeader && _filterCol == null && VisibleColumns.Any(c => c.Filterable);
}
