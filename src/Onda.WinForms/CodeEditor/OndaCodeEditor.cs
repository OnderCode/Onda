using System.ComponentModel;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary>Kod düzenleyicinin varsayılan yazı tipi: Cascadia Mono varsa o, yoksa Consolas.</summary>
internal static class CodeFonts
{
    static Font? _mono;

    public static Font Mono => _mono ??= Create();

    static Font Create()
    {
        try
        {
            using var fonts = new InstalledFontCollection();
            if (fonts.Families.Any(f => f.Name == "Cascadia Mono")) return new Font("Cascadia Mono", 10.5f);
        }
        catch { /* yedek yazı tipi */ }
        return new Font("Consolas", 10.5f);
    }
}

internal static class CodeNative
{
    [StructLayout(LayoutKind.Sequential)]
    struct CompositionForm { public int Style, X, Y, L, T, R, B; }

    [DllImport("imm32.dll")] static extern IntPtr ImmGetContext(IntPtr hwnd);
    [DllImport("imm32.dll")] static extern bool ImmSetCompositionWindow(IntPtr himc, ref CompositionForm cf);
    [DllImport("imm32.dll")] static extern bool ImmReleaseContext(IntPtr hwnd, IntPtr himc);

    /// <summary>IME bileşim penceresini imlecin yanına taşır.</summary>
    public static void MoveImeWindow(IntPtr hwnd, int x, int y)
    {
        try
        {
            var himc = ImmGetContext(hwnd);
            if (himc == IntPtr.Zero) return;
            var cf = new CompositionForm { Style = 2, X = x, Y = y };
            ImmSetCompositionWindow(himc, ref cf);
            ImmReleaseContext(hwnd, himc);
        }
        catch { /* IME yoksa sessizce geç */ }
    }
}

/// <summary>
/// Sıfırdan çizilen kod düzenleyici: satır numaraları, sözdizimi renklendirme (SQL, JSON, C#, XML), geri al/yinele,
/// otomatik girinti ve parantez kapatma, bul/değiştir (Ctrl+F / Ctrl+H), satıra git (Ctrl+G), otomatik tamamlama (Ctrl+Space)
/// ve tanılar (dalgalı alt çizgi). Yalnız görünen satırlar çizilir; on binlerce satırda akıcıdır.
/// Satır sonları metinde '\n' olarak tutulur. Satır ve sütun numaraları 1 tabanlıdır. Sözcük kaydırma (WordWrap) yoktur.
/// </summary>
[ToolboxItem(true), DefaultEvent("TextChanged"), DefaultProperty("Language")]
public partial class OndaCodeEditor : OndaControl, IOndaAccessible
{
    readonly CodeBuffer _buf = new();
    bool _readOnly, _showLineNumbers = true, _autoComplete = true, _autoClose = true, _insertSpaces = true;
    int _tabSize = 4;
    int _scrollX, _scrollY;
    int _charW = 8, _lineH = 20, _metricsDpi;
    Font? _metricsFont;
    int _maxVCols = 1;
    bool _maxDirty = true;
    char _pendingHigh;
    int _lastA11yLine = -1;
    System.Windows.Forms.Timer? _blink;
    bool _caretOn = true;

    /// <summary>İmleç ya da seçim değişince.</summary>
    public event EventHandler? CaretMoved;

