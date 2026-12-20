using System.Runtime.CompilerServices;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaTheme.Changed statik olaydır: kontrole kendi iş parçacığında ulaşmalı, asla eşzamanlı Invoke ile kilitlememeli, sızıntı yapmamalı.</summary>
[Collection("Motion")]
public class ThemeThreadTests
{
    sealed class Probe : OndaControl
    {
        public int Calls;
        public int LastThread;
        public readonly ManualResetEventSlim Signal = new();
        protected override void OnThemeChanged()
        {
            LastThread = Environment.CurrentManagedThreadId;
            Interlocked.Increment(ref Calls);
            Signal.Set();
        }
    }

    static void RunSta(Action body)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { body(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(30)), "iş parçacığı bitmedi (kilitlenme?)");
        if (ex != null) throw new Exception("iş parçacığında hata", ex);
    }

    /// <summary>İşi (MTA) başka bir iş parçacığında yapar; süre dolmadan bitmezse false.</summary>
    static bool OnOtherThread(Action body, int seconds = 10)
    {
        var t = new Thread(() => body()) { IsBackground = true };
        t.SetApartmentState(ApartmentState.MTA);
        t.Start();
        return t.Join(TimeSpan.FromSeconds(seconds));
    }

    sealed class AnimProbe : OndaControl
    {
        public readonly System.Collections.Concurrent.ConcurrentBag<int> Threads = new();
        public void Start() => Animate();
        protected override bool OnAnimate()
        {
            Threads.Add(Environment.CurrentManagedThreadId);
            if (Threads.Count < 2) return true;
            return false;
        }
    }

    static void PumpUntil(Func<bool> done, int ms)
    {
        var end = Environment.TickCount + ms;
        while (!done() && Environment.TickCount - end < 0) { Application.DoEvents(); Thread.Sleep(5); }
    }

    [Fact]
    public void Animasyon_yalniz_kontrolun_kendi_is_parcaciginda_yurur()
    {
        using var created = new ManualResetEventSlim();
        using var ticked = new ManualResetEventSlim();
        AnimProbe? other = null;
        int otherThread = 0;
        var b = new Thread(() =>
        {
            otherThread = Environment.CurrentManagedThreadId;
            other = new AnimProbe();
            _ = other.Handle;
            other.Start();
            created.Set();
            ticked.Wait(TimeSpan.FromSeconds(20));       // mesaj döngüsü durmuş iş parçacığı
            PumpUntil(() => other.Threads.Count >= 2, 5000);
            other.Dispose();
        }) { IsBackground = true };
        b.SetApartmentState(ApartmentState.STA);
        b.Start();
        Assert.True(created.Wait(TimeSpan.FromSeconds(10)));
        RunSta(() =>
        {
            using var mine = new AnimProbe();
            _ = mine.Handle;
            mine.Start();
            other!.Start();                               // başka iş parçacığından istek: bekletmez
            PumpUntil(() => mine.Threads.Count >= 2, 5000);
            Assert.True(mine.Threads.Count >= 2);
            Assert.All(mine.Threads, t => Assert.Equal(Environment.CurrentManagedThreadId, t));
            Assert.Empty(other.Threads);
        });
        ticked.Set();
        Assert.True(b.Join(TimeSpan.FromSeconds(10)));
        Assert.True(other!.Threads.Count >= 2);
        Assert.All(other.Threads, t => Assert.Equal(otherThread, t));
    }

    static OndaThemeMode Other => OndaTheme.Mode == OndaThemeMode.Dark ? OndaThemeMode.Light : OndaThemeMode.Dark;

    [Fact]
    public void ThemeChange_FromOtherThread_NeverBlocks_AndRunsOnControlThread()
    {
        var oldMode = OndaTheme.Mode;
        var oldAccent = OndaTheme.Accent;
        using var ready = new ManualResetEventSlim();
        using var done = new ManualResetEventSlim();
        using var gate = new ManualResetEventSlim();
        Probe? probe = null;
        Form? form = null;
        int uiThread = 0;
        var ui = new Thread(() =>
        {
            uiThread = Environment.CurrentManagedThreadId;
            form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000), Size = new Size(100, 100) };
            probe = new Probe();
            form.Controls.Add(probe);
            form.Shown += (_, _) =>
            {
                // arayüz iş parçacığını bilerek meşgul tut: eşzamanlı Invoke olsaydı tema değiştiren iş parçacığı burada takılırdı
                form.BeginInvoke(new Action(() => { ready.Set(); gate.Wait(TimeSpan.FromSeconds(20)); }));
            };
            form.FormClosed += (_, _) => done.Set();
            Application.Run(form);
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start();
        try
        {
            Assert.True(ready.Wait(TimeSpan.FromSeconds(20)), "arayüz iş parçacığı başlamadı");
            // arayüz iş parçacığı meşgul iken başka iş parçacığından tema değişir: çağrı hemen dönmeli
            Assert.True(OnOtherThread(() => OndaTheme.Apply(Other, Color.FromArgb(37, 99, 235))), "Apply, arayüz iş parçacığını bekleyip kilitlendi (eşzamanlı Invoke)");
            Assert.Equal(0, probe!.Calls); // henüz çalışmadı: arayüz iş parçacığı meşgul
            gate.Set();
            Assert.True(probe.Signal.Wait(TimeSpan.FromSeconds(10)), "işleyici kontrolün iş parçacığına taşınmadı");
            Assert.Equal(uiThread, probe.LastThread);
        }
        finally
        {
            gate.Set();
            try { form?.BeginInvoke(new Action(() => form.Close())); } catch (InvalidOperationException) { }
            done.Wait(TimeSpan.FromSeconds(10));
            ui.Join(TimeSpan.FromSeconds(10));
            OndaTheme.Apply(oldMode, oldAccent);
        }
    }

    [Fact]
    public void ThemeChange_WhileHandleLess_IsAppliedWhenHandleIsCreated()
    {
        var oldMode = OndaTheme.Mode;
        var oldAccent = OndaTheme.Accent;
        RunSta(() =>
        {
            var probe = new Probe();   // tutamak yok
            int owner = Environment.CurrentManagedThreadId;
            Assert.True(OnOtherThread(() => OndaTheme.Apply(Other, Color.FromArgb(220, 38, 38))));
            Assert.Equal(0, probe.Calls); // yabancı iş parçacığında çalışmadı
            _ = probe.Handle;             // tutamak oluşunca bekleyen değişiklik uygulanır
            Assert.Equal(1, probe.Calls);
            Assert.Equal(owner, probe.LastThread);
            probe.Dispose();
        });
        OndaTheme.Apply(oldMode, oldAccent);
    }

    [Fact]
    public void ThemeChange_OnOwnThread_RunsImmediately()
    {
        var oldMode = OndaTheme.Mode;
        var oldAccent = OndaTheme.Accent;
        RunSta(() =>
        {
            var probe = new Probe();
            OndaTheme.Apply(Other, Color.FromArgb(5, 150, 105));
            Assert.Equal(1, probe.Calls);
            probe.Dispose();
        });
        OndaTheme.Apply(oldMode, oldAccent);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static List<WeakReference> CreateAndDispose(int n)
    {
        var refs = new List<WeakReference>(n * 5);
        for (int i = 0; i < n; i++)
        {
            Control[] made = { new OndaButton { Text = "x" }, new OndaLabel { Text = "x" }, new OndaCard { Title = "x" }, new OndaPanel(), new OndaTextBox { Label = "x" } };
            foreach (var c in made)
            {
                refs.Add(new WeakReference(c));
                c.Dispose();
            }
        }
        return refs;
    }

    [Fact]
    public void DisposedControls_AreCollectable_NoThemeEventLeak()
    {
        var refs = CreateAndDispose(200);   // 1000 kontrol
        Assert.Equal(1000, refs.Count);
        for (int i = 0; i < 4; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
        int alive = refs.Count(r => r.IsAlive);
        Assert.True(alive == 0, $"{alive} kontrol hâlâ bellekte (statik tema olayı ya da başka bir statik başvuru tutuyor olabilir)");
    }

    [Fact]
    public void Diagnostics_RaisesEvent_AndSwallowsHandlerErrors()
    {
        OndaDiagnosticEventArgs? got = null;
        EventHandler<OndaDiagnosticEventArgs> ok = (_, e) => got = e;
        EventHandler<OndaDiagnosticEventArgs> bad = (_, _) => throw new InvalidOperationException("işleyici patladı");
        OndaDiagnostics.Error += bad;
        OndaDiagnostics.Error += ok;
        try
        {
            var ex = new IOException("yazıcı yok");
            OndaDiagnostics.Report("Print", ex);   // atmamalı
            // sıra: önce bad (yutulur), olay çok noktalı olduğundan ok çağrılmayabilir; en az bad'ın atması çağıranı bozmamalı
            OndaDiagnostics.Error -= bad;
            OndaDiagnostics.Report("Print", ex);
            Assert.NotNull(got);
            Assert.Equal("Print", got!.Source);
            Assert.Same(ex, got.Exception);
        }
        finally
        {
            OndaDiagnostics.Error -= bad;
            OndaDiagnostics.Error -= ok;
        }
    }

    [Fact]
    public void Print_FindPdfPrinter_DoesNotThrow()
    {
        // yazıcı listesi okunamasa bile Print yardımcıları atmaz (OndaDiagnostics'e bildirir)
        var m = typeof(OndaGrid).Assembly.GetType("Onda.PrintSetup") ?? typeof(OndaGrid).Assembly.GetTypes().FirstOrDefault(t => t.GetMethod("FindPdfPrinter", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) != null);
        if (m == null) return;
        m.GetMethod("FindPdfPrinter", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.Invoke(null, null);
    }
}
