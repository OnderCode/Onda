namespace Onda.Stok;

/// <summary>Ürün ekleme/düzenleme penceresi: OndaFormLayout alanları BindingSource üzerinden ürüne bağlıdır.</summary>
public partial class UrunForm : OndaForm
{
    /// <summary>Tasarımcı için.</summary>
    public UrunForm() : this(new Urun(), true, false) { }

    /// <summary>Verilen ürünü (genellikle bir kopyasını) düzenler.</summary>
    public UrunForm(Urun urun, bool yeni, bool rtl)
    {
        InitializeComponent();
        Resizable = false;
        ShowMaximizeButton = false;
        ShowMinimizeButton = false;
        DimOwner = true;
        AnimateOpen = true;
        CloseOnEscape = true;
        Text = yeni ? "Yeni ürün" : "Ürünü düzenle";
        foreach (var k in new[] { "Kırtasiye", "Ofis mobilyası", "Bilgisayar aksesuarı", "Temizlik", "Ambalaj", "Mutfak", "Elektrik", "El aletleri" })
            cmbKategori.Items.Add(k);
        urunKaynak.DataSource = urun;
        if (rtl)
        {
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Yon.Aynala(this);
        }
    }

    void btnKaydet_Click(object sender, EventArgs e)
    {
        if (!formLayout.ValidateAll())
        {
            OndaToast.Warning("Zorunlu alanları doldurun.", "Eksik bilgi");
            return;
        }
        urunKaynak.EndEdit();
        DialogResult = DialogResult.OK;
    }
}
