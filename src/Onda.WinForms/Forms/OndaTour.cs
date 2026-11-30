using System.ComponentModel;
using System.IO;

namespace Onda;

/// <summary>Tur balonunun hedefe göre yeri.</summary>
public enum OndaTourPlacement
{
    /// <summary>Ekranda en çok yer olan yön seçilir.</summary>
    Auto,
    /// <summary>Balon hedefin üstünde.</summary>
    Top,
    /// <summary>Balon hedefin altında.</summary>
    Bottom,
    /// <summary>Balon hedefin solunda.</summary>
    Left,
    /// <summary>Balon hedefin sağında.</summary>
    Right,
}

/// <summary>Ürün turunun tek adımı: vurgulanacak kontrol ve balondaki anlatım.</summary>
public sealed class OndaTourStep
{
    /// <summary>Boş adım oluşturur.</summary>
    public OndaTourStep() { }

    /// <summary>Adımı hedef, başlık ve metinle oluşturur.</summary>
    public OndaTourStep(Control? target, string title, string text = "", OndaTourPlacement placement = OndaTourPlacement.Auto)
    {
        Target = target;
        Title = title ?? "";
        Text = text ?? "";
        Placement = placement;
    }

    string _title = "", _text = "", _icon = "";

    /// <summary>Vurgulanacak kontrol. null ya da görünmezse balon formun ortasında, karartma deliksiz gösterilir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? Target { get; set; }

    /// <summary>Balonun başlığı.</summary>
    [DefaultValue("")]
    public string Title { get => _title; set => _title = value ?? ""; }

    /// <summary>Balonun açıklama metni (satırlar kaydırılır).</summary>
    [DefaultValue("")]
    public string Text { get => _text; set => _text = value ?? ""; }

    /// <summary>Balonun hedefe göre yeri. Sığmazsa karşı yön, o da sığmazsa en uygun yön seçilir.</summary>
    [DefaultValue(OndaTourPlacement.Auto)]
    public OndaTourPlacement Placement { get; set; } = OndaTourPlacement.Auto;

    /// <summary>Hedefin çevresindeki vurgu boşluğu (mantıksal piksel).</summary>
    [DefaultValue(6)]
    public int Padding { get; set; } = 6;

    /// <summary>Başlığın yanındaki simge (Segoe Fluent Icons karakteri). Boşsa simge gösterilmez.</summary>
    [DefaultValue("")]
    public string Icon { get => _icon; set => _icon = value ?? ""; }

    /// <summary>Adım gösterilmeden hemen önce çalışır (ör. ilgili sekmeyi açmak). Hedef bundan sonra ölçülür.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action? BeforeShow { get; set; }

    /// <summary>Uygulamanın kullanabileceği serbest nesne.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Tag { get; set; }
}

/// <summary>Tur adımı değişince.</summary>
public class OndaTourStepEventArgs : EventArgs
{
    internal OndaTourStepEventArgs(int index, int previousIndex, OndaTourStep step)
    {
        Index = index;
        PreviousIndex = previousIndex;
        Step = step;
    }

    /// <summary>Gösterilen adımın sırası (0'dan).</summary>
    public int Index { get; }

    /// <summary>Önceki adımın sırası; ilk adımda -1.</summary>
    public int PreviousIndex { get; }

    /// <summary>Gösterilen adım.</summary>
    public OndaTourStep Step { get; }
}

/// <summary>Tur bitince.</summary>
public class OndaTourFinishedEventArgs : EventArgs
{
    internal OndaTourFinishedEventArgs(bool completed, bool ownerClosed, int lastIndex)
    {
        Completed = completed;
        OwnerClosed = ownerClosed;
        LastIndex = lastIndex;
    }

    /// <summary>true: kullanıcı son adımı da geçip "Bitir"e bastı; false: tur atlandı ya da kapatıldı.</summary>
    public bool Completed { get; }

    /// <summary>Atlandı mı (<see cref="Completed"/>'ın tersi).</summary>
    public bool Skipped => !Completed;

    /// <summary>Tur, sahip form kapandığı için sona erdi (kullanıcı kararı sayılmaz).</summary>
    public bool OwnerClosed { get; }

    /// <summary>Tur biterken gösterilen adımın sırası.</summary>
    public int LastIndex { get; }
}

/// <summary>
/// Uygulama içi ürün turu: yeni kullanıcıya ekranı adım adım tanıtır. Sahip formun üstünde karartma katmanı açar, her adımda
/// bir kontrolü yuvarlak bir "delik"le vurgular ve yanında oklu bir balon gösterir; adım değişince delik ve balon kayar.
/// Klavye: →/Enter ileri, ← geri, Esc kapat.
/// <code>
/// var tour = new OndaTour();
/// tour.Steps.Add(new OndaTourStep(_search, "Arama", "Müşteri adı, kodu ya da telefon yazın."));
/// tour.Steps.Add(new OndaTourStep(_grid, "Liste", "Satıra çift tıklayarak kartı açın."));
/// tour.ShowOnce(this, "musteriler-turu");   // yalnız ilk açılışta
/// </code>
/// </summary>
[DefaultEvent("Finished")]
public sealed class OndaTour : Component
{
    /// <summary>Test: gerçek katman açmaz; yalnız gezinme ve olaylar çalışır.</summary>
    internal static bool Headless;

