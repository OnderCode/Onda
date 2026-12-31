namespace Onda;

/// <summary>
/// <see cref="OndaLink"/>'in işi: kısayollar, pano ve şerit. Kaydı tanıma ve kayda gitme <see cref="TrailEngine"/>'dedir.
/// Her arayüz iş parçacığının kendi örneği vardır.
/// </summary>
internal sealed class LinkEngine : IMessageFilter
{
    [ThreadStatic] static LinkEngine? _current;
    public static LinkEngine Current => _current ??= new LinkEngine();

    /// <summary>Test: bu iş parçacığını temiz başlatır.</summary>
    internal static LinkEngine Reset()
    {
        _current?.Disable();
        return _current = new LinkEngine();
    }

    /// <summary>Program öne gelince haber alan görünmez pencere: bu ileti süzgece düşmez, yalnız pencerelere gelir.</summary>
    sealed class Watcher : NativeWindow
    {
        readonly Action _activated;
        public Watcher(Action activated)
        {
            _activated = activated;
            CreateHandle(new CreateParams { Caption = "OndaLink", Style = unchecked((int)0x80000000) }); // WS_POPUP, görünmez
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x1C && m.WParam != IntPtr.Zero) _activated(); // WM_ACTIVATEAPP
            base.WndProc(ref m);
        }
    }

    const int PollMs = 250, MaxTries = 40;

    string _scheme = "";
    Watcher? _watcher;
    System.Windows.Forms.Timer? _timer;
    int _tries;
    uint _seen;
    LinkBar? _bar;

    public bool Enabled { get; private set; }
    public Keys Shortcut { get; set; } = Keys.Control | Keys.Shift | Keys.L;
    public Keys OpenShortcut { get; set; } = Keys.Control | Keys.Shift | Keys.O;
    public string? Scope { get; set; }
    public bool WatchClipboard { get; set; } = true;
    public event EventHandler<OndaLinkOpeningEventArgs>? Opening;

    // ---- testler: gerçek panoya dokunmamak için
    internal Func<uint> Sequence = LinkClipboard.Sequence;
    internal Func<string?> Read = LinkClipboard.Read;
    internal Func<string, bool> Write = LinkClipboard.Write;
    internal Func<Keys> Modifiers = () => Control.ModifierKeys;
    internal Func<Control?> Focused = FieldAccess.Focused;
    internal Func<Form?> Active = () => Form.ActiveForm;
    internal LinkBar? Bar => _bar is { IsDisposed: false } ? _bar : null;

    public void Enable(string scheme)
    {
        if (!LinkText.ValidScheme(scheme))
            throw new ArgumentException("Bağlantı adı küçük İngilizce harfle başlamalı; harf, rakam ve + - . içerebilir: \"stoktakip\".", nameof(scheme));
        _scheme = scheme;
        if (Enabled) return;
        Enabled = true;
        Application.AddMessageFilter(this);
        _watcher = new Watcher(Activated);
        Activated(); // program kapalıyken kopyalanmış olabilir
    }

    public void Disable()
    {
        CloseBar();
        if (!Enabled) return;
        Enabled = false;
        Application.RemoveMessageFilter(this);
        _watcher?.DestroyHandle();
        _watcher = null;
        _timer?.Dispose();
        _timer = null;
        _seen = 0;
    }

    // ---------------- Kopyalama ----------------

    public string? Create(object record, string? field) => Text(TrailEngine.Current.RecordOf(record), new LinkField(field?.Trim() ?? ""))?.Link;

    // Okunur satır mesajda ne olduğunu söyler, altındaki bağlantıyı program okur. Kaydın adı ve değeri yazılmaz: metin dışarı gidiyor.
    (string Title, string Link)? Text(TrailRecord r, LinkField f)
    {
        Need();
        if (r.Type is not { } type || LinkText.KeyText(r.Key) is not { } key) return null;
        var link = new LinkText(TrailEngine.Current.LinkName(type), key, f.Label, f.Name, f.Column, Scope);
        return (Title(type, r.Key, f.Label), link.ToString(_scheme));
    }

    static string Title(TrailType type, object? key, string field)
    {
        // Guid kullanıcıya bir şey anlatmaz
        string s = (type.Name + (key is Guid ? "" : " " + LinkText.Display(LinkText.KeyText(key)))).Trim();
        return field.Length > 0 ? s + " · " + field : s;
    }

    public bool Copy()
    {
        Need();
        if (TrailEngine.Current.LinkSource(Focused(), out bool unsaved) is { } at) return Copy(at.Record, at.Field);
        OndaToast.Info(unsaved ? OndaStrings.Current.LinkUnsaved : OndaStrings.Current.LinkNothing);
        return false;
    }

    public bool Copy(object record, string? field) => Copy(TrailEngine.Current.RecordOf(record), new LinkField(field?.Trim() ?? ""));

    bool Copy(TrailRecord r, LinkField f)
    {
        var s = OndaStrings.Current;
        if (Text(r, f) is not { } t)
        {
            OndaToast.Info(r.Type == null ? s.LinkNothing : s.LinkUnsaved);
            return false;
        }
        if (!Write(t.Title + Environment.NewLine + t.Link)) { OndaToast.Warning(s.LinkCopyFailed); return false; }
        _seen = Sequence(); // kendi kopyaladığımızı kendimize önermeyelim
        CloseBar();
        OndaToast.Success(t.Title, s.LinkCopied);
        return true;
    }

    void Need()
    {
        if (_scheme.Length == 0) throw new InvalidOperationException("Önce OndaLink.Enable(\"programadi\") çağırın.");
    }

    // ---------------- Açma ----------------

    /// <summary>Metindeki bağlantı, kaydın türü ve anahtarı; tanınmıyorsa null.</summary>
    (LinkText Link, TrailType Type, object Key)? Resolve(string? text)
    {
        if (_scheme.Length == 0 || LinkText.Find(text, _scheme) is not { } link) return null;
        if (TrailEngine.Current.TypeByLinkName(link.Type) is not { } type || !LinkText.TryKey(link.Key, type.KeyType, out var key)) return null;
        return (link, type, key!);
    }

    string? ScopeProblem(LinkText link)
    {
        var s = OndaStrings.Current;
        string mine = Scope?.Trim() ?? "", theirs = link.Scope?.Trim() ?? "";
        if (string.Equals(mine, theirs, StringComparison.OrdinalIgnoreCase)) return null;
        return string.Format(s.LinkScopeFormat, theirs.Length > 0 ? LinkText.Display(theirs, 40) : s.LinkScopeNone, mine.Length > 0 ? mine : s.LinkScopeNone);
    }

    public bool Open(string? text)
    {
        Need();
        CloseBar();
        var s = OndaStrings.Current;
        if (Resolve(text) is not var (link, type, key)) { OndaToast.Warning(s.LinkUnknown); return false; }
        if (ScopeProblem(link) is { } problem) { OndaToast.Warning(problem); return false; }
        string field = LinkText.Display(link.Field), record = Title(type, key, "");
        var e = new OndaLinkOpeningEventArgs(type.Type, type.Name, key, field);
        Opening?.Invoke(null, e);
        if (e.Cancel) { OndaToast.Warning(string.Format(s.LinkNotFoundFormat, record)); return false; }
        TrailEngine.Current.Follow(type, key, record, new LinkField(field, link.Name, link.Column));
        return true;
    }

    public bool OpenClipboard()
    {
        Need();
        string? text = Read();
        _seen = Sequence();
        if (LinkText.Find(text, _scheme) != null) return Open(text);
        CloseBar();
        OndaToast.Info(OndaStrings.Current.LinkClipboardEmpty);
        return false;
    }

    // ---------------- Panoyu izleme ----------------

    internal void Activated()
    {
        if (!Enabled) return;
        _tries = 0;
        if (_timer == null) { _timer = new System.Windows.Forms.Timer { Interval = PollMs }; _timer.Tick += (_, _) => Check(); }
        _timer.Start();
    }

    /// <summary>Program öne geldi: pano değişmişse bakar. Uygun pencere yoksa ya da pano meşgulse kısa süre yeniden dener.</summary>
    internal void Check()
    {
        if (!Enabled || !WatchClipboard || Sequence() == _seen || ++_tries > MaxTries) { _timer?.Stop(); return; }
        // öndeki pencere kapanana kadar kayıt açılamaz: pano da o zamana kadar okunmaz
        if (Application.OpenForms.Cast<Form>().Any(f => !f.InvokeRequired && f.Modal && f.Visible)) { _tries = 0; return; }
        if (Host() is not { } form) return;
        if (Read() is not { } text) return;
        _seen = Sequence();
        _timer?.Stop();
        Offer(text, form);
    }

    Form? Host() => Active() is { } f && CanHost(f) ? f : null;

    // Açılış ekranı ve mesaj kutusu gibi kendi küçük pencerelerimizde şerit çıkmaz
    static bool CanHost(Form f) => !f.IsDisposed && !f.InvokeRequired && f.Visible && f is not (OndaPopup or OndaLayeredWindow)
        && (f is OndaForm || f.GetType().Assembly != typeof(LinkEngine).Assembly);

    public bool Offer(string? text)
    {
        Need();
        // program arkadayken gelen mesaj: şerit son pencerede bekler
        return (Host() ?? Application.OpenForms.Cast<Form>().LastOrDefault(CanHost)) is { } form && Offer(text, form);
    }

    bool Offer(string? text, Form form)
    {
        if (Resolve(text) is not var (link, type, key)) return false;
        CloseBar();
        string? problem = ScopeProblem(link);
        var bar = _bar = new LinkBar(form, Title(type, key, LinkText.Display(link.Field)),
            problem ?? string.Format(OndaStrings.Current.LinkHintFormat, OndaActions.KeyText(OpenShortcut)), problem != null)
            { Away = () => Active() == null };
        bar.OpenRequested += () =>
        {
            string open = link.ToString(_scheme);
            CloseBar();
            // tıklama bitsin: kayıt ShowDialog ile açılabilir
            if (form.IsHandleCreated) form.BeginInvoke(new Action(() => Open(open)));
        };
        bar.CloseRequested += CloseBar;
        return true;
    }

    void CloseBar()
    {
        var bar = _bar;
        _bar = null;
        bar?.Dispose();
    }

    // ---------------- Kısayollar ----------------

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (m.Msg is not (0x100 or 0x104)) return false;
        var key = (Keys)(int)(long)m.WParam;
        bool copy = key == (Shortcut & Keys.KeyCode), open = key == (OpenShortcut & Keys.KeyCode);
        if (!copy && !open) return false;
        var mods = Modifiers();
        copy &= mods == (Shortcut & Keys.Modifiers);
        open &= mods == (OpenShortcut & Keys.Modifiers);
        if (!copy && !open) return false;
        if (((long)m.LParam & 0x40000000) != 0) return true; // tuş basılı duruyor: bir kez yeter
        if (copy) Copy();
        else if (Bar is { } bar) bar.RequestOpen();
        else OpenClipboard();
        return true;
    }
}
