using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Onda;

// Geri gitme: açık pencerede alanı bulur; kapanmışsa kaydı açtırır ve alan ekrana gelince odaklanır.
internal sealed partial class TrailEngine
{
    enum Step { Done, Wait, Stop }

    /// <summary>Yüklenen sayfayı ya da açılan pencereyi bekleme.</summary>
    sealed class Waiting
    {
        public OndaTrailPlace Place = null!;
        /// <summary>Yeniden açılan kayıt; null ise açık pencerenin yüklenmesi bekleniyor.</summary>
        public TrailRecord? Reopened;
        /// <summary><c>open</c> daha dönmedi (ShowDialog pencere kapanana kadar bekletir).</summary>
        public bool Opening;
        public bool SawWindow;
        public List<(Form Form, Control? Page)> Before = new();
        public long Deadline;
    }

    /// <summary>Açılan kaydın penceresi için en çok bekleme.</summary>
    internal static int ReopenWaitMs = 3000;
    const int LoadWaitMs = 15000, PollMs = 40;

    static readonly Stopwatch Clock = Stopwatch.StartNew();
    Waiting? _waiting;
    System.Windows.Forms.Timer? _waitTimer;

    internal bool IsWaiting => _waiting != null;

    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int cmd);

    // ---------------- Ulaşılabilir mi ----------------

    /// <summary>Şu an dönülebilecek yerler: alanı hâlâ duran ya da kaydı yeniden açılabilen.</summary>
    public List<OndaTrailPlace> Reachable() => History.Items.Where(p => Live(p) != null || Opener(p) != null).ToList();

    // Alan duruyor ve aynı kaydı gösteriyor (kabuk sayfasıysa o kayda gezinilebiliyor).
    Control? Live(OndaTrailPlace p)
    {
        if (!p.Target.TryGetTarget(out var c) || c.IsDisposed || c.FindForm() is not { IsDisposed: false, Disposing: false } form) return null;
        if (!form.Visible && Opener(p) != null) return null;
        if (p.PageKey != null && form is OndaShell shell)
        {
            if (Entry(shell, p) is not { Visible: true }) return null;
            if (!OnPage(shell, p)) return c;
        }
        return TrailRecord.Same(OwnerOf(c), p.Owner) ? c : null;
    }

    static OndaShellEntry? Entry(OndaShell shell, OndaTrailPlace p) => shell.Pages.FirstOrDefault(e => e.Key == p.PageKey);

    static bool OnPage(OndaShell shell, OndaTrailPlace p) =>
        shell.Current?.Key == p.PageKey && Equals((shell.CurrentPage as OndaPage)?.Parameter, p.PageParameter);

    static TrailRecord? Opener(OndaTrailPlace p) => p.Owner?.Type?.Open != null ? p.Owner : p.Row?.Type?.Open != null ? p.Row : null;

    /// <summary>Önde kalıcı (modal) bir pencere varken arkasına gidilmez.</summary>
    internal bool IsBlocked(OndaTrailPlace p)
    {
        if (Live(p)?.FindForm() is { } form) return form.IsHandleCreated && !IsWindowEnabled(form.Handle);
        return MyForms().Any(f => f.Modal && f.Visible);
    }

    internal static IEnumerable<Form> MyForms() => Application.OpenForms.Cast<Form>().Where(f => !f.IsDisposed && !f.InvokeRequired).ToList();

    /// <summary>İmleç şu an bu yerde mi.</summary>
    bool IsHere(OndaTrailPlace p)
    {
        // gizlenen sayfadaki kutu Windows'ta odağı tutmayı sürdürebilir: görünmüyorsa orada değiliz
        if (Live(p) is not { Visible: true } c || Focused() is not { } f || (f != c && !c.Contains(f))) return false;
        if (p.Column == null) return true;
        return ((OndaGrid)c).CurrentCell() is { } cell && cell.Column.Field == p.Column && p.Row!.Is(cell.Item);
    }

    // Geri giderken son varılan yer. Yalnız oradayken (ya da en son yerdeyken) bir öncekine geçilir; eski bir alana fareyle
    // tıklamış kullanıcı ise son değiştirdiği yere dönmek ister.
    OndaTrailPlace? _at;

    /// <summary>Kısayolun götüreceği yerin sırası; yoksa -1.</summary>
    int NextIndex(List<OndaTrailPlace> items) => TrailHistory<OndaTrailPlace>.Next(items, p => (p == items[0] || p == _at) && IsHere(p), p => !IsBlocked(p));

    /// <summary>Test: odaktaki kontrol.</summary>
    internal Func<Control?> Focused = FocusedControl;

    // ---------------- Gitme ----------------

    public bool GoBack()
    {
        var items = Reachable();
        int i = NextIndex(items);
        if (i >= 0) { Go(items[i]); return true; }
        if (items.Count == 0) OndaToast.Info(OndaStrings.Current.TrailEmpty, OndaStrings.Current.TrailTitle);
        else if (items.All(IsBlocked)) OndaToast.Warning(OndaStrings.Current.TrailBlocked);
        else System.Media.SystemSounds.Beep.Play(); // en eski yerdeyiz
        return false;
    }

    public void Go(OndaTrailPlace p)
    {
        StopWaiting();
        if (IsBlocked(p)) { OndaToast.Warning(OndaStrings.Current.TrailBlocked); return; }
        if (Live(p) is not { } c)
        {
            if (Opener(p) is { } rec) Reopen(p, rec); else Gone(p);
            return;
        }
        // kullanıcı kaydedilmemiş değişiklik sorusunda kalmayı seçerse gidilmez
        if (p.PageKey != null && c.FindForm() is OndaShell shell && !OnPage(shell, p) && !shell.Navigate(p.PageKey, p.PageParameter)) return;
        if (Arrive(p, c, p.Owner) == Step.Wait) Wait(new Waiting { Place = p, Deadline = Clock.ElapsedMilliseconds + LoadWaitMs });
    }

    // Kontrol duruyor: penceresini öne getirir, sayfasını açar, odaklanır ve kısa süre parlatır.
    Step Arrive(OndaTrailPlace p, Control c, TrailRecord? owner)
    {
        if (c.IsDisposed || c.FindForm() is not { } form) { Gone(p); return Step.Stop; }
        if (PageOf(c) is OndaPage { State: OndaPageState.Loading }) return Step.Wait;
        if (!TrailRecord.Same(OwnerOf(c), owner)) { Gone(p); return Step.Stop; }

        // Bağlantı dışarıdan gelir: programın bu kullanıcıdan gizlediği alan onunla açılmaz
        if (p.Link != null && !FieldAccess.ShownItself(c)) { ShowForm(form); Hidden(p); return Step.Stop; }

        if (!form.Visible) form.Show();
        ShowForm(form);
        FieldAccess.ShowParents(c);
        if (!c.Visible) RevealRequested?.Invoke(null, new OndaRevealEventArgs(c));
        if (!c.Visible) { Hidden(p); return Step.Stop; }

        FieldAccess.ScrollIntoView(c);

        if (c is OndaGrid g && p.Column != null && p.Row != null)
        {
            switch (g.GoToCell(p.Row.Is, p.Column))
            {
                case OndaGrid.CellGoResult.Loading: return Step.Wait;
                case OndaGrid.CellGoResult.Filtered:
                    OndaToast.Show(string.Format(OndaStrings.Current.TrailFilteredFormat, p.Record), OndaMessageKind.Info, OndaStrings.Current.TrailTitle,
                        (OndaStrings.Current.GridClearFilters, () => { if (!g.IsDisposed) { g.ClearFilters(); Go(p); } }));
                    return Step.Stop;
                case OndaGrid.CellGoResult.Gone:
                    if (p.Row.Type?.Open != null) Reopen(p, p.Row); else Gone(p);
                    return Step.Stop;
            }
            _at = p;
            if (g.CurrentCell() is { } cell) UndoFlash.Show(g, cell.Bounds);
            return Step.Done;
        }
        if (c is OndaInputBase input) input.FocusInput(); else c.Focus();
        _at = p;
        UndoFlash.Show(c);
        return Step.Done;
    }

    static void ShowForm(Form form)
    {
        if (form.WindowState == FormWindowState.Minimized) ShowWindow(form.Handle, 9); // SW_RESTORE: ekranı kaplıyorsa öyle döner
        form.Activate();
    }

    static void Hidden(OndaTrailPlace p) => OndaToast.Info(string.Format(OndaStrings.Current.TrailHiddenFormat, p.Field));

    void Gone(OndaTrailPlace p)
    {
        History.Remove(p);
        var s = OndaStrings.Current;
        OndaToast.Warning(string.Format(p.Link != null ? s.LinkNotFoundFormat : s.TrailGoneFormat, p.Record.Length > 0 ? p.Record : p.Field));
    }

    // ---------------- Kapanmış pencere ----------------

    void Reopen(OndaTrailPlace p, TrailRecord rec)
    {
        var w = new Waiting { Place = p, Reopened = rec, Opening = true, Deadline = long.MaxValue };
        foreach (var f in MyForms()) w.Before.Add((f, (f as OndaShell)?.CurrentPage));
        Wait(w);
        try { rec.Type!.Open!(rec.Key); }
        catch (Exception ex)
        {
            if (_waiting == w) StopWaiting();
            History.Remove(p);
            OndaDiagnostics.Report("OndaTrail", ex);
            OndaToast.Error(ex.Message, OndaStrings.Current.TrailOpenFailed);
            return;
        }
        w.Opening = false;
        if (_waiting != w) return; // pencere açıkken alana gidildi ya da başka yere geçildi
        LookForWindow(w);
        // açılıp kapanmış (ShowDialog) ve alan çıkmamış: beklenecek pencere kalmadı
        if (w.SawWindow && !NewWindows(w).Any()) { StopWaiting(); return; }
        w.Deadline = Clock.ElapsedMilliseconds + ReopenWaitMs;
        PollWaiting();
    }

    void Wait(Waiting w)
    {
        _waiting = w;
        if (_waitTimer == null) { _waitTimer = new System.Windows.Forms.Timer { Interval = PollMs }; _waitTimer.Tick += (_, _) => PollWaiting(); }
        _waitTimer.Start();
    }

    void StopWaiting()
    {
        _waiting = null;
        _waitTimer?.Stop();
    }

    internal void PollWaiting()
    {
        if (_waiting is not { } w) { _waitTimer?.Stop(); return; }
        var p = w.Place;
        Control? c;
        if (w.Reopened == null) p.Target.TryGetTarget(out c);
        else if (p.Link != null)
        {
            LookForWindow(w);
            if (FollowReopened(w, out c)) return;
        }
        else { LookForWindow(w); c = FindField(p, w.Reopened); }

        if (c != null)
        {
            if (Arrive(p, c, p.Link != null ? OwnerOf(c) : w.Reopened ?? p.Owner) is var step && step != Step.Wait)
            {
                if (step == Step.Done && w.Reopened != null && w.Reopened == p.Owner && p.Link == null) p.Target = new WeakReference<Control>(c);
                if (_waiting == w) StopWaiting(); // Arrive yeni bir bekleme başlatmış olabilir
                return;
            }
        }
        if (Clock.ElapsedMilliseconds < w.Deadline) return;
        StopWaiting();
        // hiçbir pencere açılmadıysa kayıt yok demektir; açıldıysa uygulama gereken ekranı göstermiştir
        if (w.Reopened != null && !w.SawWindow) Gone(p);
    }

    static IEnumerable<Form> NewWindows(Waiting w) => MyForms().Where(f =>
        f.Visible && f is not (OndaPopup or OndaLayeredWindow) && (f is OndaForm || f.GetType().Assembly != typeof(TrailEngine).Assembly)
        && !w.Before.Any(b => b.Form == f && b.Page == (f as OndaShell)?.CurrentPage));

    static void LookForWindow(Waiting w) { if (!w.SawWindow && NewWindows(w).Any()) w.SawWindow = true; }

    // Kaydı gösteren pencerede alanı arar. Kayıt tablodaki satırdan açıldıysa kolonla aynı başlığı taşıyan alan aranır.
    Control? FindField(OndaTrailPlace p, TrailRecord rec)
    {
        bool byOwner = rec == p.Owner;
        Control? Search(Control root)
        {
            foreach (Control c in root.Controls)
            {
                bool match = byOwner ? IdOf(c) == p.TargetId : FieldOf(c) == c && string.Equals(LabelOf(c), p.Field, StringComparison.CurrentCultureIgnoreCase);
                if (match && TrailRecord.Same(OwnerOf(c), rec)) return c;
                if (Search(c) is { } inner) return inner;
            }
            return null;
        }
        foreach (var f in MyForms().Reverse())
            if (f.Visible && f is not (OndaPopup or OndaLayeredWindow) && Search(f) is { } found) return found;
        return null;
    }
}
