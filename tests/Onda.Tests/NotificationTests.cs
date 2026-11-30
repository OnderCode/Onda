using Xunit;

namespace Onda.Tests;

/// <summary>Bildirim merkezi: veri akışı, gruplama, rozet, göreli zaman, panel yerleşimi ve sanal çizim (görüntü test edilmez).</summary>
[Collection("Motion")]
public class NotificationTests
{
    static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0);

    static OndaNotification N(string title, DateTime? time = null, bool read = false, OndaMessageKind kind = OndaMessageKind.Info)
        => new(title, "", kind, time ?? Now) { IsRead = read };

    static OndaNotificationCenter Make(params OndaNotification[] items)
    {
        var c = new OndaNotificationCenter { Now = Now };
        foreach (var n in items) c.Add(n);
        return c;
    }

    // ---- Veri ----

    [Fact]
    public void UnreadCount_okunmamislari_sayar()
    {
        var c = Make(N("a"), N("b", read: true), N("c"));
        Assert.Equal(2, c.UnreadCount);
    }

    [Fact]
    public void MarkRead_tek_bildirimi_okunur_yapar_ve_geri_alir()
    {
        var a = N("a");
        var c = Make(a, N("b"));
        c.MarkRead(a);
        Assert.True(a.IsRead);
        Assert.Equal(1, c.UnreadCount);
        c.MarkRead(a, false);
        Assert.Equal(2, c.UnreadCount);
    }

    [Fact]
    public void MarkAllRead_hepsini_okur_ve_tek_Changed_uretir()
    {
        var c = Make(N("a"), N("b"), N("c"));
        int changed = 0;
        c.Changed += (_, _) => changed++;
        c.MarkAllRead();
        Assert.Equal(0, c.UnreadCount);
        Assert.Equal(1, changed);
    }

    [Fact]
    public void MarkAllRead_degisiklik_yoksa_Changed_uretmez()
    {
        var c = Make(N("a", read: true));
        int changed = 0;
        c.Changed += (_, _) => changed++;
        c.MarkAllRead();
        Assert.Equal(0, changed);
    }

    [Fact]
    public void Add_Added_ve_Changed_olaylarini_uretir()
    {
        var c = Make();
        int added = 0, changed = 0;
        OndaNotification? last = null;
        c.Added += (_, e) => { added++; last = e.Notification; };
        c.Changed += (_, _) => changed++;
        var n = N("yeni");
        c.Add(n);
        Assert.Equal(1, added);
        Assert.Equal(1, changed);
        Assert.Same(n, last);
    }

    [Fact]
    public void Remove_ve_Clear_Changed_uretir()
    {
        var a = N("a");
        var c = Make(a, N("b"));
        int changed = 0;
        c.Changed += (_, _) => changed++;
        Assert.True(c.Remove(a));
        Assert.Single(c.Items);
        c.Clear();
        Assert.Empty(c.Items);
        Assert.Equal(2, changed);
        Assert.False(c.Remove(a));
    }

    [Fact]
    public void Bildirim_degisince_merkez_Changed_uretir()
    {
        var a = N("a");
        var c = Make(a);
        int changed = 0;
        c.Changed += (_, _) => changed++;
        a.Title = "b";
        a.Text = "metin";
        a.IsRead = true;
        a.IsRead = true; // aynı değer: olay yok
        Assert.Equal(3, changed);
    }

    [Fact]
    public void Id_varsayilan_benzersiz_ve_bos_verilirse_yenilenir()
    {
        var a = new OndaNotification();
        var b = new OndaNotification();
        Assert.False(string.IsNullOrEmpty(a.Id));
        Assert.NotEqual(a.Id, b.Id);
        a.Id = "";
        Assert.False(string.IsNullOrEmpty(a.Id));
        a.Id = "sip-42";
        Assert.Equal("sip-42", a.Id);
    }

    [Fact]
    public void Kurucu_alanlari_doldurur()
    {
        var t = new DateTime(2026, 11, 3, 9, 30, 0);
        var n = new OndaNotification("Başlık", "Metin", OndaMessageKind.Warning, t);
        Assert.Equal("Başlık", n.Title);
        Assert.Equal("Metin", n.Text);
        Assert.Equal(OndaMessageKind.Warning, n.Kind);
        Assert.Equal(t, n.Time);
        Assert.False(n.IsRead);
    }

    // ---- MaxItems ----

    [Fact]
    public void MaxItems_asilinca_en_eski_atilir()
    {
        var c = Make();
        c.MaxItems = 3;
        c.Add(N("1", Now.AddHours(-4)));
        c.Add(N("2", Now.AddHours(-3)));
        c.Add(N("3", Now.AddHours(-2)));
        c.Add(N("4", Now.AddHours(-1)));
        Assert.Equal(3, c.Items.Count);
        Assert.DoesNotContain(c.Items, n => n.Title == "1");
    }

    [Fact]
    public void MaxItems_zamani_eski_olan_yeni_eklenen_kendisi_atilir_ve_Added_gelmez()
    {
        var c = Make(N("a", Now.AddHours(-1)), N("b", Now.AddHours(-2)));
        c.MaxItems = 2;
        int added = 0;
        c.Added += (_, _) => added++;
        c.Add(N("cok eski", Now.AddDays(-30)));
        Assert.Equal(2, c.Items.Count);
        Assert.DoesNotContain(c.Items, n => n.Title == "cok eski");
        Assert.Equal(0, added);
    }

    [Fact]
    public void MaxItems_kucultulunce_listeyi_kirpar_ve_tek_Changed_uretir()
    {
        var c = Make(N("1", Now.AddHours(-5)), N("2", Now.AddHours(-4)), N("3", Now.AddHours(-3)), N("4", Now.AddHours(-2)));
        int changed = 0;
        c.Changed += (_, _) => changed++;
        c.MaxItems = 2;
        Assert.Equal(new[] { "3", "4" }, c.Items.Select(n => n.Title).OrderBy(s => s).ToArray());
        Assert.Equal(1, changed);
    }

    [Fact]
    public void MaxItems_en_az_1()
    {
        var c = Make();
        c.MaxItems = 0;
        Assert.Equal(1, c.MaxItems);
    }

    [Fact]
    public void Oldest_esitlikte_ilk_eklenen()
    {
        var a = N("a", Now); var b = N("b", Now);
        Assert.Same(a, OndaNotificationLogic.Oldest(new List<OndaNotification> { a, b }));
        Assert.Null(OndaNotificationLogic.Oldest(new List<OndaNotification>()));
    }

    // ---- Tıklama olayları ----

    [Fact]
    public void ItemClick_bildirimi_okunur_yapar_ve_olay_uretir()
    {
        var a = N("a");
        var c = Make(a);
        OndaNotification? got = null;
        c.ItemClick += (_, e) => got = e.Notification;
        c.RaiseItemClick(a);
        Assert.Same(a, got);
        Assert.True(a.IsRead);
    }

    [Fact]
    public void ActionClick_bildirimi_okunur_yapar_ve_olay_uretir()
    {
        var a = N("a");
        a.ActionText = "Onayla";
        var c = Make(a);
        OndaNotification? got = null;
        c.ActionClick += (_, e) => got = e.Notification;
        c.RaiseActionClick(a);
        Assert.Same(a, got);
        Assert.True(a.IsRead);
    }

    // ---- Gruplama ----

    [Theory]
    [InlineData(0, 0, (int)NotificationGroup.Today)]      // bugün 00:00
    [InlineData(0, 9, (int)NotificationGroup.Today)]
    [InlineData(-1, 23, (int)NotificationGroup.Yesterday)] // dün 23:59'a yakın
    [InlineData(-1, 0, (int)NotificationGroup.Yesterday)]
    [InlineData(-2, 12, (int)NotificationGroup.ThisWeek)]
    [InlineData(-6, 0, (int)NotificationGroup.ThisWeek)]
    [InlineData(-7, 23, (int)NotificationGroup.Earlier)]
    [InlineData(-40, 5, (int)NotificationGroup.Earlier)]
    [InlineData(1, 8, (int)NotificationGroup.Today)]       // gelecek
    public void GroupOf_sinirlari(int dayOffset, int hour, int expected)
    {
        var t = Now.Date.AddDays(dayOffset).AddHours(hour);
        Assert.Equal((NotificationGroup)expected, OndaNotificationLogic.GroupOf(t, Now));
    }

    [Fact]
    public void GroupOf_gece_yarisi_sinirinda_dun_sayilir()
    {
        var t = Now.Date.AddSeconds(-1);
        Assert.Equal(NotificationGroup.Yesterday, OndaNotificationLogic.GroupOf(t, Now));
    }

    [Fact]
    public void Sort_en_yeni_ustte_esitlikte_sonradan_eklenen_ustte()
    {
        var a = N("a", Now.AddHours(-3));
        var b = N("b", Now.AddHours(-1));
        var c = N("c", Now.AddHours(-1));
        var sorted = OndaNotificationLogic.Sort(new[] { a, b, c });
        Assert.Equal(new[] { "c", "b", "a" }, sorted.Select(n => n.Title).ToArray());
    }

    [Fact]
    public void BuildRows_her_gruba_baslik_ekler()
    {
        var items = OndaNotificationLogic.Sort(new[]
        {
            N("bugun1", Now.AddHours(-1)), N("bugun2", Now.AddHours(-2)),
            N("dun", Now.AddDays(-1)), N("hafta", Now.AddDays(-3)), N("eski", Now.AddDays(-20)),
        });
        var rows = OndaNotificationLogic.BuildRows(items, Now, false);
        Assert.Equal(9, rows.Count);
        Assert.Equal(new NotificationGroup?[] { NotificationGroup.Today, null, null, NotificationGroup.Yesterday, null, NotificationGroup.ThisWeek, null, NotificationGroup.Earlier, null },
            rows.Select(r => r.Group).ToArray());
    }

    [Fact]
    public void BuildRows_yalniz_okunmamis_okunmuslari_ve_bos_gruplari_eler()
    {
        var items = OndaNotificationLogic.Sort(new[]
        {
            N("a", Now.AddHours(-1), read: true), N("b", Now.AddDays(-1)), N("c", Now.AddDays(-30), read: true),
        });
        var rows = OndaNotificationLogic.BuildRows(items, Now, true);
        Assert.Equal(2, rows.Count);
        Assert.Equal(NotificationGroup.Yesterday, rows[0].Group);
        Assert.Equal("b", rows[1].Item!.Title);
    }

    [Fact]
    public void BuildRows_bos_liste_bos_doner()
        => Assert.Empty(OndaNotificationLogic.BuildRows(Array.Empty<OndaNotification>(), Now, false));

    // ---- Rozet ----

    [Theory]
    [InlineData(0, "")]
    [InlineData(-3, "")]
    [InlineData(1, "1")]
    [InlineData(9, "9")]
    [InlineData(10, "9+")]
    [InlineData(250, "9+")]
    public void BadgeText_metni(int n, string expected) => Assert.Equal(expected, OndaNotificationLogic.BadgeText(n));

    [Fact]
    public void Bell_rozeti_merkezdeki_okunmamisi_izler()
    {
        var c = Make(N("a"), N("b"));
        using var bell = new OndaNotificationBell { Center = c };
        Assert.Equal("2", bell.BadgeText);
        for (int i = 0; i < 9; i++) c.Add(N("x" + i));
        Assert.Equal("9+", bell.BadgeText);
        c.MarkAllRead();
        Assert.Equal("", bell.BadgeText);
    }

    [Fact]
    public void Bell_merkezsiz_rozet_bos()
    {
        using var bell = new OndaNotificationBell();
        Assert.Equal("", bell.BadgeText);
        Assert.False(bell.IsOpen);
        bell.ShowPanel(); // merkez ve tutamaç yok: sessizce hiçbir şey yapmaz
        Assert.False(bell.IsOpen);
    }

    [Fact]
    public void Bell_merkez_degisince_eskiden_ayrilir()
    {
        var c1 = Make(N("a"));
        var c2 = Make(N("a"), N("b"), N("c"));
        using var bell = new OndaNotificationBell { Center = c1 };
        bell.Center = c2;
        Assert.Equal("3", bell.BadgeText);
        c1.Add(N("z"));
        Assert.Equal("3", bell.BadgeText);
    }

    [Fact]
    public void Bell_ekran_okuyucu_adi_okunmamis_sayisini_icerir()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.Turkish();
            Assert.Equal("Bildirimler", OndaNotificationLogic.BellName(0));
            Assert.Equal("Bildirimler, 3 okunmamış", OndaNotificationLogic.BellName(3));
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("Notifications, 3 unread", OndaNotificationLogic.BellName(3));
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void Bell_erisilebilirlik_adi_zil_durumunu_yansitir()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.Turkish();
            var c = Make(N("a"), N("b"), N("c"));
            using var bell = new OndaNotificationBell { Center = c };
            Assert.Equal("Bildirimler, 3 okunmamış", ((IOndaAccessible)bell).A11yName);
            Assert.Equal(AccessibleRole.PushButton, ((IOndaAccessible)bell).A11yRole);
        }
        finally { OndaStrings.Current = old; }
    }

    // ---- Zil çizimi matematiği ----

    [Fact]
    public void SwingAngle_uclarda_sifir_ortada_hareketli()
    {
        Assert.Equal(0f, OndaNotificationBell.SwingAngle(0f), 3);
        Assert.Equal(0f, OndaNotificationBell.SwingAngle(1f), 3);
        float max = 0f;
        for (float t = 0.02f; t < 1f; t += 0.02f) max = Math.Max(max, Math.Abs(OndaNotificationBell.SwingAngle(t)));
        Assert.InRange(max, 1f, 16.5f);
    }

    [Fact]
    public void BadgeScale_uclarda_bir_ortada_buyur()
    {
        Assert.Equal(1f, OndaNotificationBell.BadgeScale(0f), 3);
        Assert.Equal(1f, OndaNotificationBell.BadgeScale(1f), 3);
        Assert.InRange(OndaNotificationBell.BadgeScale(0.5f), 1.2f, 1.3f);
    }

    [Fact]
    public void BellPath_kutu_icinde_kalir()
    {
        var box = new RectangleF(10, 20, 48, 48);
        using var p = OndaNotificationBell.BellPath(box);
        var b = p.GetBounds();
        Assert.True(b.Left >= box.Left - 0.5f && b.Right <= box.Right + 0.5f, "yatay");
        Assert.True(b.Top >= box.Top - 0.5f && b.Bottom <= box.Bottom + 0.5f, "dikey");
        Assert.True(b.Width > box.Width * 0.5f && b.Height > box.Height * 0.7f, "boyut");
    }

    // ---- Göreli zaman ----

    [Fact]
    public void Relative_Turkce_metinler()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.Turkish();
            Assert.Equal("şimdi", OndaNotificationLogic.Relative(Now.AddSeconds(-20), Now));
            Assert.Equal("3 dk önce", OndaNotificationLogic.Relative(Now.AddMinutes(-3), Now));
            Assert.Equal("2 sa önce", OndaNotificationLogic.Relative(Now.AddHours(-2), Now));
            Assert.Equal("dün 14:20", OndaNotificationLogic.Relative(Now.Date.AddDays(-1).AddHours(14).AddMinutes(20), Now));
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void Relative_Ingilizce_metinler()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("3 min ago", OndaNotificationLogic.Relative(Now.AddMinutes(-3), Now));
            Assert.Equal("2 h ago", OndaNotificationLogic.Relative(Now.AddHours(-2), Now));
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void GroupText_Turkce_ve_Ingilizce()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.Turkish();
            Assert.Equal("Bugün", OndaNotificationLogic.GroupText(NotificationGroup.Today));
            Assert.Equal("Dün", OndaNotificationLogic.GroupText(NotificationGroup.Yesterday));
            Assert.Equal("Bu hafta", OndaNotificationLogic.GroupText(NotificationGroup.ThisWeek));
            Assert.Equal("Daha önce", OndaNotificationLogic.GroupText(NotificationGroup.Earlier));
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("This week", OndaNotificationLogic.GroupText(NotificationGroup.ThisWeek));
            Assert.Equal("Earlier", OndaNotificationLogic.GroupText(NotificationGroup.Earlier));
        }
        finally { OndaStrings.Current = old; }
    }

    // ---- Panel yerleşimi ----

    static readonly Rectangle Wa = new(0, 0, 1920, 1040);

    [Fact]
    public void Place_zilin_altinda_sag_kenar_hizali()
    {
        var anchor = new Rectangle(1200, 20, 40, 40);
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, Wa, 6, 240);
        Assert.Equal(anchor.Right, r.Right);
        Assert.Equal(anchor.Bottom + 6, r.Top);
        Assert.Equal(new Size(382, 482), r.Size);
    }

    [Fact]
    public void Place_sag_kenara_tasarsa_calisma_alanina_kaydirir()
    {
        var anchor = new Rectangle(1890, 20, 40, 40); // sağ kenarı ekranın dışında
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, Wa, 6, 240);
        Assert.Equal(Wa.Right, r.Right);
        Assert.True(Wa.Contains(r));
    }

    [Fact]
    public void Place_sol_kenara_tasarsa_kaydirir()
    {
        var anchor = new Rectangle(10, 20, 40, 40);
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, Wa, 6, 240);
        Assert.Equal(Wa.Left, r.Left);
    }

    [Fact]
    public void Place_altta_yer_yoksa_zilin_ustune_cikar()
    {
        var anchor = new Rectangle(1200, 900, 40, 40);
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, Wa, 6, 240);
        Assert.Equal(anchor.Top - 6, r.Bottom);
        Assert.True(Wa.Contains(r));
        Assert.Equal(482, r.Height);
    }

    [Fact]
    public void Place_iki_yanda_da_sigmazsa_yuksekligi_kucultur()
    {
        var wa = new Rectangle(0, 0, 1280, 600);
        var anchor = new Rectangle(1200, 280, 40, 40);
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, wa, 6, 240);
        Assert.True(wa.Contains(r));
        Assert.True(r.Height < 482 && r.Height >= 240);
        Assert.False(r.IntersectsWith(anchor));
    }

    [Fact]
    public void Place_ekrandan_buyukse_ekrana_sigdirir()
    {
        var wa = new Rectangle(0, 0, 300, 400);
        var r = OndaNotificationLogic.Place(new Size(382, 482), new Rectangle(250, 10, 40, 40), wa, 6, 240);
        Assert.True(wa.Contains(r));
        Assert.Equal(300, r.Width);
    }

    [Fact]
    public void Place_ikinci_ekranda_ofsetli_calisma_alaninda_kalir()
    {
        var wa = new Rectangle(-1920, 0, 1920, 1040);
        var anchor = new Rectangle(-30, 20, 40, 40);
        var r = OndaNotificationLogic.Place(new Size(382, 482), anchor, wa, 6, 240);
        Assert.True(wa.Contains(r));
    }

    // ---- Kaydırma / yığma / seçim ----

    [Fact]
    public void Stack_ustleri_ve_toplami_hesaplar()
    {
        int total = OndaNotificationLogic.Stack(new[] { 30, 80, 30, 100 }, 4, 8, out var tops);
        Assert.Equal(new[] { 4, 34, 114, 144 }, tops);
        Assert.Equal(4 + 240 + 8, total);
    }

    [Fact]
    public void FirstVisible_ikili_arama()
    {
        var h = new[] { 30, 80, 30, 100 };
        OndaNotificationLogic.Stack(h, 4, 8, out var tops);
        Assert.Equal(0, OndaNotificationLogic.FirstVisible(tops, h, 0));
        Assert.Equal(1, OndaNotificationLogic.FirstVisible(tops, h, 40));
        Assert.Equal(1, OndaNotificationLogic.FirstVisible(tops, h, 113));
        Assert.Equal(2, OndaNotificationLogic.FirstVisible(tops, h, 114));
        Assert.Equal(4, OndaNotificationLogic.FirstVisible(tops, h, 500));
    }

    [Fact]
    public void ClampScroll_sinirlar()
    {
        Assert.Equal(0, OndaNotificationLogic.ClampScroll(-10, 1000, 400));
        Assert.Equal(600, OndaNotificationLogic.ClampScroll(900, 1000, 400));
        Assert.Equal(0, OndaNotificationLogic.ClampScroll(50, 300, 400));
    }

    [Fact]
    public void ScrollToReveal_gorunurse_degismez_degilse_en_yakin_kenara_gider()
    {
        Assert.Equal(100, OndaNotificationLogic.ScrollToReveal(100, 150, 60, 400));
        Assert.Equal(50, OndaNotificationLogic.ScrollToReveal(100, 50, 60, 400));
        Assert.Equal(210, OndaNotificationLogic.ScrollToReveal(100, 550, 60, 400));
        Assert.Equal(46, OndaNotificationLogic.ScrollToReveal(100, 50, 60, 400, 4));
    }

    [Theory]
    [InlineData(-1, 1, 5, 0)]
    [InlineData(-1, -1, 5, 4)]
    [InlineData(2, 1, 5, 3)]
    [InlineData(4, 1, 5, 4)]
    [InlineData(0, -1, 5, 0)]
    [InlineData(1, 10, 5, 4)]
    [InlineData(3, 1, 0, -1)]
    public void MoveSelection_uclarda_durur(int cur, int delta, int count, int expected)
        => Assert.Equal(expected, OndaNotificationLogic.MoveSelection(cur, delta, count));

    [Theory]
    [InlineData(2, 4, 2)]
    [InlineData(3, 3, 2)]
    [InlineData(0, 0, -1)]
    [InlineData(0, 3, 0)]
    public void SelectionAfterRemove_ayni_sira_ya_da_onceki(int removed, int newCount, int expected)
        => Assert.Equal(expected, OndaNotificationLogic.SelectionAfterRemove(removed, newCount));

    // ---- Panel görünümü (sanal çizim) ----

    static OndaNotificationCenter Many(int n)
    {
        var c = new OndaNotificationCenter { Now = Now, MaxItems = 5000 };
        for (int i = 0; i < n; i++)
            c.Add(new OndaNotification("Bildirim " + i, "Ayrıntı metni " + i, (OndaMessageKind)(i % 4), Now.AddMinutes(-i * 7)) { IsRead = i % 3 != 0 });
        return c;
    }

    [Fact]
    public void Panel_binlerce_kayitta_yalniz_gorunen_satirlar_cizilir()
    {
        var c = Many(1000);
        using var v = new NotificationPanelView(c) { Size = new Size(380, 480) };
        Assert.Equal(1000, v.ItemCount);
        Assert.True(v.VisibleRowCount > 0 && v.VisibleRowCount < 20, "görünen satır: " + v.VisibleRowCount);
        Assert.True(v.ContentHeight > 5000);
    }

    [Fact]
    public void Panel_yalniz_okunmamis_sekmesi_okunmuslari_gizler()
    {
        var c = Many(30);
        using var v = new NotificationPanelView(c) { Size = new Size(380, 480) };
        v.UnreadOnly = true;
        Assert.Equal(c.UnreadCount, v.ItemCount);
        v.UnreadOnly = false;
        Assert.Equal(30, v.ItemCount);
    }

    [Fact]
    public void Panel_merkez_degisince_listeyi_yeniler()
    {
        var c = Many(5);
        using var v = new NotificationPanelView(c) { Size = new Size(380, 480) };
        Assert.Equal(5, v.ItemCount);
        c.Add(N("yeni", Now));
        Assert.Equal(6, v.ItemCount);
        c.Remove(c.Items[0]);
        Assert.Equal(5, v.ItemCount);
        c.Clear();
        Assert.Equal(0, v.ItemCount);
    }

    [Fact]
    public void Panel_bos_listede_satir_yok()
    {
        using var v = new NotificationPanelView(Make()) { Size = new Size(380, 480) };
        Assert.Equal(0, v.ItemCount);
        Assert.Equal(0, v.VisibleRowCount);
    }

    [Fact]
    public void Panel_eylem_dugmeli_ve_gonderenli_satir_daha_yuksek()
    {
        var plain = new OndaNotification("a", "metin", OndaMessageKind.Info, Now);
        var rich = new OndaNotification("b", "metin", OndaMessageKind.Info, Now) { Sender = "Ayşe Kaya", ActionText = "Onayla" };
        using var v1 = new NotificationPanelView(Make(plain)) { Size = new Size(380, 480) };
        using var v2 = new NotificationPanelView(Make(rich)) { Size = new Size(380, 480) };
        Assert.True(v2.ContentHeight > v1.ContentHeight + 40);
    }

    [Fact]
    public void Panel_uzun_metin_en_fazla_iki_satir_yer_kaplar()
    {
        string longText = string.Join(" ", Enumerable.Repeat("uzun uzun uzun metin", 40));
        var c1 = Make(new OndaNotification("a", longText, OndaMessageKind.Info, Now));
        var c2 = Make(new OndaNotification("a", "kısa", OndaMessageKind.Info, Now));
        using var v1 = new NotificationPanelView(c1) { Size = new Size(380, 480) };
        using var v2 = new NotificationPanelView(c2) { Size = new Size(380, 480) };
        int diff = v1.ContentHeight - v2.ContentHeight;
        Assert.InRange(diff, 1, 40); // en çok bir ek satır
    }

    [Fact]
    public void Panel_klavye_secimi_gruplarin_basliklarini_atlar()
    {
        var c = Make(N("a", Now.AddHours(-1)), N("b", Now.AddDays(-1)), N("c", Now.AddDays(-30)));
        using var v = new NotificationPanelView(c) { Size = new Size(380, 480) };
        v.SelectFirst();
        Assert.Equal(0, v.Selected);
        Assert.Equal(3, v.ItemCount);
    }

    [Fact]
    public void Strings_Ingilizce_bildirim_metinleri_Turkceden_farkli()
    {
        var tr = OndaStrings.Turkish();
        var en = OndaStrings.English();
        Assert.NotEqual(tr.NotifTitle, en.NotifTitle);
        Assert.Contains("{0}", tr.NotifTabUnreadFormat);
        Assert.Contains("{0}", en.NotifTabUnreadFormat);
        Assert.Contains("{0}", tr.NotifBellNameFormat);
        Assert.Contains("{0}", en.NotifBellNameFormat);
    }
}
