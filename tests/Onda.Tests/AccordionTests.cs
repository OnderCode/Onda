using Xunit;

namespace Onda.Tests;

/// <summary>OndaAccordion ve OndaTimeline mantığı (çizim ve fare olayı yok).</summary>
public class AccordionTests
{
    static OndaAccordion MakeAcc(int n = 4, bool firstOpen = false)
    {
        var a = new OndaAccordion { Size = new Size(500, 600) };
        for (int i = 0; i < n; i++)
        {
            var c = new Panel { Height = 100 };
            a.Sections.Add(new OndaAccordionSection("Bölüm " + (i + 1), c, expanded: firstOpen && i == 0) { Subtitle = "alt " + (i + 1) });
        }
        return a;
    }

    static string Order(OndaAccordion a) => string.Join(",", a.Sections.Select(s => s.Title.Replace("Bölüm ", "")));

    [Fact]
    public void Ilk_acik_bolumun_icerigi_gorunur_digerleri_gizli()
    {
        var a = MakeAcc(3, firstOpen: true);
        Assert.True(a.Sections[0].Expanded);
        Assert.True(a.Sections[0].Content!.Parent!.Visible);
        Assert.False(a.Sections[1].Content!.Parent!.Visible);
        Assert.Equal(3, a.Controls.Count);
    }

    [Fact]
    public void Expanded_atamak_olay_tetikler_ve_icerigi_gosterir()
    {
        var a = MakeAcc();
        var seen = new List<string>();
        a.SectionExpandedChanged += (_, e) => seen.Add(e.Section.Title + ":" + e.Section.Expanded);
        a.Sections[1].Expanded = true;
        a.Sections[1].Expanded = true; // aynı değer: olay yok
        a.Toggle(1);
        Assert.Equal(new[] { "Bölüm 2:True", "Bölüm 2:False" }, seen);
        Assert.False(a.Sections[1].Content!.Parent!.Visible);
    }

    [Fact]
    public void Icerik_bolum_genisligine_gore_yerlesir()
    {
        var a = MakeAcc(2, firstOpen: true);
        var c = a.Sections[0].Content!;
        Assert.True(c.Width > 300 && c.Width < a.Width);
        Assert.Equal(100, c.Height);
        a.Width = 800;
        Assert.True(a.Sections[0].Content!.Width > 600);
    }

    [Fact]
    public void SingleExpand_digerlerini_kapatir()
    {
        var a = MakeAcc(3);
        a.SingleExpand = true;
        a.Sections[0].Expanded = true;
        a.Sections[2].Expanded = true;
        Assert.False(a.Sections[0].Expanded);
        Assert.True(a.Sections[2].Expanded);
        Assert.Equal(1, a.Sections.Count(s => s.Expanded));
    }

    [Fact]
    public void SingleExpand_acilinca_fazla_acik_bolumleri_kapatir_ilki_kalir()
    {
        var a = MakeAcc(3);
        a.ExpandAll();
        Assert.Equal(3, a.Sections.Count(s => s.Expanded));
        a.SingleExpand = true;
        Assert.True(a.Sections[0].Expanded);
        Assert.False(a.Sections[1].Expanded);
        Assert.False(a.Sections[2].Expanded);
    }

    [Fact]
    public void ExpandAll_CollapseAll()
    {
        var a = MakeAcc(3);
        a.ExpandAll();
        Assert.All(a.Sections, s => Assert.True(s.Expanded));
        a.CollapseAll();
        Assert.All(a.Sections, s => Assert.False(s.Expanded));
    }

    [Fact]
    public void Single_modda_ExpandAll_yalniz_ilkini_acar()
    {
        var a = MakeAcc(3);
        a.SingleExpand = true;
        a.ExpandAll();
        Assert.Equal(1, a.Sections.Count(s => s.Expanded));
    }

    [Fact]
    public void Bolum_cikarinca_icerik_ve_panel_ayrilir()
    {
        var a = MakeAcc(2, firstOpen: true);
        var s = a.Sections[0];
        var content = s.Content!;
        a.Sections.Remove(s);
        Assert.Single(a.Sections);
        Assert.Single(a.Controls);
        Assert.Null(content.Parent);
        Assert.Null(s.Owner);
    }

