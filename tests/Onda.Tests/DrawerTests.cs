using System.ComponentModel;
using Xunit;

namespace Onda.Tests;

/// <summary>Çekmece: yerleşim hesapları, boyut sınırları, aç/kapat olayları, iptal edilebilir kapanış, sabit kip.</summary>
[Collection("Motion")]
public class DrawerTests
{
    static void NoMotion(Action body)
    {
        bool old = OndaTheme.Animations;
        try { OndaTheme.Animations = false; body(); }
        finally { OndaTheme.Animations = old; }
    }

    static Form NewOwner()
    {
        var f = new Form { ClientSize = new Size(1200, 700) };
        f.Controls.Add(new Panel { Dock = DockStyle.Fill });
        return f;
    }

    // ---------------- Yerleşim ----------------

    [Fact]
    public void Panel_konumu_sagdan_acikliga_gore_kayar()
    {
        var host = new Size(1000, 600);
        Assert.Equal(new Rectangle(600, 0, 400, 600), DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 1f));
        Assert.Equal(new Rectangle(1000, 0, 400, 600), DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 0f));
        Assert.Equal(800, DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 0.5f).X);
    }

    [Fact]
    public void Panel_konumu_soldan_ve_alttan()
    {
        var host = new Size(1000, 600);
        Assert.Equal(new Rectangle(0, 0, 300, 600), DrawerLayout.PanelRect(OndaDrawerSide.Left, host, 300, 1f));
        Assert.Equal(-300, DrawerLayout.PanelRect(OndaDrawerSide.Left, host, 300, 0f).X);
        Assert.Equal(new Rectangle(0, 400, 1000, 200), DrawerLayout.PanelRect(OndaDrawerSide.Bottom, host, 200, 1f));
        Assert.Equal(600, DrawerLayout.PanelRect(OndaDrawerSide.Bottom, host, 200, 0f).Y);
    }

    [Fact]
    public void Aciklik_sinirlanir()
    {
        var host = new Size(1000, 600);
        Assert.Equal(DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 1f), DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 7f));
        Assert.Equal(DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, 0f), DrawerLayout.PanelRect(OndaDrawerSide.Right, host, 400, -3f));
    }

    [Fact]
    public void Boyut_min_max_ve_sahip_alanina_gore_sinirlanir()
    {
        Assert.Equal(320, DrawerLayout.Clamp(100, 320, 960, 2000));
        Assert.Equal(960, DrawerLayout.Clamp(5000, 320, 960, 2000));
        Assert.Equal(500, DrawerLayout.Clamp(500, 320, 960, 2000));
        // sahip dar: en çok %92'si
        Assert.Equal(460, DrawerLayout.Clamp(900, 320, 960, 500));
        // sahip çok dar: min'i aşamaz
        Assert.Equal(276, DrawerLayout.Clamp(320, 320, 960, 300));
    }

    [Fact]
    public void Fare_konumundan_boyut()
    {
        var host = new Size(1000, 600);
        Assert.Equal(350, DrawerLayout.SizeFromPointer(OndaDrawerSide.Right, new Point(650, 10), host));
        Assert.Equal(220, DrawerLayout.SizeFromPointer(OndaDrawerSide.Left, new Point(220, 10), host));
        Assert.Equal(180, DrawerLayout.SizeFromPointer(OndaDrawerSide.Bottom, new Point(10, 420), host));
    }

    [Fact]
    public void Karartma_aciklikla_artar_koyuda_daha_koyu()
    {
        Assert.Equal(0, DrawerLayout.ScrimAlpha(0f, false));
        Assert.True(DrawerLayout.ScrimAlpha(1f, true) > DrawerLayout.ScrimAlpha(1f, false));
        Assert.True(DrawerLayout.ScrimAlpha(0.5f, false) < DrawerLayout.ScrimAlpha(1f, false));
    }

    // ---------------- Özellikler ----------------

    [Fact]
    public void Genislik_sinirlari_ve_olay()
    {
        using var d = new OndaDrawer();
        Assert.Equal(480, d.Width);
        int n = 0;
        d.WidthChanged += (_, _) => n++;
        d.Width = 100;
        Assert.Equal(320, d.Width);
        d.Width = 5000;
        Assert.Equal(960, d.Width);
        d.Width = 960; // değişmedi
        Assert.Equal(2, n);
        d.MinWidth = 400;
        Assert.Equal(960, d.Width);
        d.MaxWidth = 700;
        Assert.Equal(700, d.Width);
    }

    [Fact]
    public void Yukseklik_alt_cekmece_icin()
    {
        using var d = new OndaDrawer { Side = OndaDrawerSide.Bottom };
        int n = 0;
        d.HeightChanged += (_, _) => n++;
        d.Height = 50;
        Assert.Equal(160, d.Height);
        d.Height = 400;
        Assert.Equal(400, d.Height);
        Assert.Equal(2, n);
    }

    [Fact]
    public void Dugmeler_eklenir_ve_temizlenir()
    {
        using var d = new OndaDrawer { Title = "Detay" };
        int clicks = 0;
        var a = d.AddButton("Kapat", OndaButtonKind.Ghost, (_, _) => clicks++);
        var b = d.AddButton("Kaydet güncelle", OndaButtonKind.Primary);
        Assert.Equal("Kapat", a.Text);
        Assert.True(b.Width > a.Width); // uzun metin daha geniş
        Assert.Equal(2, d.Content.Parent!.Controls.OfType<OndaButton>().Count());
        a.PerformClick();
        Assert.Equal(1, clicks);
        d.ClearButtons();
        Assert.Empty(d.Content.Parent!.Controls.OfType<OndaButton>());
    }

    [Fact]
    public void Yuzey_erisilebilirlik_rol_ve_ad()
    {
        using var d = new OndaDrawer { Title = "Müşteri detayı" };
        var surface = d.Content.Parent!;
        Assert.Equal(AccessibleRole.Dialog, surface.AccessibleRole);
        Assert.Equal("Müşteri detayı", surface.AccessibleName);
    }

    // ---------------- Aç / kapat ----------------

    [Fact]
    public void Show_ve_Close_olaylari_sirayla_gelir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer { Title = "A" };
            var log = new List<string>();
            d.Shown += (_, _) => log.Add("shown");
            d.Closing += (_, _) => log.Add("closing");
            d.Closed += (_, _) => log.Add("closed");

            d.Show(owner);
            Assert.True(d.IsOpen);
            Assert.Contains(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
            Assert.Equal(new[] { "shown" }, log);

            d.Close();
            Assert.False(d.IsOpen);
            Assert.DoesNotContain(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
            Assert.Equal(new[] { "shown", "closing", "closed" }, log);
        });
    }

    [Fact]
    public void Closing_iptal_edilirse_acik_kalir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer();
            bool allow = false, closed = false;
            d.Closing += (_, e) => e.Cancel = !allow;
            d.Closed += (_, _) => closed = true;
            d.Show(owner);

            d.Close();
            Assert.True(d.IsOpen);
            Assert.False(closed);

            allow = true;
            d.Close();
            Assert.False(d.IsOpen);
            Assert.True(closed);
        });
    }

    [Fact]
    public void Acikken_ikinci_Show_etkisiz_kapaninca_yeniden_acilir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer();
            int shown = 0;
            d.Shown += (_, _) => shown++;
            d.Show(owner);
            d.Show(owner);
            Assert.Equal(1, shown);
            d.Close();
            d.Show(owner);
            Assert.Equal(2, shown);
            Assert.True(d.IsOpen);
        });
    }

    [Fact]
    public void Dispose_acik_cekmeceyi_olaysiz_kaldirir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            var d = new OndaDrawer();
            bool closed = false;
            d.Closed += (_, _) => closed = true;
            d.Show(owner);
            d.Dispose();
            Assert.False(closed);
            Assert.DoesNotContain(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
        });
    }

    // ---------------- Sabit kip ----------------

    [Fact]
    public void Sabit_kipta_karartma_yok_panel_forma_yaslanir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer { Pinned = true, Width = 400 };
            d.Show(owner);
            var surface = d.Content.Parent!;
            Assert.Same(owner, surface.Parent);
            Assert.Equal(DockStyle.Right, surface.Dock);
            Assert.DoesNotContain(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
            Assert.Equal(400, surface.Width);
            d.Close();
            Assert.Null(surface.Parent);
        });
    }

    [Fact]
    public void Aciklen_sabitlenince_kip_degisir_ve_olay_gelir()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer();
            int changed = 0;
            d.PinnedChanged += (_, _) => changed++;
            d.Show(owner);
            Assert.Contains(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");

            d.Pinned = true;
            Assert.DoesNotContain(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
            Assert.Same(owner, d.Content.Parent!.Parent);

            d.Pinned = false;
            Assert.Contains(owner.Controls.Cast<Control>(), c => c.GetType().Name == "DrawerHost");
            Assert.Equal(2, changed);
            Assert.True(d.IsOpen);
        });
    }

    [Fact]
    public void Sol_ve_alt_sabit_kip_dock_degeri()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var left = new OndaDrawer { Side = OndaDrawerSide.Left, Pinned = true };
            left.Show(owner);
            Assert.Equal(DockStyle.Left, left.Content.Parent!.Dock);
            left.Close();

            using var bottom = new OndaDrawer { Side = OndaDrawerSide.Bottom, Pinned = true, Height = 240 };
            bottom.Show(owner);
            Assert.Equal(DockStyle.Bottom, bottom.Content.Parent!.Dock);
            Assert.Equal(240, bottom.Content.Parent!.Height);
        });
    }

    [Fact]
    public void Acikken_kenar_degistirilemez()
    {
        NoMotion(() =>
        {
            using var owner = NewOwner();
            using var d = new OndaDrawer();
            d.Show(owner);
            d.Side = OndaDrawerSide.Left;
            Assert.Equal(OndaDrawerSide.Right, d.Side);
        });
    }
}
