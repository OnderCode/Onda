using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Yorum/not kutusu: çok satırlı yazı alanı; <c>@</c> ile kişi, <c>#</c> ile kayıt önerisi (Türkçe katlamalı arama), seçilen etiket metinde
/// çip olarak görünür ve tek parça silinir. <see cref="Mentions"/>, <see cref="PlainText"/>, <see cref="ToMarkup"/>/<see cref="FromMarkup"/>
/// ("@[Ayşe Demir](u:42)"), Ctrl+Enter ile <see cref="Submit"/>, isteğe bağlı gönder düğmesi ve karakter sayacı vardır.
/// Çizimi ve düzenlemesi kontrolün kendisindedir (standart TextBox çipleri metin içinde gösteremez).
/// </summary>
[ToolboxItem(true), DefaultEvent("Submit")]
[System.Drawing.ToolboxBitmap(typeof(OndaMentionBox))]
public class OndaMentionBox : OndaControl, IOndaAccessible
{
    readonly MentionDoc _doc = new();
    readonly Dictionary<char, Func<string, IEnumerable<OndaMentionItem>>> _sources = new();
    readonly OndaButton _send = new() { ButtonSize = OndaButtonSize.Small, Icon = "", TabStop = false, Width = 96 };
    readonly System.Windows.Forms.Timer _blink = new() { Interval = 530 };
    readonly Stack<(string Text, List<MentionSpan> Spans, int Caret)> _undo = new(), _redo = new();

    int _caret, _anchor, _wantX = -1, _scroll, _maxLen, _suggestMax = 6;
    bool _caretOn = true, _prevAffinity, _readOnly, _showSend = true, _showCounter = true, _required, _dragSel, _lastWasTyping;
    string? _placeholder, _sendText;
    string _errorText = "";
    float _focusT;
    long _lastTypeTick;
    List<MentionLogic.Line>? _lines;
    int _linesWidth = -1;

    // öneri penceresi
    OndaPopup? _popup;
    OndaMentionSuggestList? _list;
    OutsideFilter? _filter;
    List<MentionRow> _rows = new();
    MentionLogic.Trigger? _trig;
    int _dismissedAt = -1;
    Form? _hookedForm;

    /// <summary>Ctrl+Enter ya da gönder düğmesiyle yorum gönderilince (boş metin gönderilmez).</summary>
    public event EventHandler<OndaMentionSubmitEventArgs>? Submit;

    /// <summary>Öneriden bir etiket eklenince.</summary>
    public event EventHandler<OndaMentionEventArgs>? MentionAdded;

    /// <summary>Özel doğrulama (<see cref="ValidateInput"/>); hata varsa <see cref="OndaValidateEventArgs.Error"/>'a mesaj yazın.</summary>
    public event EventHandler<OndaValidateEventArgs>? ValidateValue;

    /// <summary>Etiketleme kutusunu oluşturur.</summary>
    public OndaMentionBox()
    {
        TabStop = true;
        Cursor = Cursors.IBeam;
        Size = new Size(Dpi(480), Dpi(140));
        _send.Text = SendText;
        _send.Click += (_, _) => PerformSubmit();
        OndaTooltip.Set(_send, OndaStrings.Current.MentionSendTip);
        Controls.Add(_send);
        _blink.Tick += (_, _) => { _caretOn = !_caretOn; InvalidateCaretArea(); };
        UpdateSend();
    }

    // ---------------- Özellikler ----------------

    /// <summary>Etiketlerin görünen adlarıyla düz metin.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string PlainText { get => _doc.Text; set => SetPlain(value); }

    /// <inheritdoc />
    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [AllowNull]
    public override string Text { get => _doc.Text; set => SetPlain(value); }

    bool ShouldSerializeText() => _doc.Text.Length > 0 && _doc.Spans.Count == 0;
    /// <inheritdoc />
    public override void ResetText() => SetPlain("");

    /// <summary>Metindeki etiketler (sırayla).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<OndaMention> Mentions => _doc.Spans.OrderBy(s => s.Start).Select(s => new OndaMention(s.Trigger, s.Id, s.Label, s.Start, s.Length)).ToList();

    /// <summary>Tetik karakterine göre öneri sağlayıcılar: yazılan sorgu verilir, öneriler döner. Örn. <c>MentionSources['@'] = q => people.Where(...)</c>.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IDictionary<char, Func<string, IEnumerable<OndaMentionItem>>> MentionSources => _sources;

    /// <summary>Sabit bir listeyi (Türkçe katlamalı arama, baştan eşleşenler önce) tetik karakterine bağlar.</summary>
    public void AddSource(char trigger, IEnumerable<OndaMentionItem> items)
    {
        if (items == null) throw new ArgumentNullException(nameof(items));
        var list = items.ToList();
        _sources[trigger] = q => SearchItems(list, q);
    }

