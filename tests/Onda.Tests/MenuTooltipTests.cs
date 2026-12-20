using Xunit;
namespace Onda.Tests;

/// <summary>Bağlam menüsü gezinmesi, konum hesabı, toolbar menüsünün klavyesi ve ipucu mantığı.</summary>
public class MenuTooltipTests
{
    static List<OndaContextMenuItem> Sample()
    {
        var sub = new OndaContextMenuItem("Taşı");
        sub.SubItems.Add(new OndaContextMenuItem("Arşiv"));
        sub.SubItems.Add(new OndaContextMenuItem("Muhasebe"));
        return new List<OndaContextMenuItem>
        {
            OndaContextMenuItem.Header("Dosya"),            // 0
            new("Aç"),                                       // 1
            OndaContextMenuItem.Separator(),                 // 2
            new("Devre dışı") { Enabled = false },           // 3
            sub,                                             // 4
            new("İsim"),                                     // 5
        };
    }

    [Fact]
    public void Gezinme_ayirici_baslik_ve_devre_disini_atlar_ve_sarar()
    {
        var nav = new OndaMenuNavigator(Sample());
        Assert.True(nav.Move(1)); Assert.Equal(1, nav.Index);
        nav.Move(1); Assert.Equal(4, nav.Index);       // 2 ve 3 atlandı
        nav.Move(1); Assert.Equal(5, nav.Index);
        nav.Move(1); Assert.Equal(1, nav.Index);       // sardı (başlık atlandı)
        nav.Move(-1); Assert.Equal(5, nav.Index);      // geri sardı
    }

    [Fact]
    public void Yukari_ok_secimsizken_sondan_baslar()
    {
        var nav = new OndaMenuNavigator(Sample());
        nav.Move(-1);
        Assert.Equal(5, nav.Index);
        Assert.True(nav.First()); Assert.Equal(1, nav.Index);
        Assert.True(nav.Last()); Assert.Equal(5, nav.Index);
    }

    [Fact]
    public void Alt_menu_acilir_geri_donulur_ve_enter_leaf_verir()
    {
        var nav = new OndaMenuNavigator(Sample());
        nav.SetIndex(0, 4);
        Assert.True(nav.OpenSub(true));
        Assert.Equal(2, nav.Depth);
        Assert.Equal(0, nav.Index);
        nav.Move(1); Assert.Equal(1, nav.Index);
        Assert.True(nav.Activate(out var leaf));
        Assert.Equal("Muhasebe", leaf!.Text);
        Assert.True(nav.Back());
        Assert.Equal(1, nav.Depth);
        Assert.Equal(4, nav.Index);
        Assert.False(nav.Back());

        // Enter alt menülü öğede menüyü açar, çalıştırmaz
        Assert.True(nav.Activate(out var none));
        Assert.Null(none);
        Assert.Equal(2, nav.Depth);
    }

    [Fact]
    public void Devre_disi_ogede_alt_menu_acilmaz_ve_enter_islemez()
    {
        var items = Sample();
        items[4].Enabled = false;
        var nav = new OndaMenuNavigator(items);
        nav.SetIndex(0, 4);
        Assert.False(nav.OpenSub(true));
        Assert.False(nav.Activate(out _));
    }

    [Fact]
    public void Harfle_atlama_Turkce_i_yi_birlestirir()
    {
        var nav = new OndaMenuNavigator(Sample());
        Assert.True(nav.TypeChar('i'));  // "İsim"
        Assert.Equal(5, nav.Index);
        Assert.True(nav.TypeChar('a'));  // "Aç"
        Assert.Equal(1, nav.Index);
        Assert.False(nav.TypeChar('z'));
    }

    [Fact]
    public void Konum_tiklama_noktasi_ekran_kenarinda_cevrilir()
    {
        var wa = new Rectangle(0, 0, 1000, 800);
        var size = new Size(200, 300);
        var a = OndaMenuPlacement.AtPoint(size, new Point(100, 100), wa);
        Assert.Equal(new Point(100, 100), a.Bounds.Location);
        Assert.False(a.Up); Assert.False(a.Left);

        var b = OndaMenuPlacement.AtPoint(size, new Point(900, 700), wa);
        Assert.True(b.Left); Assert.True(b.Up);
        Assert.Equal(700, b.Bounds.Left);
        Assert.Equal(700, b.Bounds.Bottom);
    }

    [Fact]
    public void Konum_dugmenin_altinda_sigmazsa_ustunde()
    {
        var wa = new Rectangle(0, 0, 1000, 800);
        var anchor = new Rectangle(950, 700, 40, 30);
        var p = OndaMenuPlacement.Below(new Size(200, 120), anchor, wa, 4);
        Assert.True(p.Up);
        Assert.Equal(anchor.Top - 4, p.Bounds.Bottom);
        Assert.True(p.Bounds.Right <= wa.Right);
    }

