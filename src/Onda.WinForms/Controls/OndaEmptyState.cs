using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Onda;

/// <summary>
/// Tasarlanmış boş durum: halelenmiş büyük ikon, başlık, açıklama ve isteğe bağlı birincil/ikincil düğme.
/// Alanın ortasında durur, dar alanda metin sarar, alçak alanda ikon küçülür. Grid'in boş hali gibi her yerde kullanılabilir.
/// </summary>
[ToolboxItem(true), DefaultEvent("PrimaryClick")]
[System.Drawing.ToolboxBitmap(typeof(OndaEmptyState))]
public class OndaEmptyState : OndaControl
{
    string _icon = "", _desc = "", _primary = "", _secondary = "";
    string? _title;
    bool _border;
    readonly OndaButton _btn1 = new() { Kind = OndaButtonKind.Primary, Visible = false };
    readonly OndaButton _btn2 = new() { Kind = OndaButtonKind.Secondary, Visible = false };

    // Yerleşim sonucu (OnLayout'ta hesaplanır)
    internal Rectangle IconRect { get; private set; }
    internal Rectangle TitleRect { get; private set; }
    internal Rectangle DescRect { get; private set; }
    internal Rectangle ButtonsRect { get; private set; }
    internal int ContentHeight { get; private set; }

    /// <summary>Birincil düğmeye tıklanınca.</summary>
    public event EventHandler? PrimaryClick;

    /// <summary>İkincil düğmeye tıklanınca.</summary>
    public event EventHandler? SecondaryClick;

    /// <summary>Boş durumu oluşturur.</summary>
    public OndaEmptyState()
    {
        TabStop = false;
        Size = new Size(Dpi(360), Dpi(260));
        AccessibleRole = AccessibleRole.StaticText;
        _btn1.Click += (_, _) => PrimaryClick?.Invoke(this, EventArgs.Empty);
        _btn2.Click += (_, _) => SecondaryClick?.Invoke(this, EventArgs.Empty);
        Controls.Add(_btn1);
        Controls.Add(_btn2);
        UpdateAccessibleName();
    }

    /// <summary>Büyük ikon glifi (Segoe Fluent Icons). Boşsa ikon çizilmez.</summary>
    [Category("Onda"), DefaultValue("")]
    public string Icon { get => _icon; set { _icon = value ?? ""; Relayout(); } }

    /// <summary>Başlık.</summary>
    [Category("Onda"), DefaultValue("Henüz kayıt yok")]
    public string Title { get => _title ?? OndaStrings.Current.EmptyStateTitle; set { _title = value ?? ""; UpdateAccessibleName(); Relayout(); } }

    /// <summary>Açıklama (sarar).</summary>
    [Category("Onda"), DefaultValue("")]
    public string Description { get => _desc; set { _desc = value ?? ""; UpdateAccessibleName(); Relayout(); } }

    /// <summary>Birincil düğmenin metni; boşsa düğme gizli.</summary>
    [Category("Onda"), DefaultValue("")]
    public string PrimaryText { get => _primary; set { _primary = value ?? ""; _btn1.Text = _primary; Relayout(); } }

    /// <summary>İkincil düğmenin metni; boşsa düğme gizli.</summary>
    [Category("Onda"), DefaultValue("")]
    public string SecondaryText { get => _secondary; set { _secondary = value ?? ""; _btn2.Text = _secondary; Relayout(); } }

    /// <summary>Birincil düğmenin ikonu (isteğe bağlı).</summary>
    [Category("Onda"), DefaultValue("")]
    public string PrimaryIcon { get => _btn1.Icon; set { _btn1.Icon = value; Relayout(); } }

    /// <summary>Çevresine kesikli çerçeve çizer (bırakma alanı gibi).</summary>
    [Category("Onda"), DefaultValue(false)]
    public bool ShowBorder { get => _border; set { _border = value; Invalidate(); } }

    // Ad, AccessibleName'e yazılmaz (tasarımcı onu koda yazardı ve dil değişince eski metin kalırdı);
    // ekran okuyucuya erişilebilirlik nesnesi üzerinden verilir. Kullanıcı AccessibleName verirse o kullanılır.
    string ComputedAccessibleName => _desc.Length == 0 ? Title : Title + ". " + _desc;

    void UpdateAccessibleName() => A11yNotify(AccessibleEvents.NameChange);

    /// <inheritdoc />
    protected override AccessibleObject CreateAccessibilityInstance() => new EmptyStateAccessible(this);

    sealed class EmptyStateAccessible : ControlAccessibleObject
    {
        readonly OndaEmptyState _owner;
        public EmptyStateAccessible(OndaEmptyState owner) : base(owner) => _owner = owner;
        public override string? Name { get => _owner.AccessibleName ?? _owner.ComputedAccessibleName; set => _owner.AccessibleName = value; }
        public override AccessibleRole Role => _owner.AccessibleRole == AccessibleRole.Default ? AccessibleRole.StaticText : _owner.AccessibleRole;
    }

    // ---------------- Yerleşim ----------------

    const TextFormatFlags WrapFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak
                                      | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

    void Relayout()
    {
        PerformLayout();
        Invalidate();
    }

    bool Compact => Height < Dpi(230);