    readonly List<OndaTourStep> _steps = new();
    Form? _owner;
    TourOverlay? _overlay;
    int _index = -1;
    bool _running, _disposed;
    float _dim = 0.55f;

    /// <summary>Tur adımı değişince (ilk adım dahil).</summary>
    [Category("Onda")]
    public event EventHandler<OndaTourStepEventArgs>? StepChanged;

    /// <summary>Tur bitince: sona kadar gidildi mi, atlandı mı, sahip form mu kapandı.</summary>
    [Category("Onda")]
    public event EventHandler<OndaTourFinishedEventArgs>? Finished;

    /// <summary>Tur oluşturur.</summary>
    public OndaTour() { }

    /// <summary>Tur oluşturur ve bileşeni kapsayıcıya ekler.</summary>
    public OndaTour(IContainer container) : this() { container?.Add(this); }

    // ---------------- Özellikler ----------------

    /// <summary>Turun adımları (sırayla gösterilir). Tur çalışırken değiştirilmemelidir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<OndaTourStep> Steps => _steps;

    /// <summary>Balonun altında nokta göstergesi ve "2 / 5" metni.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowProgress { get; set; } = true;

    /// <summary>Balonda "Turu atla" bağlantısı (son adımda gösterilmez).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AllowSkip { get; set; } = true;

    /// <summary>Karartmaya (delik ve balon dışına) tıklayınca tur kapanır.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool CloseOnOverlayClick { get; set; }

    /// <summary>true: delik tıklamayı vurgulanan kontrole geçirir (ör. kullanıcıya düğmeye basmasını söylemek için).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool AllowTargetInteraction { get; set; }

    /// <summary>Karartmanın koyuluğu (0..0,95).</summary>
    [Category("Onda"), DefaultValue(0.55f)]
    public float DimOpacity
    {
        get => _dim;
        set { _dim = MathX.Clamp(value, 0f, 0.95f); _overlay?.Rerender(); }
    }

    /// <summary>"İleri" düğmesinin metni; boşsa <see cref="OndaStrings"/> kullanılır.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? NextText { get; set; }

    /// <summary>"Geri" düğmesinin metni; boşsa <see cref="OndaStrings"/> kullanılır.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? BackText { get; set; }

    /// <summary>Son adımdaki "Bitir" düğmesinin metni; boşsa <see cref="OndaStrings"/> kullanılır.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? FinishText { get; set; }

    /// <summary>"Turu atla" bağlantısının metni; boşsa <see cref="OndaStrings"/> kullanılır.</summary>
    [Category("Onda"), DefaultValue(null)]
    public string? SkipText { get; set; }

    /// <summary>Tur şu an gösteriliyor mu.</summary>
    [Browsable(false)]
    public bool IsRunning => _running;

    /// <summary>Gösterilen adımın sırası; çalışmıyorsa -1.</summary>
    [Browsable(false)]
    public int CurrentIndex => _running ? _index : -1;

    internal string NextLabel => NextText ?? OndaStrings.Current.TourNext;
    internal string BackLabel => BackText ?? OndaStrings.Current.TourBack;
    internal string FinishLabel => FinishText ?? OndaStrings.Current.TourFinish;
    internal string SkipLabel => SkipText ?? OndaStrings.Current.TourSkip;

    // ---------------- Gezinme ----------------

    /// <summary>Turu <paramref name="owner"/> formunun üzerinde ilk adımdan başlatır. Çalışıyorsa önce kapatılır; adım yoksa bir şey yapmaz.</summary>
    public void Start(Form owner)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (_disposed) throw new ObjectDisposedException(nameof(OndaTour));
        if (_running) Stop();
        if (_steps.Count == 0) return;

