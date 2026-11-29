namespace Onda;

// Çip sürükleme (kart taşıma hissi): eşik aşılınca çip kalkar, komşular kayarak boşluk açar,
// kaynakta kesikli yer tutucu kalır, bırakınca yerine oturur; Esc geri kaydırır.
public partial class OndaTagBox
{
    sealed class ChipDrag
    {
        public int Index, Drop, StartTick;
        public float GrabX, GrabY, X, Y;   // X,Y: hayaletin sol üstü (içerik koordinatı)
        public Bitmap? Ghost;
        public Rectangle InputRect;
    }

    ChipDrag? _drag;
    int _pressIdx = -1;
    Point _pressPt, _dragMouse;
    OndaTag? _settleTag;
    Bitmap? _settleBmp;
    PointF _settleFrom;
    float _settleLift;
    int _settleStart;
    const int SettleMs = 170;

    bool CanReorder => _allowReorder && !_readOnly && Enabled && _items.Count > 1;

    /// <summary>Sürükleme sürüyor mu (eşik aşıldı)?</summary>
    internal bool IsDragging => _drag != null;

    /// <summary>Sürüklenen çipin şu an bırakılacağı indeks.</summary>
    internal int DragDropIndex => _drag?.Drop ?? -1;

    /// <summary>
    /// Sürüklenen çipin merkezine göre yeni indeks: diğer çiplerden (özgün yerleşimde) kaçı merkezden "önce" gelir.
    /// Bir çip, satırı merkezin satırından yukarıdaysa ya da aynı satırda ve merkezi solundaysa önce sayılır. Saf hesap.
    /// </summary>
    internal static int DropIndexFor(Rectangle[] rects, int dragged, Point center, int gapY)
    {
        int n = 0, half = gapY / 2;
        for (int i = 0; i < rects.Length; i++)
        {
            if (i == dragged) continue;
            var r = rects[i];
            bool above = center.Y >= r.Bottom + half;
            bool sameRow = center.Y >= r.Top - half && center.Y < r.Bottom + half;
            if (above || (sameRow && r.X + r.Width / 2 < center.X)) n++;
        }
        return n;
    }

    /// <summary>Sürüklenen <paramref name="dragged"/> öğesi <paramref name="drop"/> sırasına konunca özgün indekslerin dizilişi.</summary>
    internal static int[] OrderFor(int count, int dragged, int drop)
    {
        var order = new List<int>(count);
        for (int i = 0; i < count; i++) if (i != dragged) order.Add(i);
        order.Insert(MathX.Clamp(drop, 0, order.Count), dragged);
        return order.ToArray();
    }

    float DragLift(ChipDrag d) => Animator.EaseOut((Environment.TickCount - d.StartTick) / 150f);

    /// <summary>Bekleyen basış, sürükleme, yerleşme ve vurguyu sıfırlar (yapı değişince).</summary>
    void ResetInteraction()
    {
        if (_drag != null) { _drag.Ghost?.Dispose(); _drag = null; }
        _pressIdx = -1;
        if (_settleTag != null) EndSettle();
    }

    void EndSettle()
    {
        _settleBmp?.Dispose();
        _settleBmp = null;
        if (_settleTag != null) _settleTag.Hidden = false;
        _settleTag = null;
        Invalidate();
    }

    void ClearTargets()
    {
        foreach (var t in _items) t.TargX = t.TargY = 0;
    }

    /// <summary>Sürüklemeyi başlatır (fare eşiği aştıktan sonra). İzin yoksa false.</summary>
    internal bool DragBegin(int index, Point mouse)
    {
        if (!CanReorder || index < 0 || index >= _items.Count || _drag != null) return false;
        EndSettle();
        var lay = GetLay(Width);
        var t = _items[index];
        var r = lay.Chips[index];
        _drag = new ChipDrag
        {
            Index = index, Drop = index, StartTick = Environment.TickCount,
            GrabX = mouse.X - (r.X + t.OffX), GrabY = mouse.Y + _scroll - (r.Y + t.OffY),
            X = r.X + t.OffX, Y = r.Y + t.OffY, InputRect = lay.Input,
        };
        _drag.Ghost = MakeChipBitmap(index);
        _hoverIdx = _hoverClose = -1;
        _hi = -1;
        OndaTooltip.Hide();
        _dragMouse = mouse;
        UpdateDrag(mouse);
        SetDragTargets();
        Kick();
        return true;
    }

    /// <summary>Fare konumu (denetim koordinatı) değişti.</summary>
    internal void DragMove(Point mouse)
    {
        if (_drag == null) return;
        _dragMouse = mouse;
        UpdateDrag(mouse);
        int zone = Dpi(22);
        if (mouse.Y < zone || mouse.Y > Height - zone) Kick();
    }

    void UpdateDrag(Point mouse)
    {
        var d = _drag;
        if (d == null) return;
        var lay = GetLay(Width);
        if (d.Index >= lay.Chips.Length) return;
        var r = lay.Chips[d.Index];
        d.X = MathX.Clamp(mouse.X - d.GrabX, 0, Math.Max(0, Width - r.Width));
        d.Y = MathX.Clamp(mouse.Y + _scroll - d.GrabY, 0, Math.Max(0, lay.ContentH - r.Height));
        var center = new Point((int)(d.X + r.Width / 2f), (int)(d.Y + r.Height / 2f));
        int drop = DropIndexFor(lay.Chips, d.Index, center, GapY);
        if (drop != d.Drop) { d.Drop = drop; SetDragTargets(); Kick(); }
        Invalidate();
    }