    /// <summary>Üstten alta yığın yüksekliklerini hesaplar ve dikeyde ortalar.</summary>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        bool has1 = _primary.Length > 0, has2 = _secondary.Length > 0;   // Visible, üst gizliyken hep false döner
        _btn1.Visible = has1;
        _btn2.Visible = has2;
        _btn1.Width = Math.Max(Dpi(96), Gfx.Measure(_primary, _btn1.Font).Width + Dpi(48) + (_btn1.Icon.Length > 0 ? Dpi(22) : 0));
        _btn2.Width = Math.Max(Dpi(96), Gfx.Measure(_secondary, _btn2.Font).Width + Dpi(48));

        int pad = Dpi(24);
        int maxW = Math.Max(Dpi(80), Math.Min(Width - pad * 2, Dpi(380)));
        int iconD = _icon.Length == 0 ? 0 : Compact ? Dpi(52) : Dpi(76);
        int titleH = 0, descH = 0, btnH = 0;
        if (Title.Length > 0)
            titleH = TextRenderer.MeasureText(Title, OndaTheme.FontTitle, new Size(maxW, 10000), WrapFlags).Height;
        if (_desc.Length > 0)
            descH = TextRenderer.MeasureText(_desc, Font, new Size(maxW, 10000), WrapFlags).Height;
        bool hasBtn = has1 || has2;
        if (hasBtn) btnH = Math.Max(has1 ? _btn1.Height : 0, has2 ? _btn2.Height : 0);

        int gapIcon = iconD > 0 && (titleH > 0 || descH > 0 || hasBtn) ? (Compact ? Dpi(12) : Dpi(20)) : 0;
        int gapDesc = titleH > 0 && descH > 0 ? Dpi(6) : 0;
        int gapBtn = hasBtn && (titleH > 0 || descH > 0) ? (Compact ? Dpi(14) : Dpi(24)) : 0;
        int total = iconD + gapIcon + titleH + gapDesc + descH + gapBtn + btnH;
        // Sığmıyorsa önce ikon, sonra açıklama bırakılır: düğme hiçbir zaman kesilmez
        int room = Height - Dpi(8);
        if (total > room && iconD > 0) { total -= iconD + gapIcon; iconD = 0; gapIcon = 0; }
        if (total > room && descH > 0) { total -= descH + gapDesc; descH = 0; gapDesc = 0; }
        ContentHeight = total;

        int y = Math.Max(0, (Height - total) / 2);
        // optik denge: içerik tam ortadan biraz yukarıda durur
        if (total < Height - Dpi(40)) y = Math.Max(0, y - Dpi(6));
        IconRect = iconD > 0 ? new Rectangle((Width - iconD) / 2, y, iconD, iconD) : Rectangle.Empty;
        y += iconD + gapIcon;
        TitleRect = titleH > 0 ? new Rectangle((Width - maxW) / 2, y, maxW, titleH) : Rectangle.Empty;
        y += titleH + gapDesc;
        DescRect = descH > 0 ? new Rectangle((Width - maxW) / 2, y, maxW, descH) : Rectangle.Empty;
        y += descH + gapBtn;
        ButtonsRect = Rectangle.Empty;
        if (hasBtn)
        {
            int gap = Dpi(10);
            int w = (has1 ? _btn1.Width : 0) + (has2 ? _btn2.Width : 0) + (has1 && has2 ? gap : 0);
            int x = (Width - w) / 2;
            // ikincil solda, birincil sağda (web kalıbı: asıl eylem sağda)
            if (has2) { _btn2.Location = new Point(x, y); x += _btn2.Width + gap; }
            if (has1) _btn1.Location = new Point(x, y);
            ButtonsRect = new Rectangle((Width - w) / 2, y, w, btnH);
        }
    }

    // ---------------- Çizim ----------------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Smooth();
        var c = C;

        if (_border)
        {
            using var path = Gfx.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), Dpi((float)OndaTheme.Radius) + Dpi(2f));
            using var pen = new Pen(ColorX.Alpha(c.BorderStrong, OndaTheme.Mode == OndaThemeMode.Dark ? 150 : 170), 1.25f) { DashStyle = DashStyle.Dash, DashPattern = new[] { 4f, 4f } };
            g.DrawPath(pen, path);
        }

        if (!IconRect.IsEmpty)
        {
            var r = (RectangleF)IconRect;
            bool dark = OndaTheme.Mode == OndaThemeMode.Dark;
            // dış hale + iç daire: iki katmanlı yumuşak vurgu
            using (var b = new SolidBrush(ColorX.Alpha(c.Primary, dark ? 16 : 14))) g.FillEllipse(b, r);
            var inner = RectangleF.Inflate(r, -r.Width * 0.14f, -r.Height * 0.14f);
            using (var b = new SolidBrush(ColorX.Alpha(c.Primary, dark ? 34 : 26))) g.FillEllipse(b, inner);
            using (var p = new Pen(ColorX.Alpha(c.Primary, dark ? 70 : 50), 1f)) g.DrawEllipse(p, inner.X, inner.Y, inner.Width - 1, inner.Height - 1);
            var f = PrimitiveFonts.Get(OndaTheme.IconFamily, r.Width * 0.36f);
            Gfx.Text(g, _icon, f, IconRect, dark ? ColorX.Shade(c.Primary, 0.2f) : c.Primary, Gfx.Center);
        }

        if (!TitleRect.IsEmpty)
            Gfx.Text(g, Title,OndaTheme.FontTitle, TitleRect, c.Text, WrapFlags);
        if (!DescRect.IsEmpty)
            Gfx.Text(g, _desc, Font, DescRect, c.TextMuted, WrapFlags);
    }
}
