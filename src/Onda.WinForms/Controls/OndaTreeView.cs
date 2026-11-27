using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Düğme/olay bilgisi: ilgili ağaç düğümü.</summary>
public sealed class OndaTreeNodeEventArgs(OndaTreeNode node) : EventArgs
{
    public OndaTreeNode Node { get; } = node;
}

/// <summary>Onay kutusunun üç durumu (ebeveynde çocukların bir kısmı işaretliyse ara durum).</summary>
public enum OndaCheckState { Unchecked, Checked, Indeterminate }

/// <summary>Ağaç düğümü. Hesap planı, klasör, menü gibi hiyerarşilerde kullanılır.</summary>
public sealed class OndaTreeNode
{
    string _text = "", _icon = "", _badge = "";
    bool _expanded, _checked;
    OndaTreeView? _owner;

    public OndaTreeNode() : this("") { }

    public OndaTreeNode(string text, string icon = "", object? tag = null)
    {
        _text = text ?? "";
        _icon = icon ?? "";
        Tag = tag;
        Children = new OndaTreeNodeCollection(this, null);
    }

    /// <summary>Satırda görünen metin.</summary>
    public string Text { get => _text; set { _text = value ?? ""; Changed(); } }

    /// <summary>Segoe Fluent Icons glifi (boş olabilir).</summary>
    public string Icon { get => _icon; set { _icon = value ?? ""; Changed(); } }

    /// <summary>Satırın sağında küçük rozet. Örn: bakiye, adet.</summary>
    public string Badge { get => _badge; set { _badge = value ?? ""; Changed(); } }

    /// <summary>Düğmeye bağlanan kullanıcı verisi.</summary>
    public object? Tag { get; set; }

    public OndaTreeNode? Parent { get; internal set; }

    public OndaTreeNodeCollection Children { get; }

    /// <summary>Alt düğümler açık mı? (Arama sırasında eşleşenin ataları kendiliğinden açık görünür.)</summary>
    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value) return;
            _expanded = value;
            Tree?.OnExpandedChanged(this);
        }
    }

    /// <summary>İşaret. Ebeveyne atanınca bütün çocuklar da aynı değeri alır; çocuklar değişince ebeveyn güncellenir.</summary>
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value && CheckState != OndaCheckState.Indeterminate) return;
            SetChecked(value);
            Parent?.RefreshFromChildren();
            Tree?.OnNodeChecked(this);
        }
    }

    /// <summary>Üç durumlu görünüm: çocukların hepsi/hiçbiri/bir kısmı işaretli.</summary>
    public OndaCheckState CheckState
    {
        get
        {
            if (Children.Count == 0) return _checked ? OndaCheckState.Checked : OndaCheckState.Unchecked;
            bool all = true, none = true;
            foreach (var c in Children)
            {
                var s = c.CheckState;
                if (s != OndaCheckState.Checked) all = false;
                if (s != OndaCheckState.Unchecked) none = false;
            }
            return all ? OndaCheckState.Checked : none ? OndaCheckState.Unchecked : OndaCheckState.Indeterminate;
        }
    }

    /// <summary>Kökten bu düğüme kadar kaç düzey aşağıda.</summary>
    public int Depth { get { int d = 0; for (var p = Parent; p != null; p = p.Parent) d++; return d; } }

    /// <summary>Ağaç denetimi (kök düğüme bağlanmışsa).</summary>
    public OndaTreeView? Tree
    {
        get
        {
            var n = this;
            while (n.Parent != null) n = n.Parent;
            return n._owner;
        }
    }

    internal void SetOwner(OndaTreeView? tree) => _owner = tree;

    void SetChecked(bool v)
    {
        _checked = v;
        foreach (var c in Children) c.SetChecked(v);
    }

    void RefreshFromChildren()
    {
        if (Children.Count > 0) _checked = Children.All(c => c._checked);
        Parent?.RefreshFromChildren();
    }

    internal bool IsDescendantOf(OndaTreeNode other)
    {
        for (var p = Parent; p != null; p = p.Parent) if (ReferenceEquals(p, other)) return true;
        return false;
    }

    internal void Changed() => Tree?.NodesChanged();

    /// <summary>Kendisi ve bütün alt düğümleri sırayla gezer.</summary>
    public IEnumerable<OndaTreeNode> Descendants()
    {
        foreach (var c in Children)
        {
            yield return c;
            foreach (var d in c.Descendants()) yield return d;
        }
    }

    public override string ToString() => _text;
}

