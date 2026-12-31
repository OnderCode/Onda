using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Onda;

/// <summary>Resme girecek her şey: tablodan okunur, sonra tabloya bakılmaz.</summary>
internal sealed class PostcardData
{
    public string Title = "", Subtitle = "", Past = "", Footer = "";
    /// <summary>Yalnız önizlemede, başlık boşken onun yerinde görünen yazı.</summary>
    public string TitleHint = "";
    public Image? Logo;
    public bool Rtl;
    public readonly List<OndaGridColumn> Columns = new();
    /// <summary>Satır başına hücreler, <see cref="Columns"/> sırasıyla.</summary>
    public readonly List<PostcardCell[]> Rows = new();
    /// <summary>Kolon toplamları; toplamı olmayan kolonda null.</summary>
    public string?[] Totals = Array.Empty<string?>();
    public string TotalLabel = "", More = "";
}

/// <summary>Bir hücrenin yazısı ve rengi (rozetse rozet rengi).</summary>
internal readonly record struct PostcardCell(string Text, Color? Color = null);

/// <summary>
/// Paylaşılan resmin yerleşimi ve çizimi. Ölçüler ekrandan bağımsızdır: kolonlar sığarsa tablo, sığmazsa kayıtlar alt alta.
/// </summary>
internal sealed class PostcardCard
{
    /// <summary>Tablonun en geniş hâli. Telefonda tam ekran açılınca yazı okunur kalsın diye bundan genişe çıkılmaz.</summary>
    internal const float MaxWidth = 560;
    const float MinWidth = 380, StackWidth = 440, Pad = 22, Gap = 18, MaxCol = 240, MinText = 104;
    /// <summary>Resmin en uzun kenarı (piksel); uzun listede ölçek buna göre küçülür.</summary>
    const float MaxPixels = 16000;

    readonly List<Action<Graphics>> _ops = new();
    readonly OndaPalette _c = OndaTheme.LightColors;
    readonly PostcardData _d;
    readonly PostcardInk _ink;

    /// <summary>Mantıksal boyut.</summary>
    public SizeF Size { get; private set; }
    /// <summary>Kayıtlar tablo olarak mı duruyor (yoksa alt alta mı).</summary>
    public bool IsTable { get; private set; }
    /// <summary>Başlığın yeri.</summary>
    public RectangleF TitleBounds { get; private set; }
    /// <summary>Tıklanınca kolonu resimden çıkaran yerler.</summary>
    public readonly List<(RectangleF Bounds, OndaGridColumn Column)> Hits = new();

    public PostcardCard(PostcardData data)
    {
        _d = data;
        _ink = PostcardInk.Get();
        var widths = data.Rows.Count == 1 ? null : TableWidths();
        IsTable = widths != null;
        float w = widths != null ? MathX.Clamp(widths.Sum() + Gap * (widths.Length - 1) + Pad * 2, MinWidth, MaxWidth) : StackWidth;
        Size = new SizeF(w, 0);
        float y = Header(4 + Pad);
        if (widths != null) y = Table(y, widths);
        else if (data.Rows.Count == 1) y = Single(y);
        else y = Stack(y);
        if (widths == null) y = StackTotals(More(y));
        if (data.Footer.Length > 0)
        {
            float h = Math.Min(_ink.Height(data.Footer, _ink.Small, w - Pad * 2, data.Rtl), _ink.Line(_ink.Small) * 3);
            Text(data.Footer, _ink.Small, _c.TextMuted, new RectangleF(Pad, y + 14, w - Pad * 2, h), StringAlignment.Center, wrap: true);
            y += 14 + h;
        }
        Size = new SizeF(w, (float)Math.Ceiling(y + Pad));
    }

    // ---------------- Parçalar ----------------

