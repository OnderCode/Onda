using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Düğme/olay bilgisi: ilgili ağaç düğümü.</summary>
public sealed class OndaTreeNodeEventArgs(OndaTreeNode node) : EventArgs
{
    public OndaTreeNode Node { get; } = node;
}

/// <summary>Bırakma konumu: hedef düğümün öncesi/sonrası (kardeş olarak) ya da içi (çocuk olarak).</summary>
public enum OndaTreeDropPosition { Before, After, Inside }

/// <summary>Düğüm sürüklenirken hedef/konum her değişince: <see cref="CancelEventArgs.Cancel"/> true yapılırsa oraya bırakılamaz.</summary>
public sealed class OndaTreeNodeDragEventArgs : CancelEventArgs
{
    public OndaTreeNodeDragEventArgs(OndaTreeNode node, OndaTreeNode target, OndaTreeDropPosition position) { Node = node; Target = target; Position = position; }
    public OndaTreeNode Node { get; }
    public OndaTreeNode Target { get; }
    public OndaTreeDropPosition Position { get; }
}

/// <summary>Düğüm taşındıktan sonra: eski/yeni ebeveyn (null = kök) ve indeksler.</summary>
public sealed class OndaTreeNodeDropEventArgs : EventArgs
{
    public OndaTreeNodeDropEventArgs(OndaTreeNode node, OndaTreeNode target, OndaTreeDropPosition position, OndaTreeNode? oldParent, int oldIndex, OndaTreeNode? newParent, int newIndex)
    { Node = node; Target = target; Position = position; OldParent = oldParent; OldIndex = oldIndex; NewParent = newParent; NewIndex = newIndex; }
    public OndaTreeNode Node { get; }
    public OndaTreeNode Target { get; }
    public OndaTreeDropPosition Position { get; }
    public OndaTreeNode? OldParent { get; }
    public int OldIndex { get; }
    public OndaTreeNode? NewParent { get; }
    public int NewIndex { get; }
}

/// <summary>Onay kutusunun üç durumu (ebeveynde çocukların bir kısmı işaretliyse ara durum).</summary>
public enum OndaCheckState
{
    /// <summary>İşaretli değil.</summary>
    Unchecked,
    /// <summary>İşaretli.</summary>
    Checked,
    /// <summary>Alt düğümlerin bir kısmı işaretli.</summary>
    Indeterminate,
}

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

    /// <summary>Üst düğüm; kök düğümlerde null.</summary>
    public OndaTreeNode? Parent { get; internal set; }

    /// <summary>Alt düğümler.</summary>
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

    /// <summary>true (varsayılan): düğüm sürüklenebilir (ağaçta <see cref="OndaTreeView.AllowNodeDrag"/> açıksa).</summary>
    public bool AllowDrag { get; set; } = true;

    /// <summary>true (varsayılan): düğümün içine ve (ebeveyni olarak) çocuklarının arasına düğüm bırakılabilir.</summary>
    public bool AllowDrop { get; set; } = true;

    internal void RefreshFromChildren()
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
[System.Drawing.ToolboxBitmap(typeof(OndaTreeView))]
public class OndaTreeView : OndaControl, IOndaAccessible
{
    int ScrollW => Dpi(10);
    int Pad => Dpi(8);
    int ArrowW => Dpi(20);
    int CheckW => Dpi(24);
    int IconW => Dpi(26);
    // Satır yüksekliği ve girinti mantıksal tutulur, kullanırken ölçeklenir
    int _rowH => Dpi(_rowHL);
    int _indent => Dpi(_indentL);

    readonly List<(OndaTreeNode Node, int Depth)> _rows = new();
    HashSet<OndaTreeNode>? _visibleSet;
    string[] _words = Array.Empty<string>();
    string _filter = "";
    bool _dirty = true, _checkBoxes;
    int _update, _hoverRow = -1, _rowHL = 32, _indentL = 20;
    float _scrollY, _targetY, _dragStartScroll;
    int _dragStart;
    bool _dragBar, _overBar;
    OndaTreeNode? _selected;

    /// <summary>Seçili düğüm değişince.</summary>
    public event EventHandler? SelectedNodeChanged;
    /// <summary>Çift tık ya da Enter.</summary>
    public event EventHandler<OndaTreeNodeEventArgs>? NodeActivated;
    /// <summary>Bir düğümün işareti değişti (ebeveyne atamada yalnız o ebeveyn için).</summary>
    public event EventHandler<OndaTreeNodeEventArgs>? NodeChecked;

    /// <summary>Düğümler fareyle (ve Ctrl+↑/↓/←/→ ile) sürüklenip yeniden düzenlenebilir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowNodeDrag { get => _allowDrag; set { _allowDrag = value; if (!value) DragEnd(false); } }
    bool _allowDrag;

