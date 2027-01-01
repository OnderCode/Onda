using System.Diagnostics;

namespace Onda;

/// <summary>
/// Ekranın sağ altında beliren, odak çalmayan bildirimler.
/// <c>OndaToast.Success("Kayıt başarılı.");</c>
/// Sağdan kayarak girer, üzerine gelince süre durur (alttaki çubuk kalan süreyi gösterir),
/// sağa sürükleyerek kapatılır, en fazla 4 tanesi görünür; fazlası "+N bildirim" kartında toplanır.
/// </summary>
public static class OndaToast
{
    static string? _undoText, _overflowFormat, _overflowHint;

    /// <summary>"Geri al" desenindeki eylem düğmesinin metni.</summary>
    public static string UndoText { get => _undoText ?? OndaStrings.Current.Undo; set => _undoText = value; }

    /// <summary>Taşan bildirimlerin toplu kartındaki metin; {0} = sayı.</summary>
    public static string OverflowFormat { get => _overflowFormat ?? OndaStrings.Current.ToastOverflowFormat; set => _overflowFormat = value; }

    /// <summary>Toplu kartın ikinci satırı.</summary>
    public static string OverflowHint { get => _overflowHint ?? OndaStrings.Current.ToastOverflowHint; set => _overflowHint = value; }

    /// <summary>
    /// Bildirimlerin yönü. <see cref="RightToLeft.Inherit"/> (varsayılan): o an etkin olan formun yönü; Yes: bildirimler ekranın solunda,
    /// soldan kayarak ve sağdan sola yerleşimle görünür.
    /// </summary>
    public static RightToLeft RightToLeft { get; set; } = RightToLeft.Inherit;

    internal static bool IsRtl => RightToLeft == RightToLeft.Yes || (RightToLeft == RightToLeft.Inherit && Form.ActiveForm?.RightToLeft == RightToLeft.Yes);

    // Pencere ve zamanlayıcı oluşturuldukları iş parçacığına bağlıdır: her arayüz iş parçacığının kendi yığını olur.
    sealed class Stack
    {
        public readonly List<ToastItem> Items = new();   // yaşayan (kapatılmamış) bildirimler, eskiden yeniye
        public readonly List<ToastForm> Forms = new();   // ekrandaki pencereler (çıkış animasyonundakiler dahil)
        public ToastForm? Summary;
        public Rectangle WorkArea;
        public readonly System.Windows.Forms.Timer Clock = new() { Interval = 15 };
        public readonly Stopwatch Watch = Stopwatch.StartNew();
        public long LastMs;

        public Stack()
        {
            Clock.Tick += (_, _) =>
            {
                long now = Watch.ElapsedMilliseconds;
                int dt = (int)MathX.Clamp(now - LastMs, 1L, 60L);
                LastMs = now;
                Step(dt);
            };
        }
    }

    [ThreadStatic] static Stack? _stack;
    static Stack S => _stack ??= new Stack();

    static List<ToastItem> Items => S.Items;
    static List<ToastForm> Forms => S.Forms;
    static ToastForm? _summary { get => S.Summary; set => S.Summary = value; }

    internal static Rectangle WorkArea { get => S.WorkArea; private set => S.WorkArea = value; }

    /// <summary>Bu iş parçacığında yaşayan bildirim sayısı (test için).</summary>
    internal static int LiveCount => _stack?.Items.Count ?? 0;

    /// <summary>Son bildirimin düğmesi (test için).</summary>
    internal static Action? LastAction => _stack?.Items.LastOrDefault()?.ActionClick;

