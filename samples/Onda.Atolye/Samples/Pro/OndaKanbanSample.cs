#if ONDA_PRO
namespace Onda.Atolye.Samples;

sealed class OndaKanbanSample : Sample<OndaKanban>
{
    public override string Title => "İş panosu (Kanban)";
    public override string Group => "Onda Pro";
    public override string Summary => "Kartları sürükleyerek kolonlar arasında taşıdığınız iş panosu: iş sınırı, arama, etiket, öncelik, atanan kişi. Servis talepleri ve görev takibi için.";
    public override string Icon => "";
    public override string[] KeyProperties => new[] { "ColumnWidth", "EnforceWipLimit", "SearchText", "SelectedCard" };

    protected override OndaKanban Create(OndaPanel stage)
    {
        var board = new OndaKanban { Dock = DockStyle.Fill };
        board.Columns.Add(new OndaKanbanColumn("new", "Yeni", Color.FromArgb(120, 130, 148)));
        board.Columns.Add(new OndaKanbanColumn("repair", "Onarımda", Color.FromArgb(140, 98, 198)) { WipLimit = 2 });
        board.Columns.Add(new OndaKanbanColumn("ready", "Teslime hazır", Color.FromArgb(86, 166, 96)));
        board.Cards.Add(new OndaKanbanCard("SRV-1", "Ekran değişimi", "new")
        {
            Description = "Dizüstü, kırık panel", Priority = OndaKanbanPriority.High, Assignee = "SA", AssigneeName = "Selin Aksoy",
            Tags = new OndaKanbanTag[] { new("Garanti", Color.FromArgb(86, 166, 96)) }, DueDate = DateTime.Today.AddDays(2),
        });
        board.Cards.Add(new OndaKanbanCard("SRV-2", "Yazıcı bakımı", "new") { Description = "Kağıt sıkışması", Priority = OndaKanbanPriority.Normal });
        board.Cards.Add(new OndaKanbanCard("SRV-3", "Anakart onarımı", "repair") { Priority = OndaKanbanPriority.Urgent, Progress = 0.4, CommentCount = 3 });
        board.Cards.Add(new OndaKanbanCard("SRV-4", "Pil değişimi", "repair") { Priority = OndaKanbanPriority.Low, Progress = 0.8 });
        board.Cards.Add(new OndaKanbanCard("SRV-5", "Sistem kurulumu", "ready") { Description = "Müşteri bekliyor" });
        stage.Controls.Add(board);
        return board;
    }

    [Senaryo("Kart ekle", "Cards koleksiyonuna OndaKanbanCard eklenir; ColumnKey kartın hangi kolonda olduğunu belirler.")]
    void AddCard()
    {
        var card = new OndaKanbanCard("SRV-" + (C.Cards.Count + 1), "Yeni servis talebi", "new")
        {
            Description = "Müşteri ve arıza bilgisini girin", Priority = OndaKanbanPriority.High, DueDate = DateTime.Today.AddDays(1),
        };
        C.Cards.Add(card);
        C.SelectedCard = card;
        C.EnsureVisible(card);
    }

    [Senaryo("Kolon ekle", "Columns koleksiyonuna anahtar, başlık ve renk verilerek yeni kolon eklenir.")]
    void AddColumn() => C.Columns.Add(new OndaKanbanColumn("done", "Teslim edildi", Color.FromArgb(104, 120, 142)));

    [Senaryo("Kartı koddan taşı", "MoveCard kartı hedef kolonun istenen sırasına koyar; iş sınırı doluysa false döner.")]
    void MoveByCode()
    {
        var card = C.Cards.First(c => c.Id == "SRV-2");
        bool ok = C.MoveCard(card, "ready", 0);
        OndaToast.Info(ok ? "Taşındı" : "Taşınamadı", card.Id);
    }

    [Senaryo("İş sınırı", "WipLimit bir kolonda en fazla kaç kart olacağını söyler; EnforceWipLimit doluysa bırakmayı reddeder.")]
    void WipLimit()
    {
        C.EnforceWipLimit = true;
        C.FindColumn("repair")!.WipLimit = 2;
        OndaToast.Success("Şimdi \"Onarımda\" kolonuna üçüncü bir kart sürükleyin.");
    }

    [Senaryo("Ara ve süz", "SearchText eşleşmeyen kartları gizler; Filter ile her koşul yazılabilir (burada yalnız acil kartlar).")]
    void SearchAndFilter()
    {
        C.Filter = card => card.Priority >= OndaKanbanPriority.High;
        C.SearchText = "";
    }

    [Senaryo("Taşıma olayları", "CardMoving iptal edilebilir, CardMoved kartın eski ve yeni kolonunu verir.")]
    void HandleMoves()
    {
        C.CardMoved += (s, e) => OndaToast.Success($"{e.Card.Id}: {e.FromColumnKey} → {e.ToColumnKey}");
        OndaToast.Success("Şimdi bir kartı başka kolona sürükleyin.");
    }
}
#endif