    float Header(float y)
    {
        float x = Pad, w = Size.Width - Pad * 2;
        if (_d.Logo is { } logo)
        {
            float k = Math.Min(1f, Math.Min(130f / logo.Width, 40f / logo.Height));
            var r = new RectangleF(x, y, logo.Width * k, logo.Height * k);
            var at = Flip(r);
            _ops.Add(g => g.DrawImage(logo, at));
            x += r.Width + 14; w -= r.Width + 14;
        }
        float top = y;
        bool hint = _d.Title.Length == 0;
        string title = hint ? _d.TitleHint : _d.Title;
        if (title.Length > 0)
        {
            float h = Math.Min(_ink.Height(title, _ink.Title, w, _d.Rtl), _ink.Line(_ink.Title) * 3);
            TitleBounds = Flip(new RectangleF(x, y, w, h));
            Text(title, _ink.Title, hint ? _c.TextMuted : _c.Text, new RectangleF(x, y, w, h), StringAlignment.Near, wrap: true);
            y += h + 2;
        }
        Text(_d.Subtitle, _ink.Small, _c.TextMuted, new RectangleF(x, y, w, _ink.Line(_ink.Small)), StringAlignment.Near);
        y += _ink.Line(_ink.Small);
        if (_d.Logo != null) y = Math.Max(y, top + 40);
        if (_d.Past.Length > 0)
        {
            y += 10;
            var r = new RectangleF(Pad, y, Size.Width - Pad * 2, 30);
            Fill(ColorX.Alpha(_c.Warning, 30), r, 6);
            Text(_d.Past, _ink.SmallBold, ColorX.Shade(_c.Warning, -0.25f), new RectangleF(r.X + 10, r.Y, r.Width - 20, r.Height), StringAlignment.Near);
            y += 30;
        }
        return y + 14;
    }

    // Kolon genişlikleri; tablo sığmıyorsa null.
    float[]? TableWidths()
    {
        int n = _d.Columns.Count;
        float room = MaxWidth - Pad * 2 - Gap * (n - 1);
        var full = new float[n];
        var least = new float[n];
        for (int i = 0; i < n; i++)
        {
            var col = _d.Columns[i];
            float w = _ink.Width(Caption(col), _ink.SmallBold);
            foreach (var row in _d.Rows) w = Math.Max(w, CellWidth(col, row[i]));
            if (_d.Totals[i] is { } t) w = Math.Max(w, _ink.Width(t, _ink.Bold));
            w = (float)Math.Ceiling(w) + 1;
            full[i] = Wraps(col) ? Math.Min(w, MaxCol) : w;
            least[i] = Wraps(col) ? Math.Min(full[i], MinText) : w;
        }
        // toplam yazısı, toplamı olmayan baştaki kolonların altına sığmalı
        int lead = Array.FindIndex(_d.Totals, t => t != null);
        if (lead > 0)
        {
            float need = _ink.Width(_d.TotalLabel, _ink.Bold) + 2, have = full.Take(lead).Sum() + Gap * (lead - 1);
            if (have < need) { full[0] += need - have; least[0] = Math.Max(least[0], full[0]); }
        }
        if (least.Sum() > room) return null;
        float over = full.Sum() - room;
        if (over > 0)
        {
            float give = full.Sum() - least.Sum();
            for (int i = 0; i < n; i++) full[i] -= over * (full[i] - least[i]) / give;
        }
        else
        {
            float spare = Math.Min(room, MinWidth - Pad * 2 - Gap * (n - 1)) - full.Sum(); // dar tablo, resmin en küçük genişliğine yayılır
            int wide = Math.Max(0, _d.Columns.FindIndex(Wraps));
            if (spare > 0) full[wide] += spare;
        }
        return full;
    }

