using System.Globalization;

namespace Onda.Demo.Pages;

/// <summary>Takvim ısı haritası: yıllık günlük sipariş yoğunluğu, personel girişleri (yeşil ölçek) ve tek aylık takvim görünümü.</summary>
sealed class HeatmapPage : PageBase
{
    static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    readonly OndaCard _ordersCard = new() { Title = "Günlük sipariş · son 12 ay", Icon = "" };
    readonly OndaCard _staffCard = new() { Title = "Personel giriş yoğunluğu", Icon = "" };
    readonly OndaCard _monthCard = new() { Title = "Aylık takvim görünümü", Icon = "" };

    readonly OndaCalendarHeatmap _orders = new() { Name = "ordersHeat", ValueUnit = "sipariş", AllowRangeSelect = true };
    readonly OndaCalendarHeatmap _staff = new() { Name = "staffHeat", ValueUnit = "giriş", Accent = OndaTheme.Colors.Success };
    readonly OndaCalendarHeatmap _month = new() { Name = "monthHeat", ValueUnit = "sipariş", Mode = OndaHeatmapMode.Month, AutoFit = false, CellSize = 28, ShowFooter = false };

    readonly OndaLabel _dayTitle = new() { Style = OndaLabelStyle.Strong };
    readonly OndaLabel _dayInfo = new() { Style = OndaLabelStyle.Muted };
    readonly OndaLabel _staffInfo = new() { Style = OndaLabelStyle.Muted };
    readonly OndaLabel _monthDay = new() { Style = OndaLabelStyle.Title };
    readonly OndaLabel _monthInfo = new() { Style = OndaLabelStyle.Muted };

    readonly DateTime _today = DateTime.Today;
    readonly Dictionary<DateTime, double> _orderData;
    readonly int _monthPreferredH;

    public HeatmapPage() : base("Takvim ısı haritası",
        "Gün üzerine gelin, tıklayın ya da sürükleyerek aralık seçin. Klavye: oklar, Home/End, PageUp/PageDown, Shift ile aralık.")
    {
        _orderData = BuildOrders(_today);
        _orders.SetValues(_orderData);
        _month.SetValues(_orderData);
        _staff.StartDate = WeekStartOf(_today).AddDays(-25 * 7);
        _staff.SetValues(BuildStaff(_today));

        // Ay görünümü kartının yüksekliği ay değişince oynamasın: 6 haftalık bir ayla ölçülür
        using (var probe = new OndaCalendarHeatmap { Mode = OndaHeatmapMode.Month, AutoFit = false, CellSize = 28, ShowFooter = false, ViewMonth = new DateTime(2026, 8, 1) })
            _monthPreferredH = probe.GetPreferredSize(Size.Empty).Height;

        _orders.DayClick += (_, e) => ShowDay(e.Date, e.Value);
        _orders.RangeSelected += (_, e) => ShowRange(e.From, e.To, e.Total);
        _orders.SelectedDateChanged += (_, _) =>
        {
            if (_orders.SelectedFrom == null && _orders.SelectedDate is { } d) ShowDay(d, _orders.GetValue(d));
            else if (_orders.SelectedDate == null && _orders.SelectedFrom == null) ShowNone();
        };

        _staff.DayClick += (_, e) =>
        {
            _staffInfo.Text = e.Value > 0
                ? $"{DateText(e.Date)}: {e.Value:N0} kişi giriş yaptı · {e.Value / 150d:P0} katılım"
                : $"{DateText(e.Date)}: giriş kaydı yok";
            Relayout();
        };

        _month.DayClick += (_, e) => ShowMonthDay(e.Date, e.Value);
        _month.SelectedDateChanged += (_, _) => { if (_month.SelectedDate is { } d) ShowMonthDay(d, _month.GetValue(d)); };

        OndaTheme.Changed += (_, _) => _staff.Accent = OndaTheme.Colors.Success;

        _staffInfo.Text = "Bir güne tıklayın: o günün giriş sayısı burada görünür.";

        _ordersCard.Controls.AddRange(new Control[] { _orders, _dayTitle, _dayInfo });
        _staffCard.Controls.AddRange(new Control[] { _staff, _staffInfo });
        _monthCard.Controls.AddRange(new Control[] { _month, _monthDay, _monthInfo });
        Controls.AddRange(new Control[] { _ordersCard, _staffCard, _monthCard });

        _orders.SelectedDate = _today;
        _month.SelectedDate = _today;
    }

