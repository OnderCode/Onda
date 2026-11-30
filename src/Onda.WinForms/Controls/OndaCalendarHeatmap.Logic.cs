using System.Globalization;

namespace Onda;

public partial class OndaCalendarHeatmap
{
    internal enum SummaryKind { Year, Range, Month }

    // ---------------- Tarih ↔ hücre eşlemesi (hafta Pazartesi başlar) ----------------

    /// <summary>Pazartesi = 0 … Pazar = 6.</summary>
    internal static int DayRow(DateTime d) => ((int)d.DayOfWeek + 6) % 7;

    /// <summary>Günün haftasının Pazartesisi.</summary>
    internal static DateTime WeekStart(DateTime d) => d.Date.AddDays(-DayRow(d));

    /// <summary>Yıl görünümünde gün → (sütun = hafta, satır = haftanın günü).</summary>
    internal static (int Col, int Row) YearCell(DateTime gridStart, DateTime d)
    {
        int days = (d.Date - gridStart.Date).Days;
        return (days / 7, days % 7);
    }

    /// <summary>Ay görünümünde gün → (sütun = haftanın günü, satır = hafta).</summary>
    internal static (int Col, int Row) MonthCell(DateTime gridStart, DateTime d)
    {
        int days = (d.Date - gridStart.Date).Days;
        return (days % 7, days / 7);
    }

    /// <summary>Yıl görünümünde hücre → gün.</summary>
    internal static DateTime YearDate(DateTime gridStart, int col, int row) => gridStart.Date.AddDays(col * 7 + row);

    /// <summary>Ay görünümünde hücre → gün.</summary>
    internal static DateTime MonthDate(DateTime gridStart, int col, int row) => gridStart.Date.AddDays(row * 7 + col);

    /// <summary>Yıl görünümündeki sütun (hafta) sayısı.</summary>
    internal static int YearColumns(DateTime start, DateTime end) => (end.Date - WeekStart(start)).Days / 7 + 1;

