using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>Avatar biçimi.</summary>
public enum OndaAvatarShape
{
    /// <summary>Yuvarlak.</summary>
    Circle,
    /// <summary>Yuvarlatılmış kare.</summary>
    Rounded,
}

/// <summary>Kişinin çevrimiçi durumu (avatarın köşesindeki nokta).</summary>
public enum OndaPresence
{
    /// <summary>Nokta yok.</summary>
    None,
    /// <summary>Çevrimiçi (yeşil).</summary>
    Online,
    /// <summary>Meşgul (kırmızı).</summary>
    Busy,
    /// <summary>Uzakta (sarı).</summary>
    Away,
    /// <summary>Çevrimdışı (gri).</summary>
    Offline,
}

/// <summary>Avatar grubundaki bir kişi.</summary>
public sealed class OndaAvatarItem
{
    /// <summary>Kişiyi oluşturur.</summary>
    public OndaAvatarItem(string? name, Image? image = null, OndaPresence presence = OndaPresence.None)
    {
        Name = name ?? "";
        Image = image;
        Presence = presence;
    }

    /// <summary>Ad soyad (baş harfler ve renk buradan gelir).</summary>
    public string Name { get; }

    /// <summary>İsteğe bağlı fotoğraf; yoksa baş harfler çizilir.</summary>
    public Image? Image { get; }

    /// <summary>Durum noktası.</summary>
    public OndaPresence Presence { get; }
}

/// <summary>Avatar ve grup için ortak çizim ve renk mantığı.</summary>
internal static class AvatarPainter
{
    // Doygunluğu düşük, açık ve koyu temada okunan 8 renk
    static readonly Color[] Palette =
    {
        Color.FromArgb(99, 102, 241),  // çivit
        Color.FromArgb(20, 160, 150),  // deniz yeşili
        Color.FromArgb(217, 119, 6),   // kehribar
        Color.FromArgb(219, 60, 110),  // gül
        Color.FromArgb(139, 92, 246),  // mor
        Color.FromArgb(14, 145, 205),  // gök mavisi
        Color.FromArgb(22, 163, 106),  // zümrüt
        Color.FromArgb(234, 100, 40),  // turuncu
    };

    /// <summary>Addan kararlı palet sırası (FNV-1a; string.GetHashCode süreçten sürece değişir).</summary>
    internal static int PaletteIndex(string? name)
    {
        var s = (name ?? "").Trim().ToLowerInvariant();
        if (s.Length == 0) return -1;
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return (int)(h % (uint)Palette.Length);
    }

    /// <summary>Baş harfler (Türkçe büyük harf): "ilker şahin" → "İŞ".</summary>
    internal static string InitialsOf(string? name) => OndaFormat.Initials(name);

    internal static (Color Fill, Color Text) Colors(string? name)
    {
        var c = OndaTheme.Colors;
        int i = PaletteIndex(name);
        bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
        if (i < 0) return (ColorX.Blend(c.Surface, c.TextMuted, dark ? 0.30f : 0.20f), c.TextMuted);
        var col = Palette[i];
        var fill = ColorX.Blend(c.Surface, col, dark ? 0.30f : 0.22f);
        var text = dark ? ColorX.Shade(col, 0.35f) : ColorX.Shade(col, -0.18f);
        return (fill, text);
    }

    internal static Color PresenceColor(OndaPresence p)
    {
        var c = OndaTheme.Colors;
        return p switch
        {
            OndaPresence.Online => c.Success,
            OndaPresence.Busy => c.Danger,
            OndaPresence.Away => c.Warning,
            OndaPresence.Offline => ColorX.Blend(c.TextMuted, c.Surface, 0.15f),
            _ => Color.Transparent,
        };
    }