    // ---------------- Ayrıntı metinleri ----------------

    static string DateText(DateTime d) => d.ToString("d MMMM yyyy dddd", Tr);

    double AverageLast30()
    {
        double sum = 0;
        for (int i = 1; i <= 30; i++) sum += _orderData.TryGetValue(_today.AddDays(-i), out var v) ? v : 0;
        return sum / 30d;
    }

    string Compare(double value)
    {
        double avg = AverageLast30();
        if (avg <= 0) return "";
        double pct = (value - avg) / avg;
        return $" · son 30 günün ortalamasının %{Math.Abs(pct * 100):N0} {(pct >= 0 ? "üzerinde" : "altında")}";
    }

    void ShowDay(DateTime d, double v)
    {
        _dayTitle.Text = DateText(d);
        _dayInfo.Text = v > 0 ? $"{v:N0} sipariş{Compare(v)}" : "Sipariş yok (hafta sonu ya da resmî tatil olabilir)";
        Relayout();
    }

    void ShowRange(DateTime a, DateTime b, double total)
    {
        int days = (b - a).Days + 1;
        _dayTitle.Text = $"{a.ToString("d MMMM", Tr)} – {b.ToString("d MMMM yyyy", Tr)}";
        _dayInfo.Text = $"{days} gün · {total:N0} sipariş · günde ortalama {total / days:N1}";
        Relayout();
    }

    void ShowNone()
    {
        _dayTitle.Text = "Gün seçilmedi";
        _dayInfo.Text = "Bir güne tıklayın ya da sürükleyerek tarih aralığı seçin.";
        Relayout();
    }

    void ShowMonthDay(DateTime d, double v)
    {
        _monthDay.Text = d.ToString("d MMMM", Tr);
        _monthInfo.Text = v > 0
            ? $"{d.ToString("dddd", Tr)}\n{v:N0} sipariş{Compare(v)}\n\nAy: ‹ › düğmeleri, PageUp/PageDown."
            : $"{d.ToString("dddd", Tr)}\nSipariş yok.\n\nAy: ‹ › düğmeleri, PageUp/PageDown.";
        Relayout();
    }

    // ---------------- Veri üretimi (deterministik, gerçekçi) ----------------

