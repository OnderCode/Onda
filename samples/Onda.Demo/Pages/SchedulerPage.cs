#if ONDA_PRO
namespace Onda.Demo.Pages;

/// <summary>Randevu takvimi: kuaför salonu (4 personel). Gün, Hafta, Ay ve Kaynak görünümleri.</summary>
sealed class SchedulerPage : PageBase
{
    /// <summary>Yeni randevu formunun veri nesnesi.</summary>
    sealed class Booking
    {
        public string Customer { get; set; } = "";
        public string Service { get; set; } = "";
        public string Staff { get; set; } = "";
    }

    static readonly (string Name, int Minutes)[] Services =
    {
        ("Saç kesimi", 45), ("Boya", 120), ("Fön", 30), ("Manikür", 60), ("Sakal tıraşı", 30),
        ("Röfle", 150), ("Saç bakımı", 60), ("Pedikür", 60), ("Kalıcı oje", 75),
    };

    static readonly string[] Customers =
    {
        "Ayşe Demir", "Zeynep Arslan", "Fatma Koç", "Merve Aydın", "Selin Öztürk", "Burcu Çelik", "Derya Kılıç", "Esra Güneş",
        "Hande Polat", "İpek Acar", "Nur Yalçın", "Seda Karaca", "Gizem Tuna", "Pınar Erdem", "Emre Bulut", "Oğuz Tekin",
        "Kerem Aksoy", "Serkan Doğan", "Murat Şen", "Barış Özkan", "Tolga Avcı", "Cem Yavuz",
    };

    readonly OndaScheduler _cal = new();
    readonly OndaSegmented _filter = new() { Height = 38 };
    readonly List<OndaResource> _staff = new();

    public SchedulerPage() : base("Randevu takvimi", "Boş alanı sürükleyin: yeni randevu  •  Kartı sürükleyin: taşı  •  Alt kenarı: süre  •  Çift tık: aç  •  Delete: sil")
    {
        _staff.Add(new OndaResource("ayse", "Ayşe Demir", OndaScheduler.DefaultPalette[0]) { Subtitle = "Kıdemli kuaför" });
        _staff.Add(new OndaResource("mehmet", "Mehmet Kaya", OndaScheduler.DefaultPalette[1]) { Subtitle = "Erkek kuaförü" });
        _staff.Add(new OndaResource("elif", "Elif Şahin", OndaScheduler.DefaultPalette[2]) { Subtitle = "Renk uzmanı" });
        _staff.Add(new OndaResource("can", "Can Yıldız", OndaScheduler.DefaultPalette[3]) { Subtitle = "El ve ayak bakımı" });
        foreach (var s in _staff) _cal.Resources.Add(s);

        Seed();

        _filter.Items = new[] { "Tüm personel" }.Concat(_staff.Select(s => s.Name.Split(' ')[0])).ToArray();
        _filter.SelectedIndexChanged += (_, _) =>
        {
            int i = _filter.SelectedIndex;
            for (int k = 0; k < _staff.Count; k++) _staff[k].Visible = i == 0 || i == k + 1;
        };

        _cal.SlotSelected += OnSlotSelected;
        _cal.AppointmentChanging += OnChanging;
        _cal.AppointmentChanged += (_, e) => OndaToast.Success($"{e.Appointment.Title} güncellendi: {e.Appointment.Start:ddd HH:mm}–{e.Appointment.End:HH:mm}");
        _cal.AppointmentActivated += (_, e) => ShowDetails(e.Appointment);
        _cal.AppointmentDeleting += (_, e) =>
        {
            if (!OndaMessageBox.Ask(FindForm(), $"{e.Appointment.Title} ({e.Appointment.Subtitle}) silinsin mi?", "Randevuyu sil")) e.Cancel = true;
            else OndaToast.Warning("Randevu silindi.");
        };

        Controls.Add(_filter);
        Controls.Add(_cal);
    }

    // ---------------- Veri ----------------

    void Seed()
    {
        var monday = SchedulerMathPublic.WeekStart(DateTime.Today);
        var rnd = new Random(2611);
        var menu = new Dictionary<string, string[]>
        {
            ["ayse"] = new[] { "Saç kesimi", "Fön", "Saç bakımı", "Boya" },
            ["mehmet"] = new[] { "Saç kesimi", "Sakal tıraşı", "Saç kesimi", "Fön" },
            ["elif"] = new[] { "Boya", "Röfle", "Fön", "Saç bakımı" },
            ["can"] = new[] { "Manikür", "Pedikür", "Kalıcı oje", "Manikür" },
        };
        for (int d = 0; d < 6; d++)
        {
            var day = monday.AddDays(d);
            foreach (var s in _staff)
            {
                if (s.Id as string == "mehmet" && d == 2) continue;                // yıllık izin günü
                if (s.Id as string == "elif" && d is 3 or 4) continue;             // seminer
                int cursor = 9 * 60 + _staff.IndexOf(s) * 45 + rnd.Next(0, 4) * 15;
                var names = menu[(string)s.Id!];
                while (true)
                {
                    string pick = names[rnd.Next(names.Length)];
                    var svc = Services.First(x => x.Name == pick);
                    int len = svc.Minutes;
                    if (cursor + len > 18 * 60 + 30) break;
                    if (cursor < 13 * 60 && cursor + len > 13 * 60) cursor = 14 * 60;      // öğle arası
                    var a = new OndaAppointment(day.AddMinutes(cursor), day.AddMinutes(cursor + len), svc.Name, s.Id)
                    {
                        Subtitle = Customers[rnd.Next(Customers.Length)],
                    };
                    _cal.Appointments.Add(a);
                    cursor += len + 15 * rnd.Next(4, 14);
                    if (cursor + 30 > 18 * 60 + 30) break;
                }
            }
        }
        // Tüm gün / çok günlü
        _cal.Appointments.Add(new OndaAppointment(monday.AddDays(2), monday.AddDays(3), "Yıllık izin", "mehmet") { AllDay = true, Subtitle = "Mehmet Kaya" });
        _cal.Appointments.Add(new OndaAppointment(monday.AddDays(3), monday.AddDays(5), "Renk semineri", "elif") { AllDay = true, Subtitle = "İstanbul" });
        _cal.Appointments.Add(new OndaAppointment(monday.AddDays(5).AddHours(19), monday.AddDays(5).AddHours(20), "Salon kapanış sayımı", "can") { IsReadOnly = true, Subtitle = "Kasa ve stok" });
    }