    [Fact]
    public void MoveSection_sirayi_degistirir_olay_tetikler_odak_bolumu_izler()
    {
        var a = MakeAcc();
        OndaAccordionReorderedEventArgs? ev = null;
        a.SectionsReordered += (_, e) => ev = e;
        a.FocusedIndex = 0;
        Assert.True(a.MoveSection(0, 2));
        Assert.Equal("2,3,1,4", Order(a));
        Assert.Equal(2, a.FocusedIndex);
        Assert.NotNull(ev);
        Assert.Equal(0, ev!.OldIndex);
        Assert.Equal(2, ev.NewIndex);
        Assert.Equal("Bölüm 1", ev.Section.Title);
        Assert.False(a.MoveSection(1, 1));
        Assert.False(a.MoveSection(9, 0));
    }

    [Fact]
    public void MoveFocused_klavye_ile_tasir()
    {
        var a = MakeAcc();
        a.FocusedIndex = 1;
        Assert.True(a.MoveFocused(1));
        Assert.Equal("1,3,2,4", Order(a));
        Assert.Equal(2, a.FocusedIndex);
        a.FocusedIndex = 3;
        Assert.False(a.MoveFocused(1)); // uçta
        a.AllowReorder = false;
        Assert.False(a.MoveFocused(-1));
    }

    [Fact]
    public void DropIndexFor_ve_SlotOrder_saf_hesap()
    {
        var centers = new[] { 25f, 85f, 145f, 205f };
        Assert.Equal(2, OndaAccordion.DropIndexFor(centers, 0, 160f)); // 85 ve 145'i geçti
        Assert.Equal(0, OndaAccordion.DropIndexFor(centers, 3, -50f));
        Assert.Equal(3, OndaAccordion.DropIndexFor(centers, 0, 999f));
        Assert.Equal(new[] { 2, 0, 1, 3 }, OndaAccordion.SlotOrder(4, 0, 2));
        Assert.Equal(new[] { 1, 2, 3, 0 }, OndaAccordion.SlotOrder(4, 3, 0));
        Assert.Equal(new[] { 0, 1, 2, 3 }, OndaAccordion.SlotOrder(4, 2, 2));
    }

    [Fact]
    public void Surukleme_birakinca_tasir_Esc_ile_iptal_eder()
    {
        var a = MakeAcc();
        Assert.True(a.DragBegin(0, 20f));
        Assert.True(a.IsDragging);
        a.DragMove(20f + 3 * 60f + 30f); // 4. sıranın üstüne
        Assert.Equal(3, a.DragDropIndex);
        a.DragEnd(true);
        Assert.False(a.IsDragging);
        Assert.Equal("2,3,4,1", Order(a));

        Assert.True(a.DragBegin(1, 80f));
        a.DragMove(400f);
        a.DragEnd(false);
        Assert.Equal("2,3,4,1", Order(a));
    }

    [Fact]
    public void Surukleme_bolumleri_katlar_birakinca_acik_olanlar_geri_acilir()
    {
        var a = MakeAcc(3, firstOpen: true);
        Assert.True(a.Sections[0].Content!.Parent!.Visible);
        Assert.True(a.DragBegin(1, 90f));
        Assert.False(a.Sections[0].Content!.Parent!.Visible); // sürüklerken hepsi katlı
        Assert.True(a.Sections[0].Expanded);                  // ama durumları korunur
        a.DragEnd(false);
        Assert.True(a.Sections[0].Content!.Parent!.Visible);
    }

    [Fact]
    public void AllowReorder_kapaliyken_surukleme_baslamaz_ve_tek_bolumde_baslamaz()
    {
        var a = MakeAcc();
        a.AllowReorder = false;
        Assert.False(a.DragBegin(0, 10f));
        a.AllowReorder = true;
        var one = MakeAcc(1);
        Assert.False(one.DragBegin(0, 10f));
    }