/// <summary>Bir düğümün (ya da ağacın kökündeki) alt düğüm listesi; Parent ve ağaç bağlantısını kendi kurar.</summary>
public sealed class OndaTreeNodeCollection : Collection<OndaTreeNode>
{
    readonly OndaTreeNode? _parent;
    readonly OndaTreeView? _tree;

    internal OndaTreeNodeCollection(OndaTreeNode? parent, OndaTreeView? tree) { _parent = parent; _tree = tree; }

    /// <summary>Yeni düğüm oluşturup ekler.</summary>
    public OndaTreeNode Add(string text, string icon = "", object? tag = null, string badge = "")
    {
        var n = new OndaTreeNode(text, icon, tag) { Badge = badge };
        Add(n);
        return n;
    }

    public void AddRange(IEnumerable<OndaTreeNode> nodes) { foreach (var n in nodes) Add(n); }

    void Attach(OndaTreeNode n)
    {
        if (n.Parent != null || n.Tree != null) throw new InvalidOperationException("Düğüm zaten başka bir yerde.");
        n.Parent = _parent;
        if (_parent == null) n.SetOwner(_tree);
    }

    void Detach(OndaTreeNode n) { n.Parent = null; n.SetOwner(null); }

    void Notify() => (_parent?.Tree ?? _tree)?.NodesChanged();

    protected override void InsertItem(int index, OndaTreeNode item) { Attach(item); base.InsertItem(index, item); Notify(); }
    protected override void SetItem(int index, OndaTreeNode item) { Detach(this[index]); Attach(item); base.SetItem(index, item); Notify(); }
    protected override void RemoveItem(int index) { var t = _parent?.Tree ?? _tree; Detach(this[index]); base.RemoveItem(index); t?.NodesChanged(); }
    protected override void ClearItems() { var t = _parent?.Tree ?? _tree; foreach (var n in this) Detach(n); base.ClearItems(); t?.NodesChanged(); }
}

/// <summary>
/// Sanal çizimli ağaç: aç/kapa okları, onay kutuları (üç durumlu), Türkçe duyarsız arama
/// ve vurgulama, ince kaydırma çubuğu, tam klavye desteği. Hesap planı, klasör, yetki ağacı için.
/// </summary>
[ToolboxItem(true), DefaultEvent("SelectedNodeChanged")]
public class OndaTreeView : OndaControl
{
    const int ScrollW = 10, Pad = 8, ArrowW = 20, CheckW = 24, IconW = 26;

    readonly List<(OndaTreeNode Node, int Depth)> _rows = new();
    HashSet<OndaTreeNode>? _visibleSet;
    string[] _words = Array.Empty<string>();
    string _filter = "";
    bool _dirty = true, _checkBoxes;
    int _update, _hoverRow = -1, _rowH = 32, _indent = 20;
    float _scrollY, _targetY, _dragStartScroll;
    int _dragStart;
    bool _dragBar, _overBar;
    OndaTreeNode? _selected;

    public event EventHandler? SelectedNodeChanged;
    /// <summary>Çift tık ya da Enter.</summary>
    public event EventHandler<OndaTreeNodeEventArgs>? NodeActivated;
    /// <summary>Bir düğümün işareti değişti (ebeveyne atamada yalnız o ebeveyn için).</summary>
    public event EventHandler<OndaTreeNodeEventArgs>? NodeChecked;

