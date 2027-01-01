using System.ComponentModel;

namespace Onda;

/// <summary>
/// Form yerleşimi: etiket + alan çiftlerini elle hizalamadan düzgün bir form ekranı kurar (DevExpress LayoutControl'ün sade karşılığı).
/// Alanlar <see cref="Columns"/> kolona soldan sağa, yukarıdan aşağıya dizilir; genişlik <see cref="MinColumnWidth"/>'e yetmezse
/// kolon sayısı kendiliğinden azalır. Gruplar (<see cref="AddGroup"/>) başlıklıdır ve daraltılabilir; görünmez alan yer kaplamaz.
/// İçerik taşarsa dikey kaydırılır. Etikete tıklamak alana odak verir; sekme sırası ekleme sırasındadır.
/// </summary>
/// <remarks>
/// Editör olarak verilen <see cref="OndaInputBase"/> türevlerinin kendi <c>Label</c>'ı boşaltılır (etiketi yerleşim çizer);
/// ipucu ve hata iletisi onların kendi alt satırında görünür. Diğer kontrollerde yerleşim alanın altına kendisi yazar.
/// </remarks>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaFormLayout))]
[Designer(typeof(Onda.Design.OndaFormLayoutDesigner))]
public partial class OndaFormLayout : OndaPanel
{
    readonly List<OndaFormEntry> _entries = new();
    OndaFormGroup? _group;
    int _columns = 1, _minColumnWidth = 260, _maxLabelWidth = 160;
    OndaLabelPosition _labelPosition = OndaLabelPosition.Left;
    Padding _contentPadding = new(0);
    FormLayoutResult? _result;
    List<OndaFormEntry> _laidOut = new();
    bool _inLayout;
    int _hotHeader = -1;

    readonly int _ownerThread;

    // Başka iş parçacığından mı çağrılıyor: tutamak varsa InvokeRequired, yoksa kontrolü oluşturan iş parçacığıyla karşılaştır
    bool ForeignThread => IsHandleCreated ? InvokeRequired : Environment.CurrentManagedThreadId != _ownerThread;

