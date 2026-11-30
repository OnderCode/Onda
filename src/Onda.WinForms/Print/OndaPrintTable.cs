using System.Globalization;

namespace Onda;

/// <summary>Yazdırılacak tablonun bir kolonu.</summary>
public sealed class OndaPrintColumn
{
    /// <summary>Boş kolon oluşturur.</summary>
    public OndaPrintColumn() { }

    /// <summary>Kolonu oluşturur.</summary>
    /// <param name="header">Başlık metni.</param>
    /// <param name="width">Oransal genişlik (kolonlar arasında paylaşılır).</param>
    /// <param name="align">Hizalama; boşsa sayılar sağa, diğerleri sola.</param>
    /// <param name="format">.NET biçim dizesi ("N2", "dd.MM.yyyy"…).</param>
    public OndaPrintColumn(string header, float width = 1f, HorizontalAlignment? align = null, string? format = null)
    {
        Header = header; Width = width; Align = align; Format = format;
    }

    /// <summary>Başlık metni.</summary>
    public string Header { get; set; } = "";

    /// <summary>Oransal genişlik: kolonlar sayfa genişliğini bu oranlarla paylaşır (varsayılan 1).</summary>
    public float Width { get; set; } = 1f;

    /// <summary>Hizalama. Boşsa sayısal değerler sağa, diğerleri sola yaslanır.</summary>
    public HorizontalAlignment? Align { get; set; }

    /// <summary>.NET biçim dizesi (ör. "N2", "dd.MM.yyyy"). Metin hücrelerine uygulanmaz.</summary>
    public string? Format { get; set; }
}

/// <summary>Yazdırılacak tablo: kolonlar, satırlar ve isteğe bağlı toplam satırı.</summary>
public sealed class OndaPrintTable
{
    /// <summary>Kolonlar.</summary>
    public List<OndaPrintColumn> Columns { get; } = new();

    /// <summary>Satırlar; her satır kolon sayısı kadar hücre içerir (eksikler boş sayılır).</summary>
    public List<object?[]> Rows { get; } = new();

    /// <summary>Tablonun altında kalın çizgiyle gösterilen toplam satırı (isteğe bağlı).</summary>
    public object?[]? TotalsRow { get; set; }

    /// <summary>Tek sıralı satırları hafif gri boyar.</summary>
    public bool Zebra { get; set; } = true;

    /// <summary>Tablo sayfalara bölününce başlık satırı her sayfada yinelenir.</summary>
    public bool RepeatHeader { get; set; } = true;

    /// <summary>Kolon ekler.</summary>
    public OndaPrintTable AddColumn(string header, float width = 1f, HorizontalAlignment? align = null, string? format = null)
    {
        Columns.Add(new OndaPrintColumn(header, width, align, format));
        return this;
    }

    /// <summary>Satır ekler.</summary>
    public OndaPrintTable AddRow(params object?[] cells)
    {
        Rows.Add(cells ?? Array.Empty<object?>());
        return this;
    }

    // ---------------- Biçimleme (iç) ----------------

    internal static bool IsNumeric(object? v) => v is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;

    /// <summary>Hücrenin yazdırılacak metni.</summary>
    internal string CellText(int col, object? v)
    {
        if (v is null or DBNull) return "";
        string? fmt = col >= 0 && col < Columns.Count ? Columns[col].Format : null;
        var cul = CultureInfo.CurrentCulture;
        if (fmt != null && v is IFormattable f) return f.ToString(fmt, cul);
        return v switch
        {
            DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("dd.MM.yyyy", cul) : d.ToString("dd.MM.yyyy HH:mm", cul),
            bool b => b ? OndaStrings.Current.Yes : OndaStrings.Current.No,
            double or float or decimal => ((IFormattable)v).ToString("#,0.##", cul),
            IFormattable x => x.ToString(null, cul),
            _ => v.ToString() ?? "",
        };
    }

    /// <summary>Kolonun etkin hizalaması: açıkça verilmişse o, yoksa sayılar sağa. Değer, o kolondaki ilk dolu hücredir.</summary>
    internal HorizontalAlignment AlignOf(int col)
    {
        var c = Columns[col];
        if (c.Align is { } a) return a;
        foreach (var r in Rows)
            if (col < r.Length && r[col] is { } v and not DBNull) return IsNumeric(v) ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        return HorizontalAlignment.Left;
    }
}
