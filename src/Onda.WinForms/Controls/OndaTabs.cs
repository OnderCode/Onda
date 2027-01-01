using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Onda;

/// <summary>Sekme sayfası: <see cref="OndaTabs"/> içine eklenir, alanı sekme şeridinin altını doldurur.</summary>
[ToolboxItem(false)]
public class OndaTabPage : OndaPanel
{
    string _icon = "";
    string _badge = "";
    bool _closable;

    public OndaTabPage() { }
    public OndaTabPage(string text) { Text = text; }

    /// <summary>Sekme başlığındaki glif (Segoe Fluent/MDL2).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Changed(); } }

    /// <summary>Başlığın yanındaki rozet metni (boşsa yok).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Badge { get => _badge; set { _badge = value ?? ""; Changed(); } }

    /// <summary>true: sekmede kapatma (x) düğmesi görünür.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Closable { get => _closable; set { _closable = value; Changed(); } }

    [Browsable(true), Category("Onda")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text { get => base.Text; set => base.Text = value ?? ""; }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Changed(); }

    void Changed() => (Parent as OndaTabs)?.StripChanged();

    int _findCount;
    FindMark _findTitle;

    /// <summary>Pencerede arama: bu sayfadaki sonuç sayısı. Arama sürerken rozetin yerinde görünür.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int FindCount { get => _findCount; set { if (_findCount != value) { _findCount = value; Changed(); } } }

    /// <summary>Pencerede arama: başlığın kendisi aranan metni içeriyor.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal FindMark FindTitle { get => _findTitle; set { if (_findTitle != value) { _findTitle = value; Changed(); } } }

    internal string ShownBadge => _findCount > 0 ? _findCount.ToString() : _badge;
}

/// <summary>Sekme olayı verisi.</summary>
public class OndaTabPageEventArgs : EventArgs
{
    public OndaTabPageEventArgs(OndaTabPage page) { Page = page; }
    public OndaTabPage Page { get; }
}

/// <summary>Sekme kapanırken: <see cref="CancelEventArgs.Cancel"/> true yapılırsa kapanmaz.</summary>
public class OndaTabClosingEventArgs : CancelEventArgs
{
    public OndaTabClosingEventArgs(OndaTabPage page) { Page = page; }
    public OndaTabPage Page { get; }
}

/// <summary>Sayfa koleksiyonu; Add/Remove sayfayı kontrolün içine alır/çıkarır.</summary>
public sealed class OndaTabPageCollection : Collection<OndaTabPage>
{
    readonly OndaTabs _owner;
    internal OndaTabPageCollection(OndaTabs owner) { _owner = owner; }

    protected override void InsertItem(int index, OndaTabPage item)
    {
        if (item is null) throw new ArgumentNullException(nameof(item));
        if (Contains(item)) throw new ArgumentException("Sayfa zaten ekli.", nameof(item));
        base.InsertItem(index, item);
        _owner.PageInserted(index, item);
    }

    protected override void RemoveItem(int index)
    {
        var p = this[index];
        base.RemoveItem(index);
        _owner.PageRemoved(index, p);
    }

    protected override void ClearItems()
    {
        while (Count > 0) RemoveAt(Count - 1);
    }

    protected override void SetItem(int index, OndaTabPage item)
    {
        RemoveAt(index);
        Insert(index, item);
    }

    /// <summary>Sayfayı denetimden çıkarmadan listede taşır (yalnız sıra değişir).</summary>
    internal void Move(int from, int to)
    {
        var p = Items[from];
        Items.RemoveAt(from);
        Items.Insert(to, p);
    }
}

/// <summary>Sekme sırası değişince: eski/yeni indeks ve taşınan sayfa.</summary>
public class OndaTabsReorderedEventArgs : EventArgs
{
    public OndaTabsReorderedEventArgs(int oldIndex, int newIndex, OndaTabPage page) { OldIndex = oldIndex; NewIndex = newIndex; Page = page; }
    public int OldIndex { get; }
    public int NewIndex { get; }
    public OndaTabPage Page { get; }
}

/// <summary>
/// Sekmeli kap: üstte çizilen sekme şeridi (kayan Primary çizgi, rozet, kapatma düğmesi, taşınca kaydırma okları),
/// altında seçili sayfa. Ctrl+Tab / Ctrl+Shift+Tab ile gezilir; şerit odaktayken ←/→.
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedIndexChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaTabs))]
public class OndaTabs : OndaControl, IOndaAccessible
{
    int StripH => Dpi(42);
    int ArrowW => Dpi(26);
    int TabPad => Dpi(14);
    int Gap => Dpi(2);

    readonly OndaTabPageCollection _pages = null!;
    int _sel = -1, _hover = -1, _hoverClose = -1;
    int _scroll;
    float _ulX, _ulW;
    bool _ulInit;
    Rectangle[]? _rects;
    int _total;
    int _arrowHover; // -1 sol, 1 sağ, 0 yok

