using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Sihirbaz adımı: kendi içeriğini barındıran panel. İleri'ye basılırken doğrulanır.</summary>
[ToolboxItem(false)]
public class OndaWizardStep : OndaPanel
{
    string _title = "", _description = "";

    public OndaWizardStep() { UseSurface = true; Visible = false; }

    public OndaWizardStep(string title, string description = "") : this() { _title = title; _description = description; }

    /// <summary>Adım göstergesinde ve içerik başlığında görünen ad.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Title { get => _title; set { _title = value ?? ""; Parent?.Invalidate(); } }

    /// <summary>Başlığın altındaki kısa açıklama.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Description { get => _description; set { _description = value ?? ""; Parent?.Invalidate(); } }

    /// <summary>Doğrulama: false dönerse sihirbaz ilerlemez. Hata mesajını bu işlev kendisi gösterir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<bool>? Validate { get; set; }

    /// <summary>Doğrulama olayı: e.Cancel = true yapılırsa sihirbaz ilerlemez.</summary>
    public event CancelEventHandler? StepValidating;

    /// <summary>Doğrulamayı çalıştırır; geçtiyse true.</summary>
    public bool ValidateStep()
    {
        if (Validate != null && !Validate()) return false;
        if (StepValidating != null)
        {
            var a = new CancelEventArgs();
            StepValidating(this, a);
            if (a.Cancel) return false;
        }
        return true;
    }
}

/// <summary>Adım değişikliği bilgisi.</summary>
public sealed class OndaWizardStepEventArgs(int oldIndex, int newIndex) : EventArgs
{
    public int OldIndex { get; } = oldIndex;
    public int NewIndex { get; } = newIndex;
}

/// <summary>Sihirbazın adım listesi; eklenen adımı kontrol olarak da barındırır.</summary>
public sealed class OndaWizardStepCollection : Collection<OndaWizardStep>
{
    readonly OndaWizard _owner;
    internal OndaWizardStepCollection(OndaWizard owner) => _owner = owner;

    protected override void InsertItem(int index, OndaWizardStep item) { base.InsertItem(index, item); _owner.StepsChanged(item, true); }
    protected override void RemoveItem(int index) { var s = this[index]; base.RemoveItem(index); _owner.StepsChanged(s, false); }
    protected override void SetItem(int index, OndaWizardStep item) { var s = this[index]; base.SetItem(index, item); _owner.StepsChanged(s, false); _owner.StepsChanged(item, true); }
    protected override void ClearItems() { var all = this.ToArray(); base.ClearItems(); foreach (var s in all) _owner.StepsChanged(s, false); }
}

/// <summary>
/// Adım adım sihirbaz: üstte numaralı adım göstergesi (tamamlanan onay işareti, aktif vurgulu, gelecek soluk),
/// ortada o adımın paneli, altta Geri / İleri / Bitir. İleri'de mevcut adım doğrulanır.
/// </summary>
[ToolboxItem(true), DefaultEvent("Finished")]
[System.Drawing.ToolboxBitmap(typeof(OndaWizard))]
public class OndaWizard : OndaPanel
{
    int IndicatorH => Dpi(64);
    int HeadH => Dpi(72);
    int FooterH => Dpi(64);
    int OuterPad => Dpi(24);

    readonly OndaButton _back = new() { Action = OndaAction.Back };
    readonly OndaButton _next = new() { Action = OndaAction.Next };
    readonly OndaButton _cancel = new() { Action = OndaAction.Cancel, Visible = false };
    int _index, _hoverStep = -1;
    string? _finishText;
    bool _showCancel;

    /// <summary>Adım değişince (ileri, geri ya da CurrentIndex ataması).</summary>
    public event EventHandler<OndaWizardStepEventArgs>? StepChanged;
    /// <summary>Son adımda Bitir'e basılıp doğrulama geçince.</summary>
    public event EventHandler? Finished;
    /// <summary>İptal düğmesine basılınca (<see cref="ShowCancel"/>).</summary>
    public event EventHandler? Cancelled;

    public OndaWizard()
    {
        Steps = new OndaWizardStepCollection(this);
        UseSurface = true;
        Size = new Size(Dpi(640), Dpi(460));
        _back.Width = Dpi(110); _next.Width = Dpi(130); _cancel.Width = Dpi(110);
        Controls.Add(_back);
        Controls.Add(_next);
        Controls.Add(_cancel);
        _back.Click += (_, _) => Back();
        _next.Click += (_, _) => { if (IsLast) Finish(); else Next(); };
        _cancel.Click += (_, _) => Cancelled?.Invoke(this, EventArgs.Empty);
        UpdateButtons();
    }

    /// <summary>Sihirbaz adımları, sırasıyla.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public OndaWizardStepCollection Steps { get; }

