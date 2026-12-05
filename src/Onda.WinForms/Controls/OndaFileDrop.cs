using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Onda;

/// <summary>Bir dosyanın neden eklenmediği.</summary>
public enum OndaFileRejectReason { Type, Size, Count, Folder, NotFound }

/// <summary>Reddedilen dosya bilgisi.</summary>
public sealed class OndaFileRejectedEventArgs(string name, OndaFileRejectReason reason, string message) : EventArgs
{
    /// <summary>Dosya (ya da klasör) adı.</summary>
    public string Name { get; } = name;
    /// <summary>Reddedilme nedeni.</summary>
    public OndaFileRejectReason Reason { get; } = reason;
    /// <summary>Kullanıcıya gösterilebilir açıklama.</summary>
    public string Message { get; } = message;
}

/// <summary>Sürükle-bırak dosya alanı: kesikli kenarlı bırakma bölgesi ve altında eklenen dosyaların listesi.</summary>
[ToolboxItem(true), DefaultEvent("FilesChanged")]
[System.Drawing.ToolboxBitmap(typeof(OndaFileDrop))]
public class OndaFileDrop : OndaControl, IOndaAccessible
{
    sealed class Item(string path, string name, long size)
    {
        public string Path { get; } = path;
        public string Name { get; } = name;
        public long Size { get; } = size;
    }

    readonly List<Item> _items = new();
    string[] _allowed = Array.Empty<string>();
    long _maxSize = 10L * 1024 * 1024;
    int _maxFiles;
    bool _multiple = true;
    int _drag;                 // 0 yok, 1 uygun, 2 uygun değil
    string _dragMsg = "";
    int _hoverRow = -1, _hoverRemove = -1;
    bool _hoverZone, _hoverLink;
    Rectangle _linkRect;
    int _scroll;
    Font? _bigIcon;
    string? _tDrop, _tPick, _tSupported, _tMax, _tDialog, _tAll, _tAllowed, _tRemove, _aName;
    string? _mType, _mSize, _mCount, _mFolder, _mNotFound;

    /// <summary>Eklenen dosyalar değişince (ekleme, kaldırma, temizleme).</summary>
    public event EventHandler? FilesChanged;

    /// <summary>Bir dosya kurallara uymadığı için eklenmeyince.</summary>
    public event EventHandler<OndaFileRejectedEventArgs>? FileRejected;

    public OndaFileDrop()
    {
        Size = new Size(Dpi(440), Dpi(200));
        AllowDrop = true;
        TabStop = true;
        Cursor = Cursors.Default;
    }

    // ---------------- API ----------------

    /// <summary>Eklenen dosyaların tam yolları.</summary>
    [Browsable(false)]
    public IReadOnlyList<string> Files => _items.Select(i => i.Path).ToList();

    /// <summary>İzin verilen uzantılar (".pdf" ya da "pdf"); boşsa hepsi.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string[] AllowedExtensions { get => _allowed; set { _allowed = value ?? Array.Empty<string>(); Invalidate(); } }

    /// <summary>Dosya başına en büyük boyut (bayt); 0 sınırsız.</summary>
    [Category("Onda"), DefaultValue(10L * 1024 * 1024)]
    public long MaxFileSize { get => _maxSize; set { _maxSize = Math.Max(0, value); Invalidate(); } }

    /// <summary>En çok kaç dosya eklenebilir; 0 sınırsız.</summary>
    [Category("Onda"), DefaultValue(0)]
    public int MaxFiles { get => _maxFiles; set { _maxFiles = Math.Max(0, value); } }

    /// <summary>false: yeni dosya eskisinin yerine geçer.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool Multiple { get => _multiple; set { _multiple = value; Invalidate(); } }

    /// <summary>Bütün dosyaları listeden kaldırır.</summary>
    public void Clear()
    {
        if (_items.Count == 0) return;
        _items.Clear();
        Changed();
    }

