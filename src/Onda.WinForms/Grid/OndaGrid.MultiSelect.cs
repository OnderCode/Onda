using System.ComponentModel;

namespace Onda;

// Çoklu satır seçimi: Ctrl+tık ekle/çıkar, Shift+tık ve Shift+↑/↓ aralık, Ctrl+A hepsi, Ctrl+Boşluk odaktaki satır.
// Odaktaki satır (SelectedIndex/SelectedItem) ile işaretli satırlar ayrı tutulur; düz tık ve düz gezinme işaretleri odağa indirir.
public partial class OndaGrid
{
    bool _multiSelect;
    readonly HashSet<object> _marked = new();
    int _anchor = -1;
    bool _keepMarks, _quietSelection;

    /// <summary>
    /// Birden çok satır seçilebilir: Ctrl+tık satırı ekler/çıkarır, Shift+tık ve Shift+↑/↓ aralık seçer,
    /// Ctrl+A görünen bütün satırları seçer, Ctrl+Boşluk odaktaki satırı ekler/çıkarır.
    /// Seçilenler <see cref="SelectedItems"/>'ta; Ctrl+C hepsini kopyalar. Sunucu kipinde ve <see cref="HoverSelect"/> açıkken etkisizdir.
    /// </summary>
    [Category("Onda"), DefaultValue(false)]
    public bool MultiSelect
    {
        get => _multiSelect;
        set
        {
            if (_multiSelect == value) return;
            _multiSelect = value;
            _marked.Clear();
            if (value) ResetMarksToFocus();
            Invalidate();
        }
    }

    bool MultiSelectActive => _multiSelect && !ServerMode && !HoverSelect;

    /// <summary>
    /// Seçili kayıtlar, ekrandaki sırayla. <see cref="MultiSelect"/> kapalıysa yalnız <see cref="SelectedItem"/> (yoksa boş).
    /// Filtreyle görünümden çıkan kayıtlar seçimden de çıkar.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<object> SelectedItems
    {
        get
        {
            if (!MultiSelectActive) return SelectedItem is { } one ? new[] { one } : Array.Empty<object>();
            if (_marked.Count == 0) return Array.Empty<object>();
            var list = new List<object>(_marked.Count);
            foreach (var r in _rows)
                if (r.Item is { } it && r.Detail == null && _marked.Contains(it)) list.Add(it);
            return list;
        }
    }

    /// <summary>Seçili kayıt sayısı (<see cref="SelectedItems"/>'ın uzunluğu).</summary>
    [Browsable(false)] public int SelectedCount => MultiSelectActive ? _marked.Count : SelectedItem != null ? 1 : 0;

    /// <summary>Kayıt seçili mi (çoklu seçim kapalıysa: odaktaki kayıt mı).</summary>
    public bool IsSelected(object item) => item != null && (MultiSelectActive ? _marked.Contains(item) : Equals(SelectedItem, item));

