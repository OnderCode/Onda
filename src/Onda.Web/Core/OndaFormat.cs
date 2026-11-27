using System.Globalization;

namespace Onda.Web.Core;

/// <summary>
/// Türkçe sayı, para ve tarih biçimleri (ekranda ve Excel'de aynı görünür).
/// Uygulama ortak <see cref="Onda.OndaFormat"/>'tadır (Onda.Core); bu sınıf geriye dönük uyumluluk içindir.
/// </summary>
public static class OndaFormat
{
    public static readonly CultureInfo Tr = Onda.OndaFormat.Tr;

    public static string Money(decimal value, int decimals = 2) => Onda.OndaFormat.Money(value, decimals);

    public static string MoneyShort(decimal value) => Onda.OndaFormat.MoneyShort(value);

    public static string Number(decimal value, int decimals = 0) => Onda.OndaFormat.Number(value, decimals);

    public static string Percent(double ratio, int decimals = 0) => Onda.OndaFormat.Percent(ratio, decimals);

    public static string Date(DateTime value) => Onda.OndaFormat.Date(value);

    public static string Date(DateOnly value) => Onda.OndaFormat.Date(value);

    public static string DateTimeText(DateTime value) => Onda.OndaFormat.DateTimeText(value);

    public static string Time(DateTime value) => Onda.OndaFormat.Time(value);

    public static string DayLong(DateOnly value) => Onda.OndaFormat.DayLong(value);

    public static string Initials(string? name) => Onda.OndaFormat.Initials(name);
}
