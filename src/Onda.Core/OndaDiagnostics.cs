using System;
using System.Diagnostics;

namespace Onda;

/// <summary>Bir iç hata bildirimi (<see cref="OndaDiagnostics.Error"/>).</summary>
public sealed class OndaDiagnosticEventArgs : EventArgs
{
    /// <summary>Bildirimi yapan bileşen ya da bölüm (ör. "Print").</summary>
    public string Source { get; }

    /// <summary>Yakalanan istisna.</summary>
    public Exception Exception { get; }

    /// <summary>Yeni bildirim oluşturur.</summary>
    public OndaDiagnosticEventArgs(string source, Exception exception)
    {
        Source = source;
        Exception = exception;
    }
}

/// <summary>
/// Kütüphanenin yuttuğu ama bilinmesi gereken hatalar için tek çıkış: <see cref="Error"/> olayı ve
/// <see cref="Trace"/> uyarısı. Uygulama olayı günlük sistemine bağlayabilir.
/// </summary>
public static class OndaDiagnostics
{
    /// <summary>Kütüphane içinde yakalanıp yutulan beklenmedik bir hata olduğunda tetiklenir (hatayı veren iş parçacığında).</summary>
    public static event EventHandler<OndaDiagnosticEventArgs>? Error;

    /// <summary>Bir hatayı bildirir: olayı tetikler ve Trace'e uyarı yazar. İşleyici atarsa yutulur.</summary>
    public static void Report(string source, Exception ex)
    {
        if (ex == null) return;
        try { Trace.TraceWarning("Onda [{0}]: {1}", source, ex); }
        catch (Exception) { /* izleme dinleyicisi bozuksa hata bildirimi hatayı büyütmesin */ }
        try { Error?.Invoke(null, new OndaDiagnosticEventArgs(source, ex)); }
        catch (Exception) { /* işleyicinin kendi hatası yutulur */ }
    }
}