    // ---------------- Olaylar ----------------

    static OndaAppointment? FindConflict(IEnumerable<OndaAppointment> all, OndaAppointment self, DateTime start, DateTime end, object? res)
        => all.FirstOrDefault(o => !ReferenceEquals(o, self) && !o.AllDay && Equals(o.ResourceId, res) && o.Start < end && start < o.End);

    void OnChanging(object? sender, OndaAppointmentChangingEventArgs e)
    {
        if (e.Appointment.AllDay) return;
        var other = FindConflict(_cal.Appointments, e.Appointment, e.NewStart, e.NewEnd, e.NewResourceId);
        if (other == null) return;
        e.Cancel = true;
        var who = _staff.FirstOrDefault(s => Equals(s.Id, e.NewResourceId))?.Name ?? "Personel";
        OndaToast.Warning($"{who} bu saatte başka bir randevuda: {other.Title}, {other.Start:HH:mm}–{other.End:HH:mm}.", "Çakışma");
    }

    void OnSlotSelected(object? sender, OndaSlotSelectedEventArgs e)
    {
        var visible = _staff.Where(s => s.Visible).ToList();
        var staff = _staff.FirstOrDefault(s => Equals(s.Id, e.ResourceId)) ?? visible.FirstOrDefault() ?? _staff[0];
        var item = new Booking { Service = Services[0].Name, Staff = staff.Name };
        string when = e.AllDay ? $"{e.Start:d MMM}" : $"{e.Start:ddd d MMM  HH:mm}–{e.End:HH:mm}";
        bool ok = OndaEditForm<Booking>.Edit(FindForm(), item, $"Yeni randevu  •  {when}", f =>
        {
            var service = new OndaComboBox { Label = "Hizmet", Required = true };
            foreach (var s in Services) service.Items.Add(s.Name);
            var who = new OndaComboBox { Label = "Personel", Required = true };
            foreach (var s in _staff) who.Items.Add(s.Name);
            f.AddRow(f.Bind(new OndaTextBox { Label = "Müşteri", Required = true }, x => x.Customer, (x, v) => x.Customer = v ?? ""));
            f.AddRow(f.Bind(service, x => x.Service, (x, v) => x.Service = v ?? ""), f.Bind(who, x => x.Staff, (x, v) => x.Staff = v ?? ""));
        }, isNew: true);
        _cal.ClearSlotSelection();
        if (!ok) return;

        var res = _staff.First(s => s.Name == item.Staff);
        var start = e.Start;
        var end = e.End;
        if (!e.AllDay && (end - start).TotalMinutes <= _cal.SlotMinutes)
            end = start.AddMinutes(Services.First(s => s.Name == item.Service).Minutes);   // tek dilim: hizmet süresi
        var appt = new OndaAppointment(start, end, item.Service, res.Id) { Subtitle = item.Customer, AllDay = e.AllDay };
        var clash = e.AllDay ? null : FindConflict(_cal.Appointments, appt, start, end, res.Id);
        if (clash != null)
        {
            OndaToast.Warning($"{res.Name} bu saatte başka bir randevuda: {clash.Title}, {clash.Start:HH:mm}–{clash.End:HH:mm}.", "Çakışma");
            return;
        }
        _cal.Appointments.Add(appt);
        _cal.SelectedAppointment = appt;
        OndaToast.Success($"{item.Customer} için {item.Service.ToLowerInvariant()} randevusu eklendi.", "Yeni randevu");
    }

    void ShowDetails(OndaAppointment a)
    {
        var who = _staff.FirstOrDefault(s => Equals(s.Id, a.ResourceId))?.Name ?? "-";
        string when = a.AllDay ? $"{a.Start:d MMMM dddd}" : $"{a.Start:d MMMM dddd, HH:mm}–{a.End:HH:mm}";
        OndaMessageBox.Info(FindForm(), $"{a.Subtitle}\n{when}\nPersonel: {who}", a.Title);
    }

    // ---------------- Yerleşim ----------------

    protected override void LayoutPage(Rectangle r)
    {
        _filter.SetBounds(r.X, r.Y, Math.Min(460, r.Width), 38);
        _cal.SetBounds(r.X, r.Y + 38 + 14, r.Width, Math.Max(200, r.Height - 38 - 14));
    }

    /// <summary>Demoda haftanın başı (iç yardımcıya bağımlı olmamak için).</summary>
    static class SchedulerMathPublic
    {
        public static DateTime WeekStart(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));
    }

    /// <summary>Ekran görüntüsü ve test için takvime erişim.</summary>
    public OndaScheduler Calendar => _cal;
}
#endif
