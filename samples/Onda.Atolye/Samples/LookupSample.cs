namespace Onda.Atolye.Samples;

sealed class LookupSample : Sample<OndaLookup>
{
    sealed record Musteri(string Kod, string Unvan, string Sehir, decimal Bakiye);

    static readonly Musteri[] Musteriler =
    {
        new("M001", "Ege Yapı Ltd.", "İzmir", 125000m),
        new("M002", "Kuzey Gıda A.Ş.", "Samsun", 48200m),
        new("M003", "Başkent Kırtasiye", "Ankara", 9300m),
        new("M004", "Akdeniz Turizm", "Antalya", 76400m),
        new("M005", "Marmara Lojistik", "Bursa", 215000m),
    };

    public override string Title => "Arama listesi";
    public override string Group => "Giriş alanları";
    public override string Summary => "Yazdıkça süzülen açılır liste. Düz liste ya da çok kolonlu tablo gösterebilir; müşteri, ürün ve cari seçiminde kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Label", "DataSource", "DisplayMember", "ValueMember", "SelectedValue", "PopupWidth", "Placeholder" };

    protected override OndaLookup Create(OndaPanel stage)
    {
        var lookup = new OndaLookup
        {
            Label = "Şehir",
            Placeholder = "Yazın: iz, ant...",
            DataSource = new[] { "Ankara", "Antalya", "Bursa", "İstanbul", "İzmir", "Samsun" },
            Location = new Point(24, 24),
            Width = 280,
        };
        stage.Controls.Add(lookup);
        return lookup;
    }

    [Senaryo("Seçimi oku ve yaz", "SelectedItem seçilen nesneyi verir; atandığında kutu o öğeyi gösterir.")]
    void ReadWrite()
    {
        C.SelectedItem = "İzmir";
        OndaToast.Info($"SelectedItem: {C.SelectedItem}", "Seçim");
    }

    [Senaryo("Seçim değişince", "SelectedValueChanged liste seçiminde tetiklenir.")]
    void SelectionChanged()
    {
        C.SelectedValueChanged += (s, e) => OndaToast.Info($"Seçilen: {C.SelectedItem ?? "(yok)"}", "Değişti");
        OndaToast.Success("Şimdi listeden bir şehir seçin.");
    }

    [Senaryo("Nesne listesi bağla", "DataSource nesne listesi alır; DisplayMember görünen, ValueMember anahtar alanı belirler.")]
    void BindObjects()
    {
        C.Label = "Müşteri";
        C.DisplayMember = "Unvan";
        C.ValueMember = "Kod";
        C.DataSource = Musteriler;
        C.SelectedValue = "M002";
        OndaToast.Info($"SelectedValue: {C.SelectedValue}", "Anahtar");
    }

    [Senaryo("Çok kolonlu açılır liste", "Columns doluysa açılan liste tablo olur; PopupWidth tablonun genişliğini ayarlar.")]
    void MultiColumn()
    {
        C.Label = "Müşteri";
        C.DisplayMember = "Unvan";
        C.ValueMember = "Kod";
        C.PopupWidth = 560;
        C.Columns.Clear();
        C.Columns.Add(new OndaGridColumn("Kod", "Kod", 80));
        C.Columns.Add(new OndaGridColumn("Unvan", "Unvan", 200));
        C.Columns.Add(new OndaGridColumn("Sehir", "Şehir", 110));
        C.Columns.Add(new OndaGridColumn("Bakiye", "Bakiye", 120, OndaColumnKind.Money));
        C.DataSource = Musteriler;
    }

    [Senaryo("Zorunlu seçim ve hata", "Required ile işaretlenir; ValidateInput seçim yoksa hata gösterir.")]
    void RequiredAndError()
    {
        C.Required = true;
        C.SelectedItem = null;
        C.ValidateInput();
    }

    [Senaryo("Görünüm seçenekleri", "Icon, ShowClearButton ve MaxVisibleRows kutuyu ve açılan listeyi düzenler.")]
    void LookOptions()
    {
        C.Icon = "";
        C.ShowClearButton = true;
        C.MaxVisibleRows = 4;
    }
}