    /// <summary>Sorguya göre bir sağlayıcı bağlar (sunucu araması vb.).</summary>
    public void AddSource(char trigger, Func<string, IEnumerable<OndaMentionItem>> provider)
    {
        _sources[trigger] = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    /// <summary>Boşken görünen ipucu (boşsa dil metni).</summary>
    [Category("Onda")]
    public string Placeholder { get => _placeholder ?? OndaStrings.Current.MentionPlaceholder; set { _placeholder = value; Invalidate(); } }
    bool ShouldSerializePlaceholder() => _placeholder != null;
    void ResetPlaceholder() { _placeholder = null; Invalidate(); }

    /// <summary>Gönder düğmesinin metni (boşsa dil metni).</summary>
    [Category("Onda")]
    public string SendText { get => _sendText ?? OndaStrings.Current.MentionSend; set { _sendText = value; _send.Text = SendText; } }
    bool ShouldSerializeSendText() => _sendText != null;
    void ResetSendText() { _sendText = null; _send.Text = SendText; }

    /// <summary>Sağ altta Gönder düğmesi göster.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowSendButton { get => _showSend; set { _showSend = value; _send.Visible = value; PositionSend(); Invalidate(); } }

    /// <summary>En çok karakter (0 = sınırsız). Sınır varsa sayaç görünür.</summary>
    [Category("Onda"), DefaultValue(0)]
    public int MaxLength
    {
        get => _maxLen;
        set { _maxLen = Math.Max(0, value); if (_maxLen > 0 && _doc.Text.Length > _maxLen) SetPlain(_doc.Text.Substring(0, _maxLen)); PositionSend(); Invalidate(); }
    }

    /// <summary><see cref="MaxLength"/> varken karakter sayacını göster.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowCounter { get => _showCounter; set { _showCounter = value; Invalidate(); } }

    /// <summary>Yalnız okunur: yazılamaz, öneri açılmaz.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly { get => _readOnly; set { _readOnly = value; CloseSuggestions(); UpdateSend(); Invalidate(); } }

    /// <summary>Boş bırakılamaz (<see cref="ValidateInput"/>).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool Required { get => _required; set { _required = value; Invalidate(); } }

    /// <summary>Öneri listesinde en çok kaç satır görünsün (3..10).</summary>
    [Category("Onda"), DefaultValue(6)]
    public int SuggestionRows { get => _suggestMax; set => _suggestMax = MathX.Clamp(value, 3, 10); }

    /// <summary>Doğrulama hatası metni.</summary>
    [Browsable(false)] public string ErrorText => _errorText;

    /// <summary>Hata var mı.</summary>
    [Browsable(false)] public bool HasError => _errorText.Length > 0;

    /// <summary>Seçimin başlangıcı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart => Math.Min(_caret, _anchor);

    /// <summary>Seçilen karakter sayısı.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength => Math.Abs(_caret - _anchor);

    /// <summary>İmlecin metindeki konumu.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CaretIndex { get => _caret; set { MoveCaret(_doc.Snap(value, true), false); } }

    /// <summary>Metni "@[Ayşe Demir](u:42)" biçiminde verir (saklamak için).</summary>
    public string ToMarkup() => MentionLogic.ToMarkup(_doc.Text, _doc.Spans);

    /// <summary><see cref="ToMarkup"/> biçimindeki metni yükler; imleç sona gider.</summary>
    public void FromMarkup(string? markup)
    {
        var (t, spans) = MentionLogic.ParseMarkup(markup);
        if (_maxLen > 0 && t.Length > _maxLen) { t = t.Substring(0, _maxLen); spans.RemoveAll(s => s.End > t.Length); }
        _doc.Set(t, spans);
        _undo.Clear(); _redo.Clear();
        _caret = _anchor = t.Length;
        AfterEdit(false);
    }

    /// <summary>Bütün metni ve etiketleri siler.</summary>
    public void Clear() { SetPlain(""); SetError(null); }

    /// <summary>İmleç konumuna metin ekler (seçiliyse onun yerine).</summary>
    public void InsertText(string? text) { if (!_readOnly && !string.IsNullOrEmpty(text)) Edit(SelectionStart, SelectionLength, Sanitize(text!), false); }

    /// <summary>Odağı kutuya verir.</summary>
    public void FocusInput() => Focus();

    /// <summary>Yorumu gönderir (Ctrl+Enter ile aynı); boşsa false.</summary>
    public bool PerformSubmit()
    {
        if (_readOnly || _doc.Text.Trim().Length == 0) return false;
        Submit?.Invoke(this, new OndaMentionSubmitEventArgs(_doc.Text, ToMarkup(), Mentions));
        return true;
    }

    /// <summary>Hata mesajını elle gösterir (boş/null = temizler).</summary>
    public void SetError(string? message) { _errorText = message ?? ""; Invalidate(); }

    /// <summary>Boşluk ve özel kuralları denetler; hata varsa kutuda gösterir.</summary>
    public bool ValidateInput()
    {
        string err = "";
        if (_doc.Text.Trim().Length == 0) { if (_required) err = OndaStrings.Current.Required; }
        else if (ValidateValue != null)
        {
            var args = new OndaValidateEventArgs(_doc.Text.Trim());
            ValidateValue(this, args);
            err = args.Error ?? "";
        }
        SetError(err);
        return err.Length == 0;
    }

    // ---------------- Düzenleme ----------------

    static string Sanitize(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\r') { if (i + 1 < s.Length && s[i + 1] == '\n') continue; sb.Append('\n'); }
            else if (c == '\t') sb.Append(' ');
            else if (c == '\n' || !char.IsControl(c)) sb.Append(c);
        }
        return sb.ToString();
    }

