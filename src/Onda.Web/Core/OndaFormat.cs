using System.Globalization;

namespace Onda.Web.Core;

/// <summary>Türkçe sayı, para ve tarih biçimleri (ekranda ve Excel'de aynı görünür).</summary>
public static class OndaFormat
{
    public static readonly CultureInfo Tr = CreateTr();

    /// <summary>
    /// Türkçe kültür. Kültür verisi olmayan ortamlarda (ör. InvariantGlobalization açık WebAssembly)
    /// aynı biçimler elle kurulur; böylece bileşenler her yerde aynı görünür.
    /// </summary>
    static CultureInfo CreateTr()
    {
        try { return CultureInfo.GetCultureInfo("tr-TR"); }
        catch (CultureNotFoundException) { }
        var c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        var n = c.NumberFormat;
        n.NumberDecimalSeparator = ","; n.NumberGroupSeparator = ".";
        n.CurrencyDecimalSeparator = ","; n.CurrencyGroupSeparator = ".";
        n.PercentDecimalSeparator = ","; n.PercentGroupSeparator = ".";
        var d = c.DateTimeFormat;
        string[] months = ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık", ""];
        d.MonthNames = months; d.MonthGenitiveNames = months;
        string[] shortMonths = ["Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara", ""];
        d.AbbreviatedMonthNames = shortMonths; d.AbbreviatedMonthGenitiveNames = shortMonths;
        d.DayNames = ["Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"];
        d.AbbreviatedDayNames = ["Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt"];
        d.ShortestDayNames = ["Pz", "Pt", "Sa", "Ça", "Pe", "Cu", "Ct"];
        d.FirstDayOfWeek = DayOfWeek.Monday;
        d.ShortDatePattern = "dd.MM.yyyy"; d.LongDatePattern = "d MMMM yyyy dddd"; d.ShortTimePattern = "HH:mm"; d.LongTimePattern = "HH:mm:ss";
        return CultureInfo.ReadOnly(c);
    }

    public static string Money(decimal value, int decimals = 2) => value.ToString("N" + decimals, Tr) + " ₺";

    public static string MoneyShort(decimal value)
    {
        var abs = Math.Abs(value);
        if (abs >= 1_000_000) return (value / 1_000_000m).ToString("0.##", Tr) + " Mn ₺";
        if (abs >= 10_000) return (value / 1_000m).ToString("0.#", Tr) + " B ₺";
        return value.ToString("N0", Tr) + " ₺";
    }

    public static string Number(decimal value, int decimals = 0) => value.ToString("N" + decimals, Tr);

    public static string Percent(double ratio, int decimals = 0) => "%" + (ratio * 100).ToString("N" + decimals, Tr);

    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Tr);

    public static string Date(DateOnly value) => value.ToString("dd.MM.yyyy", Tr);

    public static string DateTimeText(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", Tr);

    public static string Time(DateTime value) => value.ToString("HH:mm", Tr);

    public static string DayLong(DateOnly value) => value.ToString("d MMMM dddd", Tr);

    public static string Initials(string? name)
    {
        var parts = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpper(Tr),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpper(Tr),
        };
    }
}