    [Fact]
    public void FocusedIndex_sinirlanir_ve_bolum_yokken_eksi_bir()
    {
        var a = new OndaAccordion { Size = new Size(300, 300) };
        Assert.Equal(-1, a.FocusedIndex);
        a.Sections.Add(new OndaAccordionSection("A"));
        a.Sections.Add(new OndaAccordionSection("B"));
        a.FocusedIndex = 9;
        Assert.Equal(1, a.FocusedIndex);
        a.FocusedIndex = -4;
        Assert.Equal(0, a.FocusedIndex);
    }

    [Fact]
    public void ContentHeight_verilince_yukseklik_ondan_gelir()
    {
        var a = new OndaAccordion { Size = new Size(500, 600) };
        var c = new Panel { Height = 40 };
        a.Sections.Add(new OndaAccordionSection("A", c, expanded: true) { ContentHeight = 130 });
        Assert.Equal(130, c.Height);
    }

    [Fact]
    public void Erisilebilirlik_bolumler_cocuk_olarak_acik_kapali_durumu_verir()
    {
        var a = MakeAcc(3, firstOpen: true);
        var acc = a.AccessibilityObject;
        Assert.Equal(AccessibleRole.List, acc.Role);
        Assert.Equal(3, acc.GetChildCount());
        var first = acc.GetChild(0)!;
        Assert.Equal(AccessibleRole.OutlineItem, first.Role);
        Assert.True((first.State & AccessibleStates.Expanded) != 0);
        Assert.True((acc.GetChild(1)!.State & AccessibleStates.Collapsed) != 0);
        Assert.Contains("Bölüm 1", first.Name);
        first.DoDefaultAction();
        Assert.False(a.Sections[0].Expanded);
        Assert.Equal("Aç", acc.GetChild(0)!.DefaultAction);
    }

    // ---------------- Timeline ----------------

    static readonly DateTime Now = new(2026, 11, 28, 15, 0, 0);

    static OndaTimeline MakeTl(params OndaTimelineItem[] items)
    {
        var t = new OndaTimeline { Size = new Size(420, 400), Now = Now };
        t.Items.AddRange(items);
        return t;
    }

    [Theory]
    [InlineData(0, "şimdi")]
    [InlineData(45, "şimdi")]
    [InlineData(3 * 60, "3 dk önce")]
    [InlineData(59 * 60, "59 dk önce")]
    [InlineData(2 * 3600 + 120, "2 sa önce")]
    public void FormatRelative_son_saatler(int secondsAgo, string expected)
        => Assert.Equal(expected, OndaTimeline.FormatRelative(Now.AddSeconds(-secondsAgo), Now));

    [Fact]
    public void FormatRelative_gun_ve_tarih()
    {
        Assert.Equal("bugün 08:15", OndaTimeline.FormatRelative(new DateTime(2026, 11, 28, 8, 15, 0), Now));
        Assert.Equal("dün 14:20", OndaTimeline.FormatRelative(new DateTime(2026, 11, 27, 14, 20, 0), Now));
        Assert.Equal("Salı 09:05", OndaTimeline.FormatRelative(new DateTime(2026, 11, 24, 9, 5, 0), Now));
        Assert.Equal("12 Kasım 14:20", OndaTimeline.FormatRelative(new DateTime(2026, 11, 12, 14, 20, 0), Now));
        Assert.Equal("3 Mart 2025 10:00", OndaTimeline.FormatRelative(new DateTime(2025, 3, 3, 10, 0, 0), Now));
        Assert.Equal("şimdi", OndaTimeline.FormatRelative(Now.AddSeconds(20), Now)); // saat farkı payı
    }

    [Fact]
    public void FormatDay_bugun_dun_ve_tarih()
    {
        Assert.Equal("Bugün", OndaTimeline.FormatDay(Now.Date, Now));
        Assert.Equal("Dün", OndaTimeline.FormatDay(Now.Date.AddDays(-1), Now));
        Assert.Equal("12 Kasım", OndaTimeline.FormatDay(new DateTime(2026, 11, 12), Now));
        Assert.Equal("5 Ocak 2025", OndaTimeline.FormatDay(new DateTime(2025, 1, 5), Now));
        Assert.Equal("Today", OndaTimeline.FormatDay(Now.Date, Now, "Today"));
    }

