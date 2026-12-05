#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaSchedulerSample : Sample<OndaScheduler>
{
    public override string Title => "Randevu takvimi";
    public override string Group => "Onda Pro";
    public override string Summary => "Gün, hafta, ay ve kaynak (personel/oda) görünümlü randevu takvimi; sürükleyerek oluşturma, taşıma ve süre değiştirme. Salon, klinik, servis planı için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "View", "Date", "WorkWeek", "SlotMinutes", "DayStart", "DayEnd", "ShowNowIndicator" };

    protected override OndaScheduler Create(OndaPanel stage)
    {
        var cal = new OndaScheduler { Dock = DockStyle.Fill, View = OndaSchedulerView.Week, DayStart = 8, DayEnd = 19 };
        cal.Resources.Add(new OndaResource("ayse", "Ayşe Demir", OndaScheduler.DefaultPalette[0]) { Subtitle = "Kıdemli kuaför" });
        cal.Resources.Add(new OndaResource("mehmet", "Mehmet Kaya", OndaScheduler.DefaultPalette[1]) { Subtitle = "Erkek kuaförü" });

        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        cal.Appointments.Add(new OndaAppointment(monday.AddHours(10), monday.AddHours(11), "Saç kesimi", "ayse") { Subtitle = "Zeynep Arslan" });
        cal.Appointments.Add(new OndaAppointment(monday.AddDays(1).AddHours(13), monday.AddDays(1).AddHours(15), "Boya", "ayse") { Subtitle = "Fatma Koç" });
        cal.Appointments.Add(new OndaAppointment(monday.AddDays(1).AddHours(9), monday.AddDays(1).AddHours(9.5), "Sakal tıraşı", "mehmet") { Subtitle = "Emre Bulut" });
        cal.Appointments.Add(new OndaAppointment(monday.AddDays(2).AddHours(11), monday.AddDays(2).AddHours(12), "Saç kesimi", "mehmet") { Subtitle = "Kerem Aksoy" });
        stage.Controls.Add(cal);
        return cal;
    }

    [Senaryo("Görünümü değiştir", "View özelliği Day, Week, Month ve Timeline görünümleri arasında geçer; kullanıcı üstteki anahtarla da değiştirir.")]
    void ChangeView() => C.View = C.View == OndaSchedulerView.Month ? OndaSchedulerView.Day : OndaSchedulerView.Month;

    [Senaryo("Randevu ekle", "Appointments koleksiyonuna OndaAppointment eklenir: başlangıç, bitiş, başlık ve kaynak.")]
    void AddAppointment()
    {
        var start = DateTime.Today.AddHours(15);
        var appt = new OndaAppointment(start, start.AddMinutes(90), "Röfle", "ayse") { Subtitle = "Selin Öztürk", Location = "Koltuk 2" };
        C.Appointments.Add(appt);
        C.Date = DateTime.Today;
        C.EnsureVisible(appt);
    }

    [Senaryo("Kaynak görünümü", "Timeline görünümü personeli satır yapar; TimelineScale gün ya da saat ölçeği seçer.")]
    void TimelineView()
    {
        C.View = OndaSchedulerView.Timeline;
        C.TimelineScale = OndaTimelineScale.Hours;
        C.Date = DateTime.Today;
    }

    [Senaryo("Çalışma saatleri", "WorkWeek hafta sonunu gizler; DayStart/DayEnd görünen saat aralığını, SlotMinutes ızgara adımını belirler.")]
    void WorkingHours()
    {
        C.View = OndaSchedulerView.Week;
        C.WorkWeek = true;
        C.DayStart = 9;
        C.DayEnd = 18;
        C.SlotMinutes = 30;
    }

    [Senaryo("Boş alan seçilince", "SlotSelected, kullanıcının sürükleyip seçtiği zaman aralığını verir; yeni randevu formu burada açılır.")]
    void HandleSlot()
    {
        C.SlotSelected += (s, e) => OndaToast.Info($"{e.Start:ddd HH:mm} - {e.End:HH:mm}", "Seçilen aralık");
        OndaToast.Success("Şimdi takvimde boş bir alanı sürükleyin.");
    }

    [Senaryo("Taşımayı denetle", "AppointmentChanging iptal edilebilir; burada 18:00'den sonraya taşıma engellenir.")]
    void GuardMoves()
    {
        C.AppointmentChanging += (s, e) =>
        {
            if (e.NewEnd.TimeOfDay > TimeSpan.FromHours(18))
            {
                e.Cancel = true;
                OndaToast.Warning("Mesai 18:00'de biter.", e.Appointment.Title);
            }
        };
        OndaToast.Success("Şimdi bir randevuyu 18:00'den sonraya taşıyın.");
    }
}
#endif