    /// <summary>Düzenleyiciyi oluşturur.</summary>
    public OndaCodeEditor()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
        TabStop = true;
        Cursor = Cursors.IBeam;
        base.Font = CodeFonts.Mono;
        _buf.TextChanged += (_, _) => HandleTextChanged();
        _buf.SelectionChanged += (_, _) => HandleSelectionChanged();
    }

    /// <inheritdoc />
    protected override Size DefaultSize => new Size(480, 320);

    private protected override Font DefaultThemeFont => CodeFonts.Mono;

    // ---------------- özellikler ----------------

    /// <summary>Düzenleyicinin metni (satır sonu '\n').</summary>
    [Category("Onda"), DefaultValue(""), Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _buf.Doc.GetText();
        set => _buf.SetText(value ?? "");
    }

    /// <summary>Satırlar (salt okunur görünüm; satır sonu karakteri içermez).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<string> Lines => _buf.Doc.Lines;

    /// <summary>Satır sayısı (en az 1).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int LineCount => _buf.Doc.LineCount;

    /// <summary>Seçimin başlangıcı (metnin başından karakter sırası).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart
    {
        get => _buf.Doc.OffsetOf(_buf.SelStart);
        set => Select(value, SelectionLength);
    }

    /// <summary>Seçimin uzunluğu (karakter).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength
    {
        get => _buf.Doc.OffsetOf(_buf.SelEnd) - _buf.Doc.OffsetOf(_buf.SelStart);
        set => Select(SelectionStart, value);
    }

    /// <summary>Seçili metin.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedText => _buf.SelectedText;

    /// <summary>İmlecin satırı (1 tabanlı).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CaretLine => _buf.Caret.Line + 1;

    /// <summary>İmlecin sütunu (1 tabanlı; sekme tek karakter sayılır).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CaretColumn => _buf.Caret.Col + 1;

    /// <summary>Yalnız okunur: metin değiştirilemez, kopyalama ve gezinme çalışır.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set { _readOnly = value; HideCompletion(); Invalidate(); }
    }

    /// <summary>Solda satır numaralarını (ve tanı noktalarını) göster.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowLineNumbers
    {
        get => _showLineNumbers;
        set { _showLineNumbers = value; Invalidate(); }
    }

    /// <summary>Sekme genişliği (1–16 karakter).</summary>
    [Category("Onda"), DefaultValue(4)]
    public int TabSize
    {
        get => _tabSize;
        set { _tabSize = MathX.Clamp(value, 1, 16); _buf.TabSize = _tabSize; _maxDirty = true; Invalidate(); }
    }

    /// <summary>Tab tuşu boşluk girsin (true) ya da sekme karakteri (false).</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool InsertSpaces
    {
        get => _insertSpaces;
        set { _insertSpaces = value; _buf.InsertSpaces = value; }
    }

    /// <summary>Parantez ve tırnakları otomatik kapat, kapanışın üzerine yaz, seçimi çevrele.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AutoClosePairs
    {
        get => _autoClose;
        set { _autoClose = value; _buf.AutoClose = value; }
    }

    /// <summary>Sözdizimi renklendirme dili.</summary>
    [Category("Onda"), DefaultValue(OndaCodeLanguage.PlainText)]
    public OndaCodeLanguage Language
    {
        get => _buf.Language;
        set { _buf.Language = value; HideCompletion(); Invalidate(); }
    }

    /// <summary>Yazarken öneri listesi kendiliğinden açılsın (sağlayıcı verilmişse). Ctrl+Space her zaman çalışır.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool AutoComplete
    {
        get => _autoComplete;
        set => _autoComplete = value;
    }

    /// <summary>Geri alınabilecek bir işlem var mı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanUndo => _buf.CanUndo;

    /// <summary>Yinelenebilecek bir işlem var mı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanRedo => _buf.CanRedo;

    // ---------------- komutlar ----------------

    /// <summary>Seçimi ayarlar (karakter sırasıyla).</summary>
    public void Select(int start, int length)
    {
        var doc = _buf.Doc;
        int total = doc.OffsetOf(doc.End);
        start = MathX.Clamp(start, 0, total);
        length = MathX.Clamp(length, 0, total - start);
        _buf.Select(doc.PosOf(start), doc.PosOf(start + length));
    }

    /// <summary>Bütün metni seçer.</summary>
    public void SelectAll() => _buf.SelectAll();

    /// <summary>Son işlemi geri alır.</summary>
    public void Undo() { if (!_readOnly) _buf.Undo(); }

    /// <summary>Geri alınan işlemi yineler.</summary>
    public void Redo() { if (!_readOnly) _buf.Redo(); }

    /// <summary>Geri alma geçmişini temizler.</summary>
    public void ClearUndo() => _buf.ClearUndo();

    /// <summary>Seçimi (yoksa geçerli satırı) panoya kopyalar.</summary>
    public void Copy()
    {
        string t = _buf.HasSelection ? _buf.SelectedText : _buf.Doc[_buf.Caret.Line] + "\n";
        try { Clipboard.SetText(t.Replace("\n", Environment.NewLine)); }
        catch (System.Runtime.InteropServices.ExternalException) { /* pano başka uygulamada kilitli */ }
        catch (System.Threading.ThreadStateException) { }
    }

    /// <summary>Seçimi (yoksa geçerli satırı) keser.</summary>
    public void Cut()
    {
        Copy();
        if (_readOnly) return;
        if (_buf.HasSelection) _buf.DeleteSelection(); else _buf.DeleteLine();
    }

    /// <summary>Panodaki metni imlecin yerine yapıştırır.</summary>
    public void Paste()
    {
        if (_readOnly) return;
        string? t = null;
        try { if (Clipboard.ContainsText()) t = Clipboard.GetText(); }
        catch (System.Runtime.InteropServices.ExternalException) { }
        catch (System.Threading.ThreadStateException) { }
        if (!string.IsNullOrEmpty(t)) _buf.InsertText(t);
    }

    /// <summary>İmlecin yerine metin ekler (seçim varsa yerine geçer).</summary>
    public void InsertText(string text) { if (!_readOnly) _buf.InsertText(text); }

    /// <summary>İmleci verilen satıra (1 tabanlı) götürür ve satırı görünüm ortasına alır.</summary>
    public void GoToLine(int line)
    {
        int l = MathX.Clamp(line, 1, LineCount) - 1;
        _buf.SetCaret(new CodePos(l, 0), false);
        CenterLine(l);
    }

    void CenterLine(int l)
    {
        EnsureMetrics();
        int view = Math.Max(1, Height - 2);
        ScrollTo(_scrollX, PadTop + l * _lineH - (view - _lineH) / 2);
    }

    // ---------------- ölçüler ----------------

    void EnsureMetrics()
    {
        if (ReferenceEquals(_metricsFont, Font) && _metricsDpi == DeviceDpi) return;
        _metricsFont = Font; _metricsDpi = DeviceDpi;
        int w = Gfx.Measure(new string('M', 40), Font).Width;
        _charW = Math.Max(1, (int)Math.Round(w / 40.0));
        _lineH = Gfx.Measure("Mg", Font).Height + Dpi(5);
        _maxDirty = true;
    }

    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _metricsFont = null;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged() { _metricsFont = null; }

    int PadTop => Dpi(8);
    int Pad => Dpi(10);

    int GutterW
    {
        get
        {
            if (!_showLineNumbers) return Dpi(4);
            int digits = Math.Max(3, LineCount.ToString().Length);
            return Dpi(18) + digits * _charW + Dpi(12);
        }
    }

    int TextX0 => GutterW + Pad;
    int ViewW => Math.Max(1, Width - TextX0 - Dpi(14));
    int ViewH => Math.Max(1, Height - 2);
    int ContentH => LineCount * _lineH + PadTop * 2;

    int MaxVCols
    {
        get
        {
            if (_maxDirty)
            {
                int m = 1;
                var lines = _buf.Doc.Lines;
                for (int i = 0; i < lines.Count; i++)
                {
                    string s = lines[i];
                    int v = s.IndexOf('\t') < 0 ? s.Length : CodeText.VisualCol(s, s.Length, _tabSize);
                    if (v > m) m = v;
                }
                _maxVCols = m;
                _maxDirty = false;
            }
            return _maxVCols;
        }
    }

    int MaxScrollY => Math.Max(0, ContentH - Height);
    int MaxScrollX => Math.Max(0, MaxVCols * _charW + _charW * 4 - ViewW);

    void ScrollTo(int x, int y)
    {
        x = MathX.Clamp(x, 0, MaxScrollX);
        y = MathX.Clamp(y, 0, MaxScrollY);
        if (x == _scrollX && y == _scrollY) return;
        _scrollX = x; _scrollY = y;
        HideCompletion();
        Invalidate();
    }

    void EnsureCaretVisible()
    {
        EnsureMetrics();
        if (Height <= 0 || Width <= 0) return;
        var p = _buf.Caret;
        int top = PadTop + p.Line * _lineH, bottom = top + _lineH;
        int y = _scrollY;
        if (top - y < _lineH) y = top - _lineH;
        else if (bottom - y > ViewH - _lineH) y = bottom - ViewH + _lineH;
        int cx = CodeText.VisualCol(_buf.Doc[p.Line], p.Col, _tabSize) * _charW;
        int x = _scrollX, margin = _charW * 3;
        if (cx - x < 0) x = cx - margin;
        else if (cx + _charW - x > ViewW) x = cx + _charW - ViewW + margin;
        ScrollTo(x, y);
    }

    /// <summary>İstemci noktasının belge konumu.</summary>
    CodePos PosAt(Point pt)
    {
        EnsureMetrics();
        int y = pt.Y + _scrollY - PadTop;
        int line = y < 0 ? 0 : Math.Min(y / _lineH, LineCount - 1);
        double v = Math.Max(0, (pt.X - TextX0 + _scrollX) / (double)_charW);
        return new CodePos(line, CodeText.ColFromVisual(_buf.Doc[line], v, _tabSize));
    }

    /// <summary>Konumun istemci dikdörtgeni (imleç hücresi, 1 hücre genişliğinde).</summary>
    Rectangle CellRect(CodePos p)
    {
        EnsureMetrics();
        int vx = CodeText.VisualCol(_buf.Doc[p.Line], p.Col, _tabSize);
        return new Rectangle(TextX0 + vx * _charW - _scrollX, PadTop + p.Line * _lineH - _scrollY, _charW, _lineH);
    }

    // ---------------- olaylar ----------------

    void HandleTextChanged()
    {
        _maxDirty = true;
        _bracketDirty = true;
        _matchesDirty = true;
        if (_bar != null && _bar.Visible) RefreshFind(false);
        ClampScroll();
        OnTextChanged(EventArgs.Empty);
        Invalidate();
    }

    void ClampScroll()
    {
        _scrollX = MathX.Clamp(_scrollX, 0, MaxScrollX);
        _scrollY = MathX.Clamp(_scrollY, 0, MaxScrollY);
    }

    void HandleSelectionChanged()
    {
        _bracketDirty = true;
        _caretOn = true;
        _blink?.Stop(); _blink?.Start();
        EnsureCaretVisible();
        UpdateImeWindow();
        UpdateFindStatus();
        Invalidate();
        CaretMoved?.Invoke(this, EventArgs.Empty);
        if (_lastA11yLine != _buf.Caret.Line) { _lastA11yLine = _buf.Caret.Line; A11yNotify(AccessibleEvents.ValueChange); }
    }

    void UpdateImeWindow()
    {
        if (!IsHandleCreated || !Focused) return;
        var r = CellRect(_buf.Caret);
        CodeNative.MoveImeWindow(Handle, r.X, r.Y);
    }

    /// <inheritdoc />
    protected override void OnThemeChanged() { _tokColors = null; HideCompletion(); }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
        PositionBar();
        HideCompletion();
    }

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        StartBlink();
        UpdateImeWindow();
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        StopBlink();
        HideCompletion();
    }

    void StartBlink()
    {
        _caretOn = true;
        int ms = SystemInformation.CaretBlinkTime;
        if (ms <= 0 || ms > 2000) { Invalidate(); return; }
        _blink ??= new System.Windows.Forms.Timer();
        _blink.Interval = Math.Max(300, ms);
        _blink.Tick -= BlinkTick;
        _blink.Tick += BlinkTick;
        _blink.Start();
        Invalidate();
    }

    void StopBlink()
    {
        _blink?.Stop();
        _caretOn = true;
        Invalidate();
    }

    void BlinkTick(object? s, EventArgs e)
    {
        _caretOn = !_caretOn;
        Invalidate(CellRect(_buf.Caret));
    }

    // ---------------- klavye ----------------

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        var code = keyData & Keys.KeyCode;
        if (code == Keys.Tab) return (keyData & Keys.Control) == 0;
        if (code == Keys.Escape) return IsCompletionOpen || (_bar != null && _bar.Visible);
        return code is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            or Keys.Enter or Keys.Back or Keys.Delete || base.IsInputKey(keyData);
    }

    /// <inheritdoc />
    protected override bool IsInputChar(char charCode) => true;

    int PageRows => Math.Max(1, ViewH / Math.Max(1, _lineH) - 1);

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        OndaTooltip.Hide();
        if (HandleCompletionKey(e)) { e.Handled = e.SuppressKeyPress = true; return; }
        bool ctrl = e.Control && !e.Alt, alt = e.Alt && !e.Control, shift = e.Shift;
        bool handled = true;
        switch (e.KeyCode)
        {
            case Keys.Left: _buf.MoveLeft(shift, ctrl); break;
            case Keys.Right: _buf.MoveRight(shift, ctrl); break;
            case Keys.Up:
                if (alt) { if (!_readOnly) _buf.MoveLines(-1); }
                else if (ctrl) ScrollTo(_scrollX, _scrollY - _lineH);
                else _buf.MoveVertical(-1, shift);
                break;
            case Keys.Down:
                if (alt) { if (!_readOnly) _buf.MoveLines(1); }
                else if (ctrl) ScrollTo(_scrollX, _scrollY + _lineH);
                else _buf.MoveVertical(1, shift);
                break;
            case Keys.PageUp: _buf.MoveVertical(-PageRows, shift); break;
            case Keys.PageDown: _buf.MoveVertical(PageRows, shift); break;
            case Keys.Home: if (ctrl) _buf.DocStart(shift); else _buf.Home(shift); break;
            case Keys.End: if (ctrl) _buf.DocEnd(shift); else _buf.End(shift); break;
            case Keys.Enter: if (!_readOnly) { _buf.Enter(); AfterEnter(); } break;
            case Keys.Back: if (!_readOnly) { if (ctrl) _buf.DeleteWordLeft(); else _buf.Backspace(); AfterDelete(); } break;
            case Keys.Delete:
                if (shift && !ctrl) Cut();
                else if (!_readOnly) { if (ctrl) _buf.DeleteWordRight(); else _buf.Delete(); }
                break;
            case Keys.Tab: if (!_readOnly) _buf.Tab(shift); break;
            case Keys.Escape: if (_bar != null && _bar.Visible) CloseFind(); else handled = false; break;
            case Keys.Space: if (ctrl) ShowCompletion(); else handled = false; break;
            case Keys.Insert:
                if (ctrl) Copy(); else if (shift) Paste(); else handled = false;
                break;
            case Keys.F3: FindNextFromBar(!shift); break;
            case Keys.A: if (ctrl) SelectAll(); else handled = false; break;
            case Keys.C: if (ctrl) Copy(); else handled = false; break;
            case Keys.X: if (ctrl) Cut(); else handled = false; break;
            case Keys.V: if (ctrl) Paste(); else handled = false; break;
            case Keys.Z: if (ctrl) { if (shift) Redo(); else Undo(); } else handled = false; break;
            case Keys.Y: if (ctrl) Redo(); else handled = false; break;
            case Keys.D: if (ctrl) { if (!_readOnly) _buf.DuplicateLines(); } else handled = false; break;
            case Keys.F: if (ctrl) ShowFind(false); else handled = false; break;
            case Keys.H: if (ctrl) ShowFind(true); else handled = false; break;
            case Keys.G: if (ctrl) ShowGoTo(); else handled = false; break;
            case Keys.OemQuestion:
            case Keys.Divide:
                if (ctrl) { if (!_readOnly) _buf.ToggleComment(); } else handled = false;
                break;
            case Keys.D7:
                if (ctrl && shift) { if (!_readOnly) _buf.ToggleComment(); } else handled = false;
                break;
            default: handled = false; break;
        }
        if (handled) e.Handled = e.SuppressKeyPress = true;
    }

    /// <inheritdoc />
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || _readOnly) return;
        char c = e.KeyChar;
        if (c < ' ' || c == (char)127) return;
        e.Handled = true;
        string s;
        if (char.IsHighSurrogate(c)) { _pendingHigh = c; return; }
        if (char.IsLowSurrogate(c) && _pendingHigh != '\0') { s = new string(new[] { _pendingHigh, c }); _pendingHigh = '\0'; }
        else s = c.ToString();
        _buf.Type(s);
        AfterTyping(s);
    }

    // ---------------- çizim renkleri ----------------

    Color[]? _tokColors;

    Color TokenColor(CodeTokenKind k)
    {
        if (_tokColors == null)
        {
            var c = C;
            var arr = new Color[Enum.GetValues(typeof(CodeTokenKind)).Length];
            arr[(int)CodeTokenKind.Plain] = c.Text;
            arr[(int)CodeTokenKind.Keyword] = ColorX.Readable(c.Primary);
            arr[(int)CodeTokenKind.Type] = ColorX.Blend(c.Danger, c.Primary, 0.5f);
            arr[(int)CodeTokenKind.Function] = ColorX.Blend(c.Success, c.Primary, 0.5f);
            arr[(int)CodeTokenKind.String] = c.Success;
            arr[(int)CodeTokenKind.Number] = c.Warning;
            arr[(int)CodeTokenKind.Comment] = c.TextMuted;
            arr[(int)CodeTokenKind.Punct] = ColorX.Blend(c.TextMuted, c.Text, 0.4f);
            arr[(int)CodeTokenKind.Property] = ColorX.Blend(ColorX.Readable(c.Primary), c.Text, 0.3f);
            arr[(int)CodeTokenKind.Tag] = c.Danger;
            arr[(int)CodeTokenKind.Attribute] = ColorX.Blend(c.Warning, c.Danger, 0.6f);
            _tokColors = arr;
        }
        return _tokColors[(int)k];
    }

    // ---------------- erişilebilirlik ----------------

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    string? IOndaAccessible.A11yDefaultAction => null;
    void IOndaAccessible.A11yDoDefaultAction() { }
    int IOndaAccessible.A11yChildCount => 0;
    OndaA11yChild IOndaAccessible.A11yChild(int index) => default;
    void IOndaAccessible.A11yChildAction(int index) { }
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.Text;
    string IOndaAccessible.A11yName => AccessibleName ?? OndaStrings.Current.CodeEditorName;
    string? IOndaAccessible.A11yValue => _buf.Doc[_buf.Caret.Line];
    AccessibleStates IOndaAccessible.A11yState => _readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blink?.Dispose();
            _dragTimer?.Dispose();
            DisposeCompletion();
            _bar?.Dispose();
            OndaTooltip.Hide();
        }
        base.Dispose(disposing);
    }
}