    [Fact]
    public void Gun_basliklari_gruplanir_en_yeni_ustte()
    {
        var t = MakeTl(
            new OndaTimelineItem(new DateTime(2026, 11, 12, 10, 0, 0), "Eski"),
            new OndaTimelineItem(Now.AddMinutes(-3), "Yeni"),
            new OndaTimelineItem(new DateTime(2026, 11, 27, 11, 0, 0), "Dünkü"),
            new OndaTimelineItem(Now.AddHours(-1), "Bir saat önce"));
        Assert.Equal(3, t.HeaderCount);
        Assert.Equal(7, t.RowCount); // 3 başlık + 4 öğe
        Assert.Equal("Bugün", t.HeaderTextAt(0));
        Assert.Equal("Dün", t.HeaderTextAt(3));
        Assert.Equal("12 Kasım", t.HeaderTextAt(5));
        var acc = t.AccessibilityObject;
        Assert.Equal(4, acc.GetChildCount());
        Assert.StartsWith("Yeni", acc.GetChild(0)!.Name);
        Assert.StartsWith("Bir saat önce", acc.GetChild(1)!.Name);
        Assert.StartsWith("Eski", acc.GetChild(3)!.Name);
    }

    [Fact]
    public void NewestFirst_false_eskiden_yeniye_siralar()
    {
        var t = MakeTl(new OndaTimelineItem(Now.AddHours(-5), "A"), new OndaTimelineItem(Now.AddHours(-1), "B"));
        t.NewestFirst = false;
        Assert.StartsWith("A", t.AccessibilityObject.GetChild(0)!.Name);
    }

    [Fact]
    public void Ayni_gun_tek_baslik()
    {
        var t = MakeTl(new OndaTimelineItem(Now.AddMinutes(-5), "A"), new OndaTimelineItem(Now.AddMinutes(-50), "B"), new OndaTimelineItem(Now.AddHours(-2), "C"));
        Assert.Equal(1, t.HeaderCount);
    }

    [Fact]
    public void Uzun_aciklama_devami_ile_acilir_icerik_yuksekligi_artar()
    {
        string desc = string.Join(" ", Enumerable.Repeat("Vade koşulları gözden geçirildi ve tutar doğrulandı.", 14));
        var item = new OndaTimelineItem(Now.AddMinutes(-9), "Onaylandı", desc);
        var t = MakeTl(item, new OndaTimelineItem(Now.AddHours(-1), "Kısa", "tek satır"));
        int h0 = t.ContentHeight;
        Assert.False(t.IsExpanded(item));
        t.ToggleExpanded(item);
        Assert.True(t.IsExpanded(item));
        Assert.True(t.ContentHeight > h0);
        t.ToggleExpanded(item);
        Assert.Equal(h0, t.ContentHeight);
    }

    [Fact]
    public void Kisa_aciklamada_devami_yok_toggle_yuksekligi_degistirmez()
    {
        var item = new OndaTimelineItem(Now.AddMinutes(-9), "Kısa", "bir satır");
        var t = MakeTl(item);
        int h0 = t.ContentHeight;
        t.ToggleExpanded(item);
        Assert.Equal(h0, t.ContentHeight);
    }

    [Fact]
    public void MaxDescriptionLines_degisince_yukseklik_degisir()
    {
        string desc = string.Join(" ", Enumerable.Repeat("Satır içeriği uzun bir açıklama metni örneği.", 12));
        var t = MakeTl(new OndaTimelineItem(Now.AddMinutes(-9), "X", desc));
        int h3 = t.ContentHeight;
        t.MaxDescriptionLines = 1;
        Assert.True(t.ContentHeight < h3);
    }