    /// <summary>Dosyaları doğrulayarak ekler (klasörler ve bulunamayanlar reddedilir).</summary>
    public void AddFiles(IEnumerable<string> paths)
    {
        if (paths == null) return;
        bool any = false;
        foreach (var p in paths)
        {
            if (string.IsNullOrWhiteSpace(p)) continue;
            string name = Path.GetFileName(p.TrimEnd('\\', '/'));
            if (Directory.Exists(p)) { Reject(name, OndaFileRejectReason.Folder); continue; }
            long size;
            try { var fi = new FileInfo(p); if (!fi.Exists) { Reject(name, OndaFileRejectReason.NotFound); continue; } size = fi.Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            { Reject(name, OndaFileRejectReason.NotFound); continue; }
            if (AddCore(p, size)) any = true;
        }
        if (any) Changed();
    }

    /// <summary>Tek dosyayı (yol + boyut) doğrulayıp listeye ekler; dosya sistemine dokunmaz. Eklendiyse true.</summary>
    internal bool AddEntry(string path, long size)
    {
        bool ok = AddCore(path, size);
        if (ok) Changed();
        return ok;
    }

    bool AddCore(string path, long size)
    {
        string name = Path.GetFileName(path);
        var why = Validate(name, size, _allowed, _maxSize);
        if (why != null) { Reject(name, why.Value); return false; }
        if (_items.Any(i => string.Equals(i.Path, path, StringComparison.OrdinalIgnoreCase))) return false;
        if (!_multiple) _items.Clear();
        else if (_maxFiles > 0 && _items.Count >= _maxFiles) { Reject(name, OndaFileRejectReason.Count); return false; }
        _items.Add(new Item(path, name, size));
        return true;
    }

    /// <summary>Listeden bir dosyayı kaldırır.</summary>
    public bool RemoveFile(string path)
    {
        int i = _items.FindIndex(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return false;
        _items.RemoveAt(i);
        Changed();
        return true;
    }

    void Reject(string name, OndaFileRejectReason why)
        => FileRejected?.Invoke(this, new OndaFileRejectedEventArgs(name, why, MessageFor(why)));

    void Changed()
    {
        _hoverRow = _hoverRemove = -1;
        ClampScroll();
        Invalidate();
        FilesChanged?.Invoke(this, EventArgs.Empty);
        A11yNotify(AccessibleEvents.ValueChange);
    }

    string MessageFor(OndaFileRejectReason why) => why switch
    {
        OndaFileRejectReason.Type => TypeRejectedText,
        OndaFileRejectReason.Size => string.Format(CultureInfo.CurrentCulture, TooLargeText, FormatSize(_maxSize)),
        OndaFileRejectReason.Count => string.Format(CultureInfo.CurrentCulture, TooManyText, _maxFiles),
        OndaFileRejectReason.Folder => FolderRejectedText,
        _ => NotFoundText,
    };

    // ---------------- Saf mantık ----------------

    /// <summary>Uzantı ve boyut kuralı; uygunsa null. Dosya sistemine dokunmaz.</summary>
    internal static OndaFileRejectReason? Validate(string name, long size, string[] allowed, long maxSize)
    {
        if (allowed != null && allowed.Length > 0)
        {
            string ext = Path.GetExtension(name ?? "").ToLowerInvariant();
            bool ok = false;
            foreach (var a in allowed)
                if (NormalizeExt(a) == ext && ext.Length > 0) { ok = true; break; }
            if (!ok) return OndaFileRejectReason.Type;
        }
        if (maxSize > 0 && size > maxSize) return OndaFileRejectReason.Size;
        return null;
    }

    /// <summary>"PDF", "*.pdf", ".Pdf" → ".pdf".</summary>
    internal static string NormalizeExt(string? e)
    {
        e = (e ?? "").Trim().ToLowerInvariant();
        if (e.StartsWith("*")) e = e.Substring(1);
        if (e.Length > 0 && e[0] != '.') e = "." + e;
        return e;
    }

    /// <summary>Bayt sayısını B / KB / MB / GB olarak yazar.</summary>
    internal static string FormatSize(long b)
    {
        var ci = CultureInfo.CurrentCulture;
        if (b < 1024) return b.ToString(ci) + " B";
        if (b < 1024L * 1024) return (b / 1024.0).ToString("0", ci) + " KB";
        if (b < 1024L * 1024 * 1024) return (b / 1048576.0).ToString("0.#", ci) + " MB";
        return (b / 1073741824.0).ToString("0.##", ci) + " GB";
    }

    // ---------------- Metinler (OndaStrings'e taşınacak) ----------------

    /// <summary>Boş alandaki ana metin (bağlantıdan önceki kısım).</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string DropText { get => _tDrop ?? OndaStrings.Current.FileDropText; set => _tDrop = value; }
    bool ShouldSerializeDropText() => _tDrop != null;   // varsayılan dil metni koda yazılmasın
    void ResetDropText() => _tDrop = null;
    /// <summary>Bağlantı gibi görünen "seçin" metni.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string PickText { get => _tPick ?? OndaStrings.Current.FileDropPick; set => _tPick = value; }
    bool ShouldSerializePickText() => _tPick != null;   // varsayılan dil metni koda yazılmasın
    void ResetPickText() => _tPick = null;
    /// <summary>Altta soluk ipucu: türler.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string SupportedText { get => _tSupported ?? "{0}"; set => _tSupported = value; }
    bool ShouldSerializeSupportedText() => _tSupported != null;
    void ResetSupportedText() => _tSupported = null;
    /// <summary>İpucunda tür ile boyut arasındaki bölüm: "en fazla {0}".</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string MaxSizeText { get => _tMax ?? OndaStrings.Current.FileDropMaxSize; set => _tMax = value; }
    bool ShouldSerializeMaxSizeText() => _tMax != null;   // varsayılan dil metni koda yazılmasın
    void ResetMaxSizeText() => _tMax = null;
    /// <summary>Dosya iletişim kutusu başlığı.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string DialogTitle { get => _tDialog ?? OndaStrings.Current.SelectFiles; set => _tDialog = value; }
    bool ShouldSerializeDialogTitle() => _tDialog != null;   // varsayılan dil metni koda yazılmasın
    void ResetDialogTitle() => _tDialog = null;
    /// <summary>Dosya iletişim kutusunda "desteklenen dosyalar" süzgeci.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string FilterSupportedText { get => _tAllowed ?? OndaStrings.Current.SupportedFiles; set => _tAllowed = value; }
    bool ShouldSerializeFilterSupportedText() => _tAllowed != null;   // varsayılan dil metni koda yazılmasın
    void ResetFilterSupportedText() => _tAllowed = null;
    /// <summary>Dosya iletişim kutusunda "tüm dosyalar" süzgeci.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string FilterAllText { get => _tAll ?? OndaStrings.Current.AllFiles; set => _tAll = value; }
    bool ShouldSerializeFilterAllText() => _tAll != null;   // varsayılan dil metni koda yazılmasın
    void ResetFilterAllText() => _tAll = null;
    /// <summary>Kaldır düğmesinin erişilebilirlik adı.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string RemoveText { get => _tRemove ?? OndaStrings.Current.Remove; set => _tRemove = value; }
    bool ShouldSerializeRemoveText() => _tRemove != null;   // varsayılan dil metni koda yazılmasın
    void ResetRemoveText() => _tRemove = null;
    /// <summary>Kontrolün ekran okuyucudaki adı (AccessibleName verilmemişse).</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string BrowseText { get => _aName ?? OndaStrings.Current.SelectFiles; set => _aName = value; }
    bool ShouldSerializeBrowseText() => _aName != null;   // varsayılan dil metni koda yazılmasın
    void ResetBrowseText() => _aName = null;
    /// <summary>İzin verilmeyen tür.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string TypeRejectedText { get => _mType ?? OndaStrings.Current.FileTypeRejected; set => _mType = value; }
    bool ShouldSerializeTypeRejectedText() => _mType != null;   // varsayılan dil metni koda yazılmasın
    void ResetTypeRejectedText() => _mType = null;
    /// <summary>Çok büyük dosya ({0} = sınır).</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string TooLargeText { get => _mSize ?? OndaStrings.Current.FileTooLarge; set => _mSize = value; }
    bool ShouldSerializeTooLargeText() => _mSize != null;   // varsayılan dil metni koda yazılmasın
    void ResetTooLargeText() => _mSize = null;
    /// <summary>Çok fazla dosya ({0} = sınır).</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string TooManyText { get => _mCount ?? OndaStrings.Current.FileTooMany; set => _mCount = value; }
    bool ShouldSerializeTooManyText() => _mCount != null;   // varsayılan dil metni koda yazılmasın
    void ResetTooManyText() => _mCount = null;
    /// <summary>Klasör bırakıldı.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string FolderRejectedText { get => _mFolder ?? OndaStrings.Current.FolderRejected; set => _mFolder = value; }
    bool ShouldSerializeFolderRejectedText() => _mFolder != null;   // varsayılan dil metni koda yazılmasın
    void ResetFolderRejectedText() => _mFolder = null;
    /// <summary>Dosya bulunamadı.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)] public string NotFoundText { get => _mNotFound ?? OndaStrings.Current.FileNotFound; set => _mNotFound = value; }
    bool ShouldSerializeNotFoundText() => _mNotFound != null;   // varsayılan dil metni koda yazılmasın
    void ResetNotFoundText() => _mNotFound = null;

    string HintText
    {
        get
        {
            var parts = new List<string>();
            if (_allowed.Length > 0)
                parts.Add(string.Join(", ", _allowed.Select(a => NormalizeExt(a).TrimStart('.').ToUpperInvariant()).Where(s => s.Length > 0)));
            if (_maxSize > 0) parts.Add(string.Format(CultureInfo.CurrentCulture, MaxSizeText, FormatSize(_maxSize)));
            return string.Join(" · ", parts);
        }
    }

    // ---------------- Yerleşim ----------------

    int RowH => Dpi(48);
    int RowGap => Dpi(6);

    Rectangle ZoneRect
    {
        get
        {
            if (_items.Count == 0) return new Rectangle(0, 0, Width, Height);
            int h = Math.Max(Dpi(84), Math.Min(Dpi(120), Height / 2));
            return new Rectangle(0, 0, Width, Math.Min(h, Height));
        }
    }

    Rectangle ListRect
    {
        get
        {
            if (_items.Count == 0) return Rectangle.Empty;
            int top = ZoneRect.Bottom + Dpi(10);
            return new Rectangle(0, top, Width, Math.Max(0, Height - top));
        }
    }

    int ContentH => _items.Count * (RowH + RowGap) - RowGap;

    void ClampScroll() => _scroll = MathX.Clamp(_scroll, 0, Math.Max(0, ContentH - ListRect.Height));

    Rectangle RowRect(int i)
    {
        var lr = ListRect;
        return new Rectangle(0, lr.Y + i * (RowH + RowGap) - _scroll, lr.Width - (ContentH > lr.Height ? Dpi(8) : 0), RowH);
    }

    Rectangle RemoveRect(int i)
    {
        var r = RowRect(i);
        int s = Dpi(28);
        return new Rectangle(r.Right - s - Dpi(10), r.Y + (r.Height - s) / 2, s, s);
    }

    // ---------------- Dosya seçme ----------------

    /// <summary>Dosya seçme penceresini açar.</summary>
    public void BrowseFiles()
    {
        using var dlg = new OpenFileDialog { Title = DialogTitle, Multiselect = _multiple, CheckFileExists = true };
        var exts = _allowed.Select(NormalizeExt).Where(s => s.Length > 1).Distinct().ToList();
        string all = FilterAllText + "|*.*";
        dlg.Filter = exts.Count > 0
            ? FilterSupportedText + "|" + string.Join(";", exts.Select(x => "*" + x)) + "|" + all
            : all;
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK) AddFiles(dlg.FileNames);
    }

    // ---------------- Sürükle-bırak ----------------

    static string[]? DroppedPaths(IDataObject? d)
        => d != null && d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null;

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        var paths = DroppedPaths(e.Data);
        if (paths == null || paths.Length == 0) { e.Effect = DragDropEffects.None; return; }
        _drag = 1; _dragMsg = "";
        foreach (var p in paths)
        {
            string name = Path.GetFileName(p.TrimEnd('\\', '/'));
            try
            {
                if (Directory.Exists(p)) { _drag = 2; _dragMsg = FolderRejectedText; break; }
                var why = Validate(name, new FileInfo(p).Length, _allowed, _maxSize);
                if (why != null) { _drag = 2; _dragMsg = MessageFor(why.Value); break; }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        }
        e.Effect = _drag == 1 ? DragDropEffects.Copy : DragDropEffects.None;
        Invalidate();
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effect = _drag == 1 ? DragDropEffects.Copy : DragDropEffects.None;
    }

    protected override void OnDragLeave(EventArgs e) { _drag = 0; Invalidate(); base.OnDragLeave(e); }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        _drag = 0;
        Invalidate();
        var paths = DroppedPaths(e.Data);
        if (paths != null) AddFiles(paths);
    }