    // Sürükleme: _drag eşiği aşılmış sürüklemeyi, _pressIdx basılı ama henüz eşiği aşmamış sekmeyi tutar
    sealed class TabDrag
    {
        public int Index, Drop, MouseX, StartTick;
        public float Grab, Left;
        public Bitmap? Ghost;
    }
    TabDrag? _drag;
    int _pressIdx = -1, _pressX;
    float[]? _off, _offT; // her sekmenin yerleşim konumundan görsel sapması (FLIP) ve hedefi
    OndaTabPage? _settlePage; Bitmap? _settleBmp;
    float _settleFrom, _settleLift;
    int _settleStart;
    bool _allowReorder = true;
    const int SettleMs = 170;

    /// <summary>Sekmelerin yerini fareyle (ya da Ctrl+Shift+←/→ ile) değiştirmeye izin verir.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowTabReorder
    {
        get => _allowReorder;
        set { _allowReorder = value; if (!value) DragEnd(false); }
    }

    /// <summary>Sekme sırası değişti (sürükleme, klavye ya da <see cref="MoveTab"/>).</summary>
    public event EventHandler<OndaTabsReorderedEventArgs>? TabsReordered;

    /// <summary>Seçili sekme değişince.</summary>
    public event EventHandler? SelectedIndexChanged;
    /// <summary>Sekme kapatılmadan önce (iptal edilebilir).</summary>
    public event EventHandler<OndaTabClosingEventArgs>? TabClosing;
    /// <summary>Sekme kapatıldıktan sonra.</summary>
    public event EventHandler<OndaTabPageEventArgs>? TabClosed;

    public OndaTabs()
    {
        _pages = new OndaTabPageCollection(this);
        Size = new Size(Dpi(480), Dpi(300));
        TabStop = true;
    }

    /// <summary>Sekme sayfaları.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTabPageCollection TabPages => _pages;

    /// <summary>Seçili sekmenin sırası (-1: sekme yok); aralık dışı değerler sınırlanır.</summary>
    [Category("Onda"), DefaultValue(-1)]
    public int SelectedIndex
    {
        get => _sel;
        set
        {
            if (_pages.Count == 0) value = -1;
            else value = MathX.Clamp(value, 0, _pages.Count - 1);
            if (value == _sel) return;
            _sel = value;
            ApplyVisibility();
            EnsureSelectedVisible();
            if (IsHandleCreated && Visible) Animate(); else SnapUnderline();
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            A11yNotify(AccessibleEvents.SelectionAdd, value);
            A11yNotify(AccessibleEvents.Focus, value);
        }
    }

    /// <summary>Seçili sekme sayfası; atanan sayfa koleksiyonda yoksa yok sayılır.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTabPage? SelectedTab
    {
        get => _sel >= 0 && _sel < _pages.Count ? _pages[_sel] : null;
        set { int i = value == null ? -1 : _pages.IndexOf(value); if (i >= 0) SelectedIndex = i; }
    }

    /// <summary>Sayfa alanı (şeridin altı).</summary>
    [Browsable(false)]
    public Rectangle PageArea => new(0, StripH, Width, Math.Max(0, Height - StripH));

    // ---------------- Sayfa yönetimi ----------------

    internal void PageInserted(int index, OndaTabPage p)
    {
        p.Dock = DockStyle.None;
        p.Visible = false;
        Controls.Add(p);
        if (_sel >= index && _sel >= 0) _sel++;
        ResetDrag();
        _rects = null;
        if (_sel < 0) { _sel = 0; SnapUnderline(); SelectedIndexChanged?.Invoke(this, EventArgs.Empty); }
        ApplyVisibility();
        LayoutPages();
        Invalidate();
    }

    internal void PageRemoved(int index, OndaTabPage p)
    {
        Controls.Remove(p);
        ResetDrag();
        _rects = null;
        bool changed = false;
        if (_pages.Count == 0) { changed = _sel != -1; _sel = -1; }
        else if (index < _sel) _sel--;
        else if (index == _sel) { _sel = Math.Min(index, _pages.Count - 1); changed = true; }
        if (_hover >= _pages.Count) _hover = -1;
        _hoverClose = -1;
        ApplyVisibility();
        ClampScroll();
        SnapUnderline();
        Invalidate();
        if (changed) SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    void ApplyVisibility()
    {
        for (int i = 0; i < _pages.Count; i++) _pages[i].Visible = i == _sel;
        LayoutPages();
    }

    void LayoutPages()
    {
        var r = PageArea;
        foreach (var p in _pages) if (p.Bounds != r) p.Bounds = r;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_pages == null) return; // taban kurucu sırasında
        _rects = null;
        LayoutPages();
        ClampScroll();
    }

    internal void StripChanged() { _rects = null; ClampScroll(); Invalidate(); }

