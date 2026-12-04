using Xunit;

namespace Onda.Tests;

/// <summary>OndaSplitButton: öğe yönetimi, son seçileni hatırlama, ok/ana bölüm yerleşimi, olaylar.</summary>
[Collection("Motion")]
public class SplitButtonTests
{
    static OndaSplitButton Make()
    {
        var b = new OndaSplitButton { Text = "Kaydet", Icon = "", Width = 160 };
        b.AddItem("Kaydet ve kapat", "");
        b.AddItem("Kaydet ve yeni");
        b.AddSeparator();
        b.AddItem("Taslak olarak kaydet");
        return b;
    }

    [Fact]
    public void Ok_ve_ana_bolum_butonu_ikiye_boler()
    {
        using var b = Make();
        Assert.Equal(b.Width, b.MainRect.Width + b.ArrowRect.Width);
        Assert.Equal(b.MainRect.Right, b.ArrowRect.X);
        Assert.True(b.InArrow(new Point(b.Width - 5, b.Height / 2)));
        Assert.False(b.InArrow(new Point(5, b.Height / 2)));
    }

    [Fact]
    public void Ana_bolume_basinca_ButtonClick_ve_Click_gelir()
    {
        using var b = Make();
        int btn = 0, click = 0;
        b.ButtonClick += (_, _) => btn++;
        b.Click += (_, _) => click++;
        b.PerformClick();
        Assert.Equal(1, btn);
        Assert.Equal(1, click);
    }

    [Fact]
    public void Menu_ogesi_secilince_ItemClick_gelir_RememberLast_kapaliyken_dugme_degismez()
    {
        using var b = Make();
        OndaContextMenuItem? got = null;
        b.ItemClick += (_, e) => got = e.Item;
        b.ItemChosen(b.Items[1]);
        Assert.Same(b.Items[1], got);
        Assert.Equal("Kaydet", b.Text);
        Assert.Null(b.LastItem);
    }

    [Fact]
    public void RememberLast_ana_eylemi_son_secilen_yapar()
    {
        using var b = Make();
        b.RememberLast = true;
        b.ItemChosen(b.Items[0]);
        Assert.Equal("Kaydet ve kapat", b.Text);
        Assert.Equal("", b.Icon);
        Assert.True(b.Items[0].Checked);
        Assert.False(b.Items[1].Checked);
        Assert.Same(b.Items[0], b.LastItem);
    }

    [Fact]
    public void RememberLast_ana_bolum_hatirlanan_ogeyi_calistirir_ButtonClick_gelmez()
    {
        using var b = Make();
        b.RememberLast = true;
        int itemClicks = 0, btn = 0, own = 0;
        b.Items[1].Click += (_, _) => own++;
        b.ItemClick += (_, e) => { if (e.Item == b.Items[1]) itemClicks++; };
        b.ButtonClick += (_, _) => btn++;
        b.ItemChosen(b.Items[1]);
        Assert.Equal(1, itemClicks);
        b.OnClickForTest();
        Assert.Equal(2, itemClicks);
        Assert.Equal(1, own);
        Assert.Equal(0, btn);
    }

    [Fact]
    public void ResetLast_ozgun_metin_ve_ikona_doner()
    {
        using var b = Make();
        b.RememberLast = true;
        b.ItemChosen(b.Items[0]);
        b.ResetLast();
        Assert.Equal("Kaydet", b.Text);
        Assert.Equal("", b.Icon);
        Assert.Null(b.LastItem);
        Assert.False(b.Items[0].Checked);
    }

    [Fact]
    public void RememberLast_kapatilinca_ozgun_hale_doner()
    {
        using var b = Make();
        b.RememberLast = true;
        b.ItemChosen(b.Items[3]);
        b.RememberLast = false;
        Assert.Equal("Kaydet", b.Text);
    }

    [Fact]
    public void Menu_bos_ya_da_dugme_mesgulken_acilmaz()
    {
        using var empty = new OndaSplitButton { Text = "X" };
        empty.ShowMenu();
        Assert.False(empty.IsMenuOpen);
        using var busy = Make();
        busy.Busy = true;
        busy.ShowMenu();
        Assert.False(busy.IsMenuOpen);
    }

    [Fact]
    public void Ok_ipucu_ve_dil_metni()
    {
        using var b = Make();
        Assert.Equal(OndaStrings.Current.SplitButtonMore, b.MoreText);
        b.MoreText = "Daha fazla";
        Assert.Equal("Daha fazla", b.MoreText);
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            using var e = new OndaSplitButton();
            Assert.Equal("More options", e.MoreText);
        }
        finally { OndaStrings.Current = old; }
    }
}