    /// <summary>Ay görünümündeki satır (hafta) sayısı (4–6).</summary>
    internal static int MonthRows(DateTime anyDayOfMonth)
    {
        var first = new DateTime(anyDayOfMonth.Year, anyDayOfMonth.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        return (last - WeekStart(first)).Days / 7 + 1;
    }

    /// <summary>Varsayılan başlangıç: bitişin haftasından 52 hafta önceki Pazartesi (toplam 53 sütun).</summary>
    internal static DateTime DefaultStart(DateTime end) => WeekStart(end).AddDays(-52 * 7);

    /// <summary>
    /// Ay etiketlerinin sütunları: ayın 1'inin düştüğü hafta. Başlangıç ayı kısmi başladıysa ve sonraki etiket 2 sütundan
    /// yakınsa (sıkışırdı) ilk etiket atılır.
    /// </summary>
    internal static List<(int Col, int Month)> MonthLabels(DateTime start, DateTime end)
    {
        var list = new List<(int, int)>();
        var gs = WeekStart(start);
        var d = new DateTime(start.Year, start.Month, 1);
        if (d < start.Date) { list.Add((0, start.Month)); d = d.AddMonths(1); }
        for (; d <= end.Date; d = d.AddMonths(1))
            list.Add((YearCell(gs, d).Col, d.Month));
        if (list.Count > 1 && list[1].Item1 - list[0].Item1 < 2 && list[0].Item1 == 0) list.RemoveAt(0);
        return list;
    }

    // ---------------- Seviyeler ----------------

    /// <summary>
    /// Sıfırdan büyük değerlerin %25/%50/%75 sınırları (en yakın sıra yöntemi). Hepsi aynıysa (ya da tek değer varsa) sınırlar
    /// 0 olur, yani her değer en koyu seviyede çıkar.
    /// </summary>
    internal static double[] Quantiles(IEnumerable<double> positives)
    {
        var a = positives.Where(v => v > 0).OrderBy(v => v).ToArray();
        if (a.Length == 0 || a[0] == a[a.Length - 1]) return new double[] { 0, 0, 0 };
        double At(double p) => a[MathX.Clamp((int)Math.Ceiling(p * a.Length) - 1, 0, a.Length - 1)];
        return new[] { At(0.25), At(0.50), At(0.75) };
    }

    /// <summary>Değerin seviyesi: ≤ 0 → 0; sonra her sınırı aşan için +1 (en çok 4).</summary>
    internal static int LevelOf(double value, double[] thresholds)
    {
        if (!(value > 0)) return 0;
        int level = 1;
        foreach (var t in thresholds)
            if (value > t) level++;
        return Math.Min(level, 4);
    }

    /// <summary>Genişliğe sığan hücre boyutu (piksel), alt ve üst sınırla.</summary>
    internal static int AutoCell(int availablePx, int columns, int gapPx, int minPx, int maxPx)
    {
        if (columns <= 0) return minPx;
        return MathX.Clamp((availablePx - (columns - 1) * gapPx) / columns, minPx, maxPx);
    }

    /// <summary>Boş + 4 ton: boş hücre kenarlığa yakın nötr, tonlar vurguya doğru; koyu temada vurgu açılır.</summary>
    internal static Color[] BuildScale(Color accent, OndaPalette c, bool dark)
    {
        var empty = ColorX.Blend(c.SurfaceAlt, c.Border, dark ? 0.35f : 0.65f);
        var a = dark ? ColorX.Readable(accent) : accent;
        float[] t = dark ? new[] { 0.30f, 0.52f, 0.76f, 1f } : new[] { 0.32f, 0.58f, 0.80f, 1f };
        var baseColor = empty;
        return new[]
        {
            empty,
            ColorX.Blend(baseColor, a, t[0]),
            ColorX.Blend(baseColor, a, t[1]),
            ColorX.Blend(baseColor, a, t[2]),
            ColorX.Blend(baseColor, a, t[3]),
        };
    }

    /// <summary>Dalga: sütun sırasına göre gecikmeli 0..1 ilerleme (t = 1'de hepsi 1).</summary>
    internal static float WaveProgress(float t, int order, int count)
    {
        float delay = count <= 1 ? 0f : 0.6f * order / (count - 1);
        return OndaMotion.EaseOut(MathX.Clamp((t - delay) / 0.4f, 0f, 1f));
    }

    // ---------------- Klavye ----------------

    /// <summary>
    /// Klavyeyle yeni gün. Yıl görünümünde (sütun = hafta): ←/→ ±7 gün, ↑/↓ ±1 gün; ay görünümünde (<paramref name="transposed"/>) tersi.
    /// Home/End haftanın Pazartesi/Pazarı (Ctrl ile aralığın başı/sonu), PageUp/PageDown ±1 ay. Sonuç [min, max] içine alınır.
    /// </summary>
    internal static DateTime Navigate(DateTime cur, Keys key, bool transposed, DateTime min, DateTime max, bool ctrl = false)
    {
        int across = transposed ? 1 : 7, down = transposed ? 7 : 1;
        DateTime n = cur.Date;
        switch (key)
        {
            case Keys.Left: n = n.AddDays(-across); break;
            case Keys.Right: n = n.AddDays(across); break;
            case Keys.Up: n = n.AddDays(-down); break;
            case Keys.Down: n = n.AddDays(down); break;
            case Keys.Home: n = ctrl ? min : WeekStart(n); break;
            case Keys.End: n = ctrl ? max : WeekStart(n).AddDays(6); break;
            case Keys.PageUp: n = n.AddMonths(-1); break;
            case Keys.PageDown: n = n.AddMonths(1); break;
        }
        if (n < min) n = min;
        if (n > max) n = max;
        return n.Date;
    }

    // ---------------- Metinler ----------------

    /// <summary>1.284 / 12,5 gibi sayı metni.</summary>
    internal static string FormatValue(double v, CultureInfo culture) => v.ToString("#,0.##", culture);

    /// <summary>"3 Kasım 2026 Salı".</summary>
    internal static string DateText(DateTime d, OndaStrings s)
        => string.Format(CultureInfo.InvariantCulture, s.HeatmapDateFormat, d.Day, s.MonthNames[d.Month - 1], d.Year, s.DayNames[(int)d.DayOfWeek]);

    /// <summary>"3 Kas 2026".</summary>
    internal static string ShortDateText(DateTime d, OndaStrings s) => d.Day + " " + s.MonthNamesShort[d.Month - 1] + " " + d.Year;

    /// <summary>Gün ipucu: "12 sipariş · 3 Kasım 2026 Salı" (değer yoksa "Kayıt yok · …").</summary>
    internal static string TooltipText(DateTime d, double value, string unit, string? format, OndaStrings s, CultureInfo culture)
    {
        string date = DateText(d, s);
        if (!(value > 0)) return string.Format(culture, s.HeatmapNoValueFormat, date);
        return Tidy(string.Format(culture, format ?? s.HeatmapTooltipFormat, FormatValue(value, culture), unit, date));
    }

    /// <summary>Özet satırı: "Son bir yılda 1.284 sipariş".</summary>
    internal static string SummaryText(double total, string unit, string? format, SummaryKind kind, string period, OndaStrings s, CultureInfo culture)
    {
        string f = format ?? kind switch
        {
            SummaryKind.Year => s.HeatmapSummaryFormat,
            SummaryKind.Range => s.HeatmapSummaryRangeFormat,
            _ => s.HeatmapSummaryMonthFormat,
        };
        return Tidy(string.Format(culture, f, FormatValue(total, culture), unit, period));
    }

    /// <summary>"1 Oca 2026 – 31 Ara 2026" (Türkçe varsayılanda).</summary>
    internal static string PeriodText(DateTime start, DateTime end, OndaStrings s)
        => string.Format(CultureInfo.InvariantCulture, s.HeatmapRangeFormat, ShortDateText(start, s), ShortDateText(end, s));

    /// <summary>"Kasım 2026".</summary>
    internal static string MonthTitle(DateTime month, OndaStrings s) => s.MonthNames[month.Month - 1] + " " + month.Year;

    static string Tidy(string text)
    {
        text = text.Trim();
        while (text.Contains("  ")) text = text.Replace("  ", " ");
        return text;
    }

    // ---------------- Hesaplananlar ----------------

    string Unit => _unit ?? OndaStrings.Current.HeatmapUnit;

    /// <summary>Yıl görünümünün aralığı (görünümden bağımsız).</summary>
    (DateTime Start, DateTime End) YearRange()
    {
        var end = (_end ?? Today).Date;
        var start = (_start ?? DefaultStart(end)).Date;
        if (start > end) start = end;
        return (start, end);
    }

    /// <summary>Görüntülenen aralık: yıl görünümünde Start/End, ay görünümünde ayın ilk ve son günü.</summary>
    (DateTime Start, DateTime End) Range()
    {
        if (_mode == OndaHeatmapMode.Year) return YearRange();
        var first = ViewMonth;
        return (first, first.AddMonths(1).AddDays(-1));
    }

    double SumRange(DateTime from, DateTime to)
    {
        double sum = 0;
        foreach (var kv in _data)
            if (kv.Key >= from && kv.Key <= to && kv.Value > 0) sum += kv.Value;
        return sum;
    }

    double[] EffectiveThresholds()
    {
        if (_thresholds != null) return _thresholds;
        if (_thrCache == null)
        {
            var (s, e) = Range();
            _thrCache = Quantiles(_data.Where(kv => kv.Key >= s && kv.Key <= e).Select(kv => kv.Value));
        }
        return _thrCache;
    }

    Color[] Scale()
    {
        if (_scale != null) return _scale;
        return BuildScale(_accent.IsEmpty ? OndaTheme.Accent : _accent, C, OndaTheme.Mode == OndaThemeMode.Dark);
    }

    SummaryKind CurrentSummaryKind => _mode == OndaHeatmapMode.Month ? SummaryKind.Month : (_start == null && _end == null ? SummaryKind.Year : SummaryKind.Range);

    string SummaryNow()
    {
        var s = OndaStrings.Current;
        var (a, b) = Range();
        string period = _mode == OndaHeatmapMode.Month ? MonthTitle(a, s) : PeriodText(a, b, s);
        return SummaryText(SumRange(a, b), Unit, _summaryFormat, CurrentSummaryKind, period, s, System.Globalization.CultureInfo.CurrentCulture);
    }

    string TooltipFor(DateTime d)
    {
        double v = GetValue(d);
        if (_valueFormatter != null) return _valueFormatter(d, v);
        return TooltipText(d, v, Unit, _tooltipFormat, OndaStrings.Current, CultureInfo.CurrentCulture);
    }
}