    /// <summary>Bırakılacak sıraya göre her çipin hedef sapmasını (ve yazı alanının yerini) hesaplar.</summary>
    void SetDragTargets()
    {
        var d = _drag;
        if (d == null) return;
        var lay = GetLay(Width);
        var order = OrderFor(_items.Count, d.Index, d.Drop);
        var widths = new int[order.Length];
        for (int k = 0; k < order.Length; k++) widths[k] = lay.W[order[k]];
        var f = Flow(widths, Width, PadX, PadY, ChipH, GapX, GapY, InputMin);
        for (int k = 0; k < order.Length; k++)
        {
            var t = _items[order[k]];
            var orig = lay.Chips[order[k]];
            t.TargX = f.Chips[k].X - orig.X;
            t.TargY = f.Chips[k].Y - orig.Y;
        }
        d.InputRect = f.Input;
        UpdateInput();
    }

    bool EdgeScroll()
    {
        var d = _drag;
        if (d == null) return false;
        int max = MaxScroll;
        if (max <= 0) return false;
        int zone = Dpi(22), cap = Dpi(14), v = 0;
        if (_dragMouse.Y < zone) v = -(int)Math.Ceiling((zone - Math.Max(0, _dragMouse.Y)) / (float)zone * cap);
        else if (_dragMouse.Y > Height - zone) v = (int)Math.Ceiling(Math.Min(zone, _dragMouse.Y - (Height - zone)) / (float)zone * cap);
        if (v == 0) return false;
        int before = _scroll;
        _scroll = MathX.Clamp(_scroll + v, 0, max);
        if (_scroll == before) return false;
        UpdateDrag(_dragMouse);
        UpdateInput();
        return true;
    }

    /// <summary>Sürüklemeyi bitirir: commit true ise bırakılan yere taşır, false ise (Esc) geri kayar.</summary>
    internal void DragEnd(bool commit)
    {
        var d = _drag;
        _pressIdx = -1;
        if (d == null) return;
        _drag = null;
        var tag = _items[d.Index];
        int to = commit ? d.Drop : d.Index;
        _settleBmp?.Dispose();
        _settleBmp = d.Ghost;
        _settleTag = tag;
        tag.Hidden = true;
        _settleFrom = new PointF(d.X, d.Y);
        _settleLift = DragLift(d);
        _settleStart = Environment.TickCount;
        if (to != d.Index) MoveCore(d.Index, to);
        else ClearTargets();
        Cursor = Cursors.Default;
        UpdateHeight();
        UpdateInput();
        Kick();
        Invalidate();
    }

    /// <summary>Çipi <paramref name="oldIndex"/>'ten <paramref name="newIndex"/>'e taşır; <see cref="TagsChanged"/> tetiklenir.</summary>
    public bool MoveTag(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= _items.Count) return false;
        newIndex = MathX.Clamp(newIndex, 0, _items.Count - 1);
        if (newIndex == oldIndex) return false;
        ResetInteraction();
        MoveCore(oldIndex, newIndex);
        UpdateInput();
        Kick();
        return true;
    }

    /// <summary>Listeyi değiştirir; çiplerin o anki görsel konumunu koruyup yeni yerleşime kaymasını sağlar (FLIP).</summary>
    void MoveCore(int from, int to)
    {
        var snap = FlipBegin(true);
        _items.Move(from, to);
        if (_hi == from) _hi = to;
        else if (from < to && _hi > from && _hi <= to) _hi--;
        else if (from > to && _hi >= to && _hi < from) _hi++;
        FlipEnd(snap);
        _hoverIdx = _hoverClose = -1;
        EnsureVisible(GetLay(Width).Chips[to]);
        TagsChanged?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.Reorder);
        Invalidate();
    }

    void PaintDragOverlay(Graphics g)
    {
        var d = _drag;
        float k = DpiScale, rad = ChipH / 2f;
        var lay = GetLay(Width);
        if (d != null && d.Ghost != null && d.Index < lay.Chips.Length)
        {
            var slot = RectOf(d.Index);
            OndaDragGhost.Placeholder(g, slot, rad, C.Primary, k);
            float lift = DragLift(d);
            var body = new RectangleF(0, 0, lay.Chips[d.Index].Width, ChipH);
            OndaDragGhost.Draw(g, d.Ghost, new PointF(d.X, d.Y - _scroll), body, rad, 1f + 0.06f * lift, lift, k);
        }
        else if (_settleTag != null && _settleBmp != null)
        {
            int idx = _items.IndexOf(_settleTag);
            if (idx < 0 || idx >= lay.Chips.Length) return;
            float t = Animator.EaseOut((Environment.TickCount - _settleStart) / (float)SettleMs);
            var to = RectOf(idx);
            float x = _settleFrom.X + (to.X - _settleFrom.X) * t;
            float y = (_settleFrom.Y - _scroll) + (to.Y - (_settleFrom.Y - _scroll)) * t;
            float lift = Math.Max(0.1f, _settleLift * (1f - t));
            var body = new RectangleF(0, 0, lay.Chips[idx].Width, ChipH);
            OndaDragGhost.Draw(g, _settleBmp, new PointF(x, y), body, rad, 1f + 0.06f * lift, lift, k);
        }
    }
}
