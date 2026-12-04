using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>Geri alınıp yinelenebilen tek bir değişiklik.</summary>
public interface IOndaUndoable
{
    /// <summary>Kullanıcıya gösterilen ad (örn. "Ünvan değişikliği").</summary>
    string Name { get; }

    /// <summary>Değişikliği geri alır.</summary>
    void Undo();

    /// <summary>Değişikliği yeniden uygular.</summary>
    void Redo();
}

/// <summary>
/// Ardışık benzer değişiklikleri tek adımda birleştirebilen komut (örn. aynı alana peş peşe yazılan harfler).
/// <see cref="OndaUndoStack"/>, <see cref="OndaUndoStack.MergeWindow"/> süresi dolmadan gelen komutu önce bu yöntemle dener.
/// </summary>
public interface IOndaMergeableUndoable : IOndaUndoable
{
    /// <summary><paramref name="next"/> bu komuta katılabiliyorsa katar ve true döner; ayrı adım olacaksa false.</summary>
    bool TryMerge(IOndaUndoable next);
}

/// <summary>Delege tabanlı basit komut: ad, geri al ve yinele eylemleri; isteğe bağlı birleştirme anahtarı.</summary>
public sealed class OndaUndoCommand : IOndaMergeableUndoable
{
    readonly Action _undo, _redo;
    readonly object? _mergeKey;

    /// <summary>Komut oluşturur. <paramref name="mergeKey"/> aynı olan ardışık komutlar (süre içinde) tek adım olur: ilkinin geri al'ı, sonuncunun yinele'si kalır.</summary>
    public OndaUndoCommand(string name, Action undo, Action redo, object? mergeKey = null)
    {
        Name = name ?? "";
        _undo = undo ?? throw new ArgumentNullException(nameof(undo));
        _redo = redo ?? throw new ArgumentNullException(nameof(redo));
        _mergeKey = mergeKey;
    }

    /// <summary>Komutun kullanıcıya gösterilen adı.</summary>
    /// <inheritdoc />
    public string Name { get; }

    Action? _redoNow;

    /// <summary>Kurucuya verilen geri al eylemini çalıştırır.</summary>
    /// <inheritdoc />
    public void Undo() => _undo();

    /// <summary>Yinele eylemini çalıştırır; birleşme olduysa son komutun yinelesi kullanılır.</summary>
    /// <inheritdoc />
    public void Redo() => (_redoNow ?? _redo)();

    /// <summary>Birleştirme anahtarı aynıysa <paramref name="next"/> komutunu bu komuta katar (geri al ilkinden, yinele sonuncudan); değilse false döner.</summary>
    /// <inheritdoc />
    public bool TryMerge(IOndaUndoable next)
    {
        if (_mergeKey == null || !(next is OndaUndoCommand n) || !Equals(_mergeKey, n._mergeKey)) return false;
        _redoNow = n.Redo;
        return true;
    }
}

/// <summary>Geçmiş listesindeki bir adım (demo geçmiş listesi ve araç ipuçları için).</summary>
public sealed class OndaUndoEntry
{
    internal OndaUndoEntry(string name, DateTime time, bool undone) { Name = name; Time = time; IsUndone = undone; }

    /// <summary>Adımın adı.</summary>
    public string Name { get; }

    /// <summary>Adımın kaydedildiği an.</summary>
    public DateTime Time { get; }

    /// <summary>Geri alınmış (yinele bekliyor) ise true.</summary>
    public bool IsUndone { get; }
}

/// <summary>
/// Arayüzden bağımsız geri al / yinele yığını: komut ekleme, gruplama (tek adım), sınır, birleştirme penceresi
/// ve "kaydedilmemiş değişiklik" işareti.
/// <code>
/// var stack = new OndaUndoStack();
/// stack.Do(new OndaUndoCommand("Ünvan", () =&gt; p.Title = old, () =&gt; p.Title = yeni));
/// stack.Undo(); stack.Redo();
/// using (stack.BeginGroup("Toplu fiyat")) { /* birden çok Do */ }
/// </code>
/// </summary>
public sealed class OndaUndoStack
{
    sealed class Item
    {
        public IOndaUndoable Command = null!;
        public DateTime Time;
    }