    internal static string PresenceText(OndaPresence p) => p switch
    {
        OndaPresence.Online => OndaStrings.Current.AvatarPresenceOnline,
        OndaPresence.Busy => OndaStrings.Current.AvatarPresenceBusy,
        OndaPresence.Away => OndaStrings.Current.AvatarPresenceAway,
        OndaPresence.Offline => OndaStrings.Current.AvatarPresenceOffline,
        _ => "",
    };

    internal static GraphicsPath ShapePath(RectangleF r, OndaAvatarShape shape)
    {
        if (shape == OndaAvatarShape.Circle)
        {
            var p = new GraphicsPath();
            p.AddEllipse(r);
            return p;
        }
        return Gfx.Round(r, r.Width * 0.28f);
    }

    /// <summary>Avatarı (fotoğraf ya da baş harfler) <paramref name="r"/> içine çizer.</summary>
    internal static void Draw(Graphics g, RectangleF r, string? name, Image? image, OndaAvatarShape shape)
    {
        using var path = ShapePath(r, shape);
        if (image != null && image.Width > 0 && image.Height > 0)
        {
            var st = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // ortadan kırparak kapla
            float scale = Math.Max(r.Width / image.Width, r.Height / image.Height);
            float sw = r.Width / scale, sh = r.Height / scale;
            var src = new RectangleF((image.Width - sw) / 2f, (image.Height - sh) / 2f, sw, sh);
            g.DrawImage(image, r, src, GraphicsUnit.Pixel);
            g.Restore(st);
            using var edge = new Pen(Color.FromArgb(24, 0, 0, 0), 1f);
            g.DrawPath(edge, path);
            return;
        }
        var (fill, text) = Colors(name);
        using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        var font = PrimitiveFonts.Get("Segoe UI Semibold", r.Width * 0.38f);
        Gfx.Text(g, InitialsOf(name), font, Rectangle.Round(r), text, Gfx.Center);
    }

    /// <summary>Durum noktasının dış (halka dahil) çapı.</summary>
    internal static float PresenceOuter(float avatarSize) => Math.Max(avatarSize * 0.30f, 9f);

    /// <summary>Durum noktası: sağ altta, çevresinde zemin renginde halka.</summary>
    internal static void DrawPresence(Graphics g, RectangleF r, OndaAvatarShape shape, OndaPresence presence, Color ring, float ringW)
    {
        if (presence == OndaPresence.None) return;
        float outer = PresenceOuter(r.Width);
        float cx, cy;
        if (shape == OndaAvatarShape.Circle)
        {
            float rad = r.Width / 2f;
            cx = r.X + rad + rad * 0.707f - outer * 0.04f;
            cy = r.Y + rad + rad * 0.707f - outer * 0.04f;
        }
        else
        {
            cx = r.Right - outer / 2f;
            cy = r.Bottom - outer / 2f;
        }
        var o = new RectangleF(cx - outer / 2f, cy - outer / 2f, outer, outer);
        using (var b = new SolidBrush(ring)) g.FillEllipse(b, o);
        var inner = RectangleF.Inflate(o, -ringW, -ringW);
        using (var b = new SolidBrush(PresenceColor(presence))) g.FillEllipse(b, inner);
    }
}

/// <summary>Piksel boyutlu yazı tiplerini önbellekte tutar (boyut değiştikçe sızıntı olmaz).</summary>
internal static class PrimitiveFonts
{
    static readonly Dictionary<(string, int), Font> Cache = new();

    internal static Font Get(string family, float px)
    {
        var key = (family, (int)Math.Round(px * 2));
        lock (Cache)
        {
            if (!Cache.TryGetValue(key, out var f))
                Cache[key] = f = new Font(family, Math.Max(6f, key.Item2 / 2f), FontStyle.Regular, GraphicsUnit.Pixel);
            return f;
        }
    }
}