    /// <summary>Son adımdaki onay düğmesinin metni.</summary>
    [Category("Onda"), DefaultValue("Bitir")]
    public string FinishText { get => _finishText ?? OndaStrings.Current.Finish; set { _finishText = value; UpdateButtons(); } }

    /// <summary>Sol altta İptal düğmesi.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ShowCancel { get => _showCancel; set { _showCancel = value; _cancel.Visible = value; } }

    /// <summary>Ekran okuyucunun okuduğu adım metni: {0} sıra, {1} toplam, {2} adım adı.</summary>
    [Category("Onda"), DefaultValue("Adım {0} / {1}: {2}")]
    public string StepAnnouncementFormat { get => _stepFormat ?? OndaStrings.Current.StepAnnouncementFormat; set => _stepFormat = value; }
    string? _stepFormat;

    /// <summary>"Adım 2 / 3: İletişim" biçiminde geçerli adım metni.</summary>
    internal string StepAnnouncement => CurrentStep is { } s
        ? string.Format(StepAnnouncementFormat, _index + 1, Steps.Count, s.Title)
        : "";

    protected override AccessibleObject CreateAccessibilityInstance() => new WizardAccessible(this);

    sealed class WizardAccessible(OndaWizard owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleRole Role => AccessibleRole.Pane;
        public override string? Name => string.IsNullOrEmpty(owner.AccessibleName) ? owner.StepAnnouncement : owner.AccessibleName;
        public override string? Value => owner.CurrentStep?.Title;
    }

    /// <summary>Etkin adım son adım mı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public bool IsLast => _index >= Steps.Count - 1;

    /// <summary>Etkin adım; adım yoksa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public OndaWizardStep? CurrentStep => _index >= 0 && _index < Steps.Count ? Steps[_index] : null;

    /// <summary>Etkin adımın sırası. Doğrulama yapmadan atlar; ileri gitmek için <see cref="Next"/>.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CurrentIndex
    {
        get => _index;
        set
        {
            int v = MathX.Clamp(value, 0, Math.Max(0, Steps.Count - 1));
            if (v == _index) return;
            int old = _index;
            _index = v;
            ShowCurrent();
            if (IsHandleCreated) CurrentStep?.Focus();
            StepChanged?.Invoke(this, new OndaWizardStepEventArgs(old, v));
            AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }
    }

    /// <summary>Mevcut adımı doğrular, geçerse bir sonrakine geçer. Geçilemezse (doğrulama ya da son adım) false.</summary>
    public bool Next()
    {
        if (CurrentStep is not { } s || IsLast) return false;
        if (!s.ValidateStep()) return false;
        CurrentIndex = _index + 1;
        return true;
    }

    /// <summary>Bir önceki adıma döner (doğrulama yok).</summary>
    public bool Back()
    {
        if (_index <= 0) return false;
        CurrentIndex = _index - 1;
        return true;
    }

    /// <summary>Son adımı doğrular ve <see cref="Finished"/> olayını tetikler. Yalnız son adımda çalışır.</summary>
    public bool Finish()
    {
        if (CurrentStep is not { } s || !IsLast) return false;
        if (!s.ValidateStep()) return false;
        Finished?.Invoke(this, EventArgs.Empty);
        return true;
    }

    internal void StepsChanged(OndaWizardStep step, bool added)
    {
        if (added)
        {
            step.Visible = false;
            Controls.Add(step);
        }
        else Controls.Remove(step);
        _index = MathX.Clamp(_index, 0, Math.Max(0, Steps.Count - 1));
        ShowCurrent();
    }

    void ShowCurrent()
    {
        for (int i = 0; i < Steps.Count; i++) Steps[i].Visible = i == _index;
        UpdateButtons();
        LayoutAll();
        Invalidate();
    }

    void UpdateButtons()
    {
        _back.Enabled = _index > 0;
        if (IsLast)
        {
            _next.Text = _finishText;
            _next.Icon = "";
            _next.Kind = OndaButtonKind.Success;
        }
        else
        {
            var a = OndaActions.Get(OndaAction.Next);
            _next.Text = a.Text;
            _next.Icon = a.Icon;
            _next.Kind = a.Kind;
        }
        _next.Enabled = Steps.Count > 0;
    }

    // ---------------- Yerleşim ----------------

    void LayoutAll()
    {
        if (Width <= 0 || Height <= 0) return;
        int fy = Height - FooterH + (FooterH - _next.Height) / 2;
        _next.Location = new Point(Width - OuterPad - _next.Width, fy);
        _back.Location = new Point(_next.Left - Dpi(10) - _back.Width, fy);
        _cancel.Location = new Point(OuterPad, fy);
        int top = IndicatorH + HeadH;
        var body = new Rectangle(OuterPad, top, Math.Max(0, Width - OuterPad * 2), Math.Max(0, Height - top - FooterH));
        if (CurrentStep is { } s) s.Bounds = body;
    }

