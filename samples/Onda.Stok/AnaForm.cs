namespace Onda.Stok;

/// <summary>Ana pencere: solda yan menü, sağda sayfalar.</summary>
public partial class AnaForm : OndaForm
{
    readonly Dictionary<string, SayfaTabani> _sayfalar = new();

    /// <summary>Ana pencereyi kurar.</summary>
    public AnaForm()
    {
        InitializeComponent();
        TitleIcon = OndaIcons.Package;

        var urunler = new OndaMenuItem("Ürünler", OndaIcons.Package, "urunler") { Badge = "40" };
        menu.Items.Add(OndaMenuItem.Header("Depo"));
        menu.Items.Add(urunler);
        menu.Items.Add(new OndaMenuItem("Hareketler", OndaIcons.Sync, "hareketler"));
        menu.Items.Add(OndaMenuItem.Header("Sistem"));
        menu.Items.Add(new OndaMenuItem("Ayarlar", OndaIcons.Settings, "ayarlar"));

        _sayfalar["urunler"] = new UrunlerSayfasi();
        _sayfalar["hareketler"] = new HareketlerSayfasi();
        _sayfalar["ayarlar"] = new AyarlarSayfasi();
        foreach (var s in _sayfalar.Values)
        {
            s.Visible = false;
            pnlIcerik.Controls.Add(s);
        }

        menu.SelectedChanged += (_, _) => Git(menu.SelectedItem?.Tag as string);

        if (Program.Shots)
        {
            // ekran görüntüsü kipi: pencere ekranın dışında açılır, kullanıcının işini bölmez
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-4000, 0);
            ShowInTaskbar = false;
        }
        else
        {
            OndaPersist.Attach(this, "ana");
            if (Ayar.Rtl) YonUygula(true);
        }
        menu.SelectedItem = urunler;
    }

    /// <summary>Bir sayfayı gösterir.</summary>
    public void Git(string? anahtar)
    {
        if (anahtar == null || !_sayfalar.TryGetValue(anahtar, out var sayfa)) return;
        var item = menu.Items.FirstOrDefault(i => i.Tag as string == anahtar);
        if (item != null && menu.SelectedItem != item) { menu.SelectedItem = item; return; }
        pnlIcerik.SuspendLayout();
        foreach (var s in _sayfalar.Values) s.Visible = s == sayfa;
        pnlIcerik.ResumeLayout();
        sayfa.YonDenetle();
        sayfa.Gosterildi();
    }

    /// <summary>Bir sayfa nesnesini döner (ekran görüntüsü ve sayfalar arası çağrı için).</summary>
    public T Sayfa<T>(string anahtar) where T : SayfaTabani => (T)_sayfalar[anahtar];

    /// <summary>Yan menüdeki ürün sayısı rozetini günceller.</summary>
    public void UrunSayisi(int adet)
    {
        var item = menu.Items.FirstOrDefault(i => i.Tag as string == "urunler");
        if (item != null) { item.Badge = adet.ToString(); menu.Invalidate(); }
    }

    /// <summary>Pencereyi sağdan sola (RTL) ya da soldan sağa çevirir.</summary>
    public void YonUygula(bool rtl)
    {
        SuspendLayout();
        RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
        RightToLeftLayout = rtl;
        ResumeLayout(true);
        Invalidate(true);
    }

    /// <inheritdoc />
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* simge zorunlu değil */ }
        if (Program.Shots) { await EkranGoruntuleri.Calistir(this, Program.ShotsDir!); return; }
        await Sayfa<UrunlerSayfasi>("urunler").YukleAsync();
    }
}
