using Xunit;

namespace Onda.Tests;

/// <summary>Sekme ve ağaç sürükle-bırak mantığı (çizim ve fare olayı yok; hesap ve taşıma).</summary>
public class DragReorderTests
{
    // ---------------- Sekmeler ----------------

    static OndaTabs MakeTabs(int n = 4)
    {
        var t = new OndaTabs { Size = new Size(600, 200) };
        for (int i = 0; i < n; i++) t.TabPages.Add(new OndaTabPage("Sekme " + (i + 1)));
        return t;
    }

    static string Order(OndaTabs t) => string.Join(",", t.TabPages.Select(p => p.Text.Replace("Sekme ", "")));

    [Fact]
    public void DropIndexFor_merkezi_gecilen_sekme_sayisini_verir()
    {
        var rs = new[] { new Rectangle(0, 0, 100, 40), new Rectangle(100, 0, 100, 40), new Rectangle(200, 0, 100, 40) };
        Assert.Equal(1, OndaTabs.DropIndexFor(rs, 1, 20));   // merkez 70: yalnız ilk sekmenin merkezini (50) geçti
        Assert.Equal(0, OndaTabs.DropIndexFor(rs, 0, 60));   // merkez 110: 150 ve 250'ye varmadı
    }

    [Fact]
    public void DropIndexFor_uc_noktalar()
    {
        var rs = new[] { new Rectangle(0, 0, 100, 40), new Rectangle(100, 0, 100, 40), new Rectangle(200, 0, 100, 40) };
        Assert.Equal(2, OndaTabs.DropIndexFor(rs, 0, 500));
        Assert.Equal(0, OndaTabs.DropIndexFor(rs, 2, -500));
        Assert.Equal(1, OndaTabs.DropIndexFor(rs, 0, 120)); // merkez 170 > 150
        Assert.Equal(0, OndaTabs.DropIndexFor(rs, 0, 90));  // merkez 140 < 150
    }

    [Fact]
    public void SlotPositions_bosluk_hedefte_acilir()
    {
        var w = new[] { 100, 80, 60 };
        var pos = OndaTabs.SlotPositions(w, 0, 2, 4, 2);
        // sıra: 1, 2, 0
        Assert.Equal(4, pos[1]);
        Assert.Equal(4 + 80 + 2, pos[2]);
        Assert.Equal(4 + 80 + 2 + 60 + 2, pos[0]);
        var same = OndaTabs.SlotPositions(w, 1, 1, 4, 2);
        Assert.Equal(new[] { 4, 106, 188 }, same);
    }

    [Fact]
    public void MoveTab_sirayi_degistirir_olay_verir_secim_sayfayi_izler()
    {
        var t = MakeTabs();
        t.SelectedIndex = 1;
        var sel = t.SelectedTab;
        OndaTabsReorderedEventArgs? ev = null;
        t.TabsReordered += (_, e) => ev = e;
        Assert.True(t.MoveTab(1, 3));
        Assert.Equal("1,3,4,2", Order(t));
        Assert.Equal(3, t.SelectedIndex);
        Assert.Same(sel, t.SelectedTab);
        Assert.NotNull(ev);
        Assert.Equal(1, ev!.OldIndex);
        Assert.Equal(3, ev.NewIndex);
        Assert.Same(sel, ev.Page);
        Assert.Equal(4, t.Controls.Count);
        Assert.False(t.MoveTab(2, 2));
        Assert.False(t.MoveTab(9, 0));
    }

    [Fact]
    public void Baska_secili_sekme_tasinanin_yerine_gecince_dogru_indekste_kalir()
    {
        var t = MakeTabs();
        t.SelectedIndex = 2;
        var sel = t.SelectedTab;
        t.MoveTab(0, 3);
        Assert.Same(sel, t.SelectedTab);
        Assert.Equal(1, t.SelectedIndex);
        t.MoveTab(3, 0);
        Assert.Same(sel, t.SelectedTab);
        Assert.Equal(2, t.SelectedIndex);
    }

    [Fact]
    public void Surukle_birak_tasir()
    {
        var t = MakeTabs();
        int n = 0;
        t.TabsReordered += (_, _) => n++;
        Assert.True(t.DragBegin(0, 30));
        Assert.True(t.IsDragging);
        t.DragMove(590);
        Assert.Equal(3, t.DragDropIndex);
        t.DragEnd(true);
        Assert.False(t.IsDragging);
        Assert.Equal("2,3,4,1", Order(t));
        Assert.Equal(1, n);
    }

    [Fact]
    public void Surukleme_iptal_sirayi_degistirmez()
    {
        var t = MakeTabs();
        int n = 0;
        t.TabsReordered += (_, _) => n++;
        t.DragBegin(1, 100);
        t.DragMove(590);
        t.DragEnd(false);
        Assert.Equal("1,2,3,4", Order(t));
        Assert.Equal(0, n);
    }