    public OndaTreeView()
    {
        Nodes = new OndaTreeNodeCollection(null, this);
        Size = new Size(280, 320);
        TabStop = true;
    }

    // ---------------- Özellikler ----------------

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public OndaTreeNodeCollection Nodes { get; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public OndaTreeNode? SelectedNode
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(_selected, value)) return;
            _selected = value;
            if (value != null) EnsureVisible(value);
            Invalidate();
            SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Onda"), DefaultValue(false), Description("Her satırın başında onay kutusu.")]
    public bool CheckBoxes { get => _checkBoxes; set { _checkBoxes = value; Invalidate(); } }

    [Category("Onda"), DefaultValue(32)]
    public int RowHeight { get => _rowH; set { _rowH = Math.Max(20, value); ClampScroll(); Invalidate(); } }

    [Category("Onda"), DefaultValue(20), Description("Her düzeyin sağa girinti miktarı (px).")]
    public int Indent { get => _indent; set { _indent = Math.Max(8, value); Invalidate(); } }

    /// <summary>Aramada sonuç çıkmazsa gösterilen metin.</summary>
    [Category("Onda"), DefaultValue("Eşleşen kayıt yok")]
    public string EmptyText { get => _emptyText ?? OndaStrings.Current.NoMatches; set => _emptyText = value; }
    string? _emptyText;

    /// <summary>Arama metni. Türkçe harf duyarsız; eşleşen düğümler ve ataları görünür, eşleşen kısım vurgulanır.</summary>
    [Category("Onda"), DefaultValue("")]
    public string FilterText
    {
        get => _filter;
        set
        {
            value ??= "";
            if (value == _filter) return;
            _filter = value;
            _words = OndaText.Words(value);
            _dirty = true;
            _targetY = _scrollY = 0;
            if (_update == 0) { ClampScroll(); Invalidate(); }
        }
    }

    bool Filtering => _words.Length > 0;

    // ---------------- Dış API ----------------

    public void BeginUpdate() => _update++;

    public void EndUpdate()
    {
        if (_update > 0) _update--;
        if (_update == 0) { ClampScroll(); Invalidate(); }
    }

    public void ExpandAll() => SetAllExpanded(true);

    public void CollapseAll()
    {
        SetAllExpanded(false);
        if (_selected != null && _selected.Parent != null)
        {
            var root = _selected;
            while (root.Parent != null) root = root.Parent;
            SelectedNode = root;
        }
    }

    void SetAllExpanded(bool v)
    {
        BeginUpdate();
        try { foreach (var n in AllNodes()) if (n.Children.Count > 0) n.Expanded = v; }
        finally { EndUpdate(); }
    }

    /// <summary>Ağacın bütün düğümleri (derinlik öncelikli).</summary>
    public IEnumerable<OndaTreeNode> AllNodes()
    {
        foreach (var n in Nodes)
        {
            yield return n;
            foreach (var d in n.Descendants()) yield return d;
        }
    }

    /// <summary>Koşulu sağlayan ilk düğüm; yoksa null.</summary>
    public OndaTreeNode? Find(Func<OndaTreeNode, bool> predicate) => AllNodes().FirstOrDefault(predicate);

    /// <summary>İşaretli bütün düğümler (yaprak ve ebeveyn).</summary>
    public IEnumerable<OndaTreeNode> CheckedNodes() => AllNodes().Where(n => n.Checked);

    /// <summary>Atalarını açıp düğümü görünür alana kaydırır (arama süzgeci o düğümü gizliyorsa görünmez kalır).</summary>
    public void EnsureVisible(OndaTreeNode node)
    {
        BeginUpdate();
        try { for (var p = node.Parent; p != null; p = p.Parent) p.Expanded = true; }
        finally { _update--; }
        _dirty = true;
        int i = IndexOf(node);
        if (i >= 0) ScrollIntoView(i, false);
        if (_update == 0) Invalidate();
    }

