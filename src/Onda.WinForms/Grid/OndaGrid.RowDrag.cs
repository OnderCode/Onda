using System.Collections;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>SatÄ±r sÃ¼rÃ¼kleyerek yeniden sÄ±ralama bilgisi (indeksler, gÃ¶rÃ¼nen/veri sÄ±rasÄ±; sÄ±ralama-filtre kapalÄ±yken ikisi aynÄ±dÄ±r).</summary>
public sealed class OndaRowMoveEventArgs(object item, int oldIndex, int newIndex) : EventArgs
{
    /// <summary>TaÅŸÄ±nan kayÄ±t.</summary>
    public object Item { get; } = item;
    /// <summary>TaÅŸÄ±madan Ã¶nceki sÄ±ra (0 tabanlÄ±).</summary>
    public int OldIndex { get; } = oldIndex;
    /// <summary>TaÅŸÄ±madan sonraki sÄ±ra (0 tabanlÄ±).</summary>
    public int NewIndex { get; } = newIndex;
    /// <summary>RowsReordering iÃ§inde true yapÄ±lÄ±rsa taÅŸÄ±ma yapÄ±lmaz.</summary>
    public bool Cancel { get; set; }
}

// SatÄ±r sÃ¼rÃ¼kleyerek sÄ±ralama (Trello hissi): 5 px eÅŸik, kalkan hayalet, FLIP ile boÅŸluk aÃ§an komÅŸular,
// hedefte kesikli yer tutucu, bÄ±rakÄ±nca yerine oturma, Esc ile geri dÃ¶nÃ¼ÅŸ, kenarda otomatik kaydÄ±rma, Alt+â†‘/â†“.
public partial class OndaGrid
{
    bool _allowRowReorder;
    string? _blockedText;

    // sÃ¼rÃ¼kleme durumu
    object? _rdItem;
    bool _rdArmed, _rdActive, _rdSettling, _rdCommitOnSettle;
    int _rdSrc, _rdTarget, _rdGrab, _rdMouseY;
    Point _rdDown;
    float _rdGhostY, _rdGhostTo, _rdLift;
    float[] _rdOff = Array.Empty<float>();

    /// <summary>SatÄ±rlar fareyle (tutamaÃ§ ya da satÄ±rÄ±n herhangi bir yeri) ve Alt+â†‘/â†“ ile yeniden sÄ±ralanabilir. SÄ±ralama, filtre, arama ve gruplama aÃ§Ä±kken devre dÄ±ÅŸÄ±dÄ±r.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowRowReorder
    {
        get => _allowRowReorder;
        set
        {
            if (_allowRowReorder == value) return;
            RowDragEnd(false, false);
            _allowRowReorder = value;
            ClampScroll();
            Invalidate();
        }
    }

    /// <summary>TaÅŸÄ±ma sÄ±rasÄ±yla iptal edilebilir: kayÄ±t yerinden oynamadan Ã¶nce.</summary>
    public event EventHandler<OndaRowMoveEventArgs>? RowsReordering;

    /// <summary>KayÄ±t yeni yerine taÅŸÄ±ndÄ±ktan sonra. List/BindingList kaynakta Ã¶ÄŸe taÅŸÄ±nmÄ±ÅŸtÄ±r; DataTable'a dokunulmaz (yalnÄ±z grid gÃ¶rÃ¼nÃ¼mÃ¼), kalÄ±cÄ± sÄ±rayÄ± bu olayda uygulayÄ±n.</summary>
    public event EventHandler<OndaRowMoveEventArgs>? RowsReordered;

