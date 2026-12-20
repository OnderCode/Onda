namespace Onda;

/// <summary>
/// <see cref="OndaTheme.Changed"/> statik bir olaydır ve temayı değiştiren iş parçacığında tetiklenir.
/// Bu yardımcı, olayı alan kontrolün kendi iş parçacığına taşır: tutamak varsa BeginInvoke (asla eşzamanlı Invoke değil),
/// yoksa "kirli" bayrağı bırakır ve tutamak oluşunca uygulanır.
/// </summary>
internal sealed class ThemeGate
{
    readonly int _owner = Environment.CurrentManagedThreadId;
    volatile bool _dirty;

    bool Foreign(Control c) => c.IsHandleCreated ? c.InvokeRequired : Environment.CurrentManagedThreadId != _owner;

    /// <summary>
    /// Çağrı kontrolün iş parçacığında değilse işi oraya taşır (ya da kirli bayrağı koyar) ve true döner;
    /// true dönerse çağıran hiçbir şey yapmamalıdır.
    /// </summary>
    public bool Defer(Control c, Action run)
    {
        if (c.IsDisposed) return true;
        if (!Foreign(c)) return false;
        if (c.IsHandleCreated)
        {
            try { c.BeginInvoke(run); }
            catch (InvalidOperationException) { } // kontrol tam bu sırada atıldı
        }
        else _dirty = true;
        return true;
    }

    /// <summary>Tutamak yokken kaçan tema değişikliği var mıydı (bayrağı sıfırlar).</summary>
    public bool TakeDirty()
    {
        bool d = _dirty;
        _dirty = false;
        return d;
    }
}
