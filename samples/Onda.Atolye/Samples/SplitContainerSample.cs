namespace Onda.Atolye.Samples;

sealed class SplitContainerSample : Sample<OndaSplitContainer>
{
    public override string Title => "Bölme paneli";
    public override string Group => "Gezinme ve düzen";
    public override string Summary => "Alanı sürüklenebilir bir ayraçla iki panele böler (liste + detay gibi). Panel daraltma düğmesi ve ayraç konumunu hatırlama özelliği vardır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Orientation", "SplitterDistance", "Panel1MinSize", "Panel2MinSize", "FixedPanel", "ShowCollapseButton" };

    protected override OndaSplitContainer Create(OndaPanel stage)
    {
        var split = new OndaSplitContainer { Dock = DockStyle.Fill, SplitterDistance = 300 };
        split.Panel1.Controls.Add(new OndaEmptyState { Dock = DockStyle.Fill, Title = "Sol panel", Description = "Liste burada olur." });
        split.Panel2.Controls.Add(new OndaEmptyState { Dock = DockStyle.Fill, Title = "Sağ panel", Description = "Seçilen kaydın detayı burada olur." });
        stage.Controls.Add(split);
        return split;
    }

    [Senaryo("Yön değiştir", "Orientation Vertical yan yana, Horizontal alt alta böler.")]
    void Orient() => C.Orientation = C.Orientation == Orientation.Vertical ? Orientation.Horizontal : Orientation.Vertical;

    [Senaryo("Ayraç konumu", "SplitterDistance ilk panelin boyutunu piksel olarak belirler; SplitterMoved sürüklenince gelir.")]
    void Distance()
    {
        C.SplitterMoved += (s, e) => OndaToast.Info($"{C.SplitterDistance} px", "Ayraç");
        C.SplitterDistance = C.Orientation == Orientation.Vertical ? 220 : 120;
    }

    [Senaryo("En küçük boyut", "Panel1MinSize ve Panel2MinSize panelin bu boyutun altına sürüklenmesini engeller.")]
    void MinSizes()
    {
        C.Panel1MinSize = 200;
        C.Panel2MinSize = 300;
        OndaToast.Success("Ayracı uçlara sürüklemeyi deneyin.");
    }

    [Senaryo("Daraltma düğmesi", "ShowCollapseButton ayracın üstüne daralt/aç düğmesi koyar; CollapsedChanged bildirir.")]
    void CollapseButton()
    {
        C.ShowCollapseButton = true;
        C.CollapsedChanged += (s, e) =>
            OndaToast.Info(C.Panel1Collapsed ? "Sol panel daraldı." : "Sol panel açıldı.");
    }

    [Senaryo("Sabit panel", "FixedPanel pencere büyüyüp küçülürken hangi panelin boyunu koruyacağını seçer.")]
    void Fixed()
    {
        C.FixedPanel = OndaFixedPanel.Panel1;
        OndaToast.Success("Atölye penceresini yeniden boyutlandırın: sol panel sabit kalır.");
    }

    [Senaryo("Konumu hatırla ve sıfırla", "AutoSaveKey verilince ayraç konumu kaydedilir; ResetSplitter varsayılana döner.")]
    void Remember()
    {
        C.DefaultSplitterDistance = 300;
        C.AutoSaveKey = "atolye-bolme";
        C.ResetSplitter();
    }
}
