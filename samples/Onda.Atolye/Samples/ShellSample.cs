namespace Onda.Atolye.Samples;

sealed class ShellSample : ActionSample
{
    OndaPanel? _stage;

    public override string Title => "Uygulama kabuğu";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Yan menü, sayfalar, geri/ileri geçmişi, kısayollar ve Ctrl+K paleti tek pencerede. Sayfalar AddPage ile eklenir, ilk açılışta oluşturulur.";
    public override string Icon => "\uE80F";
    public override Type ComponentType => typeof(OndaShell);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        base.Build(stage);
    }

    sealed class HomePage : OndaPage
    {
        public HomePage() => Content.Controls.Add(new OndaLabel { Text = "Ana sayfa", Location = new Point(0, 8) });
    }

    sealed class CustomersPage : OndaPage
    {
        public CustomersPage()
        {
            var open = new OndaButton { Text = "12 numaralı müşteriyi aç", Width = 220, Location = new Point(0, 8) };
            open.Click += (_, _) => Shell?.Navigate<CustomerPage>(12);
            Content.Controls.Add(open);
        }
    }

    sealed class CustomerPage : OndaPage
    {
        protected override void OnNavigatedTo(object? parameter) => Title = $"Müşteri {parameter}";
    }

    OndaShell NewShell() => new() { Text = "Örnek", Size = new Size(1000, 660), StartPosition = FormStartPosition.CenterParent };

    [Senaryo("Sayfalı kabuk", "AddGroup menü başlığı, AddPage<T> sayfa ekler. Kısayol tuşu menüden, paletten ve klavyeden çalışır.")]
    void Pages()
    {
        var shell = NewShell();
        shell.AddGroup("Genel");
        shell.AddPage<HomePage>("Ana sayfa", OndaIcons.Home, Keys.F2);
        shell.AddPage<CustomersPage>("Müşteriler", OndaIcons.People, Keys.F3).Badge = "3";
        shell.Show(_stage!.FindForm());
    }

    [Senaryo("Ayrıntı sayfası", "AddDetailPage menüde görünmez; Navigate<T>(değer) ile açılır, başlığında geri düğmesi olur. Alt+Sol da geri döner.")]
    void Detail()
    {
        var shell = NewShell();
        shell.AddPage<CustomersPage>("Müşteriler", OndaIcons.People);
        shell.AddDetailPage<CustomerPage>("Müşteri");
        shell.Show(_stage!.FindForm());
        shell.Navigate<CustomerPage>(7);
    }

    [Senaryo("Yetkiye göre gizleme", "Visible = false: sayfa menüden, paletten ve kısayollardan kalkar, Navigate açmaz.")]
    void Permissions()
    {
        bool isAdmin = false;
        var shell = NewShell();
        shell.AddPage<HomePage>("Ana sayfa", OndaIcons.Home);
        shell.AddPage<CustomersPage>("Kullanıcılar", OndaIcons.Lock).Visible = isAdmin;
        shell.Show(_stage!.FindForm());
    }

    [Senaryo("Komut ekle", "AddCommand: kısayolu pencerenin her yerinde çalışır, Ctrl+K paletinde görünür; inMenu ile yan menüye de eklenir.")]
    void Commands()
    {
        var shell = NewShell();
        shell.AddPage<HomePage>("Ana sayfa", OndaIcons.Home);
        shell.AddCommand("Hakkında", () => OndaMessageBox.Info(shell, "Örnek 1.0"), OndaIcons.Info, Keys.F1, inMenu: true);
        shell.Show(_stage!.FindForm());
    }
}
