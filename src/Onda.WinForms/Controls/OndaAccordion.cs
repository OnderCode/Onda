using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Açılır/kapanır bölüm: <see cref="OndaAccordion"/> içine eklenir. Başlıkta ikon, başlık, alt başlık ve rozet gösterilir;
/// <see cref="Content"/> bölüm açılınca başlığın altında yükseklik animasyonuyla belirir.
/// </summary>
[ToolboxItem(false)]
public class OndaAccordionSection
{
    string _title = "", _subtitle = "", _icon = "", _badge = "";
    Control? _content;
    bool _expanded;
    int _contentHeight;

    internal OndaAccordion? Owner;
    internal OndaPanel? Body;
    internal readonly Tween Open = new(0f);
    /// <summary>Content atanırken ölçülen özgün yükseklik (ContentHeight verilmediyse bu kullanılır).</summary>
    internal int AutoHeight;

    public OndaAccordionSection() { }
    public OndaAccordionSection(string title, Control? content = null, bool expanded = false)
    {
        _title = title ?? "";
        _expanded = expanded;
        if (content != null) { _content = content; AutoHeight = content.Height; }
    }

    /// <summary>Başlık metni.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Title { get => _title; set { _title = value ?? ""; Owner?.SectionChanged(); } }

    /// <summary>Başlığın altındaki silik açıklama (boşsa tek satır).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Subtitle { get => _subtitle; set { _subtitle = value ?? ""; Owner?.SectionChanged(); } }

    /// <summary>Başlığın solundaki glif (Segoe Fluent/MDL2).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Owner?.SectionChanged(); } }

    /// <summary>Başlığın sağındaki rozet metni (boşsa yok).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Badge { get => _badge; set { _badge = value ?? ""; Owner?.SectionChanged(); } }

    /// <summary>Bölüm açıldığında görünen içerik.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Content
    {
        get => _content;
        set
        {
            if (ReferenceEquals(_content, value)) return;
            var old = _content;
            _content = value;
            if (value != null) AutoHeight = value.Height;
            Owner?.ContentChanged(this, old);
        }
    }

    /// <summary>İçeriğin yüksekliği (mantıksal piksel). 0: <see cref="Content"/> eklendiği andaki yükseklik.</summary>
    [Category("Onda"), DefaultValue(0)]
    public int ContentHeight { get => _contentHeight; set { _contentHeight = Math.Max(0, value); Owner?.SectionChanged(); } }

    /// <summary>Bölüm açık mı? Atamak animasyonla açar/kapatır; <see cref="OndaAccordion.SingleExpand"/> açıksa diğerleri kapanır.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Expanded
    {
        get => _expanded;
        set { if (Owner != null) Owner.SetExpanded(this, value); else _expanded = value; }
    }

    /// <summary>Uygulamanın bölümle ilişkilendirdiği serbest nesne.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag { get; set; }

    internal bool ExpandedRaw { get => _expanded; set => _expanded = value; }

    int _findCount;
    FindMark _findTitle;

    /// <summary>Pencerede arama: bu bölümdeki sonuç sayısı. Arama sürerken rozetin yerinde görünür.</summary>
    internal int FindCount { get => _findCount; set { if (_findCount != value) { _findCount = value; Owner?.SectionChanged(); } } }

    /// <summary>Pencerede arama: başlığın kendisi aranan metni içeriyor.</summary>
    internal FindMark FindTitle { get => _findTitle; set { if (_findTitle != value) { _findTitle = value; Owner?.SectionChanged(); } } }

    internal string ShownBadge => _findCount > 0 ? _findCount.ToString() : _badge;
}

/// <summary>Bölüm olayı verisi.</summary>
public class OndaAccordionSectionEventArgs : EventArgs
{
    public OndaAccordionSectionEventArgs(OndaAccordionSection section) { Section = section; }
    public OndaAccordionSection Section { get; }
}

/// <summary>Bölüm sırası değişince: eski/yeni indeks ve taşınan bölüm.</summary>
public class OndaAccordionReorderedEventArgs : EventArgs
{
    public OndaAccordionReorderedEventArgs(int oldIndex, int newIndex, OndaAccordionSection section)
    { OldIndex = oldIndex; NewIndex = newIndex; Section = section; }
    public int OldIndex { get; }
    public int NewIndex { get; }
    public OndaAccordionSection Section { get; }
}

/// <summary>Bölüm koleksiyonu; Add/Remove bölümü kontrole bağlar/çözer.</summary>
public sealed class OndaAccordionSectionCollection : Collection<OndaAccordionSection>
{
    readonly OndaAccordion _owner;
    internal OndaAccordionSectionCollection(OndaAccordion owner) { _owner = owner; }

    protected override void InsertItem(int index, OndaAccordionSection item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (item.Owner != null) throw new ArgumentException("Bölüm başka bir akordeonda.", nameof(item));
        base.InsertItem(index, item);
        _owner.SectionInserted(item);
    }

    protected override void RemoveItem(int index)
    {
        var s = this[index];
        base.RemoveItem(index);
        _owner.SectionRemoved(s);
    }

    protected override void ClearItems()
    {
        while (Count > 0) RemoveAt(Count - 1);
    }

    protected override void SetItem(int index, OndaAccordionSection item)
    {
        RemoveAt(index);
        Insert(index, item);
    }

    internal void Move(int from, int to)
    {
        var s = Items[from];
        Items.RemoveAt(from);
        Items.Insert(to, s);
    }
}