    float Table(float y, float[] widths)
    {
        int n = widths.Length;
        var xs = new float[n];
        float x = Pad;
        for (int i = 0; i < n; i++) { xs[i] = x; x += widths[i] + Gap; }

        const float headH = 34;
        Fill(_c.SurfaceAlt, new RectangleF(Pad - 10, y, Size.Width - Pad * 2 + 20, headH), 6);
        for (int i = 0; i < n; i++)
        {
            var col = _d.Columns[i];
            var r = new RectangleF(xs[i], y, widths[i], headH);
            Text(Caption(col), _ink.SmallBold, _c.TextMuted, r, Align(col));
            Hits.Add((Flip(new RectangleF(r.X - Gap / 2, y, r.Width + Gap, headH)), col));
        }
        y += headH;

        for (int ri = 0; ri < _d.Rows.Count; ri++)
        {
            var row = _d.Rows[ri];
            float line = _ink.Line(_ink.Body), h = line;
            for (int i = 0; i < n; i++)
                if (Wraps(_d.Columns[i])) h = Math.Max(h, Math.Min(_ink.Height(row[i].Text, _ink.Body, widths[i], _d.Rtl), line * 2));
            h += 16;
            for (int i = 0; i < n; i++) Cell(_d.Columns[i], row[i], new RectangleF(xs[i], y + 8, widths[i], Wraps(_d.Columns[i]) ? h - 16 : line), Align(_d.Columns[i]));
            y += h;
            if (ri < _d.Rows.Count - 1) Line(y, _c.Border);
        }

        y = More(y);
        int lead = Array.FindIndex(_d.Totals, t => t != null);
        if (lead < 0) return y;
        Line(y, _c.BorderStrong);
        if (lead > 0) Text(_d.TotalLabel, _ink.Bold, _c.Text, new RectangleF(Pad, y, xs[lead] - Gap - Pad + 1, 40), StringAlignment.Near);
        for (int i = 0; i < n; i++)
            if (_d.Totals[i] is { } t) Text(t, _ink.Bold, _c.Text, new RectangleF(xs[i], y, widths[i], 40), Align(_d.Columns[i]));
        return y + 40;
    }

    // Resme sığmayanların sayısı; toplamdan önce yazılır, çünkü toplam onları da kapsar.
    float More(float y)
    {
        if (_d.More.Length == 0) return y;
        Line(y, _c.Border);
        Text(_d.More, _ink.SmallBold, _c.TextMuted, new RectangleF(Pad, y, Size.Width - Pad * 2, 36), StringAlignment.Near);
        return y + 36;
    }

    // Tek kayıt: solda alan adı, sağda değer.
    float Single(float y)
    {
        float w = Size.Width - Pad * 2, nameW = 0;
        foreach (var col in _d.Columns) nameW = Math.Max(nameW, _ink.Width(Caption(col), _ink.Body) + 1);
        nameW = Math.Min(nameW, w * 0.42f);
        for (int i = 0; i < _d.Columns.Count; i++)
        {
            var col = _d.Columns[i];
            var cell = _d.Rows[0][i];
            float line = _ink.Line(_ink.Body), vw = w - nameW - Gap;
            float h = col.Kind == OndaColumnKind.Badge ? line : Math.Max(line, Math.Min(_ink.Height(cell.Text, _ink.Bold, vw, _d.Rtl), line * 8));
            h += 16;
            Line(y, _c.Border);
            Text(Caption(col), _ink.Body, _c.TextMuted, new RectangleF(Pad, y + 8, nameW, line), StringAlignment.Near);
            Hits.Add((Flip(new RectangleF(Pad - 6, y, nameW + 12, h)), col));
            if (col.Kind == OndaColumnKind.Badge) Cell(col, cell, new RectangleF(Pad + nameW + Gap, y + 8, vw, line), StringAlignment.Far);
            else Text(cell.Text, _ink.Bold, cell.Color ?? _c.Text, new RectangleF(Pad + nameW + Gap, y + 8, vw, h - 16), StringAlignment.Far, wrap: true);
            y += h;
        }
        return y;
    }

