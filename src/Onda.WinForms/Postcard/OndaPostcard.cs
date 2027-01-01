using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Onda;

/// <summary><see cref="OndaPostcard.Copying"/> olayının bilgisi: neyin paylaşılmak üzere olduğu.</summary>
public sealed class OndaPostcardEventArgs : CancelEventArgs
{
    internal OndaPostcardEventArgs(IReadOnlyList<object> items, IReadOnlyList<OndaGridColumn> columns, string title, bool toFile)
    {
        Items = items; Columns = columns; Title = title; ToFile = toFile;
    }

    /// <summary>Seçili kayıtlar (resme sığmayanlar dahil).</summary>
    public IReadOnlyList<object> Items { get; }
    /// <summary>Resimde görünen kolonlar.</summary>
    public IReadOnlyList<OndaGridColumn> Columns { get; }
    /// <summary>Resmin başlığı; başlık yoksa boş.</summary>
    public string Title { get; }
    /// <summary>Resim dosyaya kaydediliyorsa true, panoya kopyalanıyorsa false.</summary>
    public bool ToFile { get; }
}

/// <summary>
/// Tabloda seçili kayıtları telefonda okunabilen bir resme çevirir: Ctrl+Shift+C önizlemeyi açar, Enter resmi panoya kopyalar,
/// Ctrl+S PNG olarak kaydeder. Önizlemede kolonlar resimden çıkarılabilir, başlık değiştirilebilir. Kolonlar sığmazsa kayıtlar alt alta dizilir.
/// </summary>
/// <example>
/// <code>
/// var kart = new OndaPostcard(grid) { Title = () => musteri.Unvan, Footer = "Örnek Ticaret" };
/// kart.NeverShow("Maliyet", "KarOrani");                       // resme hiçbir zaman girmez
/// kart.WarnWhenMixed("Musteri");                               // iki müşterinin kaydı birlikte seçiliyse sorar
/// kart.Copying += (s, e) => e.Cancel = !yetki.Paylasabilir;
/// </code>
/// </example>
[ToolboxItem(true), DefaultEvent("Copying")]
public sealed class OndaPostcard : Component, IOndaGridPostcard
{
    const Keys DefaultShortcut = Keys.Control | Keys.Shift | Keys.C;
    /// <summary>Resim mantıksal boyutunun iki katı çizilir: telefon ekranında keskin durur.</summary>
    const float ImageScale = 2f;

    OndaGrid? _grid;
    int _maxRows = 40;
    readonly HashSet<string> _never = new(StringComparer.OrdinalIgnoreCase);
    readonly List<string> _mixed = new();

    /// <summary>Bileşeni oluşturur; <see cref="Grid"/> verin.</summary>
    public OndaPostcard() { }

    /// <summary>Bileşeni tabloya bağlar.</summary>
    public OndaPostcard(OndaGrid grid) { Grid = grid ?? throw new ArgumentNullException(nameof(grid)); }

    /// <summary>Tasarımcı için: bileşeni forma ekler, form kapanınca birlikte kapanır.</summary>
    public OndaPostcard(IContainer container) { (container ?? throw new ArgumentNullException(nameof(container))).Add(this); }

    // Test kancaları: gerçek pano, dosya penceresi ve soru yerine.
    internal Func<Bitmap, bool> WriteImage = ToClipboard;
    internal Func<Form, string, string?> AskPath = PickFile;
    internal Func<Form, string, bool> Confirm = (owner, text) => OndaMessageBox.Show(owner, text, null, OndaMessageKind.Warning, MessageBoxButtons.YesNo) == DialogResult.Yes;
    internal Action<string, bool> Notify = (text, ok) => { if (ok) OndaToast.Success(text); else OndaToast.Warning(text); };
    internal Action<PostcardForm>? ShowForm;
    internal Func<DateTime> Clock = () => DateTime.Now;

    // ---------------- Özellikler ----------------