    // ---------------- Fare / klavye ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int row = -1, rem = -1;
        var lr = ListRect;
        if (!lr.IsEmpty && lr.Contains(e.Location))
            for (int i = 0; i < _items.Count; i++)
            {
                if (RowRect(i).Contains(e.Location)) row = i;
                if (RemoveRect(i).Contains(e.Location)) rem = i;
            }
        var z = ZoneRect;
        bool inZone = z.Contains(e.Location);
        bool link = inZone && _items.Count == 0 && _linkRect.Contains(e.Location);
        if (row != _hoverRow || rem != _hoverRemove || inZone != _hoverZone || link != _hoverLink)
        {
            _hoverRow = row; _hoverRemove = rem; _hoverZone = inZone; _hoverLink = link;
            Cursor = inZone || rem >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hoverRow = _hoverRemove = -1; _hoverZone = _hoverLink = false;
        Cursor = Cursors.Default;
        base.OnMouseLeave(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        for (int i = 0; i < _items.Count; i++)
            if (!ListRect.IsEmpty && ListRect.Contains(e.Location) && RemoveRect(i).Contains(e.Location))
            {
                _items.RemoveAt(i);
                Changed();
                return;
            }
        if (ZoneRect.Contains(e.Location)) BrowseFiles();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ContentH <= ListRect.Height) return;
        _scroll -= Math.Sign(e.Delta) * (RowH + RowGap);
        ClampScroll();
        Invalidate();
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Enter or Keys.Space || base.IsInputKey(k);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { BrowseFiles(); e.Handled = true; }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); ClampScroll(); }

    // ---------------- Çizim ----------------

    static string TypeGlyph(string name, out Color color)
    {
        var c = C;
        switch (Path.GetExtension(name).ToLowerInvariant())
        {
            case ".pdf": color = c.Danger; return "";
            case ".jpg": case ".jpeg": case ".png": case ".gif": case ".bmp": case ".webp": case ".tif": case ".tiff":
                color = c.Info; return "";
            case ".xls": case ".xlsx": case ".csv": case ".ods":
                color = c.Success; return "";
            case ".doc": case ".docx": case ".odt": case ".txt": case ".rtf":
                color = c.Primary; return "";
            default: color = c.TextMuted; return "";
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        PaintZone(g, ZoneRect);
        if (_items.Count > 0) PaintList(g);
    }

    void PaintZone(Graphics g, Rectangle z)
    {
        var c = C;
        float rad = Dpi((float)OndaTheme.Radius) + Dpi(2f);
        float bw = Dpi(1.5f);
        var rect = new RectangleF(bw / 2, bw / 2, z.Width - bw, z.Height - bw);
        rect.Y += z.Y;
        Color border, fill;
        if (_drag == 1) { border = c.Primary; fill = ColorX.Alpha(c.Primary, 22); }
        else if (_drag == 2) { border = c.Danger; fill = ColorX.Alpha(c.Danger, 18); }
        else
        {
            border = ColorX.Blend(ColorX.Blend(c.Border, c.TextMuted, 0.35f), c.Primary, _hoverZone ? 0.6f : 0f);
            fill = _hoverZone ? ColorX.Alpha(c.Primary, 8) : Color.Transparent;
        }
        Gfx.FillRound(g, fill, rect, rad);
        using (var pen = new Pen(border, bw) { DashStyle = DashStyle.Dash, DashCap = DashCap.Round })
        using (var path = Gfx.Round(rect, rad))
            g.DrawPath(pen, path);
        if (ShowFocusRing) Gfx.DrawRound(g, ColorX.Alpha(c.Primary, 150), new RectangleF(Dpi(3f), z.Y + Dpi(3f), z.Width - Dpi(6f), z.Height - Dpi(6f)), rad, Dpi(1.5f));

        bool compact = z.Height < Dpi(110);
        _bigIcon ??= new Font(OndaTheme.IconFontLarge.FontFamily, 22f);
        var iconCol = _drag == 2 ? c.Danger : _drag == 1 || _hoverZone ? c.Primary : c.TextMuted;
        string glyph = _drag == 2 ? "" : "";
        int lineH = Gfx.Measure("A", OndaTheme.Font).Height;
        int hintH = Gfx.Measure("A", OndaTheme.FontSmall).Height;
        string hint = _drag == 2 ? _dragMsg : HintText;
        int iconH = compact ? Dpi(26) : Dpi(40);
        int blockH = iconH + Dpi(6) + lineH + (hint.Length > 0 ? Dpi(4) + hintH : 0);
        int y = z.Y + Math.Max(Dpi(4), (z.Height - blockH) / 2);

        // Bulut/yükleme simgesi: yumuşak daire içinde
        int disc = iconH;
        var dr = new RectangleF(z.X + (z.Width - disc) / 2f, y, disc, disc);
        Gfx.FillRound(g, ColorX.Alpha(iconCol, 26), dr, disc / 2f);
        using (var f = compact ? new Font(OndaTheme.IconFontLarge.FontFamily, 13f) : null)
            Gfx.Text(g, glyph, f ?? _bigIcon, Rectangle.Round(dr), iconCol, Gfx.Center);
        y += iconH + Dpi(6);

        if (_drag == 2)
        {
            Gfx.Text(g, _dragMsg, OndaTheme.FontSemibold, new Rectangle(z.X, y, z.Width, lineH), c.Danger, Gfx.Center);
            return;
        }
        // "Dosyaları buraya sürükleyin ya da seçin": seçin bağlantı rengi
        var a = Gfx.Measure(DropText.TrimEnd(), OndaTheme.Font);
        var b = Gfx.Measure(PickText, OndaTheme.FontSemibold);
        int space = Gfx.Measure("a a", OndaTheme.Font).Width - Gfx.Measure("aa", OndaTheme.Font).Width;
        int total = a.Width + space + b.Width;
        int x = z.X + (z.Width - total) / 2;
        var line = new Rectangle(x, y, a.Width + 2, lineH);
        Gfx.Text(g, DropText.TrimEnd(), OndaTheme.Font, line, c.Text, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        var link = new Rectangle(x + a.Width + space, y, b.Width + 2, lineH);
        _linkRect = link;
        var lc = _hoverLink ? ColorX.Shade(c.Primary, 0.1f) : c.Primary;
        Gfx.Text(g, PickText, OndaTheme.FontSemibold, link, lc, Gfx.Left & ~TextFormatFlags.EndEllipsis);
        if (_hoverLink)
            using (var br = new SolidBrush(lc)) g.FillRectangle(br, link.X, link.Y + lineH - Dpi(2), b.Width, Math.Max(1, Dpi(1)));
        y += lineH + Dpi(4);
        if (hint.Length > 0)
            Gfx.Text(g, hint, OndaTheme.FontSmall, new Rectangle(z.X + Dpi(8), y, z.Width - Dpi(16), hintH), ColorX.Alpha(c.TextMuted, 200), Gfx.Center);
    }

    void PaintList(Graphics g)
    {
        var c = C;
        var lr = ListRect;
        if (lr.Height <= 0) return;
        var st = g.Save();
        g.SetClip(lr);
        float rad = Dpi((float)OndaTheme.Radius);
        for (int i = 0; i < _items.Count; i++)
        {
            var r = RowRect(i);
            if (r.Bottom < lr.Top || r.Top > lr.Bottom) continue;
            var it = _items[i];
            bool hot = i == _hoverRow;
            var rf = new RectangleF(r.X, r.Y, r.Width, r.Height);
            Gfx.FillRound(g, hot ? ColorX.Blend(c.Surface, c.SurfaceAlt, 0.5f) : c.Surface, rf, rad);
            Gfx.DrawRound(g, c.Border, rf, rad);

            string glyph = TypeGlyph(it.Name, out var col);
            int chip = Dpi(32);
            var cr = new RectangleF(r.X + Dpi(10), r.Y + (r.Height - chip) / 2f, chip, chip);
            Gfx.FillRound(g, ColorX.Alpha(col, 30), cr, Dpi(8f));
            Gfx.Text(g, glyph, OndaTheme.IconFont, Rectangle.Round(cr), col, Gfx.Center);

            int tx = r.X + Dpi(10) + chip + Dpi(10);
            int tw = RemoveRect(i).X - Dpi(6) - tx;
            int nameH = Gfx.Measure("A", OndaTheme.Font).Height, szH = Gfx.Measure("A", OndaTheme.FontSmall).Height;
            int ty = r.Y + (r.Height - nameH - szH - Dpi(1)) / 2;
            Gfx.Text(g, it.Name, OndaTheme.Font, new Rectangle(tx, ty, Math.Max(0, tw), nameH), c.Text);
            Gfx.Text(g, FormatSize(it.Size), OndaTheme.FontSmall, new Rectangle(tx, ty + nameH + Dpi(1), Math.Max(0, tw), szH), c.TextMuted);

            var xr = RemoveRect(i);
            bool xh = i == _hoverRemove;
            if (xh) Gfx.FillRound(g, ColorX.Alpha(c.Danger, 26), xr, Dpi(7f));
            Gfx.Text(g, "", OndaTheme.IconFontSmall, xr, xh ? c.Danger : c.TextMuted, Gfx.Center);
        }
        // İnce kaydırma göstergesi
        if (ContentH > lr.Height)
        {
            float ratio = lr.Height / (float)ContentH;
            float th = Math.Max(Dpi(24f), lr.Height * ratio);
            float ty = lr.Y + (lr.Height - th) * (_scroll / (float)Math.Max(1, ContentH - lr.Height));
            Gfx.FillRound(g, ColorX.Alpha(c.TextMuted, 110), new RectangleF(lr.Right - Dpi(5f), ty, Dpi(4f), th), Dpi(2f));
        }
        g.Restore(st);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _bigIcon?.Dispose(); _bigIcon = null; }
        base.Dispose(disposing);
    }

    // ---------------- Erişilebilirlik ----------------

    protected override AccessibleObject CreateAccessibilityInstance() => new OndaAccessible(this, this);

#if NETFRAMEWORK
    string? IOndaAccessible.A11yDescription => null;
    AccessibleStates IOndaAccessible.A11yState => AccessibleStates.None;
    void IOndaAccessible.A11yDoDefaultAction() => BrowseFiles();
#endif
    AccessibleRole IOndaAccessible.A11yRole => AccessibleRole.PushButton;
    string IOndaAccessible.A11yName => BrowseText;
    string? IOndaAccessible.A11yValue => _items.Count == 0 ? null : string.Join(", ", _items.Select(i => i.Name));
    string? IOndaAccessible.A11yDefaultAction => OndaStrings.Current.ActionOpen;
#if !NETFRAMEWORK
    void IOndaAccessible.A11yDoDefaultAction() => BrowseFiles();
#endif
    int IOndaAccessible.A11yChildCount => _items.Count;
    OndaA11yChild IOndaAccessible.A11yChild(int i) => new(_items[i].Name, AccessibleRole.ListItem, AccessibleStates.None,
        RowRect(i), FormatSize(_items[i].Size), RemoveText);
    void IOndaAccessible.A11yChildAction(int i) { if (i >= 0 && i < _items.Count) { _items.RemoveAt(i); Changed(); } }
}
