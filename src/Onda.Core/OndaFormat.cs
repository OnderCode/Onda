using System;
using System.Globalization;

namespace Onda;

/// <summary>Türkçe sayı, para ve tarih biçimleri: ekranda, Excel'de ve raporda aynı görünür.</summary>
public static class OndaFormat
{
    /// <summary>
    /// Türkçe kültür. Kültür verisi olmayan ortamlarda (ör. InvariantGlobalization açık Blazor WebAssembly)
    /// aynı biçimler elle kurulur; böylece bileşenler her yerde aynı görünür.
    /// </summary>
    public static readonly CultureInfo Tr = CreateTr();

    static CultureInfo CreateTr()
    {
        try
        {
            var c = CultureInfo.GetCultureInfo("tr-TR");
            if (c.NumberFormat.NumberDecimalSeparator == ",") return c;   // gerçek kültür verisi var
        }
        catch (CultureNotFoundException) { }

        var x = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        var n = x.NumberFormat;
        n.NumberDecimalSeparator = ","; n.NumberGroupSeparator = ".";
        n.CurrencyDecimalSeparator = ","; n.CurrencyGroupSeparator = ".";
        n.PercentDecimalSeparator = ","; n.PercentGroupSeparator = ".";
        var d = x.DateTimeFormat;
        string[] months = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık", "" };
        d.MonthNames = months; d.MonthGenitiveNames = months;
        string[] shortMonths = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara", "" };
        d.AbbreviatedMonthNames = shortMonths; d.AbbreviatedMonthGenitiveNames = shortMonths;
        d.DayNames = new[] { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
        d.AbbreviatedDayNames = new[] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
        d.ShortestDayNames = new[] { "Pz", "Pt", "Sa", "Ça", "Pe", "Cu", "Ct" };
        d.FirstDayOfWeek = DayOfWeek.Monday;
        d.ShortDatePattern = "dd.MM.yyyy"; d.LongDatePattern = "d MMMM yyyy dddd"; d.ShortTimePattern = "HH:mm"; d.LongTimePattern = "HH:mm:ss";
        return CultureInfo.ReadOnly(x);
    }

    /// <summary>Tutarı Türkçe biçimde yazar, sonuna ₺ ekler: 1.250,50 ₺.</summary>
    public static string Money(decimal value, int decimals = 2) => value.ToString("N" + decimals, Tr) + " ₺";

    /// <summary>Kısa tutar: 1,25 Mn ₺ · 45,3 B ₺ · 9.500 ₺</summary>
    public static string MoneyShort(decimal value)
    {
        var abs = Math.Abs(value);
        if (abs >= 1_000_000) return (value / 1_000_000m).ToString("0.##", Tr) + " Mn ₺";
        if (abs >= 10_000) return (value / 1_000m).ToString("0.#", Tr) + " B ₺";
        return value.ToString("N0", Tr) + " ₺";
    }

    /// <summary>Sayıyı binlik ayırıcılı ve virgüllü yazar: 1.250,5.</summary>
    public static string Number(decimal value, int decimals = 0) => value.ToString("N" + decimals, Tr);

    /// <summary>Oranı yüzde olarak yazar (0,25 → %25).</summary>
    public static string Percent(double ratio, int decimals = 0) => "%" + (ratio * 100).ToString("N" + decimals, Tr);

    /// <summary>Tarihi gg.AA.yyyy biçiminde yazar.</summary>
    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Tr);

    /// <summary>Tarih ve saati gg.AA.yyyy SS:dd biçiminde yazar.</summary>
    public static string DateTimeText(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", Tr);

    /// <summary>Saati SS:dd biçiminde yazar.</summary>
    public static string Time(DateTime value) => value.ToString("HH:mm", Tr);

#if NET6_0_OR_GREATER
    /// <summary>Tarihi gg.AA.yyyy biçiminde yazar.</summary>
    public static string Date(DateOnly value) => value.ToString("dd.MM.yyyy", Tr);

    /// <summary>Tarihi gün ve ay adıyla yazar (örn. 5 Mart Çarşamba).</summary>
    public static string DayLong(DateOnly value) => value.ToString("d MMMM dddd", Tr);
#endif

    /// <summary>Ad soyaddan baş harfler: "Abdurrahman Önder" → "AÖ".</summary>
    public static string Initials(string? name)
    {
        var parts = (name ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0].Substring(0, 1).ToUpper(Tr),
            _ => (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpper(Tr),
        };
    }
}
