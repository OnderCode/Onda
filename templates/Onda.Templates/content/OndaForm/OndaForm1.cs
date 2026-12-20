using Onda;

namespace OndaNamespace;

/// <summary>Kayıt formu. Alanları tasarımcıda form yerleşiminin akıllı etiketinden (sağ üstteki ok) "Sınıftan form alanlarını üret" ile ekleyin.</summary>
public partial class OndaForm1 : OndaForm
{
    public OndaForm1()
    {
        InitializeComponent();
    }

    private void btnKaydet_Click(object? sender, EventArgs e)
    {
        if (!formLayout.ValidateAll()) return;
        DialogResult = DialogResult.OK;
        Close();
    }
}
