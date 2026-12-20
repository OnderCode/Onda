namespace Onda.Stok;

/// <summary>
/// Sağdan sola (RTL) yardımcısı: RightToLeft = Yes olduğunda yerleşimi (Dock) pencere kendisi çevirir, ancak Designer'da mutlak
/// konumla yazılmış kontrolleri çevirmez. Bu yardımcı o kontrolleri kapsayıcı genişliğine göre aynalar ve Anchor'ı çevirir.
/// </summary>
static class Yon
{
    /// <summary>Kapsayıcının doğrudan çocuklarını (ve kartların içini) aynalar; iki kez çağrılırsa eski haline döner.</summary>
    public static void Aynala(Control kok)
    {
        int genislik = kok.ClientSize.Width;
        foreach (Control c in kok.Controls)
        {
            if (c.Dock == DockStyle.None)
            {
                c.Left = genislik - c.Left - c.Width;
                c.Anchor = Cevir(c.Anchor);
            }
            // kartların içi de mutlak konumlu; OndaFormLayout, OndaGrid gibi kendi yönünü yöneten kontrollere girilmez
            if (c is OndaCard) Aynala(c);
        }
    }

    static AnchorStyles Cevir(AnchorStyles a)
    {
        bool sol = a.HasFlag(AnchorStyles.Left), sag = a.HasFlag(AnchorStyles.Right);
        a &= ~(AnchorStyles.Left | AnchorStyles.Right);
        if (sol) a |= AnchorStyles.Right;
        if (sag) a |= AnchorStyles.Left;
        return a;
    }
}
