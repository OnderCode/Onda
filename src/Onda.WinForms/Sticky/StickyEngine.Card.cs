namespace Onda;

// Kartın ne zaman açılıp kapanacağı: fareyle üstüne gelme, alana girme, kısayollar.
internal sealed partial class StickyEngine
{
    const int HoverMs = 350, LeaveMs = 300, TickMs = 60;

    System.Windows.Forms.Timer? _timer;
    StickyCard? _card;
    StickySpot? _hover;
    int _hoverAt, _insideAt;
    bool _byFocus;
    IntPtr _lastFocus, _lastActive;
    StickySpot? _quiet; // kart buradan kapatıldı: odak geri gelince yeniden açılmasın

    internal StickyCard? Card => _card is { IsDisposed: false } ? _card : null;

    void StartTimer()
    {
        if (_timer == null)
        {
            _timer = new System.Windows.Forms.Timer { Interval = TickMs };
            _timer.Tick += (_, _) => Tick();
        }
        _timer.Start();
    }

    internal void Tick()
    {
        if (!Enabled) return;
        if (_loading is { IsCompleted: true }) FinishLoad();
        if (_hover != null)
        {
            if (_hover.ScreenBounds() is not { } r || !r.Contains(Mouse()) || Active() == null) _hover = null;
            else if (unchecked(Ticks() - _hoverAt) >= HoverMs) { var s = _hover; _hover = null; ShowPassive(s, false); }
        }
        WatchCard();
        if (_loading == null && _hover == null && Card is not { Active: false }) _timer?.Stop();
    }

    void WatchCard()
    {
        if (Card is not { Active: false } card) return;
        if (card.Spot.ScreenBounds() is not { } at || Active() == null) { CloseCard(); return; }
        card.Place(at);
        var mouse = Mouse();
        // karttan alana geçerken aradaki boşluk da kartın sayılır
        if (card.Bounds.Contains(mouse) || at.Contains(mouse) || Rectangle.Union(Rectangle.Intersect(Rectangle.Inflate(card.Bounds, 12, 0), at), card.Bounds).Contains(mouse))
            _insideAt = Ticks();
        bool keep = _byFocus && card.Spot.Same(SpotOf(Focused(), out _));
        if (!keep && unchecked(Ticks() - _insideAt) >= LeaveMs) CloseCard();
    }

    void ShowPassive(StickySpot spot, bool byFocus)
    {
        if (Card is { } old)
        {
            if (old.Active) return; // not yazılıyor
            if (old.Spot.Same(spot)) { _byFocus |= byFocus; return; }
        }
        if (NotesAt(spot).Count == 0 || spot.ScreenBounds() == null) return;
        OndaTooltip.Hide();
        Open(spot, active: false, edit: false);
        _byFocus = byFocus;
        _insideAt = Ticks();
        StartTimer();
    }

    void Open(StickySpot spot, bool active, bool edit)
    {
        CloseCard();
        _hover = null;
        var card = _card = new StickyCard(this, spot, active, edit);
        card.Open();
    }

    internal void CloseCard()
    {
        var card = _card;
        _card = null;
        card?.Dispose();
    }

    /// <summary>Kart kendisi kapanıyor: odak aynı alana döner, kart bir daha açılmaz.</summary>
    internal void CardClosing(StickyCard card)
    {
        if (card.Active) { _quiet = card.Spot; _lastFocus = IntPtr.Zero; }
        if (_card == card) _card = null;
    }

    // ---------------- Kullanıcının istekleri ----------------

    /// <summary>İmlecin bulunduğu alanın notunu açar; not yoksa yenisini yazdırır.</summary>
    public bool Edit() => Edit(Focused());

    public bool Edit(Control? at)
    {
        Need();
        if (Card is { Active: true } open) { open.Activate(); return true; }
        var spot = SpotOf(at, out bool unsaved);
        if (spot?.ScreenBounds() == null)
        {
            OndaToast.Info(unsaved ? OndaStrings.Current.StickyUnsaved : OndaStrings.Current.StickyNothing);
            return false;
        }
        Open(spot!, active: true, edit: NotesAt(spot!).Count == 0);
        return true;
    }