    sealed class Group : IOndaUndoable
    {
        public readonly List<IOndaUndoable> Steps = new List<IOndaUndoable>();
        public Group(string name) { Name = name; }
        public string Name { get; }
        public void Undo() { for (int i = Steps.Count - 1; i >= 0; i--) Steps[i].Undo(); }
        public void Redo() { for (int i = 0; i < Steps.Count; i++) Steps[i].Redo(); }
    }

    sealed class GroupScope : IDisposable
    {
        OndaUndoStack? _owner;
        public GroupScope(OndaUndoStack owner) { _owner = owner; }
        public void Dispose() { var o = _owner; _owner = null; o?.EndGroup(); }
    }

    readonly List<Item> _undo = new List<Item>();
    readonly List<Item> _redo = new List<Item>();   // son eleman = sıradaki yinele
    readonly List<Group> _groups = new List<Group>();
    int _limit = 100;
    long _dropped;          // sınır yüzünden atılan adım sayısı
    long _savedPos;         // MarkSaved anındaki konum (-1: artık ulaşılamaz)
    bool _barrier;          // MarkSaved/Undo/Redo sonrası ilk komut birleşmesin
    int _applying;
    DateTime _lastRecord = DateTime.MinValue;

    /// <summary>Geri al/yinele kullanılabilirliği, geçmiş ya da kirli durum değişince.</summary>
    public event EventHandler? Changed;

    /// <summary>Saklanacak en çok adım (en az 1; varsayılan 100). Aşılınca en eski adım atılır.</summary>
    public int Limit
    {
        get => _limit;
        set { _limit = Math.Max(1, value); if (Trim()) RaiseChanged(); }
    }

    /// <summary>Aynı anahtarlı ardışık değişikliklerin tek adım sayılacağı en uzun aralık (varsayılan 800 ms; sıfır = birleştirme kapalı).</summary>
    public TimeSpan MergeWindow { get; set; } = TimeSpan.FromMilliseconds(800);

    /// <summary>Geri alınabilecek adım var mı.</summary>
    public bool CanUndo => _undo.Count > 0 && _groups.Count == 0;

    /// <summary>Yinelenebilecek adım var mı.</summary>
    public bool CanRedo => _redo.Count > 0 && _groups.Count == 0;

    /// <summary>Geri al ve yinele çalışırken true (kontroller bu sırada değerleri yeniden kaydetmesin).</summary>
    public bool IsApplying => _applying > 0;

    /// <summary>Açık bir grup var mı.</summary>
    public bool InGroup => _groups.Count > 0;

    /// <summary>"Geri al: Ünvan değişikliği"; adım yoksa yalnız "Geri al".</summary>
    public string UndoText => CanUndo ? string.Format(OndaStrings.Current.UndoFormat, _undo[_undo.Count - 1].Command.Name) : OndaStrings.Current.Undo;

    /// <summary>"Yinele: Ünvan değişikliği"; adım yoksa yalnız "Yinele".</summary>
    public string RedoText => CanRedo ? string.Format(OndaStrings.Current.RedoFormat, _redo[_redo.Count - 1].Command.Name) : OndaStrings.Current.Redo;

    /// <summary>Geri alınabilir adım sayısı.</summary>
    public int UndoCount => _undo.Count;

    /// <summary>Yinelenebilir adım sayısı.</summary>
    public int RedoCount => _redo.Count;

    /// <summary>Son kayıttan (<see cref="MarkSaved"/>) beri değişiklik var mı. Geri alarak kayıt noktasına dönülürse false olur.</summary>
    public bool IsDirty => _savedPos < 0 || Position != _savedPos;

    long Position => _dropped + _undo.Count;

    /// <summary>Geçmiş: eskiden yeniye; geri alınmış adımlar sonda ve <see cref="OndaUndoEntry.IsUndone"/> ile işaretli.</summary>
    public IReadOnlyList<OndaUndoEntry> History
    {
        get
        {
            var list = new List<OndaUndoEntry>(_undo.Count + _redo.Count);
            foreach (var i in _undo) list.Add(new OndaUndoEntry(i.Command.Name, i.Time, false));
            for (int k = _redo.Count - 1; k >= 0; k--) list.Add(new OndaUndoEntry(_redo[k].Command.Name, _redo[k].Time, true));
            return list;
        }
    }

    /// <summary>Şimdiki zaman (testler ezer).</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.Now;