    static DateTime WeekStartOf(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    /// <summary>Resmî tatil ve bayramlar (ısı haritasında boş kalır).</summary>
    static bool IsHoliday(DateTime d)
    {
        (int M, int D)[] fixedDays = { (1, 1), (4, 23), (5, 1), (5, 19), (7, 15), (8, 30), (10, 29) };
        foreach (var (m, day) in fixedDays) if (d.Month == m && d.Day == day) return true;
        (DateTime From, DateTime To)[] bayram =
        {
            (new DateTime(2025, 3, 29), new DateTime(2025, 4, 1)), (new DateTime(2025, 6, 5), new DateTime(2025, 6, 9)),
            (new DateTime(2026, 3, 19), new DateTime(2026, 3, 22)), (new DateTime(2026, 5, 27), new DateTime(2026, 5, 30)),
            (new DateTime(2027, 3, 8), new DateTime(2027, 3, 11)), (new DateTime(2027, 5, 16), new DateTime(2027, 5, 19)),
        };
        foreach (var (a, b) in bayram) if (d >= a && d <= b) return true;
        return false;
    }

    static Dictionary<DateTime, double> BuildOrders(DateTime today)
    {
        var map = new Dictionary<DateTime, double>();
        for (var d = today.AddDays(-400); d <= today; d = d.AddDays(1))
        {
            if (IsHoliday(d)) continue;
            var rnd = new Random(d.Year * 1000 + d.DayOfYear);
            double v = d.DayOfWeek switch
            {
                DayOfWeek.Saturday => 8 + rnd.Next(0, 9),
                DayOfWeek.Sunday => rnd.Next(0, 5),
                _ => 24 + rnd.Next(0, 23),
            };
            if (d.Month is >= 9 and <= 11) v *= 1.2;                 // sonbahar sezonu
            if (d.Month == 11 && d.Day >= 20) v *= 2.4;              // kasım kampanyası
            if (d.Month == 11 && d.DayOfWeek == DayOfWeek.Friday && d.Day >= 22 && d.Day <= 28) v *= 1.35; // büyük indirim günü
            if (d.Month == 12 && d.Day <= 3) v *= 1.6;               // kampanya sonrası kuyruk
            v = Math.Round(v);
            if (v > 0) map[d] = v;
        }
        return map;
    }

    static Dictionary<DateTime, double> BuildStaff(DateTime today)
    {
        var map = new Dictionary<DateTime, double>();
        for (var d = today.AddDays(-200); d <= today; d = d.AddDays(1))
        {
            if (IsHoliday(d) || d.DayOfWeek == DayOfWeek.Sunday) continue;
            var rnd = new Random(d.Year * 777 + d.DayOfYear);
            double v = d.DayOfWeek == DayOfWeek.Saturday ? 22 + rnd.Next(0, 17) : 118 + rnd.Next(0, 25);
            if (d.Month == 8) v *= 0.85;                              // yaz izinleri
            map[d] = Math.Min(150, Math.Round(v));
        }
        return map;
    }

    // ---------------- Yerleşim ----------------

    protected override void LayoutPage(Rectangle r)
    {
        // 1) Yıllık sipariş kartı: ısı haritası + seçili gün ayrıntısı
        _ordersCard.SetBounds(r.X, r.Y, r.Width, 10);
        int inner = _ordersCard.Width - 36;
        int y = _ordersCard.ContentTop - 4;
        int ht = _orders.GetPreferredSize(new Size(inner, 0)).Height;
        _orders.SetBounds(18, y, inner, ht);
        y += ht + 8;
        _dayTitle.Location = new Point(18, y);
        int infoX = 18 + _dayTitle.Width + 14;
        if (infoX + _dayInfo.Width > _ordersCard.Width - 18)
        {
            _dayInfo.Location = new Point(18, y + _dayTitle.Height + 2);
            y += _dayTitle.Height + 2 + _dayInfo.Height;
        }
        else
        {
            _dayInfo.Location = new Point(infoX, y + (_dayTitle.Height - _dayInfo.Height) / 2);
            y += _dayTitle.Height;
        }
        _ordersCard.Height = y + 16;

        // 2) Alt sıra: personel (yeşil ölçek) + ay görünümü
        int top = _ordersCard.Bottom + Gap;
        int leftW = (r.Width - Gap) * 56 / 100, rightW = r.Width - Gap - leftW;

        _staffCard.SetBounds(r.X, top, leftW, 10);
        int sw = leftW - 36, sy = _staffCard.ContentTop - 4;
        int sh = _staff.GetPreferredSize(new Size(sw, 0)).Height;
        _staff.SetBounds(18, sy, sw, sh);
        sy += sh + 10;
        _staffInfo.MaximumSize = new Size(sw, 0);
        _staffInfo.Location = new Point(18, sy);

        _monthCard.SetBounds(r.X + leftW + Gap, top, rightW, 10);
        int my = _monthCard.ContentTop - 4;
        var mp = _month.GetPreferredSize(Size.Empty);
        _month.SetBounds(18, my, mp.Width, mp.Height);
        int tx = 18 + mp.Width + 18, tw = Math.Max(60, rightW - tx - 18);
        _monthDay.MaximumSize = new Size(tw, 0);
        _monthInfo.MaximumSize = new Size(tw, 0);
        _monthDay.Location = new Point(tx, my + 4);
        _monthInfo.Location = new Point(tx, my + 4 + _monthDay.Height + 6);

        int h = Math.Max(_staffCard.ContentTop - 4 + sh + 10 + _staffInfo.Height + 16, _monthCard.ContentTop - 4 + _monthPreferredH + 14);
        _staffCard.Height = h;
        _monthCard.Height = h;
    }
}