    [Fact]
    public void Ayni_yere_birakmak_olay_vermez()
    {
        var t = MakeTabs();
        int n = 0;
        t.TabsReordered += (_, _) => n++;
        t.DragBegin(1, 100);
        t.DragMove(102);
        t.DragEnd(true);
        Assert.Equal("1,2,3,4", Order(t));
        Assert.Equal(0, n);
    }

    [Fact]
    public void AllowTabReorder_kapaliyken_surukleme_ve_klavye_yok()
    {
        var t = MakeTabs();
        Assert.True(t.AllowTabReorder);
        t.AllowTabReorder = false;
        Assert.False(t.DragBegin(0, 10));
        t.SelectedIndex = 1;
        Assert.False(t.MoveSelected(1));
        Assert.Equal("1,2,3,4", Order(t));
    }

    [Fact]
    public void Klavye_secili_sekmeyi_tasir()
    {
        var t = MakeTabs();
        t.SelectedIndex = 1;
        Assert.True(t.MoveSelected(1));
        Assert.Equal("1,3,2,4", Order(t));
        Assert.Equal(2, t.SelectedIndex);
        Assert.True(t.MoveSelected(-1));
        Assert.True(t.MoveSelected(-1));
        Assert.Equal("2,1,3,4", Order(t));
        Assert.False(t.MoveSelected(-1)); // uçta
        Assert.Equal(0, t.SelectedIndex);
    }

    [Fact]
    public void Tek_sekmede_surukleme_baslamaz()
    {
        var t = MakeTabs(1);
        Assert.False(t.DragBegin(0, 10));
    }

    // ---------------- Ağaç ----------------

    // A (A1, A2 (A21)), B, C (C1)
    static (OndaTreeView T, OndaTreeNode A, OndaTreeNode A1, OndaTreeNode A2, OndaTreeNode A21, OndaTreeNode B, OndaTreeNode C, OndaTreeNode C1) MakeTree()
    {
        var t = new OndaTreeView { Size = new Size(300, 400), AllowNodeDrag = true };
        var a = t.Nodes.Add("A");
        var a1 = a.Children.Add("A1");
        var a2 = a.Children.Add("A2");
        var a21 = a2.Children.Add("A21");
        var b = t.Nodes.Add("B");
        var c = t.Nodes.Add("C");
        var c1 = c.Children.Add("C1");
        a.Expanded = true; a2.Expanded = true; c.Expanded = true;
        return (t, a, a1, a2, a21, b, c, c1);
    }

    static string Names(OndaTreeNodeCollection col) => string.Join(",", col.Select(n => n.Text));

    [Fact]
    public void Bolge_ust_ceyrek_Before_alt_ceyrek_After_orta_Inside()
    {
        Assert.Equal(OndaTreeDropPosition.Before, OndaTreeView.ZoneFor(0, 32));
        Assert.Equal(OndaTreeDropPosition.Before, OndaTreeView.ZoneFor(7, 32));
        Assert.Equal(OndaTreeDropPosition.Inside, OndaTreeView.ZoneFor(8, 32));
        Assert.Equal(OndaTreeDropPosition.Inside, OndaTreeView.ZoneFor(23, 32));
        Assert.Equal(OndaTreeDropPosition.After, OndaTreeView.ZoneFor(24, 32));
        Assert.Equal(OndaTreeDropPosition.After, OndaTreeView.ZoneFor(31, 32));
    }

    [Fact]
    public void Kendi_alt_agacina_ve_kendine_birakilamaz()
    {
        var x = MakeTree();
        foreach (var pos in new[] { OndaTreeDropPosition.Before, OndaTreeDropPosition.After, OndaTreeDropPosition.Inside })
        {
            Assert.False(x.T.PlanDrop(x.A, x.A, pos, true).Valid);
            Assert.False(x.T.PlanDrop(x.A, x.A1, pos, true).Valid);
            Assert.False(x.T.PlanDrop(x.A, x.A21, pos, true).Valid);
            Assert.False(x.T.PlanDrop(x.A2, x.A21, pos, true).Valid);
        }
        Assert.False(x.T.TryMove(x.A, x.A21, OndaTreeDropPosition.Inside));
        Assert.Equal("A,B,C", Names(x.T.Nodes));
    }