    /// <summary>Resmi alınacak tablo. Bir tabloya aynı anda tek OndaPostcard bağlanır; sonuncusu geçerlidir.</summary>
    [Category("Onda"), DefaultValue(null)]
    public OndaGrid? Grid
    {
        get => _grid;
        set
        {
            if (_grid == value) return;
            if (_grid != null) { _grid.DetachPostcard(this); _grid.Disposed -= GridDisposed; }
            _grid = value;
            if (_grid != null) { _grid.AttachPostcard(this); _grid.Disposed += GridDisposed; }
        }
    }

    void GridDisposed(object? s, EventArgs e) => Grid = null;

    /// <summary>Kapalıysa kısayol önizlemeyi açmaz.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool Enabled { get; set; } = true;

    /// <summary>Tabloda önizlemeyi açan tuşlar (Ctrl+Shift+C); <see cref="Keys.None"/> kısayolu kapatır.</summary>
    [Category("Onda"), DefaultValue(DefaultShortcut)]
    public Keys Shortcut { get; set; } = DefaultShortcut;

    /// <summary>Resmin başlığı; önizleme her açıldığında sorulur. Kullanıcı önizlemede değiştirebilir.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?>? Title { get; set; }

    /// <summary>Resmin altına yazılan küçük yazı (firma adı gibi).</summary>
    [Category("Onda"), DefaultValue(""), Localizable(true)]
    public string Footer { get; set; } = "";

    /// <summary>Başlığın yanındaki logo. Resim açık renkli çizilir; koyu zemin için hazırlanmış logo kullanmayın.</summary>
    [Category("Onda"), DefaultValue(null)]
    public Image? Logo { get; set; }

    /// <summary>Başlığın altına bugünün tarihi yazılır.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowDate { get; set; } = true;

    /// <summary>Toplamı gösterilen kolonların (<see cref="OndaGridColumn.ShowTotal"/>) seçili kayıtlardaki toplamı yazılır.</summary>
    [Category("Onda"), DefaultValue(true)]
    public bool ShowTotals { get; set; } = true;

    /// <summary>Resimde tek tek görünen en çok kayıt (1 ile 100 arası). Kalanların sayısı yazılır, toplam yine bütün seçimindir.</summary>
    [Category("Onda"), DefaultValue(40)]
    public int MaxRows { get => _maxRows; set => _maxRows = MathX.Clamp(value, 1, 100); }

    /// <summary>
    /// Resim kopyalanmadan ya da kaydedilmeden hemen önce. <c>e.Cancel = true</c> paylaşımı durdurur; yetki denetimi ve kayıt tutmak içindir.
    /// <see cref="Render"/> bu olayı tetiklemez.
    /// </summary>
    [Category("Onda")]
    public event EventHandler<OndaPostcardEventArgs>? Copying;

    /// <summary>
    /// Resme hiçbir zaman girmeyecek kolonlar: alan adı ya da başlık. Tabloda görünseler bile kullanıcı önizlemede açamaz.
    /// </summary>
    public void NeverShow(params string[] fields)
    {
        foreach (var f in fields ?? throw new ArgumentNullException(nameof(fields)))
            if (!string.IsNullOrWhiteSpace(f)) _never.Add(f.Trim());
    }

    /// <summary>
    /// Seçili kayıtlarda bu alanların birden çok değeri varsa önizlemede uyarır ve kopyalamadan önce sorar: bir müşterinin bilgisi ötekine gitmesin.
    /// Alan tabloda kolon olmak zorunda değildir; satır nesnesinin özelliği de olabilir.
    /// </summary>
    public void WarnWhenMixed(params string[] fields)
    {
        foreach (var f in fields ?? throw new ArgumentNullException(nameof(fields)))
            if (!string.IsNullOrWhiteSpace(f) && !_mixed.Contains(f)) _mixed.Add(f);
    }

    // ---------------- Kullanım ----------------

    /// <summary>Seçili kayıtların önizlemesini açar. Seçili kayıt yoksa kısa bir bildirim gösterir.</summary>
    public void Show()
    {
        if (_grid is not { IsDisposed: false } g) return;
        var items = g.SelectedItems;
        if (items.Count == 0) { Notify(OndaStrings.Current.PostcardNothing, false); return; }
        if (!g.ShownColumns.Any(c => !IsLocked(c))) { Notify(OndaStrings.Current.PostcardNoColumns, false); return; }
        using var f = new PostcardForm(this, g, items.ToArray(), (Title?.Invoke() ?? "").Trim());
        if (ShowForm != null) { ShowForm(f); return; }
        var owner = g.FindForm();
        f.DimOwner = owner != null;
        f.AnimateOpen = true;
        if (owner == null) { f.StartPosition = FormStartPosition.CenterScreen; f.ShowDialog(); }
        else f.ShowDialog(owner);
    }

