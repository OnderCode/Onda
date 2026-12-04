using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Onda;

/// <summary>Filtre satırındaki sayı karşılaştırması: &gt;, &lt;, &gt;=, &lt;=, &lt;&gt;, =.</summary>
public enum OndaCompare
{
    /// <summary>Eşit (=).</summary>
    Equal,
    /// <summary>Eşit değil (<c>&lt;&gt;</c>).</summary>
    NotEqual,
    /// <summary>Büyük (<c>&gt;</c>).</summary>
    Greater,
    /// <summary>Büyük ya da eşit (<c>&gt;=</c>).</summary>
    GreaterOrEqual,
    /// <summary>Küçük (<c>&lt;</c>).</summary>
    Less,
    /// <summary>Küçük ya da eşit (<c>&lt;=</c>).</summary>
    LessOrEqual,
}

/// <summary>Çözülmüş sayısal filtre ifadesi: <c>&gt;1000</c> → (Greater, 1000).</summary>
public readonly struct OndaNumberFilter
{
    public OndaNumberFilter(OndaCompare op, double value) { Op = op; Value = value; }

    /// <summary>Karşılaştırma türü.</summary>
    public OndaCompare Op { get; }
    /// <summary>Karşılaştırılacak sayı.</summary>
    public double Value { get; }

    /// <summary>Değer filtreye uyuyor mu. Boş değer hiçbir sayısal filtreye uymaz.</summary>
    public bool Matches(double? v)
    {
        if (v is null) return false;
        double d = v.Value;
        switch (Op)
        {
            case OndaCompare.Greater: return d > Value;
            case OndaCompare.GreaterOrEqual: return d >= Value;
            case OndaCompare.Less: return d < Value;
            case OndaCompare.LessOrEqual: return d <= Value;
            case OndaCompare.NotEqual: return Math.Abs(d - Value) >= 0.0001;
            default: return Math.Abs(d - Value) < 0.0001;
        }
    }

    public override string ToString() => Op switch
    {
        OndaCompare.Greater => ">", OndaCompare.GreaterOrEqual => ">=", OndaCompare.Less => "<",
        OndaCompare.LessOrEqual => "<=", OndaCompare.NotEqual => "<>", _ => "=",
    } + Value.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Grid filtre satırı ifadelerinin çözümleyicisi.</summary>
public static class OndaFilter
{
    static readonly Regex NumRx = new(@"^\s*(>=|<=|<>|>|<|=)\s*(-?[\d.,]+)\s*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// "&gt;1000", "&lt;&gt; 0", "=12,5" gibi ifadeleri çözer. Sayı, verilen kültürün biçimiyle okunur
    /// (tr-TR'de 1.250,50). İfade sayısal değilse false döner; o zaman metin araması yapılır.
    /// </summary>
    public static bool TryParseNumber(string? text, CultureInfo culture, out OndaNumberFilter filter)
    {
        filter = default;
        var m = NumRx.Match(text ?? "");
        if (!m.Success || !double.TryParse(m.Groups[2].Value, NumberStyles.Number, culture, out var n)) return false;
        var op = m.Groups[1].Value switch
        {
            ">" => OndaCompare.Greater, ">=" => OndaCompare.GreaterOrEqual, "<" => OndaCompare.Less,
            "<=" => OndaCompare.LessOrEqual, "<>" => OndaCompare.NotEqual, _ => OndaCompare.Equal,
        };
        filter = new OndaNumberFilter(op, n);
        return true;
    }
}
