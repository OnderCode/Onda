using System.ComponentModel;

namespace Onda;

// Geri al / yinele: hücre düzenlemeleri ve satır taşıma isteğe bağlı bir OndaUndoStack'e yazılır.
public partial class OndaGrid
{
    OndaUndoStack? _undoStack;
    bool _undoReplay;

    /// <summary>
    /// Verilirse satır içi hücre düzenlemeleri ve sürükleyerek satır taşıma bu yığına kaydedilir (Ctrl+Z için
    /// <see cref="OndaUndo.Attach(Control, OndaUndoStack?)"/> ile aynı yığını kullanın). Varsayılan: kapalı (null).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaUndoStack? UndoStack { get => _undoStack; set => _undoStack = value; }

    /// <summary>Hücre ya da süzgeç kutusu düzenleniyor mu (bu sırada Ctrl+Z kutunun kendi geri alması olur).</summary>
    internal bool IsInlineEditing => _editCol != null || _filterBox.Visible;

    void RecordCellUndo(object item, OndaGridColumn col, object? oldValue, object? newValue)
    {
        if (_undoStack == null || _undoReplay) return;
        var name = string.Format(OndaStrings.Current.UndoChangeFormat, col.Caption);
        _undoStack.Record(new OndaUndoCommand(name, () => ReplayCell(item, col, oldValue), () => ReplayCell(item, col, newValue)));
    }

    void ReplayCell(object item, OndaGridColumn col, object? value)
    {
        if (col.Prop == null || IsDisposed) return;
        _past?.Exit(); // geri alma bugünkü değeri değiştirir: sonucu görünsün
        var current = col.Prop.GetValue(item);
        _undoReplay = true;
        try
        {
            WriteCell(col.Prop, item, value);
            _changed.Add((item, col));
            CellValueChanged?.Invoke(this, new OndaCellEventArgs(item, col, current, value));
            ApplyView();
            Invalidate();
        }
        catch (Exception ex) { OndaToast.Error(ex.Message, OndaStrings.Current.WriteFailed); }
        finally { _undoReplay = false; }
    }

    void RecordMoveUndo(object item, int from, int to)
    {
        if (_undoStack == null || _undoReplay) return;
        _undoStack.Record(new OndaUndoCommand(OndaStrings.Current.UndoRowMove,
            () => ReplayMove(item, to, from), () => ReplayMove(item, from, to)));
    }

    // Satır, beklenen yerinde ve taşıma şu an mümkünse taşır; sıralama/filtre araya girmişse sessizce vazgeçer.
    void ReplayMove(object item, int from, int to)
    {
        if (IsDisposed || !CanReorderRows || ViewIndexOf(item) != from || to < 0 || to >= _view.Count) return;
        _undoReplay = true;
        try
        {
            if (_details.Count > 0) ClearDetails(true);
            ApplyMove(item, from, to, flip: true);
        }
        finally { _undoReplay = false; }
    }
}