    /// <summary>Penceredeki sonraki nota gider; kapalı sekmedeyse sekmeyi açar.</summary>
    public bool Next()
    {
        Need();
        if (Card is { Active: true } open) { open.Activate(); return true; }
        var form = Active() ?? Focused()?.FindForm();
        var spots = form == null ? new List<StickySpot>() : SpotsIn(form);
        if (spots.Count == 0) { OndaToast.Info(OndaStrings.Current.StickyNone); return false; }
        var now = Card?.Spot ?? SpotOf(Focused(), out _);
        var to = spots[(spots.FindIndex(s => s.Same(now)) + 1) % spots.Count];
        CloseCard();
        FieldAccess.ShowParents(to.Host);
        FieldAccess.ScrollIntoView(to.Host);
        if (to.Host is OndaGrid g) g.GoToCell(o => ReferenceEquals(o, to.Item), to.Field);
        else if (to.Host is OndaInputBase input) input.FocusInput();
        else to.Host.Focus();
        _quiet = null;
        ShowPassive(to, true);
        return true;
    }

    // ---------------- İletiler ----------------

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (m.Msg == 0x200) { if (_book.Count > 0) MouseMoved(Control.FromChildHandle(m.HWnd)); return false; }
        if (m.Msg is not (0x100 or 0x104)) return false;
        var key = (Keys)(int)(long)m.WParam;
        if (key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu) return false;
        var mods = Modifiers();
        bool edit = (key | mods) == Shortcut, next = (key | mods) == NextShortcut;
        if (edit || next)
        {
            if (Card is { Active: true } c && c.Contains(Control.FromChildHandle(m.HWnd))) return true;
            if (((long)m.LParam & 0x40000000) == 0) { if (edit) Edit(Control.FromChildHandle(m.HWnd)); else Next(); }
            return true;
        }
        if (_byFocus && Card is { Active: false }) CloseCard(); // yazmaya başladı: not yoldan çekilir
        return false;
    }

    internal void MouseMoved(Control? c)
    {
        if (c == null || Card is { Active: true }) return;
        StickySpot? spot = null;
        for (Control? p = c; p != null && spot == null; p = p.Parent)
            if (p is OndaGrid g)
            {
                if (c == g && g.CellAt(g.PointToClient(Mouse())) is var (item, col) && g.DataArea.Contains(g.PointToClient(Mouse()))) spot = CellSpot(g, item, col, out _);
                break;
            }
        if (spot == null && TrailEngine.FieldOf(c) is { } field && HasNotes(field)) spot = FieldSpot(field, out _);
        if (spot == null || spot.ScreenBounds()?.Contains(Mouse()) != true || NotesAt(spot).Count == 0) { _hover = null; return; }
        if (spot.Same(_hover) || spot.Same(Card?.Spot)) return;
        (_hover, _hoverAt) = (spot, Ticks());
        StartTimer();
    }

    void OnIdle(object? sender, EventArgs e) => Idle();

    /// <summary>İletiler bitti: odak ya da öndeki pencere değişti mi.</summary>
    internal void Idle()
    {
        if (!Enabled) return;
        var focus = Focused();
        var h = focus is { IsHandleCreated: true } ? focus.Handle : IntPtr.Zero;
        if (h != _lastFocus) { _lastFocus = h; FocusMoved(focus); }
        var active = Active();
        var a = active is { IsHandleCreated: true } and not StickyCard ? active.Handle : IntPtr.Zero;
        if (a == _lastActive || a == IntPtr.Zero) return;
        _lastActive = a;
        if (unchecked(Ticks() - _loadedAt) is < 0 or >= StaleMs) Reload();
    }

    void FocusMoved(Control? focus)
    {
        if (focus == null || focus.FindForm() is StickyCard) return;
        var quiet = _quiet;
        _quiet = null;
        if (!ShowOnFocus || _book.Count == 0 || TrailEngine.FieldOf(focus) is not { } field || !HasNotes(field)) return;
        if (FieldSpot(field, out _) is { } spot && !spot.Same(quiet)) ShowPassive(spot, true);
    }
}