    [Fact]
    public void Alt_menu_saga_sigmazsa_sola_acilir()
    {
        var wa = new Rectangle(0, 0, 1000, 800);
        var parent = new Rectangle(700, 100, 280, 200);
        var row = new Rectangle(704, 150, 272, 32);
        var p = OndaMenuPlacement.Side(new Size(200, 100), row, parent, wa, 2, 5);
        Assert.True(p.Left);
        Assert.True(p.Bounds.Right <= parent.Left + 2);

        var q = OndaMenuPlacement.Side(new Size(200, 100), row, new Rectangle(100, 100, 280, 200), wa, 2, 5);
        Assert.False(q.Left);
        Assert.Equal(378, q.Bounds.Left);
        Assert.Equal(145, q.Bounds.Top);
    }

    [Fact]
    public void Menu_klavyeyle_gezilir_ve_Enter_calistirir()
    {
        var m = new OndaContextMenu { Animated = false };
        string? clicked = null;
        m.Add("Aç", "", () => clicked = "Aç", "Enter");
        m.AddSeparator();
        m.Add("Sil", "", () => clicked = "Sil").Danger = true;
        string? ev = null; int closed = 0;
        m.ItemClicked += (_, e) => ev = e.Item.Text;
        m.Closed += (_, _) => closed++;
        m.Show(new Point(50, 50));
        try
        {
            Assert.True(m.IsOpen);
            Assert.True(m.HandleKey(Keys.Down)); Assert.Equal(0, m.Navigator!.Index);
            Assert.True(m.HandleKey(Keys.Down)); Assert.Equal(2, m.Navigator!.Index);
            Assert.True(m.HandleKey(Keys.Enter));
            Assert.Equal("Sil", clicked); Assert.Equal("Sil", ev);
            Assert.False(m.IsOpen);
            Assert.Equal(1, closed);
        }
        finally { m.Close(); }
    }

    [Fact]
    public void Menu_alt_menuyu_sagok_acar_solok_ve_Esc_kapatir()
    {
        var m = new OndaContextMenu { Animated = false };
        var sub = m.AddSubMenu("Taşı");
        sub.SubItems.Add(new OndaContextMenuItem("Arşiv"));
        m.Add("Diğer");
        m.Show(new Point(50, 50));
        try
        {
            m.HandleKey(Keys.Down);
            Assert.True(m.HandleKey(Keys.Right));
            Assert.Equal(2, m.OpenLevelCount);
            Assert.True(m.HandleKey(Keys.Left));
            Assert.Equal(1, m.OpenLevelCount);
            m.HandleKey(Keys.Right);
            m.HandleKey(Keys.Escape);                 // önce alt menü
            Assert.True(m.IsOpen); Assert.Equal(1, m.OpenLevelCount);
            m.HandleKey(Keys.Escape);
            Assert.False(m.IsOpen);
        }
        finally { m.Close(); }
    }

    [Fact]
    public void CheckOnClick_isareti_tersler()
    {
        var it = new OndaContextMenuItem("Sık kullanılan") { CheckOnClick = true };
        it.RaiseClick(); Assert.True(it.Checked);
        it.RaiseClick(); Assert.False(it.Checked);
    }

    [Fact]
    public void Toolbar_menusu_klavyeyle_acilir_gezilir_ve_Escle_kapanir()
    {
        var bar = new OndaToolbar { Width = 800 };
        var plain = bar.AddButton("Yeni");
        var print = bar.AddButton("Yazdır");
        OndaToolbarButton? picked = null;
        var a = new OndaToolbarButton("Cari ekstre"); var b = new OndaToolbarButton("Bakiye özeti");
        print.DropDownItems.Add(a); print.DropDownItems.Add(new OndaToolbarSeparator()); print.DropDownItems.Add(b);
        bar.ItemClicked += (_, e) => picked = e.Item;

        Assert.Same(plain, bar.FocusedButton);
        Assert.True(bar.HandleNavKey(Keys.Right));        // ← → düğmeler arası
        Assert.Same(print, bar.FocusedButton);
        Assert.True(bar.HandleNavKey(Keys.Down));         // ↓ menüyü açar
        try
        {
            Assert.True(bar.IsMenuOpen);
            var m = bar.OpenMenuObject!;
            Assert.Equal(0, m.Navigator!.Index);          // ilk öğe seçili
            m.HandleKey(Keys.Down);
            Assert.Equal(2, m.Navigator!.Index);          // ayırıcı atlandı
            m.HandleKey(Keys.Enter);
            Assert.Same(b, picked);
            Assert.False(bar.IsMenuOpen);
        }
        finally { bar.CloseMenu(); }

        Assert.True(bar.HandleNavKey((Keys.Alt | Keys.Down)));
        Assert.True(bar.IsMenuOpen);
        bar.OpenMenuObject!.HandleKey(Keys.Escape);
        Assert.False(bar.IsMenuOpen);

        Assert.True(bar.HandleNavKey(Keys.Left));
        Assert.Same(plain, bar.FocusedButton);
        picked = null;
        Assert.True(bar.HandleNavKey(Keys.Enter));        // menüsüz düğme çalışır
        Assert.Same(plain, picked);
    }

