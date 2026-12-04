namespace Onda.Demo.Pages;

/// <summary>Geri al / yinele: alanları değiştirin, Ctrl+Z / Ctrl+Y ile gezin; araç çubuğu ve geçmiş listesi aynı yığını kullanır.</summary>
sealed class UndoPage : PageBase
{
    readonly OndaCard _form = new() { Title = "Tedarikçi kartı", Icon = "" };
    readonly OndaCard _history = new() { Title = "Değişiklik geçmişi", Icon = "" };
    readonly OndaToolbar _bar = new();
    readonly OndaTextBox _title = new() { Label = "Ünvan", Text = "Ege Yapı Malzemeleri Ltd. Şti." };
    readonly OndaTextBox _tax = new() { Label = "Vergi no", Kind = OndaInputKind.Vkn, Text = "1234567890" };
    readonly OndaComboBox _city = new() { Label = "Şehir" };
    readonly OndaNumericUpDown _limit = new() { Label = "Kredi limiti (₺)", Minimum = 0, Maximum = 10_000_000, DecimalPlaces = 0, Increment = 5000, Value = 250000 };
    readonly OndaDatePicker _due = new() { Label = "Vade tarihi", Value = new DateTime(2026, 12, 31) };
    readonly OndaSwitch _active = new() { Text = "Aktif tedarikçi", Checked = true, Width = 200 };
    readonly OndaSegmented _priority = new() { Items = new[] { "Düşük", "Orta", "Yüksek" }, SelectedIndex = 1 };
    readonly OndaTagBox _tags = new() { MaxLines = 2 };
    readonly OndaRating _rating = new() { Value = 3 };
    readonly OndaButton _fill = new() { Text = "Örnek veri doldur", Kind = OndaButtonKind.Soft, Width = 160 };
    readonly OndaButton _saved = new() { Text = "Kaydedildi say", Kind = OndaButtonKind.Soft, Width = 150 };
    readonly OndaBadge _dirty = new() { Kind = OndaBadgeKind.Warning, Text = "Kaydedilmedi" };
    readonly OndaLabel _hint = new() { Style = OndaLabelStyle.Muted, Text = "Ctrl+Z geri alır, Ctrl+Y ya da Ctrl+Shift+Z yineler. Aynı alana arka arkaya yazılan harfler tek adım sayılır." };
    readonly OndaTimeline _timeline = new() { NewestFirst = true, AnimateNewItems = false };
    readonly OndaUndoSession _session;
    readonly OndaUndoStack _stack = new();

    public UndoPage() : base("Geri al ve yinele",
        "Formdaki her değişiklik kaydedilir. Ctrl+Z / Ctrl+Y formun her yerinde çalışır; geri alınan alana odak gider ve kısa süre vurgulanır.")
    {
        foreach (var c in new[] { "İzmir", "İstanbul", "Ankara", "Bursa", "Antalya" }) _city.Items.Add(c);
        _city.SelectedItem = "İzmir";
        _tags.SetTags(new[] { "Toptan", "İzmir" });

        // araç çubuğu: Geri al / Yinele düğmeleri yığına bağlı
        var undo = _bar.AddAction(OndaAction.Undo);
        var redo = _bar.AddAction(OndaAction.Redo);
        _bar.AddSeparator();
        _bar.AddSpacer();

        _session = OndaUndo.Attach(this, _stack);
        OndaUndo.BindButtons(undo, redo, _stack);
        _stack.MarkSaved();
        _stack.Changed += (_, _) => RefreshHistory();

        _fill.Click += (_, _) =>
        {
            using (_stack.BeginGroup("Örnek veri"))
            {
                _title.Text = "Marmara Hırdavat A.Ş.";
                _city.SelectedItem = "İstanbul";
                _limit.Value = 480000;
                _priority.SelectedIndex = 2;
                _rating.Value = 5;
            }
        };
        _saved.Click += (_, _) => _stack.MarkSaved();

        _form.Controls.AddRange(new Control[] { _bar, _title, _tax, _city, _limit, _due, _active, _priority, _tags, _rating, _fill, _saved, _dirty });
        _history.Controls.Add(_timeline);
        Controls.AddRange(new Control[] { _form, _history, _hint });
        RefreshHistory();
    }

    void RefreshHistory()
    {
        _dirty.Visible = _stack.IsDirty;
        _timeline.Items.Clear();
        foreach (var e in _stack.History)
        {
            _timeline.Items.Add(new OndaTimelineItem(e.Time, e.Name, e.IsUndone ? OndaStrings.Current.Undo : "",
                e.IsUndone ? OndaTimelineKind.Neutral : OndaTimelineKind.Info));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _session.Dispose();
        base.Dispose(disposing);
    }

    protected override void LayoutPage(Rectangle r)
    {
        int formW = Math.Min(560, r.Width * 11 / 20);
        _hint.MaximumSize = new Size(r.Width, 0);
        _hint.Location = new Point(r.X, r.Bottom - _hint.Height);
        int cardsH = Math.Max(300, _hint.Top - r.Y - 12);
        _form.SetBounds(r.X, r.Y, formW, cardsH);
        _history.SetBounds(r.X + formW + Gap, r.Y, r.Width - formW - Gap, cardsH);

        int inner = _form.Width - 36, y = _form.ContentTop - 4;
        _bar.SetBounds(8, y, _form.Width - 16, _bar.Height);
        y += _bar.Height + 10;
        int half = (inner - 14) / 2;
        _title.SetBounds(18, y, inner, _title.Height); y += _title.Height + 8;
        _tax.SetBounds(18, y, half, _tax.Height); _city.SetBounds(18 + half + 14, y, half, _city.Height); y += _tax.Height + 8;
        _limit.SetBounds(18, y, half, _limit.Height); _due.SetBounds(18 + half + 14, y, half, _due.Height); y += _limit.Height + 8;
        _priority.SetBounds(18, y, Math.Min(inner, 260), _priority.Height);
        _active.Location = new Point(18 + Math.Min(inner, 260) + 14, y + (_priority.Height - _active.Height) / 2);
        y += _priority.Height + 10;
        _tags.SetBounds(18, y, inner, _tags.Height); y += _tags.Height + 10;
        _rating.Location = new Point(18, y); y += _rating.Height + 10;
        _fill.Location = new Point(18, y);
        _saved.Location = new Point(18 + _fill.Width + 10, y);
        _dirty.Location = new Point(_form.Width - 18 - _dirty.Width, y + (_fill.Height - _dirty.Height) / 2);

        _timeline.SetBounds(12, _history.ContentTop, _history.Width - 24, Math.Max(100, _history.Height - _history.ContentTop - 12));
    }
}
