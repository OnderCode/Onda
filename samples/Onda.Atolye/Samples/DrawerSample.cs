namespace Onda.Atolye.Samples;

sealed class DrawerSample : ActionSample
{
    OndaPanel? _stage;

    public override string Title => "Çekmece (drawer)";
    public override string Group => "Geri bildirim";
    public override string Summary => "Formun kenarından kayarak açılan panel: ayrıntı, hızlı düzenleme ya da filtre için. Sayfadan ayrılmadan ek içerik gösterir; sabitlenebilir ve boyutlandırılabilir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaDrawer);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("Sağdan ayrıntı paneli", "Title, Subtitle ve Content: içerik Content paneline eklenir, Show(form) ile açılır.")]
    void Basic()
    {
        var drawer = new OndaDrawer { Title = "Fatura FT-0412", Subtitle = "Ege Yapı Malzemeleri", Width = 380 };
        drawer.Content.Controls.Add(new OndaLabel
        {
            Text = "Tutar: 18.400 ₺\nVade: 31 Aralık 2026\nDurum: Onay bekliyor",
            Dock = DockStyle.Top,
            Height = 90,
            AutoSize = false,
        });
        drawer.Show(_stage!.FindForm()!);
    }

    [Senaryo("Soldan ve alttan", "Side = Left ya da Bottom: açılma kenarı değişir.")]
    void Sides()
    {
        var drawer = new OndaDrawer { Title = "Filtreler", Side = OndaDrawerSide.Left, Width = 320 };
        drawer.Content.Controls.Add(new OndaTextBox { Label = "Müşteri adı", Dock = DockStyle.Top });
        drawer.Show(_stage!.FindForm()!);
    }

    [Senaryo("Eylem düğmeleri", "AddButton: alt çubuğa düğme ekler; tıklamada Close() ile kapatılır.")]
    void Buttons()
    {
        var drawer = new OndaDrawer { Title = "Yeni not", Width = 380 };
        drawer.Content.Controls.Add(new OndaTextBox { Label = "Not", Dock = DockStyle.Top });
        drawer.AddButton("Vazgeç", OndaButtonKind.Secondary, (_, _) => drawer.Close());
        drawer.AddButton("Kaydet", OndaButtonKind.Primary, (_, _) =>
        {
            OndaToast.Success("Not kaydedildi.");
            drawer.Close();
        });
        drawer.Show(_stage!.FindForm()!);
    }

    [Senaryo("Sabitle ve boyutlandır", "ShowPinButton ile sabit kipe geçer (sayfa daralır); Resizable ile kenarından sürüklenir.")]
    void Pin()
    {
        var drawer = new OndaDrawer { Title = "Sabitlenebilir panel", Width = 360, ShowPinButton = true, Resizable = true, MinWidth = 280, MaxWidth = 600 };
        drawer.PinnedChanged += (_, _) => OndaToast.Info(drawer.Pinned ? "Sabitlendi" : "Sabitleme kalktı");
        drawer.Show(_stage!.FindForm()!);
    }

    [Senaryo("Kapanmayı engelle", "Closing olayında Cancel = true; CloseOnOutsideClick ve CloseOnEscape de kapatılabilir.")]
    void Cancel()
    {
        var drawer = new OndaDrawer { Title = "Zorunlu form", Width = 360, CloseOnOutsideClick = false, CloseOnEscape = false };
        drawer.Closing += (_, e) =>
        {
            e.Cancel = !OndaMessageBox.Ask(_stage!.FindForm(), "Kapatılsın mı?");
        };
        drawer.Show(_stage!.FindForm()!);
    }
}
