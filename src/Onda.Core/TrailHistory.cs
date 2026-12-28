using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>
/// Son dokunulan yerlerin sırası: en yenisi başta, aynı yer bir kez. Arayüz bilmez; aynı yeri tanımayı ve birleştirmeyi çağıran verir.
/// </summary>
internal sealed class TrailHistory<T> where T : class
{
    readonly Func<T, T, bool> _same;
    readonly List<T> _items = new();
    int _capacity;

    public TrailHistory(Func<T, T, bool> same, int capacity)
    {
        _same = same;
        _capacity = Math.Max(1, capacity);
    }

    /// <summary>En yeniden eskiye.</summary>
    public IReadOnlyList<T> Items => _items;

    /// <summary>Tutulan en çok yer sayısı; küçültünce en eskiler düşer.</summary>
    public int Capacity
    {
        get => _capacity;
        set { _capacity = Math.Max(1, value); Trim(); }
    }

    /// <summary>
    /// Yeri başa alır. Aynı yer zaten listedeyse <paramref name="merge"/> eski kaydı görür (ikinci değer: aralıksız en son yer miydi).
    /// </summary>
    public void Push(T item, Action<T, bool>? merge = null)
    {
        int i = _items.FindIndex(x => _same(x, item));
        if (i >= 0)
        {
            merge?.Invoke(_items[i], i == 0);
            _items.RemoveAt(i);
        }
        _items.Insert(0, item);
        Trim();
    }

    public bool Remove(T item) => _items.Remove(item);
    public int RemoveAll(Predicate<T> match) => _items.RemoveAll(match);
    public void Clear() => _items.Clear();

    void Trim() { if (_items.Count > _capacity) _items.RemoveRange(_capacity, _items.Count - _capacity); }

    /// <summary>
    /// Bir adım geri gidilecek yer: imleç listedeki bir yerdeyse ondan sonraki (daha eski), değilse en yeni. Gidilemeyenler atlanır; yer yoksa -1.
    /// </summary>
    public static int Next(IReadOnlyList<T> items, Func<T, bool> isHere, Func<T, bool> canGo)
    {
        int start = 0;
        for (int i = 0; i < items.Count; i++)
            if (isHere(items[i])) { start = i + 1; break; }
        for (int i = start; i < items.Count; i++)
            if (canGo(items[i])) return i;
        return -1;
    }
}
