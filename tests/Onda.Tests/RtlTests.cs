using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>Sağdan sola (RTL): yansıtma hesapları, metin hizası, miras, grid isabeti, form başlığı.</summary>
[Collection("Motion")]
public class RtlTests
{
    sealed class Probe : OndaControl
    {
        public bool Rtl => IsRtl;
        public Rectangle M(Rectangle r) => Mirror(r);
        public int MX(int x) => MirrorX(x);
        public int MX(int x, int w) => MirrorX(x, w);
        public Rectangle Flow(Rectangle r) => RtlRect(r);
    }

    [Fact]
    public void Mirror_Rectangle_FlipsAroundClientWidth()
    {
        var p = new Probe { Size = new Size(100, 40), RightToLeft = RightToLeft.Yes };
        Assert.True(p.Rtl);
        Assert.Equal(new Rectangle(60, 5, 30, 20), p.M(new Rectangle(10, 5, 30, 20)));
        Assert.Equal(new Rectangle(0, 0, 100, 40), p.M(new Rectangle(0, 0, 100, 40)));
        // iki kez yansıtmak aynı yere döner
        var r = new Rectangle(7, 3, 22, 9);
        Assert.Equal(r, p.M(p.M(r)));
        Assert.Equal(60, p.MX(10, 30));
        Assert.Equal(99, p.MX(0));
        Assert.Equal(0, p.MX(99));
    }

    [Fact]
    public void RtlRect_OnlyMirrorsWhenRtl()
    {
        var p = new Probe { Size = new Size(100, 40) };
        var r = new Rectangle(10, 5, 30, 20);
        Assert.False(p.Rtl);
        Assert.Equal(r, p.Flow(r));
        p.RightToLeft = RightToLeft.Yes;
        Assert.Equal(new Rectangle(60, 5, 30, 20), p.Flow(r));
    }

    [Fact]
    public void RightToLeft_IsInheritedFromParent()
    {
        var panel = new OndaPanel { RightToLeft = RightToLeft.Yes };
        var p = new Probe();
        panel.Controls.Add(p);
        Assert.True(p.Rtl);
        panel.RightToLeft = RightToLeft.No;
        Assert.False(p.Rtl);
    }

    [Fact]
    public void Gfx_FlipAlign_SwapsLeftAndRight_KeepsCenter()
    {
        var left = Gfx.Left;
        var right = (Gfx.Left & ~TextFormatFlags.Left) | TextFormatFlags.Right;
        Assert.NotEqual(0, (int)(Gfx.FlipAlign(left) & TextFormatFlags.Right));
        Assert.Equal(0, (int)(Gfx.FlipAlign(right) & TextFormatFlags.Right));
        Assert.Equal(Gfx.Center, Gfx.FlipAlign(Gfx.Center));
        Assert.Equal(left, Gfx.FlipAlign(Gfx.FlipAlign(left)));
        Assert.NotEqual(0, (int)(Gfx.Rtl(left) & TextFormatFlags.RightToLeft));
        Assert.Equal(0, (int)(Gfx.Rtl(Gfx.Center) & TextFormatFlags.Right));
        Assert.NotEqual(0, (int)(Gfx.Rtl(Gfx.Center) & TextFormatFlags.RightToLeft));
    }

    [Fact]
    public void Gfx_MirrorHelpers()
    {
        Assert.Equal(new Rectangle(70, 2, 30, 8), Gfx.Mirror(new Rectangle(0, 2, 30, 8), 100));
        Assert.Equal(70, Gfx.MirrorX(0, 30, 100));
    }

    [Fact]
    public void TextBox_InnerInput_FollowsRightToLeft()
    {
        var panel = new OndaPanel { RightToLeft = RightToLeft.Yes };
        var tb = new OndaTextBox { Label = "الاسم", Width = 300, Icon = "" };
        panel.Controls.Add(tb);
        var input = (TextBox)typeof(OndaInputBase).GetField("Input", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tb)!;
        Assert.Equal(RightToLeft.Yes, input.RightToLeft);
        // ikon sağda olduğu için iç kutu ikonun soluna yaslanır: sağ kenardan ikon payı kadar içeride biter
        Assert.True(input.Right < tb.Width - 20, $"iç kutu sağ kenarı {input.Right}, kontrol genişliği {tb.Width}");
        Assert.True(input.Left < tb.Width / 2);
        panel.RightToLeft = RightToLeft.No;
        Assert.Equal(RightToLeft.No, input.RightToLeft);
        Assert.True(input.Left > 20, "soldan sağa: ikon solda, kutu ikonun sağında");
    }

    [Fact]
    public void Grid_FirstColumn_IsHitAtTheRightEdge_WhenRtl()
    {
        var g = new OndaGrid { ShowFooter = false, RightToLeft = RightToLeft.Yes };
        OndaGridColumn a, b, c;
        g.Columns.Add(a = new OndaGridColumn("Ad", "Ad", 100));
        g.Columns.Add(b = new OndaGridColumn("Sehir", "Şehir", 100));
        g.Columns.Add(c = new OndaGridColumn("Stok", "Stok", 100));
        g.DataSource = new List<Row> { new() { Ad = "x", Sehir = "y", Stok = 1 } };
        g.SetBounds(0, 0, 400, 300);

        Assert.Same(a, g.ColumnAtScreen(395));   // sağ kenar = ilk kolon
        Assert.Same(a, g.ColumnAtScreen(310));
        Assert.Same(b, g.ColumnAtScreen(250));
        Assert.Same(c, g.ColumnAtScreen(150));
        Assert.Null(g.ColumnAtScreen(5));    // toplam 300 px: sol taraf boş

        g.RightToLeft = RightToLeft.No;
        Assert.Same(a, g.ColumnAtScreen(5));
    }