    // ---------------- İpucu ----------------

    [Fact]
    public void Ipucu_bekleme_tek_ornek_ve_ayni_alan_sifirlamaz()
    {
        OndaTooltip.Headless = true;
        try
        {
            OndaTooltip.Hide();
            var c1 = new Panel(); var c2 = new Panel();
            var area = new Rectangle(0, 0, 40, 20);
            OndaTooltip.Show(c1, area, "Kaydet");
            Assert.NotNull(OndaTooltip.Pending);
            Assert.Null(OndaTooltip.Shown);
            var first = OndaTooltip.Pending;
            OndaTooltip.Show(c1, area, "Kaydet");                 // aynı alan: değişmez
            Assert.Same(first, OndaTooltip.Pending);

            OndaTooltip.Tick();                                   // bekleme doldu
            Assert.Null(OndaTooltip.Pending);
            Assert.Equal("Kaydet", OndaTooltip.Shown!.Text);

            OndaTooltip.Show(c2, area, "Sil");                    // başka sahip: eskisi kapanır
            Assert.Null(OndaTooltip.Shown);
            Assert.Equal("Sil", OndaTooltip.Pending!.Text);
            OndaTooltip.Tick();
            Assert.Same(c2, OndaTooltip.Shown!.Owner);

            OndaTooltip.Show(c2, new Rectangle(50, 0, 40, 20), "Sil 2"); // aynı sahip, yeni alan
            Assert.Null(OndaTooltip.Shown);
            OndaTooltip.Hide();
            Assert.Null(OndaTooltip.Pending); Assert.Null(OndaTooltip.Shown);
            OndaTooltip.Tick();                                   // iptal edilmişse bir şey göstermez
            Assert.Null(OndaTooltip.Shown);
        }
        finally { OndaTooltip.Hide(); OndaTooltip.Headless = false; }
    }

    [Fact]
    public void Baska_is_parcacigindaki_Hide_ipucunu_kapatmaz()
    {
        OndaTooltip.Headless = true;
        try
        {
            OndaTooltip.Hide();
            OndaTooltip.Show(new Panel(), new Rectangle(0, 0, 40, 20), "Kaydet");
            var t = new Thread(OndaTooltip.Hide);
            t.Start(); t.Join();
            Assert.Equal("Kaydet", OndaTooltip.Pending!.Text);
        }
        finally { OndaTooltip.Hide(); OndaTooltip.Headless = false; }
    }

    [Fact]
    public void Ipucu_Set_Remove_ve_bos_metin()
    {
        OndaTooltip.Headless = true;
        try
        {
            var c = new Panel();
            OndaTooltip.Set(c, "Merhaba", "Başlık", "Ctrl+S");
            OndaTooltip.Set(c, "");                               // boş = kaldır
            OndaTooltip.Remove(c);                                // tekrar güvenli
            OndaTooltip.Show(c, new Rectangle(0, 0, 10, 10), "");
            Assert.Null(OndaTooltip.Pending);
        }
        finally { OndaTooltip.Hide(); OndaTooltip.Headless = false; }
    }

    [Fact]
    public void Ipucu_konumu_altta_sigmazsa_ustte_ve_kenara_kayar()
    {
        var wa = new Rectangle(0, 0, 1000, 800);
        var below = OndaTooltip.Place(new Size(100, 30), new Rectangle(500, 100, 40, 20), 520, wa, 6, 6, OndaTooltipPlacement.Auto);
        Assert.Equal(OndaTooltip.Dir.Top, below.Dir);
        Assert.Equal(132, below.Bubble.Y);

        var above = OndaTooltip.Place(new Size(100, 30), new Rectangle(500, 770, 40, 20), 520, wa, 6, 6, OndaTooltipPlacement.Auto);
        Assert.Equal(OndaTooltip.Dir.Bottom, above.Dir);
        Assert.Equal(770 - 12 - 30, above.Bubble.Y);

        var edge = OndaTooltip.Place(new Size(100, 30), new Rectangle(980, 100, 20, 20), 990, wa, 6, 6, OndaTooltipPlacement.Auto);
        Assert.Equal(900, edge.Bubble.X);
        Assert.Equal(90, edge.ArrowPos);

        var right = OndaTooltip.Place(new Size(100, 30), new Rectangle(0, 100, 72, 40), 36, wa, 6, 6, OndaTooltipPlacement.Right);
        Assert.Equal(OndaTooltip.Dir.Left, right.Dir);
        Assert.Equal(84, right.Bubble.X);
    }
}
