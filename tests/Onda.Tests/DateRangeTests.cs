using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>Tarih aralığı seçici: hazır aralık hesabı, yazı çözümleme, doğrulama ve olaylar. Çizim test edilmez.</summary>
public class DateRangeTests
{
    public DateRangeTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
    }

    sealed class Probe : OndaDateRangePicker
    {
        public void CommitText() => OnInputLeave();
    }

    static readonly DateTime Sat = new(2026, 11, 28); // Cumartesi

    static void Is((DateTime Start, DateTime End) r, string start, string end)
    {
        Assert.Equal(DateTime.Parse(start, CultureInfo.InvariantCulture), r.Start);
        Assert.Equal(DateTime.Parse(end, CultureInfo.InvariantCulture), r.End);
    }

    // ---------------- Compute ----------------

    [Fact]
    public void Compute_AllPresets_OnSaturday()
    {
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Today, Sat), "2026-11-28", "2026-11-28");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Yesterday, Sat), "2026-11-27", "2026-11-27");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisWeek, Sat), "2026-11-23", "2026-11-29");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastWeek, Sat), "2026-11-16", "2026-11-22");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisMonth, Sat), "2026-11-01", "2026-11-30");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, Sat), "2026-10-01", "2026-10-31");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Last7Days, Sat), "2026-11-22", "2026-11-28");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Last30Days, Sat), "2026-10-30", "2026-11-28");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisQuarter, Sat), "2026-10-01", "2026-12-31");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisYear, Sat), "2026-01-01", "2026-12-31");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastYear, Sat), "2025-01-01", "2025-12-31");
    }

    [Theory]
    [InlineData("2026-11-23")] // Pazartesi
    [InlineData("2026-11-26")]
    [InlineData("2026-11-29")] // Pazar: hafta bir önceki Pazartesi'de başlar
    public void Compute_ThisWeek_StartsOnMonday(string today)
    {
        var r = OndaDateRangePicker.Compute(OndaDateRangePreset.ThisWeek, DateTime.Parse(today, CultureInfo.InvariantCulture));
        Is(r, "2026-11-23", "2026-11-29");
        Assert.Equal(DayOfWeek.Monday, r.Start.DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, r.End.DayOfWeek);
    }

    [Fact]
    public void Compute_IgnoresTimeOfDay()
    {
        var r = OndaDateRangePicker.Compute(OndaDateRangePreset.Today, new DateTime(2026, 11, 28, 17, 45, 0));
        Assert.Equal(new DateTime(2026, 11, 28), r.Start);
        Assert.Equal(new DateTime(2026, 11, 28), r.End);
    }

    [Fact]
    public void Compute_CrossYear()
    {
        var jan = new DateTime(2026, 1, 3);
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, jan), "2025-12-01", "2025-12-31");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Last7Days, jan), "2025-12-28", "2026-01-03");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisQuarter, jan), "2026-01-01", "2026-03-31");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastWeek, jan), "2025-12-22", "2025-12-28");
    }

    [Fact]
    public void Compute_Quarters()
    {
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisQuarter, new DateTime(2026, 5, 15)), "2026-04-01", "2026-06-30");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisQuarter, new DateTime(2026, 9, 30)), "2026-07-01", "2026-09-30");
    }

    [Fact]
    public void Compute_LeapYearFebruary()
    {
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, new DateTime(2028, 3, 10)), "2028-02-01", "2028-02-29");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, new DateTime(2027, 3, 10)), "2027-02-01", "2027-02-28");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.ThisMonth, new DateTime(2028, 2, 5)), "2028-02-01", "2028-02-29");
        Is(OndaDateRangePicker.Compute(OndaDateRangePreset.Last30Days, new DateTime(2028, 3, 1)), "2028-02-01", "2028-03-01");
    }

    [Fact]
    public void Compute_Custom_Throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => OndaDateRangePicker.Compute(OndaDateRangePreset.Custom, Sat));

    [Fact]
    public void Detect_FindsPresetOrNull()
    {
        var (s, e) = OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, Sat);
        Assert.Equal(OndaDateRangePreset.LastMonth, OndaDateRangePicker.Detect(s, e, Sat));
        Assert.Null(OndaDateRangePicker.Detect(s, e.AddDays(1), Sat));
        for (var p = OndaDateRangePreset.Today; p < OndaDateRangePreset.Custom; p++)
        {
            var r = OndaDateRangePicker.Compute(p, Sat);
            Assert.Equal(p, OndaDateRangePicker.Detect(r.Start, r.End, Sat));
        }
    }

    [Fact]
    public void PresetText_IsDistinctForAll()
    {
        var names = Enum.GetValues(typeof(OndaDateRangePreset)).Cast<OndaDateRangePreset>().Select(OndaDateRangePicker.PresetText).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Equal("Bu hafta", OndaDateRangePicker.PresetText(OndaDateRangePreset.ThisWeek));
        Assert.Equal("Özel", OndaDateRangePicker.PresetText(OndaDateRangePreset.Custom));
    }

    // ---------------- Yazı çözümleme ----------------

    [Theory]
    [InlineData("1.11.2026-30.11.2026")]
    [InlineData("01.11.2026 – 30.11.2026")]
    [InlineData("01.11.2026 - 30.11.2026")]
    [InlineData("1/11/2026-30/11/2026")]
    [InlineData("01.11.2026—30.11.2026")]
    [InlineData("1-11-2026 - 30-11-2026")]
    [InlineData("1-11-2026–30-11-2026")]
    public void ParseRange_Separators(string text)
    {
        var r = OndaDateRangePicker.ParseRange(text);
        Assert.NotNull(r);
        Is(r!.Value, "2026-11-01", "2026-11-30");
    }

    [Fact]
    public void ParseRange_ShortFormUsesThisYear()
    {
        int y = DateTime.Today.Year;
        var r = OndaDateRangePicker.ParseRange("1.11-30.11");
        Assert.NotNull(r);
        Assert.Equal(new DateTime(y, 11, 1), r!.Value.Start);
        Assert.Equal(new DateTime(y, 11, 30), r.Value.End);
    }

    [Fact]
    public void ParseRange_DashDateOnBothSides()
    {
        var r = OndaDateRangePicker.ParseRange("1-11-2026-30-11-2026");
        Assert.NotNull(r);
        Is(r!.Value, "2026-11-01", "2026-11-30");
    }

    [Fact]
    public void ParseRange_ReversedIsSwapped()
    {
        var r = OndaDateRangePicker.ParseRange("30.11.2026 - 1.11.2026");
        Assert.NotNull(r);
        Is(r!.Value, "2026-11-01", "2026-11-30");
    }

    [Theory]
    [InlineData("5.3.2026")]
    [InlineData("05032026")]
    [InlineData("05-03-2026")]
    public void ParseRange_SingleDateIsOneDay(string text)
    {
        var r = OndaDateRangePicker.ParseRange(text);
        Assert.NotNull(r);
        Is(r!.Value, "2026-03-05", "2026-03-05");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("31.2.2026-1.3.2026")]
    [InlineData("1.11.2026 –")]
    [InlineData("– 30.11.2026")]
    [InlineData("1.11.2026-abc")]
    public void ParseRange_InvalidIsNull(string text) => Assert.Null(OndaDateRangePicker.ParseRange(text));

    [Fact]
    public void ParseRange_LeapDay()
    {
        Assert.NotNull(OndaDateRangePicker.ParseRange("29.2.2028-1.3.2028"));
        Assert.Null(OndaDateRangePicker.ParseRange("29.2.2027-1.3.2027"));
    }

    // ---------------- Kontrol ----------------

    [Fact]
    public void SetRange_FormatsTextAndNormalizesDates()
    {
        var p = new OndaDateRangePicker();
        p.SetRange(new DateTime(2026, 11, 1, 14, 30, 0), new DateTime(2026, 11, 30, 23, 59, 0));
        Assert.Equal(new DateTime(2026, 11, 1), p.Start);
        Assert.Equal(new DateTime(2026, 11, 30), p.End);
        Assert.Equal("01.11.2026 – 30.11.2026", p.Text);
    }

    [Fact]
    public void SetRange_ReversedIsSwapped()
    {
        var p = new OndaDateRangePicker();
        p.SetRange(new DateTime(2026, 11, 30), new DateTime(2026, 11, 1));
        Assert.Equal(new DateTime(2026, 11, 1), p.Start);
        Assert.Equal(new DateTime(2026, 11, 30), p.End);
    }

    [Fact]
    public void Start_GreaterThanEnd_IsSwapped()
    {
        var p = new OndaDateRangePicker();
        p.SetRange(new DateTime(2026, 11, 1), new DateTime(2026, 11, 10));
        p.Start = new DateTime(2026, 11, 20);
        Assert.Equal(new DateTime(2026, 11, 10), p.Start);
        Assert.Equal(new DateTime(2026, 11, 20), p.End);
    }

    [Fact]
    public void OneSided_BecomesSingleDay()
    {
        var p = new OndaDateRangePicker();
        p.Start = new DateTime(2026, 11, 5);
        Assert.Equal(new DateTime(2026, 11, 5), p.End);
        Assert.Equal("05.11.2026 – 05.11.2026", p.Text);
    }

    [Fact]
    public void MinMax_ClampOnSet()
    {
        var p = new OndaDateRangePicker { MinDate = new DateTime(2026, 1, 1), MaxDate = new DateTime(2026, 12, 31) };
        p.SetRange(new DateTime(2025, 6, 1), new DateTime(2027, 6, 1));
        Assert.Equal(new DateTime(2026, 1, 1), p.Start);
        Assert.Equal(new DateTime(2026, 12, 31), p.End);
    }

    [Fact]
    public void MinMax_RejectTypedText()
    {
        var p = new OndaDateRangePicker { MinDate = new DateTime(2026, 1, 1), MaxDate = new DateTime(2026, 12, 31) };
        p.Text = "1.6.2025-1.7.2025";
        Assert.False(p.ValidateInput());
        Assert.True(p.HasError);
        p.Text = "1.6.2026-1.7.2027";
        Assert.False(p.ValidateInput());
        p.Text = "1.6.2026-1.7.2026";
        Assert.True(p.ValidateInput());
    }

    [Fact]
    public void TypedText_OutOfBounds_IsNotApplied()
    {
        var p = new Probe { MinDate = new DateTime(2026, 1, 1) };
        p.Text = "1.6.2025-1.7.2025";
        p.CommitText();
        Assert.Null(p.Start);
        Assert.True(p.HasError);
    }

    [Fact]
    public void TypedText_Commits_OnLeave()
    {
        var p = new Probe();
        int n = 0;
        p.RangeChanged += (_, _) => n++;
        p.Text = "1.11.2026-30.11.2026";
        p.CommitText();
        Assert.Equal(new DateTime(2026, 11, 1), p.Start);
        Assert.Equal(new DateTime(2026, 11, 30), p.End);
        Assert.Equal("01.11.2026 – 30.11.2026", p.Text);
        Assert.Equal(1, n);
        Assert.False(p.HasError);
    }

    [Fact]
    public void TypedText_Invalid_ShowsError_AndKeepsValue()
    {
        var p = new Probe();
        p.SetRange(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
        p.Text = "bozuk";
        p.CommitText();
        Assert.True(p.HasError);
        Assert.Equal(new DateTime(2026, 11, 1), p.Start);
    }

    [Fact]
    public void TypedText_Emptied_ClearsRange()
    {
        var p = new Probe();
        p.SetRange(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
        p.Text = "";
        p.CommitText();
        Assert.Null(p.Start);
        Assert.Null(p.End);
    }

    [Fact]
    public void Required_EmptyIsError()
    {
        var p = new OndaDateRangePicker { Required = true };
        Assert.False(p.ValidateInput());
        p.SetRange(Sat, Sat);
        Assert.True(p.ValidateInput());
        var optional = new OndaDateRangePicker();
        Assert.True(optional.ValidateInput());
    }

    [Fact]
    public void RangeChanged_FiresOnlyOnRealChange()
    {
        var p = new OndaDateRangePicker();
        int n = 0;
        p.RangeChanged += (_, _) => n++;
        p.SetRange(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
        Assert.Equal(1, n);
        p.SetRange(new DateTime(2026, 11, 1, 9, 0, 0), new DateTime(2026, 11, 30, 18, 0, 0)); // aynı günler
        Assert.Equal(1, n);
        p.SetRange(new DateTime(2026, 11, 2), new DateTime(2026, 11, 30));
        Assert.Equal(2, n);
        p.Clear();
        Assert.Equal(3, n);
        Assert.Null(p.Start);
        Assert.Equal("", p.Text);
        p.Clear();
        Assert.Equal(3, n);
    }

    [Fact]
    public void SetPreset_SetsRangeAndPreset()
    {
        var p = new OndaDateRangePicker();
        Assert.Null(p.Preset);
        p.SetPreset(OndaDateRangePreset.ThisMonth);
        var (s, e) = OndaDateRangePicker.Compute(OndaDateRangePreset.ThisMonth, DateTime.Today);
        Assert.Equal(s, p.Start);
        Assert.Equal(e, p.End);
        Assert.Equal(OndaDateRangePreset.ThisMonth, p.Preset);

        p.SetPreset(OndaDateRangePreset.Last30Days);
        Assert.Equal(OndaDateRangePreset.Last30Days, p.Preset);
        Assert.Equal(DateTime.Today, p.End);
    }

    [Fact]
    public void Preset_ManualRangeIsCustom_AndSetPresetCustomIsNoop()
    {
        var p = new OndaDateRangePicker();
        p.SetRange(new DateTime(2020, 3, 3), new DateTime(2020, 3, 9));
        Assert.Equal(OndaDateRangePreset.Custom, p.Preset);
        p.SetPreset(OndaDateRangePreset.Custom);
        Assert.Equal(new DateTime(2020, 3, 3), p.Start);
    }

    [Fact]
    public void Preset_DetectedFromManualRange()
    {
        var p = new OndaDateRangePicker();
        var (s, e) = OndaDateRangePicker.Compute(OndaDateRangePreset.LastMonth, DateTime.Today);
        p.SetRange(s, e);
        Assert.Equal(OndaDateRangePreset.LastMonth, p.Preset);
    }

    [Fact]
    public void Defaults()
    {
        var p = new OndaDateRangePicker();
        Assert.True(p.ShowPresets);
        Assert.Null(p.Start);
        Assert.Null(p.End);
        Assert.Null(p.Preset);
        Assert.Equal("Uygula", p.ApplyText);
    }
}
