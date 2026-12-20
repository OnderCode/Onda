using System.Collections;

namespace Onda;

// Asenkron yükleme: IsLoading iskeletini açar, veriyi alır, arayüz iş parçacığında DataSource'a koyar.
public partial class OndaGrid
{
    CancellationTokenSource? _loadCts;

    /// <summary>
    /// Veriyi asenkron yükler: <see cref="IsLoading"/> açılır, <paramref name="loader"/> beklenir, sonuç arayüz iş parçacığında
    /// <see cref="DataSource"/> olur ve <see cref="IsLoading"/> kapanır. Yeni bir çağrı öncekini iptal eder (iptal edilen çağrı sessizce biter).
    /// Dışarıdan iptal belirteci veren sürümde belirteç iptal edilirse <see cref="OperationCanceledException"/> fırlar; yükleyici hata verirse
    /// <see cref="IsLoading"/> kapanır ve istisna çağırana gider. Arayüz iş parçacığından çağrılmalıdır.
    /// </summary>
    /// <example>
    /// <code>
    /// await grid.LoadAsync(async ct => await db.Musteriler.ToListAsync(ct));
    /// </code>
    /// </example>
    public Task LoadAsync(Func<CancellationToken, Task<IEnumerable>> loader) => LoadAsync(loader, CancellationToken.None);

    /// <summary><see cref="LoadAsync(Func{CancellationToken, Task{IEnumerable}})"/>; <paramref name="ct"/> ile dışarıdan iptal edilebilir.</summary>
    public async Task LoadAsync(Func<CancellationToken, Task<IEnumerable>> loader, CancellationToken ct)
    {
        if (loader == null) throw new ArgumentNullException(nameof(loader));
        ct.ThrowIfCancellationRequested();
        var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var previous = Interlocked.Exchange(ref _loadCts, cts);
        if (previous != null) { try { previous.Cancel(); } catch (ObjectDisposedException) { } }
        var token = cts.Token;
        IsLoading = true;
        try
        {
            var data = await loader(token);
            await OnUiThread(() =>
            {
                if (token.IsCancellationRequested || IsDisposed) return;
                DataSource = data ?? Array.Empty<object>();
            });
            ct.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // yenisi başladı ya da grid kapandı: sessizce bit
        }
        finally
        {
            // yalnız son çağrı yükleniyor durumunu kapatır; araya giren yenisi kendi sonunda kapatır
            bool latest = ReferenceEquals(Interlocked.CompareExchange(ref _loadCts, null, cts), cts);
            if (latest) await OnUiThread(() => { if (!IsDisposed) IsLoading = false; });
            cts.Dispose();
        }
    }

    /// <summary>Türü belli kolay yol: <c>await grid.LoadAsync(ct =&gt; servis.ListeleAsync(ct));</c></summary>
    public Task LoadAsync<T>(Func<CancellationToken, Task<IEnumerable<T>>> loader) => LoadAsync(loader, CancellationToken.None);

    /// <summary><see cref="LoadAsync(Func{CancellationToken, Task{IEnumerable}}, CancellationToken)"/>'in türlü sürümü; <paramref name="ct"/> iptal edilirse <see cref="OperationCanceledException"/> fırlar.</summary>
    public Task LoadAsync<T>(Func<CancellationToken, Task<IEnumerable<T>>> loader, CancellationToken ct)
    {
        if (loader == null) throw new ArgumentNullException(nameof(loader));
        return LoadAsync(async t => (IEnumerable)(await loader(t) ?? Array.Empty<T>()), ct);
    }

    // Eylemi denetimin iş parçacığında çalıştırır (pencere yoksa ya da zaten orada isek doğrudan).
    Task OnUiThread(Action a)
    {
        if (!IsHandleCreated || !InvokeRequired) { a(); return Task.CompletedTask; }
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            BeginInvoke(new Action(() =>
            {
                try { a(); tcs.TrySetResult(true); } catch (Exception ex) { tcs.TrySetException(ex); }
            }));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException) { tcs.TrySetResult(true); }
        return tcs.Task;
    }
}