    [Fact]
    public void Sanal_cizim_binlerce_kayitta_yalniz_gorunen_satirlari_dolasir()
    {
        var items = Enumerable.Range(0, 5000).Select(i => new OndaTimelineItem(Now.AddMinutes(-i * 31), "Kayıt " + i, i % 3 == 0 ? "açıklama" : "")).ToArray();
        var t = MakeTl(items);
        Assert.True(t.RowCount >= 5000);
        Assert.True(t.ContentHeight > 100000);
        Assert.InRange(t.VisibleRowCount, 3, 20);
        t.ScrollTo(items[2500]);
        Assert.True(t.ScrollOffset > 50000);
        Assert.InRange(t.VisibleRowCount, 3, 20);
    }

    [Fact]
    public void Kaydirma_sinirlanir()
    {
        var items = Enumerable.Range(0, 200).Select(i => new OndaTimelineItem(Now.AddMinutes(-i * 40), "K" + i)).ToArray();
        var t = MakeTl(items);
        t.ScrollToTop();
        Assert.Equal(0, t.ScrollOffset);
        t.ScrollTo(items[199]);
        Assert.True(t.ScrollOffset <= t.ContentHeight - t.Height);
        t.ScrollToTop();
        Assert.Equal(0, t.ScrollOffset);
    }

    [Fact]
    public void Ekleme_cikarma_temizleme_akisi_gunceller()
    {
        var t = MakeTl(new OndaTimelineItem(Now.AddMinutes(-3), "A"));
        Assert.Equal(1, t.AccessibilityObject.GetChildCount());
        var b = new OndaTimelineItem(Now.AddMinutes(-1), "B");
        t.Items.Add(b);
        Assert.Equal(2, t.AccessibilityObject.GetChildCount());
        Assert.StartsWith("B", t.AccessibilityObject.GetChild(0)!.Name);
        t.Items.Remove(b);
        Assert.Equal(1, t.AccessibilityObject.GetChildCount());
        t.Items.Clear();
        Assert.Equal(0, t.AccessibilityObject.GetChildCount());
        Assert.Equal(0, t.RowCount);
        Assert.Equal(0, t.ScrollOffset);
    }

    [Fact]
    public void Oge_ozelligi_degisince_akis_yeniden_siralanir()
    {
        var a = new OndaTimelineItem(Now.AddMinutes(-3), "A");
        var b = new OndaTimelineItem(Now.AddMinutes(-9), "B");
        var t = MakeTl(a, b);
        Assert.StartsWith("A", t.AccessibilityObject.GetChild(0)!.Name);
        b.Time = Now.AddMinutes(-1);
        Assert.StartsWith("B", t.AccessibilityObject.GetChild(0)!.Name);
    }

    [Fact]
    public void ShowUser_kapaliyken_satir_alçalır()
    {
        var t = MakeTl(new OndaTimelineItem(Now.AddMinutes(-3), "A", "", OndaTimelineKind.Info, "Ayşe Kaya"));
        int h = t.ContentHeight;
        t.ShowUser = false;
        Assert.True(t.ContentHeight < h);
    }

    [Fact]
    public void Erisilebilirlik_liste_ve_ogeler()
    {
        var t = MakeTl(new OndaTimelineItem(Now.AddMinutes(-3), "Ödeme alındı", "Havale ile", OndaTimelineKind.Success, "Banka"));
        var acc = t.AccessibilityObject;
        Assert.Equal(AccessibleRole.List, acc.Role);
        var c = acc.GetChild(0)!;
        Assert.Equal(AccessibleRole.ListItem, c.Role);
        Assert.Contains("Ödeme alındı", c.Name);
        Assert.Contains("3 dk önce", c.Name);
        Assert.Contains("Banka", c.Name);
        Assert.Equal("Havale ile", c.Value);
    }

    [Fact]
    public void Tikla_olay_ve_ItemClick_tip_kontrolu()
    {
        var item = new OndaTimelineItem(Now.AddMinutes(-3), "A") { Tag = 42 };
        var e = new OndaTimelineItemEventArgs(item);
        Assert.Same(item, e.Item);
        Assert.Equal(42, item.Tag);
    }
}
