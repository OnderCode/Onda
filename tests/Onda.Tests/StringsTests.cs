using System.Reflection;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaStrings: varsayılan Türkçe, hazır İngilizce, tek metin değiştirme.</summary>
/// <remarks>Genel OndaStrings.Current'ı geçici olarak değiştirdiği için paralel koşmaz (Türkçe metin bekleyen testler ara sıra bozuluyordu).</remarks>
[Collection("Motion")]
public class StringsTests
{
    static IEnumerable<PropertyInfo> TextProps() =>
        typeof(OndaStrings).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(string));

    [Fact]
    public void Default_IsTurkish()
    {
        var s = OndaStrings.Turkish();
        Assert.Equal("Kaydet", s.Save);
        Assert.Equal("1.250 kayıt", string.Format(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), s.RecordsFormat, 1250));
    }

    [Fact]
    public void DefaultLanguage_FollowsUiCulture()
    {
        var tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        Assert.Equal(OndaStrings.Turkish().Save, OndaStrings.ForCulture(tr).Save);
        foreach (var name in new[] { "en-US", "de-DE", "ar-SA", "" })
            Assert.Equal(OndaStrings.English().Save, OndaStrings.ForCulture(System.Globalization.CultureInfo.GetCultureInfo(name)).Save);
    }

    [Fact]
    public void Culture_FollowsLanguageOfTexts()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            Assert.Equal("en-US", OndaStrings.English().GetCulture().Name);           // İngilizce metnin yanında "Oca" çıkmasın
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-GB");
            Assert.Equal("en-GB", OndaStrings.English().GetCulture().Name);           // aynı dil: kullanıcının bölgesi
            Assert.Equal(",", OndaStrings.Turkish().GetCulture().NumberFormat.NumberDecimalSeparator);
            var de = OndaStrings.English(); de.CultureName = "de-DE";
            Assert.Equal("de-DE", de.GetCulture().Name);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
        Assert.Equal("%25", OndaStrings.Format(OndaStrings.Turkish().PercentFormat, "25"));
        Assert.Equal("25%", OndaStrings.Format(OndaStrings.English().PercentFormat, "25"));
    }

    [Fact]
    public void UseTurkish_SetsCurrent()
    {
        var old = OndaStrings.Current;
        try
        {
            OndaStrings.Current = OndaStrings.English();
            OndaStrings.UseTurkish();
            Assert.Equal("Kaydet", OndaStrings.Current.Save);
        }
        finally { OndaStrings.Current = old; }
    }

    [Fact]
    public void English_FillsEveryText()
    {
        var tr = OndaStrings.Turkish();
        var en = OndaStrings.English();
        foreach (var p in TextProps())
        {
            var v = (string)p.GetValue(en)!;
            Assert.False(string.IsNullOrWhiteSpace(v), p.Name);
        // Aynı kalabilecekler dışında her metin çevrilmiş olmalı (yazıyla tutar kelimeleri Türkçe sayı adlarıdır)
            if (p.Name is not ("Excel" or "PivotA11yName" or "TagBoxEnterKey" or "RewindUpdatedFormat" or "PeekBlank" or "StampThereFormat" or "StampMoreFormat") && !p.Name.StartsWith("ReportWords", StringComparison.Ordinal)) Assert.NotEqual((string)p.GetValue(tr)!, v);
        }
        Assert.Equal(7, en.DayNamesShort.Length);
    }

    [Fact]
    public void Formats_HaveTheirPlaceholders()
    {
        foreach (var s in new[] { OndaStrings.Turkish(), OndaStrings.English() })
        {
            Assert.Contains("{0", s.RecordsFormat);
            Assert.Contains("{1", s.FilteredRecordsFormat);
            Assert.Contains("{0", s.ChangesFormat);
            Assert.Contains("{0", s.DateMinFormat);
            Assert.Contains("{0", s.DateMaxFormat);
            Assert.Contains("{0}", s.NoMatchesForFormat);
        }
    }

    [Fact]
    public void With_ChangesOnlyTheCopy()
    {
        var baseline = OndaStrings.Turkish();
        var custom = baseline.With(s => { s.Save = "Kaydet ve kapat"; s.DayNamesShort[0] = "Pzt"; });
        Assert.Equal("Kaydet ve kapat", custom.Save);
        Assert.Equal("Kaydet", baseline.Save);
        Assert.Equal("Pt", baseline.DayNamesShort[0]);
        Assert.Equal("Pzt", custom.DayNamesShort[0]);
    }

    [Fact]
    public void Current_NullFallsBackToUiCulture()
    {
        var old = OndaStrings.Current;
        var ui = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            // Makinenin dilinden bağımsız: kültür testte verilir (CI İngilizce Windows'ta koşar)
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("tr-TR");
            OndaStrings.Current = null!;
            Assert.Equal("Kaydet", OndaStrings.Current.Save);
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
            OndaStrings.Current = null!;
            Assert.Equal("Save", OndaStrings.Current.Save);
            OndaStrings.Current = OndaStrings.English();
            Assert.Equal("Warning", OndaMessageBox.DefaultTitle(OndaMessageKind.Warning));
            Assert.Equal("Save", OndaActions.Get(OndaAction.Save).Text);
        }
        finally { OndaStrings.Current = old; System.Globalization.CultureInfo.CurrentUICulture = ui; }
    }
}
