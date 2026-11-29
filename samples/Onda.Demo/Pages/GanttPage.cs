#if ONDA_PRO
namespace Onda.Demo.Pages;

/// <summary>"ERP geçişi" projesinin zaman çizelgesi: çubukları sürükleyin, kenarından uzatın, bağımlılıklar ileri itilir.</summary>
sealed class GanttPage : PageBase
{
    readonly OndaGantt _gantt = new();
    readonly OndaSwitch _auto = new() { Text = "Bağımlıları otomatik it", Checked = true, Width = 214 };
    readonly OndaSwitch _deps = new() { Text = "Bağımlılık okları", Checked = true, Width = 172 };
    readonly OndaButton _expand = new() { Text = "Tümünü aç", Kind = OndaButtonKind.Soft, ButtonSize = OndaButtonSize.Small, Width = 112 };
    readonly OndaButton _collapse = new() { Text = "Tümünü kapat", Kind = OndaButtonKind.Secondary, ButtonSize = OndaButtonSize.Small, Width = 124 };

    public GanttPage() : base("Proje çizelgesi", "ERP geçişi projesi. Çubuğu sürükleyerek taşıyın, kenarından süreyi değiştirin, alttaki tutamaçla ilerlemeyi ayarlayın; Ctrl+tekerlek yakınlaştırır.")
    {
        foreach (var t in GanttSample.Build(DateTime.Today)) _gantt.Tasks.Add(t);
        _gantt.TimeScale = OndaGanttScale.Week; // 27 görevlik proje haftalık ölçekte tek bakışta görünür
        _auto.CheckedChanged += (_, _) => _gantt.AutoSchedule = _auto.Checked;
        _deps.CheckedChanged += (_, _) => _gantt.ShowDependencies = _deps.Checked;
        _expand.Click += (_, _) => _gantt.ExpandAll();
        _collapse.Click += (_, _) => _gantt.CollapseAll();

        _gantt.TaskChanged += (_, e) =>
        {
            string what = e.Change switch
            {
                OndaGanttChange.Moved => "taşındı",
                OndaGanttChange.Resized => "süresi değişti",
                _ => $"ilerleme %{(int)Math.Round(e.Task.Progress * 100)}",
            };
            string extra = e.Affected.Count > 0 ? $" · {e.Affected.Count} bağımlı görev ileri itildi" : "";
            OndaToast.Success(e.Task.Name + " " + what + extra, "Çizelge");
        };
        _gantt.TaskActivated += (_, e) =>
        {
            var t = e.Task;
            var ci = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            string who = t.Assignee.Length > 0 ? t.Assignee : "Atanmadı";
            OndaMessageBox.Info(this,
                $"Tarih: {t.Start.ToString("d MMMM", ci)} – {t.LastDay.ToString("d MMMM yyyy", ci)}\nSüre: {t.Duration} gün\nSorumlu: {who}\nİlerleme: %{(int)Math.Round(t.Progress * 100)}",
                t.Name);
        };

        Controls.AddRange(new Control[] { _auto, _deps, _expand, _collapse, _gantt });
    }

    protected override void LayoutPage(Rectangle r)
    {
        int h = _auto.Height;
        _auto.Location = new Point(r.X, r.Y);
        _deps.Location = new Point(_auto.Right + 16, r.Y);
        _collapse.Location = new Point(r.Right - _collapse.Width, r.Y + (h - _collapse.Height) / 2);
        _expand.Location = new Point(_collapse.Left - 10 - _expand.Width, r.Y + (h - _expand.Height) / 2);
        int top = r.Y + h + 14;
        _gantt.SetBounds(r.X, top, r.Width, Math.Max(200, r.Bottom - top));
    }
}