    // Kolonlar sığmıyor: her kayıt bir başlık, sağında tutarı, altında "ad: değer" çiftleri.
    float Stack(float y)
    {
        float w = Size.Width - Pad * 2, line = _ink.Line(_ink.Body), small = _ink.Line(_ink.Small);
        int head = _d.Columns.FindIndex(c => c.Kind == OndaColumnKind.Text);
        if (head < 0) head = 0;
        int amount = _d.Columns.FindLastIndex(c => c.Kind == OndaColumnKind.Money && c.ShowTotal);
        if (amount < 0) amount = _d.Columns.FindLastIndex(c => c.Kind == OndaColumnKind.Money);
        if (amount == head) amount = -1;
        var seen = new HashSet<OndaGridColumn>(); // tıklanacak yer: kolonun dolu olduğu ilk kayıt

        for (int ri = 0; ri < _d.Rows.Count; ri++)
        {
            var row = _d.Rows[ri];
            Line(y, _c.Border);
            y += 12;
            float headW = w;
            if (amount >= 0)
            {
                string name = Caption(_d.Columns[amount]);
                float vw = _ink.Width(row[amount].Text, _ink.Bold) + 2, nw = Math.Min(_ink.Width(name, _ink.Small) + 2, w * 0.3f);
                Text(row[amount].Text, _ink.Bold, row[amount].Color ?? _c.Text, new RectangleF(Pad + w - vw, y, vw, line), StringAlignment.Far);
                Text(name, _ink.Small, _c.TextMuted, new RectangleF(Pad + w - vw - 6 - nw, y + 1, nw, line), StringAlignment.Far);
                if (seen.Add(_d.Columns[amount])) Hits.Add((Flip(new RectangleF(Pad + w - vw - 10 - nw, y - 4, vw + nw + 14, line + 8)), _d.Columns[amount]));
                headW -= vw + nw + 6 + Gap;
            }
            float hh = Math.Min(_ink.Height(row[head].Text, _ink.Bold, headW, _d.Rtl), line * 2);
            hh = Math.Max(hh, line);
            Text(row[head].Text, _ink.Bold, _c.Text, new RectangleF(Pad, y, headW, hh), StringAlignment.Near, wrap: true);
            if (seen.Add(_d.Columns[head])) Hits.Add((Flip(new RectangleF(Pad - 6, y - 4, Math.Min(headW, _ink.Width(row[head].Text, _ink.Bold)) + 12, hh + 8)), _d.Columns[head]));
            y += hh + 4;

            float x = 0;
            bool any = false;
            for (int i = 0; i < _d.Columns.Count; i++)
            {
                if (i == head || i == amount || row[i].Text.Trim().Length == 0) continue;
                var col = _d.Columns[i];
                bool pill = col.Kind == OndaColumnKind.Badge;
                string name = pill ? "" : Caption(col) + ":";
                float nw = pill ? 0 : _ink.Width(name, _ink.Small) + 5;
                float vw = pill ? PillWidth(row[i].Text) : _ink.Width(row[i].Text, _ink.Small) + 2;
                if (x > 0 && x + nw + vw > w) { x = 0; y += small + 6; }
                float room = w - x - nw;
                int lines = pill ? 1 : (int)Math.Min(3, Math.Ceiling(_ink.Height(row[i].Text, _ink.Small, room, _d.Rtl) / small - 0.05f));
                float vh = small * Math.Max(1, lines);
                if (pill) Pill(row[i], new RectangleF(Pad + x, y, Math.Min(vw, room), small), StringAlignment.Near);
                else
                {
                    Text(name, _ink.Small, _c.TextMuted, new RectangleF(Pad + x, y, nw, small), StringAlignment.Near);
                    Text(row[i].Text, _ink.Small, row[i].Color ?? _c.Text, new RectangleF(Pad + x + nw, y, Math.Min(vw, room), vh), StringAlignment.Near, wrap: lines > 1);
                }
                if (seen.Add(col)) Hits.Add((Flip(new RectangleF(Pad + x - 4, y - 2, nw + Math.Min(vw, room) + 8, vh + 4)), col));
                x += nw + vw + 16;
                any = true;
                if (lines > 1) { y += vh - small; x = w; }
            }
            y += any ? small + 12 : 8;
        }
        return y;
    }

