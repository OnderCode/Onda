using System.Drawing.Text;

namespace Onda;

/// <summary>Baskıda kullanılan yazı tipleri (boyutlar punto).</summary>
internal enum PrintFont { Title, Subtitle, Heading, Body, BodyBold, Cell, CellBold, Small, SmallBold }

/// <summary>Baskı renkleri. Kâğıt temadan bağımsız beyazdır; bu yüzden tema paleti değil sabit mürekkep renkleri kullanılır.</summary>
internal enum PrintInk { Text, Muted, Rule, RuleStrong, HeaderFill, Zebra, BoxFill, Paper, Accent }

/// <summary>
/// Sayfalama ve çizim için ölçüm yardımcıları. Her şey milimetre cinsindendir; yazı tipleri 'dünya' biriminde (mm)
/// oluşturulur, böylece ScaleTransform'a (ekran) ve PageUnit = Millimeter'a (yazıcı) aynı şekilde uyar ve aynı satır kırılmalarını verir.
/// </summary>
internal static class PrintMetrics
{
    /// <summary>1 punto kaç milimetre.</summary>
    public const float PtMm = 25.4f / 72f;

    /// <summary>A4 kısa kenar (mm).</summary>
    public const float A4W = 210f;

    /// <summary>A4 uzun kenar (mm).</summary>
    public const float A4H = 297f;

    static readonly object Gate = new();
    static Bitmap? _bmp;
    static Graphics? _g;
    static readonly Dictionary<PrintFont, Font> Fonts = new();
    static readonly string Family = FindFamily();

    static string FindFamily()
    {
        try
        {
            using var f = new Font("Segoe UI", 10f);
            if (f.Name == "Segoe UI") return "Segoe UI";
        }
        catch (Exception ex) { OndaDiagnostics.Report("Print", ex); } // Segoe UI yüklenemedi: Arial kullanılır
        return "Arial";
    }

    /// <summary>Yazı tipinin punto boyutu.</summary>
    public static float Points(PrintFont f) => f switch
    {
        PrintFont.Title => 18f,
        PrintFont.Subtitle => 10.5f,
        PrintFont.Heading => 12.5f,
        PrintFont.Body or PrintFont.BodyBold => 10f,
        PrintFont.Cell or PrintFont.CellBold => 9f,
        _ => 8f,
    };

    public static bool Bold(PrintFont f) => f is PrintFont.Title or PrintFont.Heading or PrintFont.BodyBold or PrintFont.CellBold or PrintFont.SmallBold;

    /// <summary>Satır yüksekliği (mm).</summary>
    public static float LineHeight(PrintFont f) => Points(f) * PtMm * 1.32f;

    /// <summary>Dünya (milimetre) biriminde oluşturulmuş yazı tipi (önbellekli).</summary>
    public static Font GetFont(PrintFont f)
    {
        lock (Gate)
        {
            if (!Fonts.TryGetValue(f, out var font))
            {
                font = new Font(Family, Points(f) * PtMm, Bold(f) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.World);
                Fonts[f] = font;
            }
            return font;
        }
    }

    /// <summary>Çizim ve ölçümde ortak yazı biçimi (satır sarma yok, kenarlık payı yok).</summary>
    public static StringFormat NewFormat(StringAlignment align)
    {
        var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
        sf.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
        sf.Alignment = align;
        sf.LineAlignment = StringAlignment.Center;
        sf.Trimming = StringTrimming.None;
        return sf;
    }

    /// <summary>Metnin tek satırdaki genişliği (mm).</summary>
    public static float Width(string s, PrintFont f)
    {
        if (string.IsNullOrEmpty(s)) return 0f;
        lock (Gate)
        {
            if (_g == null)
            {
                _bmp = new Bitmap(1, 1);
                _g = Graphics.FromImage(_bmp);
                _g.PageUnit = GraphicsUnit.Millimeter;
                _g.TextRenderingHint = TextRenderingHint.AntiAlias;
            }
            using var sf = NewFormat(StringAlignment.Near);
            return _g.MeasureString(s, GetFont(f), new PointF(0, 0), sf).Width;
        }
    }

    /// <summary>
    /// Metni verilen genişliğe (mm) göre satırlara böler: önce satır sonları, sonra sözcükler;
    /// tek başına sığmayan sözcük harf harf kırılır. En az bir satır döner.
    /// </summary>
    public static List<string> Wrap(string? text, PrintFont f, float widthMm)
    {
        var lines = new List<string>();
        if (string.IsNullOrEmpty(text)) { lines.Add(""); return lines; }
        float avail = Math.Max(1f, widthMm - 0.15f); // yazıcı/ekran farkına küçük pay
        text = text!.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
        foreach (var para in text.Split('\n'))
        {
            if (para.Length == 0) { lines.Add(""); continue; }
            string cur = "";
            foreach (var word in para.Split(' '))
            {
                string cand = cur.Length == 0 ? word : cur + " " + word;
                if (Width(cand, f) <= avail) { cur = cand; continue; }
                if (cur.Length > 0) { lines.Add(cur); cur = ""; }
                // sözcüğün kendisi sığmıyor: harf harf kır
                string rest = word;
                while (rest.Length > 0 && Width(rest, f) > avail)
                {
                    int n = 1;
                    while (n < rest.Length && Width(rest.Substring(0, n + 1), f) <= avail) n++;
                    lines.Add(rest.Substring(0, n));
                    rest = rest.Substring(n);
                }
                cur = rest;
            }
            lines.Add(cur);
        }
        return lines;
    }

    /// <summary>Mürekkep rengi.</summary>
    public static Color Of(PrintInk ink) => ink switch
    {
        PrintInk.Text => System.Drawing.Color.FromArgb(31, 41, 55),
        PrintInk.Muted => System.Drawing.Color.FromArgb(107, 114, 128),
        PrintInk.Rule => System.Drawing.Color.FromArgb(214, 218, 224),
        PrintInk.RuleStrong => System.Drawing.Color.FromArgb(75, 85, 99),
        PrintInk.HeaderFill => System.Drawing.Color.FromArgb(240, 242, 245),
        PrintInk.Zebra => System.Drawing.Color.FromArgb(249, 250, 251),
        PrintInk.BoxFill => System.Drawing.Color.FromArgb(247, 248, 250),
        PrintInk.Accent => System.Drawing.Color.FromArgb(37, 99, 235),
        _ => System.Drawing.Color.White,
    };

    /// <summary>Milimetreyi, verilen DPI'da piksele çevirir.</summary>
    public static float MmToPx(float mm, float dpi) => mm * dpi / 25.4f;

    /// <summary>Pikseli, verilen DPI'da milimetreye çevirir.</summary>
    public static float PxToMm(float px, float dpi) => px * 25.4f / dpi;
}
