namespace Onda.Atolye.Samples;

sealed class AddressPickerSample : Sample<OndaAddressPicker>
{
    public override string Title => "Adres seçici";
    public override string Group => "Giriş alanları";
    public override string Summary => "İl, ilçe, mahalle, açık adres ve posta kodunu birlikte alan bileşen. İl ve ilçe listeleri hazırdır; cari, teslimat ve fatura adreslerinde kullanılır.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "Value", "AddressLayout", "Required", "ShowNeighborhood", "ShowPostalCode", "ReadOnly" };

    protected override OndaAddressPicker Create(OndaPanel stage)
    {
        var picker = new OndaAddressPicker
        {
            Location = new Point(24, 24),
            Width = 560,
        };
        stage.Controls.Add(picker);
        return picker;
    }

    [Senaryo("Adresi oku ve yaz", "Value bir OndaAddress nesnesidir; il, ilçe, mahalle, açık adres ve posta kodunu taşır.")]
    void ReadWrite()
    {
        C.Value = new OndaAddress
        {
            Province = "Ankara",
            District = "Çankaya",
            Neighborhood = "Kızılay",
            AddressLine = "Atatürk Bulvarı No: 12",
            PostalCode = "06420",
        };
        OndaToast.Info(C.Value.ToString(), "Adres");
    }

    [Senaryo("Adres değişince", "AddressChanged her alan değişiminde tetiklenir; il değişince ilçe sıfırlanır.")]
    void AddressChangedEvent()
    {
        C.AddressChanged += (s, e) =>
            OndaToast.Info($"{C.Province} / {C.District}", "Değişti");
        OndaToast.Success("Şimdi bir il ve ilçe seçin.");
    }

    [Senaryo("İl ve ilçeyi ayrı oku", "Province, District ve ProvinceCode (plaka kodu) tek tek okunur.")]
    void ReadParts()
    {
        C.Province = "İzmir";
        C.District = "Karşıyaka";
        OndaToast.Info($"{C.Province}, {C.District}, plaka kodu: {C.ProvinceCode}", "Parçalar");
    }

    [Senaryo("Mahalle önerileri", "NeighborhoodProvider il ve ilçeye göre mahalle listesi döner; kendi veritabanınızı bağlarsınız.")]
    void NeighborhoodSuggestions()
    {
        C.NeighborhoodProvider = (il, ilce) => ilce == "Çankaya"
            ? new[] { "Kızılay", "Çayyolu", "Bahçelievler", "Oran" }
            : Array.Empty<string>();
        C.Province = "Ankara";
        C.District = "Çankaya";
        OndaToast.Info("Mahalle kutusunu açıp önerilere bakın.");
    }

    [Senaryo("Zorunlu alan ve boş kontrolü", "Required alanları zorunlu işaretler; Value.IsEmpty kaydetmeden önce adresin boş olup olmadığını söyler.")]
    void RequiredCheck()
    {
        C.Value = new OndaAddress();
        C.Required = true;
        if (C.Value.IsEmpty) OndaToast.Warning("Adres boş, kaydedilemez.", "Eksik adres");
    }

    [Senaryo("Yerleşim ve alan seçenekleri", "AddressLayout (Stacked, Compact, Inline) düzeni; ShowNeighborhood ve ShowPostalCode alanları açıp kapatır.")]
    void LayoutOptions()
    {
        C.AddressLayout = OndaAddressLayout.Compact;
        C.ShowPostalCode = false;
    }
}