    // ---------------- Görünür satırlar ----------------

    /// <summary>Ekranda sıralanan düğümler (açık olanlar ve arama süzgecinden geçenler).</summary>
    internal IReadOnlyList<OndaTreeNode> VisibleNodes { get { Rebuild(); return _rows.Select(r => r.Node).ToList(); } }

    internal int RowCount { get { Rebuild(); return _rows.Count; } }

    int IndexOf(OndaTreeNode n)
    {
        Rebuild();
        for (int i = 0; i < _rows.Count; i++) if (ReferenceEquals(_rows[i].Node, n)) return i;
        return -1;
    }

    internal void NodesChanged()
    {
        _dirty = true;
        if (_update == 0) { ClampScroll(); Invalidate(); }
    }

    internal void OnExpandedChanged(OndaTreeNode n)
    {
        if (!n.Expanded && _selected != null && _selected.IsDescendantOf(n)) SelectedNode = n;
        NodesChanged();
    }

    internal void OnNodeChecked(OndaTreeNode n)
    {
        Invalidate();
        NodeChecked?.Invoke(this, new OndaTreeNodeEventArgs(n));
    }

    void Rebuild()
    {
        if (!_dirty) return;
        _dirty = false;
        _rows.Clear();
        _visibleSet = null;
        if (Filtering)
        {
            var set = new HashSet<OndaTreeNode>();
            foreach (var n in Nodes) MarkMatches(n, set);
            _visibleSet = set;
        }
        Walk(Nodes, 0);
    }

    bool MarkMatches(OndaTreeNode n, HashSet<OndaTreeNode> set)
    {
        bool any = OndaText.MatchesAll(_words, new[] { n.Text });
        foreach (var c in n.Children) if (MarkMatches(c, set)) any = true;
        if (any) set.Add(n);
        return any;
    }

    void Walk(IEnumerable<OndaTreeNode> nodes, int depth)
    {
        foreach (var n in nodes)
        {
            if (_visibleSet != null && !_visibleSet.Contains(n)) continue;
            _rows.Add((n, depth));
            if (HasVisibleChildren(n) && (_visibleSet != null || n.Expanded)) Walk(n.Children, depth + 1);
        }
    }

    bool HasVisibleChildren(OndaTreeNode n) =>
        _visibleSet == null ? n.Children.Count > 0 : n.Children.Any(_visibleSet.Contains);

    bool IsOpen(OndaTreeNode n) => HasVisibleChildren(n) && (_visibleSet != null || n.Expanded);

    // ---------------- Klavye mantığı (testlenebilir) ----------------

    /// <summary>Bir tuşu işler; işlendiyse true. Ok tuşları, Home/End, PageUp/Down, Boşluk, Enter.</summary>
    internal bool HandleKey(Keys key)
    {
        Rebuild();
        if (_rows.Count == 0) return false;
        int cur = _selected == null ? -1 : IndexOf(_selected);
        int page = Math.Max(1, DataHeight / _rowH - 1);

        switch (key)
        {
            case Keys.Down: GoTo(cur < 0 ? 0 : cur + 1); return true;
            case Keys.Up: GoTo(cur < 0 ? 0 : cur - 1); return true;
            case Keys.Home: GoTo(0); return true;
            case Keys.End: GoTo(_rows.Count - 1); return true;
            case Keys.PageDown: GoTo(cur < 0 ? 0 : cur + page); return true;
            case Keys.PageUp: GoTo(cur < 0 ? 0 : cur - page); return true;
            case Keys.Right:
                if (cur < 0) { GoTo(0); return true; }
                {
                    var n = _rows[cur].Node;
                    if (!HasVisibleChildren(n)) return true;
                    if (!IsOpen(n)) n.Expanded = true;
                    else GoTo(cur + 1);
                    return true;
                }
            case Keys.Left:
                if (cur < 0) { GoTo(0); return true; }
                {
                    var n = _rows[cur].Node;
                    if (_visibleSet == null && n.Expanded && n.Children.Count > 0) n.Expanded = false;
                    else if (n.Parent != null) SelectedNode = n.Parent;
                    return true;
                }
            case Keys.Space:
                if (!_checkBoxes || cur < 0) return false;
                ToggleCheck(_rows[cur].Node);
                return true;
            case Keys.Return:
                if (cur < 0) return false;
                NodeActivated?.Invoke(this, new OndaTreeNodeEventArgs(_rows[cur].Node));
                return true;
        }
        return false;
    }