    /// <summary>
    /// Arka plan iş parçacığından (Task.Run, zamanlayıcı…) gelen çağrıyı açık bir formun iş parçacığına taşır.
    /// Orada mesaj döngüsü olmadığından bildirim ekranda donuk kalır, hiç kapanmazdı. Beklemez (BeginInvoke).
    /// </summary>
    static bool Forward(Action run)
    {
        if (Application.MessageLoop || Thread.CurrentThread.GetApartmentState() == ApartmentState.STA) return false;
        var open = Application.OpenForms;
        for (int i = open.Count - 1; i >= 0; i--)
        {
            try
            {
                if (open[i] is not { IsHandleCreated: true, IsDisposed: false } f || f is ToastForm || !f.InvokeRequired) continue;
                f.BeginInvoke(run);
                return true;
            }
            catch (InvalidOperationException) { }    // form tam bu sırada kapandı
            catch (ArgumentOutOfRangeException) { }  // liste tam bu sırada kısaldı
        }
        return false;
    }

#pragma warning disable RS0027 // var olan imza; eylemli aşırı yükleme aynı sayıda parametreli
    /// <summary>Bildirim gösterir.</summary>
    public static void Show(string message, OndaMessageKind kind = OndaMessageKind.Info, string? title = null, int durationMs = 3200)
        => Enqueue(new ToastItem(title ?? OndaMessageBox.DefaultTitle(kind), message, kind, null, null, durationMs));

#pragma warning restore RS0027

    /// <summary>Eylem düğmeli bildirim: <c>OndaToast.Show("Kayıt silindi", OndaMessageKind.Info, null, action: ("Geri al", () =&gt; ...))</c>.</summary>
    public static void Show(string message, OndaMessageKind kind, string? title, (string Text, Action Click) action)
        => Enqueue(new ToastItem(title ?? OndaMessageBox.DefaultTitle(kind), message, kind, action.Text, action.Click, 6000));

    /// <summary>"Kayıt silindi — Geri al" deseni: düğmeye basılırsa <paramref name="undo"/> çalışır.</summary>
    public static void Undo(string message, Action undo, string? title = null, OndaMessageKind kind = OndaMessageKind.Info)
        => Show(message, kind, title, (UndoText, undo));

    /// <summary>Başarı bildirimi gösterir.</summary>
    public static void Success(string message, string? title = null) => Show(message, OndaMessageKind.Success, title);
    /// <summary>Bilgi bildirimi gösterir.</summary>
    public static void Info(string message, string? title = null) => Show(message, OndaMessageKind.Info, title);
    /// <summary>Uyarı bildirimi gösterir.</summary>
    public static void Warning(string message, string? title = null) => Show(message, OndaMessageKind.Warning, title);
    /// <summary>Hata bildirimi gösterir; diğerlerinden uzun (5 sn) kalır.</summary>
    public static void Error(string message, string? title = null) => Show(message, OndaMessageKind.Error, title, 5000);

    /// <summary>Açık bütün bildirimleri kapatır.</summary>
    public static void DismissAll()
    {
        if (Forward(DismissAll)) return;
        foreach (var i in Items.ToArray()) Dismiss(i);
        Reflow();
    }

    // ---------------- Yığın yönetimi ----------------

    static void Enqueue(ToastItem item)
    {
        if (Forward(() => Enqueue(item))) return;
        Items.Add(item);
        Reflow();
        if (!S.Clock.Enabled) { S.LastMs = S.Watch.ElapsedMilliseconds; S.Clock.Start(); }
    }

    internal static void Dismiss(ToastItem item)
    {
        if (item.Dismissed) return;
        item.Dismissed = true;
        Items.Remove(item);
        item.Form?.BeginExit();
        item.Form = null;
    }

    internal static void DismissItem(ToastItem item) { Dismiss(item); Reflow(); }

    internal static void DismissHidden()
    {
        int hidden = ToastLayout.HiddenCount(Items.Count);
        for (int i = 0; i < hidden; i++) Dismiss(Items[0]);
        Reflow();
    }