    /// <summary>Sekme başlığının yeri (kontrol koordinatı).</summary>
    internal Rectangle TabRect(int i) { var r = Rects()[i]; r.Offset(-_scroll, 0); return RtlRect(r); }

    /// <summary>Sekmeyi kapatma isteği: önce TabClosing, iptal edilmediyse kaldırır ve sayfayı yok eder.</summary>
    public bool CloseTab(OndaTabPage page)
    {
        if (!_pages.Contains(page)) return false;
        var args = new OndaTabClosingEventArgs(page);
        TabClosing?.Invoke(this, args);
        if (args.Cancel) return false;
        _pages.Remove(page);
        TabClosed?.Invoke(this, new OndaTabPageEventArgs(page));
        page.Dispose();
        return true;
    }

    /// <summary>Sonraki (+1) / önceki (-1) sekmeye döngüyle geçer.</summary>
    public void SelectNext(int dir)
    {
        if (_pages.Count == 0) return;
        SelectedIndex = (_sel + dir + _pages.Count) % _pages.Count;
    }

    // ---------------- Şerit yerleşimi ----------------

    bool Overflows => TotalWidth() > Width - Dpi(8);
    int ViewW => Overflows ? Width - ArrowW * 2 - Dpi(4) : Width;

    int TotalWidth() { Rects(); return _total; }

    Rectangle[] Rects()
    {
        if (_rects != null) return _rects;
        var res = new Rectangle[_pages.Count];
        int x = Dpi(4);
        for (int i = 0; i < res.Length; i++)
        {
            var p = _pages[i];
            int w = TabPad * 2;
            bool hasIcon = p.Icon.Length > 0;
            if (hasIcon) w += Dpi(16) + Dpi(6);
            w += TitleWidth(p);
            if (p.ShownBadge.Length > 0) w += Dpi(8) + BadgeWidth(p.ShownBadge);
            if (p.Closable) w += Dpi(8) + Dpi(18);
            res[i] = new Rectangle(x, 0, w, StripH);
            x += w + Gap;
        }
        _total = x + Dpi(2);
        _rects = res;
        return res;
    }

    int FullTitleWidth(OndaTabPage p) => Gfx.Measure(p.Text, OndaTheme.FontSemibold).Width;
    /// <summary>Çok uzun başlıklar 220 px'te "…" ile kesilir (tam ad ipucunda).</summary>
    int TitleWidth(OndaTabPage p) => Math.Min(FullTitleWidth(p), Dpi(220));

    int BadgeWidth(string s) => Math.Max(Dpi(20), Gfx.Measure(s, OndaTheme.FontSemiboldSmall).Width + Dpi(12));