/// <summary>
/// Açılır/kapanır bölümler: her bölüm bir kart; başlığa tıklayınca (Space/Enter) içerik yükseklik animasyonuyla açılır,
/// ok döner. Uzun formları gruplamak içindir. <see cref="SingleExpand"/> ile aynı anda tek bölüm açık kalır;
/// <see cref="AllowReorder"/> ile bölümler başlığından tutulup sürüklenerek yeniden sıralanır (tüm bölümler sürüklerken
/// katlanır, bırakınca eski durumuna açılır). Sığmayan içerik dikey kaydırılır.
/// </summary>
[ToolboxItem(true), DefaultEvent("SectionExpandedChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaAccordion))]
public class OndaAccordion : OndaControl, IOndaAccessible
{
    int HeaderH => Dpi(52);
    int GapY => Dpi(8);
    int BarW => Dpi(10);
    int Rad => Dpi(OndaTheme.Radius);

    readonly OndaAccordionSectionCollection _sections = null!;
    bool _single, _allowReorder = true;
    int _hover = -1, _sel = -1;
    int _scroll;
    bool _inLayout;

    // Sürükleme
    sealed class SecDrag
    {
        public int Index, Drop, StartTick;
        public float MouseY, Grab;
        public Bitmap? Ghost;
    }
    SecDrag? _drag;
    int _pressIdx = -1, _pressY;
    bool _pressed;
    float[]? _off, _offT; // her bölümün yerleşim konumundan görsel sapması (FLIP) ve hedefi
    OndaAccordionSection? _settleSec;
    Bitmap? _settleBmp;
    float _settleFromY, _settleLift;
    int _settleStart;
    const int SettleMs = 170, OpenMs = 200;
    int _reveal = -1;

    // Kaydırma çubuğu
    bool _barHover, _barDrag;
    float _barGrab;

    string? _emptyTitle, _emptyText, _expandText, _collapseText, _a11yName;

    /// <summary>Bölümleri başlığından sürükleyerek (ya da Ctrl+Shift+↑/↓ ile) yeniden sıralamaya izin verir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowReorder
    {
        get => _allowReorder;
        set { _allowReorder = value; if (!value) DragEnd(false); }
    }

    /// <summary>true: aynı anda yalnız bir bölüm açık kalır (biri açılınca diğerleri kapanır).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool SingleExpand
    {
        get => _single;
        set
        {
            if (_single == value) return;
            _single = value;
            if (!value) return;
            bool seen = false;
            foreach (var s in _sections)
            {
                if (!s.ExpandedRaw) continue;
                if (!seen) { seen = true; continue; }
                s.ExpandedRaw = false;
                SectionExpandedChanged?.Invoke(this, new OndaAccordionSectionEventArgs(s));
            }
            RetargetOpen();
            Kick();
        }
    }

    /// <summary>Bir bölüm açıldı ya da kapandı.</summary>
    public event EventHandler<OndaAccordionSectionEventArgs>? SectionExpandedChanged;

    /// <summary>Bölüm sırası değişti (sürükleme, klavye ya da <see cref="MoveSection"/>).</summary>
    public event EventHandler<OndaAccordionReorderedEventArgs>? SectionsReordered;

    // Görünen metinler (varsayılanlar OndaStrings.Current'tan gelir)
    /// <summary>Hiç bölüm yokken gösterilen başlık.</summary>
    [Category("Onda"), DefaultValue("Gösterilecek bölüm yok")]
    public string EmptyTitle { get => _emptyTitle ?? OndaStrings.Current.AccordionEmptyTitle; set { _emptyTitle = value; Invalidate(); } }

    /// <summary>Hiç bölüm yokken gösterilen açıklama.</summary>
    [Category("Onda"), DefaultValue("Bölümler eklendiğinde burada gruplanmış olarak listelenir.")]
    public string EmptyText { get => _emptyText ?? OndaStrings.Current.AccordionEmptyText; set { _emptyText = value; Invalidate(); } }

    /// <summary>Kapalı bölümün ekran okuyucudaki varsayılan eylemi.</summary>
    [Category("Onda"), DefaultValue("Aç")]
    public string ExpandActionText { get => _expandText ?? OndaStrings.Current.AccordionExpand; set => _expandText = value; }

    /// <summary>Açık bölümün ekran okuyucudaki varsayılan eylemi.</summary>
    [Category("Onda"), DefaultValue("Kapat")]
    public string CollapseActionText { get => _collapseText ?? OndaStrings.Current.AccordionCollapse; set => _collapseText = value; }

    /// <summary>Ekran okuyucudaki kontrol adı.</summary>
    [Category("Onda"), DefaultValue("Açılır bölümler")]
    public string AccessibleListName { get => _a11yName ?? OndaStrings.Current.AccordionListName; set => _a11yName = value; }

    public OndaAccordion()
    {
        _sections = new OndaAccordionSectionCollection(this);
        Size = new Size(Dpi(480), Dpi(320));
        TabStop = true;
    }

    /// <summary>Akordeon bölümleri, yukarıdan aşağıya.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public OndaAccordionSectionCollection Sections => _sections;

    /// <summary>Klavye odağındaki bölümün indeksi (başlık halkası).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int FocusedIndex
    {
        get => _sel;
        set
        {
            value = _sections.Count == 0 ? -1 : MathX.Clamp(value, 0, _sections.Count - 1);
            if (value == _sel) return;
            _sel = value;
            if (_sel >= 0) EnsureHeaderVisible(_sel);
            Invalidate();
            A11yNotify(AccessibleEvents.Focus, _sel);
        }
    }

    // ---------------- Bölüm yönetimi ----------------

    internal void SectionInserted(OndaAccordionSection s)
    {
        s.Owner = this;
        s.Body = new OndaPanel { UseSurface = true, Visible = false, TabStop = false };
        Controls.Add(s.Body);
        if (s.Content != null) { AttachContent(s); WatchContent(s.Content); }
        if (_single && s.ExpandedRaw) CollapseOthers(s, raise: false);
        s.Open.Snap(s.ExpandedRaw ? 1f : 0f);
        ResetDrag();
        if (_sel < 0) _sel = 0;
        DoLayout();
        Invalidate();
    }

    internal void SectionRemoved(OndaAccordionSection s)
    {
        ResetDrag();
        if (s.Content != null) UnwatchContent(s.Content);
        if (s.Body != null)
        {
            if (s.Content != null && ReferenceEquals(s.Content.Parent, s.Body)) s.Body.Controls.Remove(s.Content);
            Controls.Remove(s.Body);
            s.Body.Dispose();
            s.Body = null;
        }
        s.Owner = null;
        if (_sections.Count == 0) _sel = -1;
        else _sel = MathX.Clamp(_sel, 0, _sections.Count - 1);
        _hover = -1;
        DoLayout();
        Invalidate();
    }

    internal void SectionChanged()
    {
        DoLayout();
        Invalidate();
    }

    /// <summary>Bölüm başlığının yeri (kontrol koordinatı).</summary>
    internal Rectangle SectionHeader(int i) => HeaderRect(i, Tops(out _));

    internal void ContentChanged(OndaAccordionSection s, Control? old)
    {
        if (old != null)
        {
            UnwatchContent(old);
            if (s.Body != null && ReferenceEquals(old.Parent, s.Body)) s.Body.Controls.Remove(old);
        }
        if (s.Content != null) { AttachContent(s); WatchContent(s.Content); }
        DoLayout();
        Invalidate();
    }

    static void AttachContent(OndaAccordionSection s)
    {
        var c = s.Content!;
        c.Dock = DockStyle.None;
        c.Parent = s.Body;
    }

    // İçerik yüksekliği sonradan değişirse (ör. satır eklendi) yerleşim güncellenir
    void WatchContent(Control c) => c.SizeChanged += ContentSized;
    void UnwatchContent(Control c) => c.SizeChanged -= ContentSized;

    void ContentSized(object? sender, EventArgs e)
    {
        if (_inLayout || sender is not Control c) return;
        foreach (var s in _sections)
            if (ReferenceEquals(s.Content, c) && s.ContentHeight == 0 && c.Height != s.AutoHeight && c.Height > 0)
            {
                s.AutoHeight = c.Height;
                DoLayout();
                Invalidate();
                return;
            }
    }

    void CollapseOthers(OndaAccordionSection keep, bool raise)
    {
        foreach (var o in _sections)
        {
            if (ReferenceEquals(o, keep) || !o.ExpandedRaw) continue;
            o.ExpandedRaw = false;
            if (raise) SectionExpandedChanged?.Invoke(this, new OndaAccordionSectionEventArgs(o));
        }
    }

    internal void SetExpanded(OndaAccordionSection s, bool value)
    {
        if (s.ExpandedRaw == value) return;
        s.ExpandedRaw = value;
        if (value && _single) CollapseOthers(s, raise: true);
        RetargetOpen();
        if (value) _reveal = _sections.IndexOf(s);
        Kick();
        SectionExpandedChanged?.Invoke(this, new OndaAccordionSectionEventArgs(s));
        int i = _sections.IndexOf(s);
        A11yNotify(AccessibleEvents.StateChange, i);
    }

    /// <summary>İçinde kontrol gösterilecek bölümü animasyonu beklemeden açar.</summary>
    internal void ExpandNow(OndaAccordionSection s)
    {
        s.Expanded = true;
        s.Open.Snap(1f);
        _reveal = -1;
        DoLayout();
        Invalidate();
    }

    /// <summary>Kontrolün içindeki bir yeri (istemci koordinatı) görünür alana kaydırır.</summary>
    internal void ScrollIntoView(Rectangle r)
    {
        int d = r.Top < 0 || r.Height > Height ? r.Top : r.Bottom > Height ? r.Bottom - Height : 0;
        if (d == 0) return;
        _scroll += d;
        ClampScroll();
        DoLayout();
        Invalidate();
    }

    /// <summary>Bölümü açar.</summary>
    public void Expand(int index) { if (Valid(index)) _sections[index].Expanded = true; }

    /// <summary>Bölümü kapatır.</summary>
    public void Collapse(int index) { if (Valid(index)) _sections[index].Expanded = false; }

    /// <summary>Bölümü açıksa kapatır, kapalıysa açar.</summary>
    public void Toggle(int index) { if (Valid(index)) _sections[index].Expanded = !_sections[index].Expanded; }

    /// <summary>Hepsini açar (SingleExpand açıksa yalnız ilkini).</summary>
    public void ExpandAll()
    {
        foreach (var s in _sections.ToArray())
        {
            s.Expanded = true;
            if (_single) break;
        }
    }

    /// <summary>Hepsini kapatır.</summary>
    public void CollapseAll()
    {
        foreach (var s in _sections.ToArray()) s.Expanded = false;
    }

    bool Valid(int i) => i >= 0 && i < _sections.Count;

    /// <summary>Her bölümün açıklık hedefini (açık ve sürükleme yok → 1) günceller; geçiş animasyonla yürür.</summary>
    void RetargetOpen()
    {
        foreach (var s in _sections)
        {
            float t = s.ExpandedRaw && _drag == null ? 1f : 0f;
            if (Math.Abs(s.Open.Target - t) > 0.001f || (s.Open.Done && Math.Abs(s.Open.Value - t) > 0.001f))
                s.Open.To(t, OpenMs, OndaMotion.EaseInOut);
        }
    }

    /// <summary>Animasyonu başlatır; tutamak yoksa (testler, tasarımcı) geçişleri bir adımda bitirir.</summary>
    void Kick()
    {
        if (IsHandleCreated && Visible) { Animate(); return; }
        foreach (var s in _sections) s.Open.Snap(s.Open.Target);
        if (_off != null && _offT != null) Array.Copy(_offT, _off, Math.Min(_off.Length, _offT.Length));
        if (_settleSec != null) EndSettle();
        DoLayout();
        Invalidate();
    }

    // ---------------- Yerleşim ----------------

    int ContentPx(OndaAccordionSection s) => s.Content == null ? Dpi(24) : s.ContentHeight > 0 ? Dpi(s.ContentHeight) : Math.Max(1, s.AutoHeight);
    int BodyFull(OndaAccordionSection s) => Dpi(16) + ContentPx(s) + Dpi(8);

    int BodyH(OndaAccordionSection s) => s.Open.Value <= 0.001f ? 0 : (int)Math.Round(BodyFull(s) * s.Open.Value);

    int CardH(int i)
    {
        var s = _sections[i];
        float o = s.Open.Value;
        if (o <= 0.001f) return HeaderH;
        // alttaki yuvarlak köşe şeridi: gövde kartın alt köşelerinden taşmasın diye açılırken hızla tam boya gelir
        return HeaderH + BodyH(s) + (int)Math.Round(Rad * Math.Min(1f, o * 4f));
    }

    int LayoutTotal()
    {
        int n = _sections.Count;
        if (n == 0) return 0;
        int y = 0;
        for (int i = 0; i < n; i++) y += CardH(i) + (i < n - 1 ? GapY : 0);
        return y;
    }

    int MaxScroll() => Math.Max(0, LayoutTotal() - Height);
    bool Overflows => LayoutTotal() > Height;
    int CardW => Math.Max(Dpi(40), Overflows ? Width - BarW : Width);

    void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, MaxScroll());

    /// <summary>Her bölümün görsel üst kenarı (kaydırma ve FLIP sapması dahil).</summary>
    float[] Tops(out int[] heights)
    {
        int n = _sections.Count;
        var tops = new float[n];
        heights = new int[n];
        float y = -_scroll;
        for (int i = 0; i < n; i++)
        {
            heights[i] = CardH(i);
            tops[i] = y + Off(i);
            y += heights[i] + GapY;
        }
        return tops;
    }

    float Off(int i) => _off != null && (uint)i < (uint)_off.Length ? _off[i] : 0f;

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_sections == null) return; // taban kurucu sırasında
        DoLayout();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_sections != null) DoLayout();
    }

    /// <summary>Gövde panellerini (açık kısım) ve içerik denetimlerini yerleştirir.</summary>
    void DoLayout()
    {
        if (_sections == null || _inLayout) return;
        _inLayout = true;
        try
        {
            ClampScroll();
            var tops = Tops(out _);
            int cw = CardW;
            for (int i = 0; i < _sections.Count; i++)
            {
                var s = _sections[i];
                var body = s.Body;
                if (body == null) continue;
                int bh = BodyH(s);
                bool vis = bh > 0 && _drag == null && !ReferenceEquals(s, _settleSec);
                if (!vis) { if (body.Visible) body.Visible = false; continue; }
                var br = new Rectangle(1, (int)Math.Round(tops[i]) + HeaderH, Math.Max(1, cw - 2), bh);
                if (body.Bounds != br) body.Bounds = br;
                if (s.Content != null)
                {
                    int ch = s.ContentHeight > 0 ? Dpi(s.ContentHeight) : Math.Max(1, s.AutoHeight);
                    var cr = new Rectangle(Dpi(16), Dpi(16), Math.Max(10, br.Width - Dpi(32)), ch);
                    if (s.Content.Bounds != cr) s.Content.Bounds = cr;
                }
                if (!body.Visible) body.Visible = true;
            }
        }
        finally { _inLayout = false; }
    }

    Rectangle HeaderRect(int i, float[] tops) => new(0, (int)Math.Round(tops[i]), CardW, HeaderH);

    int HitHeader(Point p)
    {
        var tops = Tops(out _);
        int w = CardW;
        for (int i = 0; i < tops.Length; i++)
        {
            int y = (int)Math.Round(tops[i]);
            if (p.X >= 0 && p.X < w && p.Y >= y && p.Y < y + HeaderH) return i;
        }
        return -1;
    }

    void EnsureHeaderVisible(int i)
    {
        if (!Valid(i)) return;
        var tops = Tops(out var hs);
        float top = tops[i] + _scroll, bottom = top + HeaderH;
        if (top < _scroll) _scroll = (int)top;
        else if (bottom > _scroll + Height) _scroll = (int)Math.Ceiling(bottom - Height);
        ClampScroll();
        DoLayout();
    }

    /// <summary>Açılan bölümün gövdesi görünür alanın dışına taşıyorsa (başlık kaybolmadan) yukarı kaydırır.</summary>
    void RevealStep()
    {
        if (!Valid(_reveal) || _drag != null) { _reveal = -1; return; }
        var tops = Tops(out var hs);
        float top = tops[_reveal], bottom = top + hs[_reveal];
        if (bottom > Height)
        {
            int need = (int)Math.Ceiling(bottom - Height);
            int canUp = (int)Math.Max(0, top - Dpi(4)); // başlığın üstü görünür kalsın
            int d = Math.Min(Math.Min(need, canUp), Math.Max(Dpi(1), (int)(need * 0.35f) + 1));
            int before = _scroll;
            _scroll += d;
            ClampScroll();
            if (_scroll == before) _reveal = -1;
        }
        else if (_sections[_reveal].Open.Done) _reveal = -1;
    }

    // ---------------- Animasyon ----------------

    protected override bool OnAnimate()
    {
        bool more = false;
        foreach (var s in _sections)
            if (s.Open.Advance()) more = true;
        if (_offT != null && _off != null && _off.Length == _offT.Length)
            for (int i = 0; i < _off.Length; i++)
            {
                float d = _offT[i] - _off[i];
                if (Math.Abs(d) < 0.5f) _off[i] = _offT[i];
                else { _off[i] += d * 0.3f; more = true; }
            }
        if (_drag != null)
        {
            if (DragLift(_drag) < 1f) more = true;
            if (EdgeScroll()) more = true;
            more = true; // sürüklerken kare kare devam (kolay kenar kaydırması için)
        }
        if (_settleSec != null)
        {
            if (Environment.TickCount - _settleStart >= SettleMs) EndSettle(); else more = true;
        }
        if (_reveal >= 0) { RevealStep(); if (_reveal >= 0) more = true; }
        DoLayout();
        return more;
    }

    // ---------------- Sıralama (sürükleme) ----------------

    internal bool IsDragging => _drag != null;
    internal int DragDropIndex => _drag?.Drop ?? -1;

    /// <summary>
    /// Sürüklenen bölümün merkezi, diğer bölümlerin (özgün yerleşimdeki) merkezlerinden kaçını geçti. Saf hesap.
    /// </summary>
    internal static int DropIndexFor(float[] centers, int dragged, float draggedCenter)
    {
        int n = 0;
        for (int i = 0; i < centers.Length; i++)
            if (i != dragged && centers[i] < draggedCenter) n++;
        return n;
    }

    /// <summary>Sürüklenen bölüm <paramref name="drop"/> sırasına konunca her bölümün yeni sırası (saf hesap).</summary>
    internal static int[] SlotOrder(int count, int dragged, int drop)
    {
        var order = new List<int>();
        for (int i = 0; i < count; i++) if (i != dragged) order.Add(i);
        order.Insert(MathX.Clamp(drop, 0, order.Count), dragged);
        var pos = new int[count];
        for (int j = 0; j < order.Count; j++) pos[order[j]] = j;
        return pos;
    }

    float DragLift(SecDrag d) => Animator.EaseOut((Environment.TickCount - d.StartTick) / 150f);

    void EnsureOff()
    {
        int n = _sections.Count;
        if (_off == null || _offT == null || _off.Length != n)
        {
            _off = new float[n];
            _offT = new float[n];
        }
    }

    void ResetDrag()
    {
        _drag?.Ghost?.Dispose();
        _drag = null;
        _pressIdx = -1;
        _off = _offT = null;
        EndSettle();
        RetargetOpen();
    }

    void EndSettle()
    {
        _settleBmp?.Dispose();
        _settleBmp = null;
        _settleSec = null;
        DoLayout();
        Invalidate();
    }

    /// <summary>Sürükleme sırasında bölümler katlanmış (eş yükseklik) olduğundan yuvalar eş aralıklıdır.</summary>
    int Step => HeaderH + GapY;

    int FinalScroll() => MathX.Clamp(_scroll, 0, Math.Max(0, _sections.Count * Step - GapY - Height));

    internal bool DragBegin(int index, float mouseY)
    {
        if (!_allowReorder || _sections.Count < 2 || !Valid(index) || _drag != null) return false;
        EndSettle();
        var tops = Tops(out _);
        _drag = new SecDrag { Index = index, Drop = index, MouseY = mouseY, StartTick = Environment.TickCount, Grab = mouseY - tops[index] };
        _drag.Ghost = MakeGhost(index);
        _hover = -1;
        _sel = index;
        EnsureOff();
        RetargetOpen();
        UpdateDrag();
        SetDragTargets();
        OndaTooltip.Hide();
        Kick();
        return true;
    }

    internal void DragMove(float mouseY)
    {
        if (_drag == null) return;
        _drag.MouseY = mouseY;
        UpdateDrag();
        Kick();
    }

    void UpdateDrag()
    {
        var d = _drag;
        if (d == null) return;
        int n = _sections.Count;
        var centers = new float[n];
        for (int i = 0; i < n; i++) centers[i] = i * Step + HeaderH / 2f;
        float cy = d.MouseY - d.Grab + HeaderH / 2f + FinalScroll();
        int drop = DropIndexFor(centers, d.Index, cy);
        if (drop != d.Drop) { d.Drop = drop; SetDragTargets(); }
        Invalidate();
    }

    void SetDragTargets()
    {
        var d = _drag;
        if (d == null) return;
        EnsureOff();
        var pos = SlotOrder(_sections.Count, d.Index, d.Drop);
        for (int i = 0; i < pos.Length; i++) _offT![i] = (pos[i] - i) * (float)Step;
    }

    bool EdgeScroll()
    {
        var d = _drag;
        if (d == null || MaxScroll() <= 0) return false;
        int zone = Dpi(48), max = Dpi(16), v = 0;
        float y = d.MouseY;
        if (y < zone) v = -(int)Math.Ceiling((zone - Math.Max(0, y)) / zone * max);
        else if (y > Height - zone) v = (int)Math.Ceiling(Math.Min(zone, y - (Height - zone)) / zone * max);
        if (v == 0) return false;
        int before = _scroll;
        _scroll += v;
        ClampScroll();
        if (_scroll == before) return false;
        UpdateDrag();
        return true;
    }

    /// <summary>Sürüklemeyi bitirir: commit true ise bırakılan yere taşır, false ise (Esc) geri kayar.</summary>
    internal void DragEnd(bool commit)
    {
        var d = _drag;
        _pressIdx = -1;
        if (d == null) return;
        _drag = null;
        var sec = _sections[d.Index];
        int to = commit ? d.Drop : d.Index;
        _settleBmp?.Dispose();
        _settleBmp = d.Ghost;
        _settleSec = sec;
        _settleFromY = d.MouseY - d.Grab;
        _settleLift = DragLift(d);
        _settleStart = Environment.TickCount;
        RetargetOpen();
        if (to != d.Index) MoveCore(d.Index, to);
        else if (_offT != null) Array.Clear(_offT, 0, _offT.Length);
        Cursor = Cursors.Default;
        Kick();
        Invalidate();
    }

    /// <summary>Bölümü <paramref name="oldIndex"/>'ten <paramref name="newIndex"/>'e taşır; SectionsReordered tetiklenir.</summary>
    public bool MoveSection(int oldIndex, int newIndex)
    {
        if (!Valid(oldIndex)) return false;
        newIndex = MathX.Clamp(newIndex, 0, _sections.Count - 1);
        if (newIndex == oldIndex) return false;
        MoveCore(oldIndex, newIndex);
        Kick();
        return true;
    }

    internal bool MoveFocused(int dir)
    {
        if (!_allowReorder || !Valid(_sel)) return false;
        int to = _sel + dir;
        if (!Valid(to)) return false;
        bool ok = MoveSection(_sel, to);
        if (ok) EnsureHeaderVisible(_sel);
        return ok;
    }

    /// <summary>Listeyi değiştirir; her bölümün o anki görsel konumunu koruyup yeni yerleşime kaymasını sağlar (FLIP).</summary>
    void MoveCore(int from, int to)
    {
        int n = _sections.Count;
        EnsureOff();
        var before = Tops(out _);
        var sec = _sections[from];
        var focus = Valid(_sel) ? _sections[_sel] : null;
        _sections.Move(from, to);
        _sel = focus == null ? -1 : _sections.IndexOf(focus);
        // sapmayı geçici sıfırla; yeni yerleşim üstlerini hesapla
        Array.Clear(_off!, 0, n);
        var after = Tops(out _);
        var no = new float[n];
        for (int k = 0; k < n; k++)
        {
            int old = k == to ? from : from < to ? (k >= from && k < to ? k + 1 : k) : (k > to && k <= from ? k - 1 : k);
            no[k] = before[old] - after[k];
        }
        _off = no;
        _offT = new float[n];
        _hover = -1;
        SectionsReordered?.Invoke(this, new OndaAccordionReorderedEventArgs(from, to, sec));
        A11yNotify(AccessibleEvents.Reorder);
        Invalidate();
    }

    Bitmap MakeGhost(int index)
    {
        var s = _sections[index];
        int w = CardW, h = HeaderH;
        return OndaDragGhost.Make(w, h, DeviceDpi, g =>
            PaintCard(g, s, new RectangleF(0, 0, w, h), 0f, false, false, false, true));
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_barDrag)
        {
            if ((e.Button & MouseButtons.Left) == 0) _barDrag = false;
            else { BarDragTo(e.Y); return; }
        }
        if (_drag != null)
        {
            if ((e.Button & MouseButtons.Left) == 0) DragEnd(false); // fare bırakması kaçırıldı
            else { DragMove(e.Y); return; }
        }
        if (_pressIdx >= 0 && (e.Button & MouseButtons.Left) != 0 && Math.Abs(e.Y - _pressY) >= Dpi(5))
        {
            int pi = _pressIdx;
            _pressIdx = -1;
            _pressed = false;
            if (DragBegin(pi, _pressY)) { DragMove(e.Y); return; }
        }
        bool bh = Overflows && ThumbRect().Inflate2(Dpi(4)).Contains(e.Location);
        int h = HitHeader(e.Location);
        if (h != _hover || bh != _barHover)
        {
            _hover = h;
            _barHover = bh;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
            UpdateTitleTip(h);
        }
    }

    void UpdateTitleTip(int h)
    {
        if (Valid(h))
        {
            var s = _sections[h];
            if (s.Title.Length > 0 && Gfx.Measure(s.Title, OndaTheme.FontSemibold).Width > TextAreaWidth(s))
            {
                var tops = Tops(out _);
                OndaTooltip.Show(this, HeaderRect(h, tops), s.Title);
                return;
            }
        }
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hover = -1;
        _barHover = false;
        _pressed = false;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (Overflows)
        {
            var th = ThumbRect();
            if (th.Inflate2(Dpi(4)).Contains(e.Location)) { _barDrag = true; _barGrab = e.Y - th.Y; return; }
        }
        int i = HitHeader(e.Location);
        if (i < 0) return;
        _sel = i;
        _pressIdx = i;
        _pressY = e.Y;
        _pressed = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        _barDrag = false;
        if (_drag != null) { DragEnd(true); _pressed = false; return; }
        int pi = _pressIdx;
        _pressIdx = -1;
        _pressed = false;
        if (pi >= 0 && HitHeader(e.Location) == pi) Toggle(pi);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        DragEnd(false);
        base.OnLostFocus(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (MaxScroll() <= 0) return;
        ScrollBy(e.Delta > 0 ? -Dpi(80) : Dpi(80));
    }

    void ScrollBy(int d)
    {
        int before = _scroll;
        _scroll += d;
        ClampScroll();
        if (_scroll == before) return;
        DoLayout();
        Invalidate();
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Control && _sections.Count > 0)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: FocusedIndex = Math.Max(0, _sel) + (_sel < 0 ? 0 : 1); e.Handled = true; break;
                case Keys.Up: FocusedIndex = _sel - 1; e.Handled = true; break;
                case Keys.Home: FocusedIndex = 0; e.Handled = true; break;
                case Keys.End: FocusedIndex = _sections.Count - 1; e.Handled = true; break;
                case Keys.Space:
                case Keys.Enter: if (Valid(_sel)) Toggle(_sel); e.Handled = true; e.SuppressKeyPress = true; break;
                case Keys.Right: if (Valid(_sel)) Expand(_sel); e.Handled = true; break;
                case Keys.Left: if (Valid(_sel)) Collapse(_sel); e.Handled = true; break;
            }
        }
        base.OnKeyDown(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && _drag != null) { DragEnd(false); return true; }
        if (Focused && _allowReorder && _sections.Count > 1 && _drag == null)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.Up)) { MoveFocused(-1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Down)) { MoveFocused(1); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------- Kaydırma çubuğu ----------------

    Rectangle ThumbRect()
    {
        int total = Math.Max(1, LayoutTotal()), max = MaxScroll();
        if (max <= 0) return Rectangle.Empty;
        int th = Math.Max(Dpi(28), (int)((long)Height * Height / total));
        int ty = (int)((Height - th) * (_scroll / (float)max));
        return new Rectangle(Width - Dpi(7), ty, Dpi(5), th);
    }

    void BarDragTo(int y)
    {
        int max = MaxScroll();
        var th = ThumbRect();
        int track = Height - th.Height;
        if (max <= 0 || track <= 0) return;
        _scroll = (int)Math.Round((y - _barGrab) / track * max);
        ClampScroll();
        DoLayout();
        Invalidate();
    }

    // ---------------- Çizim ----------------

    int TextAreaWidth(OndaAccordionSection s)
    {
        int w = CardW - Dpi(14) - Dpi(14) - Dpi(24);
        if (s.Icon.Length > 0) w -= Dpi(44);
        if (s.ShownBadge.Length > 0) w -= BadgeWidth(s.ShownBadge) + Dpi(10);
        return Math.Max(Dpi(20), w);
    }

    int BadgeWidth(string s) => Math.Max(Dpi(22), Gfx.Measure(s, OndaTheme.FontSemiboldSmall).Width + Dpi(16));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        if (_sections.Count == 0) { PaintEmpty(g); return; }
        var tops = Tops(out var hs);
        int w = CardW;
        for (int i = 0; i < tops.Length; i++)
        {
            var s = _sections[i];
            if (tops[i] + hs[i] < 0 || tops[i] > Height) continue;
            if ((_drag != null && i == _drag.Index) || ReferenceEquals(s, _settleSec)) continue; // yerini hayalet/yer tutucu alır
            PaintCard(g, s, new RectangleF(0, tops[i], w, hs[i]), s.Open.Value,
                i == _hover && _drag == null, _pressed && i == _pressIdx && _drag == null, ShowFocusRing && i == _sel, false);
        }
        PaintDragOverlay(g, tops);
        if (Overflows)
        {
            var th = ThumbRect();
            bool hot = _barHover || _barDrag;
            Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, hot ? 150 : 80), th, th.Width / 2f);
        }
    }

    void PaintDragOverlay(Graphics g, float[] tops)
    {
        float k = DpiScale, rad = Dpi((float)OndaTheme.Radius);
        int w = CardW;
        var d = _drag;
        if (d != null && d.Ghost != null && d.Index < tops.Length)
        {
            // kaynak/hedef boşluğunda kesikli yer tutucu
            var slot = new RectangleF(0, tops[d.Index], w, HeaderH);
            OndaDragGhost.Placeholder(g, slot, rad, C.Primary, k);
            float lift = DragLift(d);
            float gy = d.MouseY - d.Grab;
            OndaDragGhost.Draw(g, d.Ghost, new PointF(0, gy), new RectangleF(0, 0, w, HeaderH), rad, 1f + 0.012f * lift, lift, k);
        }
        else if (_settleSec != null && _settleBmp != null)
        {
            int idx = _sections.IndexOf(_settleSec);
            if (idx < 0 || idx >= tops.Length) return;
            float t = Animator.EaseOut((Environment.TickCount - _settleStart) / (float)SettleMs);
            float y = _settleFromY + (tops[idx] - _settleFromY) * t;
            float lift = Math.Max(0.1f, _settleLift * (1f - t));
            OndaDragGhost.Draw(g, _settleBmp, new PointF(0, y), new RectangleF(0, 0, w, HeaderH), rad, 1f + 0.012f * lift, lift, k);
        }
    }

    /// <summary>Bir bölüm kartını (başlık + zemin) çizer; ghost: hayalet bitmap'ine (ölçekli grafik) çiziliyor.</summary>
    void PaintCard(Graphics g, OndaAccordionSection s, RectangleF r, float open, bool hover, bool pressed, bool focus, bool ghost)
    {
        var c = C;
        float rad = Dpi((float)OndaTheme.Radius);
        void Txt(string text, Font f, RectangleF rc, Color col, TextFormatFlags fl)
        {
            var ri = Rectangle.Round(rc);
            if (ghost) OndaDragGhost.Text(g, text, f, ri, col, fl); else Gfx.Text(g, text, f, ri, col, fl);
        }

        Gfx.FillRound(g, c.Surface, r, rad);
        if (hover || pressed)
        {
            using var path = Gfx.Round(r, rad);
            var st = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            using (var b = new SolidBrush(ColorX.Alpha(c.Text, pressed ? 26 : 14)))
                g.FillRectangle(b, r.X, r.Y, r.Width, HeaderH);
            g.Restore(st);
        }
        Gfx.DrawRound(g, ColorX.Blend(c.Border, c.Primary, 0.45f * open), r, rad, Dpi(1f));

        float cy = r.Y + HeaderH / 2f;
        float x = r.X + Dpi(14);
        if (s.Icon.Length > 0)
        {
            var tile = new RectangleF(x, cy - Dpi(16), Dpi(32), Dpi(32));
            Gfx.FillRound(g, ColorX.Alpha(c.Primary, 22 + (int)(22 * open)), tile, Dpi(8f));
            Txt(s.Icon, OndaTheme.IconFont, tile, ColorX.Readable(c.Primary), Gfx.Center);
            x += Dpi(32) + Dpi(12);
        }

        // sağ taraf: ok ve rozet
        float rx = r.Right - Dpi(14);
        DrawChevron(g, new PointF(rx - Dpi(6), cy), open, hover, c);
        rx -= Dpi(12) + Dpi(12);
        if (s.ShownBadge.Length > 0)
        {
            bool found = s.FindCount > 0;
            int bw = BadgeWidth(s.ShownBadge);
            var br = new RectangleF(rx - bw, cy - Dpi(10), bw, Dpi(20));
            Gfx.FillRound(g, found ? c.Warning : ColorX.Alpha(c.Primary, 30), br, Dpi(10f));
            Txt(s.ShownBadge, OndaTheme.FontSemiboldSmall, br, found ? FindPaint.OnWarning : ColorX.Readable(c.Primary), Gfx.Center);
            rx -= bw + Dpi(12);
        }

        float tw = Math.Max(Dpi(20), rx - x);
        if (s.Subtitle.Length > 0)
        {
            Txt(s.Title, OndaTheme.FontSemibold, new RectangleF(x, cy - Dpi(20), tw, Dpi(20)), c.Text, Gfx.Left);
            Txt(s.Subtitle, OndaTheme.FontSmall, new RectangleF(x, cy + Dpi(1), tw, Dpi(17)), c.TextMuted, Gfx.Left);
        }
        else Txt(s.Title, OndaTheme.FontSemibold, new RectangleF(x, r.Y, tw, HeaderH), c.Text, Gfx.Left);

        if (open > 0.02f)
        {
            using var pen = new Pen(ColorX.Alpha(c.Border, (int)(255 * Math.Min(1f, open * 1.5f))), 1f);
            g.DrawLine(pen, r.X + 1, r.Y + HeaderH - 0.5f, r.Right - 1, r.Y + HeaderH - 0.5f);
        }
        if (focus)
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 150), new RectangleF(r.X + Dpi(1.5f), r.Y + Dpi(1.5f), r.Width - Dpi(3), HeaderH - Dpi(3)), rad - Dpi(1f), Dpi(1.5f));
        if (!ghost) FindPaint.Mark(g, new RectangleF(r.X, r.Y, r.Width, HeaderH), s.FindTitle, rad, DpiScale, true);
    }

    /// <summary>Çizgiden ok: kapalıyken sağa, açıkken aşağı bakar; arada döner.</summary>
    void DrawChevron(Graphics g, PointF center, float open, bool hover, OndaPalette c)
    {
        var col = ColorX.Blend(hover ? c.Text : c.TextMuted, c.Primary, open);
        float a = Dpi(4.5f), b = Dpi(2.25f);
        var st = g.Save();
        g.TranslateTransform(center.X, center.Y);
        g.RotateTransform(-90f * (1f - open));
        using var pen = new Pen(col, Dpi(1.8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, new[] { new PointF(-a, -b), new PointF(0, b), new PointF(a, -b) });
        g.Restore(st);
    }

    void PaintEmpty(Graphics g)
    {
        var c = C;
        float cx = Width / 2f, cy = Height / 2f - Dpi(14);
        var disc = new RectangleF(cx - Dpi(24), cy - Dpi(48), Dpi(48), Dpi(48));
        Gfx.FillRound(g, ColorX.Alpha(c.Primary, 24), disc, Dpi(24f));
        Gfx.Text(g, "", OndaTheme.IconFontLarge, Rectangle.Round(disc), ColorX.Readable(c.Primary), Gfx.Center);
        Gfx.Text(g, EmptyTitle, OndaTheme.FontSemibold, new Rectangle(0, (int)cy + Dpi(8), Width, Dpi(22)), c.Text, Gfx.Center);
        Gfx.Text(g, EmptyText, OndaTheme.FontSmall, new Rectangle(Dpi(16), (int)cy + Dpi(30), Width - Dpi(32), Dpi(20)), c.TextMuted, Gfx.Center);
    }

    protected override void OnDpiScaleChanged() => DoLayout();

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    string? IOndaAccessible.A11yValue => null;
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.List;
    string IOndaAccessible.A11yName => AccessibleListName;
    int IOndaAccessible.A11yChildCount => _sections.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var s = _sections[i];
        var tops = Tops(out _);
        string name = s.Subtitle.Length > 0 ? s.Title + ", " + s.Subtitle : s.Title;
        if (s.FindCount > 0) name += ", " + OndaStrings.Format(OndaStrings.Current.FindCountFormat, s.FindCount);
        else if (s.Badge.Length > 0) name += ", " + s.Badge;
        var st = AccessibleStates.Focusable | (s.ExpandedRaw ? AccessibleStates.Expanded : AccessibleStates.Collapsed)
                 | (i == _sel ? AccessibleStates.Focused : AccessibleStates.None);
        return new(name, AccessibleRole.OutlineItem, st, HeaderRect(i, tops), null,
            s.ExpandedRaw ? CollapseActionText : ExpandActionText);
    }

    void IOndaAccessible.A11yChildAction(int i) => Toggle(i);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _drag?.Ghost?.Dispose();
            _settleBmp?.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class AccordionRectExt
{
    /// <summary>Dikdörtgeni her yönde <paramref name="n"/> piksel büyütür (kopyasını döner).</summary>
    public static Rectangle Inflate2(this Rectangle r, int n) { r.Inflate(n, n); return r; }
}
