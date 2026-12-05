namespace Onda.Atolye.Samples;

sealed class UndoSample : ActionSample
{
    OndaPanel? _stage;
    OndaUndoSession? _session;
    readonly OndaUndoStack _stack = new();
    OndaTextBox _title = null!, _city = null!;
    OndaSwitch _active = null!;
    OndaButton _undo = null!, _redo = null!;

    public override string Title => "Geri al ve yinele";
    public override string Group => "Pencereler ve araçlar";
    public override string Summary => "Formdaki alan değişikliklerini kaydeder; Ctrl+Z geri alır, Ctrl+Y yineler. Tek satır kodla (OndaUndo.Attach) bütün forma eklenir.";
    public override string Icon => "";
    public override Type ComponentType => typeof(OndaUndo);

    public override void Build(OndaPanel stage)
    {
        _stage = stage;
        _title = new OndaTextBox { Label = "Ünvan", Text = "Ege Yapı Malzemeleri", Width = 320, Location = new Point(24, 24) };
        _city = new OndaTextBox { Label = "Şehir", Text = "İzmir", Width = 200, Location = new Point(364, 24) };
        _active = new OndaSwitch { Text = "Aktif müşteri", Checked = true, Width = 200, Location = new Point(24, 100) };
        _undo = new OndaButton { Text = "Geri al", Kind = OndaButtonKind.Soft, Width = 110, Location = new Point(24, 150) };
        _redo = new OndaButton { Text = "Yinele", Kind = OndaButtonKind.Soft, Width = 110, Location = new Point(144, 150) };
        stage.Controls.AddRange(new Control[]
        {
            _title, _city, _active, _undo, _redo,
            new OndaLabel { Text = "Alanları değiştirip Ctrl+Z / Ctrl+Y deneyin.", Style = OndaLabelStyle.Muted, Location = new Point(280, 160), AutoSize = true },
        });
        _undo.Click += (_, _) => _stack.Undo();
        _redo.Click += (_, _) => _stack.Redo();
        _stack.MarkSaved();
    }

    public override void Unload() => _session?.Dispose();

    [Senaryo("Formu izlemeye al", "OndaUndo.Attach(form, yığın): alt kontrollerdeki değişiklikler yığına kaydedilir, Ctrl+Z/Ctrl+Y çalışır.")]
    void Attach()
    {
        _session?.Dispose();
        _session = OndaUndo.Attach(_stage!, _stack);
        OndaToast.Success(_session.TrackedCount + " alan izleniyor. Bir alanı değiştirip Ctrl+Z'ye basın.");
    }

    [Senaryo("Geri al ve yinele kodla", "Yığının Undo ve Redo metotları; CanUndo/CanRedo ile düğme durumu denetlenir.")]
    void UndoRedo()
    {
        if (_stack.CanUndo) _stack.Undo();
        OndaToast.Info(_stack.UndoText + " | " + _stack.RedoText);
    }

    [Senaryo("Düğmeleri yığına bağla", "BindButtons: Geri al / Yinele düğmeleri yığına göre kendiliğinden etkin ya da pasif olur.")]
    void Bind()
    {
        OndaUndo.BindButtons(_undo, _redo, _stack);
        OndaToast.Success("Düğmeler artık yığın durumunu izliyor.");
    }

    [Senaryo("Toplu değişiklik tek adım", "BeginGroup içindeki değişiklikler tek geri alma adımı olur.")]
    void Batch()
    {
        using (_stack.BeginGroup("Örnek veri"))
        {
            _title.Text = "Marmara Hırdavat A.Ş.";
            _city.Text = "İstanbul";
            _active.Checked = false;
        }
    }

    [Senaryo("Kaydedilmedi durumu", "MarkSaved anı işaretler; IsDirty, o andan sonra değişiklik var mı söyler.")]
    void Dirty()
    {
        OndaToast.Info(_stack.IsDirty ? "Kaydedilmemiş değişiklik var." : "Her şey kaydedildi.");
        _stack.MarkSaved();
    }
}
