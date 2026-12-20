namespace Onda;

/// <summary>
/// Tek bir zamanlayıcıyla bütün Onda animasyonlarını yürüten merkez (60 fps).
/// Her kontrol kendi Timer'ını açmaz; işi bitince listeden düşer.
/// Liste ve zamanlayıcı arayüz iş parçacığına özeldir: bir iş parçacığı başkasının kontrolünü yürütürse SetBounds gibi
/// çağrılar karşı tarafın mesaj döngüsünü bekler ve uygulama kilitlenir.
/// </summary>
internal static class Animator
{
    [ThreadStatic] static System.Windows.Forms.Timer? _timer;
    [ThreadStatic] static HashSet<OndaControl>? _active;

    public static void Run(OndaControl c)
    {
        if (c.IsDisposed) return;
        if (c.InvokeRequired)
        {
            // başka iş parçacığından istendi: beklemeden kontrolün kendi iş parçacığına bırak
            try { c.BeginInvoke(new Action(() => Run(c))); }
            catch (InvalidOperationException) { } // kontrol tam bu sırada atıldı
            return;
        }
        (_active ??= new HashSet<OndaControl>()).Add(c);
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = 15 };
            _timer.Tick += Tick;
        }
        if (!_timer.Enabled) _timer.Start();
    }

    static void Tick(object? sender, EventArgs e)
    {
        var active = _active!;
        foreach (var c in active.ToArray())
        {
            if (c.IsDisposed || !c.IsHandleCreated) { active.Remove(c); continue; }
            // tutamaç sonradan başka iş parçacığında oluştu: sahibine devret
            if (c.InvokeRequired) { active.Remove(c); Run(c); continue; }
            if (!c.StepAnimation()) active.Remove(c);
        }
        if (active.Count == 0) _timer!.Stop();
    }

    public static float Approach(float v, float target, float step)
        => v < target ? Math.Min(target, v + step) : Math.Max(target, v - step);

    public static float EaseOut(float t) { t = MathX.Clamp(t, 0f, 1f); return 1 - (1 - t) * (1 - t) * (1 - t); }
}

internal static class Native
{
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Windows 11'de yuvarlak pencere köşeleri (2: normal, 3: küçük). Windows 10'da etkisizdir.</summary>
    public static void RoundCorners(IntPtr hwnd, int preference = 2)
    {
        // dwmapi eski Windows sürümlerinde (7 öncesi) ya da kompozisyon kapalıyken yok: köşe yuvarlama isteğe bağlı bir süs, sessizce atlanır
        try { DwmSetWindowAttribute(hwnd, 33, ref preference, sizeof(int)); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    /// <summary>Windows 11'de pencere çerçevesinin rengi.</summary>
    public static void BorderColor(IntPtr hwnd, Color c)
    {
        int v = c.R | (c.G << 8) | (c.B << 16);
        // çerçeve rengi Windows 11 özelliğidir; eski sürümlerde işlev yoktur, sessizce atlanır
        try { DwmSetWindowAttribute(hwnd, 34, ref v, sizeof(int)); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }
}