    protected override void OnResize(EventArgs eventargs) { base.OnResize(eventargs); LayoutAll(); }
    protected override void OnDpiScaleChanged() => LayoutAll();
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LayoutAll(); }

    // ---------------- Fare ----------------

    float SlotW => Steps.Count == 0 ? Width : (Width - OuterPad * 2f) / Steps.Count;

    int StepAt(Point p)
    {
        if (p.Y > IndicatorH || p.X < OuterPad) return -1;
        int i = (int)((p.X - OuterPad) / SlotW);
        return i >= 0 && i < Steps.Count ? i : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = StepAt(e.Location);
        if (h >= _index) h = -1;
        if (h != _hoverStep) { _hoverStep = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverStep = -1; Cursor = Cursors.Default; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        // tamamlanan adıma tıklayınca geri dönülür
        if (e.Button == MouseButtons.Left && StepAt(e.Location) is int i && i >= 0 && i < _index) CurrentIndex = i;
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Steps.Count == 0) return;
        var g = e.Graphics;
        g.Smooth();
        var c = OndaTheme.Colors;
        float sw = SlotW;
        int D = Dpi(30);
        float k = DpiScale;
        float cy = IndicatorH / 2f + Dpi(4);

        for (int i = 0; i < Steps.Count; i++)
        {
            float x0 = OuterPad + i * sw;
            bool done = i < _index, active = i == _index;
            var circle = new RectangleF(x0, cy - D / 2f, D, D);
            Color accent = done ? c.Success : active ? c.Primary : c.TextMuted;

            if (active) Gfx.FillRound(g, ColorX.Alpha(c.Primary, 40), RectangleF.Inflate(circle, Dpi(4), Dpi(4)), (D + Dpi(8)) / 2f);
            if (done || active) Gfx.FillRound(g, accent, circle, D / 2f);
            else Gfx.DrawRound(g, ColorX.Blend(c.Border, c.TextMuted, 0.5f), circle, D / 2f, Dpi(1.6f));

            var ci = Rectangle.Round(circle);
            if (done)
            {
                using var pen = new Pen(Color.White, 2.2f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                float px = circle.X, py = circle.Y;
                g.DrawLines(pen, new[] { new PointF(px + 9f * k, py + 15.5f * k), new PointF(px + 13f * k, py + 19.5f * k), new PointF(px + 21f * k, py + 10.5f * k) });
            }
            else
                Gfx.Text(g, (i + 1).ToString(), OndaTheme.FontSemibold, ci, active ? Color.White : c.TextMuted, Gfx.Center);

            string title = Steps[i].Title;
            int tx = (int)(x0 + D + Dpi(10));
            int tw = Gfx.Measure(title, active ? OndaTheme.FontSemibold : OndaTheme.Font).Width;
            tw = Math.Min(tw, (int)(sw - D - Dpi(10) - Dpi(36)));
            var tcol = active ? c.Text : done ? (i == _hoverStep ? c.Primary : c.Text) : c.TextMuted;
            if (tw > 0)
                Gfx.Text(g, title, active ? OndaTheme.FontSemibold : OndaTheme.Font, new Rectangle(tx, (int)cy - Dpi(14), tw + Dpi(2), Dpi(28)), tcol);

            // bir sonraki adıma uzanan çizgi
            if (i < Steps.Count - 1)
            {
                float lx0 = tx + tw + Dpi(12), lx1 = x0 + sw - Dpi(12);
                if (lx1 > lx0)
                {
                    using var pen = new Pen(done ? ColorX.Alpha(c.Success, 200) : c.Border, Dpi(2f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    g.DrawLine(pen, lx0, cy, lx1, cy);
                }
            }
        }

        // etkin adımın başlığı ve açıklaması
        if (CurrentStep is { } s)
        {
            using (var p = new Pen(c.Border)) g.DrawLine(p, OuterPad, IndicatorH, Width - OuterPad, IndicatorH);
            Gfx.Text(g, s.Title, OndaTheme.FontTitle, new Rectangle(OuterPad, IndicatorH + Dpi(8), Width - OuterPad * 2, Dpi(30)), c.Text);
            if (s.Description.Length > 0)
                Gfx.Text(g, s.Description, OndaTheme.Font, new Rectangle(OuterPad, IndicatorH + Dpi(38), Width - OuterPad * 2, Dpi(24)), c.TextMuted);
        }
        using (var p = new Pen(c.Border)) g.DrawLine(p, 0, Height - FooterH, Width, Height - FooterH);
    }
}
