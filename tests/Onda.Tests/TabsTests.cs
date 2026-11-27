using Xunit;

namespace Onda.Tests;

/// <summary>OndaTabs ve OndaToolbar mantığı (çizim test edilmez).</summary>
public class TabsTests
{
    static OndaTabs Make(int n = 3)
    {
        var t = new OndaTabs { Size = new Size(400, 200) };
        for (int i = 0; i < n; i++) t.TabPages.Add(new OndaTabPage("Sekme " + (i + 1)));
        return t;
    }

    [Fact]
    public void Ekleyince_ilk_sayfa_secilir_ve_yalniz_o_gorunur()
    {
        var t = Make();
        Assert.Equal(0, t.SelectedIndex);
        Assert.Same(t.TabPages[0], t.SelectedTab);
        Assert.Equal(3, t.Controls.Count);
        Assert.True(t.TabPages[0].Visible);
        Assert.False(t.TabPages[1].Visible);
    }

    [Fact]
    public void Secim_degisince_olay_ve_gorunurluk()
    {
        var t = Make();
        int n = 0;
        t.SelectedIndexChanged += (_, _) => n++;
        t.SelectedIndex = 2;
        Assert.Equal(1, n);
        Assert.True(t.TabPages[2].Visible);
        Assert.False(t.TabPages[0].Visible);
        t.SelectedIndex = 2;
        Assert.Equal(1, n);
        t.SelectedIndex = 99;
        Assert.Equal(2, t.SelectedIndex);
    }

    [Fact]
    public void Sayfalar_serit_altini_doldurur()
    {
        var t = Make();
        t.PerformLayout();
        var r = t.PageArea;
        Assert.True(r.Y > 0);
        Assert.Equal(r, t.TabPages[0].Bounds);
    }

    [Fact]
    public void Secili_sayfa_silinince_secim_kayar_ve_olay_gelir()
    {
        var t = Make();
        t.SelectedIndex = 1;
        int n = 0;
        t.SelectedIndexChanged += (_, _) => n++;
        t.TabPages.RemoveAt(1);
        Assert.Equal(2, t.TabPages.Count);
        Assert.Equal(1, t.SelectedIndex);
        Assert.Equal(1, n);
        Assert.Equal(2, t.Controls.Count);
        t.TabPages.Clear();
        Assert.Equal(-1, t.SelectedIndex);
        Assert.Null(t.SelectedTab);
    }

    [Fact]
    public void Onceki_sayfa_silinince_secili_sayfa_korunur()
    {
        var t = Make();
        t.SelectedIndex = 2;
        var keep = t.SelectedTab;
        t.TabPages.RemoveAt(0);
        Assert.Same(keep, t.SelectedTab);
        Assert.Equal(1, t.SelectedIndex);
    }

    [Fact]
    public void Kapatma_iptal_edilebilir()
    {
        var t = Make();
        t.TabPages[1].Closable = true;
        bool closed = false;
        t.TabClosing += (_, e) => e.Cancel = true;
        t.TabClosed += (_, _) => closed = true;
        Assert.False(t.CloseTab(t.TabPages[1]));
        Assert.Equal(3, t.TabPages.Count);
        Assert.False(closed);
    }

    [Fact]
    public void Kapatma_sayfayi_kaldirir_ve_olay_verir()
    {
        var t = Make();
        OndaTabPage? closing = null, closed = null;
        t.TabClosing += (_, e) => closing = e.Page;
        t.TabClosed += (_, e) => closed = e.Page;
        var p = t.TabPages[1];
        Assert.True(t.CloseTab(p));
        Assert.Same(p, closing);
        Assert.Same(p, closed);
        Assert.Equal(2, t.TabPages.Count);
    }

    [Fact]
    public void Ctrl_Tab_dongusel_gezer()
    {
        var t = Make();
        t.SelectNext(1); Assert.Equal(1, t.SelectedIndex);
        t.SelectNext(-1); t.SelectNext(-1); Assert.Equal(2, t.SelectedIndex);
        t.SelectNext(1); Assert.Equal(0, t.SelectedIndex);
    }

    [Fact]
    public void Ayni_sayfa_iki_kez_eklenemez()
    {
        var t = Make(1);
        Assert.Throws<ArgumentException>(() => t.TabPages.Add(t.TabPages[0]));
    }

    [Fact]
    public void Toolbar_ogeleri_eklenir_ve_ItemClicked_tetiklenir()
    {
        var bar = new OndaToolbar { Width = 800 };
        int own = 0;
        var save = bar.AddButton("Kaydet", "", (_, _) => own++);
        bar.AddSeparator();
        bar.AddSpacer();
        var xls = bar.AddAction(OndaAction.Excel);
        Assert.Equal(4, bar.Items.Count);
        Assert.False(string.IsNullOrEmpty(xls.Text));
        Assert.False(string.IsNullOrEmpty(xls.Icon));

        OndaToolbarButton? got = null;
        bar.ItemClicked += (_, e) => got = e.Item;
        bar.PerformClick(save);
        Assert.Same(save, got);
        Assert.Equal(1, own);

        save.Enabled = false;
        got = null;
        bar.PerformClick(save);
        Assert.Null(got);
        Assert.Equal(1, own);
    }

    [Fact]
    public void Dar_toolbar_sigmayanlari_tasma_menusune_koyar()
    {
        var bar = new OndaToolbar { Width = 2000 };
        for (int i = 0; i < 8; i++) bar.AddButton("Düğme numara " + i, "");
        Assert.Equal(0, bar.OverflowCount);
        bar.Width = 300;
        Assert.True(bar.OverflowCount > 0);
        Assert.Equal(8, bar.VisibleItemCount + bar.OverflowCount);
    }

    [Fact]
    public void Toolbar_yuksekligi_sabit()
    {
        var bar = new OndaToolbar { Height = 10 };
        Assert.Equal(44, bar.Height);
    }
}