    [Fact]
    public void Before_After_Inside_sonuclari()
    {
        var x = MakeTree();
        var before = x.T.PlanDrop(x.B, x.A1, OndaTreeDropPosition.Before, true);
        Assert.True(before.Valid);
        Assert.Same(x.A, before.Parent);
        Assert.Equal(0, before.Index);

        var after = x.T.PlanDrop(x.B, x.A1, OndaTreeDropPosition.After, true);
        Assert.Same(x.A, after.Parent);
        Assert.Equal(1, after.Index);

        var inside = x.T.PlanDrop(x.B, x.C, OndaTreeDropPosition.Inside, true);
        Assert.Same(x.C, inside.Parent);
        Assert.Equal(1, inside.Index);

        // açık ve çocuklu düğümün altı: ilk çocuk olarak
        var smart = x.T.PlanDrop(x.B, x.A, OndaTreeDropPosition.After, true);
        Assert.Same(x.A, smart.Parent);
        Assert.Equal(0, smart.Index);
        // klavyede düz kardeş sonrası
        var literal = x.T.PlanDrop(x.B, x.A, OndaTreeDropPosition.After, false);
        Assert.Null(literal.Parent);
        Assert.Equal(1, literal.Index);
    }

    [Fact]
    public void Ayni_listede_ileri_tasirken_indeks_cikarma_sonrasina_gore()
    {
        var x = MakeTree();
        var p = x.T.PlanDrop(x.A, x.B, OndaTreeDropPosition.After, true); // A,B,C -> B,A,C
        Assert.Null(p.Parent);
        Assert.Equal(1, p.Index);
        Assert.False(p.NoOp);
        Assert.True(x.T.PlanDrop(x.B, x.A, OndaTreeDropPosition.After, false).NoOp);
    }

    [Fact]
    public void Tasima_Parent_ve_Children_gunceller_secili_kalir()
    {
        var x = MakeTree();
        x.T.SelectedNode = x.B;
        OndaTreeNodeDropEventArgs? ev = null;
        x.T.NodeDropped += (_, e) => ev = e;
        Assert.True(x.T.TryMove(x.B, x.A1, OndaTreeDropPosition.Before));
        Assert.Equal("A,C", Names(x.T.Nodes));
        Assert.Equal("B,A1,A2", Names(x.A.Children));
        Assert.Same(x.A, x.B.Parent);
        Assert.Same(x.T, x.B.Tree);
        Assert.Same(x.B, x.T.SelectedNode);
        Assert.NotNull(ev);
        Assert.Null(ev!.OldParent);
        Assert.Equal(1, ev.OldIndex);
        Assert.Same(x.A, ev.NewParent);
        Assert.Equal(0, ev.NewIndex);
        Assert.Equal(OndaTreeDropPosition.Before, ev.Position);
        Assert.Same(x.A1, ev.Target);
    }

    [Fact]
    public void Icine_birakinca_hedef_acilir_ve_son_cocuk_olur()
    {
        var x = MakeTree();
        x.C.Expanded = false;
        Assert.True(x.T.TryMove(x.B, x.C, OndaTreeDropPosition.Inside));
        Assert.Equal("C1,B", Names(x.C.Children));
        Assert.True(x.C.Expanded);
        Assert.Equal("A,C", Names(x.T.Nodes));
    }

    [Fact]
    public void Alt_agacla_birlikte_tasinir_ve_kok_olabilir()
    {
        var x = MakeTree();
        Assert.True(x.T.TryMove(x.A2, x.B, OndaTreeDropPosition.Before));
        Assert.Equal("A,A2,B,C", Names(x.T.Nodes));
        Assert.Equal("A21", Names(x.A2.Children));
        Assert.Equal("A1", Names(x.A.Children));
        Assert.Null(x.A2.Parent);
        Assert.Equal(0, x.A2.Depth);
        Assert.Equal(1, x.A21.Depth);
    }

    [Fact]
    public void NodeDragging_iptal_edilebilir()
    {
        var x = MakeTree();
        OndaTreeNodeDragEventArgs? seen = null;
        x.T.NodeDragging += (_, e) => { seen = e; e.Cancel = true; };
        Assert.False(x.T.TryMove(x.B, x.C, OndaTreeDropPosition.Inside));
        Assert.Equal("A,B,C", Names(x.T.Nodes));
        Assert.Same(x.B, seen!.Node);
        Assert.Same(x.C, seen.Target);
        Assert.Equal(OndaTreeDropPosition.Inside, seen.Position);
    }

    [Fact]
    public void AllowDrop_ve_AllowDrag_dugum_basina()
    {
        var x = MakeTree();
        x.C.AllowDrop = false;
        Assert.False(x.T.PlanDrop(x.B, x.C, OndaTreeDropPosition.Inside, true).Valid);
        Assert.False(x.T.PlanDrop(x.B, x.C1, OndaTreeDropPosition.Before, true).Valid); // ebeveyn kabul etmiyor
        Assert.True(x.T.PlanDrop(x.B, x.A, OndaTreeDropPosition.Before, true).Valid);   // kök serbest
        x.B.AllowDrag = false;
        Assert.False(x.T.TryMove(x.B, x.A, OndaTreeDropPosition.Before));
        Assert.False(x.T.DragBegin(x.B, new Point(50, 50)));
    }