/// <summary>
/// Kişi avatarı: baş harfler (Türkçe büyük harf), addan kararlı renk, isteğe bağlı fotoğraf ve durum noktası.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaAvatar))]
public class OndaAvatar : OndaControl
{
    string _fullName = "";
    Image? _image;
    int _avatarSize = 40;
    OndaAvatarShape _shape = OndaAvatarShape.Circle;
    OndaPresence _presence = OndaPresence.None;
    Color _ring = Color.Empty;

    /// <summary>Avatarı oluşturur.</summary>
    public OndaAvatar()
    {
        TabStop = false;
        Size = new Size(Dpi(_avatarSize), Dpi(_avatarSize));
        AccessibleRole = AccessibleRole.Graphic;
    }

    /// <summary>Ad soyad: baş harfler ve renk buradan gelir.</summary>
    [Category("Onda"), DefaultValue("")]
    public string FullName
    {
        get => _fullName;
        set { _fullName = value ?? ""; UpdateAccessibleName(); Invalidate(); }
    }

    /// <summary>Fotoğraf; boşsa baş harfler çizilir.</summary>
    [Category("Onda"), DefaultValue(null)]
    public Image? Image
    {
        get => _image;
        set { _image = value; Invalidate(); }
    }

    /// <summary>Çap (mantıksal piksel, 96 DPI). Kontrol boyutu buna göre ayarlanır.</summary>
    [Category("Onda"), DefaultValue(40)]
    public int AvatarSize
    {
        get => _avatarSize;
        set
        {
            _avatarSize = MathX.Clamp(value, 16, 256);
            Size = new Size(Dpi(_avatarSize), Dpi(_avatarSize));
            Invalidate();
        }
    }

    /// <summary>Yuvarlak ya da yuvarlatılmış kare.</summary>
    [Category("Onda"), DefaultValue(OndaAvatarShape.Circle)]
    public OndaAvatarShape Shape
    {
        get => _shape;
        set { _shape = value; Invalidate(); }
    }

    /// <summary>Sağ alttaki durum noktası.</summary>
    [Category("Onda"), DefaultValue(OndaPresence.None)]
    public OndaPresence Presence
    {
        get => _presence;
        set { _presence = value; UpdateAccessibleName(); Invalidate(); }
    }

    /// <summary>Durum noktasının çevresindeki halkanın rengi (boşsa kart yüzeyi). Zemin farklıysa onunla eşleyin.</summary>
    [Category("Onda")]
    public Color RingColor
    {
        get => _ring;
        set { _ring = value; Invalidate(); }
    }
    bool ShouldSerializeRingColor() => !_ring.IsEmpty;
    void ResetRingColor() => _ring = Color.Empty;

    /// <summary>Baş harfler (test ve dışarıdan kullanım için).</summary>
    public static string InitialsOf(string? name) => AvatarPainter.InitialsOf(name);

    void UpdateAccessibleName()
    {
        var p = AvatarPainter.PresenceText(_presence);
        AccessibleName = _fullName.Length == 0 ? p : p.Length == 0 ? _fullName : _fullName + ", " + p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        int d = Math.Min(Width, Height);
        if (d < 4) return;
        var r = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);
        AvatarPainter.Draw(g, r, _fullName, _image, _shape);
        var ring = _ring.IsEmpty ? C.Surface : _ring;
        AvatarPainter.DrawPresence(g, r, _shape, _presence, ring, Math.Max(Dpi(2f), d * 0.04f));
    }
}

/// <summary>
/// Üst üste binen avatarlar: sığmayan kişiler "+3" yuvarlağında toplanır. Üzerine gelince kişi öne çıkar, adı ipucunda görünür.
/// </summary>
[ToolboxItem(true)]
[System.Drawing.ToolboxBitmap(typeof(OndaAvatarGroup))]
public class OndaAvatarGroup : OndaControl
{
    IReadOnlyList<OndaAvatarItem> _items = Array.Empty<OndaAvatarItem>();
    int _size = 32, _max = 4, _extra;
    float _overlap = 0.28f;
    OndaAvatarShape _shape = OndaAvatarShape.Circle;
    Color _ring = Color.Empty;
    string? _more;
    int _hot = -1;

