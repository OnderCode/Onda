using System.Windows.Forms.Automation;

namespace Onda;

// Kaşe menüsü ve kaşenin yerini seçme.
internal sealed partial class StampEngine
{
    /// <summary>Basılmayı bekleyen kaşe: fareyi ya da okları izler.</summary>
    internal sealed class Placing
    {
        public StampTarget Target = null!;
        public Control Root = null!;
        public string Name = "";
        public double X, Y;
        public Point Mouse;
        public View Ghost = null!;
    }

    Placing? _placing;
    OndaContextMenu? _menu;
    Control? _menuRoot;
    readonly List<Action> _quick = new(); // menüdeki kaşeler, 1-9 ile seçilir
    bool _eatUp;

    internal Placing? Pending => _placing;
    internal OndaContextMenu? Menu => _menu is { IsOpen: true } ? _menu : null;
    internal string LastSaid = "";

    // ---------------- Hangi kayıt ----------------

    StampTarget? TargetOf(Control? c, out bool unsaved)
    {
        unsaved = false;
        if (c == null) return null;
        for (Control? p = c; p != null; p = p.Parent)
            if (p is OndaGrid g && (g.CurrentCell()?.Item ?? g.SelectedItem) is { } item && TrailEngine.Current.TypeOf(item) != null)
            {
                if (IdOf(item) is not var (t, k)) { unsaved = true; return null; }
                var at = g.CurrentCell()?.Bounds ?? Rectangle.Empty;
                return new StampTarget { Anchor = g, AnchorArea = at.IsEmpty ? new Rectangle(0, 0, g.Width, 0) : at, Record = item, Type = t, Key = k };
            }
        if (TrailEngine.Current.OwnerObject(c) is not var (root, _, record)) return null;
        for (Control? p = c; p != null; p = p.Parent) if (p is IOndaTrailRecord { IsNewRecord: true }) unsaved = true;
        if (unsaved || IdOf(record) is not var (type, key)) { unsaved = true; return null; }
        return new StampTarget { Root = root, Anchor = c, AnchorArea = c == root ? new Rectangle(0, 0, c.Width, 0) : c.ClientRectangle, Record = record, Type = type, Key = key };
    }

    public bool Show(Control? at)
    {
        Need();
        CancelPlacing();
        bool unsaved;
        StampTarget? target;
        if (at != null) target = TargetOf(at, out unsaved);
        else
        {
            target = TargetOf(Focused(), out unsaved);
            // odak kaydın dışında (menüde, araç çubuğunda): penceredeki tek kayıt
            if (target == null && !unsaved && Active() is { } f && Roots(f).ToList() is { Count: 1 } one) target = TargetOf(one[0].Root, out unsaved);
        }
        if (target == null)
        {
            OndaToast.Info(unsaved ? OndaStrings.Current.StampUnsaved : OndaStrings.Current.StampNothing);
            return false;
        }
        return OpenMenu(target);
    }

    bool OpenMenu(StampTarget t)
    {
        _menu?.Close();
        _quick.Clear();
        var s = OndaStrings.Current;
        var menu = new OndaContextMenu { Animated = OndaMotion.On };
        menu.AddHeader(string.Format(s.StampMenuFormat, TrailEngine.Current.RecordOf(t.Record).Text));
        foreach (var d in _defs)
        {
            if (!Allowed(d, t.Record)) continue;
            void Pick() => Choose(t, d.Name);
            var item = menu.Add(d.Name, "\uE8FB", Pick, _quick.Count < 9 ? (_quick.Count + 1).ToString() : "");
            item.Enabled = Mine(t.Type, t.Key, d.Name) == null;
            _quick.Add(item.Enabled ? Pick : () => { });
        }
        bool none = _quick.Count == 0;
        var there = _book.For(t.Type, t.Key);
        if (there.Count > 0 && !none) menu.AddSeparator();
        foreach (var m in there)
        {
            bool may = MayRemove(m);
            var item = menu.Add(string.Format(may ? s.StampRemoveFormat : s.StampThereFormat, m.Name, ByLine(m)), may ? "\uE74D" : "\uE73E", () => Lift(t.Record, m));
            item.Enabled = item.Danger = may;
        }
        if (none && there.Count == 0) { OndaToast.Info(s.StampNoneAllowed); return false; }
        (_menu, _menuRoot) = (menu, t.Root);
        menu.OpenBelow(t.Anchor, t.AnchorArea, selectFirst: true);
        return true;
    }

    // ---------------- Yer seçme ----------------

    internal void Choose(StampTarget t, string name)
    {
        if (!Enabled) return;
        CancelPlacing();
        var (x, y) = StampBook.Free(_book.For(t.Type, t.Key));
        if (t.Root == null) { Press(t, name, x, y); return; }
        _placing = new Placing
        {
            Target = t, Root = t.Root, Name = name, X = x, Y = y, Mouse = Mouse(),
            Ghost = new View { Root = t.Root, Mark = New(t.Type, t.Key, name, x, y), Ghost = true },
        };
        Say(name + ". " + OndaStrings.Current.StampPlaceHint);
        StartTimer();
        Sync();
    }

