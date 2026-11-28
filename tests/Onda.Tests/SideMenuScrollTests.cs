using Xunit;

namespace Onda.Tests;

/// <summary>Yan menünün kaydırma mantığı: sınırlar, EnsureVisible, isabet testi. Çizim test edilmez.</summary>
public class SideMenuScrollTests
{
    static OndaSideMenu Make(int items, int height = 300)
    {
        var m = new OndaSideMenu { UserName = "Ayşe Yılmaz", Dock = DockStyle.None };
        m.Items.Add(OndaMenuItem.Header("Genel"));
        for (int i = 0; i < items; i++) m.Items.Add(new OndaMenuItem("Öğe " + i, ""));
        m.Size = new Size(256, height);
        return m;
    }

    static List<int> VisibleHits(OndaSideMenu m)
    {
        var hits = new List<int>();
        for (int y = 0; y < m.Height; y++)
        {
            int i = m.HitTestItem(new Point(30, y));
            if (i >= 0 && !hits.Contains(i)) hits.Add(i);
        }
        return hits;
    }

    [Fact]
    public void FewItems_NoScroll()
    {
        var m = Make(2, 600);
        Assert.Equal(0, m.MaxScroll);
        m.ScrollTo(500, smooth: false);
        Assert.Equal(0f, m.ScrollOffset);
    }

    [Fact]
    public void ManyItems_ScrollIsClamped()
    {
        var m = Make(30);
        Assert.True(m.MaxScroll > 0);
        m.ScrollTo(100000, smooth: false);
        Assert.Equal((float)m.MaxScroll, m.ScrollOffset);
        m.ScrollTo(-50, smooth: false);
        Assert.Equal(0f, m.ScrollOffset);
    }

    [Fact]
    public void EnsureVisible_LastItem_ScrollsDown_AndFirstScrollsBack()
    {
        var m = Make(30);
        int last = m.Items.Count - 1;
        Assert.DoesNotContain(last, VisibleHits(m));
        m.EnsureVisible(m.Items[last], smooth: false);
        Assert.True(m.ScrollOffset > 0);
        Assert.Contains(last, VisibleHits(m));

        m.EnsureVisible(m.Items[1], smooth: false);
        Assert.Equal(0f, m.ScrollOffset);   // ilk öğenin üstündeki başlık da görünür
        Assert.Contains(1, VisibleHits(m));
    }

    [Fact]
    public void HitTest_RespectsViewportAndScroll()
    {
        var m = Make(30);
        Assert.Equal(-1, m.HitTestItem(new Point(30, 5)));              // marka bölümü
        Assert.Equal(-1, m.HitTestItem(new Point(30, m.Height - 5)));   // kullanıcı bölümü

        var before = VisibleHits(m);
        m.ScrollTo(m.MaxScroll / 2f, smooth: false);
        var after = VisibleHits(m);
        Assert.NotEmpty(after);
        Assert.True(after[0] > before[0]);
        Assert.DoesNotContain(before[0], after);
    }

    [Fact]
    public void HitTest_HeaderRowIsNotAnItem()
    {
        var m = Make(3, 600);
        Assert.DoesNotContain(0, VisibleHits(m));
    }

    [Fact]
    public void Resize_ReclampsScroll()
    {
        var m = Make(30);
        m.ScrollTo(100000, smooth: false);
        m.Height = 2000;
        Assert.Equal(0, m.MaxScroll);
        Assert.Equal(0f, m.TargetScroll);
    }
}