    /// <summary>Sürükleme sırasında hedef/konum her değişince (iptal edilebilir: Cancel = oraya bırakılamaz).</summary>
    public event EventHandler<OndaTreeNodeDragEventArgs>? NodeDragging;
    /// <summary>Düğüm yeni yerine taşındıktan sonra.</summary>
    public event EventHandler<OndaTreeNodeDropEventArgs>? NodeDropped;

    public OndaTreeView()
    {
        Nodes = new OndaTreeNodeCollection(null, this);
        Size = new Size(Dpi(280), Dpi(320));
        TabStop = true;
    }

    // ---------------- Özellikler ----------------

    /// <summary>Kök düğümler.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public OndaTreeNodeCollection Nodes { get; }

    /// <summary>Seçili düğüm; atanınca görünür alana kaydırılır ve <see cref="SelectedNodeChanged"/> tetiklenir.</summary>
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
            NotifySelection();
        }
    }

    /// <summary>Her satırın başında onay kutusu gösterir.</summary>
    [Category("Onda"), DefaultValue(false), Description("Her satırın başında onay kutusu.")]
    public bool CheckBoxes { get => _checkBoxes; set { _checkBoxes = value; Invalidate(); } }

    /// <summary>Satır yüksekliği (mantıksal px, en az 20).</summary>
    [Category("Onda"), DefaultValue(32)]
    public int RowHeight { get => _rowHL; set { _rowHL = Math.Max(20, value); ClampScroll(); Invalidate(); } }

    /// <summary>Her düzeyin sağa girinti miktarı (mantıksal px, en az 8).</summary>
    [Category("Onda"), DefaultValue(20), Description("Her düzeyin sağa girinti miktarı (px).")]
    public int Indent { get => _indentL; set { _indentL = Math.Max(8, value); Invalidate(); } }

    /// <summary>Aramada sonuç çıkmazsa gösterilen metin.</summary>
    [Category("Onda")]
    public string EmptyText { get => _emptyText ?? OndaStrings.Current.NoMatches; set => _emptyText = value; }
    bool ShouldSerializeEmptyText() => _emptyText != null;   // varsayılan dil metni koda yazılmasın
    void ResetEmptyText() => _emptyText = null;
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

    /// <summary>Toplu değişiklik başlar; <see cref="EndUpdate"/> çağrılana kadar yeniden hesaplama ve çizim ertelenir.</summary>
    public void BeginUpdate() => _update++;

    /// <summary><see cref="BeginUpdate"/> ile başlayan toplu değişikliği bitirir ve görünümü yeniler.</summary>
    public void EndUpdate()
    {
        if (_update > 0) _update--;
        if (_update == 0) { ClampScroll(); Invalidate(); }
    }

    /// <summary>Alt düğümü olan bütün düğümleri açar.</summary>
    public void ExpandAll() => SetAllExpanded(true);

    /// <summary>Bütün düğümleri kapatır; seçili düğüm gizlenirse seçim kök düğüme taşınır.</summary>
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
        index = MathX.Clamp(index, 0, _rows.Count - 1);
        var n = _rows[index].Node;
        if (!ReferenceEquals(_selected, n))
        {
            _selected = n;
            SelectedNodeChanged?.Invoke(this, EventArgs.Empty);
            NotifySelection();
        }
        ScrollIntoView(index, true);
        Invalidate();
    }

    static void ToggleCheck(OndaTreeNode n) => n.Checked = n.CheckState != OndaCheckState.Checked;

    void NotifySelection()
    {
        if (_selected == null) return;
        int i = IndexOf(_selected);
        if (i < 0) return;
        A11yNotify(AccessibleEvents.SelectionAdd, i);
        A11yNotify(AccessibleEvents.Focus, i);
    }

    protected override bool IsInputKey(Keys k) =>
        (k & ~Keys.Shift) is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Return
        || (_allowDrag && (k & ~Keys.Control) is Keys.Up or Keys.Down or Keys.Left or Keys.Right)
        || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Control && !e.Alt && HandleKey(e.KeyCode)) e.Handled = e.SuppressKeyPress = true;
        else if (e.Control && !e.Alt && !e.Shift && HandleMoveKey(e.KeyCode)) e.Handled = e.SuppressKeyPress = true;
        base.OnKeyDown(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && _nd != null) { DragEnd(false); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        DragEnd(false);
        base.OnLostFocus(e);
    }

    // ---------------- Sürükle-bırak: hedef/taşıma mantığı (UI'dan bağımsız, testlenebilir) ----------------

    /// <summary>Taşıma planı: nereye, hangi ebeveyn/indeks (taşınan çıkarıldıktan sonraki), geçerli mi.</summary>
    internal struct DropPlan
    {
        public bool Valid, NoOp, Line;
        public OndaTreeNode? Target;
        public OndaTreeDropPosition Position;
        public OndaTreeNode? Parent; // null = kök
        public int Index;            // çıkarma sonrası nihai indeks
        public int Boundary;         // "araya" çizgisinin altındaki ilk görünür satır
        public int LineDepth;        // çizginin girinti düzeyi
    }

    /// <summary>Satırın üst çeyreği Before, alt çeyreği After, ortası Inside.</summary>
    internal static OndaTreeDropPosition ZoneFor(int yInRow, int rowH)
    {
        if (yInRow < rowH / 4) return OndaTreeDropPosition.Before;
        if (yInRow >= rowH - rowH / 4) return OndaTreeDropPosition.After;
        return OndaTreeDropPosition.Inside;
    }

    OndaTreeNodeCollection CollectionOf(OndaTreeNode? parent) => parent == null ? Nodes : parent.Children;

    /// <summary>
    /// node'u target'a göre pos konumuna bırakma planı. Kendi alt ağacına bırakılamaz; AllowDrop kapalı ebeveyne bırakılamaz.
    /// smartAfter: açık ve çocuklu düğümün altı = ilk çocuk olarak (fare sürüklemesi); klavyede false (düz kardeş sonrası).
    /// </summary>
    internal DropPlan PlanDrop(OndaTreeNode node, OndaTreeNode target, OndaTreeDropPosition pos, bool smartAfter)
    {
        var plan = new DropPlan { Target = target, Position = pos, Boundary = -1 };
        if (ReferenceEquals(node, target) || target.IsDescendantOf(node) || target.Tree != this || node.Tree != this) return plan;
        OndaTreeNode? parent;
        int index;
        int ti = IndexOf(target);
        if (pos == OndaTreeDropPosition.Inside) { parent = target; index = target.Children.Count; }
        else if (pos == OndaTreeDropPosition.After && smartAfter && HasVisibleChildren(target) && IsOpen(target))
        { parent = target; index = 0; plan.Line = true; plan.Boundary = ti + 1; }
        else
        {
            parent = target.Parent;
            index = CollectionOf(parent).IndexOf(target) + (pos == OndaTreeDropPosition.After ? 1 : 0);
            plan.Line = true;
            plan.Boundary = pos == OndaTreeDropPosition.Before ? ti : ti + 1;
        }
        if (parent != null && !parent.AllowDrop) return plan;
        int old = ReferenceEquals(node.Parent, parent) ? CollectionOf(parent).IndexOf(node) : -1;
        if (old >= 0 && old < index) index--;
        plan.Valid = true;
        plan.Parent = parent;
        plan.Index = index;
        plan.NoOp = old >= 0 && old == index;
        plan.LineDepth = parent == null ? 0 : parent.Depth + 1;
        return plan;
    }

    /// <summary>Planı uygular: düğüm gerçekten taşınır (Parent/Children), seçili kalır ve görünür kaydırılır; NodeDropped tetiklenir.</summary>
    bool Commit(OndaTreeNode node, DropPlan plan)
    {
        if (!plan.Valid || plan.NoOp || plan.Target == null) return false;
        var oldParent = node.Parent;
        var oldColl = CollectionOf(oldParent);
        int oldIndex = oldColl.IndexOf(node);
        BeginUpdate();
        try
        {
            oldColl.RemoveAt(oldIndex);
            CollectionOf(plan.Parent).Insert(plan.Index, node);
            oldParent?.RefreshFromChildren();
            plan.Parent?.RefreshFromChildren();
            if (plan.Parent != null) plan.Parent.Expanded = true;
        }
        finally { EndUpdate(); }
        SelectedNode = node;
        EnsureVisible(node);
        NodeDropped?.Invoke(this, new OndaTreeNodeDropEventArgs(node, plan.Target, plan.Position, oldParent, oldIndex, plan.Parent, plan.Index));
        return true;
    }

    /// <summary>Programlı "bırak": plan + NodeDragging (iptal edilebilir) + taşıma + NodeDropped. Taşındıysa true.</summary>
    internal bool TryMove(OndaTreeNode node, OndaTreeNode target, OndaTreeDropPosition pos, bool smartAfter = false)
    {
        if (!node.AllowDrag) return false;
        var plan = PlanDrop(node, target, pos, smartAfter);
        if (!plan.Valid) return false;
        var ea = new OndaTreeNodeDragEventArgs(node, target, pos);
        NodeDragging?.Invoke(this, ea);
        return !ea.Cancel && Commit(node, plan);
    }

    /// <summary>Ctrl+↑/↓: kardeşler arasında taşı; Ctrl+←: bir üst seviyeye çık; Ctrl+→: önceki kardeşin içine gir.</summary>
    internal bool HandleMoveKey(Keys key)
    {
        if (!_allowDrag || _selected == null || _nd != null) return false;
        if (key is not (Keys.Up or Keys.Down or Keys.Left or Keys.Right)) return false;
        var n = _selected;
        var sibs = CollectionOf(n.Parent);
        int i = sibs.IndexOf(n);
        switch (key)
        {
            case Keys.Up: if (i > 0) TryMove(n, sibs[i - 1], OndaTreeDropPosition.Before); break;
            case Keys.Down: if (i >= 0 && i < sibs.Count - 1) TryMove(n, sibs[i + 1], OndaTreeDropPosition.After); break;
            case Keys.Left: if (n.Parent != null) TryMove(n, n.Parent, OndaTreeDropPosition.After); break;
            case Keys.Right: if (i > 0) TryMove(n, sibs[i - 1], OndaTreeDropPosition.Inside); break;
        }
        return true;
    }

    // ---------------- Sürükle-bırak: fare ve görünüm ----------------

    sealed class NodeDrag
    {
        public OndaTreeNode Node = null!;
        public Point Mouse;
        public float GrabX, GrabY;
        public Bitmap? Ghost;
        public Size Size;
        public RectangleF Body;
        public int StartTick;
        public DropPlan Plan;
        public bool Has, Allowed;
        public int TargetRow = -1;
        public int Mode; // 0 yok, 1 içine, 2 araya, 3 yasak
        public OndaTreeNode? LastTarget; public OndaTreeDropPosition LastPos;
        public OndaTreeNode? HoverNode; public int HoverStart;
    }

    NodeDrag? _nd;
    OndaTreeNode? _pressNode;
    Point _pressPt;
    int _gapRow = -1, _gapPrev = -1;
    float _gapT, _gapPrevT;
    OndaTreeNode? _settleNode;
    Bitmap? _settleBmp;
    PointF _settleFrom;
    float _settleLift;
    int _settleStart;
    Size _settleSize;
    RectangleF _settleBody;
    const int SettleMs = 170;

    internal bool IsDragging => _nd != null;
    internal DropPlan CurrentPlan => _nd?.Plan ?? default;
    internal bool CurrentAllowed => _nd?.Allowed ?? false;
    internal int DragMode => _nd?.Mode ?? 0;

    int GapPx => Dpi(8);

    int RowShift(int i)
    {
        float s = 0;
        if (_gapRow >= 0 && i >= _gapRow) s += Animator.EaseOut(_gapT) * GapPx;
        if (_gapPrev >= 0 && i >= _gapPrev) s += Animator.EaseOut(_gapPrevT) * GapPx;
        return (int)Math.Round(s);
    }

    void SetGap(int boundary)
    {
        if (boundary == _gapRow) return;
        _gapPrev = _gapRow; _gapPrevT = _gapT;
        _gapRow = boundary; _gapT = 0;
    }

    void Kick()
    {
        if (IsHandleCreated) { Animate(); return; }
        _gapT = _gapRow >= 0 ? 1 : 0; _gapPrev = -1; _gapPrevT = 0;
        if (_settleNode != null) EndSettle();
    }

    float DragLift(NodeDrag d) => Animator.EaseOut((Environment.TickCount - d.StartTick) / 150f);

    int GhostLeftFor(OndaTreeNode n, int depth)
    {
        var p = Parts(n, depth, 0);
        return n.Icon.Length > 0 ? p.Icon.X - Dpi(8) : p.TextX - Dpi(12);
    }

    void EndSettle()
    {
        _settleBmp?.Dispose();
        _settleBmp = null;
        _settleNode = null;
        Invalidate();
    }

    /// <summary>Düğümü sürüklemeye başlar (fare eşiği aşılınca). İzin yoksa false.</summary>
    internal bool DragBegin(OndaTreeNode node, Point mouse)
    {
        if (!_allowDrag || !node.AllowDrag || node.Tree != this || _nd != null) return false;
        EndSettle();
        int row = IndexOf(node);
        if (row < 0) return false;
        var c = C;
        bool icon = node.Icon.Length > 0;
        int tw = Math.Min(Dpi(240), Gfx.Measure(node.Text, OndaTheme.FontSemibold).Width + Dpi(2));
        int w = Dpi(12) + (icon ? IconW : 0) + tw + Dpi(16), h = _rowH;
        var body = new RectangleF(0, Dpi(3), w, h - Dpi(6));
        float rad = Dpi((float)OndaTheme.Radius);
        var bmp = OndaDragGhost.Make(w, h, DeviceDpi, g =>
        {
            Gfx.FillRound(g, ColorX.Blend(c.Surface, c.Primary, 0.12f), body, rad);
            Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 130), body, rad, Dpi(1f));
            int x = Dpi(8);
            if (icon) { OndaDragGhost.Text(g, node.Icon, OndaTheme.IconFontSmall, new Rectangle(x, 0, IconW, h), c.Primary, Gfx.Center); x += IconW + Dpi(4); }
            else x = Dpi(12);
            OndaDragGhost.Text(g, node.Text, OndaTheme.FontSemibold, new Rectangle(x, 0, tw, h), c.Text, Gfx.Left);
        });
        int left = GhostLeftFor(node, _rows[row].Depth);
        _nd = new NodeDrag
        {
            Node = node, Mouse = mouse, Ghost = bmp, Size = new Size(w, h), Body = body, StartTick = Environment.TickCount,
            GrabX = MathX.Clamp(mouse.X - left, Dpi(8), Math.Max(Dpi(8), w - Dpi(8))),
            GrabY = MathX.Clamp(mouse.Y - (row * _rowH - _scrollY), 0, h),
        };
        _hoverRow = -1;
        UpdateDrag();
        Kick();
        return true;
    }

    internal void DragMove(Point mouse)
    {
        if (_nd == null) return;
        _nd.Mouse = mouse;
        UpdateDrag();
        if (mouse.Y < Dpi(28) || mouse.Y > Height - Dpi(28)) Kick();
    }

    void UpdateDrag()
    {
        var d = _nd;
        if (d == null) return;
        if (d.Node.Tree != this) { DragEnd(false); return; }
        Rebuild();
        d.Has = false; d.Allowed = false; d.Mode = 0; d.TargetRow = -1; d.Plan = default;
        if (_rows.Count > 0)
        {
            float yc = d.Mouse.Y + _scrollY;
            int r = (int)Math.Floor(yc / _rowH);
            int row; OndaTreeDropPosition pos;
            if (r < 0) { row = 0; pos = OndaTreeDropPosition.Before; }
            else if (r >= _rows.Count) { row = _rows.Count - 1; pos = OndaTreeDropPosition.After; }
            else { row = r; pos = ZoneFor((int)(yc - r * _rowH), _rowH); }
            var target = _rows[row].Node;
            if (!ReferenceEquals(target, d.Node))
            {
                d.Has = true; d.TargetRow = row;
                var plan = PlanDrop(d.Node, target, pos, true);
                d.Plan = plan;
                if (plan.Valid)
                {
                    if (!ReferenceEquals(d.LastTarget, target) || d.LastPos != pos)
                    {
                        d.LastTarget = target; d.LastPos = pos;
                        var ea = new OndaTreeNodeDragEventArgs(d.Node, target, pos);
                        NodeDragging?.Invoke(this, ea);
                        d.Allowed = !ea.Cancel;
                        _lastVerdict = d.Allowed;
                    }
                    else d.Allowed = _lastVerdict;
                }
                else { d.LastTarget = null; }
                d.Mode = !d.Allowed ? 3 : plan.Line ? 2 : 1;
                if (d.Allowed && plan.Position == OndaTreeDropPosition.Inside && target.Children.Count > 0 && !target.Expanded && !Filtering)
                {
                    if (!ReferenceEquals(d.HoverNode, target)) { d.HoverNode = target; d.HoverStart = Environment.TickCount; }
                }
                else d.HoverNode = null;
            }
            else d.HoverNode = null;
        }
        SetGap(d.Mode == 2 ? d.Plan.Boundary : -1);
        var cur = d.Has && !d.Allowed ? Cursors.No : Cursors.Default;
        if (!ReferenceEquals(Cursor, cur)) Cursor = cur;
        Invalidate();
    }
    bool _lastVerdict;

    /// <summary>Animasyon karesi: açılmayı bekleme, kenarda otomatik kaydırma. Sürüyorsa true.</summary>
    bool DragTick()
    {
        var d = _nd;
        if (d == null) return false;
        bool more = DragLift(d) < 1f;
        if (d.HoverNode != null)
        {
            more = true;
            if (Environment.TickCount - d.HoverStart >= 600)
            {
                var h = d.HoverNode;
                d.HoverNode = null;
                h.Expanded = true;
                UpdateDrag();
                if (_nd == null) return false;
            }
        }
        int zone = Dpi(28), max = Dpi(16), v = 0;
        if (d.Mouse.Y < zone) v = -(int)Math.Ceiling((zone - Math.Max(0, d.Mouse.Y)) / (float)zone * max);
        else if (d.Mouse.Y > Height - zone) v = (int)Math.Ceiling(Math.Min(zone, d.Mouse.Y - (Height - zone)) / (float)zone * max);
        if (v != 0)
        {
            float before = _scrollY;
            _targetY = _scrollY = MathX.Clamp(_scrollY + v, 0, MaxScrollY);
            if (_scrollY != before) { UpdateDrag(); more = true; }
        }
        return more;
    }

    /// <summary>Sürüklemeyi bitirir: commit true ise bırakılan yere taşır; false ise (Esc) hayalet geri kayar.</summary>
    internal void DragEnd(bool commit)
    {
        var d = _nd;
        _pressNode = null;
        if (d == null) return;
        _nd = null;
        Cursor = Cursors.Default;
        _gapPrev = _gapRow; _gapPrevT = _gapT; _gapRow = -1; _gapT = 0;
        _settleBmp?.Dispose();
        _settleBmp = d.Ghost;
        _settleNode = d.Node;
        _settleSize = d.Size; _settleBody = d.Body;
        _settleFrom = new PointF(d.Mouse.X - d.GrabX, d.Mouse.Y - d.GrabY);
        _settleLift = DragLift(d);
        _settleStart = Environment.TickCount;
        if (commit && d.Has && d.Allowed) Commit(d.Node, d.Plan);
        Kick();
        Invalidate();
    }

    void ResetDrag()
    {
        _nd?.Ghost?.Dispose();
        _nd = null;
        _pressNode = null;
        EndSettle();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ResetDrag();
        base.Dispose(disposing);
    }

    void PaintDragOverlay(Graphics g, int w)
    {
        var c = C;
        float k = DpiScale, rad = Dpi((float)OndaTheme.Radius);
        var d = _nd;
        if (d != null && d.Mode == 2)
        {
            float gap = Animator.EaseOut(_gapT) * GapPx;
            float y = d.Plan.Boundary * _rowH - _scrollY + gap / 2f;
            float x0 = Pad + d.Plan.LineDepth * _indent + Dpi(6);
            using (var pen = new Pen(c.Primary, Dpi(2f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                g.DrawLine(pen, x0 + Dpi(4), y, w - Dpi(8), y);
            var ring = new RectangleF(x0 - Dpi(4), y - Dpi(4), Dpi(8), Dpi(8));
            using (var b = new SolidBrush(c.Surface)) g.FillEllipse(b, ring);
            using (var pen = new Pen(c.Primary, Dpi(2f))) g.DrawEllipse(pen, ring);
        }
        if (d != null && d.Ghost != null)
        {
            float lift = DragLift(d);
            OndaDragGhost.Draw(g, d.Ghost, new PointF(d.Mouse.X - d.GrabX, d.Mouse.Y - d.GrabY), d.Body, rad, 1f + 0.03f * lift, lift, k);
        }
        else if (_settleNode != null && _settleBmp != null)
        {
            int row = IndexOf(_settleNode);
            if (row < 0) return;
            float t = Animator.EaseOut((Environment.TickCount - _settleStart) / (float)SettleMs);
            var to = new PointF(GhostLeftFor(_settleNode, _rows[row].Depth), row * _rowH - _scrollY + RowShift(row));
            var tl = new PointF(_settleFrom.X + (to.X - _settleFrom.X) * t, _settleFrom.Y + (to.Y - _settleFrom.Y) * t);
            float lift = Math.Max(0.1f, _settleLift * (1f - t));
            OndaDragGhost.Draw(g, _settleBmp, tl, _settleBody, rad, 1f + 0.03f * lift, lift, k);
        }
    }

    // ---------------- Kaydırma ----------------

    int DataHeight => Height;
    float ContentH => _rows.Count * _rowH + Pad;
    protected override void OnDpiScaleChanged() { ClampScroll(); }
    float MaxScrollY => Math.Max(0, ContentH - DataHeight);
    bool VBar { get { Rebuild(); return MaxScrollY > 0; } }
    int ViewW => Width - (VBar ? ScrollW : 0);

    void ClampScroll()
    {
        Rebuild();
        _targetY = MathX.Clamp(_targetY, 0, MaxScrollY);
        _scrollY = MathX.Clamp(_scrollY, 0, MaxScrollY);
    }

    void ScrollTo(float y, bool smooth)
    {
        Rebuild();
        _targetY = MathX.Clamp(y, 0, MaxScrollY);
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
        bool more = false;
        if (Math.Abs(_scrollY - _targetY) < 0.5f) _scrollY = _targetY;
        else { _scrollY += (_targetY - _scrollY) * 0.3f; more = true; }
        if (_nd != null && DragTick()) more = true;
        if (_gapRow >= 0 && _gapT < 1f) { _gapT = Animator.Approach(_gapT, 1f, 0.14f); more = true; }
        if (_gapPrev >= 0)
        {
            _gapPrevT = Animator.Approach(_gapPrevT, 0f, 0.14f);
            if (_gapPrevT <= 0f) _gapPrev = -1; else more = true;
        }
        if (_settleNode != null)
        {
            if (Environment.TickCount - _settleStart >= SettleMs) EndSettle(); else more = true;
        }
        return more;
    }

    Rectangle Thumb()
    {
        int track = DataHeight - Dpi(8);
        int th = Math.Max(Dpi(30), (int)(track * (DataHeight / ContentH)));
        int ty = Dpi(4) + (MaxScrollY <= 0 ? 0 : (int)((track - th) * (_scrollY / MaxScrollY)));
        return new Rectangle(Width - ScrollW - Dpi(1), ty, ScrollW - Dpi(2), th);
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
        return (arrow, check, icon, x + Dpi(2));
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
        if (_nd != null)
        {
            if ((e.Button & MouseButtons.Left) == 0) DragEnd(false); // fare bırakması kaçırıldı
            else { DragMove(e.Location); return; }
        }
        if (_pressNode != null && (e.Button & MouseButtons.Left) != 0 &&
            Math.Abs(e.X - _pressPt.X) + Math.Abs(e.Y - _pressPt.Y) >= Dpi(5))
        {
            var pn = _pressNode;
            _pressNode = null;
            if (DragBegin(pn, _pressPt)) { DragMove(e.Location); return; }
        }
        if (_dragBar)
        {
            int track = DataHeight - Dpi(8) - Thumb().Height;
            if (track > 0) ScrollTo(_dragStartScroll + (e.Y - _dragStart) * MaxScrollY / track, false);
            return;
        }
        bool ob = VBar && e.X >= Width - ScrollW - Dpi(4);
        int h = ob ? -1 : RowAt(e.Y);
        if (ob != _overBar || h != _hoverRow) { _overBar = ob; _hoverRow = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverRow = -1; _overBar = false; base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (VBar && e.X >= Width - ScrollW - Dpi(4))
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
        if (_allowDrag && n.AllowDrag) { _pressNode = n; _pressPt = e.Location; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragBar = false;
        base.OnMouseUp(e);
        if (_nd != null && e.Button == MouseButtons.Left) DragEnd(true);
        _pressNode = null;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left || (VBar && e.X >= Width - ScrollW - Dpi(4))) return;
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
            if (Filtering) Gfx.Text(g, EmptyText, OndaTheme.Font, new Rectangle(0, 0, Width, Dpi(64)), c.TextMuted, Gfx.Center);
            return;
        }

        var state = g.Save();
        g.SetClip(new Rectangle(0, 0, w, Height));
        int first = Math.Max(0, (int)(_scrollY / _rowH));
        int y0 = first * _rowH - (int)_scrollY;
        var nd = _nd;
        float krad = Dpi((float)OndaTheme.Radius);

        for (int i = first; i < _rows.Count && y0 < Height; i++, y0 += _rowH)
        {
            int y = y0 + RowShift(i);
            var (n, depth) = _rows[i];
            var rr = new Rectangle(0, y, w, _rowH);
            bool sel = ReferenceEquals(n, _selected);
            bool src = (nd != null && ReferenceEquals(n, nd.Node)) || ReferenceEquals(n, _settleNode);
            int tmode = nd != null && i == nd.TargetRow ? nd.Mode : 0;
            var inner = new RectangleF(Dpi(4), y + 1, w - Dpi(8), _rowH - 2);
            if (tmode == 1)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 34), inner, krad);
                Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 170), inner, krad, Dpi(1.5f));
            }
            else if (tmode == 3)
            {
                Gfx.FillRound(g, ColorX.Alpha(c.Danger, 28), inner, krad);
                Gfx.DrawRound(g, ColorX.Alpha(c.Danger, 170), inner, krad, Dpi(1.5f));
            }
            if (src) OndaDragGhost.Placeholder(g, inner, krad, c.Primary, DpiScale);
            var tcol = src ? ColorX.Blend(c.Surface, c.Text, 0.35f) : c.Text;

            if (sel)
            {
                using (var b = new SolidBrush(ColorX.Alpha(c.Primary, Focused ? 38 : 24))) g.FillRectangle(b, rr);
                using (var bar = new SolidBrush(c.Primary)) g.FillRectangle(bar, 0, y, Dpi(3), _rowH);
            }
            else if (i == _hoverRow)
                using (var b = new SolidBrush(ColorX.Alpha(c.Text, 12))) g.FillRectangle(b, rr);

            var p = Parts(n, depth, y);
            if (HasVisibleChildren(n)) PaintArrow(g, c, p.Arrow, IsOpen(n), sel || i == _hoverRow);
            if (_checkBoxes) PaintCheck(g, c, p.Check, n.CheckState);
            if (n.Icon.Length > 0)
                Gfx.Text(g, n.Icon, OndaTheme.IconFontSmall, p.Icon, tmode == 1 || (sel && !src) ? c.Primary : src ? tcol : tmode == 3 ? c.Danger : c.TextMuted, Gfx.Center);

            int right = w - Dpi(10);
            if (n.Badge.Length > 0)
            {
                int bw = Gfx.Measure(n.Badge, OndaTheme.FontSmall).Width + Dpi(14);
                var br = new RectangleF(right - bw, y + (_rowH - Dpi(18)) / 2f, bw, Dpi(18));
                Gfx.FillRound(g, ColorX.Alpha(c.Primary, 28), br, Dpi(9f));
                Gfx.Text(g, n.Badge, OndaTheme.FontSmall, Rectangle.Round(br), c.Primary, Gfx.Center);
                right -= bw + Dpi(8);
            }

            var tr = new Rectangle(p.TextX, y, Math.Max(0, right - p.TextX), _rowH);
            var font = sel ? OndaTheme.FontSemibold : OndaTheme.Font;
            if (Filtering) PaintHighlights(g, c, n.Text, font, tr);
            Gfx.Text(g, n.Text, font, tr, tcol);
        }
        g.Restore(state);
        PaintDragOverlay(g, w);

        if (VBar)
        {
            var th = Thumb();
            var r = _overBar || _dragBar ? th : new Rectangle(th.X + Dpi(2), th.Y, th.Width - Dpi(3), th.Height);
            Gfx.FillRound(g, ColorX.Alpha(c.Text, _overBar || _dragBar ? 120 : IsHover ? 70 : 40), r, r.Width / 2f);
        }
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 150), new RectangleF(0, 0, Width, Height), 0, Dpi(1.5f));
    }

    void PaintHighlights(Graphics g, OndaPalette c, string text, Font font, Rectangle tr)
    {
        // TextRenderer sondaki boşluğu ölçmez; her ölçüme sabit bir karakter ekleyip onu çıkarıyoruz
        int dot = Gfx.Measure(".", font).Width;
        int Width_(string s) => s.Length == 0 ? 0 : Gfx.Measure(s + ".", font).Width - dot;
        foreach (var (start, len) in OndaText.Highlights(text, _words))
        {
            int x1 = tr.X + Width_(text.Substring(0, start));
            int x2 = tr.X + Width_(text.Substring(0, start + len));
            x2 = Math.Min(x2, tr.Right);
            if (x2 <= x1) continue;
            Gfx.FillRound(g, ColorX.Alpha(c.Warning, 90), new RectangleF(x1 - Dpi(1), tr.Y + (tr.Height - Dpi(20)) / 2f, x2 - x1 + Dpi(2), Dpi(20)), Dpi(4f));
        }
    }

    void PaintArrow(Graphics g, OndaPalette c, Rectangle r, bool open, bool strong)
    {
        float k = DpiScale;
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        using var pen = new Pen(strong ? c.Text : c.TextMuted, 1.7f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (open) g.DrawLines(pen, new[] { new PointF(cx - 3.5f * k, cy - 1.5f * k), new PointF(cx, cy + 2f * k), new PointF(cx + 3.5f * k, cy - 1.5f * k) });
        else g.DrawLines(pen, new[] { new PointF(cx - 1.5f * k, cy - 3.5f * k), new PointF(cx + 2f * k, cy), new PointF(cx - 1.5f * k, cy + 3.5f * k) });
    }

    void PaintCheck(Graphics g, OndaPalette c, Rectangle cell, OndaCheckState s)
    {
        float k = DpiScale;
        var box = new RectangleF(cell.X + Dpi(2), cell.Y + (cell.Height - Dpi(16)) / 2f, Dpi(16), Dpi(16));
        if (s == OndaCheckState.Unchecked)
        {
            Gfx.FillRound(g, c.Surface, box, Dpi(4f));
            Gfx.DrawRound(g, ColorX.Blend(c.Border, c.TextMuted, 0.5f), box, Dpi(4f), Dpi(1.5f));
            return;
        }
        Gfx.FillRound(g, c.Primary, box, Dpi(4f));
        using var pen = new Pen(Color.White, Dpi(2f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (s == OndaCheckState.Checked)
            g.DrawLines(pen, new[] { new PointF(box.X + 4f * k, box.Y + 8.3f * k), new PointF(box.X + 7f * k, box.Y + 11.3f * k), new PointF(box.X + 12f * k, box.Y + 5f * k) });
        else
            g.DrawLine(pen, box.X + 4 * k, box.Y + 8 * k, box.X + 12 * k, box.Y + 8 * k);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Outline;
    string IOndaAccessible.A11yName => OndaStrings.Current.A11yTree;
    string? IOndaAccessible.A11yValue => _selected?.Text;
    int IOndaAccessible.A11yChildCount { get { Rebuild(); return _rows.Count; } }

    OndaA11yChild IOndaAccessible.A11yChild(int i)
    {
        Rebuild();
        var (n, depth) = _rows[i];
        var st = AccessibleStates.Selectable | AccessibleStates.Focusable;
        if (ReferenceEquals(n, _selected)) st |= AccessibleStates.Selected | AccessibleStates.Focused;
        bool parent = HasVisibleChildren(n);
        if (parent) st |= IsOpen(n) ? AccessibleStates.Expanded : AccessibleStates.Collapsed;
        if (_checkBoxes)
            st |= n.CheckState switch { OndaCheckState.Checked => AccessibleStates.Checked, OndaCheckState.Indeterminate => AccessibleStates.Mixed, _ => AccessibleStates.None };
        string name = n.Badge.Length > 0 ? n.Text + ", " + n.Badge : n.Text;
        var rect = new Rectangle(0, (int)(i * _rowH - _scrollY), ViewW, _rowH);
        // MSAA: Outline öğesinin Value'su düzeyidir (1 tabanlı)
        string action = parent && _visibleSet == null ? (n.Expanded ? OndaStrings.Current.ActionCollapse : OndaStrings.Current.ActionExpand) : OndaStrings.Current.ActionSelect;
        return new(name, AccessibleRole.OutlineItem, st, rect, (depth + 1).ToString(), action);
    }

    void IOndaAccessible.A11yChildAction(int i)
    {
        Rebuild();
        if (i < 0 || i >= _rows.Count) return;
        var n = _rows[i].Node;
        if (HasVisibleChildren(n) && _visibleSet == null) n.Expanded = !n.Expanded;
        else SelectedNode = n;
    }
}