    [Fact]
    public void AllowNodeDrag_varsayilan_kapali()
    {
        var t = new OndaTreeView();
        Assert.False(t.AllowNodeDrag);
        var n = t.Nodes.Add("A");
        Assert.False(t.DragBegin(n, new Point(10, 10)));
        t.SelectedNode = n;
        Assert.False(t.HandleMoveKey(Keys.Down));
    }

    [Fact]
    public void Surukleme_hedef_ve_konumu_fareden_hesaplar()
    {
        var x = MakeTree();
        // satırlar: A, A1, A2, A21, B, C, C1 ; satır yüksekliği 32
        Assert.True(x.T.DragBegin(x.B, new Point(60, 4 * 32 + 16)));
        x.T.DragMove(new Point(60, 5 * 32 + 16)); // C'nin ortası
        Assert.Equal(1, x.T.DragMode);
        Assert.Same(x.C, x.T.CurrentPlan.Parent);
        x.T.DragMove(new Point(60, 5 * 32 + 2));  // C'nin üstü: araya
        Assert.Equal(2, x.T.DragMode);
        Assert.Equal(5, x.T.CurrentPlan.Boundary);
        x.T.DragMove(new Point(60, 3 * 32 + 16)); // A21 ortası: içine
        Assert.Same(x.A21, x.T.CurrentPlan.Parent);
        x.T.DragMove(new Point(60, 0 * 32 + 16)); // A'nın ortası -> içine
        x.T.DragEnd(false);
        Assert.Equal("A,B,C", Names(x.T.Nodes));
    }

    [Fact]
    public void Surukleme_alt_agac_yasak_ve_birakinca_tasimaz()
    {
        var x = MakeTree();
        Assert.True(x.T.DragBegin(x.A, new Point(60, 16)));
        x.T.DragMove(new Point(60, 1 * 32 + 16)); // kendi çocuğu
        Assert.Equal(3, x.T.DragMode);
        Assert.False(x.T.CurrentAllowed);
        x.T.DragEnd(true);
        Assert.Equal("A,B,C", Names(x.T.Nodes));
    }

    [Fact]
    public void Agacta_surukle_birak_tasir()
    {
        var x = MakeTree();
        int dropped = 0;
        x.T.NodeDropped += (_, _) => dropped++;
        Assert.True(x.T.DragBegin(x.B, new Point(60, 4 * 32 + 16)));
        x.T.DragMove(new Point(60, 5 * 32 + 16));
        x.T.DragEnd(true);
        Assert.Equal("A,C", Names(x.T.Nodes));
        Assert.Equal("C1,B", Names(x.C.Children));
        Assert.Equal(1, dropped);
    }

    [Fact]
    public void Klavye_Ctrl_oklari_tasir()
    {
        var x = MakeTree();
        x.T.SelectedNode = x.B;
        Assert.True(x.T.HandleMoveKey(Keys.Up));
        Assert.Equal("B,A,C", Names(x.T.Nodes));
        Assert.True(x.T.HandleMoveKey(Keys.Down));
        Assert.Equal("A,B,C", Names(x.T.Nodes));
        // Sağ: önceki kardeşin (A) içine
        Assert.True(x.T.HandleMoveKey(Keys.Right));
        Assert.Equal("A,C", Names(x.T.Nodes));
        Assert.Equal("A1,A2,B", Names(x.A.Children));
        // Sol: bir üst seviyeye (A'nın hemen sonrasına)
        Assert.True(x.T.HandleMoveKey(Keys.Left));
        Assert.Equal("A,B,C", Names(x.T.Nodes));
        Assert.Null(x.B.Parent);
        Assert.Same(x.B, x.T.SelectedNode);
    }

    [Fact]
    public void Klavye_uclarda_tasimaz()
    {
        var x = MakeTree();
        x.T.SelectedNode = x.A;
        Assert.True(x.T.HandleMoveKey(Keys.Up));
        Assert.True(x.T.HandleMoveKey(Keys.Left));
        Assert.True(x.T.HandleMoveKey(Keys.Right));
        Assert.Equal("A,B,C", Names(x.T.Nodes));
    }

    [Fact]
    public void Isaret_durumu_tasimada_ebeveynlerde_guncellenir()
    {
        var x = MakeTree();
        x.A1.Checked = true;
        x.A2.Checked = true;
        Assert.Equal(OndaCheckState.Checked, x.A.CheckState);
        Assert.True(x.T.TryMove(x.A1, x.B, OndaTreeDropPosition.Inside));
        Assert.Equal(OndaCheckState.Checked, x.B.CheckState);
        Assert.Equal(OndaCheckState.Checked, x.A.CheckState);
        Assert.True(x.T.TryMove(x.C1, x.A, OndaTreeDropPosition.Inside));
        Assert.Equal(OndaCheckState.Indeterminate, x.A.CheckState);
    }
}
