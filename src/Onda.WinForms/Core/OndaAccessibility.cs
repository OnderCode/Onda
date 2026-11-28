namespace Onda;

/// <summary>Erişilebilirlik ağacındaki bir çocuk öğenin (sekme, satır, menü öğesi…) anlık bilgisi.</summary>
internal readonly record struct OndaA11yChild(
    string Name,
    AccessibleRole Role,
    AccessibleStates State,
    Rectangle Bounds,
    string? Value = null,
    string? Action = null);

/// <summary>
/// Onda kontrollerinin erişilebilirlik kaynağı. Kontrol bunu (açık arayüz uygulamasıyla) uygular,
/// <see cref="OndaAccessible"/> ekran okuyucuya çevirir.
/// </summary>
internal interface IOndaAccessible
{
    AccessibleRole A11yRole { get; }
    string A11yName { get; }
#if NETFRAMEWORK
    // .NET Framework varsayılan arabirim üyelerini desteklemez: uygulayanlar hepsini yazar (bkz. #if NETFRAMEWORK blokları)
    string? A11yValue { get; }
    string? A11yDescription { get; }
    AccessibleStates A11yState { get; }
    string? A11yDefaultAction { get; }
    void A11yDoDefaultAction();
    int A11yChildCount { get; }
    OndaA11yChild A11yChild(int index);
    void A11yChildAction(int index);
#else
    string? A11yValue => null;
    string? A11yDescription => null;
    AccessibleStates A11yState => AccessibleStates.None;
    string? A11yDefaultAction => null;
    void A11yDoDefaultAction() { }
    int A11yChildCount => 0;
    OndaA11yChild A11yChild(int index) => default;
    void A11yChildAction(int index) { }
#endif
}

/// <summary>Kontrolün kendisi için genel erişilebilirlik nesnesi.</summary>
internal sealed class OndaAccessible : Control.ControlAccessibleObject
{
    readonly Control _owner;
    readonly IOndaAccessible _src;
    readonly Dictionary<int, OndaChildAccessible> _children = new();

    public OndaAccessible(Control owner, IOndaAccessible src) : base(owner)
    {
        _owner = owner;
        _src = src;
    }

    internal IOndaAccessible Source => _src;
    internal Control OwnerControl => _owner;

    public override AccessibleRole Role
        => _owner.AccessibleRole != AccessibleRole.Default ? _owner.AccessibleRole : _src.A11yRole;

    public override string? Name
    {
        get
        {
            // Açıkça verilen AccessibleName her zaman önce gelir
            if (!string.IsNullOrEmpty(_owner.AccessibleName)) return _owner.AccessibleName;
            return _src.A11yName;
        }
        set => base.Name = value;
    }

    public override string? Value
    {
        get => _src.A11yValue;
        set { }
    }

    public override string? Description => _owner.AccessibleDescription ?? _src.A11yDescription;

    public override AccessibleStates State
    {
        get
        {
            var s = _src.A11yState;
            if (!_owner.Enabled) s |= AccessibleStates.Unavailable;
            else if (_owner.TabStop || _owner.CanSelect) s |= AccessibleStates.Focusable;
            if (_owner.Focused) s |= AccessibleStates.Focused;
            return s;
        }
    }

    public override string? DefaultAction => _src.A11yDefaultAction;

    public override void DoDefaultAction() => _src.A11yDoDefaultAction();

    public override int GetChildCount() => _src.A11yChildCount;

    public override AccessibleObject? GetChild(int index)
    {
        if (index < 0 || index >= _src.A11yChildCount) return null;
        if (!_children.TryGetValue(index, out var c)) _children[index] = c = new OndaChildAccessible(this, index);
        return c;
    }

    public override AccessibleObject? GetFocused()
    {
        for (int i = 0; i < _src.A11yChildCount; i++)
            if ((_src.A11yChild(i).State & AccessibleStates.Focused) != 0) return GetChild(i);
        return null;
    }

    public override AccessibleObject? GetSelected()
    {
        for (int i = 0; i < _src.A11yChildCount; i++)
            if ((_src.A11yChild(i).State & AccessibleStates.Selected) != 0) return GetChild(i);
        return null;
    }
}

/// <summary>Çocuk öğe (bilgi her okumada kaynaktan taze alınır; liste değişse de nesne geçerli kalır).</summary>
internal sealed class OndaChildAccessible : AccessibleObject
{
    readonly OndaAccessible _parent;
    readonly int _index;

    public OndaChildAccessible(OndaAccessible parent, int index) { _parent = parent; _index = index; }

    OndaA11yChild Info => _index < _parent.Source.A11yChildCount ? _parent.Source.A11yChild(_index) : default;

    public override AccessibleObject? Parent => _parent;
    public override string? Name { get => Info.Name; set { } }
    public override AccessibleRole Role => Info.Role;
    public override string? Value { get => Info.Value; set { } }
    public override AccessibleStates State
    {
        get
        {
            var s = Info.State;
            if (!_parent.OwnerControl.Enabled) s |= AccessibleStates.Unavailable;
            return s;
        }
    }
    public override string? DefaultAction => Info.Action;
    public override void DoDefaultAction() { if (Info.Action != null) _parent.Source.A11yChildAction(_index); }

    public override Rectangle Bounds
    {
        get
        {
            var c = _parent.OwnerControl;
            return c.IsHandleCreated ? c.RectangleToScreen(Info.Bounds) : Info.Bounds;
        }
    }

    public override AccessibleObject? Navigate(AccessibleNavigation navdir)
    {
        int count = _parent.GetChildCount();
        return navdir switch
        {
            AccessibleNavigation.Next or AccessibleNavigation.Down or AccessibleNavigation.Right
                => _index + 1 < count ? _parent.GetChild(_index + 1) : null,
            AccessibleNavigation.Previous or AccessibleNavigation.Up or AccessibleNavigation.Left
                => _index > 0 ? _parent.GetChild(_index - 1) : null,
            AccessibleNavigation.FirstChild or AccessibleNavigation.LastChild => null,
            _ => null,
        };
    }
}