    /// <summary>Grubu oluşturur.</summary>
    public OndaAvatarGroup()
    {
        TabStop = false;
        AccessibleRole = AccessibleRole.Grouping;
        FitSize();
    }

    /// <summary>Gruptaki kişiler.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<OndaAvatarItem> Items
    {
        get => _items;
        set { _items = value ?? Array.Empty<OndaAvatarItem>(); _hot = -1; Changed(); }
    }

    /// <summary>Yalnız adlardan kişi listesi kurar.</summary>
    [Category("Onda"), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string[] Names
    {
        get => _items.Select(i => i.Name).ToArray();
        set => Items = (value ?? Array.Empty<string>()).Select(n => new OndaAvatarItem(n)).ToArray();
    }

    bool ShouldSerializeNames() => _items.Count > 0;   // boş liste koda yazılmasın
    void ResetNames() => Items = Array.Empty<OndaAvatarItem>();

    /// <summary>Listede olmayan ama sayılacak ek kişi sayısı (ör. toplam 12 kişi, 4'ü listede).</summary>
    [Category("Onda"), DefaultValue(0)]
    public int ExtraCount
    {
        get => _extra;
        set { _extra = Math.Max(0, value); Changed(); }
    }

    /// <summary>Çap (mantıksal piksel).</summary>
    [Category("Onda"), DefaultValue(32)]
    public int AvatarSize
    {
        get => _size;
        set { _size = MathX.Clamp(value, 16, 128); Changed(); }
    }

    /// <summary>En çok kaç avatar çizilsin; fazlası "+N" olur.</summary>
    [Category("Onda"), DefaultValue(4)]
    public int MaxVisible
    {
        get => _max;
        set { _max = MathX.Clamp(value, 1, 20); Changed(); }
    }

    /// <summary>Binme oranı (0 = yan yana, 0.5 = yarısı üst üste).</summary>
    [Category("Onda"), DefaultValue(0.28f)]
    public float Overlap
    {
        get => _overlap;
        set { _overlap = MathX.Clamp(value, 0f, 0.6f); Changed(); }
    }

    /// <summary>Avatar biçimi.</summary>
    [Category("Onda"), DefaultValue(OndaAvatarShape.Circle)]
    public OndaAvatarShape Shape
    {
        get => _shape;
        set { _shape = value; Invalidate(); }
    }

    /// <summary>Avatarları ayıran halkanın rengi (boşsa kart yüzeyi).</summary>
    [Category("Onda")]
    public Color RingColor
    {
        get => _ring;
        set { _ring = value; Invalidate(); }
    }
    bool ShouldSerializeRingColor() => !_ring.IsEmpty;
    void ResetRingColor() => _ring = Color.Empty;

    /// <summary>"+N" yuvarlağının ipucu; {0} yerine kalan kişi sayısı gelir.</summary>
    [Category("Onda"), DefaultValue("{0} kişi daha")]
    public string MoreText
    {
        get => _more ?? OndaStrings.Current.AvatarGroupMoreFormat;
        set => _more = value;
    }

    // ---------------- Yerleşim (saf mantık) ----------------

    /// <summary>Kaç avatar çizilir, kaç kişi "+N"de toplanır.</summary>
    internal static (int Visible, int Overflow) Split(int count, int extra, int max)
    {
        int total = count + Math.Max(0, extra);
        int visible = Math.Min(count, Math.Max(1, max));
        return (visible, total - visible);
    }

    /// <summary>Avatar başına yatay adım (çap eksi binme payı).</summary>
    internal static float Step(float size, float overlap) => Math.Max(1f, size * (1f - overlap));

    /// <summary>Toplam genişlik: (n-1) adım + bir çap.</summary>
    internal static int TotalWidth(int slots, float size, float overlap)
        => slots <= 0 ? 0 : (int)Math.Ceiling((slots - 1) * Step(size, overlap) + size);

    int Lift => Dpi(3);

    void Changed()
    {
        FitSize();
        UpdateAccessibleName();
        Invalidate();
    }

    int Slots
    {
        get
        {
            var (v, o) = Split(_items.Count, _extra, _max);
            return v + (o > 0 ? 1 : 0);
        }
    }

    void FitSize()
    {
        int d = Dpi(_size);
        Size = new Size(Math.Max(d, TotalWidth(Slots, d, _overlap)), d + Lift);
    }

    /// <summary>i'inci yuvarlağın (avatar ya da +N) dikdörtgeni; üstteki boşluk hover yükselmesi içindir.</summary>
    RectangleF SlotRect(int i)
    {
        int d = Dpi(_size);
        return new RectangleF(i * Step(d, _overlap), Lift, d, d);
    }

    int HitTest(Point p)
    {
        for (int i = Slots - 1; i >= 0; i--)
        {
            var r = SlotRect(i);
            if (i == _hot) r.Y -= Lift;
            using var path = AvatarPainter.ShapePath(r, _shape);
            if (path.IsVisible(p)) return i;
        }
        return -1;
    }

    void UpdateAccessibleName()
    {
        var (v, o) = Split(_items.Count, _extra, _max);
        var names = _items.Select(i => i.Name).Where(n => n.Length > 0).ToArray();
        AccessibleName = string.Join(", ", names) + (o > 0 ? " +" + o : "");
    }

    // ---------------- Fare ----------------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h == _hot) return;
        _hot = h;
        Invalidate();
        if (h < 0) { OndaTooltip.Hide(); return; }
        var (v, o) = Split(_items.Count, _extra, _max);
        var r = Rectangle.Round(SlotRect(h));
        string text = h < v ? _items[h].Name : string.Format(MoreText, o);
        string? title = h < v && _items[h].Presence != OndaPresence.None ? AvatarPainter.PresenceText(_items[h].Presence) : null;
        if (h < v && text.Length == 0) return;
        OndaTooltip.Show(this, r, text, title);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_hot >= 0) { _hot = -1; Invalidate(); }
        OndaTooltip.Hide();
        base.OnMouseLeave(e);
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var (v, o) = Split(_items.Count, _extra, _max);
        int slots = v + (o > 0 ? 1 : 0);
        var ring = _ring.IsEmpty ? C.Surface : _ring;
        float ringW = Math.Max(Dpi(2f), Dpi(_size) * 0.06f);

