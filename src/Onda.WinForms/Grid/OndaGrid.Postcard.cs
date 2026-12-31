namespace Onda;

/// <summary>Tablonun seçili satırları resme çeviren parçaya (<see cref="OndaPostcard"/>) sorduğu yer.</summary>
internal interface IOndaGridPostcard
{
    /// <summary>Tuş resim önizlemesi içinse true: tablo başka bir şey yapmaz.</summary>
    bool KeyDown(KeyEventArgs e);
}

public partial class OndaGrid
{
    IOndaGridPostcard? _postcard;

    internal void AttachPostcard(IOndaGridPostcard p) => _postcard = p;

    internal void DetachPostcard(IOndaGridPostcard p) { if (_postcard == p) _postcard = null; }

    /// <summary>Ekranda görünen kolonlar, ekrandaki sırayla.</summary>
    internal IReadOnlyList<OndaGridColumn> ShownColumns => VisCols;

    /// <summary>Verilen kayıtların toplamı, alt satırdaki toplamla aynı biçimde.</summary>
    internal string TotalText(OndaGridColumn col, IEnumerable<object> items)
    {
        double sum = items.Sum(it => ToDouble(GetValue(col, it)) ?? 0);
        object boxed = col.Kind == OndaColumnKind.Money || col.Format == "N2" ? (object)(decimal)sum : sum;
        return FormatValue(col, boxed);
    }
}
