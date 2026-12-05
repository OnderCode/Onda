#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaGanttSample : Sample<OndaGantt>
{
    public override string Title => "Proje çizelgesi (Gantt)";
    public override string Group => "Onda Pro";
    public override string Summary => "Görev listesi ve zaman çizelgesi: özet görevler, bağımlılıklar, ilerleme, kilometre taşı. Çubuğu sürükleyince bağımlı görevler ileri itilir.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "TimeScale", "AutoSchedule", "AllowEdit", "ShowDependencies", "RowHeight", "ListWidth" };

    protected override OndaGantt Create(OndaPanel stage)
    {
        var gantt = new OndaGantt { Dock = DockStyle.Fill, TimeScale = OndaGanttScale.Week };
        var start = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));

        var analysis = new OndaGanttTask("Analiz", start, 10);
        var interview = new OndaGanttTask("Kullanıcı görüşmeleri", start, 5) { Assignee = "Selin", Progress = 1 };
        var spec = new OndaGanttTask("Gereksinim belgesi", start.AddDays(5), 5) { Assignee = "Mert", Progress = 0.6 };
        spec.AddPredecessor(interview);
        analysis.AddChild(interview);
        analysis.AddChild(spec);

        var build = new OndaGanttTask("Geliştirme", start.AddDays(10), 15);
        var modules = new OndaGanttTask("Modüllerin yazımı", start.AddDays(10), 10) { Assignee = "Ekip" };
        modules.AddPredecessor(spec);
        var test = new OndaGanttTask("Test", start.AddDays(20), 5) { Assignee = "Deniz" };
        test.AddPredecessor(modules);
        build.AddChild(modules);
        build.AddChild(test);

        gantt.Tasks.Add(analysis);
        gantt.Tasks.Add(build);
        gantt.Tasks.Add(OndaGanttTask.Milestone("Canlıya geçiş", start.AddDays(28)));
        stage.Controls.Add(gantt);
        return gantt;
    }

    [Senaryo("Görev ekle", "Tasks koleksiyonuna OndaGanttTask eklenir: ad, başlangıç ve gün sayısı.")]
    void AddTask()
    {
        var task = new OndaGanttTask("Eğitim", DateTime.Today.AddDays(21), 4) { Assignee = "Selin", Progress = 0.25 };
        C.Tasks.Add(task);
        C.ScrollToTask(task);
    }

    [Senaryo("Alt görev ve bağımlılık", "AddChild özet görev altına görev koyar; AddPredecessor ardıl görevi öncülün bitişine bağlar.")]
    void AddChildAndDependency()
    {
        var parent = C.Tasks.First(t => t.Name == "Geliştirme");
        var doc = new OndaGanttTask("Kullanıcı kılavuzu", DateTime.Today.AddDays(12), 6) { Assignee = "Mert" };
        doc.AddPredecessor(parent.Children[0]);
        parent.AddChild(doc);
        parent.IsExpanded = true;
    }

    [Senaryo("Zaman ölçeği", "TimeScale gün, hafta ya da ay ölçeğine geçer; DayWidth ince ayar için gün genişliğidir.")]
    void ChangeScale()
    {
        C.TimeScale = C.TimeScale == OndaGanttScale.Week ? OndaGanttScale.Day : OndaGanttScale.Week;
        C.ScrollToToday();
    }

    [Senaryo("Otomatik ileri itme", "AutoSchedule açıkken bir görev uzayınca ardıl görevler kaydırılır; kapalıyken bağımsız hareket eder.")]
    void ToggleAutoSchedule()
    {
        C.AutoSchedule = !C.AutoSchedule;
        OndaToast.Info(C.AutoSchedule ? "Bağımlı görevler itilecek" : "Bağımlı görevler yerinde kalacak", "Otomatik planlama");
    }

    [Senaryo("Değişikliği denetle", "TaskChanging iptal edilebilir; burada bir görev geçmişe taşınamaz. TaskChanged etkilenen görevleri verir.")]
    void GuardChanges()
    {
        C.TaskChanging += (s, e) =>
        {
            if (e.NewStart < DateTime.Today.AddDays(-14))
            {
                e.Cancel = true;
                OndaToast.Warning("Görev çok geriye taşınamaz.", e.Task.Name);
            }
        };
        C.TaskChanged += (s, e) => OndaToast.Success($"{e.Task.Name}: {e.Change}, {e.Affected.Count} görev etkilendi");
        OndaToast.Success("Şimdi bir çubuğu sürükleyin.");
    }

    [Senaryo("Salt okunur ve yalın", "AllowEdit false yapılınca çubuklar sürüklenmez; ShowToolbar ve ShowDependencies gösterimi sadeleştirir.")]
    void ReadOnly()
    {
        C.AllowEdit = false;
        C.ShowToolbar = false;
        C.ShowDependencies = false;
    }
}
#endif