    void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, Math.Max(0, TotalWidth() - ViewW));

    void EnsureSelectedVisible()
    {
        if (_sel < 0 || _sel >= _pages.Count) return;
        var r = Rects()[_sel];
        int view = ViewW;
        if (r.Left - _scroll < 0) _scroll = Math.Max(0, r.Left - Dpi(4));
        else if (r.Right - _scroll > view) _scroll = r.Right - view + Dpi(4);
        ClampScroll();
    }

    Rectangle LeftArrow => new(Width - ArrowW * 2 - Dpi(2), 0, ArrowW, StripH - Dpi(2));
    Rectangle RightArrow => new(Width - ArrowW, 0, ArrowW, StripH - Dpi(2));

    Rectangle CloseRect(Rectangle tab) => new(tab.Right - TabPad + Dpi(2) - Dpi(18), (StripH - Dpi(18)) / 2, Dpi(18), Dpi(18));

    void SnapUnderline()
    {
        if (_sel < 0 || _sel >= _pages.Count) { _ulInit = false; return; }
        var r = Rects()[_sel];
        _ulX = r.X; _ulW = r.Width; _ulInit = true;
    }

    protected override bool OnAnimate()
    {
        bool more = false;
        if (_sel >= 0 && _sel < _pages.Count)
        {
            var r = Rects()[_sel];
            if (!_ulInit) { SnapUnderline(); }
            else
            {
                _ulX += (r.X - _ulX) * 0.3f; _ulW += (r.Width - _ulW) * 0.3f;
                if (Math.Abs(r.X - _ulX) < 0.5f && Math.Abs(r.Width - _ulW) < 0.5f) { _ulX = r.X; _ulW = r.Width; }
                else more = true;
            }
        }
        // FLIP: sekmeler eski yerinden yeni yerine yumuşakça kayar (alt çizgiyle aynı oran, senkron)
        if (_off != null && _offT != null && _off.Length == _offT.Length)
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
        }
        if (_settlePage != null)
        {
            if (Environment.TickCount - _settleStart >= SettleMs) EndSettle(); else more = true;
        }
        return more;
    }

    // ---------------- Sekme sürükleme ----------------

    /// <summary>Sürükleme sürüyor mu (eşik aşıldı)?</summary>
    internal bool IsDragging => _drag != null;
    /// <summary>Sürüklenen sekmenin şu an bırakılacağı indeks.</summary>
    internal int DragDropIndex => _drag?.Drop ?? -1;

    /// <summary>
    /// Sürüklenen sekmenin sol kenarına göre yeni indeks: sürüklenenin merkezi, diğer sekmelerin (özgün yerleşimdeki)
    /// merkezlerinden kaçını geçti. Saf hesap, testlenebilir.
    /// </summary>
    internal static int DropIndexFor(Rectangle[] rects, int dragged, float draggedLeft)
    {
        float center = draggedLeft + rects[dragged].Width / 2f;
        int n = 0;
        for (int i = 0; i < rects.Length; i++)
            if (i != dragged && rects[i].X + rects[i].Width / 2f < center) n++;
        return n;
    }

    /// <summary>Sürüklenen <paramref name="dragged"/> sekmesi <paramref name="drop"/> sırasına konunca her sekmenin sol x'i.</summary>
    internal static int[] SlotPositions(int[] widths, int dragged, int drop, int startX, int gap)
    {
        var order = new List<int>();
        for (int i = 0; i < widths.Length; i++) if (i != dragged) order.Add(i);
        order.Insert(MathX.Clamp(drop, 0, order.Count), dragged);
        var pos = new int[widths.Length];
        int x = startX;
        foreach (int i in order) { pos[i] = x; x += widths[i] + gap; }
        return pos;
    }

    float DragLift(TabDrag d) => Animator.EaseOut((Environment.TickCount - d.StartTick) / 150f);

    void EnsureOff()
    {
        if (_off == null || _offT == null || _off.Length != _pages.Count)
        {
            _off = new float[_pages.Count];
            _offT = new float[_pages.Count];
        }
    }

    float Off(int i) => _off != null && (uint)i < (uint)_off.Length ? _off[i] : 0f;

    /// <summary>Animasyon başlatır; tutamaç yoksa (testler) animasyonları bir adımda bitirir.</summary>
    void Kick()
    {
        if (IsHandleCreated) { Animate(); return; }
        if (_off != null && _offT != null) Array.Copy(_offT, _off, Math.Min(_off.Length, _offT.Length));
        if (_settlePage != null) EndSettle();
    }

    void InvalidateStrip() => Invalidate(new Rectangle(0, 0, Width, StripH));

    void ResetDrag()
    {
        _drag?.Ghost?.Dispose();
        _drag = null;
        _pressIdx = -1;
        _off = _offT = null;
        EndSettle();
    }

    void EndSettle()
    {
        _settleBmp?.Dispose();
        _settleBmp = null;
        bool wasSel = _settlePage != null && ReferenceEquals(_settlePage, SelectedTab);
        _settlePage = null;
        if (wasSel) SnapUnderline();
        InvalidateStrip();
    }

    /// <summary>Sekme sürüklemeyi başlatır (fare eşiği aştıktan sonra). İzin yoksa false.</summary>
    internal bool DragBegin(int index, int mouseX)
    {
        if (!_allowReorder || _pages.Count < 2 || index < 0 || index >= _pages.Count || _drag != null) return false;
        EndSettle();
        var rs = Rects();
        _drag = new TabDrag
        {
            Index = index, Drop = index, MouseX = mouseX, StartTick = Environment.TickCount,
            Grab = mouseX + _scroll - rs[index].X, Left = rs[index].X,
        };
        _drag.Ghost = MakeGhost(index);
        _hover = -1; _hoverClose = -1;
        EnsureOff();
        UpdateDrag();
        SetDragTargets();
        Kick();
        return true;
    }

    /// <summary>Fare konumu (denetim koordinatı) değişti.</summary>
    internal void DragMove(int mouseX)
    {
        if (_drag == null) return;
        _drag.MouseX = mouseX;
        UpdateDrag();
        if (mouseX < Dpi(36) || mouseX > ViewW - Dpi(36)) Kick();
    }

    void UpdateDrag()
    {
        var d = _drag;
        if (d == null) return;
        var rs = Rects();
        if (d.Index >= rs.Length) return;
        int w = rs[d.Index].Width;
        float left = d.MouseX + _scroll - d.Grab;
        d.Left = MathX.Clamp(left, Dpi(4), Math.Max(Dpi(4), _total - Dpi(2) - w));
        int drop = DropIndexFor(rs, d.Index, d.Left);
        if (drop != d.Drop) { d.Drop = drop; SetDragTargets(); Kick(); }
        InvalidateStrip();
    }

    void SetDragTargets()
    {
        var d = _drag;
        if (d == null) return;
        var rs = Rects();
        EnsureOff();
        var widths = new int[rs.Length];
        for (int i = 0; i < rs.Length; i++) widths[i] = rs[i].Width;
        var pos = SlotPositions(widths, d.Index, d.Drop, Dpi(4), Gap);
        for (int i = 0; i < rs.Length; i++) _offT![i] = pos[i] - rs[i].X;
    }

    bool EdgeScroll()
    {
        var d = _drag;
        if (d == null || !Overflows) return false;
        int zone = Dpi(36), view = ViewW, max = Dpi(16), v = 0;
        if (d.MouseX < zone) v = -(int)Math.Ceiling((zone - Math.Max(0, d.MouseX)) / (float)zone * max);
        else if (d.MouseX > view - zone) v = (int)Math.Ceiling((Math.Min(zone, d.MouseX - (view - zone))) / (float)zone * max);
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
        var page = _pages[d.Index];
        int to = commit ? d.Drop : d.Index;
        _settleBmp?.Dispose();
        _settleBmp = d.Ghost;
        _settlePage = page;
        _settleFrom = d.Left;
        _settleLift = DragLift(d);
        _settleStart = Environment.TickCount;
        if (to != d.Index) MoveCore(d.Index, to);
        else if (_offT != null) Array.Clear(_offT, 0, _offT.Length);
        Cursor = Cursors.Default;
        Kick();
        InvalidateStrip();
    }

    /// <summary>Sekmeyi <paramref name="oldIndex"/>'ten <paramref name="newIndex"/>'e taşır; TabsReordered tetiklenir.</summary>
    public bool MoveTab(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= _pages.Count || _pages.Count == 0) return false;
        newIndex = MathX.Clamp(newIndex, 0, _pages.Count - 1);
        if (newIndex == oldIndex) return false;
        MoveCore(oldIndex, newIndex);
        Kick();
        return true;
    }

    /// <summary>Seçili sekmeyi bir sıra taşır (Ctrl+Shift+←/→). İzin yoksa ya da uçta ise false.</summary>
    internal bool MoveSelected(int dir)
    {
        if (!_allowReorder || _sel < 0) return false;
        int to = _sel + dir;
        if (to < 0 || to >= _pages.Count) return false;
        bool ok = MoveTab(_sel, to);
        if (ok) { EnsureSelectedVisible(); InvalidateStrip(); }
        return ok;
    }

    /// <summary>Listeyi değiştirir; her sekmenin o anki görsel konumunu koruyup yeni yerleşime kaymasını sağlar (FLIP).</summary>
    void MoveCore(int from, int to)
    {
        int n = _pages.Count;
        var rs = Rects();
        EnsureOff();
        var vis = new float[n];
        for (int i = 0; i < n; i++) vis[i] = rs[i].X + _off![i];
        var page = _pages[from];
        var selPage = SelectedTab;
        _pages.Move(from, to);
        _rects = null;
        _sel = selPage == null ? -1 : _pages.IndexOf(selPage);
        var nrs = Rects();
        var no = new float[n];
        for (int k = 0; k < n; k++)
        {
            int old = k == to ? from : from < to ? (k >= from && k < to ? k + 1 : k) : (k > to && k <= from ? k - 1 : k);
            no[k] = vis[old] - nrs[k].X;
        }
        _off = no;
        _offT = new float[n];
        _hover = -1; _hoverClose = -1;
        TabsReordered?.Invoke(this, new OndaTabsReorderedEventArgs(from, to, page));
        A11yNotify(AccessibleEvents.Reorder);
        InvalidateStrip();
    }

    Bitmap MakeGhost(int index)
    {
        var p = _pages[index];
        var r = Rects()[index];
        int w = r.Width, h = StripH;
        bool sel = index == _sel;
        var c = C;
        var pill = PillOf(w);
        float rad = Dpi((float)OndaTheme.Radius);
        return OndaDragGhost.Make(w, h, DeviceDpi, g =>
        {
            Gfx.FillRound(g, ColorX.Blend(c.Surface, c.Primary, 0.10f), pill, rad);
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 120), pill, rad, Dpi(1f));
            PaintTab(g, p, new Rectangle(0, 0, w, h), sel, false, true);
            if (sel) Gfx.FillRound(g, c.Primary, new RectangleF(Dpi(8), pill.Bottom - Dpi(4), Math.Max(Dpi(4), w - Dpi(16)), Dpi(3)), Dpi(1.5f));
        });
    }

    RectangleF PillOf(int w) => new(0, Dpi(5), w, StripH - Dpi(10));

    // ---------------- Sağdan sola ----------------
    // Yerleşim ve fare hesapları "mantıksal" (soldan sağa) koordinatla yapılır; fare noktası girişte, çizim çıkışta yansıtılır.

    private protected override bool SupportsRtl => true;

    /// <summary>Fare olayını mantıksal (soldan sağa) koordinata çevirir.</summary>
    MouseEventArgs Logical(MouseEventArgs e) => IsRtl ? new MouseEventArgs(e.Button, e.Clicks, Width - 1 - e.X, e.Y, e.Delta) : e;

    /// <summary>Mantıksal konumdaki hayalet bitmap'in ekran konumu (sağdan sola kipinde yansıtılır).</summary>
    PointF GhostPos(float logicalLeft, int ghostWidth) => new(IsRtl ? Width - logicalLeft - ghostWidth : logicalLeft, 0);

    /// <summary>Sekmenin kendi içindeki parçaları (ikon, başlık, rozet, kapat) sağdan sola kipinde sekme içinde yansıtır.</summary>
    Rectangle InTab(Rectangle tab, Rectangle part) => IsRtl ? new Rectangle(tab.X + tab.Right - part.Right, part.Y, part.Width, part.Height) : part;

    void PaintDragOverlay(Graphics g)
    {
        var d = _drag;
        float k = DpiScale, rad = Dpi((float)OndaTheme.Radius);
        var rs = Rects();
        if (d != null && d.Index < rs.Length && d.Ghost != null)
        {
            // kaynak/hedef boşluğunda kesikli yer tutucu
            var sr = rs[d.Index];
            var slot = RtlRect(new RectangleF(sr.X + Off(d.Index) - _scroll, Dpi(5), sr.Width, StripH - Dpi(10)));
            OndaDragGhost.Placeholder(g, slot, rad, C.Primary, k);
            float lift = DragLift(d);
            OndaDragGhost.Draw(g, d.Ghost, GhostPos(d.Left - _scroll, sr.Width), PillOf(sr.Width), rad, 1f + 0.04f * lift, lift, k);
        }
        else if (_settlePage != null && _settleBmp != null)
        {
            int idx = _pages.IndexOf(_settlePage);
            if (idx < 0 || idx >= rs.Length) return;
            float t = Animator.EaseOut((Environment.TickCount - _settleStart) / (float)SettleMs);
            float to = rs[idx].X + Off(idx);
            float left = _settleFrom + (to - _settleFrom) * t;
            float lift = Math.Max(0.1f, _settleLift * (1f - t));
            OndaDragGhost.Draw(g, _settleBmp, GhostPos(left - _scroll, rs[idx].Width), PillOf(rs[idx].Width), rad, 1f + 0.04f * lift, lift, k);
        }
    }

    // ---------------- Fare / klavye ----------------

    int HitTab(Point p, out bool onClose)
    {
        onClose = false;
        if (p.Y < 0 || p.Y >= StripH || p.X >= ViewW) return -1;
        var rs = Rects();
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i]; r.Offset(-_scroll, 0);
            if (r.Contains(p))
            {
                if (_pages[i].Closable) onClose = CloseRect(r).Contains(p);
                return i;
            }
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        e = Logical(e);
        if (_drag != null)
        {
            if ((e.Button & MouseButtons.Left) == 0) DragEnd(false); // fare bırakması kaçırıldı
            else { DragMove(e.X); return; }
        }
        if (_pressIdx >= 0 && (e.Button & MouseButtons.Left) != 0 && Math.Abs(e.X - _pressX) >= Dpi(5))
        {
            int pi = _pressIdx;
            _pressIdx = -1;
            if (DragBegin(pi, _pressX)) { DragMove(e.X); return; }
        }
        int h = HitTab(e.Location, out bool oc);
        int hc = oc ? h : -1;
        int ah = Overflows && LeftArrow.Contains(e.Location) ? -1 : Overflows && RightArrow.Contains(e.Location) ? 1 : 0;
        if (h != _hover || hc != _hoverClose || ah != _arrowHover)
        {
            _hover = h; _hoverClose = hc; _arrowHover = ah;
            Cursor = h >= 0 || ah != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
            UpdateTitleTip(h, oc);
        }
    }

    // Kesilen ya da yarım görünen sekme başlığının tam adı ipucunda
    void UpdateTitleTip(int h, bool onClose)
    {
        if (h >= 0 && !onClose)
        {
            var p = _pages[h];
            var r = Rects()[h]; r.Offset(-_scroll, 0);
            bool cut = FullTitleWidth(p) > TitleWidth(p) || r.Left < 0 || r.Right > ViewW;
            if (cut) { OndaTooltip.Show(this, RtlRect(r), p.Text); return; }
        }
        OndaTooltip.Hide();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        OndaTooltip.Hide();
        _hover = -1; _hoverClose = -1; _arrowHover = 0;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        e = Logical(e);
        if (e.Button == MouseButtons.Left && Overflows)
        {
            if (LeftArrow.Contains(e.Location)) { ScrollBy(-Dpi(140)); return; }
            if (RightArrow.Contains(e.Location)) { ScrollBy(Dpi(140)); return; }
        }
        int i = HitTab(e.Location, out bool oc);
        if (i < 0) return;
        if (e.Button == MouseButtons.Middle) { if (_pages[i].Closable) CloseTab(_pages[i]); return; }
        if (e.Button != MouseButtons.Left) return;
        if (oc) { CloseTab(_pages[i]); return; }
        SelectedIndex = i;
        if (_allowReorder && _pages.Count > 1) { _pressIdx = i; _pressX = e.X; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag != null && e.Button == MouseButtons.Left) DragEnd(true);
        _pressIdx = -1;
    }

    protected override void OnLostFocus(EventArgs e)
    {
        DragEnd(false);
        base.OnLostFocus(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Overflows && e.Y < StripH) ScrollBy(e.Delta > 0 ? -Dpi(100) : Dpi(100));
    }

    void ScrollBy(int d) { _scroll += d; ClampScroll(); Invalidate(); }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // sağdan sola: sol ok sonraki sekmeye gider
        int step = IsRtl ? -1 : 1;
        if (e.KeyCode == Keys.Left && !e.Control) { SelectedIndex -= step; e.Handled = true; }
        else if (e.KeyCode == Keys.Right && !e.Control) { SelectedIndex += step; e.Handled = true; }
        else if (e.KeyCode == Keys.Delete && SelectedTab is { Closable: true } t) { CloseTab(t); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && _drag != null) { DragEnd(false); return true; }
        if (_allowReorder && _pages.Count > 1 && _drag == null)
        {
            int dir = IsRtl ? -1 : 1;
            if (keyData == (Keys.Control | Keys.Shift | Keys.Left)) { MoveSelected(-dir); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Right)) { MoveSelected(dir); return true; }
        }
        if (_pages.Count > 1)
        {
            if (keyData == (Keys.Control | Keys.Tab)) { SelectNext(1); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.Tab)) { SelectNext(-1); return true; }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        // şerit zemini ve alt çizgi
        using (var b = new SolidBrush(c.Surface)) g.FillRectangle(b, 0, 0, Width, StripH);
        using (var pen = new Pen(c.Border)) g.DrawLine(pen, 0, StripH - 1, Width, StripH - 1);
        if (_pages.Count == 0) return;

        var rs = Rects();
        int view = ViewW;
        var state = g.Save();
        g.SetClip(RtlRect(new Rectangle(0, 0, view, StripH)));
        bool dragging = _drag != null;
        for (int i = 0; i < rs.Length; i++)
        {
            var p = _pages[i];
            var r = rs[i]; r.Offset((int)Math.Round(Off(i)) - _scroll, 0);
            if (r.Right < 0 || r.Left > view) continue;
            if ((dragging && i == _drag!.Index) || ReferenceEquals(p, _settlePage)) continue; // yerini hayalet/yer tutucu alır
            PaintTab(g, p, RtlRect(r), i == _sel, i == _hover && !dragging, false, i == _hoverClose);
        }
        // kayan çizgi (sürüklenen sekmenin çizgisi hayaletle birlikte gider)
        if (_sel >= 0 && _sel < _pages.Count && _ulInit && !dragging && !ReferenceEquals(_pages[_sel], _settlePage))
        {
            float ux = _ulX - _scroll;
            Gfx.FillRound(g, c.Primary, RtlRect(new RectangleF(ux + Dpi(6), StripH - Dpi(3), Math.Max(Dpi(4), _ulW - Dpi(12)), Dpi(3))), Dpi(1.5f));
        }
        PaintDragOverlay(g);
        g.Restore(state);

        if (Overflows)
        {
            // sağdan sola: şeridin başı sağdadır; oklar yansır ve yönleri ters döner
            DrawArrow(g, RtlRect(LeftArrow), IsRtl ? "" : "", _scroll > 0, _arrowHover == -1);
            DrawArrow(g, RtlRect(RightArrow), IsRtl ? "" : "", _scroll < _total - view, _arrowHover == 1);
        }
        if (ShowFocusRing && _sel >= 0 && _sel < rs.Length)
        {
            var r = rs[_sel]; r.Offset(-_scroll, 0);
            var state2 = g.Save();
            g.SetClip(RtlRect(new Rectangle(0, 0, view, StripH)));
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 140), RtlRect(new RectangleF(r.X + Dpi(1), Dpi(5), r.Width - Dpi(2), StripH - Dpi(10))), Dpi((float)OndaTheme.Radius), Dpi(1.5f));
            g.Restore(state2);
        }
    }

    /// <summary>Tek sekme hücresini çizer. ghost: hayalet bitmap'ine (ölçekli grafik) çiziliyor, yazı GDI+ ile.</summary>
    void PaintTab(Graphics g, OndaTabPage p, Rectangle r, bool sel, bool hov, bool ghost, bool hoverClose = false)
    {
        var c = C;
        void Txt(string s, Font f, Rectangle rc, Color col, TextFormatFlags fl)
        {
            rc = InTab(r, rc);
            if (ghost) OndaDragGhost.Text(g, s, f, rc, col, IsRtl ? Gfx.Rtl(fl) : fl); else Gfx.Text(g, s, f, rc, col, fl);
        }
        if (hov && !sel)
            Gfx.FillRound(g, ColorX.Alpha(c.Text, 14), new RectangleF(r.X, Dpi(6), r.Width, StripH - Dpi(12)), Dpi((float)OndaTheme.Radius));
        var col2 = sel ? c.Primary : hov ? c.Text : c.TextMuted;
        int x = r.X + TabPad;
        if (p.Icon.Length > 0)
        {
            Txt(p.Icon, OndaTheme.IconFont, new Rectangle(x, 0, Dpi(16), StripH - Dpi(2)), col2, Gfx.Center);
            x += Dpi(22);
        }
        int tw = TitleWidth(p); // uzun başlık "…" ile kısalır, tamamı ipucunda
        Txt(p.Text, sel ? OndaTheme.FontSemibold : OndaTheme.Font, new Rectangle(x, 0, tw + Dpi(2), StripH - Dpi(2)),
            sel ? c.Text : col2, Gfx.Left);
        x += tw + Dpi(8);
        if (p.ShownBadge.Length > 0)
        {
            bool found = p.FindCount > 0;
            int bw = BadgeWidth(p.ShownBadge);
            var br = new RectangleF(x, (StripH - Dpi(2) - Dpi(18)) / 2f, bw, Dpi(18));
            Gfx.FillRound(g, found ? c.Warning : sel ? c.Primary : ColorX.Alpha(c.TextMuted, 50), IsRtl ? new RectangleF(r.X + r.Right - br.Right, br.Y, br.Width, br.Height) : br, Dpi(9f));
            Txt(p.ShownBadge, OndaTheme.FontSemiboldSmall, Rectangle.Round(br), found ? FindPaint.OnWarning : sel ? Color.White : c.Text, Gfx.Center);
        }
        if (p.Closable)
        {
            var cr = CloseRect(r);
            if (hoverClose) Gfx.FillRound(g, ColorX.Alpha(c.Danger, 40), InTab(r, cr), Dpi(5f));
            Txt("", OndaTheme.IconFontSmall, cr, hoverClose ? c.Danger : c.TextMuted, Gfx.Center);
        }
        if (!ghost && StickyEngine.CountIn(p) > 0)
            using (var dot = new SolidBrush(c.Warning)) g.FillEllipse(dot, InTab(r, new Rectangle(r.Right - TabPad + Dpi(1), Dpi(11), Dpi(7), Dpi(7)))); // içinde not olan sekme
        if (!ghost && p.FindTitle != FindMark.None)
            FindPaint.Mark(g, new RectangleF(r.X + Dpi(1), Dpi(5), r.Width - Dpi(2), StripH - Dpi(10)), p.FindTitle, Dpi((float)OndaTheme.Radius), DpiScale, true);
    }

    void DrawArrow(Graphics g, Rectangle r, string glyph, bool enabled, bool hover)
    {
        var c = C;
        if (hover && enabled) Gfx.FillRound(g, ColorX.Alpha(c.Text, 16), new RectangleF(r.X + Dpi(2), Dpi(8), r.Width - Dpi(4), StripH - Dpi(18)), Dpi(6f));
        Gfx.Text(g, glyph, OndaTheme.IconFontSmall, r, enabled ? c.Text : ColorX.Alpha(c.TextMuted, 90), Gfx.Center);
    }

    protected override void OnDpiScaleChanged() { _rects = null; _ulInit = false; SnapUnderline(); }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PageTabList;
    string IOndaAccessible.A11yName => OndaStrings.Current.A11yTabs;
    string? IOndaAccessible.A11yValue => SelectedTab?.Text;
    int IOndaAccessible.A11yChildCount => _pages.Count;

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        var p = _pages[i];
        var r = Rects()[i]; r.Offset(-_scroll, 0);
        string name = p.FindCount > 0 ? p.Text + ", " + OndaStrings.Format(OndaStrings.Current.FindCountFormat, p.FindCount) : p.Badge.Length > 0 ? p.Text + ", " + p.Badge : p.Text;
        if (StickyEngine.CountIn(p) is > 0 and var notes) name += ", " + string.Format(OndaStrings.Current.StickyTabFormat, notes);
        return new(name, AccessibleRole.PageTab,
            AccessibleStates.Selectable | AccessibleStates.Focusable | (i == _sel ? AccessibleStates.Selected | AccessibleStates.Focused : AccessibleStates.None),
            r, null, OndaStrings.Current.ActionSelect);
    }

    void IOndaAccessible.A11yChildAction(int i) => SelectedIndex = i;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            foreach (var p in _pages.ToArray()) if (!p.IsDisposed) p.Dispose();
        base.Dispose(disposing);
    }
}