    void SetPlain(string? value)
    {
        string t = Sanitize(value ?? "");
        if (_maxLen > 0 && t.Length > _maxLen) t = t.Substring(0, _maxLen);
        if (t == _doc.Text && _doc.Spans.Count == 0) return;
        _doc.Set(t, Array.Empty<MentionSpan>());
        _undo.Clear(); _redo.Clear();
        _caret = _anchor = t.Length;
        AfterEdit(false);
    }

    void PushUndo(bool typing)
    {
        long now = Environment.TickCount;
        if (typing && _lastWasTyping && now - _lastTypeTick < 1000) { _lastTypeTick = now; return; }
        _undo.Push((_doc.Text, _doc.Spans.Select(s => s.Clone()).ToList(), _caret));
        if (_undo.Count > 100) { var a = _undo.ToArray(); _undo.Clear(); for (int i = 0; i < 100; i++) _undo.Push(a[99 - i]); }
        _redo.Clear();
        _lastWasTyping = typing; _lastTypeTick = now;
    }

    void Restore((string Text, List<MentionSpan> Spans, int Caret) st)
    {
        _doc.Set(st.Text, st.Spans);
        _caret = _anchor = st.Caret;
        AfterEdit(false);
    }

    /// <summary>Aralığı değiştirir (karakter sınırı uygulanır); imleç eklenen metnin sonuna gider.</summary>
    void Edit(int start, int len, string insert, bool typing)
    {
        if (_readOnly) return;
        if (_maxLen > 0)
        {
            int room = _maxLen - (_doc.Text.Length - len);
            if (room <= 0 && insert.Length > 0) { if (len == 0) return; insert = ""; }
            else if (insert.Length > room) insert = insert.Substring(0, Math.Max(0, room));
        }
        if (len == 0 && insert.Length == 0) return;
        PushUndo(typing);
        _caret = _anchor = _doc.Replace(start, len, insert);
        AfterEdit(true);
    }

    void AfterEdit(bool user)
    {
        _lines = null;
        _wantX = -1;
        _prevAffinity = false;
        if (user && _errorText.Length > 0) _errorText = "";
        UpdateSend();
        EnsureCaretVisible();
        RestartBlink();
        OnTextChanged(EventArgs.Empty);
        UpdateSuggestions();
        Invalidate();
    }

    void UpdateSend() => _send.Enabled = Enabled && !_readOnly && _doc.Text.Trim().Length > 0;

    void MoveCaret(int index, bool extend, bool affinityPrev = false)
    {
        _caret = MathX.Clamp(index, 0, _doc.Text.Length);
        if (!extend) _anchor = _caret;
        _prevAffinity = affinityPrev;
        EnsureCaretVisible();
        RestartBlink();
        UpdateSuggestions();
        Invalidate();
    }

    // ---------------- Yerleşim ----------------

    Font TextFont => OndaTheme.Font;
    int LineH => Dpi(24);
    int PadX => Dpi(14);
    int PadY => Dpi(10);
    int ChipPad => Dpi(7);
    int ChipGap => Dpi(3);

    bool HasFooter => _showSend || (_maxLen > 0 && _showCounter) || HasError;
    int FooterH => _showSend ? Dpi(46) : (_maxLen > 0 && _showCounter) || HasError ? Dpi(28) : 0;
    Rectangle TextArea => new(PadX, PadY, Math.Max(Dpi(20), Width - PadX * 2 - Dpi(6)), Math.Max(LineH, Height - PadY - Math.Max(FooterH, PadY)));

    int Measure(string s, bool chip)
    {
        if (s.Length == 0) return 0;
        var f = chip ? OndaTheme.FontSemibold : TextFont;
        int dot = Gfx.Measure(".", f).Width;
        return Gfx.Measure(s + ".", f).Width - dot;
    }

