namespace Onda;

/// <summary>
/// Tek bir zamanlayıcıyla bütün Onda animasyonlarını yürüten merkez (60 fps).
/// Her kontrol kendi Timer'ını açmaz; işi bitince listeden düşer.
/// </summary>
internal static class Animator
{
    static readonly System.Windows.Forms.Timer Timer = new() { Interval = 15 };
    static readonly HashSet<OndaControl> Active = new();

    static Animator() => Timer.Tick += Tick;

    public static void Run(OndaControl c)
    {
        if (c.IsDisposed) return;
        Active.Add(c);
        if (!Timer.Enabled) Timer.Start();
    }

    static void Tick(object? sender, EventArgs e)
    {
        foreach (var c in Active.ToArray())
            if (c.IsDisposed || !c.IsHandleCreated || !c.StepAnimation()) Active.Remove(c);
        if (Active.Count == 0) Timer.Stop();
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