        _owner = owner;
        _running = true;
        _index = -1;
        owner.FormClosed += OwnerClosed;
        if (!Headless) _overlay = new TourOverlay(this, owner);
        Enter(0);
    }

    /// <summary>Sonraki adıma geçer; son adımdaysa turu "tamamlandı" diye bitirir.</summary>
    public void Next()
    {
        if (!_running) return;
        if (_index >= _steps.Count - 1) Finish(completed: true, ownerClosed: false);
        else Enter(_index + 1);
    }

    /// <summary>Önceki adıma döner (ilk adımda bir şey yapmaz).</summary>
    public void Back()
    {
        if (!_running || _index <= 0) return;
        Enter(_index - 1);
    }

    /// <summary>Verilen sıradaki adıma atlar.</summary>
    public void GoTo(int index)
    {
        if (!_running || index < 0 || index >= _steps.Count || index == _index) return;
        Enter(index);
    }

    /// <summary>Turu kapatır (<see cref="Finished"/> olayında <see cref="OndaTourFinishedEventArgs.Completed"/> false).</summary>
    public void Stop() => Finish(completed: false, ownerClosed: false);

    void Enter(int index)
    {
        int prev = _index;
        _index = index;
        var step = _steps[index];
        step.BeforeShow?.Invoke();
        if (!_running || _index != index) return; // BeforeShow turu durdurdu ya da başka adıma gitti
        _overlay?.ShowStep(step, index, _steps.Count, animate: prev >= 0);
        StepChanged?.Invoke(this, new OndaTourStepEventArgs(index, prev, step));
    }

    void Finish(bool completed, bool ownerClosed)
    {
        if (!_running) return;
        _running = false;
        int last = _index;
        _index = -1;
        var owner = _owner;
        _owner = null;
        if (owner != null) owner.FormClosed -= OwnerClosed;
        var overlay = _overlay;
        _overlay = null;
        if (overlay != null)
        {
            if (ownerClosed) overlay.Abort(); else overlay.FadeOutAndClose();
        }
        Finished?.Invoke(this, new OndaTourFinishedEventArgs(completed, ownerClosed, last));
    }

    void OwnerClosed(object? sender, FormClosedEventArgs e) => Finish(completed: false, ownerClosed: true);

    internal void OnBalloonNext() => Next();
    internal void OnBalloonBack() => Back();
    internal void OnBalloonSkip() => Stop();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            if (_running)
            {
                _running = false;
                if (_owner != null) _owner.FormClosed -= OwnerClosed;
                _owner = null;
                _overlay?.Abort();
                _overlay = null;
            }
        }
        base.Dispose(disposing);
    }

    // ---------------- Bir kez göster ----------------

    /// <summary>
    /// Turu yalnız <paramref name="key"/> anahtarı için daha önce tamamlanmadı/atlanmadıysa başlatır. Tur kullanıcı kararıyla biterse
    /// (bitir, atla, kapat) anahtar <c>%LOCALAPPDATA%\Onda\tours.txt</c> dosyasına yazılır; dosya okunamıyorsa tur gösterilir.
    /// Sahip form turun ortasında kapanırsa anahtar yazılmaz. Dönüş: tur başlatıldı mı.
    /// </summary>
    public bool ShowOnce(Form owner, string key)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Anahtar boş olamaz.", nameof(key));
        if (_steps.Count == 0 || IsDone(key)) return false;
        if (_running) Stop();

        EventHandler<OndaTourFinishedEventArgs>? handler = null;
        handler = (_, e) =>
        {
            Finished -= handler;
            if (!e.OwnerClosed) MarkDone(key);
        };
        Finished += handler;
        Start(owner);
        return true;
    }

    /// <summary>Anahtarın "gösterildi" kaydını siler; <see cref="ShowOnce"/> turu yeniden gösterir.</summary>
    public static void Reset(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        string k = CleanKey(key);
        try
        {
            lock (StoreLock)
            {
                string path = StorePath;
                if (!File.Exists(path)) return;
                var lines = File.ReadAllLines(path);
                var kept = lines.Where(l => !string.Equals(l.Trim(), k, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (kept.Length != lines.Length) File.WriteAllLines(path, kept);
            }
        }
        catch { /* dosya yazılamıyorsa sessizce geç */ }
    }

    /// <summary>Anahtar için tur daha önce tamamlandı ya da atlandı mı.</summary>
    public static bool WasShown(string key) => !string.IsNullOrWhiteSpace(key) && IsDone(key);

    static readonly object StoreLock = new();
    static string? _storePath;

    /// <summary>"Gösterildi" kayıtlarının dosyası (testte değiştirilir).</summary>
    internal static string StorePath
    {
        get => _storePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onda", "tours.txt");
        set => _storePath = value;
    }

    static string CleanKey(string key) => key.Replace('\r', ' ').Replace('\n', ' ').Trim();

    internal static bool IsDone(string key)
    {
        string k = CleanKey(key);
        try
        {
            lock (StoreLock)
            {
                string path = StorePath;
                if (!File.Exists(path)) return false;
                foreach (var l in File.ReadLines(path))
                    if (string.Equals(l.Trim(), k, StringComparison.OrdinalIgnoreCase)) return true;
            }
        }
        catch { /* okunamıyorsa gösterilmemiş say */ }
        return false;
    }

    internal static void MarkDone(string key)
    {
        string k = CleanKey(key);
        if (k.Length == 0 || IsDone(k)) return;
        try
        {
            lock (StoreLock)
            {
                string path = StorePath;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.AppendAllLines(path, new[] { k });
            }
        }
        catch { /* yazılamıyorsa tur bir sonraki açılışta yine görünür */ }
    }
}