/// <summary>"ERP geçişi" örnek verisi (demo ve testler için).</summary>
static class GanttSample
{
    public static List<OndaGanttTask> Build(DateTime today)
    {
        // Proje, bugünden 6 hafta önceki pazartesi başlar
        var p0 = GanttTimeStart(today);
        var all = new Dictionary<string, OndaGanttTask>();
        var roots = new List<OndaGanttTask>();
        OndaGanttTask phase = null!;

        void Phase(string name)
        {
            phase = new OndaGanttTask(name, p0, 1);
            roots.Add(phase);
        }
        void Link(OndaGanttTask t, string[] after)
        {
            foreach (var a in after) t.AddPredecessor(all[a]);
        }
        void T(string key, string name, int start, int days, double prog, string who, params string[] after)
        {
            var t = new OndaGanttTask(name, p0.AddDays(start), days) { Progress = prog, Assignee = who };
            phase.AddChild(t);
            all[key] = t;
            Link(t, after);
        }
        void M(string key, string name, int day, double prog, string who, params string[] after)
        {
            var t = OndaGanttTask.Milestone(name, p0.AddDays(day));
            t.Progress = prog;
            t.Assignee = who;
            phase.AddChild(t);
            all[key] = t;
            Link(t, after);
        }

        const string Ayse = "Ayşe Demir", Mehmet = "Mehmet Kaya", Selin = "Selin Aksoy", Burak = "Burak Yıldız", Elif = "Elif Çelik", Can = "Can Öztürk";

        Phase("Hazırlık ve analiz");
        M("basla", "Proje başlangıç toplantısı", 0, 1, Selin);
        T("surec", "Mevcut süreç analizi", 1, 7, 1, Ayse, "basla");
        T("gerek", "Gereksinim toplantıları", 8, 9, 1, Mehmet, "surec");
        T("kalite", "Veri kalitesi değerlendirmesi", 8, 7, 1, Burak, "surec");
        M("onay", "Analiz onayı", 17, 1, Selin, "gerek", "kalite");

        Phase("Kurulum ve yapılandırma");
        T("sunucu", "Sunucu ve ağ kurulumu", 18, 7, 1, Can, "onay");
        T("test", "Test ortamı kurulumu", 25, 5, 1, Can, "sunucu");
        T("yetki", "Yetki ve rol matrisi", 18, 10, 1, Elif, "onay");
        T("muh", "Muhasebe modülü yapılandırması", 30, 14, 0.8, Ayse, "test", "yetki");
        T("stok", "Stok ve depo modülü yapılandırması", 30, 12, 0.9, Mehmet, "test");
        T("efatura", "e-Fatura entegrasyonu", 35, 14, 0.45, Burak, "test");
        T("banka", "Banka entegrasyonu", 44, 10, 0, Burak, "muh");

        Phase("Veri aktarımı");
        T("cari", "Cari hesap aktarımı", 44, 8, 0, Ayse, "muh");
        T("stokkart", "Stok kartı aktarımı", 42, 8, 0.1, Mehmet, "stok");
        T("acilis", "Açılış bakiyeleri", 52, 6, 0, Ayse, "cari");
        T("dogrula", "Aktarım doğrulama ve mutabakat", 58, 5, 0, Elif, "acilis", "stokkart");

        Phase("Eğitim");
        T("materyal", "Eğitim materyallerinin hazırlanması", 44, 10, 0.15, Elif, "muh");
        T("yonetici", "Yönetici eğitimi", 54, 3, 0, Selin, "materyal");
        T("muhegitim", "Muhasebe ekibi eğitimi", 57, 5, 0, Ayse, "yonetici");
        T("depoegitim", "Depo ekibi eğitimi", 57, 4, 0, Mehmet, "yonetici");
        T("satisegitim", "Satış ekibi eğitimi", 62, 4, 0, Burak, "muhegitim");

        Phase("Test ve canlıya geçiş");
        T("uat", "Kullanıcı kabul testleri", 66, 12, 0, Selin, "dogrula", "satisegitim");
        T("yuk", "Yük ve performans testi", 66, 6, 0, Can, "dogrula");
        T("hata", "Hata düzeltmeleri", 78, 7, 0, Mehmet, "uat", "yuk");
        T("prova", "Canlıya geçiş provası", 85, 3, 0, Can, "hata");
        M("canli", "Canlıya geçiş", 88, 0, Selin, "prova");
        T("destek", "Canlı destek dönemi", 89, 14, 0, Elif, "canli");

        return roots;
    }

    /// <summary>Bugünden 41 gün önceki pazartesi: bugün proje takviminin yaklaşık 6. haftasına düşer.</summary>
    static DateTime GanttTimeStart(DateTime today)
    {
        var d = today.Date.AddDays(-41);
        return d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
    }
}
#endif