    List<MentionLogic.Line> Lines
    {
        get
        {
            int w = TextArea.Width;
            if (_lines == null || _linesWidth != w)
            {
                _lines = MentionLogic.Layout(_doc.Text, _doc.Spans, w, Measure, ChipPad, ChipGap);
                _linesWidth = w;
            }
            return _lines;
        }
    }

    int ContentH => Lines.Count * LineH;
    int MaxScroll => Math.Max(0, ContentH - TextArea.Height);

    void PositionSend()
    {
        _send.Visible = _showSend;
        int h = Dpi(30);
        _send.SetBounds(Width - Dpi(10) - _send.Width, Height - h - Dpi(8), _send.Width, h);
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        _lines = null;
        PositionSend();
        base.OnResize(e);
        EnsureCaretVisible();
    }

    protected override void OnDpiScaleChanged() { _lines = null; PositionSend(); }
    protected override void OnThemeChanged() { _lines = null; }
    protected override void OnEnabledChanged(EventArgs e) { UpdateSend(); base.OnEnabledChanged(e); }

    /// <summary>İmlecin (satır, x) konumu.</summary>
    (int Line, int X) CaretPos(int index)
    {
        var lines = Lines;
        int li = MentionLogic.LineOf(lines, index, _prevAffinity && index == _caret);
        return (li, MentionLogic.CaretX(lines[li], index, _doc.Text, Measure));
    }

    Rectangle CaretRect()
    {
        var (li, x) = CaretPos(_caret);
        var ta = TextArea;
        return new Rectangle(ta.X + x, ta.Y + li * LineH - _scroll, Math.Max(1, Dpi(2)), LineH);
    }

    void EnsureCaretVisible()
    {
        if (!IsHandleCreated && Width <= 0) return;
        var (li, _) = CaretPos(_caret);
        int top = li * LineH, bottom = top + LineH, view = TextArea.Height;
        if (top < _scroll) _scroll = top;
        else if (bottom > _scroll + view) _scroll = bottom - view;
        _scroll = MathX.Clamp(_scroll, 0, MaxScroll);
    }

    int IndexAtPoint(Point p)
    {
        var lines = Lines;
        var ta = TextArea;
        int li = MathX.Clamp((p.Y - ta.Y + _scroll) / LineH, 0, lines.Count - 1);
        return MentionLogic.IndexAt(lines[li], p.X - ta.X, _doc.Text, Measure);
    }

    // ---------------- Odak ve imleç yanıp sönmesi ----------------

    void RestartBlink()
    {
        _caretOn = true;
        if (Focused && !_readOnly) { _blink.Stop(); _blink.Start(); }
        InvalidateCaretArea();
    }