    float StackTotals(float y)
    {
        bool first = true;
        for (int i = 0; i < _d.Columns.Count; i++)
        {
            if (_d.Totals[i] is not { } t) continue;
            if (first) { Line(y, _c.BorderStrong); y += 8; first = false; }
            float vw = _ink.Width(t, _ink.Bold) + 2;
            Text(Caption(_d.Columns[i]) + "  ·  " + _d.TotalLabel, _ink.Body, _c.TextMuted, new RectangleF(Pad, y, Size.Width - Pad * 2 - vw - Gap, 28), StringAlignment.Near);
            Text(t, _ink.Bold, _c.Text, new RectangleF(Size.Width - Pad - vw, y, vw, 28), StringAlignment.Far);
            y += 28;
        }
        return y;
    }

    // ---------------- Hücre ----------------

    internal static string Caption(OndaGridColumn col) => col.Caption.Length > 0 ? col.Caption : col.Field;

    static bool Wraps(OndaGridColumn col) => col.Kind == OndaColumnKind.Text && col.EffectiveAlign == HorizontalAlignment.Left;

    static StringAlignment Align(OndaGridColumn col) => col.EffectiveAlign switch
    {
        HorizontalAlignment.Right => StringAlignment.Far,
        HorizontalAlignment.Center => StringAlignment.Center,
        _ => StringAlignment.Near,
    };

    float PillWidth(string s) => _ink.Width(s, _ink.SmallBold) + 20;

    float CellWidth(OndaGridColumn col, PostcardCell cell)
        => col.Kind == OndaColumnKind.Badge ? (cell.Text.Length == 0 ? 0 : PillWidth(cell.Text)) : _ink.Width(cell.Text, _ink.Body);

    void Cell(OndaGridColumn col, PostcardCell cell, RectangleF r, StringAlignment align)
    {
        if (col.Kind == OndaColumnKind.Badge) Pill(cell, r, align);
        else Text(cell.Text, _ink.Body, cell.Color ?? _c.Text, r, align, wrap: Wraps(col));
    }

    void Pill(PostcardCell cell, RectangleF r, StringAlignment align)
    {
        if (cell.Text.Length == 0) return;
        var color = cell.Color ?? _c.Primary;
        float w = Math.Min(PillWidth(cell.Text), r.Width);
        float x = align == StringAlignment.Far ? r.Right - w : align == StringAlignment.Center ? r.X + (r.Width - w) / 2 : r.X;
        var p = new RectangleF(x, r.Y + (r.Height - 22) / 2, w, 22);
        Fill(ColorX.Alpha(color, 34), p, 11);
        Text(cell.Text, _ink.SmallBold, ColorX.Shade(color, -0.22f), new RectangleF(p.X + 9, p.Y, p.Width - 18 + 1, p.Height), StringAlignment.Near);
    }

    // ---------------- Çizim ----------------

    RectangleF Flip(RectangleF r) => _d.Rtl ? new RectangleF(Size.Width - r.Right, r.Y, r.Width, r.Height) : r;

    void Text(string s, Font f, Color color, RectangleF r, StringAlignment align, bool wrap = false)
    {
        if (s.Length == 0) return;
        r = Flip(r);
        if (wrap) r.Height += 1; // yuvarlama yüzünden son satır düşmesin
        var fmt = _ink.Format(align, wrap, _d.Rtl);
        _ops.Add(g => { using var b = new SolidBrush(color); g.DrawString(s, f, b, r, fmt); });
    }

    void Fill(Color color, RectangleF r, float radius)
    {
        r = Flip(r);
        _ops.Add(g => Gfx.FillRound(g, color, r, radius));
    }

    void Line(float y, Color color)
    {
        float w = Size.Width;
        _ops.Add(g => { using var b = new SolidBrush(color); g.FillRectangle(b, Pad - 10, y - 0.5f, w - Pad * 2 + 20, 1); });
    }

    float Fit(float scale) => Math.Min(scale, MaxPixels / Math.Max(Size.Width, Size.Height));

    /// <summary>Verilen ölçekte çizilecek resmin piksel boyutu.</summary>
    public Size PixelSize(float scale)
    {
        scale = Fit(scale);
        return new Size(Math.Max(1, (int)Math.Round(Size.Width * scale)), Math.Max(1, (int)Math.Round(Size.Height * scale)));
    }

