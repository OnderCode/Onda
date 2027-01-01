using System.Runtime.InteropServices;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaForm'un Windows'la uyumu: yaslama, yerleşim menüsü, büyütme, istemci alanı ve etkin olmayan görünüm.</summary>
[Collection("Motion")]
public class FormWindowTests
{
    const int Caption = 2, MaxButton = 9, ThickFrame = 0x40000;

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    static void RunSta(Action body)
    {
        Exception? ex = null;
        var t = new Thread(() => { try { body(); } catch (Exception e) { ex = e; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(t.Join(TimeSpan.FromSeconds(60)), "iş parçacığı bitmedi");
        if (ex != null) throw new Exception("iş parçacığında hata: " + ex.Message, ex);
    }

    static OndaForm Show(OndaForm f)
    {
        f.ShowInTaskbar = false; f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-3000, -3000);
        f.Show();
        return f;
    }

    static IntPtr Pos(Point p) => (IntPtr)unchecked((int)(((uint)(ushort)p.Y << 16) | (ushort)p.X));
    static int Hit(Form f, int x, int y) => (int)SendMessage(f.Handle, 0x84, IntPtr.Zero, Pos(f.PointToScreen(new Point(x, y))));
    static bool Thick(Form f) => (GetWindowLong(f.Handle, -16) & ThickFrame) != 0;

    [Fact]
    public void Kenardan_boyutlanan_pencere_yaslanabilir() => RunSta(() =>
    {
        using var f = Show(new OndaForm { Size = new Size(700, 450) });
        Assert.True(Thick(f)); // Win+ok ve kenara sürükleme bu stili ister
        f.Resizable = false;
        Assert.False(Thick(f));
        f.Resizable = true;
        Assert.True(Thick(f));
        f.ShowInTaskbar = true; // pencere yeniden oluşturulur
        Assert.True(Thick(f));
        f.MaximizeBox = false; // WinForms stilleri yeniden yazar
        Assert.True(Thick(f));
    });

    [Fact]
    public void Istemci_alani_pencerenin_tamami_kalir() => RunSta(() =>
    {
        using var f = Show(new OndaForm { ClientSize = new Size(640, 400) });
        Assert.Equal(new Size(640, 400), f.ClientSize);
        Assert.Equal(new Size(640, 400), f.Size);
        f.Size = new Size(800, 500);
        Assert.Equal(new Size(800, 500), f.ClientSize);
        f.ClientSize = new Size(500, 300);
        Assert.Equal(new Size(500, 300), f.Size);
        f.Resizable = false;
        Assert.Equal(new Size(500, 300), f.ClientSize);
    });

    [Fact]
    public void Buyut_dugmesi_windowsa_tanitilir_tiklaninca_buyutur() => RunSta(() =>
    {
        using var f = Show(new OndaForm { Size = new Size(700, 450) });
        int bw = OndaDpi.ScaleFor(46, f.DeviceDpi);
        int x = f.Width - bw - bw / 2, y = OndaDpi.ScaleFor(20, f.DeviceDpi);
        Assert.Equal(MaxButton, Hit(f, x, y));
        Assert.Equal(Caption, Hit(f, 200, y));
        Assert.NotEqual(Caption, Hit(f, f.Width - bw / 2, y)); // kapat düğmesi
        SendMessage(f.Handle, 0xA1, (IntPtr)MaxButton, Pos(Point.Empty));
        Assert.Equal(FormWindowState.Normal, f.WindowState); // bırakınca
        SendMessage(f.Handle, 0xA2, (IntPtr)MaxButton, Pos(Point.Empty));
        Assert.Equal(FormWindowState.Maximized, f.WindowState);
        Assert.Equal(Screen.FromHandle(f.Handle).WorkingArea.Size, f.Size); // görev çubuğu açıkta
        SendMessage(f.Handle, 0xA1, (IntPtr)MaxButton, Pos(Point.Empty)); SendMessage(f.Handle, 0xA2, (IntPtr)MaxButton, Pos(Point.Empty));
        Assert.Equal(FormWindowState.Normal, f.WindowState);
        Assert.Equal(new Size(700, 450), f.Size);
        // başka yerde basıp düğmede bırakmak tıklama değildir
        SendMessage(f.Handle, 0xA1, (IntPtr)MaxButton, Pos(Point.Empty)); SendMessage(f.Handle, 0x2A2, IntPtr.Zero, IntPtr.Zero);
        SendMessage(f.Handle, 0xA2, (IntPtr)MaxButton, Pos(Point.Empty));
        Assert.Equal(FormWindowState.Normal, f.WindowState);
        f.ShowMaximizeButton = false;
        Assert.NotEqual(MaxButton, Hit(f, x, y));
    });

    [Fact]
    public void Baska_pencereye_gecince_baslik_solar_acilir_listede_solmaz() => RunSta(() =>
    {
        using var f = Show(new OndaForm());
        using var other = new Form();
        using var popup = new OndaPopup(new Panel());
        SendMessage(f.Handle, 0x6, IntPtr.Zero, other.Handle);
        Assert.False(f.CaptionActive);
        SendMessage(f.Handle, 0x6, (IntPtr)1, IntPtr.Zero);
        Assert.True(f.CaptionActive);
        SendMessage(f.Handle, 0x6, IntPtr.Zero, popup.Handle); // kendi açılır listesi
        Assert.True(f.CaptionActive);
    });

    [Fact]
    public void Form_yerlesiminde_yatay_cubuk_cikmaz_windows_cubugu_gorunmez() => RunSta(() =>
    {
        var l = new OndaFormLayout { Columns = 2, Dock = DockStyle.Fill };
        for (int i = 0; i < 30; i++) l.AddField("Alan " + i, new OndaTextBox());
        using var f = Show(new OndaForm { Size = new Size(760, 420), Controls = { l } });
        Application.DoEvents();
        Assert.False(l.HorizontalScroll.Visible);
        Assert.Equal(l.Size, l.ClientSize); // Windows çubuğu yer kaplamıyor
        int right = l.Controls.Cast<Control>().Max(c => c.Right);
        Assert.True(right <= l.ClientSize.Width - OndaDpi.ScaleFor(12, l.DeviceDpi), "alanlar çubuğun altına giriyor: " + right);
        // tekerlekle ve çubuğu sürükleyerek kayar
        SendMessage(l.Handle, 0x20A, (IntPtr)(-120 << 16), Pos(l.PointToScreen(new Point(5, 5))));
        Assert.True(l.AutoScrollPosition.Y < 0);
        int y = l.AutoScrollPosition.Y;
        var th = l.ScrollThumb;
        SendMessage(l.Handle, 0x201, (IntPtr)1, Pos(new Point(th.X + 2, th.Y + 4)));
        SendMessage(l.Handle, 0x200, (IntPtr)1, Pos(new Point(th.X + 2, l.Height + 500)));
        SendMessage(l.Handle, 0x202, IntPtr.Zero, Pos(new Point(th.X + 2, l.Height + 500)));
        Assert.True(l.AutoScrollPosition.Y < y);
        Assert.InRange(l.ScrollThumb.Bottom, l.Height - OndaDpi.ScaleFor(8, l.DeviceDpi), l.Height); // sona dayandı
        // sığınca çubuk kalkar, sona kaymış içerik geri gelir
        // (pencere büyütülmez: Windows onu ekrandan uzun yapmaz, CI makinesinin ekranı 768 piksel)
        while (l.Controls.Count > 8) l.Controls.RemoveAt(l.Controls.Count - 1);
        Application.DoEvents();
        Assert.True(l.ScrollThumb.IsEmpty);
        Assert.Equal(0, l.AutoScrollPosition.Y);
    });
}