    void InvalidateCaretArea() { if (IsHandleCreated) Invalidate(); }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        RestartBlink();
        Animate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _blink.Stop();
        _caretOn = false;
        if (!_send.Focused) CloseSuggestions();
        Animate();
        Invalidate();
        if (_required || HasError) { /* odak çıkınca doğrulama istenirse uygulama ValidateInput çağırır */ }
    }

    protected override bool OnAnimate()
    {
        float target = Focused ? 1f : 0f;
        if (!OndaMotion.On) _focusT = target;
        else _focusT = Animator.Approach(_focusT, target, 0.14f);
        return _focusT != target;
    }

    // ---------------- Klavye ----------------

    protected override bool IsInputKey(Keys keyData)
    {
        var k = keyData & Keys.KeyCode;
        if (k is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown or Keys.Enter or Keys.Back or Keys.Delete) return true;
        if (k == Keys.Tab && (keyData & (Keys.Control | Keys.Alt)) == 0 && IsPopupOpen) return true;
        return base.IsInputKey(keyData);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && IsPopupOpen)
        {
            if (_trig is { } t) _dismissedAt = t.Index;
            CloseSuggestions();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        bool ctrl = e.Control, shift = e.Shift, alt = e.Alt;
        string t = _doc.Text;
        bool popup = IsPopupOpen && _list != null && _list.Count > 0;

        // öneri listesi açıkken
        if (popup && !ctrl && !alt)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: _list!.MoveSel(1); Done(e); return;
                case Keys.Up: _list!.MoveSel(-1); Done(e); return;
                case Keys.Enter: case Keys.Tab: Accept(_list!.SelectedIndex); Done(e); return;
            }
        }

        switch (e.KeyCode)
        {
            case Keys.Enter when ctrl:
                PerformSubmit(); Done(e); return;
            case Keys.Enter when !alt:
                if (!_readOnly) Edit(SelectionStart, SelectionLength, "\n", false);
                Done(e); return;
            case Keys.A when ctrl: _anchor = 0; MoveCaret(t.Length, true); Done(e); return;
            case Keys.C when ctrl: CopySelection(); Done(e); return;
            case Keys.X when ctrl: CopySelection(); DeleteSelection(); Done(e); return;
            case Keys.V when ctrl: Paste(); Done(e); return;
            case Keys.Z when ctrl: Undo(); Done(e); return;
            case Keys.Y when ctrl: Redo(); Done(e); return;
            case Keys.Insert when shift: Paste(); Done(e); return;
            case Keys.Insert when ctrl: CopySelection(); Done(e); return;
            case Keys.Delete when shift: CopySelection(); DeleteSelection(); Done(e); return;
            case Keys.Back: Backspace(ctrl); Done(e); return;
            case Keys.Delete: Delete(ctrl); Done(e); return;
            case Keys.Left: MoveHoriz(-1, ctrl, shift); Done(e); return;
            case Keys.Right: MoveHoriz(1, ctrl, shift); Done(e); return;
            case Keys.Up: MoveVert(-1, shift); Done(e); return;
            case Keys.Down: MoveVert(1, shift); Done(e); return;
            case Keys.PageUp: MoveVert(-Math.Max(1, TextArea.Height / LineH - 1), shift); Done(e); return;
            case Keys.PageDown: MoveVert(Math.Max(1, TextArea.Height / LineH - 1), shift); Done(e); return;
            case Keys.Home: HomeEnd(true, ctrl, shift); Done(e); return;
            case Keys.End: HomeEnd(false, ctrl, shift); Done(e); return;
        }
    }

    static void Done(KeyEventArgs e) { e.Handled = true; e.SuppressKeyPress = true; }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (_readOnly || e.Handled) return;
        char c = e.KeyChar;
        if (char.IsControl(c)) return;
        Edit(SelectionStart, SelectionLength, c.ToString(), true);
        e.Handled = true;
    }

    void CopySelection()
    {
        if (SelectionLength == 0) return;
        try { Clipboard.SetText(_doc.Text.Substring(SelectionStart, SelectionLength)); } catch (System.Runtime.InteropServices.ExternalException) { }
    }

    void Paste()
    {
        if (_readOnly) return;
        try { if (Clipboard.ContainsText()) Edit(SelectionStart, SelectionLength, Sanitize(Clipboard.GetText()), false); }
        catch (System.Runtime.InteropServices.ExternalException) { }
    }

    void DeleteSelection() { if (SelectionLength > 0 && !_readOnly) Edit(SelectionStart, SelectionLength, "", false); }

    void Backspace(bool word)
    {
        if (_readOnly) return;
        if (SelectionLength > 0) { DeleteSelection(); return; }
        if (_caret == 0) return;
        int from = _doc.SpanEndingAt(_caret) is { } sp ? sp.Start : word ? MentionLogic.PrevWord(_doc.Text, _caret) : _caret - 1;
        Edit(from, _caret - from, "", false);
    }

    void Delete(bool word)
    {
        if (_readOnly) return;
        if (SelectionLength > 0) { DeleteSelection(); return; }
        if (_caret >= _doc.Text.Length) return;
        int to = _doc.SpanStartingAt(_caret) is { } sp ? sp.End : word ? MentionLogic.NextWord(_doc.Text, _caret) : _caret + 1;
        Edit(_caret, to - _caret, "", false);
    }

    void MoveHoriz(int dir, bool word, bool extend)
    {
        string t = _doc.Text;
        if (!extend && SelectionLength > 0) { MoveCaret(dir < 0 ? SelectionStart : SelectionStart + SelectionLength, false); return; }
        int i = _caret;
        if (dir < 0)
        {
            if (i == 0) return;
            i = _doc.SpanEndingAt(i) is { } s ? s.Start : word ? MentionLogic.PrevWord(t, i) : i - 1;
        }
        else
        {
            if (i >= t.Length) return;
            i = _doc.SpanStartingAt(i) is { } s ? s.End : word ? MentionLogic.NextWord(t, i) : i + 1;
        }
        MoveCaret(_doc.Snap(i, dir > 0), extend);
    }

    void MoveVert(int lines, bool extend)
    {
        var all = Lines;
        var (li, x) = CaretPos(_caret);
        if (_wantX < 0) _wantX = x;
        int target = li + lines;
        if (target < 0) { MoveCaret(0, extend); return; }
        if (target >= all.Count) { MoveCaret(_doc.Text.Length, extend); return; }
        int idx = MentionLogic.IndexAt(all[target], _wantX, _doc.Text, Measure);
        int want = _wantX;
        MoveCaret(idx, extend);
        _wantX = want;
    }

    void HomeEnd(bool home, bool doc, bool extend)
    {
        if (doc) { MoveCaret(home ? 0 : _doc.Text.Length, extend); return; }
        var (li, _) = CaretPos(_caret);
        var line = Lines[li];
        if (home) MoveCaret(line.Start, extend);
        else MoveCaret(line.End, extend, affinityPrev: li < Lines.Count - 1 && Lines[li + 1].Start == line.End);
    }

    void Undo()
    {
        if (_undo.Count == 0 || _readOnly) return;
        _redo.Push((_doc.Text, _doc.Spans.Select(s => s.Clone()).ToList(), _caret));
        _lastWasTyping = false;
        Restore(_undo.Pop());
    }

    void Redo()
    {
        if (_redo.Count == 0 || _readOnly) return;
        _undo.Push((_doc.Text, _doc.Spans.Select(s => s.Clone()).ToList(), _caret));
        _lastWasTyping = false;
        Restore(_redo.Pop());
    }

    // ---------------- Fare ----------------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        if (!TextArea.Contains(e.Location) && e.Y > TextArea.Bottom) return;
        int idx = IndexAtPoint(e.Location);
        MoveCaret(idx, (ModifierKeys & Keys.Shift) != 0);
        _dragSel = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragSel && (e.Button & MouseButtons.Left) != 0) MoveCaret(IndexAtPoint(e.Location), true);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragSel) { _dragSel = false; Capture = false; }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left) return;
        string t = _doc.Text;
        int i = IndexAtPoint(e.Location);
        var chip = _doc.Spans.FirstOrDefault(s => i >= s.Start && i <= s.End);
        if (chip != null) { _anchor = chip.Start; MoveCaret(chip.End, true); return; }
        int a = i, b = i;
        while (a > 0 && !char.IsWhiteSpace(t[a - 1]) && _doc.SpanEndingAt(a) == null) a--;
        while (b < t.Length && !char.IsWhiteSpace(t[b]) && _doc.SpanStartingAt(b) == null) b++;
        _anchor = a;
        MoveCaret(b, true);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (MaxScroll <= 0) return;
        _scroll = MathX.Clamp(_scroll + (e.Delta > 0 ? -LineH * 2 : LineH * 2), 0, MaxScroll);
        Invalidate();
    }

    // ---------------- Öneriler ----------------

    internal bool IsPopupOpen => _popup is { Visible: true };

    /// <summary>Sorguyu sağlayıcıdan alır (en çok 30 öneri).</summary>
    List<OndaMentionItem> Query(char trigger, string q)
    {
        if (!_sources.TryGetValue(trigger, out var p)) return new();
        try { return (p(q) ?? Enumerable.Empty<OndaMentionItem>()).Take(30).ToList(); }
        catch (Exception) { return new(); }
    }

    internal static IEnumerable<OndaMentionItem> SearchItems(IReadOnlyList<OndaMentionItem> all, string query)
    {
        var words = OndaText.Words(query);
        var hits = all.Where(i => OndaText.MatchesAll(words, new[] { i.Text, i.Subtitle })).ToList();
        string qf = OndaText.Fold((query ?? "").Trim());
        if (qf.Length == 0) return hits;
        var first = hits.Where(i => OndaText.Fold(i.Text).StartsWith(qf, StringComparison.Ordinal)).ToList();
        return first.Concat(hits.Where(i => !first.Contains(i)));
    }

    void UpdateSuggestions()
    {
        if (_readOnly || !Focused || !IsHandleCreated || _sources.Count == 0 || SelectionLength > 0) { CloseSuggestions(); return; }
        var tr = MentionLogic.FindTrigger(_doc.Text, _caret, _sources.Keys, _doc.Spans);
        if (tr is not { } t) { _dismissedAt = -1; CloseSuggestions(); return; }
        if (t.Index == _dismissedAt) { CloseSuggestions(); return; }
        _trig = t;
        var items = Query(t.Char, t.Query);
        _rows = items.Select(i => new MentionRow { Item = i, Highlights = OndaText.Highlights(i.Text, OndaText.Words(t.Query)) }).Take(Math.Max(_suggestMax * 3, 12)).ToList();
        string? empty = null;
        if (_rows.Count == 0)
        {
            if (t.Query.Length == 0 || t.Query.Contains(' ')) { CloseSuggestions(); return; }
            empty = OndaStrings.Current.MentionNoResults;
        }
        _list ??= CreateList();
        _list.SetRows(_rows, empty);
        var size = new Size(Math.Min(Math.Max(Dpi(280), Dpi(200)), Math.Max(Dpi(220), Width)), _list.PreferredHeight(_suggestMax));
        _popup ??= new OndaPopup(_list);
        var cr = CaretRect();
        _popup.ShowAt(this, new Rectangle(cr.X, cr.Y, cr.Width, cr.Height), size);
        if (!IsPopupOpen) return;
        if (_filter == null)
        {
            _filter = new OutsideFilter(this);
            Application.AddMessageFilter(_filter);
            _hookedForm = FindForm();
            if (_hookedForm != null) { _hookedForm.Deactivate += OwnerChanged; _hookedForm.Move += OwnerChanged; _hookedForm.Resize += OwnerChanged; }
        }
    }

    OndaMentionSuggestList CreateList()
    {
        var l = new OndaMentionSuggestList(this);
        l.RowClicked += Accept;
        return l;
    }

    void OwnerChanged(object? s, EventArgs e) => CloseSuggestions();

    void CloseSuggestions()
    {
        _trig = null;
        if (_popup == null || !_popup.Visible) return;
        _popup.Hide();
        if (_filter != null) { Application.RemoveMessageFilter(_filter); _filter = null; }
        if (_hookedForm != null)
        {
            _hookedForm.Deactivate -= OwnerChanged; _hookedForm.Move -= OwnerChanged; _hookedForm.Resize -= OwnerChanged;
            _hookedForm = null;
        }
    }

    /// <summary>Önerilerden birini kabul eder: yazılmakta olan "@ay" etikete dönüşür, ardına boşluk gelir.</summary>
    void Accept(int index)
    {
        if (_trig is not { } t || index < 0 || index >= _rows.Count) return;
        var it = _rows[index].Item;
        CloseSuggestions();
        if (_maxLen > 0 && _doc.Text.Length - (_caret - t.Index) + 1 + it.Text.Length > _maxLen) return;
        PushUndo(false);
        _caret = _anchor = _doc.ReplaceWithMention(t.Index, _caret - t.Index, t.Char, it.Id, it.Text);
        var span = _doc.SpanEndingAt(_caret - 1) ?? _doc.Spans.LastOrDefault();
        _dismissedAt = -1;
        AfterEdit(true);
        if (span != null) MentionAdded?.Invoke(this, new OndaMentionEventArgs(new OndaMention(span.Trigger, span.Id, span.Label, span.Start, span.Length)));
        Focus();
    }

    internal void AcceptForTest(int index) => Accept(index);
    internal void KeyForTest(Keys key, bool ctrl = false, bool shift = false) => OnKeyDown(new KeyEventArgs(key | (ctrl ? Keys.Control : Keys.None) | (shift ? Keys.Shift : Keys.None)));
    internal IReadOnlyList<MentionRow> CurrentRows => _rows;
    internal void RefreshSuggestionsForTest() { _trig = MentionLogic.FindTrigger(_doc.Text, _caret, _sources.Keys, _doc.Spans); if (_trig is { } t) { _rows = Query(t.Char, t.Query).Select(i => new MentionRow { Item = i }).ToList(); } }

    sealed class OutsideFilter(OndaMentionBox o) : IMessageFilter
    {
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg is 0x201 or 0x204 or 0x207 or 0xA1 or 0xA4)
            {
                var c = Control.FromHandle(m.HWnd);
                var pop = o._popup;
                bool inside = c != null && (c == o || o.Contains(c) || c == pop || (pop != null && pop.Contains(c)));
                if (!inside && o.IsHandleCreated) o.BeginInvoke(new Action(o.CloseSuggestions));
            }
            return false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blink.Dispose();
            CloseSuggestions();
            _popup?.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------------- Çizim ----------------

    static Color ChipColor(char trigger) => trigger switch
    {
        '@' => C.Primary,
        '#' => C.Success,
        _ => C.Warning,
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        float rad = Dpi((float)OndaTheme.Radius);
        var box = new RectangleF(0, 0, Width, Height);
        Gfx.FillRound(g, _readOnly || !Enabled ? c.SurfaceAlt : c.Surface, box, rad);
        var border = HasError ? c.Danger : ColorX.Blend(ColorX.Blend(c.Border, c.BorderStrong, HoverT), c.Primary, _focusT);
        Gfx.DrawRound(g, border, box, rad, Dpi(HasError ? 1.6f : 1f + 0.6f * _focusT));
        if (_focusT > 0.01f)
        {
            var halo = RectangleF.Inflate(box, -Dpi(1.2f), -Dpi(1.2f));
            Gfx.DrawRound(g, ColorX.Alpha(HasError ? c.Danger : c.Primary, (int)(60 * _focusT)), halo, Math.Max(1f, rad - Dpi(1.2f)), Dpi(3f * _focusT));
        }

        var ta = TextArea;
        var st = g.Save();
        g.SetClip(ta, CombineMode.Intersect);
        PaintText(g, ta);
        g.Restore(st);

        if (_doc.Text.Length == 0)
            Gfx.Text(g, Placeholder, TextFont, new Rectangle(ta.X, ta.Y, ta.Width, LineH), ColorX.Alpha(c.TextMuted, 200), Gfx.Left);

        PaintScrollbar(g);
        PaintFooter(g);
    }

    void PaintText(Graphics g, Rectangle ta)
    {
        var c = C;
        var lines = Lines;
        string t = _doc.Text;
        int s0 = SelectionStart, s1 = s0 + SelectionLength;
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        int first = Math.Max(0, _scroll / LineH), last = Math.Min(lines.Count - 1, (_scroll + ta.Height) / LineH + 1);
        var textColor = Enabled ? c.Text : c.TextMuted;

        for (int li = first; li <= last; li++)
        {
            var line = lines[li];
            int y = ta.Y + li * LineH - _scroll;

            // seçim
            if (s1 > s0 && s0 < line.End + (line.Hard ? 1 : 0) && s1 > line.Start)
            {
                int a = Math.Max(s0, line.Start), b = Math.Min(s1, line.End);
                int xa = MentionLogic.CaretX(line, a, t, Measure), xb = MentionLogic.CaretX(line, b, t, Measure);
                if (s1 > line.End && line.Hard) xb += Dpi(6);
                if (xb > xa) Gfx.FillRound(g, ColorX.Alpha(c.Primary, dark ? 90 : 56), new RectangleF(ta.X + xa, y + Dpi(2), xb - xa, LineH - Dpi(4)), Dpi(3f));
            }

            foreach (var p in line.Pieces)
            {
                if (p.Chip)
                {
                    var col = ChipColor(p.Span!.Trigger);
                    bool sel = s1 > s0 && p.Start >= s0 && p.End <= s1;
                    int ch = LineH - Dpi(4);
                    var cr = new RectangleF(ta.X + p.X, y + (LineH - ch) / 2f, p.W, ch);
                    Gfx.FillRound(g, ColorX.Alpha(col, sel ? (dark ? 120 : 84) : (dark ? 62 : 34)), cr, Dpi(6f));
                    Gfx.Text(g, t.Substring(p.Start, p.End - p.Start), OndaTheme.FontSemibold, Rectangle.Round(cr), ColorX.Readable(col), Gfx.Center | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    var r = new Rectangle(ta.X + p.X, y, p.W + Dpi(10), LineH);
                    Gfx.Text(g, t.Substring(p.Start, p.End - p.Start), TextFont, r, textColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }
        }

        if (Focused && !_readOnly && _caretOn && SelectionLength == 0)
        {
            var cr = CaretRect();
            using var br = new SolidBrush(c.Text);
            g.FillRectangle(br, cr.X, cr.Y + Dpi(3), cr.Width, LineH - Dpi(6));
        }
    }

    void PaintScrollbar(Graphics g)
    {
        if (MaxScroll <= 0) return;
        var ta = TextArea;
        float trackH = ta.Height - Dpi(4f), thumb = Math.Max(Dpi(24f), trackH * ta.Height / ContentH);
        float ty = ta.Y + Dpi(2f) + (trackH - thumb) * (_scroll / (float)MaxScroll);
        Gfx.FillRound(g, ColorX.Alpha(C.TextMuted, 110), new RectangleF(Width - Dpi(8f), ty, Dpi(3f), thumb), Dpi(1.5f));
    }

    void PaintFooter(Graphics g)
    {
        if (!HasFooter) return;
        var c = C;
        int fh = FooterH;
        int right = Width - Dpi(14);
        if (_showSend) right = _send.Left - Dpi(10);

        if (_maxLen > 0 && _showCounter)
        {
            int n = _doc.Text.Length;
            string s = string.Format(System.Globalization.CultureInfo.CurrentCulture, OndaStrings.Current.MentionCounterFormat, n, _maxLen);
            int w = Gfx.Measure(s, OndaTheme.FontSmall).Width + Dpi(4);
            var col = n >= _maxLen ? c.Danger : n >= _maxLen * 0.9 ? c.Warning : c.TextMuted;
            Gfx.Text(g, s, OndaTheme.FontSmall, new Rectangle(right - w, Height - fh, w, fh), ColorX.Readable(col),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            right -= w + Dpi(8);
        }

        if (HasError)
        {
            var dc = ColorX.Readable(c.Danger);
            Gfx.Text(g, "", OndaTheme.IconFontSmall, new Rectangle(PadX - Dpi(2), Height - fh, Dpi(16), fh), dc, Gfx.Center);
            Gfx.Text(g, _errorText, OndaTheme.FontSmall, new Rectangle(PadX + Dpi(16), Height - fh, Math.Max(Dpi(20), right - PadX - Dpi(18)), fh), dc, Gfx.Left);
        }
    }

    // ---------------- Erişilebilirlik ----------------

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
    string IOndaAccessible.A11yName => AccessibleName ?? OndaStrings.Current.MentionName;
    string? IOndaAccessible.A11yValue => _doc.Text;
    AccessibleStates IOndaAccessible.A11yState => _readOnly ? AccessibleStates.ReadOnly : AccessibleStates.None;
}
