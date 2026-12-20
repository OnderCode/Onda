using System.ComponentModel;

namespace Onda;

/// <summary>
/// Zengin metin düzenleyici: üstte araç çubuğu (kalın, italik, altı çizili, üstü çizili, yazı boyutu, yazı rengi, madde işareti, hizalama, geri al/yinele),
/// altta <see cref="RichTextBox"/>. Tema renklerine uyar; Ctrl+B / Ctrl+I / Ctrl+U kısayolları çalışır.
/// İçerik RTF olarak saklanır (<see cref="Rtf"/>); <see cref="Html"/> yalnız okunur, basit bir dışa aktarmadır
/// (sınırları için <see cref="RtfToHtml"/> açıklamasına bakın).
/// </summary>
[ToolboxItem(true), DefaultEvent("ContentChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaRichTextEditor))]
public class OndaRichTextEditor : OndaControl
{
    const float MinFontSize = 6f, MaxFontSize = 96f;

    readonly Editor _box;

    /// <summary>Yazı alanı (testler için).</summary>
    internal RichTextBox Box => _box;
    readonly OndaToolbar _bar = new();
    readonly OndaColorPicker _color = new() { Compact = true, Placeholder = "", HelpLine = OndaHelpLine.Never };
    bool _toolbarVisible = true, _syncing, _focused;

    /// <summary>İçerik (metin, biçim ya da RTF) değişince.</summary>
    public event EventHandler? ContentChanged;

    /// <summary>Düzenleyiciyi oluşturur.</summary>
    public OndaRichTextEditor()
    {
        _box = new Editor(this)
        {
            BorderStyle = BorderStyle.None,
            DetectUrls = true,
            AcceptsTab = true,
            Multiline = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            ShortcutsEnabled = true,
            AccessibleName = OndaStrings.Current.RichEditorName,
            Font = OndaTheme.Font,
        };
        _box.TextChanged += (_, _) => RaiseChanged();
        _box.Enter += (_, _) => { _focused = true; Invalidate(); };
        _box.Leave += (_, _) => { _focused = false; Invalidate(); };
        _box.MouseEnter += (_, _) => SetHover(true);
        _box.MouseLeave += (_, _) => SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position)));

        BuildToolbar();
        _color.ValueChanged += (_, _) => { if (!_syncing) SetTextColor(_color.Value); };
        // Renk kutusu imlecin/seçimin rengini gösterir (boş kesik kutu yerine)
        _box.SelectionChanged += (_, _) => SyncColor();
        _box.HandleCreated += (_, _) => SyncColor();
        _color.AccessibleName = OndaStrings.Current.RichTextColor;

        Controls.Add(_box);
        Controls.Add(_bar);
        Controls.Add(_color);
        Size = new Size(Dpi(480), Dpi(260));
        TabStop = false;
        ApplyColors();
        LayoutParts();
    }

    // ---------------- Özellikler ----------------

    /// <summary>İçerik RTF olarak. Atanan metin geçerli RTF değilse düz metin sayılır.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), Browsable(false)]
    public string Rtf
    {
        get => _box.Rtf ?? "";
        set
        {
            value ??= "";
            if (value.TrimStart().StartsWith("{\\rtf", StringComparison.Ordinal))
            {
                try { _box.Rtf = EscapeRtf(value); }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { _box.Text = value; }
            }
            else _box.Text = value;
            ApplyColors();
        }
    }

    /// <summary>
    /// ASCII dışı harfleri RTF'in \uN kaçışına çevirir. Ham harf sistemin kod sayfasıyla okunur: Türkçe olmayan Windows'ta "ı" → "i", "ş" → "s" olur.
    /// </summary>
    internal static string EscapeRtf(string rtf)
    {
        System.Text.StringBuilder? sb = null;
        for (int i = 0; i < rtf.Length; i++)
        {
            char ch = rtf[i];
            if (ch < 128) { sb?.Append(ch); continue; }
            sb ??= new System.Text.StringBuilder(rtf, 0, i, rtf.Length + 64);
            // Grup: \uc1 yalnız bu harf için geçerli olsun; sayı işaretli 16 bit
            sb.Append("{\\uc1\\u").Append(((short)ch).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("?}");
        }
        return sb?.ToString() ?? rtf;
    }

    /// <summary>İçeriğin düz metni (biçimsiz).</summary>
    [Category("Onda"), Description("Düz metin içerik."), DefaultValue("")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _box.Text;
        set { _box.Text = value ?? ""; ApplyColors(); }
    }

    /// <summary>
    /// İçeriğin basit HTML karşılığı (yalnız okunur): paragraf, satır sonu, kalın, italik, altı çizili, üstü çizili, yazı rengi, boyut,
    /// hizalama ve madde işaretli liste. Yazı tipi ailesi, tablo, resim, numaralı liste ve girinti dışarı aktarılmaz.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Html => RtfHtmlConverter.Convert(Rtf, C.Text);

    /// <summary>
    /// RTF metnini basit HTML'e çevirir (<see cref="Html"/> ile aynı kurallar): paragraf, satır sonu, kalın, italik, altı çizili, üstü çizili,
    /// yazı rengi, yazı boyutu (belge varsayılanından farklıysa), hizalama, madde işaretli liste. Geçersiz ya da boş girdide boş metin döner.
    /// </summary>
    public static string RtfToHtml(string? rtf) => RtfHtmlConverter.Convert(rtf);

    /// <summary>Salt okunur: içerik değiştirilemez, araç çubuğu pasifleşir.</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _box.ReadOnly;
        set { _box.ReadOnly = value; _bar.Enabled = !value; _color.Enabled = !value; ApplyColors(); Invalidate(); }
    }

    /// <summary>Araç çubuğu görünsün mü?</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ToolbarVisible
    {
        get => _toolbarVisible;
        set { _toolbarVisible = value; LayoutParts(); Invalidate(); }
    }

    /// <summary>Seçili metnin başlangıç konumu.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionStart { get => _box.SelectionStart; set => _box.SelectionStart = value; }

    /// <summary>Seçili metnin uzunluğu.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectionLength { get => _box.SelectionLength; set => _box.SelectionLength = value; }

    /// <summary>Metnin bir bölümünü seçer.</summary>
    public void Select(int start, int length) => _box.Select(start, length);

    /// <summary>Bütün içeriği seçer.</summary>
    public void SelectAll() => _box.SelectAll();

    /// <summary>Odağı yazı alanına verir.</summary>
    public void FocusEditor() => _box.Focus();

    /// <summary>İçeriği siler.</summary>
    public void Clear() { _box.Clear(); }

    // ---------------- Biçimlendirme ----------------

    /// <summary>Seçili metnin biçimini (kalın, italik, altı çizili, üstü çizili) açar ya da kapatır; seçim yoksa yazılacak metni etkiler.</summary>
    public void ToggleStyle(FontStyle style)
    {
        if (_box.ReadOnly) return;
        var runs = GetRuns();
        // karışık seçimde: bir parça bile biçimsizse hepsi açılır, hepsi biçimliyse kapanır
        bool on = runs.Any(r => (r.Font.Style & style) == 0);
        ApplyRuns(runs, f => new Font(f.FontFamily, f.Size, on ? f.Style | style : f.Style & ~style, f.Unit, f.GdiCharSet));
        Touched();
    }

    /// <summary>Seçili metnin yazı boyutunu <paramref name="delta"/> punto değiştirir (6 ile 96 arasında kalır).</summary>
    public void ChangeFontSize(float delta)
    {
        if (_box.ReadOnly) return;
        ApplyRuns(GetRuns(), f => new Font(f.FontFamily, Math.Max(MinFontSize, Math.Min(MaxFontSize, f.Size + delta)), f.Style, f.Unit, f.GdiCharSet));
        Touched();
    }

    /// <summary>Seçili metnin yazı rengini ayarlar; <see cref="Color.Empty"/> temanın yazı rengine döndürür.</summary>
    public void SetTextColor(Color color)
    {
        if (_box.ReadOnly) return;
        _box.SelectionColor = color.IsEmpty ? C.Text : color;
        Touched();
    }

    /// <summary>Seçili paragrafları madde işaretli liste yapar ya da listeden çıkarır.</summary>
    public void ToggleBullet()
    {
        if (_box.ReadOnly) return;
        _box.SelectionBullet = !_box.SelectionBullet;
        if (_box.SelectionBullet) _box.BulletIndent = Dpi(18);
        Touched();
    }

    /// <summary>Seçili paragrafların hizasını ayarlar (sol, orta, sağ).</summary>
    public void SetAlignment(HorizontalAlignment alignment)
    {
        if (_box.ReadOnly) return;
        _box.SelectionAlignment = alignment;
        Touched();
    }

    /// <summary>Son işlemi geri alır.</summary>
    public void Undo() { if (!_box.ReadOnly && _box.CanUndo) { _box.Undo(); Touched(); } }

    /// <summary>Geri alınan işlemi yineler.</summary>
    public void Redo() { if (!_box.ReadOnly && _box.CanRedo) { _box.Redo(); Touched(); } }

    /// <summary>Seçili metin kalın mı? (karışıksa false)</summary>
    [Browsable(false)] public bool SelectionBold => _box.SelectionFont?.Bold == true;
    /// <summary>Seçili metin italik mi? (karışıksa false)</summary>
    [Browsable(false)] public bool SelectionItalic => _box.SelectionFont?.Italic == true;
    /// <summary>Seçili metin altı çizili mi? (karışıksa false)</summary>
    [Browsable(false)] public bool SelectionUnderline => _box.SelectionFont?.Underline == true;
    /// <summary>Seçili paragraf madde işaretli mi?</summary>
    [Browsable(false)] public bool SelectionBullet => _box.SelectionBullet;

    /// <summary>Bu uzunluktan uzun karışık seçimlerde parça parça işlem yapılmaz (çok yavaşlar): seçimin ortak yazı tipi uygulanır.</summary>
    const int MaxRunScan = 8000;

    /// <summary>
    /// Seçimi aynı yazı tipli parçalara böler. Seçim tek biçimliyse (ya da boşsa) tek parça döner.
    /// RichTextBox karışık seçimde de bir yazı tipi verdiği için biçim tekdüzeliği EM_GETCHARFORMAT maskesinden anlaşılır.
    /// </summary>
    List<(int Start, int Length, Font Font)> GetRuns()
    {
        int s0 = _box.SelectionStart, len = _box.SelectionLength;
        var runs = new List<(int, int, Font)>();
        if (len <= 1 || len > MaxRunScan || SelectionIsUniform())
        {
            runs.Add((s0, len, _box.SelectionFont ?? _box.Font));
            return runs;
        }

        SetRedraw(false);
        try
        {
            int runStart = s0;
            Font? runFont = null;
            for (int i = s0; i < s0 + len; i++)
            {
                _box.Select(i, 1);
                var fi = _box.SelectionFont ?? _box.Font;
                if (runFont == null) { runFont = fi; continue; }
                if (SameFont(fi, runFont)) continue;
                runs.Add((runStart, i - runStart, runFont));
                runStart = i; runFont = fi;
            }
            runs.Add((runStart, s0 + len - runStart, runFont ?? _box.Font));
            _box.Select(s0, len);
        }
        finally { SetRedraw(true); }
        return runs;
    }

    void ApplyRuns(List<(int Start, int Length, Font Font)> runs, Func<Font, Font> make)
    {
        int s0 = _box.SelectionStart, len = _box.SelectionLength;
        _syncing = true;
        SetRedraw(false);
        try
        {
            foreach (var r in runs)
            {
                if (runs.Count > 1) _box.Select(r.Start, r.Length);
                var made = make(r.Font);
                _box.SelectionFont = made;
                made.Dispose();
            }
            _box.Select(s0, len);
        }
        finally
        {
            SetRedraw(true);
            _syncing = false;
        }
    }

    void SetRedraw(bool on)
    {
        if (!_box.IsHandleCreated) return;
        SendMessage(_box.Handle, 0x000B, on ? 1 : 0, 0);   // WM_SETREDRAW
        if (on) _box.Invalidate();
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    struct CharFormat
    {
        public int cbSize, dwMask, dwEffects, yHeight, yOffset, crTextColor;
        public byte bCharSet, bPitchAndFamily;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 32)] public string szFaceName;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref CharFormat lParam);

    /// <summary>Seçimde kalın/italik/altı çizili/üstü çizili, boyut ve yazı tipi adı tek değerli mi?</summary>
    bool SelectionIsUniform()
    {
        if (!_box.IsHandleCreated) return true;
        var cf = new CharFormat { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(CharFormat)), szFaceName = "" };
        SendMessage(_box.Handle, 0x043A, (IntPtr)1, ref cf);   // EM_GETCHARFORMAT, SCF_SELECTION
        const int need = 0x1 | 0x2 | 0x4 | 0x8 | unchecked((int)0x80000000) | 0x20000000;   // BOLD, ITALIC, UNDERLINE, STRIKEOUT, SIZE, FACE
        return (cf.dwMask & need) == need;
    }

    static bool SameFont(Font? a, Font? b) =>
        a != null && b != null && a.Name == b.Name && a.Size == b.Size && a.Style == b.Style;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    void Touched()
    {
        _box.Focus();
        RaiseChanged();
    }

    // Önceki temanın yazı rengiyle yazılmış metin (RTF renk tablosunda açıkça duran renk) yeni temanın yazı rengine taşınır;
    // kullanıcının seçtiği diğer renklere dokunulmaz. Böylece açık temada yazılan metin koyu temada da okunur.
    void RestoreWithColor(string rtf, Color from, Color to)
    {
        string a = $"\\red{from.R}\\green{from.G}\\blue{from.B};", b = $"\\red{to.R}\\green{to.G}\\blue{to.B};";
        int table = rtf.IndexOf("{\\colortbl", StringComparison.Ordinal);
        int end = table < 0 ? -1 : rtf.IndexOf('}', table);
        if (end > 0) rtf = rtf.Substring(0, table) + rtf.Substring(table, end - table).Replace(a, b) + rtf.Substring(end);
        bool modified = _box.Modified;
        int start = _box.SelectionStart, len = _box.SelectionLength;
        _syncing = true;
        try
        {
            _box.Rtf = rtf;
            _box.Select(start, len);
            _box.Modified = modified;
        }
        finally { _syncing = false; }
        SyncColor();
    }

    void SyncColor()
    {
        if (_syncing || !_box.IsHandleCreated) return;
        var col = _box.SelectionColor;   // karışık renkli seçimde Empty döner
        if (col.IsEmpty) return;
        _syncing = true;
        try { _color.Value = col; }
        finally { _syncing = false; }
    }

    void RaiseChanged()
    {
        if (_syncing) return;
        ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    // ---------------- Araç çubuğu ----------------

    void BuildToolbar()
    {
        var s = OndaStrings.Current;
        Add("", s.RichBold, () => ToggleStyle(FontStyle.Bold));
        Add("", s.RichItalic, () => ToggleStyle(FontStyle.Italic));
        Add("", s.RichUnderline, () => ToggleStyle(FontStyle.Underline));
        Add("", s.RichStrikeout, () => ToggleStyle(FontStyle.Strikeout));
        _bar.AddSeparator();
        Add("", s.RichFontSmaller, () => ChangeFontSize(-1));
        Add("", s.RichFontLarger, () => ChangeFontSize(1));
        _bar.AddSeparator();
        Add("", s.RichBullet, ToggleBullet);
        Add("", s.RichAlignLeft, () => SetAlignment(HorizontalAlignment.Left));
        Add("", s.RichAlignCenter, () => SetAlignment(HorizontalAlignment.Center));
        Add("", s.RichAlignRight, () => SetAlignment(HorizontalAlignment.Right));
        _bar.AddSeparator();
        Add("", s.RichUndo, Undo);
        Add("", s.RichRedo, Redo);
        _bar.TabStop = false;

        void Add(string icon, string hint, Action act)
        {
            var b = _bar.AddButton("", icon);
            b.Hint = hint;
            b.Click += (_, _) => act();
        }
    }

    // ---------------- Yerleşim ve çizim ----------------

    int BarH => Dpi(44);
    int Pad => Dpi(1);

    void LayoutParts()
    {
        if (_box == null) return;
        int w = Width, h = Height;
        int top = Pad;
        _bar.Visible = _color.Visible = _toolbarVisible;
        if (_toolbarVisible)
        {
            int pw = Math.Min(Dpi(132), Math.Max(0, w / 3));
            _color.Visible = pw >= Dpi(90);
            int cw = _color.Visible ? pw + Dpi(8) : 0;
            _bar.SetBounds(Pad, Pad, Math.Max(0, w - Pad * 2 - cw), BarH);
            if (_color.Visible)
            {
                _color.SetBounds(w - Pad - cw + Dpi(2), Pad + (BarH - _color.Height) / 2, pw, _color.Height);
            }
            top = Pad + BarH;
        }
        int inset = Dpi(10);
        _box.SetBounds(Pad + inset, top + inset, Math.Max(0, w - (Pad + inset) * 2), Math.Max(0, h - top - inset * 2 - Pad));
    }

    /// <inheritdoc />
    protected override void OnResize(EventArgs e) { LayoutParts(); base.OnResize(e); }

    /// <inheritdoc />
    protected override void OnDpiScaleChanged() { LayoutParts(); }

    /// <inheritdoc />
    protected override void OnThemeChanged() => ApplyColors();

    /// <inheritdoc />
    protected override void OnEnabledChanged(EventArgs e)
    {
        _box.Enabled = Enabled;
        _bar.Enabled = Enabled && !_box.ReadOnly;
        _color.Enabled = Enabled && !_box.ReadOnly;
        ApplyColors();
        base.OnEnabledChanged(e);
    }

    Color Fill => ReadOnly || !Enabled ? C.SurfaceAlt : C.Surface;

    void ApplyColors()
    {
        if (_box == null) return;
        _box.BackColor = Fill;
        // RichTextBox.ForeColor bütün metnin rengini değiştirir: yalnız tema yazı rengi değiştiyse atanır
        if (_box.ForeColor != C.Text)
        {
            // ForeColor ataması kullanıcının verdiği renkleri de siler: içerik önce saklanır, sonra yalnız eski
            // varsayılan yazı rengi yeni temanınkine çevrilerek geri yüklenir
            var old = _box.ForeColor;
            string? saved = _box.IsHandleCreated && _box.TextLength > 0 ? _box.Rtf : null;
            _box.ForeColor = C.Text;
            if (saved != null) RestoreWithColor(saved, old, C.Text);
        }
        Invalidate(true);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;
        var box = new RectangleF(0, 0, Width - 1, Height - 1);
        float rad = Dpi((float)OndaTheme.Radius);
        Gfx.FillRound(g, Fill, box, rad);
        var border = _focused ? c.Primary : ColorX.Blend(c.Border, c.BorderStrong, HoverT);
        Gfx.DrawRound(g, border, box, rad, Dpi(_focused ? 1.6f : 1f));
    }

    // ---------------- İç kontrol ----------------

    sealed class Editor : RichTextBox
    {
        readonly OndaRichTextEditor _owner;
        public Editor(OndaRichTextEditor owner) { _owner = owner; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!ReadOnly)
            {
                switch (keyData)
                {
                    case Keys.Control | Keys.B: _owner.ToggleStyle(FontStyle.Bold); return true;
                    case Keys.Control | Keys.I: _owner.ToggleStyle(FontStyle.Italic); return true;
                    case Keys.Control | Keys.U: _owner.ToggleStyle(FontStyle.Underline); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