    internal void CancelPlacing()
    {
        if (_placing is not { } p) return;
        _placing = null;
        p.Ghost.Dispose();
    }

    internal void CommitPlacing()
    {
        if (_placing is not { } p) return;
        CancelPlacing();
        Press(p.Target, p.Name, p.X, p.Y);
    }

    void MoveTo(Placing p, double x, double y)
    {
        (x, y) = Clamp(p.Ghost, x, y);
        if (x.Equals(p.X) && y.Equals(p.Y)) return;
        (p.X, p.Y) = (x, y);
        (p.Ghost.Mark.X, p.Ghost.Mark.Y) = (x, y);
        Sync();
    }

    void FollowMouse(Placing p, Point screen)
    {
        var a = Area(p.Root);
        if (a.Width <= 0 || a.Height <= 0) return;
        double x = (screen.X - a.X) / (double)a.Width;
        MoveTo(p, p.Root.RightToLeft == RightToLeft.Yes ? 1 - x : x, (screen.Y - a.Y) / (double)a.Height);
    }

    void Nudge(Placing p, int dx, int dy)
    {
        var a = Area(p.Root);
        int step = (Modifiers() & Keys.Control) != 0 ? 1 : OndaDpi.ScaleFor(12, p.Root.DeviceDpi);
        if (p.Root.RightToLeft == RightToLeft.Yes) dx = -dx;
        MoveTo(p, p.X + dx * step / (double)Math.Max(1, a.Width), p.Y + dy * step / (double)Math.Max(1, a.Height));
    }

    // ---------------- İletiler ----------------

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (_eatUp && m.Msg is 0x202 or 0x205) { bool eat = _eatUp; _eatUp = false; if (eat) return true; }
        if (_placing is { } p)
        {
            switch (m.Msg)
            {
                case 0x200: // WM_MOUSEMOVE: fare yerinden oynamadan gelen iletide kaşe sıçramasın
                    var now = Mouse();
                    if (Math.Abs(now.X - p.Mouse.X) + Math.Abs(now.Y - p.Mouse.Y) > 3) { p.Mouse = now; FollowMouse(p, now); }
                    return false;
                case 0x201 or 0x203 or 0x204: // sol, çift, sağ tık
                    bool left = m.Msg != 0x204, inside = VisibleArea(p.Root).Contains(Mouse());
                    if (!inside) { CancelPlacing(); return false; }
                    _eatUp = true;
                    if (left) { FollowMouse(p, Mouse()); CommitPlacing(); } else CancelPlacing();
                    return true;
                case 0xA1: // başlık çubuğu: pencere taşınabilir
                    return false;
                case 0x104: // Alt'lı komut
                    CancelPlacing();
                    return false;
                case 0x100:
                    PlacingKey(p, (Keys)(int)(long)m.WParam, ((long)m.LParam & 0x40000000) != 0);
                    return true;
                case 0x102:
                    return true;
            }
            return false;
        }
        if (m.Msg is not (0x100 or 0x104)) return false;
        var key = (Keys)(int)(long)m.WParam;
        if (key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu) return false;
        if (Menu != null && Digit(key) is >= 1 and var n && n <= _quick.Count)
        {
            _menu!.Close();
            _quick[n - 1]();
            return true;
        }
        if ((key | Modifiers()) == Shortcut)
        {
            if (((long)m.LParam & 0x40000000) == 0) Show(Control.FromChildHandle(m.HWnd));
            return true;
        }
        _typedAt = Ticks();
        return false;
    }

    static int Digit(Keys k) => k is >= Keys.D1 and <= Keys.D9 ? k - Keys.D0 : k is >= Keys.NumPad1 and <= Keys.NumPad9 ? k - Keys.NumPad0 : 0;

    void PlacingKey(Placing p, Keys key, bool repeat)
    {
        switch (key)
        {
            case Keys.Left: Nudge(p, -1, 0); break;
            case Keys.Right: Nudge(p, 1, 0); break;
            case Keys.Up: Nudge(p, 0, -1); break;
            case Keys.Down: Nudge(p, 0, 1); break;
            case Keys.Enter or Keys.Space when !repeat: CommitPlacing(); break; // menüde basılı kalan Enter kaşeyi basmasın
            case Keys.Escape: CancelPlacing(); break;
        }
    }

    void Say(string text)
    {
        LastSaid = text;
        if (Active() is { IsHandleCreated: true, IsDisposed: false } f)
            f.AccessibilityObject.RaiseAutomationNotification(AutomationNotificationKind.Other, AutomationNotificationProcessing.MostRecent, text);
    }
}
