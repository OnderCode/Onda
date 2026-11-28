namespace Onda.Demo.Pages;

/// <summary>Sayı ve saat girişi: "Vardiya planı" kartı; süre ve maliyet değer değiştikçe hesaplanır.</summary>
sealed class NumberTimePage : PageBase
{
    readonly OndaCard _card = new() { Title = "Vardiya planı", Icon = "" };
    readonly OndaLookup _staff = new() { Label = "Personel", Placeholder = "Yazın: ay, meh…" };
    readonly OndaTimePicker _start = new() { Label = "Başlangıç saati", ListStep = 30, MinuteStep = 5 };
    readonly OndaTimePicker _end = new() { Label = "Bitiş saati", ListStep = 30, MinuteStep = 5 };
    readonly OndaNumericUpDown _break = new() { Label = "Mola", Suffix = "dk", Minimum = 0, Maximum = 120, Increment = 15 };
    readonly OndaNumericUpDown _people = new() { Label = "Kişi sayısı", Suffix = "kişi", Minimum = 1, Maximum = 50, Increment = 1 };
    readonly OndaNumericUpDown _rate = new() { Label = "Saatlik ücret", Suffix = "₺", DecimalPlaces = 2, Minimum = 0, Maximum = 10000, Increment = 5 };
    readonly OndaLabel _duration = new() { Style = OndaLabelStyle.Title };
    readonly OndaLabel _cost = new() { Style = OndaLabelStyle.Title };
    readonly OndaLabel _note = new() { Style = OndaLabelStyle.Muted };
    readonly Control[][] _rows;

    public NumberTimePage() : base("Sayı ve saat girişi", "OndaNumericUpDown ve OndaTimePicker: ↑/↓, Page tuşları, fare tekerleği; saatte \"930\" yazıp Enter. Gece yarısını geçen vardiya doğru hesaplanır.")
    {
        _staff.DataSource = new List<string> { "Ayşe Demir", "Mehmet Kaya", "Elif Yıldız", "Can Aydın", "Zeynep Şahin", "Burak Çelik" };
        _staff.SelectedItem = "Ayşe Demir";
        _start.Value = new TimeSpan(22, 0, 0);
        _end.Value = new TimeSpan(6, 0, 0);
        _break.Value = 45;
        _people.Value = 4;
        _rate.Value = 185.5m;

        _rows = new[]
        {
            Row(_staff),
            Row(_start, _end),
            Row(_break, _people, _rate),
        };

        foreach (var n in new[] { _break, _people, _rate }) n.ValueChanged += (_, _) => Recalc();
        _start.ValueChanged += (_, _) => Recalc();
        _end.ValueChanged += (_, _) => Recalc();

        _card.Controls.Add(_duration);
        _card.Controls.Add(_cost);
        _card.Controls.Add(_note);
        Controls.Add(_card);
        Recalc();
    }

    /// <summary>Çalışma süresi; bitiş başlangıçtan küçükse ertesi güne geçer (22:00–06:00 = 8 saat).</summary>
    static TimeSpan Worked(TimeSpan start, TimeSpan end, int breakMin)
    {
        var span = end - start;
        if (span <= TimeSpan.Zero) span += TimeSpan.FromHours(24);
        span -= TimeSpan.FromMinutes(breakMin);
        return span < TimeSpan.Zero ? TimeSpan.Zero : span;
    }

    void Recalc()
    {
        if (_start.Value is not { } s || _end.Value is not { } e)
        {
            _duration.Text = "Çalışma süresi: -";
            _cost.Text = "Tahmini maliyet: -";
            _note.Text = "Başlangıç ve bitiş saatini girin.";
            return;
        }
        int brk = (int)(_break.Value ?? 0);
        var w = Worked(s, e, brk);
        decimal people = _people.Value ?? 1, rate = _rate.Value ?? 0;
        decimal cost = (decimal)w.TotalHours * rate * people;
        _duration.Text = $"Çalışma süresi: {(int)w.TotalHours} sa {w.Minutes:00} dk";
        _cost.Text = $"Tahmini maliyet: {cost:N2} ₺";
        _note.Text = e <= s ? "Vardiya gece yarısını geçiyor (ertesi gün biter)." : "Vardiya aynı gün içinde bitiyor.";
    }

    protected override void LayoutPage(Rectangle r)
    {
        int w = Math.Min(r.Width, 760);
        _card.SetBounds(r.X, r.Y, w, 10);
        int y = Rows(_card, _rows);
        _duration.Location = new Point(18, y);
        _cost.Location = new Point(18, y + 32);
        _note.Location = new Point(18, y + 64);
        _card.Height = y + 100;
    }
}
