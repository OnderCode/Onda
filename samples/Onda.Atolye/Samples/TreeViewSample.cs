namespace Onda.Atolye.Samples;

sealed class TreeViewSample : Sample<OndaTreeView>
{
    public override string Title => "Ağaç (OndaTreeView)";
    public override string Group => "Veri";
    public override string Summary => "İç içe kayıtları (hesap planı, klasörler, kategoriler) açılır ağaç olarak gösterir: arama, onay kutuları, rozetler ve sürükle-bırak desteği vardır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Nodes", "SelectedNode", "CheckBoxes", "FilterText", "AllowNodeDrag", "RowHeight" };

    protected override OndaTreeView Create(OndaPanel stage)
    {
        var tree = new OndaTreeView { Location = new Point(24, 24), Size = new Size(420, 280) };
        var kasa = tree.Nodes.Add("100 Kasa", "", badge: "₺ 84.250");
        kasa.Children.Add("100.01 TL kasası", "");
        kasa.Children.Add("100.02 Döviz kasası", "");
        var banka = tree.Nodes.Add("102 Bankalar", "", badge: "₺ 1.920.600");
        banka.Children.Add("102.01 Vadesiz hesap", "");
        banka.Children.Add("102.02 Vadeli hesap", "");
        var alici = tree.Nodes.Add("120 Alıcılar", "");
        alici.Children.Add("120.01 Yurt içi", "").Children.Add("120.01.001 Örnek Yapı Market", "");
        alici.Children.Add("120.02 Yurt dışı", "");
        kasa.Expanded = true;
        stage.Controls.Add(tree);
        return tree;
    }

    [Senaryo("Düğüm ekle", "Nodes.Add(metin, ikon, etiket, rozet) kök düğüm, Children.Add alt düğüm ekler.")]
    void AddNode()
    {
        var node = C.Nodes.Add("153 Ticari mallar", "", badge: "₺ 2.760.400");
        node.Children.Add("153.01 Hırdavat", "");
        node.Expanded = true;
        C.SelectedNode = node;
    }

    [Senaryo("Seçimi dinle", "SelectedNodeChanged seçim değişince, NodeActivated çift tık ya da Enter ile gelir.")]
    void Selection()
    {
        C.SelectedNodeChanged += (s, e) => OndaToast.Info(C.SelectedNode?.Text ?? "(seçim yok)", "Seçili düğüm");
        C.NodeActivated += (s, e) => OndaToast.Success($"\"{e.Node.Text}\" açıldı.");
        OndaToast.Success("Şimdi bir düğüm seçin ya da çift tıklayın.");
    }

    [Senaryo("Tümünü aç / kapat", "ExpandAll ve CollapseAll bütün düğümleri tek çağrıyla açar ya da kapatır.")]
    void ExpandCollapse()
    {
        if (C.AllNodes().Any(n => n.Children.Count > 0 && !n.Expanded)) C.ExpandAll();
        else C.CollapseAll();
    }

    [Senaryo("Ara", "FilterText eşleşen düğümleri ve üst düğümlerini gösterir, gerisini gizler.")]
    void Filter() => C.FilterText = "döviz";

    [Senaryo("Onay kutuları", "CheckBoxes açılınca alt düğümler topluca işaretlenir; CheckedNodes işaretlileri verir.")]
    void Checks()
    {
        C.CheckBoxes = true;
        C.ExpandAll();
        C.NodeChecked += (s, e) =>
            OndaToast.Info($"{C.CheckedNodes().Count(n => n.Children.Count == 0)} hesap işaretli");
    }

    [Senaryo("Sürükle-bırak", "AllowNodeDrag düğümlerin sürüklenip başka bir düğümün altına taşınmasını sağlar; NodeDropped bildirir.")]
    void Drag()
    {
        C.AllowNodeDrag = true;
        C.NodeDropped += (s, e) => OndaToast.Success($"{e.Node.Text} taşındı.");
        OndaToast.Success("Bir hesabı başka bir grubun üzerine sürükleyin.");
    }
}