    /// <summary>SÃ¼rÃ¼kleme engelliyken kullanÄ±cÄ±ya gÃ¶sterilecek neden; boÅŸsa varsayÄ±lan TÃ¼rkÃ§e metin.</summary>
    [Category("Onda"), DefaultValue("")]
    public string RowReorderBlockedText
    {
        get => _blockedText ?? "SÄ±ralama, filtre veya arama aÃ§Ä±kken satÄ±rlar yeniden sÄ±ralanamaz.";
        set => _blockedText = string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>AllowRowReorder aÃ§Ä±kken sÃ¼rÃ¼klemeyi engelleyen neden (sÄ±ralama/filtre/arama/gruplama); engel yoksa null.</summary>
    [Browsable(false)]
    public string? RowReorderBlockedReason
    {
        get
        {
            if (!_allowRowReorder) return null;
            bool filtered = _search.Length > 0 || Columns.Any(c => c.Visible && c.FilterText.Trim().Length > 0);
            return _sortCol != null || _groupCol != null || filtered || _view.Count != _all.Count ? RowReorderBlockedText : null;
        }
    }

    /// <summary>SÃ¼rÃ¼kleme ÅŸu an engelli mi (AllowRowReorder aÃ§Ä±k ama sÄ±ralama/filtre/arama etkin).</summary>
    [Browsable(false)] public bool RowReorderBlocked => RowReorderBlockedReason != null;

    internal bool CanReorderRows => _allowRowReorder && !IsLoading && _all.Count > 1 && RowReorderBlockedReason == null;
    internal bool RowDragActive => _rdActive;
    internal int RowDragSource => _rdSrc;
    internal int RowDragTarget => _rdTarget;
    internal int RowHandleW => _allowRowReorder ? Dpi(20) : 0;

    int RowDragOffset(int i) => i >= 0 && i < _rdOff.Length ? (int)Math.Round(_rdOff[i]) : 0;
    bool RowDragPainting => _rdActive || _rdOff.Length > 0;

    int ViewIndexOf(object item)
    {
        for (int i = 0; i < _view.Count; i++) if (ReferenceEquals(_view[i], item)) return i;
        return -1;
    }

    bool _rdHandleHot;

    // Fare hareketi sonunda: tutamaÃ§ Ã¼stÃ¼ndeyse vurgula ve imleci deÄŸiÅŸtir.
    void RowDragHover(Point p)
    {
        bool over = OverRowHandle(p);
        if (over != _rdHandleHot) { _rdHandleHot = over; Invalidate(); }
        if (over) Cursor = Cursors.SizeAll;
    }

    /// <summary>Ä°mleÃ§ satÄ±rÄ±n sol tutamaÃ§ alanÄ±nda mÄ±.</summary>
    bool OverRowHandle(Point p)
    {
        if (!CanReorderRows || FirstVisible is not { } first) return false;
        int row = RowAt(p.Y);
        if (row < 0 || _rows[row].Item == null) return false;
        int x = ColumnRect(first).X;
        return p.X >= x && p.X < x + RowHandleW;
    }

    // ---------------- TaÅŸÄ±ma (mantÄ±k) ----------------

    /// <summary>
    /// KaydÄ± oldIndex'ten newIndex'e taÅŸÄ±r (RowsReordering/RowsReordered olaylarÄ±yla). SÄ±ralama-filtre-arama aÃ§Ä±kken ya da olay iptal ederse false.
    /// AÃ§Ä±k ana-detaylar Ã¶nce kapanÄ±r.
    /// </summary>
    public bool MoveRow(int oldIndex, int newIndex)
    {
        if (!CanReorderRows || oldIndex == newIndex || oldIndex < 0 || newIndex < 0 || oldIndex >= _view.Count || newIndex >= _view.Count) return false;
        if (_details.Count > 0) ClearDetails(true);
        var item = _view[oldIndex];
        var args = new OndaRowMoveEventArgs(item, oldIndex, newIndex);
        RowsReordering?.Invoke(this, args);
        if (args.Cancel) return false;
        ApplyMove(item, oldIndex, newIndex, flip: true);
        return true;
    }

    // Veriyi gerÃ§ekten taÅŸÄ±r, olayÄ± verir. flip: kÄ±sa kayma animasyonu (fare bÄ±rakmasÄ±nda satÄ±rlar zaten yerinde).
    void ApplyMove(object item, int from, int to, bool flip)
    {
        RowDragEnd(false, false);
        if (_source is IList l && l is not ITypedList && l is not IListSource && !l.IsFixedSize && !l.IsReadOnly)
        {
            int a = l.Count == _all.Count && from < l.Count && ReferenceEquals(l[from], item) ? from : l.IndexOf(item);
            if (a >= 0)
            {
                l.RemoveAt(a);
                l.Insert(MathX.Clamp(to, 0, l.Count), item);
            }
            RefreshData();
        }
        else
        {
            // DataTable/dizi/salt okunur kaynak: kaynaÄŸa dokunulmaz, yalnÄ±z grid sÄ±rasÄ± deÄŸiÅŸir (sonraki RefreshData'ya kadar)
            var items = new List<object>(_all);
            items.RemoveAt(from);
            items.Insert(MathX.Clamp(to, 0, items.Count), item);
            _all = items;
            _data.SetSource(_all);
            ApplyView();
        }

        SelectedItem = item;
        if (flip) StartFlip(from, to);
        RowsReordered?.Invoke(this, new OndaRowMoveEventArgs(item, from, to));
        A11yNotify(AccessibleEvents.Reorder);
    }

    // TaÅŸÄ±ma sonrasÄ±: taÅŸÄ±nan satÄ±r eski yerinden, aradakiler bir satÄ±r geriden yumuÅŸakÃ§a yerine kayar.
    void StartFlip(int from, int to)
    {
        int n = _rows.Count;
        if (n == 0) return;
        _rdOff = new float[n];
        int lo = Math.Min(from, to), hi = Math.Max(from, to);
        for (int i = lo; i <= hi && i < n; i++)
            _rdOff[i] = i == to ? (from - to) * RowPx : (from < to ? RowPx : -RowPx);
        Animate();
    }

    // ---------------- Fare ----------------

    internal void RowDragArm(int row, Point p)
    {
        _rdArmed = false;
        if (!CanReorderRows || _editCol != null || _rdActive || row < 0 || row >= _rows.Count || _rows[row].Item is not { } item) return;
        _rdItem = item;
        _rdDown = p;
        _rdArmed = true;
    }

    /// <summary>Fare hareketi sÃ¼rÃ¼klemeyi baÅŸlatÄ±r/gÃ¼nceller; hareket sÃ¼rÃ¼kleme iÃ§inse true (baÅŸka iÅŸlem yapÄ±lmaz).</summary>
    bool RowDragMouseMove(MouseEventArgs e)
    {
        if (_rdSettling) return true;
        if (_rdActive) { RowDragUpdate(e.Y); return true; }
        if (!_rdArmed) return false;
        if (e.Button != MouseButtons.Left) { _rdArmed = false; return false; }
        if (Math.Abs(e.Y - _rdDown.Y) <= Dpi(5)) return true; // eÅŸiÄŸe kadar normal tÄ±klama gibi
        if (RowDragBegin(_rdDown.Y)) { RowDragUpdate(e.Y); return true; }
        _rdArmed = false;
        return false;
    }

    bool RowDragMouseUp(MouseEventArgs e)
    {
        _rdArmed = false;
        if (_rdSettling) return true;
        if (!_rdActive) return false;
        RowDragEnd(true, true);
        return true;
    }

    /// <summary>KayÄ±t sÃ¼rÃ¼klemeyi baÅŸlatÄ±r (mouseY: sÃ¼rÃ¼kleme baÅŸlangÄ±cÄ±ndaki fare y'si). Test iÃ§in internal.</summary>
    internal bool RowDragBegin(int mouseY)
    {
        if (!CanReorderRows || _rdItem == null) return false;
        EndFilterEdit();
        EndEdit();
        if (_details.Count > 0) ClearDetails(true); // aÃ§Ä±k detay sÃ¼rÃ¼klenen satÄ±rla birlikte kapanÄ±r
        int src = ViewIndexOf(_rdItem);
        if (src < 0) return false;
        _rdSrc = _rdTarget = src;
        float top = DataTop + src * RowPx - _scrollY;
        _rdGrab = MathX.Clamp((int)(mouseY - top), 0, RowPx);
        _rdMouseY = mouseY;
        _rdGhostY = top;
        _rdLift = 0;
        _rdOff = new float[_rows.Count];
        _rdActive = true; _rdSettling = false;
        _hoverRow = -1;
        SelectedIndex = src;
        if (IsHandleCreated) Capture = true;
        Cursor = Cursors.SizeNS;
        Animate();
        Invalidate();
        return true;
    }

    /// <summary>Fare y konumuna gÃ¶re hayaleti ve hedef sÄ±rayÄ± gÃ¼nceller.</summary>
    internal void RowDragUpdate(int mouseY)
    {
        if (!_rdActive || _rdSettling) return;
        _rdMouseY = mouseY;
        _rdGhostY = MathX.Clamp(mouseY - _rdGrab, DataTop - RowPx / 2, DataBottom - RowPx / 2);
        RowDragRetarget();
        Animate();
        Invalidate();
    }

    void RowDragRetarget()
    {
        float center = _rdGhostY + RowPx / 2f;
        int t = (int)Math.Floor((center - DataTop + _scrollY) / RowPx);
        _rdTarget = MathX.Clamp(t, 0, Math.Max(0, _rows.Count - 1));
    }

    /// <summary>
    /// SÃ¼rÃ¼klemeyi bitirir. commit=false iptaldir (Esc). animate=true ise hayalet yumuÅŸakÃ§a yerine/geri oturur,
    /// bitince iÅŸ tamamlanÄ±r; false ise hemen. Etkin sÃ¼rÃ¼kleme yoksa yalnÄ±z durumu temizler.
    /// </summary>
    internal void RowDragEnd(bool commit, bool animate)
    {
        _rdArmed = false;
        if (!_rdActive) { if (_rdOff.Length > 0 && !animate) { _rdOff = Array.Empty<float>(); Invalidate(); } return; }
        if (_rdSettling) { if (!animate) RowDragFinish(); return; }

        bool move = commit && _rdTarget != _rdSrc && _rdItem != null;
        var item = _rdItem;
        if (move)
        {
            // iptal edilebilir olay bÄ±rakma anÄ±nda: iptalse geri kayar
            var args = new OndaRowMoveEventArgs(item!, _rdSrc, _rdTarget);
            RowsReordering?.Invoke(this, args);
            if (args.Cancel) { move = false; }
        }
        if (!move) _rdTarget = _rdSrc;
        _rdCommitOnSettle = move;
        if (!animate) { RowDragFinish(); return; }
        _rdSettling = true;
        _rdGhostTo = DataTop + _rdTarget * RowPx - _scrollY;
        if (Capture) Capture = false;
        Animate();
        Invalidate();
    }

    void RowDragFinish()
    {
        bool move = _rdCommitOnSettle;
        var item = _rdItem;
        int from = _rdSrc, to = _rdTarget;
        _rdActive = _rdSettling = _rdCommitOnSettle = false;
        _rdOff = Array.Empty<float>();
        _rdItem = null;
        if (Capture) Capture = false;
        Cursor = Cursors.Default;
        Invalidate();
        if (move && item != null) ApplyMove(item, from, to, flip: false);
    }

    // ---------------- Animasyon ----------------

    float RdTargetOffset(int i)
    {
        if (!_rdActive) return 0;
        int s = _rdSrc, t = _rdTarget, slot = i;
        if (s < t && i > s && i <= t) slot = i - 1;
        else if (t < s && i >= t && i < s) slot = i + 1;
        return (slot - i) * RowPx;
    }

    // Kenara yaklaÅŸÄ±nca kaydÄ±r: uzaklÄ±ÄŸa gÃ¶re hÄ±zlanÄ±r.
    void RowDragAutoScroll()
    {
        int zone = Dpi(44), maxStep = Dpi(14);
        float d = 0;
        if (_rdMouseY < DataTop + zone) d = -(DataTop + zone - _rdMouseY) / (float)zone;
        else if (_rdMouseY > DataBottom - zone) d = (_rdMouseY - (DataBottom - zone)) / (float)zone;
        if (d == 0 || MaxScrollY <= 0) return;
        d = MathX.Clamp(d, -1.5f, 1.5f);
        _targetY = MathX.Clamp(_targetY + d * maxStep, 0, MaxScrollY);
        _scrollY = _targetY;
        RowDragRetarget();
    }

    /// <summary>Her karede: kayma ve hayalet animasyonunu ilerletir; sÃ¼rÃ¼yorsa true.</summary>
    bool RowDragStep()
    {
        if (!_rdActive && _rdOff.Length == 0) return false;
        bool more = false;
        if (_rdActive && !_rdSettling)
        {
            if (IsHandleCreated && (MouseButtons & MouseButtons.Left) == 0) { RowDragEnd(false, true); return true; } // fare dÄ±ÅŸarÄ±da bÄ±rakÄ±ldÄ±
            RowDragAutoScroll();
            if (_rdLift < 1f) { _rdLift = Math.Min(1f, _rdLift + 0.2f); }
            more = true;
        }
        bool offsetsDone = true;
        for (int i = 0; i < _rdOff.Length; i++)
        {
            float tgt = RdTargetOffset(i);
            if (Math.Abs(_rdOff[i] - tgt) > 0.5f) { _rdOff[i] += (tgt - _rdOff[i]) * 0.32f; offsetsDone = false; }
            else _rdOff[i] = tgt;
        }
        if (!offsetsDone) more = true;
        if (_rdActive && _rdSettling)
        {
            float diff = _rdGhostTo - _rdGhostY;
            bool ghostDone = Math.Abs(diff) <= 0.8f;
            if (!ghostDone) { _rdGhostY += diff * 0.36f; more = true; }
            else _rdGhostY = _rdGhostTo;
            if (ghostDone && offsetsDone) { RowDragFinish(); return false; }
        }
        else if (!_rdActive && offsetsDone) _rdOff = Array.Empty<float>();
        return more;
    }

    // ---------------- Klavye ----------------

    // Alt+â†‘/â†“: seÃ§ili satÄ±rÄ± bir sÄ±ra taÅŸÄ±r.
    bool RowDragKey(KeyEventArgs e)
    {
        if (!_allowRowReorder || !e.Alt || e.Control || e.Shift || (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down)) return false;
        if (SelectedItem is { } item)
        {
            int from = ViewIndexOf(item);
            int to = from + (e.KeyCode == Keys.Up ? -1 : 1);
            if (from >= 0 && to >= 0 && to < _view.Count) MoveRow(from, to);
        }
        e.SuppressKeyPress = true;
        return true;
    }

    // ---------------- Ã‡izim ----------------

    // SatÄ±rÄ±n sol tutamacÄ± (â ¿): fare Ã¼stÃ¼ndeyken, sÃ¼rÃ¼klenirken hayaletin Ã¼stÃ¼nde.
    void PaintRowHandle(Graphics g, OndaPalette c, int row, int y, int x, bool lifted)
    {
        if (!_allowRowReorder) return;
        bool show = lifted || (CanReorderRows && !_rdActive && row == _hoverRow);
        if (!show) return;
        bool hot = lifted || _rdHandleHot;
        var col = hot ? c.Primary : ColorX.Alpha(c.TextMuted, 190);
        float d = Dpi(2.4f), gap = Dpi(4.6f);
        float cx = x + RowHandleW / 2f, cy = y + RowPx / 2f;
        using var b = new SolidBrush(col);
        for (int r = -1; r <= 1; r++)
            for (int k = 0; k < 2; k++)
                g.FillEllipse(b, cx + (k - 0.5f) * gap - d / 2f, cy + r * gap - d / 2f, d, d);
    }

    // SÃ¼rÃ¼klerken: hedefteki kesikli yer tutucu ve fareyi izleyen, kalkmÄ±ÅŸ (gÃ¶lgeli) hayalet satÄ±r.
    void PaintRowDrag(Graphics g, OndaPalette c)
    {
        if (!_rdActive || _rdSrc >= _rows.Count) return;
        bool light = OndaTheme.Mode == OndaThemeMode.Light;
        var data = new Rectangle(0, DataTop, Width, DataHeight);
        var st = g.Save();
        g.IntersectClip(data);

        // yer tutucu (boÅŸluk): hedef sÄ±ranÄ±n yerinde
        float py = DataTop + _rdTarget * RowPx - _scrollY;
        var ph = new RectangleF(Dpi(6), py + Dpi(3), Width - Dpi(12) - (VBar ? ScrollW : 0), RowPx - Dpi(6));
        Gfx.FillRound(g, ColorX.Alpha(c.Primary, light ? 16 : 26), ph, Dpi(8f));
        using (var pen = new Pen(ColorX.Alpha(c.Primary, 150), Dpi(1.4f)) { DashStyle = DashStyle.Dash })
        using (var path = Gfx.Round(ph, Dpi(8f)))
            g.DrawPath(pen, path);

        // hayalet
        float lift = Animator.EaseOut(_rdLift);
        float gy = _rdGhostY;
        float w = Width - Dpi(4) * 2 - (VBar ? ScrollW : 0);
        var gr = new RectangleF(Dpi(4), gy - Dpi(2) * lift, w, RowPx + Dpi(4) * lift);
        for (int k = 5; k >= 1; k--) // derin gÃ¶lge
        {
            var sr = RectangleF.Inflate(gr, k * Dpi(1.6f) * lift, k * Dpi(1.2f) * lift);
            sr.Y += Dpi(4) * lift;
            Gfx.FillRound(g, ColorX.Alpha(Color.Black, (int)((light ? 9 : 24) * lift)), sr, Dpi(8f) + k);
        }
        using (var path = Gfx.Round(gr, Dpi(8f)))
        {
            using (var fill = new SolidBrush(ColorX.Blend(c.Surface, c.Primary, light ? 0.06f : 0.12f))) g.FillPath(fill, path);
            var inner = g.Save();
            g.IntersectClip(Rectangle.Round(gr));
            var cols = ColumnRects(0, RowPx).ToList();
            var (fn, fw) = Frozen();
            using var rowLine = new Pen(Color.Transparent);
            PaintItemRow(g, c, _rdSrc, (int)Math.Round(gy), _rows[_rdSrc].Item!, false, cols, fn, fw, rowLine, true);
            g.Restore(inner);
            using var border = new Pen(ColorX.Alpha(c.Primary, 190), Dpi(1.5f));
            g.DrawPath(border, path);
        }
        g.Restore(st);
    }
}