    /// <summary>
    /// Seçili kayıtların resmini önizleme açmadan döner (e-posta eki, rapor gibi); seçili kayıt ya da paylaşılabilecek kolon yoksa null.
    /// <see cref="NeverShow"/> kolonları burada da çıkmaz. Dönen resmi siz kapatırsınız (Dispose).
    /// </summary>
    public Bitmap? Render()
    {
        if (_grid is not { IsDisposed: false } g) return null;
        var items = g.SelectedItems;
        var cols = g.ShownColumns.Where(c => !IsLocked(c)).ToList();
        if (items.Count == 0 || cols.Count == 0) return null;
        return new PostcardCard(Read(g, items, cols, (Title?.Invoke() ?? "").Trim())).Render(ImageScale);
    }

    bool IOndaGridPostcard.KeyDown(KeyEventArgs e)
    {
        if (!Enabled || Shortcut == Keys.None || e.KeyData != Shortcut) return false;
        Show();
        return true;
    }

    // ---------------- Tablodan okuma ----------------

    internal bool IsLocked(OndaGridColumn col) => _never.Contains(col.Field) || _never.Contains(col.Caption);

    internal PostcardData Read(OndaGrid g, IReadOnlyList<object> items, IReadOnlyList<OndaGridColumn> cols, string title, string titleHint = "")
    {
        var s = OndaStrings.Current;
        var cul = System.Globalization.CultureInfo.CurrentCulture;
        string count = OndaStrings.Format(s.RecordsFormat, items.Count);
        var past = g.PastTime;
        var d = new PostcardData
        {
            Title = title, TitleHint = titleHint, Footer = (Footer ?? "").Trim(), Logo = Logo, Rtl = g.RightToLeft == RightToLeft.Yes,
            Subtitle = ShowDate && past == null ? Clock().ToString("d MMMM yyyy", cul) + "  ·  " + count : count,
            Past = past is { } t ? OndaStrings.Format(s.PostcardPastFormat, t.ToString("d MMMM yyyy HH:mm", cul)) : "",
            TotalLabel = OndaStrings.Format(s.PostcardTotalFormat, count),
            More = items.Count > MaxRows ? OndaStrings.Format(s.PostcardMoreFormat, items.Count - MaxRows) : "",
        };
        d.Columns.AddRange(cols);
        var light = OndaTheme.LightColors;
        foreach (var it in items.Take(MaxRows))
            d.Rows.Add(cols.Select(c => ReadCell(g, c, it, light)).ToArray());
        d.Totals = cols.Select(c => ShowTotals && c.ShowTotal && items.Count > 1 ? g.TotalText(c, items) : null).ToArray();
        return d;
    }

    static PostcardCell ReadCell(OndaGrid g, OndaGridColumn col, object item, OndaPalette light)
    {
        object? v = g.GetValue(col, item);
        string text = g.FormatValue(col, v);
        switch (col.Kind)
        {
            case OndaColumnKind.Badge when text.Length > 0:
                return new(text, col.BadgeColor?.Invoke(v) is { } c ? ToLight(c, light) : OndaGrid.AutoBadgeColor(text, light));
            case OndaColumnKind.Progress when col.Format == null && col.Formatter == null:
                return new(OndaValues.ToNumber(v) is { } d ? OndaStrings.Format(OndaStrings.Current.PercentFormat, d.ToString("0")) : "");
            case OndaColumnKind.Money when OndaValues.ToNumber(v) is < 0:
                return new(text, light.Danger);
        }
        return new(text);
    }

