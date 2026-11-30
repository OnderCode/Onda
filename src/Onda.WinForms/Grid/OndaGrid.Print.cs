namespace Onda;

public partial class OndaGrid
{
    /// <summary>Alt satırdaki toplamın ekrandaki biçimiyle metni (başındaki Σ işareti olmadan). Yazdırma bunu kullanır.</summary>
    internal string FormatTotalText(OndaGridColumn col)
    {
        double sum = Sum(col);
        object boxed = col.Kind == OndaColumnKind.Money || col.Format == "N2" ? (object)(decimal)sum : sum;
        return FormatValue(col, boxed);
    }
}