    /// <summary>Kaydı seçime ekler ya da çıkarır (çoklu seçim kapalıysa ekleme odağı taşır). Görünümde olmayan kayıt yok sayılır.</summary>
    public void SetSelected(object item, bool selected)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        if (!MultiSelectActive)
        {
            if (selected) SelectedItem = item;
            else if (Equals(SelectedItem, item)) SelectedIndex = -1;
            return;
        }
        if (IndexOfItem(item) < 0) return;
        bool changed = selected ? _marked.Add(item) : _marked.Remove(item);
        if (!changed) return;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Görünen bütün kayıtları seçer (çoklu seçim kapalıysa etkisiz).</summary>
    public void SelectAll()
    {
        if (!MultiSelectActive) return;
        int before = _marked.Count;
        foreach (var r in _rows) if (r.Item is { } it && r.Detail == null) _marked.Add(it);
        if (_sel < 0) { _keepMarks = _quietSelection = true; try { MoveSelection(1); } finally { _keepMarks = _quietSelection = false; } }
        Invalidate();
        if (_marked.Count != before) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Seçimi tamamen kaldırır (odak dahil).</summary>
    public void ClearSelection()
    {
        bool had = _marked.Count > 0 || _sel >= 0;
        _marked.Clear();
        _anchor = -1;
        _quietSelection = true;
        try { SelectedIndex = -1; } finally { _quietSelection = false; }
        Invalidate();
        if (had) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    bool IsSelectedSlot(int i)
    {
        if (i < 0 || i >= SlotCount) return false;
        if (!MultiSelectActive) return i == _sel;
        return Slot(i).Item is { } it && _marked.Contains(it);
    }

    // Düz seçim: işaretler yalnız odaktaki satır olur, aralık çapası oraya taşınır.
    void ResetMarksToFocus()
    {
        _anchor = _sel;
        if (!_multiSelect) return;
        _marked.Clear();
        if (_sel >= 0 && _sel < SlotCount && Slot(_sel).Item is { } it) _marked.Add(it);
    }

    // Görünümden çıkan kayıtları seçimden atar; seçim boşaldıysa odaktaki satırı işaretler. Değişti mi döner.
    bool PruneMarks()
    {
        if (!_multiSelect) return false;
        int before = _marked.Count;
        if (_marked.Count > 0)
        {
            var visible = new HashSet<object>();
            foreach (var r in _rows) if (r.Item is { } it && r.Detail == null) visible.Add(it);
            _marked.RemoveWhere(m => !visible.Contains(m));
        }
        bool changed = _marked.Count != before;
        if (_marked.Count == 0 && SelectedItem is { } focus) { _marked.Add(focus); changed = before != 1 || changed; }
        if (_anchor >= SlotCount || _anchor < 0) _anchor = _sel;
        return changed;
    }

    // Odağı işaretlere dokunmadan taşır, sonra işaret işlemini uygular; en sonda tek SelectionChanged.
    void MoveFocusKeepingMarks(int row, Action marks)
    {
        int oldSel = _sel;
        var before = new HashSet<object>(_marked);
        _keepMarks = _quietSelection = true;
        try { SelectedIndex = row; }
        finally { _keepMarks = _quietSelection = false; }
        marks();
        Invalidate();
        if (oldSel != _sel || !before.SetEquals(_marked)) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    void MarkRange(int a, int b, bool additive)
    {
        if (!additive) _marked.Clear();
        if (a < 0) a = b;
        int lo = Math.Min(a, b), hi = Math.Max(a, b);
        for (int i = Math.Max(0, lo); i <= hi && i < SlotCount; i++)
            if (Slot(i).Item is { } it && Slot(i).Detail == null) _marked.Add(it);
    }

    // Fare: Ctrl/Shift ile tıklama. İşlendiyse true (düz tık normal yoldan gider).
    bool MultiSelectClick(int row)
    {
        if (!MultiSelectActive || Slot(row).Item is not { } item) return false;
        var mods = TestModifiers ?? ModifierKeys;
        bool ctrl = (mods & Keys.Control) != 0, shift = (mods & Keys.Shift) != 0;
        if (shift)
        {
            int anchor = _anchor >= 0 ? _anchor : row;
            MoveFocusKeepingMarks(row, () => { MarkRange(anchor, row, ctrl); _anchor = anchor; });
            return true;
        }
        if (ctrl)
        {
            MoveFocusKeepingMarks(row, () => { if (!_marked.Remove(item)) _marked.Add(item); _anchor = row; });
            return true;
        }
        // Düz tık zaten odaktaki satıra: SelectedIndex değişmeyeceği için işaretleri burada indir.
        if (row == _sel && (_marked.Count != 1 || !_marked.Contains(item)))
        {
            ResetMarksToFocus();
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        return false;
    }

    // Klavye: Shift+↑/↓/PgUp/PgDn/Home/End aralık, Ctrl+A hepsi, Ctrl+Boşluk odaktakini ekle/çıkar.
    bool MultiSelectKey(KeyEventArgs e)
    {
        if (!MultiSelectActive || SlotCount == 0) return false;
        if (e.Control && !e.Shift && e.KeyCode == Keys.A) { SelectAll(); return true; }
        if (e.Control && e.KeyCode == Keys.Space && SelectedItem is { } focus)
        {
            if (!_marked.Remove(focus)) _marked.Add(focus);
            _anchor = _sel;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        if (!e.Shift) return false;
        int target = e.KeyCode switch
        {
            Keys.Up => _sel - 1,
            Keys.Down => _sel + 1,
            Keys.PageUp => _sel - PageRows,
            Keys.PageDown => _sel + PageRows,
            Keys.Home when e.Control => 0,
            Keys.End when e.Control => SlotCount - 1,
            _ => int.MinValue,
        };
        if (target == int.MinValue) return false;
        if (_sel < 0) target = Math.Max(0, target);
        target = MathX.Clamp(target, 0, SlotCount - 1);
        int dir = target >= _sel ? 1 : -1;
        int t = SkipDetail(target, dir);
        if (t < 0) t = SkipDetail(target, -dir);
        if (t < 0) return true;
        int anchor = _anchor >= 0 ? _anchor : (_sel >= 0 ? _sel : t);
        MoveFocusKeepingMarks(t, () => { MarkRange(anchor, t, false); _anchor = anchor; });
        return true;
    }

    // Test yardımcıları: fare tıklamasının satır seçme yolunu değiştirici tuşlarla çalıştırır.
    internal Keys? TestModifiers;
    internal void TestClickRow(int row, Keys modifiers)
    {
        TestModifiers = modifiers;
        try { if (!MultiSelectClick(row)) SelectedIndex = row; }
        finally { TestModifiers = null; }
    }
    internal string TestCopyText() => CopyText();

    // Panoya: seçili satırlar, her biri sekmeyle ayrılmış hücreler.
    string CopyText()
    {
        var cols = VisibleColumns.ToList();
        return string.Join(Environment.NewLine, SelectedItems.Select(row => string.Join("\t", cols.Select(c => GetText(c, row)))));
    }
}