    // Uygulamanın verdiği rozet rengi çoğunlukla temanın rengidir; koyu temadaki hâli beyaz zeminde soluk kalır.
    static Color ToLight(Color c, OndaPalette light)
    {
        var now = OndaTheme.Colors;
        return c == now.Success ? light.Success : c == now.Warning ? light.Warning : c == now.Danger ? light.Danger
            : c == now.Info ? light.Info : c == now.Primary ? light.Primary : c == now.TextMuted ? light.TextMuted : c;
    }

    /// <summary>Karışık seçim uyarısı; seçim karışık değilse null.</summary>
    internal string? MixedWarning(OndaGrid g, IReadOnlyList<object> items)
    {
        foreach (var field in _mixed)
        {
            var col = g.Columns.FirstOrDefault(c => string.Equals(c.Field, field, StringComparison.OrdinalIgnoreCase));
            var values = new List<string>();
            bool found = col != null;
            foreach (var it in items)
            {
                string text;
                if (col != null) text = g.GetText(col, it);
                else if (TypeDescriptor.GetProperties(it).Find(field, true) is { } p) { text = p.GetValue(it)?.ToString() ?? ""; found = true; }
                else continue;
                if (!values.Contains(text)) values.Add(text);
            }
            // sessizce geçilirse uyarı hiç çıkmaz ve kimse fark etmez
            if (!found) throw new InvalidOperationException($"OndaPostcard.WarnWhenMixed: \"{field}\" adında bir kolon ya da özellik yok.");
            if (values.Count < 2) continue;
            string names = string.Join(", ", values.Take(3).Select(x => x.Length == 0 ? "—" : x)) + (values.Count > 3 ? "…" : "");
            return OndaStrings.Format(OndaStrings.Current.PostcardMixedFormat, values.Count, col != null ? PostcardCard.Caption(col) : field, names);
        }
        return null;
    }

    // ---------------- Paylaşma ----------------

    /// <summary>Sorar, izin alır ve resmi panoya ya da dosyaya yazar. Resim bir yere gittiyse true.</summary>
    internal bool Share(PostcardForm owner, IReadOnlyList<object> items, IReadOnlyList<OndaGridColumn> cols, string title, string? mixed, bool toFile)
    {
        var s = OndaStrings.Current;
        if (mixed != null && !Confirm(owner, mixed + "\n\n" + s.PostcardMixedAsk)) return false;
        var e = new OndaPostcardEventArgs(items, cols, title, toFile);
        Copying?.Invoke(this, e);
        if (e.Cancel) { Notify(s.PostcardDenied, false); return false; }

        string? path = null;
        if (toFile && (path = AskPath(owner, FileName(title))) == null) return false;
        using var bmp = new PostcardCard(Read(_grid!, items, cols, title)).Render(ImageScale);
        if (!toFile)
        {
            bool ok = WriteImage(bmp);
            Notify(ok ? s.PostcardCopied : s.PostcardCopyFailed, ok);
            return ok;
        }
        try { bmp.Save(path!, ImageFormat.Png); }
        catch (Exception ex) when (ex is ExternalException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Notify(s.SaveFailed, false);
            return false;
        }
        Notify(OndaStrings.Format(s.PostcardSavedFormat, Path.GetFileName(path)), true);
        return true;
    }

    internal static string FileName(string title)
    {
        var bad = Path.GetInvalidFileNameChars();
        string name = new string(title.Select(c => bad.Contains(c) ? ' ' : c).ToArray()).Trim(' ', '.');
        while (name.Contains("  ")) name = name.Replace("  ", " ");
        if (name.Length > 80) name = name.Substring(0, 80).Trim();
        return (name.Length == 0 ? OndaStrings.Current.PostcardFileName : name) + ".png";
    }

    static bool ToClipboard(Bitmap bmp)
    {
        try { Clipboard.SetImage(bmp); return true; }
        catch (ExternalException) { return false; }
    }

    static string? PickFile(Form owner, string name)
    {
        using var d = new SaveFileDialog { Filter = OndaStrings.Current.PostcardFilter, FileName = name, DefaultExt = "png", AddExtension = true, OverwritePrompt = true };
        return d.ShowDialog(owner) == DialogResult.OK ? d.FileName : null;
    }

    /// <summary>Tablodan ayrılır.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing) Grid = null;
        base.Dispose(disposing);
    }
}
