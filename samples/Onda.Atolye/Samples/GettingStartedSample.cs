namespace Onda.Atolye.Samples;

sealed class GettingStartedSample : ActionSample
{
    OndaPanel _stage = null!;

    public override string Title => "İlk uygulama";
    public override string Group => "Başlarken";
    public override string Summary => "Onda'yla sıfırdan bir ekran: paketi ekleyin, formu OndaForm'dan türetin, yan menü ve sayfaları yerleştirin. Senaryoları sırayla uygulayın; her adımın kodu aşağıda.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaForm);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    [Senaryo("1. Paketi ekleyin", "Onda tek bir NuGet paketidir; başka bağımlılığı yoktur. .NET Framework 4.8, .NET 8 ve .NET 10 desteklenir.")]
    void Install()
    {
        // Komut satırında, proje klasöründe:
        //   dotnet add package Onda.WinForms
        // ya da hazır şablonla yeni proje:
        //   dotnet new install Onda.Templates
        //   dotnet new onda-app -n Firmam
        // Kod dosyalarının başına: using Onda;
        OndaToast.Info("Paket eklendikten sonra araç kutusunda Onda kontrolleri görünür.", "Kurulum");
    }

    [Senaryo("2. Formu OndaForm'dan türetin", "OndaForm kendi başlık çubuğunu çizer, tema ve koyu kip ile uyumludur. Form yerine OndaForm yazmanız yeterli.")]
    void FirstForm()
    {
        var form = new OndaForm
        {
            Text = "Firmam — Muhasebe",
            Size = new Size(900, 560),
            StartPosition = FormStartPosition.CenterParent,
        };
        form.Show(_stage.FindForm());
    }

    [Senaryo("3. Yan menü ve sayfalar", "Solda OndaSideMenu, sağda sayfaların gösterildiği bir OndaPanel. Menüde öğe seçilince Tag'e göre sayfa değişir.")]
    void MenuAndPages()
    {
        var form = new OndaForm { Text = "Firmam", Size = new Size(1000, 620), StartPosition = FormStartPosition.CenterParent };
        var host = new OndaPanel { Dock = DockStyle.Fill, Padding = new Padding(28) };
        var menu = new OndaSideMenu { Title = "Firmam", Subtitle = "Muhasebe" };
        menu.Items.Add(OndaMenuItem.Header("Genel"));
        menu.Items.Add(new OndaMenuItem("Müşteriler", "", "cust"));
        menu.Items.Add(new OndaMenuItem("Faturalar", "", "inv"));

        menu.SelectedChanged += (s, e) =>
        {
            host.Controls.Clear();
            host.Controls.Add(new OndaLabel
            {
                Text = menu.SelectedItem?.Text + " sayfası",
                Style = OndaLabelStyle.Header,
                AutoSize = true,
            });
        };

        form.Controls.Add(host);   // önce Fill
        form.Controls.Add(menu);   // sonra sola yaslanan menü
        form.Show(_stage.FindForm());
        menu.SelectedItem = menu.Items[1];
    }

    [Senaryo("4. Kayıt formu", "Giriş alanlarını OndaFormLayout'a ekleyin: etiketler hizalanır, ValidateAll zorunlu ve hatalı alanları işaretler.")]
    void EntryForm()
    {
        var form = new OndaForm { Text = "Yeni müşteri", Size = new Size(640, 420), StartPosition = FormStartPosition.CenterParent };
        var layout = new OndaFormLayout { Dock = DockStyle.Fill, Columns = 1, Padding = new Padding(24) };
        layout.AddField("Ünvan", new OndaTextBox(), required: true);
        layout.AddField("Vergi no", new OndaTextBox { Kind = OndaInputKind.Vkn });
        layout.AddField("E-posta", new OndaTextBox { Kind = OndaInputKind.Email });
        var save = new OndaButton { Text = "Kaydet", Width = 120 };
        save.Click += (s, e) =>
        {
            if (layout.ValidateAll()) OndaToast.Success("Kaydedildi.");
        };
        layout.AddButtons(save);
        form.Controls.Add(layout);
        form.Show(_stage.FindForm());
    }

    [Senaryo("5. Tema ve vurgu rengi", "OndaTheme.Apply bütün açık pencerelere anında uygulanır. Uygulama açılırken bir kez çağırmanız yeterli.")]
    void Theme()
    {
        OndaTheme.Apply(OndaTheme.Mode == OndaThemeMode.Light ? OndaThemeMode.Dark : OndaThemeMode.Light);
    }
}