    /// <summary>Boş bir form yerleşimi oluşturur.</summary>
    public OndaFormLayout()
    {
        _ownerThread = Environment.CurrentManagedThreadId;
        AutoScroll = true;
        UseSurface = true; // formlar çoğunlukla kartın içinde durur
        OndaTheme.Changed += OnThemeRelayout;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) OndaTheme.Changed -= OnThemeRelayout;
        base.Dispose(disposing);
    }

    // Tema olayı statiktir, başka iş parçacığından gelebilir: yerleşim alt pencerelere mesaj gönderir, yalnız kendi iş parçacığında
    readonly ThemeGate _themeGate = new();

    void OnThemeRelayout(object? s, EventArgs e)
    {
        if (_themeGate.Defer(this, Relayout)) return;
        Relayout();
    }

    void Relayout()
    {
        if (IsDisposed) return;
        PerformLayout();
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (_themeGate.TakeDirty()) Relayout();
    }

    // ---------------- Ayarlar ----------------

    /// <summary>Kolon sayısı (varsayılan 1). Genişlik yetmezse <see cref="MinColumnWidth"/>'e göre kendiliğinden azalır.</summary>
    [Category("Onda"), DefaultValue(1)]
    public int Columns { get => _columns; set { _columns = Math.Max(1, value); PerformLayout(); Invalidate(); } }

    /// <summary>Bir kolonun en az genişliği (mantıksal piksel, varsayılan 260): daha dar olacaksa kolon sayısı azalır.</summary>
    [Category("Onda"), DefaultValue(260)]
    public int MinColumnWidth { get => _minColumnWidth; set { _minColumnWidth = Math.Max(40, value); PerformLayout(); Invalidate(); } }

    /// <summary>Etiketin konumu: alanın solu (varsayılan) ya da üstü.</summary>
    [Category("Onda"), DefaultValue(OndaLabelPosition.Left)]
    public OndaLabelPosition LabelPosition { get => _labelPosition; set { _labelPosition = value; PerformLayout(); Invalidate(); } }

    /// <summary>Soldaki etiket kolonunun en geniş hali (mantıksal piksel, varsayılan 160); uzun etiket üç nokta ile kısalır, üzerine gelince tam metin ipucu olur.</summary>
    [Category("Onda"), DefaultValue(160)]
    public int MaxLabelWidth { get => _maxLabelWidth; set { _maxLabelWidth = Math.Max(20, value); PerformLayout(); Invalidate(); } }

    /// <summary>İçerik kenar boşluğu (mantıksal piksel).</summary>
    [Category("Onda")]
    public Padding ContentPadding { get => _contentPadding; set { _contentPadding = value; PerformLayout(); Invalidate(); } }
    bool ShouldSerializeContentPadding() => _contentPadding != new Padding(0);
    void ResetContentPadding() => ContentPadding = new Padding(0);

    /// <summary>Eklenen öğeler (alan, grup, satır, ayırıcı) ekleme sırasıyla.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<OndaFormEntry> Entries => _entries;

    /// <summary>Etiketli alanlar (<see cref="OndaFormItem"/>) ekleme sırasıyla.</summary>
    [Browsable(false)]
    public IEnumerable<OndaFormItem> Items => _entries.OfType<OndaFormItem>();

    // ---------------- Ekleme ----------------

    /// <summary>
    /// Etiket + editör çifti ekler. <paramref name="span"/> kolon kadar yayılır; <paramref name="required"/> etikete "*" çizer;
    /// <paramref name="hint"/> alanın altına küçük soluk yazı koyar. Alan o an açık olan gruba girer.
    /// </summary>
    public OndaFormItem AddField(string label, Control editor, int span = 1, bool required = false, string? hint = null)
    {
        if (editor == null) throw new ArgumentNullException(nameof(editor));
        if (_entries.OfType<OndaFormItem>().Any(i => ReferenceEquals(i.Editor, editor)))
            throw new ArgumentException("Bu editör zaten eklenmiş.", nameof(editor));
        if (editor is OndaInputBase ib && ib.Label.Length > 0) ib.Label = "";
        var item = new OndaFormItem(label, editor, span, false, hint);
        if (string.IsNullOrEmpty(editor.AccessibleName)) editor.AccessibleName = item.Label;
        editor.Dock = DockStyle.None;
        editor.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        item.Owner = this;
        item.Group = _group;
        _entries.Add(item);
        if (required) item.Required = true;
        item.SyncEditor();
        editor.Visible = false; // ilk yerleşim açar (aksi halde 0,0'da bir an görünür)
        Controls.Add(editor);
        Reindex();
        PerformLayout();
        Invalidate();
        return item;
    }

    /// <summary>Başlıklı grup açar; sonraki alan/satır/ayırıcılar bu gruba girer (<see cref="EndGroup"/> ya da yeni grupa kadar).</summary>
    public OndaFormGroup AddGroup(string title)
    {
        var g = new OndaFormGroup(title) { Owner = this };
        _entries.Add(g);
        _group = g;
        PerformLayout();
        Invalidate();
        return g;
    }

    /// <summary>Açık grubu kapatır: sonraki öğeler grupsuz eklenir.</summary>
    public void EndGroup() => _group = null;

    /// <summary>Tam genişlikli ince ayırıcı çizgi ekler.</summary>
    public OndaFormDivider AddSeparator() => AddDivider(true);

    /// <summary>Tam genişlikli boş aralık ekler.</summary>
    public OndaFormDivider AddSpacer() => AddDivider(false);

    OndaFormDivider AddDivider(bool line)
    {
        var d = new OndaFormDivider(line) { Owner = this, Group = _group };
        _entries.Add(d);
        PerformLayout();
        Invalidate();
        return d;
    }

    /// <summary>Kontrolleri tam genişlikli bir satıra, satır genişliğine eşit bölüşerek koyar (kontrol yüksekliği korunur).</summary>
    public OndaFormRow AddRow(params Control[] controls) => AddRowCore(controls, false);

    /// <summary>Kontrolleri (ör. Kaydet/Vazgeç) tam genişlikli bir satıra, kendi genişliklerinde sağa yaslı koyar.</summary>
    public OndaFormRow AddButtons(params Control[] controls) => AddRowCore(controls, true);

    OndaFormRow AddRowCore(Control[] controls, bool right)
    {
        if (controls == null) throw new ArgumentNullException(nameof(controls));
        var row = new OndaFormRow((Control[])controls.Clone(), right) { Owner = this, Group = _group };
        _entries.Add(row);
        foreach (var c in controls)
        {
            c.Dock = DockStyle.None;
            c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            c.Visible = false;
            Controls.Add(c);
        }
        Reindex();
        PerformLayout();
        Invalidate();
        return row;
    }

    /// <summary>Öğeyi (ve alan/satırsa kontrollerini) yerleşimden çıkarır; kontroller yok edilmez.</summary>
    public void Remove(OndaFormEntry entry)
    {
        if (entry == null || !_entries.Remove(entry)) return;
        if (ReferenceEquals(_group, entry)) _group = null;
        if (entry is OndaFormGroup g)
            foreach (var e in _entries) if (ReferenceEquals(e.Group, g)) e.Group = null;
        if (entry is OndaFormItem it) Controls.Remove(it.Editor);
        else if (entry is OndaFormRow r) foreach (var c in r.Controls) Controls.Remove(c);
        entry.Owner = null;
        Reindex();
        PerformLayout();
        Invalidate();
    }

    /// <summary>Bütün öğeleri çıkarır; kontroller yok edilmez.</summary>
    public void Clear()
    {
        foreach (var e in _entries.ToArray()) Remove(e);
        _group = null;
    }

    internal void EntryChanged()
    {
        PerformLayout();
        Invalidate();
    }

    /// <summary>Sekme sırasını ekleme sırasına göre yeniden verir.</summary>
    void Reindex()
    {
        int i = 0;
        foreach (var e in _entries)
        {
            if (e is OndaFormItem it) it.Editor.TabIndex = i++;
            else if (e is OndaFormRow r) foreach (var c in r.Controls) c.TabIndex = i++;
        }
    }

    // ---------------- Doğrulama ----------------

    /// <summary>
    /// Bütün alanları doğrular: <see cref="OndaInputBase"/> ve <see cref="OndaMentionBox"/> editörlerinin hataları öğelerin
    /// <see cref="OndaFormItem.Error"/>'una yazılır, ilk hatalıya (daralmış grupta ise grup açılarak) odaklanılır. Hepsi geçerliyse true.
    /// </summary>
    public bool ValidateAll()
    {
        OndaFormItem? first = null;
        foreach (var item in Items)
        {
            if (!item.Visible || !item.Editor.Enabled) continue;
            bool ok = true;
            if (item.Editor is OndaInputBase ib) ok = ib.ValidateInput();
            else if (item.Editor is OndaMentionBox mb && !mb.ReadOnly)
            {
                ok = mb.ValidateInput();
                item.SetErrorSilently(mb.ErrorText);
            }
            if (!ok) first ??= item;
        }
        if (first == null) { PerformLayout(); Invalidate(); return true; }

        if (first.Group is { Collapsed: true } g) g.Collapsed = false;
        PerformLayout();
        Invalidate();
        ScrollControlIntoView(first.Editor);
        if (first.Editor is OndaInputBase fib) fib.FocusInput(); else first.Editor.Focus();
        return false;
    }

    // ---------------- Yerleşim ----------------

    FormMetrics Metrics() => new()
    {
        RowGap = Dpi(14), ColumnGap = Dpi(24), LabelGap = Dpi(12),
        MaxLabelWidth = Dpi(_maxLabelWidth), MinColumnWidth = Dpi(_minColumnWidth),
        GroupHeight = Dpi(28), GroupTopGap = Dpi(10), GroupBodyGap = Dpi(8),
        SeparatorHeight = Math.Max(1, Dpi(1)), SpacerHeight = Dpi(16),
        TopLabelHeight = Dpi(20), TopLabelGap = Dpi(4), ChildGap = Dpi(8),
        Padding = new Padding(Dpi(_contentPadding.Left), Dpi(_contentPadding.Top), Dpi(_contentPadding.Right), Dpi(_contentPadding.Bottom)),
    };

    List<FormEntry> BuildInput(out List<OndaFormEntry> order)
    {
        order = new List<OndaFormEntry>(_entries);
        var list = new List<FormEntry>(_entries.Count);
        int hintH = Dpi(18);
        foreach (var e in _entries)
        {
            var fe = new FormEntry { Visible = e.EffectiveVisible };
            switch (e)
            {
                case OndaFormItem it:
                    fe.Kind = FormEntryKind.Field;
                    fe.Span = it.Span;
                    fe.LabelTextWidth = LabelWidth(it);
                    fe.EditorHeight = it.Editor.Height;
                    fe.FirstLineHeight = it.Editor is OndaInputBase ib ? ib.LayoutBoxBottom : Math.Min(it.Editor.Height, Dpi(36));
                    fe.HintHeight = it.Editor is OndaInputBase ? 0 : it.ExtraText.Length > 0 ? hintH : 0;
                    fe.BottomSlack = it.Editor is OndaInputBase sib ? sib.LayoutHelpStrip : 0;
                    break;
                case OndaFormGroup:
                    fe.Kind = FormEntryKind.Group;
                    break;
                case OndaFormDivider d:
                    fe.Kind = d.IsLine ? FormEntryKind.Separator : FormEntryKind.Spacer;
                    break;
                case OndaFormRow r:
                    fe.Kind = FormEntryKind.Row;
                    fe.RightAlign = r.RightAlign;
                    fe.ChildSizes = r.Controls.Select(c => c.Size).ToArray();
                    break;
            }
            list.Add(fe);
        }
        return list;
    }

    int LabelWidth(OndaFormItem it)
    {
        if (it.Label.Length == 0) return 0;
        int w = Gfx.Measure(it.Label, OndaTheme.FontSemibold).Width;
        if (it.Required) w += StarWidth;
        return w + Dpi(2);
    }

    static int StarWidth => Gfx.Measure(" *", OndaTheme.FontSemibold).Width;

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (_inLayout) return;
        // alt kontrolün boyutu başka iş parçacığından (ör. statik tema olayı) değişirse yerleşimi kendi iş parçacığına bırak
        if (ForeignThread) { if (IsHandleCreated) try { BeginInvoke(new Action(() => PerformLayout())); } catch (InvalidOperationException) { } return; }
        _inLayout = true;
        try
        {
            int w = ClientSize.Width;
            var input = BuildInput(out var order);
            FormLayoutResult Fit(int width) => FormLayoutEngine.Compute(input, width, _columns, _labelPosition == OndaLabelPosition.Top, Metrics());
            var res = Fit(w);
            // sığmıyorsa kaydırma çubuğuna sağda yer ayır
            if (AutoScroll && res.ContentHeight > ClientSize.Height && ClientSize.Height > 0) res = Fit(Math.Max(0, w - Gutter));
            _result = res;
            _laidOut = order;
            var min = new Size(0, res.ContentHeight);
            if (AutoScrollMinSize != min) AutoScrollMinSize = min;
            Apply(res, order);
            AdjustFormScrollbars(AutoScroll); // alanların son yerine göre: eski genişlikten kalan yatay çubuk çıkmasın
        }
        finally { _inLayout = false; }
        Invalidate();
    }

    void Apply(FormLayoutResult res, List<OndaFormEntry> order)
    {
        var off = AutoScrollPosition;
        for (int i = 0; i < order.Count; i++)
        {
            var l = res.Entries[i];
            if (order[i] is OndaFormItem it)
            {
                if (l == null) { if (it.Editor.Visible) it.Editor.Visible = false; continue; }
                var r = l.Editor;
                it.Editor.SetBounds(r.X + off.X, r.Y + off.Y, r.Width, r.Height);
                if (!it.Editor.Visible) it.Editor.Visible = true;
            }
            else if (order[i] is OndaFormRow row)
            {
                for (int k = 0; k < row.Controls.Count; k++)
                {
                    var c = row.Controls[k];
                    if (l == null) { if (c.Visible) c.Visible = false; continue; }
                    var r = l.Children[k];
                    c.SetBounds(r.X + off.X, r.Y + off.Y, r.Width, r.Height);
                    if (!c.Visible) c.Visible = true;
                }
            }
        }
    }

    /// <summary>Verilen genişlikte içeriğin gerektirdiği yükseklik (kenar boşlukları dahil, mantıksal değil gerçek piksel).</summary>
    public int GetContentHeight(int width)
        => FormLayoutEngine.Compute(BuildInput(out _), width, _columns, _labelPosition == OndaLabelPosition.Top, Metrics()).ContentHeight;

    /// <summary>Bütün kolonlar yan yana sığacak genişlik ve o genişlikteki içerik yüksekliği.</summary>
    [Browsable(false)]
    public Size PreferredContentSize => GetPreferredSize(Size.Empty);

    /// <inheritdoc />
    public override Size GetPreferredSize(Size proposedSize)
    {
        var m = Metrics();
        int w = proposedSize.Width > 0
            ? proposedSize.Width
            : m.Padding.Horizontal + _columns * m.MinColumnWidth + (_columns - 1) * m.ColumnGap;
        return new Size(w, GetContentHeight(w));
    }

    /// <summary>Şu anki yerleşimin etkin kolon sayısı (genişlik azaldıysa <see cref="Columns"/>'tan küçük olabilir).</summary>
    [Browsable(false)]
    public int EffectiveColumns => _result?.Columns ?? 1;

    /// <summary>Öğenin içerik koordinatlarındaki (kaydırma ofseti olmadan) kutusu; görünmüyorsa boş.</summary>
    public Rectangle GetEntryBounds(OndaFormEntry entry)
    {
        int i = _laidOut.IndexOf(entry);
        return i >= 0 && _result?.Entries.Length > i ? _result.Entries[i]?.Bounds ?? Rectangle.Empty : Rectangle.Empty;
    }

    /// <summary>Alanın etiket kutusu (içerik koordinatları); görünmüyorsa boş.</summary>
    public Rectangle GetLabelBounds(OndaFormItem item)
    {
        int i = _laidOut.IndexOf(item);
        return i >= 0 && _result?.Entries.Length > i ? _result.Entries[i]?.Label ?? Rectangle.Empty : Rectangle.Empty;
    }

    // ---------------- Kaydırma çubuğu ----------------
    // Kaydırmayı WinForms yapar (tekerlek, Tab ile görünür alana getirme), çubuğu tablodaki gibi Onda çizer.

    int Gutter => Dpi(14);
    bool _dragBar, _overBar;
    int _dragStart, _dragFrom, _paintedY;

    int MaxScroll => _result == null || !AutoScroll ? 0 : Math.Max(0, _result.ContentHeight - ClientSize.Height);

    /// <summary>Kaydırma çubuğunun tutamağı; içerik sığıyorsa boş.</summary>
    internal Rectangle ScrollThumb
    {
        get
        {
            if (MaxScroll == 0) return Rectangle.Empty;
            int track = ClientSize.Height - Dpi(8);
            int h = Math.Min(track, Math.Max(Dpi(30), (int)((long)track * ClientSize.Height / _result!.ContentHeight)));
            if (h <= 0) return Rectangle.Empty;
            return new Rectangle(ClientSize.Width - Dpi(9), Dpi(4) + (int)((long)(track - h) * -AutoScrollPosition.Y / MaxScroll), Dpi(6), h);
        }
    }

    bool OverBar(Point p) => MaxScroll > 0 && p.X >= ClientSize.Width - Gutter;

    void PaintBar(Graphics g)
    {
        int y = AutoScrollPosition.Y;
        // kaydırırken Windows eski görüntüyü taşır, yalnız açılan şeridi yeniden çizdirir: çubuğun tamamını yenile
        if (y != _paintedY) { _paintedY = y; Invalidate(new Rectangle(ClientSize.Width - Gutter, 0, Gutter, ClientSize.Height)); }
        var r = ScrollThumb;
        if (r.IsEmpty) return;
        g.Smooth();
        Gfx.FillRound(g, ColorX.Alpha(OndaTheme.Colors.Text, _overBar || _dragBar ? 120 : 60), r, r.Width / 2f);
    }

    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        // Windows'un çubuğu yer kaplamasın: istemci alanı kontrolün tamamıdır, çubuk dışarıda kalıp çizilmez
        if (m.Msg == 0x83 && BorderStyle == BorderStyle.None) { m.Result = IntPtr.Zero; return; } // WM_NCCALCSIZE
        base.WndProc(ref m);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_dragBar) { _dragBar = false; Invalidate(); return; }
        base.OnMouseUp(e);
    }

    // ---------------- Çizim ----------------

    Rectangle V(Rectangle r) { var o = AutoScrollPosition; r.Offset(o.X, o.Y); return r; }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_result == null) return;
        PaintBar(e.Graphics);
        var g = e.Graphics;
        var c = OndaTheme.Colors;
        bool top = _labelPosition == OndaLabelPosition.Top;
        for (int i = 0; i < _laidOut.Count && i < _result.Entries.Length; i++)
        {
            var l = _result.Entries[i];
            if (l == null) continue;
            if (!V(l.Bounds).IntersectsWith(e.ClipRectangle)) continue;
            switch (_laidOut[i])
            {
                case OndaFormItem it:
                    PaintLabel(g, it, V(l.Label), top);
                    if (!l.Hint.IsEmpty)
                    {
                        bool err = it.Error.Length > 0;
                        var hr = V(l.Hint);
                        hr = new Rectangle(hr.X + Dpi(2), hr.Y, Math.Max(0, hr.Width - Dpi(2)), hr.Height);
                        Gfx.Text(g, it.ExtraText, OndaTheme.FontSmall, hr, err ? c.Danger : c.TextMuted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                    }
                    break;
                case OndaFormGroup grp:
                    PaintGroup(g, grp, V(l.Bounds), i == _hotHeader);
                    break;
                case OndaFormDivider { IsLine: true }:
                    using (var p = new Pen(c.Border))
                    {
                        var b = V(l.Bounds);
                        g.DrawLine(p, b.X, b.Y, b.Right, b.Y);
                    }
                    break;
            }
        }
    }

    const TextFormatFlags LabelFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

    void PaintLabel(Graphics g, OndaFormItem it, Rectangle r, bool top)
    {
        if (it.Label.Length == 0 || r.Width <= 0) return;
        var c = OndaTheme.Colors;
        int star = it.Required ? StarWidth : 0;
        int textW = Gfx.Measure(it.Label, OndaTheme.FontSemibold).Width;
        int avail = Math.Max(0, r.Width - star - Dpi(2));
        int drawW = Math.Min(textW + Dpi(2), avail);
        Gfx.Text(g, it.Label, OndaTheme.FontSemibold, new Rectangle(r.X, r.Y, drawW, r.Height), c.Text, LabelFlags);
        if (it.Required)
            Gfx.Text(g, " *", OndaTheme.FontSemibold, new Rectangle(r.X + drawW - Dpi(2) + Dpi(2), r.Y, star + Dpi(2), r.Height), c.Danger,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    void PaintGroup(Graphics g, OndaFormGroup grp, Rectangle r, bool hot)
    {
        var c = OndaTheme.Colors;
        int x = r.X;
        if (grp.Collapsible)
        {
            string glyph = grp.Collapsed ? "" : "";
            Gfx.Text(g, glyph, OndaTheme.IconFontSmall, new Rectangle(x, r.Y, Dpi(18), r.Height), hot ? c.Primary : c.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            x += Dpi(22);
        }
        int tw = grp.Title.Length > 0 ? Math.Min(Gfx.Measure(grp.Title, OndaTheme.FontSemibold).Width + Dpi(4), Math.Max(0, r.Right - x - Dpi(24))) : 0;
        if (tw > 0)
            Gfx.Text(g, grp.Title, OndaTheme.FontSemibold, new Rectangle(x, r.Y, tw, r.Height), hot ? c.Primary : c.Text, LabelFlags);
        int lx = x + tw + (tw > 0 ? Dpi(10) : 0);
        if (lx < r.Right)
            using (var p = new Pen(c.Border))
                g.DrawLine(p, lx, r.Y + r.Height / 2, r.Right, r.Y + r.Height / 2);
    }

    // ---------------- Fare ----------------

    int HeaderAt(Point client)
    {
        if (_result == null) return -1;
        var o = AutoScrollPosition;
        var p = new Point(client.X - o.X, client.Y - o.Y);
        for (int i = 0; i < _laidOut.Count && i < _result.Entries.Length; i++)
            if (_laidOut[i] is OndaFormGroup { Collapsible: true } && _result.Entries[i] is { } l && l.Bounds.Contains(p)) return i;
        return -1;
    }

    OndaFormItem? LabelAt(Point client, out Rectangle rect)
    {
        rect = Rectangle.Empty;
        if (_result == null) return null;
        var o = AutoScrollPosition;
        var p = new Point(client.X - o.X, client.Y - o.Y);
        for (int i = 0; i < _laidOut.Count && i < _result.Entries.Length; i++)
            if (_laidOut[i] is OndaFormItem it && _result.Entries[i] is { } l && l.Label.Width > 0 && l.Label.Contains(p))
            { rect = l.Label; return it; }
        return null;
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (OverBar(e.Location))
        {
            var th = ScrollThumb;
            if (e.Y >= th.Top && e.Y < th.Bottom) (_dragBar, _dragStart, _dragFrom) = (true, e.Y, -AutoScrollPosition.Y);
            else AutoScrollPosition = new Point(0, -AutoScrollPosition.Y + (e.Y < th.Top ? -1 : 1) * ClientSize.Height); // boşluğa tık: bir sayfa
            Invalidate();
            return;
        }
        int h = HeaderAt(e.Location);
        if (h >= 0) { ((OndaFormGroup)_laidOut[h]).Collapsed ^= true; return; }
        var it = LabelAt(e.Location, out _);
        if (it != null && it.Editor.Enabled)
        {
            if (it.Editor is OndaInputBase ib) ib.FocusInput(); else it.Editor.Focus();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragBar)
        {
            int track = ClientSize.Height - Dpi(8) - ScrollThumb.Height;
            if (track > 0) AutoScrollPosition = new Point(0, _dragFrom + (int)((long)(e.Y - _dragStart) * MaxScroll / track));
            Invalidate();
            return;
        }
        if (OverBar(e.Location) != _overBar) { _overBar = !_overBar; Invalidate(); }
        int h = HeaderAt(e.Location);
        if (h != _hotHeader) { _hotHeader = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        var it = LabelAt(e.Location, out var rect);
        if (it != null)
        {
            // etiket kısaldıysa tam metin ipucu
            int need = Gfx.Measure(it.Label, OndaTheme.FontSemibold).Width + (it.Required ? StarWidth : 0) + Dpi(2);
            if (need > rect.Width) { OndaTooltip.Show(this, V(rect), it.Label); return; }
        }
        OndaTooltip.Hide();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_overBar) { _overBar = false; Invalidate(); }
        if (_hotHeader >= 0) { _hotHeader = -1; Cursor = Cursors.Default; Invalidate(); }
        OndaTooltip.Hide();
    }

    /// <inheritdoc />
    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged()
    {
        base.OnDpiScaleChanged();
        PerformLayout();
    }
}
