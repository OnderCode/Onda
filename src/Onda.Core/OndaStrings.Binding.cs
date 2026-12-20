namespace Onda;

public sealed partial class OndaStrings
{
    /// <summary>Uzaktan aramalı OndaLookup/OndaComboBox: sonuç beklenirken listede görünen yazı.</summary>
    public string Searching { get; set; } = "Aranıyor…";

    partial void EnglishBinding()
    {
        Searching = "Searching…";
    }
}
