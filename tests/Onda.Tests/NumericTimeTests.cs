using System.Globalization;
using Xunit;

namespace Onda.Tests;

/// <summary>OndaNumericUpDown ve OndaTimePicker: saf mantık (biçim, ayrıştırma, adım) ve değer/olay davranışı. Form gösterilmez.</summary>
public class NumericTimeTests
{
    static readonly CultureInfo Tr = new("tr-TR");

    public NumericTimeTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = Tr;
    }

    // ---------------- Numeric: saf metotlar ----------------

    [Theory]
    [InlineData(5, 0, 10, 5)]
    [InlineData(-3, 0, 10, 0)]
    [InlineData(99, 0, 10, 10)]
    public void Clamp_limits_to_range(int v, int min, int max, int expected)
        => Assert.Equal(expected, OndaNumericUpDown.Clamp(v, min, max));

    [Fact]
    public void Step_adds_rounds_and_clamps()
    {
        Assert.Equal(6m, OndaNumericUpDown.Step(5m, 1m, 0m, 10m, 0));
        Assert.Equal(10m, OndaNumericUpDown.Step(9.5m, 5m, 0m, 10m, 0));
        Assert.Equal(0m, OndaNumericUpDown.Step(2m, -5m, 0m, 10m, 0));
        Assert.Equal(1.35m, OndaNumericUpDown.Step(1.25m, 0.1m, 0m, 10m, 2));
        Assert.Equal(1.3m, OndaNumericUpDown.Step(1.25m, 0.05m, 0m, 10m, 1)); // 1,30 (0,5 yukarı)
        Assert.Equal(decimal.MaxValue, OndaNumericUpDown.Step(decimal.MaxValue, 5m, 0m, decimal.MaxValue, 0));
    }

    [Theory]
    [InlineData("1.250,5", 1250.5)]
    [InlineData("12,5", 12.5)]
    [InlineData("-7", -7)]
    [InlineData("  42 ", 42)]
    public void Parse_reads_turkish_numbers(string text, double expected)
    {
        Assert.True(OndaNumericUpDown.TryParse(text, Tr, out var v));
        Assert.Equal((decimal)expected, v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-")]
    [InlineData("1,2,3")]
    public void Parse_rejects_invalid(string text) => Assert.False(OndaNumericUpDown.TryParse(text, Tr, out _));

    [Fact]
    public void Format_uses_culture_places_and_thousands()
    {
        Assert.Equal("1.250,50", OndaNumericUpDown.Format(1250.5m, 2, true, Tr));
        Assert.Equal("1250,50", OndaNumericUpDown.Format(1250.5m, 2, false, Tr));
        Assert.Equal("1.250", OndaNumericUpDown.Format(1250m, 0, true, Tr));
        Assert.Equal("1.250,5", OndaNumericUpDown.Format(1250.5m, 1, true, Tr));
    }

    // ---------------- Numeric: kontrol ----------------

    [Fact]
    public void Numeric_defaults_and_clamping()
    {
        var n = new OndaNumericUpDown();
        Assert.Equal(0m, n.Value);
        Assert.Equal(1_000_000m, n.Maximum);
        n.Value = 2_000_000m;
        Assert.Equal(1_000_000m, n.Value);
        n.Value = -5m;
        Assert.Equal(0m, n.Value);
    }

    [Fact]
    public void Numeric_changing_range_reclamps_value()
    {
        var n = new OndaNumericUpDown { Value = 50m };
        n.Maximum = 20m;
        Assert.Equal(20m, n.Value);
        n.Minimum = 30m; // Maximum'dan büyük: Maximum da yükselir
        Assert.Equal(30m, n.Maximum);
        Assert.Equal(30m, n.Value);
    }

    [Fact]
    public void Numeric_decimal_places_round_value_and_text()
    {
        var n = new OndaNumericUpDown { DecimalPlaces = 2 };
        n.Value = 1250.555m;
        Assert.Equal(1250.56m, n.Value);
        Assert.Equal("1.250,56", n.Text);
        n.ThousandsSeparator = false;
        Assert.Equal("1250,56", n.Text);
    }

    [Fact]
    public void Numeric_allow_empty()
    {
        var n = new OndaNumericUpDown { Minimum = 5m, Value = 8m };
        n.Value = null;
        Assert.Equal(5m, n.Value); // boş yasak: Minimum'a döner
        n.AllowEmpty = true;
        n.Value = null;
        Assert.Null(n.Value);
        Assert.Equal("", n.Text);
        n.Value = 12m;
        Assert.Equal(12m, n.Value);
    }

    [Fact]
    public void Numeric_value_changed_fires_only_on_change()
    {
        var n = new OndaNumericUpDown();
        int count = 0;
        n.ValueChanged += (_, _) => count++;
        n.Value = 5m;
        n.Value = 5m;
        n.Value = 6m;
        Assert.Equal(2, count);
        n.Value = 5_000_000m; // 1.000.000'a sıkışır
        Assert.Equal(3, count);
        n.Value = 9_000_000m; // yine 1.000.000: değişim yok
        Assert.Equal(3, count);
    }

    [Fact]
    public void Numeric_typing_updates_value_live()
    {
        var n = new OndaNumericUpDown { DecimalPlaces = 1 };
        int count = 0;
        n.ValueChanged += (_, _) => count++;
        n.Text = "12,5";
        Assert.Equal(12.5m, n.Value);
        Assert.Equal(1, count);
        n.Text = "abc"; // geçersiz: değer korunur
        Assert.Equal(12.5m, n.Value);
    }

    [Fact]
    public void Numeric_has_spinbutton_role_and_suffix()
    {
        var n = new OndaNumericUpDown { Suffix = "kg" };
        Assert.Equal("kg", n.Suffix);
        Assert.Equal(AccessibleRole.SpinButton, n.Controls[0].AccessibleRole);
    }

    // ---------------- TimePicker: TryParse ----------------

    [Theory]
    [InlineData("9", 9, 0)]
    [InlineData("09", 9, 0)]
    [InlineData("930", 9, 30)]
    [InlineData("0930", 9, 30)]
    [InlineData("9:5", 9, 5)]
    [InlineData("9:", 9, 0)]
    [InlineData("21.15", 21, 15)]
    [InlineData("1430", 14, 30)]
    [InlineData("0:00", 0, 0)]
    [InlineData("23:59", 23, 59)]
    [InlineData(" 7:45 ", 7, 45)]
    public void Time_parse_accepts_quick_forms(string text, int h, int m)
    {
        Assert.True(OndaTimePicker.TryParse(text, out var t));
        Assert.Equal(new TimeSpan(h, m, 0), t);
    }

    [Fact]
    public void Time_parse_reads_seconds()
    {
        Assert.True(OndaTimePicker.TryParse("14:30:15", out var t));
        Assert.Equal(new TimeSpan(14, 30, 15), t);
        Assert.True(OndaTimePicker.TryParse("143015", out t));
        Assert.Equal(new TimeSpan(14, 30, 15), t);
    }

    [Theory]
    [InlineData("25:00")]
    [InlineData("24")]
    [InlineData("12:60")]
    [InlineData("960")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("1:2:3:4")]
    [InlineData("123456789")]
    [InlineData("9:300")]
    [InlineData("-1:00")]
    public void Time_parse_rejects_invalid(string text) => Assert.False(OndaTimePicker.TryParse(text, out _));

    // ---------------- TimePicker: adım, sarma, liste ----------------

    static readonly TimeSpan Zero = TimeSpan.Zero, End = new(23, 59, 59);

    [Fact]
    public void Time_step_wraps_around_midnight()
    {
        Assert.Equal(Zero, OndaTimePicker.Step(new TimeSpan(23, 55, 0), OndaTimePart.Minute, 1, 5, Zero, End));
        Assert.Equal(new TimeSpan(23, 55, 0), OndaTimePicker.Step(Zero, OndaTimePart.Minute, -1, 5, Zero, End));
        Assert.Equal(new TimeSpan(0, 30, 0), OndaTimePicker.Step(new TimeSpan(23, 30, 0), OndaTimePart.Hour, 1, 5, Zero, End));
        Assert.Equal(new TimeSpan(9, 40, 0), OndaTimePicker.Step(new TimeSpan(9, 30, 0), OndaTimePart.Minute, 1, 10, Zero, End));
        Assert.Equal(new TimeSpan(9, 30, 1), OndaTimePicker.Step(new TimeSpan(9, 30, 0), OndaTimePart.Second, 1, 10, Zero, End));
    }

    [Fact]
    public void Time_step_stops_at_limits_in_restricted_range()
    {
        var min = new TimeSpan(8, 0, 0); var max = new TimeSpan(17, 0, 0);
        Assert.Equal(max, OndaTimePicker.Step(new TimeSpan(16, 55, 0), OndaTimePart.Hour, 1, 5, min, max));
        Assert.Equal(min, OndaTimePicker.Step(new TimeSpan(8, 0, 0), OndaTimePart.Minute, -1, 5, min, max));
    }

    [Fact]
    public void Time_part_follows_caret()
    {
        Assert.Equal(OndaTimePart.Hour, OndaTimePicker.PartAt("09:30", 1, false));
        Assert.Equal(OndaTimePart.Hour, OndaTimePicker.PartAt("09:30", 2, false));
        Assert.Equal(OndaTimePart.Minute, OndaTimePicker.PartAt("09:30", 3, false));
        Assert.Equal(OndaTimePart.Minute, OndaTimePicker.PartAt("09:30", 5, false));
        Assert.Equal(OndaTimePart.Second, OndaTimePicker.PartAt("09:30:10", 7, true));
        Assert.Equal(OndaTimePart.Minute, OndaTimePicker.PartAt("9.5", 3, false));
    }

    [Fact]
    public void Time_list_and_filter()
    {
        var all = OndaTimePicker.BuildList(Zero, End, 30);
        Assert.Equal(48, all.Count);
        Assert.Equal(new TimeSpan(23, 30, 0), all.Last());
        var work = OndaTimePicker.BuildList(new TimeSpan(8, 10, 0), new TimeSpan(10, 0, 0), 30);
        Assert.Equal(new[] { new TimeSpan(8, 30, 0), new TimeSpan(9, 0, 0), new TimeSpan(9, 30, 0), new TimeSpan(10, 0, 0) }, work);

        Assert.True(OndaTimePicker.Matches(new TimeSpan(9, 30, 0), "9", false));
        Assert.True(OndaTimePicker.Matches(new TimeSpan(9, 30, 0), "09:3", false));
        Assert.True(OndaTimePicker.Matches(new TimeSpan(9, 30, 0), "9.3", false));
        Assert.True(OndaTimePicker.Matches(new TimeSpan(19, 0, 0), "19", false));
        Assert.False(OndaTimePicker.Matches(new TimeSpan(19, 0, 0), "9", false));
    }

    // ---------------- TimePicker: kontrol ----------------

    [Fact]
    public void Time_value_sets_text_and_fires_event_once()
    {
        var p = new OndaTimePicker();
        int count = 0;
        p.ValueChanged += (_, _) => count++;
        p.Value = new TimeSpan(9, 30, 0);
        Assert.Equal("09:30", p.Text);
        p.Value = new TimeSpan(9, 30, 0);
        Assert.Equal(1, count);
        p.Value = null;
        Assert.Equal("", p.Text);
        Assert.Equal(2, count);
    }

    [Fact]
    public void Time_value_is_clamped_and_truncated()
    {
        var p = new OndaTimePicker { MinTime = new TimeSpan(8, 0, 0), MaxTime = new TimeSpan(18, 0, 0) };
        p.Value = new TimeSpan(7, 0, 0);
        Assert.Equal(new TimeSpan(8, 0, 0), p.Value);
        p.Value = new TimeSpan(20, 15, 0);
        Assert.Equal(new TimeSpan(18, 0, 0), p.Value);
        p.Value = new TimeSpan(10, 15, 40); // saniye gösterilmiyor: atılır
        Assert.Equal(new TimeSpan(10, 15, 0), p.Value);
        p.ShowSeconds = true;
        p.Value = new TimeSpan(10, 15, 40);
        Assert.Equal("10:15:40", p.Text);
    }

    [Fact]
    public void Time_typed_text_is_validated()
    {
        var p = new OndaTimePicker { MinTime = new TimeSpan(8, 0, 0), MaxTime = new TimeSpan(18, 0, 0) };
        p.Text = "25:00";
        Assert.False(p.ValidateInput());
        Assert.Equal(p.InvalidTimeText, p.ErrorText);
        p.Text = "6:00";
        Assert.False(p.ValidateInput());
        p.Text = "930";
        Assert.True(p.ValidateInput());
    }

    [Fact]
    public void Time_has_combobox_role()
    {
        var p = new OndaTimePicker();
        Assert.Equal(AccessibleRole.ComboBox, p.Controls[0].AccessibleRole);
    }

    [Fact]
    public void Time_list_exposes_list_items()
    {
        var l = new OndaTimeList();
        l.SetView(OndaTimePicker.BuildList(Zero, End, 60), 9, new TimeSpan(9, 0, 0), "", false);
        var a = l.AccessibilityObject;
        Assert.Equal(AccessibleRole.List, a.Role);
        Assert.Equal(24, a.GetChildCount());
        var item = a.GetChild(9)!;
        Assert.Equal(AccessibleRole.ListItem, item.Role);
        Assert.Equal("09:00", item.Name);
        Assert.True((item.State & AccessibleStates.Selected) != 0);
    }
}