    static void Reflow()
    {
        var host = Form.ActiveForm;
        WorkArea = (host != null ? Screen.FromControl(host) : Screen.PrimaryScreen!).WorkingArea;

        int hidden = ToastLayout.HiddenCount(Items.Count);

        // gizli kalanların pencerelerini kaldır, görünür olanlara pencere aç
        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i];
            if (i < hidden)
            {
                if (it.Form != null) { it.Form.BeginExit(); it.Form = null; }
            }
            else if (it.Form == null)
            {
                it.Form = new ToastForm(it);
                Forms.Add(it.Form);
            }
        }

        if (hidden > 0)
        {
            if (_summary == null) { _summary = ToastForm.CreateSummary(); Forms.Add(_summary); }
            _summary.SetHiddenCount(hidden);
        }
        else if (_summary != null) { _summary.BeginExit(); _summary = null; }

        // konumlar: en yeni en altta, taşma kartı en üstte
        var vis = new List<ToastForm>();
        for (int i = hidden; i < Items.Count; i++) vis.Add(Items[i].Form!);
        if (vis.Count == 0 && _summary == null) return;

        int dpi = (vis.Count > 0 ? vis[vis.Count - 1] : _summary!).DeviceDpi;
        int margin = OndaDpi.ScaleFor(16, dpi), gap = OndaDpi.ScaleFor(10, dpi);
        var tops = ToastLayout.Positions(vis.Select(f => f.Height).ToArray(), WorkArea.Bottom - margin, gap,
            _summary?.Height ?? 0, out int summaryTop);
        for (int i = 0; i < vis.Count; i++) vis[i].MoveTo(tops[i]);
        _summary?.MoveTo(summaryTop);
    }

    internal static void Step(int dt)
    {
        bool dirty = false;
        foreach (var it in Items.ToArray())
        {
            bool paused = it.Form != null && it.Form.IsHot;
            it.Timer.Advance(dt, paused);
            if (it.Timer.Expired) { Dismiss(it); dirty = true; }
        }
        if (dirty) Reflow();

        foreach (var f in Forms.ToArray())
        {
            f.Advance(dt);
            if (f.ExitDone)
            {
                Forms.Remove(f);
                f.Close();
                f.Dispose();
            }
        }

        if (Items.Count == 0 && Forms.Count == 0) S.Clock.Stop();
    }

    // ---------------- Model ----------------

    internal sealed class ToastItem
    {
        public ToastItem(string title, string message, OndaMessageKind kind, string? actionText, Action? actionClick, int duration)
        {
            Title = title; Message = message; Kind = kind;
            ActionText = actionText; ActionClick = actionClick;
            Timer = new ToastTimer(duration);
        }

        public string Title { get; }
        public string Message { get; }
        public OndaMessageKind Kind { get; }
        public string? ActionText { get; }
        public Action? ActionClick { get; }
        public ToastTimer Timer { get; }
        public bool Dismissed { get; set; }
        public ToastForm? Form { get; set; }
    }
}

/// <summary>Bildirim yığınının konum hesabı (saf mantık).</summary>
internal static class ToastLayout
{
    /// <summary>Aynı anda görünen en fazla bildirim.</summary>
    public const int MaxVisible = 4;

    /// <summary>Görünmeyip "+N" kartına toplanacak bildirim sayısı.</summary>
    public static int HiddenCount(int total) => Math.Max(0, total - MaxVisible);

    /// <summary>
    /// Görünen bildirimlerin üst Y'leri (eskiden yeniye; en yenisi <paramref name="bottom"/>'a oturur).
    /// <paramref name="summaryHeight"/> &gt; 0 ise toplu kart en eskinin üstüne konur.
    /// </summary>
    public static int[] Positions(IReadOnlyList<int> heights, int bottom, int gap, int summaryHeight, out int summaryTop)
    {
        var tops = new int[heights.Count];
        int y = bottom;
        for (int i = heights.Count - 1; i >= 0; i--)
        {
            y -= heights[i];
            tops[i] = y;
            y -= gap;
        }
        summaryTop = summaryHeight > 0 ? y - summaryHeight + 0 : 0;
        return tops;
    }
}

/// <summary>Bildirimin kalan süresi: üzerine gelince durur (zaman dışarıdan verilir, test edilebilir).</summary>
internal sealed class ToastTimer
{
    readonly int _duration;
    int _elapsed;

