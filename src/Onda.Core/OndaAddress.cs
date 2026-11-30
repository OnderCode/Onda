using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>Türkiye adresi: il, ilçe, mahalle, cadde/sokak/numara ve posta kodu.</summary>
public sealed class OndaAddress
{
    /// <summary>İl adı.</summary>
    public string Province { get; set; } = "";
    /// <summary>İlçe adı.</summary>
    public string District { get; set; } = "";
    /// <summary>Mahalle ya da semt.</summary>
    public string Neighborhood { get; set; } = "";
    /// <summary>Cadde, sokak, bina ve daire numarası.</summary>
    public string AddressLine { get; set; } = "";
    /// <summary>5 haneli posta kodu.</summary>
    public string PostalCode { get; set; } = "";

    /// <summary>Bütün alanlar boş mu?</summary>
    public bool IsEmpty =>
        Blank(Province) && Blank(District) && Blank(Neighborhood) && Blank(AddressLine) && Blank(PostalCode);

    /// <summary>Plaka kodu (il bulunamazsa null).</summary>
    public int? ProvinceCode => OndaTurkey.FindProvince(Province)?.Code;

    static bool Blank(string? s) => string.IsNullOrWhiteSpace(s);

    /// <summary>
    /// Tek satır adres: "Atatürk Bulvarı No: 12, Kızılay Mah., Çankaya / Ankara 06420".
    /// Boş parçalar atlanır; mahalle adı zaten "Mah."/"Mahallesi" ile bitiyorsa ek eklenmez.
    /// </summary>
    public override string ToString()
    {
        var parts = new List<string>(3);
        string line = (AddressLine ?? "").Trim();
        if (line.Length > 0) parts.Add(line);

        string nb = (Neighborhood ?? "").Trim();
        if (nb.Length > 0)
        {
            string f = OndaText.Fold(nb);
            bool has = f.EndsWith("mah.", StringComparison.Ordinal) || f.EndsWith("mah", StringComparison.Ordinal) ||
                       f.EndsWith("mahallesi", StringComparison.Ordinal);
            parts.Add(has ? nb : nb + " " + OndaStrings.Current.AddressNeighborhoodSuffix);
        }

        string d = (District ?? "").Trim(), p = (Province ?? "").Trim(), pc = (PostalCode ?? "").Trim();
        string loc = d.Length > 0 && p.Length > 0 ? d + " / " + p : d.Length > 0 ? d : p;
        string tail = pc.Length > 0 ? (loc.Length > 0 ? loc + " " + pc : pc) : loc;
        if (tail.Length > 0) parts.Add(tail);

        return string.Join(", ", parts);
    }
}