    /// <summary>Resmi verilen ölçekte çizer (1 = mantıksal piksel). Resim saydam değildir.</summary>
    public Bitmap Render(float scale)
    {
        var px = PixelSize(scale);
        scale = Fit(scale);
        var bmp = new Bitmap(px.Width, px.Height, PixelFormat.Format24bppRgb);
        bmp.SetResolution(96, 96);
        using var g = Graphics.FromImage(bmp);
        g.Clear(_c.Surface);
        g.ScaleTransform(scale, scale);
        g.Smooth();
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAlias; // renkli kenar yok: resim telefonda küçülünce yazı temiz kalsın
        using (var b = new SolidBrush(_c.Primary)) g.FillRectangle(b, -1, -1, Size.Width + 2, 5);
        foreach (var op in _ops) op(g);
        return bmp;
    }
}

/// <summary>Resmin yazı tipleri ve ölçümü; ekranın ölçeğinden bağımsızdır (piksel boylu yazı, GDI+).</summary>
internal sealed class PostcardInk
{
    [ThreadStatic] static PostcardInk? _last;

    readonly string _key;
    readonly Graphics _g;
    readonly Dictionary<int, StringFormat> _formats = new();
    public readonly Font Body, Bold, Small, SmallBold, Title;

    PostcardInk(string key)
    {
        _key = key;
        _g = Graphics.FromImage(new Bitmap(1, 1));
        _g.TextRenderingHint = TextRenderingHint.AntiAlias;
        static Font Px(Font f, float px) => new(f.FontFamily, px, f.Style, GraphicsUnit.Pixel);
        Body = Px(OndaTheme.Font, 15);
        Bold = Px(OndaTheme.FontSemibold, 15);
        Small = Px(OndaTheme.Font, 13);
        SmallBold = Px(OndaTheme.FontSemibold, 13);
        Title = Px(OndaTheme.FontSemibold, 21);
    }

    /// <summary>Temanın yazı ailesiyle hazır takım; aile değişmedikçe aynı takım kullanılır.</summary>
    public static PostcardInk Get()
    {
        string key = OndaTheme.Font.Name + "|" + OndaTheme.FontSemibold.Name;
        return _last != null && _last._key == key ? _last : _last = new PostcardInk(key);
    }

    public float Line(Font f) => (float)Math.Ceiling(f.Size * f.FontFamily.GetLineSpacing(f.Style) / f.FontFamily.GetEmHeight(f.Style));

    public float Width(string s, Font f) => s.Length == 0 ? 0 : _g.MeasureString(s, f, PointF.Empty, Format(StringAlignment.Near, false, false)).Width;

    public float Height(string s, Font f, float width, bool rtl)
    {
        if (s.Length == 0) return Line(f);
        float one = f.Size * f.FontFamily.GetLineSpacing(f.Style) / f.FontFamily.GetEmHeight(f.Style);
        float h = _g.MeasureString(s, f, new SizeF(Math.Max(1, width), 100000), Format(StringAlignment.Near, true, rtl)).Height;
        return (float)Math.Round(h / one) * Line(f);
    }

    public StringFormat Format(StringAlignment align, bool wrap, bool rtl)
    {
        int key = (int)align | (wrap ? 4 : 0) | (rtl ? 8 : 0);
        if (_formats.TryGetValue(key, out var f)) return f;
        f = (StringFormat)StringFormat.GenericTypographic.Clone(); // paylaşılan nesne değiştirilmez
        f.Alignment = align;
        f.LineAlignment = wrap ? StringAlignment.Near : StringAlignment.Center;
        f.Trimming = wrap ? StringTrimming.EllipsisWord : StringTrimming.EllipsisCharacter;
        if (!wrap) f.FormatFlags |= StringFormatFlags.NoWrap;
        if (rtl) f.FormatFlags |= StringFormatFlags.DirectionRightToLeft;
        return _formats[key] = f;
    }
}