    public ToastTimer(int durationMs) { _duration = durationMs; }

    /// <summary>Süresiz bildirim (süre &lt;= 0) kendiliğinden kapanmaz.</summary>
    public bool Persistent => _duration <= 0;
    public int ElapsedMs => _elapsed;

    /// <summary>1 = süre yeni başladı, 0 = bitti.</summary>
    public float Remaining => Persistent ? 1f : 1f - MathX.Clamp((float)_elapsed / _duration, 0f, 1f);
    public bool Expired => !Persistent && _elapsed >= _duration;

    public void Advance(int ms, bool paused)
    {
        if (paused || Persistent) return;
        _elapsed = Math.Min(_duration, _elapsed + ms);
    }
}

/// <summary>Tek bir bildirim (ya da "+N" toplu kartı) penceresi.</summary>
internal sealed class ToastForm : Form
{
    readonly OndaToast.ToastItem? _item;
    readonly bool _summary;
    readonly string _title, _message;
    readonly OndaMessageKind _kind;
    readonly int _msgH;
    readonly Rectangle _actionRect;
    string _actionText;
    int _hiddenCount;

    public readonly Tween Y = new();
    public readonly Tween Slide = new();
    public readonly Tween Fade = new();
    bool _exiting, _created, _dragging, _down, _actionHot;
    Point _downScreen;
    float _lastOpacity = -1;
    readonly bool _rtl = OndaToast.IsRtl;

