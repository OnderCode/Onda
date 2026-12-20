using System;
using System.Collections.Generic;

namespace Onda;

/// <summary>
/// Tablo biçimli içe aktarma verisi: CSV ve Excel okuyucularının ortak sonucu.
/// Hücre değerleri metin, sayı (<see cref="double"/>), <see cref="bool"/>, <see cref="DateTime"/> ya da null (boş) olabilir.
/// </summary>
public sealed class OndaTable
{
    /// <summary>Tabloyu oluşturur. Her satırın uzunluğu başlık sayısına eşitlenir (eksikler boş, fazlalar kesilmez; başlıklar genişletilir).</summary>
    public OndaTable(IReadOnlyList<string> headers, IReadOnlyList<object?[]> rows)
    {
        if (headers == null) throw new ArgumentNullException(nameof(headers));
        if (rows == null) throw new ArgumentNullException(nameof(rows));
        int width = headers.Count;
        foreach (var r in rows) if (r.Length > width) width = r.Length;

        var h = new string[width];
        for (int i = 0; i < width; i++)
            h[i] = i < headers.Count && !string.IsNullOrWhiteSpace(headers[i]) ? headers[i].Trim() : OndaStrings.Current.ImportColumnName(i + 1);
        Headers = h;

        var list = new List<object?[]>(rows.Count);
        foreach (var r in rows)
        {
            if (r.Length == width) { list.Add(r); continue; }
            var copy = new object?[width];
            Array.Copy(r, copy, r.Length);
            list.Add(copy);
        }
        Rows = list;
    }

    /// <summary>Sütun başlıkları (boş olanlar "Sütun N" olarak doldurulur).</summary>
    public IReadOnlyList<string> Headers { get; }

    /// <summary>Veri satırları (başlık satırı hariç); her satır <see cref="Headers"/> kadar hücre içerir.</summary>
    public IReadOnlyList<object?[]> Rows { get; }

    /// <summary>Sütun sayısı.</summary>
    public int ColumnCount => Headers.Count;

    /// <summary>Hücrenin metin karşılığı (invariant kültür; boş hücre "").</summary>
    public static string CellText(object? value) => value switch
    {
        null => "",
        string s => s,
        double d => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        DateTime dt => dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : dt.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
