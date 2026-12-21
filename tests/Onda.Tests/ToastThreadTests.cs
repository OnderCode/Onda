using Xunit;

namespace Onda.Tests;

/// <summary>Bildirimler arayüz iş parçacığına özeldir; arka plandan gelen çağrı oraya taşınır.</summary>
[Collection("Motion")]
public class ToastThreadTests
{
    static Thread Sta(Action body)
    {
        var t = new Thread(() => body()) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return t;
    }

    [Fact]
    public void IkiArayuzIsParcacigi_BirbirininBildirimineDokunmaz()
    {
        using var shown = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        int a = -1, b = -1, afterOther = -1;
        var ta = Sta(() =>
        {
            OndaToast.Info("a", null);
            a = OndaToast.LiveCount;
            shown.Set();
            go.Wait(TimeSpan.FromSeconds(20));
            afterOther = OndaToast.LiveCount;
            OndaToast.DismissAll();
        });
        Assert.True(shown.Wait(TimeSpan.FromSeconds(20)));
        var tb = Sta(() => { b = OndaToast.LiveCount; OndaToast.DismissAll(); });
        Assert.True(tb.Join(TimeSpan.FromSeconds(20)), "başka iş parçacığının penceresi beklendi (kilitlenme)");
        go.Set();
        Assert.True(ta.Join(TimeSpan.FromSeconds(20)));
        Assert.Equal((1, 0, 1), (a, b, afterOther));
    }

    [Fact]
    public void ArkaPlandanGelenBildirim_FormunIsParcaciginaTasinir()
    {
        using var ready = new ManualResetEventSlim();
        using var seen = new ManualResetEventSlim();
        var ui = Sta(() =>
        {
            using var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000), Size = new Size(100, 100) };
            using var poll = new System.Windows.Forms.Timer { Interval = 10 };
            var end = DateTime.UtcNow.AddSeconds(15);
            poll.Tick += (_, _) =>
            {
                if (OndaToast.LiveCount > 0) { seen.Set(); OndaToast.DismissAll(); form.Close(); }
                else if (DateTime.UtcNow > end) form.Close();
            };
            form.Shown += (_, _) => { poll.Start(); ready.Set(); };
            Application.Run(form);
        });
        Assert.True(ready.Wait(TimeSpan.FromSeconds(20)));
        int local = -1;
        var bg = new Thread(() => { OndaToast.Success("bitti"); local = OndaToast.LiveCount; }) { IsBackground = true };
        bg.SetApartmentState(ApartmentState.MTA);
        bg.Start();
        Assert.True(bg.Join(TimeSpan.FromSeconds(10)));
        Assert.True(ui.Join(TimeSpan.FromSeconds(30)));
        Assert.Equal(0, local);
        Assert.True(seen.IsSet, "bildirim arayüz iş parçacığına ulaşmadı");
    }
}