    // sağdan sola: parçalar pencere içinde yansır, yazı hizası Gfx.Text ortam kipiyle çevrilir
    Rectangle M(Rectangle r) => _rtl ? Gfx.Mirror(r, Width) : r;
    RectangleF M(RectangleF r) => _rtl ? new RectangleF(Width - r.Right, r.Y, r.Width, r.Height) : r;
    // sağdan sola kipinde dışarı doğru yön soldur
    int Out => _rtl ? -1 : 1;

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x000F || m.Msg == 0x0317 || m.Msg == 0x0318) // WM_PAINT, WM_PRINT, WM_PRINTCLIENT
        {
            var old = Gfx.SetAmbient(_rtl ? RtlMode.Full : RtlMode.Off);
            try { base.WndProc(ref m); }
            finally { Gfx.SetAmbient(old); }
            return;
        }
        base.WndProc(ref m);
    }

    int W => Dpi(360);
    int Pad => Dpi(14);
    int IconBox => Dpi(32);
    int Dpi(int px) => OndaDpi.ScaleFor(px, DeviceDpi);
    float Dpi(float px) => OndaDpi.ScaleFor(px, DeviceDpi);

    public ToastForm(OndaToast.ToastItem item) : this(item, false, item.Title, item.Message, item.Kind, item.ActionText) { }

    public static ToastForm CreateSummary() => new(null, true, "", "", OndaMessageKind.Info, null);

    ToastForm(OndaToast.ToastItem? item, bool summary, string title, string message, OndaMessageKind kind, string? actionText)
    {
        _item = item; _summary = summary; _title = title; _message = message; _kind = kind; _actionText = actionText ?? "";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        // TopMost = true yazma: WinForms onu uygularken pencereyi etkinleştirir, kullanıcının yazdığı alan odağı yitirir. Bayrak CreateParams'ta.
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = OndaTheme.Colors.Surface;
        AccessibleRole = AccessibleRole.Alert;
        AccessibleName = title;
        AccessibleDescription = message;

        if (summary)
        {
            Size = new Size(W, Dpi(48));
        }
        else
        {
            int actW = _actionText.Length > 0 ? Gfx.Measure(_actionText, OndaTheme.FontSemibold).Width + Dpi(24) : 0;
            int textW = W - Pad * 3 - IconBox - (actW > 0 ? actW + Pad - Dpi(4) : 0);
            _msgH = TextRenderer.MeasureText(message, OndaTheme.Font, new Size(textW, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            Size = new Size(W, Math.Max(Dpi(64), Pad + Dpi(20) + _msgH + Pad));
            if (actW > 0) _actionRect = new Rectangle(W - Pad - actW, (Height - Dpi(30)) / 2, actW, Dpi(30));
        }

        // giriş: sağdan kayarak + belirerek
        Slide.Snap(Dpi(48));
        Fade.Snap(0);
        Slide.To(0, 200, OndaMotion.EaseOut);
        Fade.To(1, 200, OndaMotion.EaseOut);
        Opacity = 0;
    }

    public void SetHiddenCount(int n)
    {
        if (_hiddenCount == n) return;
        _hiddenCount = n;
        AccessibleName = string.Format(OndaToast.OverflowFormat, n);
        if (IsHandleCreated) Invalidate();
    }

    /// <summary>İlk çağrıda anında yerleşir ve gösterilir; sonrakilerde yumuşakça kayar (FLIP).</summary>
    public void MoveTo(int top)
    {
        if (!_created)
        {
            _created = true;
            Y.Snap(top);
            ApplyPos();
            Show();
            return;
        }
        if (Math.Abs(Y.Target - top) > 0.5f) Y.To(top, 240, OndaMotion.EaseOut);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x80 | 0x8; // NOACTIVATE | TOOLWINDOW | TOPMOST
            cp.ClassStyle |= 0x20000;              // gölge
            return cp;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, 3); }

    // ---------------- Hareket ----------------

    /// <summary>Fare üstünde ya da sürükleniyor: süre durur.</summary>
    public bool IsHot => !_exiting && IsHandleCreated && (_dragging || RectangleToScreen(ClientRectangle).Contains(Cursor.Position));

    public bool ExitDone => _exiting && Fade.Done && Slide.Done;

    public void BeginExit(bool fromDrag = false)
    {
        if (_exiting) return;
        _exiting = true;
        _dragging = false;
        float from = Math.Max(0, Slide.Value);
        Slide.To(fromDrag ? Width : from + Dpi(72), 170, OndaMotion.EaseIn);
        Fade.To(0, 170, OndaMotion.EaseIn);
    }

    public void Advance(int dt)
    {
        Y.Advance(dt);
        if (!_dragging) Slide.Advance(dt);
        Fade.Advance(dt);
        ApplyPos();
        if (_item != null && !_exiting && !_item.Timer.Persistent)
            Invalidate(new Rectangle(0, Height - Dpi(4), Width, Dpi(4)));
    }

    void ApplyPos()
    {
        if (!IsHandleCreated && !_created) return;
        var wa = OndaToast.WorkArea;
        int margin = Dpi(16);
        var p = new Point(_rtl ? wa.Left + margin - (int)Slide.Value : wa.Right - margin - Width + (int)Slide.Value, (int)Math.Round(Y.Value));
        if (Location != p) Location = p;
        float op = Fade.Value;
        if (_dragging) op *= 1f - MathX.Clamp(Slide.Value / Width, 0f, 0.8f);
        op = MathX.Clamp(op, 0f, 1f);
        if (Math.Abs(op - _lastOpacity) > 0.004f) { Opacity = op; _lastOpacity = op; }
    }

    // ---------------- Fare ----------------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_exiting) { _down = true; _dragging = false; _downScreen = Cursor.Position; }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_down)
        {
            int dx = (Cursor.Position.X - _downScreen.X) * Out;
            if (!_dragging && Math.Abs(dx) > Dpi(5)) _dragging = true;
            if (_dragging)
            {
                Slide.Snap(dx > 0 ? dx : dx / 4f);   // sola direnç var
                ApplyPos();
            }
        }
        else
        {
            bool hot = !_actionRect.IsEmpty && M(_actionRect).Contains(e.Location);
            if (hot != _actionHot) { _actionHot = hot; Invalidate(M(_actionRect)); }
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_actionHot) { _actionHot = false; Invalidate(M(_actionRect)); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_down) return;
        _down = false;
        if (_dragging)
        {
            _dragging = false;
            if (Slide.Value > Width * 0.35f)
            {
                BeginExit(true);
                if (_item != null) OndaToast.DismissItem(_item);
                else OndaToast.DismissHidden();
            }
            else Slide.To(0, 220, OndaMotion.EaseOut);
            return;
        }
        if (_summary) { OndaToast.DismissHidden(); return; }
        if (_item == null) return;
        if (!_actionRect.IsEmpty && M(_actionRect).Contains(e.Location))
        {
            var act = _item.ActionClick;
            OndaToast.DismissItem(_item);
            try { act?.Invoke(); }
            catch (Exception ex) { OndaToast.Error(ex.Message); }
        }
        else OndaToast.DismissItem(_item);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = OndaTheme.Colors;
        g.Clear(c.Surface);
        using (var p = new Pen(c.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

        if (_summary) { PaintSummary(g, c); return; }

        var (glyph, color) = OndaMessageBox.Visual(_kind);
        using (var b = new SolidBrush(color)) { var bar = M(new Rectangle(0, 0, Dpi(4), Height)); g.FillRectangle(b, bar); }

        Gfx.FillRound(g, ColorX.Alpha(color, 36), M(new RectangleF(Pad + Dpi(2), Pad, IconBox, IconBox)), Dpi(8f));
        Gfx.Text(g, glyph, OndaTheme.IconFont, M(new Rectangle(Pad + Dpi(2), Pad, IconBox, IconBox)), color, Gfx.Center);

        int tx = Pad * 2 + IconBox;
        int right = _actionRect.IsEmpty ? Width - Pad : _actionRect.X - Dpi(8);
        Gfx.Text(g, _title, OndaTheme.FontSemibold, M(new Rectangle(tx, Pad - Dpi(2), right - tx, Dpi(20))), c.Text);
        TextRenderer.DrawText(g, _message, OndaTheme.Font, M(new Rectangle(tx, Pad + Dpi(18), right - tx, _msgH + Dpi(4))), c.TextMuted,
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping | (_rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : 0));

        if (!_actionRect.IsEmpty)
        {
            var ac = ColorX.Readable(color);
            Gfx.FillRound(g, ColorX.Alpha(color, _actionHot ? 56 : 30), M(_actionRect), Dpi(8f));
            Gfx.Text(g, _actionText, OndaTheme.FontSemibold, M(_actionRect), ac, Gfx.Center);
        }

        // kalan süre çubuğu (üzerine gelince duran süre daha belirgin)
        if (_item != null && !_item.Timer.Persistent)
        {
            int bh = Math.Max(2, Dpi(2));
            int x0 = Dpi(4), full = Width - x0 - 1;
            int w = (int)Math.Round(full * _item.Timer.Remaining);
            using var track = new SolidBrush(ColorX.Alpha(color, 22));
            g.FillRectangle(track, M(new Rectangle(x0, Height - 1 - bh, full, bh)));
            using var fill = new SolidBrush(ColorX.Alpha(color, IsHot ? 230 : 150));
            g.FillRectangle(fill, M(new Rectangle(x0, Height - 1 - bh, w, bh)));
        }
    }

    void PaintSummary(Graphics g, OndaPalette c)
    {
        using (var b = new SolidBrush(c.Primary)) g.FillRectangle(b, M(new Rectangle(0, 0, Dpi(4), Height)));
        string t = string.Format(OndaToast.OverflowFormat, _hiddenCount);
        Gfx.Text(g, t, OndaTheme.FontSemibold, M(new Rectangle(Pad + Dpi(4), Dpi(6), Width - Pad * 2, Dpi(20))), c.Text);
        Gfx.Text(g, OndaToast.OverflowHint, OndaTheme.FontSmall, M(new Rectangle(Pad + Dpi(4), Dpi(24), Width - Pad * 2, Dpi(16))), c.TextMuted);
    }
}