        // soldan sağa; üzerine gelinen en üstte çizilir
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < slots; i++)
            {
                if ((pass == 1) != (i == _hot)) continue;
                var r = SlotRect(i);
                if (i == _hot) r.Y -= Lift;
                using (var path = AvatarPainter.ShapePath(r, _shape))
                using (var b = new SolidBrush(ring))
                    g.FillPath(b, path);
                var inner = RectangleF.Inflate(r, -ringW, -ringW);
                if (i < v)
                {
                    AvatarPainter.Draw(g, inner, _items[i].Name, _items[i].Image, _shape);
                    AvatarPainter.DrawPresence(g, inner, _shape, _items[i].Presence, ring, Math.Max(Dpi(2f), inner.Width * 0.04f));
                }
                else
                {
                    using (var path = AvatarPainter.ShapePath(inner, _shape))
                    using (var b = new SolidBrush(ColorX.Blend(C.SurfaceAlt, C.Border, 0.5f)))
                        g.FillPath(b, path);
                    string t = "+" + (o > 99 ? "99" : o.ToString());
                    var font = PrimitiveFonts.Get("Segoe UI Semibold", inner.Width * (t.Length > 2 ? 0.30f : 0.36f));
                    Gfx.Text(g, t, font, Rectangle.Round(inner), C.TextMuted, Gfx.Center);
                }
            }
    }
}
