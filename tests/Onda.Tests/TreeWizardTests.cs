using Xunit;

namespace Onda.Tests;

/// <summary>Ağaç ve sihirbazın mantığı: görünür düğümler, klavye, onay yayılımı, doğrulama. Çizim test edilmez.</summary>
public class TreeWizardTests
{
    static OndaTreeView MakeTree()
    {
        var t = new OndaTreeView { Size = new Size(300, 400) };
        var kasa = t.Nodes.Add("100 Kasa");
        kasa.Children.Add("100.01 TL Kasası");
        kasa.Children.Add("100.02 Döviz Kasası");
        var banka = t.Nodes.Add("102 Bankalar");
        banka.Children.Add("102.01 Ziraat Bankası");
        banka.Children.Add("102.02 İş Bankası");
        t.Nodes.Add("120 Alıcılar");
        return t;
    }

    static string[] Names(OndaTreeView t) => t.VisibleNodes.Select(n => n.Text).ToArray();

    [Fact]
    public void Collapsed_tree_shows_only_roots_and_expanding_reveals_children()
    {
        var t = MakeTree();
        Assert.Equal(3, t.RowCount);
        t.Nodes[0].Expanded = true;
        Assert.Equal(5, t.RowCount);
        Assert.Equal("100.01 TL Kasası", Names(t)[1]);
        t.CollapseAll();
        Assert.Equal(3, t.RowCount);
        t.ExpandAll();
        Assert.Equal(7, t.RowCount);
    }

    [Fact]
    public void Filter_is_turkish_insensitive_and_shows_ancestors()
    {
        var t = MakeTree();
        t.FilterText = "IS BANKASI";   // İş Bankası
        Assert.Equal(new[] { "102 Bankalar", "102.02 İş Bankası" }, Names(t));
        t.FilterText = "doviz";
        Assert.Equal(new[] { "100 Kasa", "100.02 Döviz Kasası" }, Names(t));
        t.FilterText = "";
        Assert.Equal(3, t.RowCount);
        t.FilterText = "yok böyle";
        Assert.Equal(0, t.RowCount);
    }

    [Fact]
    public void Find_and_selection_expand_ancestors()
    {
        var t = MakeTree();
        var n = t.Find(x => x.Text.StartsWith("102.02"));
        Assert.NotNull(n);
        int changed = 0;
        t.SelectedNodeChanged += (_, _) => changed++;
        t.SelectedNode = n;
        Assert.True(n!.Parent!.Expanded);
        Assert.Equal(1, changed);
        Assert.Contains(n, t.VisibleNodes);
    }

    [Fact]
    public void Keyboard_navigation()
    {
        var t = MakeTree();
        t.HandleKey(Keys.Down);
        Assert.Equal("100 Kasa", t.SelectedNode!.Text);
        t.HandleKey(Keys.Right);                       // açar
        Assert.True(t.SelectedNode.Expanded);
        t.HandleKey(Keys.Right);                       // çocuğa iner
        Assert.Equal("100.01 TL Kasası", t.SelectedNode!.Text);
        t.HandleKey(Keys.Left);                        // ebeveyne çıkar
        Assert.Equal("100 Kasa", t.SelectedNode!.Text);
        t.HandleKey(Keys.Left);                        // kapatır
        Assert.False(t.SelectedNode.Expanded);
        t.HandleKey(Keys.End);
        Assert.Equal("120 Alıcılar", t.SelectedNode!.Text);
        t.HandleKey(Keys.Home);
        Assert.Equal("100 Kasa", t.SelectedNode!.Text);
        t.HandleKey(Keys.Up);                          // başta kalır
        Assert.Equal("100 Kasa", t.SelectedNode!.Text);
    }

    [Fact]
    public void Enter_raises_activated_and_space_toggles_check()
    {
        var t = MakeTree();
        t.CheckBoxes = true;
        OndaTreeNode? activated = null;
        t.NodeActivated += (_, e) => activated = e.Node;
        t.HandleKey(Keys.Down);
        t.HandleKey(Keys.Return);
        Assert.Same(t.Nodes[0], activated);
        Assert.True(t.HandleKey(Keys.Space));
        Assert.True(t.Nodes[0].Checked);
        t.HandleKey(Keys.Space);
        Assert.False(t.Nodes[0].Checked);
    }

    [Fact]
    public void Checking_parent_checks_children_and_children_update_parent()
    {
        var t = MakeTree();
        var kasa = t.Nodes[0];
        kasa.Checked = true;
        Assert.All(kasa.Children, c => Assert.True(c.Checked));
        kasa.Children[0].Checked = false;
        Assert.False(kasa.Checked);
        Assert.Equal(OndaCheckState.Indeterminate, kasa.CheckState);
        kasa.Children[0].Checked = true;
        Assert.True(kasa.Checked);
        Assert.Equal(OndaCheckState.Checked, kasa.CheckState);
        kasa.Checked = false;
        Assert.All(kasa.Children, c => Assert.False(c.Checked));
    }

    [Fact]
    public void Node_belongs_to_one_place_and_BeginUpdate_defers()
    {
        var t = MakeTree();
        Assert.Throws<InvalidOperationException>(() => t.Nodes.Add(t.Nodes[0]));
        t.BeginUpdate();
        t.Nodes.Add("999 Yeni");
        t.EndUpdate();
        Assert.Equal(4, t.RowCount);
        Assert.Same(t, t.Nodes[0].Children[0].Tree);
    }

    // ---------------- Sihirbaz ----------------

    static OndaWizard MakeWizard(Func<bool>? validateFirst = null)
    {
        var w = new OndaWizard();
        w.Steps.Add(new OndaWizardStep("Kimlik") { Validate = validateFirst });
        w.Steps.Add(new OndaWizardStep("İletişim"));
        w.Steps.Add(new OndaWizardStep("Özet"));
        return w;
    }

    [Fact]
    public void Wizard_does_not_advance_when_validation_fails()
    {
        bool ok = false;
        var w = MakeWizard(() => ok);
        int changes = 0;
        w.StepChanged += (_, _) => changes++;
        Assert.False(w.Next());
        Assert.Equal(0, w.CurrentIndex);
        Assert.Equal(0, changes);
        ok = true;
        Assert.True(w.Next());
        Assert.Equal(1, w.CurrentIndex);
        Assert.Equal(1, changes);
        Assert.True(w.Steps[1].Visible);
        Assert.False(w.Steps[0].Visible);
    }

    [Fact]
    public void Wizard_event_validation_can_cancel()
    {
        var w = MakeWizard();
        w.Steps[0].StepValidating += (_, e) => e.Cancel = true;
        Assert.False(w.Next());
        Assert.Equal(0, w.CurrentIndex);
    }

    [Fact]
    public void Wizard_back_and_finish()
    {
        var w = MakeWizard();
        int finished = 0;
        w.Finished += (_, _) => finished++;
        Assert.False(w.Back());
        Assert.False(w.Finish());                     // ilk adımda bitirilemez
        Assert.True(w.Next());
        Assert.True(w.Back());
        Assert.Equal(0, w.CurrentIndex);
        w.Next(); w.Next();
        Assert.True(w.IsLast);
        Assert.False(w.Next());
        Assert.True(w.Finish());
        Assert.Equal(1, finished);
    }

    [Fact]
    public void Finish_is_blocked_by_last_step_validation()
    {
        var w = MakeWizard();
        w.Steps[2].Validate = () => false;
        w.CurrentIndex = 2;
        int finished = 0;
        w.Finished += (_, _) => finished++;
        Assert.False(w.Finish());
        Assert.Equal(0, finished);
    }
}
