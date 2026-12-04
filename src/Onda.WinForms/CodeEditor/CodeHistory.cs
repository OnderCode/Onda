namespace Onda;

/// <summary>Bir düzenlemenin geri alma grubundaki türü: yazma ve silme art arda birleştirilir.</summary>
internal enum CodeEditKind { Other, Typing, Backspace, Delete }

/// <summary>
/// Kendi küçük geri alma/yineleme yığını. Bir komutun yaptığı bütün değişiklikler tek grup olur; art arda yazılan
/// aynı türdeki karakterler (kelime sınırına kadar) ve art arda silinenler tek gruba birleşir.
/// </summary>
internal sealed class CodeHistory
{
    internal sealed class Group
    {
        public readonly List<CodeEdit> Edits = new();
        public CodePos BeforeAnchor, BeforeCaret, AfterAnchor, AfterCaret;
        public CodeEditKind Kind;
    }

    const int Limit = 1000;
    readonly List<Group> _undo = new(), _redo = new();
    bool _broken;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public int UndoCount => _undo.Count;

    public void Clear() { _undo.Clear(); _redo.Clear(); _broken = false; }

    /// <summary>Bir sonraki yazma/silme önceki gruba eklenmez (imleç taşındı, odak değişti).</summary>
    public void Break() => _broken = true;

    public void Commit(List<CodeEdit> edits, CodeEditKind kind, CodePos beforeAnchor, CodePos beforeCaret, CodePos afterAnchor, CodePos afterCaret)
    {
        if (edits.Count == 0) return;
        _redo.Clear();
        if (kind != CodeEditKind.Other && edits.Count == 1 && _undo.Count > 0 && !_broken)
        {
            var last = _undo[_undo.Count - 1];
            if (last.Kind == kind && last.Edits.Count < 400 && Mergeable(last.Edits[last.Edits.Count - 1], edits[0], kind))
            {
                last.Edits.Add(edits[0]);
                last.AfterAnchor = afterAnchor; last.AfterCaret = afterCaret;
                return;
            }
        }
        _broken = false;
        var g = new Group { Kind = kind, BeforeAnchor = beforeAnchor, BeforeCaret = beforeCaret, AfterAnchor = afterAnchor, AfterCaret = afterCaret };
        g.Edits.AddRange(edits);
        _undo.Add(g);
        if (_undo.Count > Limit) _undo.RemoveAt(0);
    }

    static int Class(char c) => char.IsLetterOrDigit(c) || c == '_' ? 0 : char.IsWhiteSpace(c) ? 1 : 2;

    static bool Mergeable(CodeEdit last, CodeEdit e, CodeEditKind kind)
    {
        switch (kind)
        {
            case CodeEditKind.Typing:
                return e.Removed.Length == 0 && e.Inserted.Length > 0 && e.Inserted.IndexOf('\n') < 0 && last.Inserted.Length > 0 &&
                       last.Inserted.IndexOf('\n') < 0 && last.End == e.Start &&
                       Class(last.Inserted[last.Inserted.Length - 1]) == Class(e.Inserted[0]);
            case CodeEditKind.Backspace:
                return e.Inserted.Length == 0 && e.Removed.Length > 0 && e.Removed.IndexOf('\n') < 0 &&
                       CodeDocument.EndOf(e.Start, e.Removed) == last.Start;
            case CodeEditKind.Delete:
                return e.Inserted.Length == 0 && e.Removed.Length > 0 && e.Removed.IndexOf('\n') < 0 && e.Start == last.Start;
            default:
                return false;
        }
    }

    public Group? PopUndo()
    {
        if (_undo.Count == 0) return null;
        var g = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(g);
        return g;
    }

    public Group? PopRedo()
    {
        if (_redo.Count == 0) return null;
        var g = _redo[_redo.Count - 1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(g);
        return g;
    }
}
