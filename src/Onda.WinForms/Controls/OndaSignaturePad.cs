using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Onda;

/// <summary>
/// İmza alanı (teslim fişi, servis formu, sözleşme onayı): fare/kalem hareketi zaman damgalı noktalar olarak toplanır,
/// çizgi orta nokta Bezier tekniğiyle yumuşatılır, kalınlık hıza göre değişir (hızlı → ince, yavaş → kalın).
/// Çizim sırasında yalnız son parça çizilir; biten vuruşlar bir arka bitmapte önbelleklenir.
/// PNG, SVG ve veritabanına yazılabilir kompakt metin (<see cref="ToData"/>) olarak dışa aktarılır.
/// </summary>
[ToolboxItem(true), DefaultEvent("SignatureChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaSignaturePad))]
public class OndaSignaturePad : OndaControl, IOndaAccessible
{
    static readonly Color DefaultExportColor = Color.FromArgb(20, 30, 70);
    const float MinMove = 0.8f;

    readonly List<OndaSignatureStroke> _strokes = new();
    readonly ReadOnlyCollection<OndaSignatureStroke> _strokesView;
    List<OndaSignatureStroke>? _cleared;
    float _clearedW, _clearedH;
    float _refW, _refH;

    Color _pen = Color.Empty, _export = DefaultExportColor;
    float _minW = 1.1f, _maxW = 3.4f;
    bool _readOnly, _required;
    string _caption = "", _hint = "", _error = "";

    // çizim sürerken
    bool _drawing;
    readonly List<OndaInkPoint> _pts = new();
    readonly List<float> _ws = new();
    InkWidthState _wst;
    long _t0;
    Rectangle _lastTail;

    Bitmap? _cache;
    bool _cacheDirty = true;
    Color _cacheColor;

    enum Btn { None, Undo, Clear }
    Btn _hoverBtn = Btn.None, _pressBtn = Btn.None;

    /// <summary>İmza içeriği değişince (vuruş bitti, geri alındı, temizlendi, veri yüklendi).</summary>
    public event EventHandler? SignatureChanged;

    /// <summary>Bir vuruş tamamlanınca (fare bırakıldı).</summary>
    public event EventHandler<OndaStrokeEventArgs>? StrokeCompleted;

    /// <summary>İmza alanını oluşturur.</summary>
    public OndaSignaturePad()
    {
        _strokesView = new ReadOnlyCollection<OndaSignatureStroke>(_strokes);
        TabStop = true;
        Cursor = Cursors.Cross;
        Size = new Size(Dpi(360), Dpi(170));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _cache?.Dispose(); _cache = null; }
        base.Dispose(disposing);
    }

    // ---------------- Özellikler ----------------

    /// <summary>Kalem rengi. Boşsa temanın metin rengi (koyu temada açık renk) kullanılır.</summary>
    [Category("Onda"), Description("Kalem rengi. Boşsa temanın metin rengi.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color PenColor
    {
        get => _pen;
        set { _pen = value; Dirty(); }
    }

    bool ShouldSerializePenColor() => !_pen.IsEmpty;
    void ResetPenColor() => PenColor = Color.Empty;

    /// <summary>Dışa aktarımda (PNG, SVG) kullanılan kalem rengi; varsayılan koyu lacivert, tema ne olursa olsun.</summary>
    [Category("Onda"), Description("PNG/SVG çıktısındaki kalem rengi.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Color ExportPenColor
    {
        get => _export;
        set { _export = value.IsEmpty ? DefaultExportColor : value; }
    }

    bool ShouldSerializeExportPenColor() => _export != DefaultExportColor;
    void ResetExportPenColor() => ExportPenColor = DefaultExportColor;

    /// <summary>En ince kalem kalınlığı (mantıksal piksel; hızlı çizgide).</summary>
    [Category("Onda"), DefaultValue(1.1f)]
    public float MinPenWidth
    {
        get => _minW;
        set { _minW = MathX.Clamp(value, 0.3f, 12f); if (_maxW < _minW) _maxW = _minW; Dirty(); }
    }

    /// <summary>En kalın kalem kalınlığı (mantıksal piksel; yavaş çizgide).</summary>
    [Category("Onda"), DefaultValue(3.4f)]
    public float MaxPenWidth
    {
        get => _maxW;
        set { _maxW = MathX.Clamp(value, 0.3f, 16f); if (_minW > _maxW) _minW = _maxW; Dirty(); }
    }

    /// <summary>Salt okunur: çizilemez, düğmeler gizlenir (kayıtlı imzayı göstermek için).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            if (_readOnly == value) return;
            _readOnly = value;
            if (value) AbortStroke();
            TabStop = !value;
            Cursor = value ? Cursors.Default : Cursors.Cross;
            _hoverBtn = Btn.None;
            Invalidate();
        }
    }

    /// <summary>Boş bırakılamaz: <see cref="ValidateInput"/> (ve <see cref="OndaValidate.All(Control)"/>) boşsa hata gösterir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Required
    {
        get => _required;
        set { _required = value; Invalidate(); }
    }

    /// <summary>Çizginin altındaki alt yazı. Örn: "Ad Soyad • 01.12.2026 14:20".</summary>
    [Category("Onda"), DefaultValue("")]
    public string Caption
    {
        get => _caption;
        set { _caption = value ?? ""; Invalidate(); }
    }

    /// <summary>Boşken ortada görünen ipucu; boşsa <see cref="OndaStrings.SignatureHint"/>.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Hint
    {
        get => _hint;
        set { _hint = value ?? ""; Invalidate(); }
    }

    /// <summary>Gösterilen hata metni (yoksa boş).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ErrorText => _error;

    /// <summary>Hata var mı?</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasError => _error.Length > 0;

    /// <summary>Hiç vuruş yok mu?</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsEmpty => _strokes.Count == 0;

    /// <summary>Geri alınabilecek bir şey var mı (son vuruş ya da son temizleme)?</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanUndo => _strokes.Count > 0 || _cleared != null;

    /// <summary>Vuruşlar (salt okunur). Koordinatlar mantıksal (96 DPI) birimdedir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<OndaSignatureStroke> Strokes => _strokesView;

    // ---------------- İşlemler ----------------

    /// <summary>İmzayı siler. Hemen ardından <see cref="Undo"/> (ya da Ctrl+Z) silinen imzayı geri getirir.</summary>
    public void Clear()
    {
        AbortStroke();
        if (_strokes.Count == 0) return;
        _cleared = new List<OndaSignatureStroke>(_strokes);
        _clearedW = _refW; _clearedH = _refH;
        _strokes.Clear();
        Dirty();
        RaiseChanged();
    }

    /// <summary>
    /// Son vuruşu geri alır; imza az önce temizlenmişse temizlenen imzayı geri getirir.
    /// Geri alınacak bir şey yoksa false döner.
    /// </summary>
    public bool Undo()
    {
        AbortStroke();
        if (_strokes.Count == 0 && _cleared != null)
        {
            _strokes.AddRange(_cleared);
            _refW = _clearedW; _refH = _clearedH;
            _cleared = null;
            Dirty();
            RaiseChanged();
            return true;
        }
        if (_strokes.Count == 0) return false;
        _strokes.RemoveAt(_strokes.Count - 1);
        Dirty();
        RaiseChanged();
        return true;
    }

    /// <summary>
    /// Zorunluysa ve boşsa hata gösterir. <see cref="OndaValidate.All(Control)"/> bunu otomatik çağırır.
    /// </summary>
    public bool ValidateInput()
    {
        string err = _required && IsEmpty ? OndaStrings.Current.SignatureRequired : "";
        SetError(err);
        return err.Length == 0;
    }

    /// <summary>Hata metnini elle gösterir (boş: hatayı kaldırır).</summary>
    public void SetError(string? message)
    {
        _error = message ?? "";
        A11yNotify(AccessibleEvents.DescriptionChange);
        Invalidate();
    }

    void RaiseChanged()
    {
        SignatureChanged?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.ValueChange);
        Invalidate();
    }

    void Dirty() { _cacheDirty = true; Invalidate(); }

    // ---------------- Dışa aktarım ----------------

    /// <summary>
    /// İmzayı bitmap olarak üretir. <paramref name="trim"/> açıkken imza kırpılır, kenar boşluğuyla ortalanıp boyuta sığdırılır;
    /// kapalıyken bütün imza alanı sığdırılır. Kalem rengi <see cref="ExportPenColor"/>'dır; saydam değilse arka plan beyazdır.
    /// </summary>
    public Bitmap ToImage(int width, int height, bool transparent = true, bool trim = true)
    {
        if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
        if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
        var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Smooth();
        g.Clear(transparent ? Color.Transparent : Color.White);
        if (_strokes.Count == 0) return bmp;

        var samples = AllSamples();
        var b = InkMath.Bounds(samples);
        (float S, float X, float Y) f;
        if (trim) f = InkMath.FitBox(b, width, height, Math.Max(2f, Math.Min(width, height) * 0.08f));
        else f = InkMath.FitBox(RectangleF.Union(new RectangleF(0, 0, _refW, _refH), b), width, height, 0f);
        g.TranslateTransform(f.X, f.Y);
        g.ScaleTransform(f.S, f.S);
        using var br = new SolidBrush(_export);
        foreach (var s in samples) InkMath.Draw(g, s, br);
        return bmp;
    }

    /// <summary>İmzayı saydam PNG olarak kaydeder (kırpılmış, kenar boşluklu, ortalanmış).</summary>
    public void SavePng(string path, int width = 600, int height = 240)
    {
        if (path == null) throw new ArgumentNullException(nameof(path));
        using var bmp = ToImage(width, height, true, true);
        bmp.Save(path, ImageFormat.Png);
    }

    /// <summary>
    /// İmzayı SVG olarak üretir: her vuruş, hıza göre değişen kalınlığı koruyan dolu bir yol
    /// (<c>&lt;path d="…"&gt;</c>), uçlar yuvarlak. Görünüm kutusu imzaya kırpılmıştır.
    /// </summary>
    public string ToSvg()
    {
        var samples = AllSamples();
        var b = InkMath.Bounds(samples);
        RectangleF view = b.IsEmpty ? new RectangleF(0, 0, _refW > 0 ? _refW : 300f, _refH > 0 ? _refH : 120f) : RectangleF.Inflate(b, 4f, 4f);
        return InkMath.ToSvg(samples, view, _export);
    }

    /// <summary>
    /// Veritabanında saklamak için kompakt metin ("OSG1." + base64; nokta farkları değişken uzunlukla). İmza boşsa boş metin.
    /// <see cref="LoadData"/> ile geri yüklenir.
    /// </summary>
    public string ToData() => InkMath.Encode(_strokes, _refW, _refH);

    /// <summary>
    /// <see cref="ToData"/> çıktısını yükler (boş metin imzayı siler). Bozuk veride <see cref="FormatException"/> fırlatır.
    /// Koordinatlar mantıksal olduğundan imza her DPI'da ve her boyutta orantılı görünür.
    /// </summary>
    public void LoadData(string? data)
    {
        AbortStroke();
        if (string.IsNullOrWhiteSpace(data))
        {
            _strokes.Clear();
            _cleared = null;
            Dirty();
            RaiseChanged();
            return;
        }
        var (list, w, h) = InkMath.Decode(data!);
        _strokes.Clear();
        _strokes.AddRange(list);
        _refW = w; _refH = h;
        _cleared = null;
        if (_error.Length > 0 && _strokes.Count > 0) _error = "";
        Dirty();
        RaiseChanged();
    }

    /// <summary>
    /// Vuruşları dışarıdan yükler (ör. bir imza tabletinden ya da başka bir sistemden gelen noktalar).
    /// Koordinatlar <paramref name="width"/> × <paramref name="height"/> mantıksal alana göredir; imza kontrol boyutuna orantılı sığdırılır.
    /// </summary>
    public void LoadStrokes(IEnumerable<OndaSignatureStroke> strokes, float width, float height)
    {
        if (strokes == null) throw new ArgumentNullException(nameof(strokes));
        if (width <= 0f) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0f) throw new ArgumentOutOfRangeException(nameof(height));
        AbortStroke();
        _strokes.Clear();
        _strokes.AddRange(strokes.Where(s => s != null));
        _refW = width; _refH = height;
        _cleared = null;
        if (_error.Length > 0 && _strokes.Count > 0) _error = "";
        Dirty();
        RaiseChanged();
    }

    List<List<InkSample>> AllSamples()
    {
        var r = new List<List<InkSample>>(_strokes.Count);
        foreach (var s in _strokes) r.Add(s.Samples(_minW, _maxW));
        return r;
    }

    // ---------------- Testler için iç kapılar ----------------

    /// <summary>Test: fare olmadan bir vuruş ekler (ilk vuruşta mürekkep alanı verilen boyuta ayarlanır).</summary>
    internal void AddStroke(OndaSignatureStroke stroke, float inkW = 0f, float inkH = 0f)
    {
        if (_strokes.Count == 0 && inkW > 0f && inkH > 0f) { _refW = inkW; _refH = inkH; }
        _strokes.Add(stroke);
        _cleared = null;
        Dirty();
        RaiseChanged();
    }

    /// <summary>Test: mürekkep alanının mantıksal boyutu.</summary>
    internal SizeF InkSize => new(_refW, _refH);

    /// <summary>Test: kırpılmış imzanın sınır kutusu (kalem kalınlığı dahil, mantıksal birim).</summary>
    internal RectangleF InkBounds() => InkMath.Bounds(AllSamples());

    /// <summary>Test: mürekkep → piksel dönüşümü (ölçek ve kayma).</summary>
    internal (float S, float X, float Y) InkTransform() => InkMath.Fit(_refW, _refH, ClientSize.Width, ClientSize.Height);

    // ---------------- Çizim sürecinde ----------------

    (float S, float X, float Y) Xf => InkMath.Fit(_refW, _refH, ClientSize.Width, ClientSize.Height);

    Color PenEff => _pen.IsEmpty ? C.Text : _pen;

    OndaInkPoint MakePoint(Point p)
    {
        var xf = Xf;
        float s = xf.S <= 0f ? 1f : xf.S;
        long ticks = Stopwatch.GetTimestamp() - _t0;
        int t = (int)(ticks * 1000L / Stopwatch.Frequency);
        int px = MathX.Clamp(p.X, 0, Math.Max(0, ClientSize.Width - 1)), py = MathX.Clamp(p.Y, 0, Math.Max(0, ClientSize.Height - 1));
        return new OndaInkPoint((px - xf.X) / s, (py - xf.Y) / s, t);
    }

    void BeginStroke(Point p)
    {
        if (_strokes.Count == 0 || _refW <= 0f)
        {
            _refW = Math.Max(1f, ClientSize.Width / DpiScale);
            _refH = Math.Max(1f, ClientSize.Height / DpiScale);
        }
        if (_error.Length > 0) { _error = ""; A11yNotify(AccessibleEvents.DescriptionChange); }
        _drawing = true;
        Capture = true;
        _pts.Clear(); _ws.Clear();
        _t0 = Stopwatch.GetTimestamp();
        _pts.Add(MakePoint(p));
        _wst = new InkWidthState { Width = InkMath.InitialWidth(_minW, _maxW) };
        _ws.Add(_wst.Width);
        _lastTail = Rectangle.Empty;
        EnsureCache();
        InvalidateStroke(null);
    }

    void AddPoint(Point p)
    {
        var prev = _pts[_pts.Count - 1];
        var cur = MakePoint(p);
        float dx = cur.X - prev.X, dy = cur.Y - prev.Y;
        if (dx * dx + dy * dy < MinMove * MinMove) return;
        float w = InkMath.Advance(ref _wst, prev, cur, _minW, _maxW);
        _pts.Add(cur);
        _ws.Add(w);
        var piece = InkMath.CommittedPiece(_pts, _ws);
        if (EnsureCache()) DrawToCache(piece);
        InvalidateStroke(piece);
    }

    void FinishStroke()
    {
        if (!_drawing) return;
        _drawing = false;
        if (Capture) Capture = false;
        var tail = InkMath.Tail(_pts, _ws);
        if (EnsureCache()) DrawToCache(tail);
        var stroke = new OndaSignatureStroke(_pts);
        _pts.Clear(); _ws.Clear();
        _strokes.Add(stroke);
        _cleared = null;
        Invalidate();
        StrokeCompleted?.Invoke(this, new OndaStrokeEventArgs(stroke));
        RaiseChanged();
    }

    /// <summary>Çizimi kaydetmeden bırakır (temizle/geri al/yükle sırasında).</summary>
    void AbortStroke()
    {
        if (!_drawing) return;
        _drawing = false;
        _pts.Clear(); _ws.Clear();
        if (Capture) Capture = false;
        _cacheDirty = true;
    }

    /// <summary>Yeni parça + kuyruk için yalnız etkilenen dikdörtgeni boyatır (eski kuyruk dahil).</summary>
    void InvalidateStroke(List<InkSample>? piece)
    {
        var tail = InkMath.Tail(_pts, _ws);
        var lists = piece == null ? new[] { tail } : new[] { piece, tail };
        var b = InkMath.Bounds(lists);
        var xf = Xf;
        var r = Rectangle.Ceiling(new RectangleF(b.X * xf.S + xf.X, b.Y * xf.S + xf.Y, b.Width * xf.S, b.Height * xf.S));
        r.Inflate(Dpi(3), Dpi(3));
        var dirty = _lastTail.IsEmpty ? r : Rectangle.Union(_lastTail, r);
        _lastTail = r;
        Invalidate(dirty);
    }

    // ---------------- Önbellek ----------------

    bool EnsureCache()
    {
        var size = ClientSize;
        if (size.Width <= 0 || size.Height <= 0) return false;
        var color = PenEff;
        if (_cache != null && !_cacheDirty && _cache.Size == size && _cacheColor == color) return true;

        _cache?.Dispose();
        _cache = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        _cacheColor = color;
        _cacheDirty = false;
        using var g = Graphics.FromImage(_cache);
        g.Smooth();
        var xf = Xf;
        g.TranslateTransform(xf.X, xf.Y);
        g.ScaleTransform(xf.S, xf.S);
        using var br = new SolidBrush(color);
        foreach (var s in _strokes) InkMath.Draw(g, s.Samples(_minW, _maxW), br);
        if (_drawing && _pts.Count > 0) InkMath.Draw(g, InkMath.Smooth(_pts, _ws), br);
        return true;
    }

    void DrawToCache(IReadOnlyList<InkSample> samples)
    {
        if (_cache == null || samples.Count == 0) return;
        using var g = Graphics.FromImage(_cache);
        g.Smooth();
        var xf = Xf;
        g.TranslateTransform(xf.X, xf.Y);
        g.ScaleTransform(xf.S, xf.S);
        using var br = new SolidBrush(_cacheColor);
        InkMath.Draw(g, samples, br);
    }

    protected override void OnThemeChanged() => _cacheDirty = true;
    protected override void OnDpiScaleChanged() => _cacheDirty = true;

    // ---------------- Düğmeler ----------------

    int BtnSize => Dpi(28);

    IEnumerable<(Btn Btn, Rectangle Rect)> ButtonRects()
    {
        if (_readOnly) yield break;
        var list = new List<Btn>(2);
        if (CanUndo) list.Add(Btn.Undo);
        if (!IsEmpty) list.Add(Btn.Clear);
        int x = Width - Dpi(8) - BtnSize * list.Count - Dpi(2) * Math.Max(0, list.Count - 1);
        foreach (var b in list)
        {
            yield return (b, new Rectangle(x, Dpi(8), BtnSize, BtnSize));
            x += BtnSize + Dpi(2);
        }
    }

    Btn HitButton(Point p)
    {
        foreach (var (b, r) in ButtonRects()) if (r.Contains(p)) return b;
        return Btn.None;
    }

    static string BtnText(Btn b) => b == Btn.Undo ? OndaStrings.Current.Undo : OndaStrings.Current.Clear;
    static string BtnShortcut(Btn b) => b == Btn.Undo ? "Ctrl+Z" : "Del";

    void PerformButton(Btn b)
    {
        if (b == Btn.Undo) Undo();
        else if (b == Btn.Clear) Clear();
        _hoverBtn = Btn.None;
        Invalidate();
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;
        var b = HitButton(e.Location);
        if (b != Btn.None)
        {
            _pressBtn = b;
            OndaTooltip.Hide();
            Invalidate();
            return;
        }
        if (_readOnly) return;
        BeginStroke(e.Location);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drawing) { AddPoint(e.Location); return; }
        var b = HitButton(e.Location);
        Cursor = b != Btn.None ? Cursors.Hand : _readOnly ? Cursors.Default : Cursors.Cross;
        if (b == _hoverBtn) return;
        _hoverBtn = b;
        if (b == Btn.None) OndaTooltip.Hide();
        else
        {
            foreach (var (bb, r) in ButtonRects())
                if (bb == b) { OndaTooltip.Show(this, r, BtnText(b), null, delayMs: 350, shortcut: BtnShortcut(b)); break; }
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (_pressBtn != Btn.None)
        {
            var b = _pressBtn;
            _pressBtn = Btn.None;
            if (HitButton(e.Location) == b) PerformButton(b);
            else Invalidate();
            return;
        }
        if (_drawing)
        {
            AddPoint(e.Location);
            FinishStroke();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hoverBtn != Btn.None) { _hoverBtn = Btn.None; OndaTooltip.Hide(); Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (_drawing && !Capture) FinishStroke();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        if (_drawing) FinishStroke();
        base.OnLostFocus(e);
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Delete or Keys.Back || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_readOnly || e.Handled) return;
        if (e.KeyCode is Keys.Delete or Keys.Back && !e.Control && !e.Alt)
        {
            Clear();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Z && e.Control && !e.Alt && !e.Shift)
        {
            Undo();
            e.Handled = true;
        }
    }

    // ---------------- Çizim ----------------

    int BottomZone => Math.Min(Dpi(34), Height / 4);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float rad = Dpi((float)OndaTheme.Radius);
        var box = new RectangleF(0, 0, Width, Height);
        bool err = HasError;
        var fill = Enabled ? ColorX.Blend(c.Surface, c.SurfaceAlt, 0.4f) : c.SurfaceAlt;
        Gfx.FillRound(g, fill, box, rad);

        int pad = Dpi(16), baseY = Height - BottomZone;
        var muted = ColorX.Blend(fill, c.TextMuted, 0.65f);

        // imza çizgisi ve ×
        using (var pen = new Pen(ColorX.Alpha(c.BorderStrong, 210), Dpi(1f)) { DashStyle = DashStyle.Custom, DashPattern = new[] { 4f, 4f } })
            g.DrawLine(pen, pad, baseY, Width - pad, baseY);
        Gfx.Text(g, "×", OndaTheme.FontSemiboldLarge, new Rectangle(pad, baseY - Dpi(28), Dpi(20), Dpi(26)), ColorX.Blend(fill, c.TextMuted, 0.8f),
            TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        // ipucu
        if (IsEmpty && !_drawing)
        {
            var S = OndaStrings.Current;
            string text = _readOnly ? S.SignatureEmptyState : _hint.Length > 0 ? _hint : S.SignatureHint;
            var area = new Rectangle(0, 0, Width, Math.Max(1, baseY - Dpi(4)));
            int tw = Gfx.Measure(text, OndaTheme.Font).Width + Dpi(4);
            int iw = _readOnly ? 0 : Dpi(24);
            int x0 = (Width - tw - iw) / 2;
            if (iw > 0) Gfx.Text(g, "", OndaTheme.IconFont, new Rectangle(x0, area.Y, iw, area.Height), muted, Gfx.Center);
            Gfx.Text(g, text, OndaTheme.Font, new Rectangle(x0 + iw, area.Y, tw, area.Height), muted, Gfx.Center);
        }

        // mürekkep (yuvarlak kutuya kırpılır)
        var st = g.Save();
        using (var clip = Gfx.Round(box, rad)) g.SetClip(clip, CombineMode.Intersect);
        if (EnsureCache() && _cache != null)
        {
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.DrawImageUnscaled(_cache, 0, 0);
        }
        if (_drawing)
        {
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var xf = Xf;
            g.TranslateTransform(xf.X, xf.Y);
            g.ScaleTransform(xf.S, xf.S);
            using var br = new SolidBrush(PenEff);
            InkMath.Draw(g, InkMath.Tail(_pts, _ws), br);
        }
        g.Restore(st);

        // kenarlık ve odak halkası
        bool focus = Focused && Enabled && !_readOnly;
        var border = err ? c.Danger : focus ? c.Primary : ColorX.Blend(c.Border, c.BorderStrong, HoverT);
        Gfx.DrawRound(g, border, box, rad, Dpi(err || focus ? 1.6f : 1f));
        if (focus)
        {
            var halo = RectangleF.Inflate(box, -Dpi(1.2f), -Dpi(1.2f));
            Gfx.DrawRound(g, ColorX.Alpha(err ? c.Danger : c.Primary, 60), halo, Math.Max(1f, rad - Dpi(1.2f)), Dpi(3f));
        }

        // alt yazı ya da hata
        var row = new Rectangle(pad, baseY + Dpi(4), Math.Max(1, Width - pad * 2), Math.Max(1, BottomZone - Dpi(8)));
        if (err)
        {
            Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(row.X, row.Y, Dpi(16), row.Height), c.Danger, Gfx.Center);
            Gfx.Text(g, _error, OndaTheme.FontSmall, new Rectangle(row.X + Dpi(20), row.Y, row.Width - Dpi(20), row.Height), c.Danger);
        }
        else if (_caption.Length > 0)
            Gfx.Text(g, _caption, OndaTheme.FontSmall, row, c.TextMuted);

        // mini düğmeler
        foreach (var (b, r) in ButtonRects())
        {
            bool hov = _hoverBtn == b, down = _pressBtn == b;
            if (hov || down) Gfx.FillRound(g, ColorX.Alpha(c.Text, down ? 34 : 18), r, Dpi(7f));
            Gfx.Text(g, b == Btn.Undo ? "" : "", OndaTheme.IconFont, r, hov || down ? c.Text : c.TextMuted, Gfx.Center);
        }
    }

    // ---------------- Erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Graphic;
    string IOndaAccessible.A11yName => AccessibleName ?? OndaStrings.Current.SignatureName;
    string? IOndaAccessible.A11yValue => IsEmpty ? OndaStrings.Current.SignatureEmptyState : OndaStrings.Current.SignatureSignedState;
    string? IOndaAccessible.A11yDescription => _error.Length > 0 ? _error : _caption.Length > 0 ? _caption : null;
    AccessibleStates IOndaAccessible.A11yState => (_readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None);
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => ButtonRects().Count();
    OndaA11yChild IOndaAccessible.A11yChild(int index)
    {
        var (b, r) = ButtonRects().ElementAt(index);
        return new OndaA11yChild(BtnText(b), AccessibleRole.PushButton, AccessibleStates.Focusable, r, null, OndaStrings.Current.ActionClick);
    }
    void IOndaAccessible.A11yChildAction(int index)
    {
        var list = ButtonRects().ToList();
        if (index >= 0 && index < list.Count) PerformButton(list[index].Btn);
    }
}