    /// <summary>Komutu <see cref="IOndaUndoable.Redo"/> ile uygular ve geçmişe ekler.</summary>
    public void Do(IOndaUndoable command)
    {
        if (command == null) throw new ArgumentNullException(nameof(command));
        Apply(command.Redo);
        Record(command);
    }

    /// <summary>Değişiklik zaten yapılmışken (örn. kullanıcı yazdı) komutu yalnız geçmişe ekler.</summary>
    public void Record(IOndaUndoable command)
    {
        if (command == null) throw new ArgumentNullException(nameof(command));
        if (_applying > 0) return;
        if (_groups.Count > 0) { _groups[_groups.Count - 1].Steps.Add(command); return; }
        Push(command);
    }

    void Push(IOndaUndoable command)
    {
        var now = Clock();
        if (_savedPos > Position) _savedPos = -1;           // kayıt noktasının ilerisi siliniyor
        _redo.Clear();
        bool merged = false;
        if (!_barrier && _undo.Count > 0 && MergeWindow > TimeSpan.Zero && now - _lastRecord <= MergeWindow
            && _undo[_undo.Count - 1].Command is IOndaMergeableUndoable top && top.TryMerge(command))
        {
            _undo[_undo.Count - 1].Time = now;
            merged = true;
        }
        if (!merged) _undo.Add(new Item { Command = command, Time = now });
        _barrier = false;
        _lastRecord = now;
        Trim();
        RaiseChanged();
    }

    bool Trim()
    {
        bool any = false;
        while (_undo.Count > _limit)
        {
            _undo.RemoveAt(0);
            _dropped++;
            any = true;
            if (_savedPos >= 0 && _savedPos < _dropped) _savedPos = -1;
        }
        return any;
    }

    /// <summary>Son adımı geri alır; yapılabildiyse true.</summary>
    public bool Undo()
    {
        if (!CanUndo) return false;
        var it = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        Apply(it.Command.Undo);
        _redo.Add(it);
        _barrier = true;
        RaiseChanged();
        return true;
    }

    /// <summary>Geri alınan son adımı yeniden uygular; yapılabildiyse true.</summary>
    public bool Redo()
    {
        if (!CanRedo) return false;
        var it = _redo[_redo.Count - 1];
        _redo.RemoveAt(_redo.Count - 1);
        Apply(it.Command.Redo);
        _undo.Add(it);
        _barrier = true;
        RaiseChanged();
        return true;
    }

    void Apply(Action a)
    {
        _applying++;
        try { a(); }
        finally { _applying--; }
    }

    /// <summary>Sonraki değişiklikleri tek adımda toplar. Bitirmek için dönen nesneyi <c>using</c> ile kapatın ya da <see cref="EndGroup"/> çağırın.</summary>
    public IDisposable BeginGroup(string name)
    {
        _groups.Add(new Group(name ?? ""));
        return new GroupScope(this);
    }

    /// <summary>En içteki grubu kapatır; içinde hiç değişiklik yoksa geçmişe bir şey eklenmez.</summary>
    public void EndGroup()
    {
        if (_groups.Count == 0) return;
        var g = _groups[_groups.Count - 1];
        _groups.RemoveAt(_groups.Count - 1);
        if (g.Steps.Count == 0) { RaiseChanged(); return; }
        IOndaUndoable cmd = g.Steps.Count == 1 && g.Name.Length == 0 ? g.Steps[0] : g;
        if (_groups.Count > 0) _groups[_groups.Count - 1].Steps.Add(cmd);
        else
        {
            _barrier = true;   // toplu adım hiçbir şeyle birleşmez
            Push(cmd);
        }
    }

    /// <summary>Bütün geçmişi siler. Kirli durum korunur (kayıt noktasına artık dönülemez).</summary>
    public void Clear()
    {
        bool dirty = IsDirty;
        _undo.Clear(); _redo.Clear(); _groups.Clear();
        _dropped = 0;
        _savedPos = dirty ? -1 : 0;
        _barrier = true;
        RaiseChanged();
    }

    /// <summary>Şu anki durumu "kaydedilmiş" sayar (<see cref="IsDirty"/> false olur).</summary>
    public void MarkSaved()
    {
        _savedPos = Position;
        _barrier = true;
        RaiseChanged();
    }

    void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