    void GoTo(int index)
    {
        if (_rows.Count == 0) return;
        index = Math.Clamp(index, 0, _rows.Count - 1);
        var n = _rows[index].Node;
        if (!ReferenceEquals(_selected, n))
        {
            _selected = n;
            SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
        }
        ScrollIntoView(index, true);
        Invalidate();
    }

    static void ToggleCheck(OndaTreeNode n) => n.Checked = n.CheckState != OndaCheckState.Checked;

    protected override bool IsInputKey(Keys k) =>
        (k & ~Keys.Shift) is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Return
        || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Control && !e.Alt && HandleKey(e.KeyCode)) e.Handled = e.SuppressKeyPress = true;
        base.OnKeyDown(e);
    }

    // ---------------- Kaydırma ----------------

    int DataHeight => Height;
    float ContentH => _rows.Count * _rowH + Pad;
    float MaxScrollY => Math.Max(0, ContentH - DataHeight);
    bool VBar { get { Rebuild(); return MaxScrollY > 0; } }
    int ViewW => Width - (VBar ? ScrollW : 0);

    void ClampScroll()
    {
        Rebuild();
        _targetY = Math.Clamp(_targetY, 0, MaxScrollY);
        _scrollY = Math.Clamp(_scrollY, 0, MaxScrollY);
    }

    void ScrollTo(float y, bool smooth)
    {
        Rebuild();
        _targetY = Math.Clamp(y, 0, MaxScrollY);
        if (!smooth || !IsHandleCreated) _scrollY = _targetY; else Animate();
        Invalidate();
    }

    void ScrollIntoView(int row, bool smooth)
    {
        float top = row * _rowH, bottom = top + _rowH + Pad;
        if (top < _targetY) ScrollTo(top, smooth);
        else if (bottom > _targetY + DataHeight) ScrollTo(bottom - DataHeight, smooth);
    }

    protected override bool OnAnimate()
    {
        if (Math.Abs(_scrollY - _targetY) < 0.5f) { _scrollY = _targetY; return false; }
        _scrollY += (_targetY - _scrollY) * 0.3f;
        return true;
    }

    Rectangle Thumb()
    {
        int track = DataHeight - 8;
        int th = Math.Max(30, (int)(track * (DataHeight / ContentH)));
        int ty = 4 + (MaxScrollY <= 0 ? 0 : (int)((track - th) * (_scrollY / MaxScrollY)));
        return new Rectangle(Width - ScrollW - 1, ty, ScrollW - 2, th);
    }

    // ---------------- Satır yerleşimi ----------------

    (Rectangle Arrow, Rectangle Check, Rectangle Icon, int TextX) Parts(OndaTreeNode n, int depth, int y)
    {
        int x = Pad + depth * _indent;
        var arrow = new Rectangle(x, y, ArrowW, _rowH);
        x += ArrowW;
        var check = Rectangle.Empty;
        if (_checkBoxes) { check = new Rectangle(x, y, CheckW, _rowH); x += CheckW; }
        var icon = Rectangle.Empty;
        if (n.Icon.Length > 0) { icon = new Rectangle(x, y, IconW, _rowH); x += IconW; }
        return (arrow, check, icon, x + 2);
    }

    int RowAt(int y)
    {
        Rebuild();
        int i = (int)((y + _scrollY) / _rowH);
        return i >= 0 && i < _rows.Count ? i : -1;
    }

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragBar)
        {
            int track = DataHeight - 8 - Thumb().Height;
            if (track > 0) ScrollTo(_dragStartScroll + (e.Y - _dragStart) * MaxScrollY / track, false);
            return;
        }
        bool ob = VBar && e.X >= Width - ScrollW - 4;
        int h = ob ? -1 : RowAt(e.Y);
        if (ob != _overBar || h != _hoverRow) { _overBar = ob; _hoverRow = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverRow = -1; _overBar = false; base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (VBar && e.X >= Width - ScrollW - 4)
        {
            var th = Thumb();
            if (th.Contains(new Point(th.X, e.Y))) { _dragBar = true; _dragStart = e.Y; _dragStartScroll = _scrollY; }
            else ScrollTo(_targetY + (e.Y < th.Y ? -DataHeight : DataHeight), true);
            return;
        }
        int i = RowAt(e.Y);
        if (i < 0) return;
        var (n, depth) = _rows[i];
        var p = Parts(n, depth, 0);
        if (HasVisibleChildren(n) && p.Arrow.Contains(e.X, p.Arrow.Y + 1) && _visibleSet == null) { n.Expanded = !n.Expanded; return; }
        if (_checkBoxes && p.Check.Contains(e.X, p.Check.Y + 1)) { ToggleCheck(n); SelectedNode = n; return; }
        SelectedNode = n;
    }

    protected override void OnMouseUp(MouseEventArgs e) { _dragBar = false; base.OnMouseUp(e); }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left || (VBar && e.X >= Width - ScrollW - 4)) return;
        int i = RowAt(e.Y);
        if (i < 0) return;
        var n = _rows[i].Node;
        var p = Parts(n, _rows[i].Depth, 0);
        if (_checkBoxes && p.Check.Contains(e.X, p.Check.Y + 1)) return;
        if (_visibleSet == null && n.Children.Count > 0) n.Expanded = !n.Expanded;
        NodeActivated?.Invoke(this, new OndaTreeNodeEventArgs(n));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!VBar) return;
        ScrollTo(_targetY - e.Delta / 120f * _rowH * 3, true);
    }

    protected override void OnResize(EventArgs e) { ClampScroll(); base.OnResize(e); }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        Rebuild();
        int w = ViewW;

        if (_rows.Count == 0)
        {
            if (Filtering) Gfx.Text(g, EmptyText, OndaTheme.Font, new Rectangle(0, 0, Width, 64), c.TextMuted, Gfx.Center);
            return;
        }

        var state = g.Save();
        g.SetClip(new Rectangle(0, 0, w, Height));
        int first = Math.Max(0, (int)(_scrollY / _rowH));
        int y = first * _rowH - (int)_scrollY;

        for (int i = first; i < _rows.Count && y < Height; i++, y += _rowH)
        {
            var (n, depth) = _rows[i];
            var rr = new Rectangle(0, y, w, _rowH);
            bool sel = ReferenceEquals(n, _selected);

            if (sel)
            {
                using (var b = new SolidBrush(ColorX.Alpha(c.Primary, Focused ? 38 : 24))) g.FillRectangle(b, rr);
                using (var bar = new SolidBrush(c.Primary)) g.FillRectangle(bar, 0, y, 3, _rowH);
            }
            else if (i == _hoverRow)
                using (var b = new SolidBrush(ColorX.Alpha(c.Text, 12))) g.FillRectangle(b, rr);

            var p = Parts(n, depth, y);
            if (HasVisibleChildren(n)) PaintArrow(g, c, p.Arrow, IsOpen(n), sel || i == _hoverRow);
            if (_checkBoxes) PaintCheck(g, c, p.Check, n.CheckState);
            if (n.Icon.Length > 0)
                Gfx.Text(g, n.Icon, OndaTheme.IconFontSmall, p.Icon, sel ? c.Primary : c.TextMuted, Gfx.Center);

            int right = w - 10;
            if (n.Badge.Length > 0)
            {
                int bw = Gfx.Measure(n.Badge, OndaTheme.FontSmall).Width + 14;
                var br = new RectangleF(right - bw, y + (_rowH - 18) / 2f, bw, 18);
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 28), br, 9);
                Gfx.Text(g, n.Badge, OndaTheme.FontSmall, Rectangle.Round(br), c.Primary, Gfx.Center);
                right -= bw + 8;
            }

            var tr = new Rectangle(p.TextX, y, Math.Max(0, right - p.TextX), _rowH);
            var font = sel ? OndaTheme.FontSemibold : OndaTheme.Font;
            if (Filtering) PaintHighlights(g, c, n.Text, font, tr);
            Gfx.Text(g, n.Text, font, tr, c.Text);
        }
        g.Restore(state);

        if (VBar)
        {
            var th = Thumb();
            var r = _overBar || _dragBar ? th : new Rectangle(th.X + 2, th.Y, th.Width - 3, th.Height);
            Gfx.FillRound(g, ColorX.Alpha(c.Text, _overBar || _dragBar ? 120 : IsHover ? 70 : 40), r, r.Width / 2f);
        }
    }

    void PaintHighlights(Graphics g, OndaPalette c, string text, Font font, Rectangle tr)
    {
        // TextRenderer sondaki boşluğu ölçmez; her ölçüme sabit bir karakter ekleyip onu çıkarıyoruz
        int dot = Gfx.Measure(".", font).Width;
        int Width_(string s) => s.Length == 0 ? 0 : Gfx.Measure(s + ".", font).Width - dot;
        foreach (var (start, len) in OndaText.Highlights(text, _words))
        {
            int x1 = tr.X + Width_(text[..start]);
            int x2 = tr.X + Width_(text[..(start + len)]);
            x2 = Math.Min(x2, tr.Right);
            if (x2 <= x1) continue;
            Gfx.FillRound(g, ColorX.Alpha(c.Warning, 90), new RectangleF(x1 - 1, tr.Y + (tr.Height - 20) / 2f, x2 - x1 + 2, 20), 4);
        }
    }

    static void PaintArrow(Graphics g, OndaPalette c, Rectangle r, bool open, bool strong)
    {
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        using var pen = new Pen(strong ? c.Text : c.TextMuted, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (open) g.DrawLines(pen, new[] { new PointF(cx - 3.5f, cy - 1.5f), new PointF(cx, cy + 2f), new PointF(cx + 3.5f, cy - 1.5f) });
        else g.DrawLines(pen, new[] { new PointF(cx - 1.5f, cy - 3.5f), new PointF(cx + 2f, cy), new PointF(cx - 1.5f, cy + 3.5f) });
    }

    static void PaintCheck(Graphics g, OndaPalette c, Rectangle cell, OndaCheckState s)
    {
        var box = new RectangleF(cell.X + 2, cell.Y + (cell.Height - 16) / 2f, 16, 16);
        if (s == OndaCheckState.Unchecked)
        {
            Gfx.FillRound(g, c.Surface, box, 4);
            Gfx.DrawRound(g, ColorX.Blend(c.Border, c.TextMuted, 0.5f), box, 4, 1.5f);
            return;
        }
        Gfx.FillRound(g, c.Primary, box, 4);
        using var pen = new Pen(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (s == OndaCheckState.Checked)
            g.DrawLines(pen, new[] { new PointF(box.X + 4f, box.Y + 8.3f), new PointF(box.X + 7f, box.Y + 11.3f), new PointF(box.X + 12f, box.Y + 5f) });
        else
            g.DrawLine(pen, box.X + 4, box.Y + 8, box.X + 12, box.Y + 8);
    }
}