    [Fact]
    public void Grid_MouseMove_OnRightEdgeHeader_HoversFirstColumn()
    {
        var g = new OndaGrid { ShowFooter = false, RightToLeft = RightToLeft.Yes };
        g.Columns.Add(new OndaGridColumn("Ad", "Ad", 100));
        g.Columns.Add(new OndaGridColumn("Sehir", "Şehir", 100));
        g.DataSource = new List<Row> { new() { Ad = "x", Sehir = "y", Stok = 1 } };
        g.SetBounds(0, 0, 400, 300);
        var move = typeof(OndaGrid).GetMethod("OnMouseMove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var hover = typeof(OndaGrid).GetField("_hoverHeader", BindingFlags.Instance | BindingFlags.NonPublic)!;
        move.Invoke(g, [new MouseEventArgs(MouseButtons.None, 0, 380, 10, 0)]);
        Assert.Equal(0, (int)hover.GetValue(g)!);
        move.Invoke(g, [new MouseEventArgs(MouseButtons.None, 0, 280, 10, 0)]);
        Assert.Equal(1, (int)hover.GetValue(g)!);
    }

    [Fact]
    public void Form_CaptionButtons_AreOnTheLeft_WhenRtl()
    {
        var f = new OndaForm { RightToLeft = RightToLeft.Yes };
        var buttons = (System.Collections.IEnumerable)typeof(OndaForm).GetMethod("Buttons", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(f, null)!;
        foreach (var item in buttons)
        {
            var r = (Rectangle)item.GetType().GetField("Item2")!.GetValue(item)!;
            Assert.True(r.Right <= f.Width / 2, $"düğme {r} pencerenin solunda olmalı");
        }
        // kapat düğmesi (id 0) en solda
        var first = buttons.Cast<object>().First();
        Assert.Equal(0, (int)first.GetType().GetField("Item1")!.GetValue(first)!);
        Assert.Equal(0, ((Rectangle)first.GetType().GetField("Item2")!.GetValue(first)!).X);

        f.RightToLeft = RightToLeft.No;
        buttons = (System.Collections.IEnumerable)typeof(OndaForm).GetMethod("Buttons", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(f, null)!;
        first = buttons.Cast<object>().First();
        Assert.True(((Rectangle)first.GetType().GetField("Item2")!.GetValue(first)!).Right == f.Width);
    }

    [Fact]
    public void Tabs_MouseMove_HoversFirstTabAtTheRight_WhenRtl()
    {
        var t = new OndaTabs { Size = new Size(400, 200), RightToLeft = RightToLeft.Yes };
        for (int i = 0; i < 3; i++) t.TabPages.Add(new OndaTabPage("Sekme " + (i + 1)));
        var move = typeof(OndaTabs).GetMethod("OnMouseMove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var hover = typeof(OndaTabs).GetField("_hover", BindingFlags.Instance | BindingFlags.NonPublic)!;
        move.Invoke(t, [new MouseEventArgs(MouseButtons.None, 0, 390, 10, 0)]);
        Assert.Equal(0, (int)hover.GetValue(t)!);
    }

    [Fact]
    public void Toolbar_FirstButton_IsAtTheRight_WhenRtl()
    {
        var tb = new OndaToolbar { Width = 400, RightToLeft = RightToLeft.Yes };
        tb.AddButton("Birinci");
        tb.AddButton("İkinci");
        var slots = (System.Collections.IList)typeof(OndaToolbar).GetMethod("Slots", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(tb, null)!;
        var r0 = (Rectangle)slots[0]!.GetType().GetField("Rect")!.GetValue(slots[0])!;
        var r1 = (Rectangle)slots[1]!.GetType().GetField("Rect")!.GetValue(slots[1])!;
        Assert.True(r0.X > r1.X, "ilk düğme sağda");
        Assert.True(r0.Right > tb.Width - 20);
    }

    [Fact]
    public void Switch_And_CheckBox_PaintWithoutThrowing_InRtl()
    {
        var panel = new OndaPanel { RightToLeft = RightToLeft.Yes, Size = new Size(300, 120) };
        panel.Controls.Add(new OndaSwitch { Text = "تشغيل", Checked = true, Location = new Point(10, 10) });
        panel.Controls.Add(new OndaCheckBox { Text = "موافق", Checked = true, Location = new Point(10, 40) });
        panel.Controls.Add(new OndaButton { Text = "حفظ", Location = new Point(10, 70) });
        using var bmp = new Bitmap(300, 120);
        panel.DrawToBitmap(bmp, new Rectangle(0, 0, 300, 120));
    }

    sealed class Row
    {
        public string Ad { get; set; } = "";
        public string Sehir { get; set; } = "";
        public int Stok { get; set; }
    }
}
