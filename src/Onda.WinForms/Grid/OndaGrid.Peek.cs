namespace Onda;

/// <summary>Tablonun kayıt kartına (<see cref="OndaPeek"/>) haber verdiği yerler.</summary>
internal interface IOndaGridPeek
{
    bool IsOpen { get; }
    /// <summary>Tuş kart içinse true: tablo başka bir şey yapmaz.</summary>
    bool KeyDown(KeyEventArgs e);
    /// <summary>Tablo yeniden çizildi: satırın yeri ya da seçili kayıt değişmiş olabilir.</summary>
    void GridPainted();
    /// <summary>Kaynaktaki değerler değişti.</summary>
    void DataChanged();
}

public partial class OndaGrid
{
    IOndaGridPeek? _peek;

    internal void AttachPeek(IOndaGridPeek peek) => _peek = peek;

    internal void DetachPeek(IOndaGridPeek peek) { if (_peek == peek) _peek = null; }

    /// <summary>Boşluk bu hücrede tablonun işi mi (grup satırı ya da düzenlenebilir onay kutusu).</summary>
    internal bool SpaceIsTaken => SelectedGroup || (AllowEdit && SelectedItem != null && _curCol < VisCols.Count && VisCols[_curCol].Kind == OndaColumnKind.Check);

    internal bool SelectedGroup => _sel >= 0 && _sel < SlotCount && Slot(_sel).Group != null;

    /// <summary>Seçili satırın ekrandaki yeri (kontrol koordinatı), görünen veri alanına sıkıştırılmış; seçim yoksa null.</summary>
    internal Rectangle? SelectedRowBounds()
    {
        if (_sel < 0 || _sel >= SlotCount || DataHeight <= 0) return null;
        int y = (int)Math.Max(DataTop, Math.Min(DataBottom - RowPx, DataTop + (float)((double)_sel * RowPx - _scrollY)));
        return new Rectangle(0, y, Width, RowPx);
    }

    /// <summary>Satırların çizildiği alan (kontrol koordinatı).</summary>
    internal Rectangle DataArea => new(0, DataTop, Width, Math.Max(0, DataHeight));
}
