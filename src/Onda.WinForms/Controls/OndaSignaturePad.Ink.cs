using System.Globalization;
using System.Text;

namespace Onda;

/// <summary>Mürekkep noktası: mantıksal (96 DPI) koordinat ve vuruşun başından beri geçen milisaniye.</summary>
public readonly struct OndaInkPoint
{
    /// <summary>Noktayı oluşturur.</summary>
    public OndaInkPoint(float x, float y, int t) { X = x; Y = y; T = t; }

    /// <summary>Yatay konum (mantıksal piksel).</summary>
    public float X { get; }

    /// <summary>Dikey konum (mantıksal piksel).</summary>
    public float Y { get; }

    /// <summary>Vuruşun ilk noktasından beri geçen süre (ms).</summary>
    public int T { get; }
}

/// <summary>Kalemi kaldırmadan çizilen tek bir çizgi (vuruş).</summary>
public sealed class OndaSignatureStroke
{
    readonly IReadOnlyList<OndaInkPoint> _points;
    List<InkSample>? _samples;
    float _sMin, _sMax;

    /// <summary>Vuruşu noktalarından oluşturur (en az bir nokta).</summary>
    public OndaSignatureStroke(IEnumerable<OndaInkPoint> points)
    {
        if (points == null) throw new ArgumentNullException(nameof(points));
        var arr = points.ToArray();
        if (arr.Length == 0) throw new ArgumentException("En az bir nokta gerekir.", nameof(points));
        _points = Array.AsReadOnly(arr);
    }

    /// <summary>Vuruşun noktaları (zaman damgalı).</summary>
    public IReadOnlyList<OndaInkPoint> Points => _points;

    /// <summary>Yumuşatılmış, kalınlık değerli örnekler (kalem kalınlığı değişmedikçe önbellekte).</summary>
    internal List<InkSample> Samples(float minW, float maxW)
    {
        if (_samples == null || _sMin != minW || _sMax != maxW)
        {
            _samples = InkMath.Smooth(_points, InkMath.Widths(_points, minW, maxW));
            _sMin = minW; _sMax = maxW;
        }
        return _samples;
    }
}

/// <summary>Bir vuruş tamamlanınca gelen bilgi.</summary>
public sealed class OndaStrokeEventArgs : EventArgs
{
    /// <summary>Olay bilgisini oluşturur.</summary>
    public OndaStrokeEventArgs(OndaSignatureStroke stroke) => Stroke = stroke;

    /// <summary>Tamamlanan vuruş.</summary>
    public OndaSignatureStroke Stroke { get; }
}

/// <summary>Yumuşatılmış çizgi üzerindeki bir örnek: konum ve o noktadaki kalem kalınlığı (mantıksal birim).</summary>
internal readonly struct InkSample
{
    public readonly float X, Y, W;
    public InkSample(float x, float y, float w) { X = x; Y = y; W = w; }
}

/// <summary>Hıza göre kalınlık hesabının akan durumu.</summary>
internal struct InkWidthState
{
    public float Speed, Width;
    public bool Primed;
}

/// <summary>
/// İmza mürekkebinin arayüzsüz matematiği: hıza göre kalınlık, orta nokta Bezier yumuşatma, sınır kutusu,
/// ölçekleme, kompakt veri biçimi ve SVG çıktısı. Hepsi mantıksal (96 DPI) birimdedir.
/// </summary>
internal static class InkMath
{
    /// <summary>Yumuşatılmış çizgide iki örnek arası uzaklık.</summary>
    public const float Step = 1.2f;

    /// <summary>Veri biçimi öneki (sürüm 1).</summary>
    public const string DataPrefix = "OSG1.";

    static float Lerp(float a, float b, float t) => a + (b - a) * t;

    // ---------------- Kalınlık ----------------

    /// <summary>Vuruşun ilk noktasındaki kalınlık (hız henüz bilinmiyor).</summary>
    public static float InitialWidth(float minW, float maxW) => Lerp(minW, maxW, 0.6f);

    /// <summary>
    /// Bir sonraki noktanın kalınlığını hesaplar: hız (mantıksal piksel/ms) süzülür, hızlı → ince, yavaş → kalın;
    /// ani sıçramayı önlemek için kalınlık da süzülür. Sonuç her zaman [minW, maxW] aralığındadır.
    /// </summary>
    public static float Advance(ref InkWidthState st, OndaInkPoint prev, OndaInkPoint cur, float minW, float maxW)
    {
        if (!st.Primed && st.Width <= 0f) st.Width = InitialWidth(minW, maxW);
        float dx = cur.X - prev.X, dy = cur.Y - prev.Y;
        float dt = Math.Max(1, cur.T - prev.T);
        float v = (float)Math.Sqrt(dx * dx + dy * dy) / dt;
        st.Speed = st.Primed ? st.Speed * 0.7f + v * 0.3f : v;
        st.Primed = true;
        float target = MathX.Clamp(maxW / (st.Speed + 1f), minW, maxW);
        st.Width = MathX.Clamp(st.Width * 0.6f + target * 0.4f, minW, maxW);
        return st.Width;
    }

    /// <summary>Bütün noktaların kalınlığı (artımlı hesapla birebir aynı sonucu verir).</summary>
    public static float[] Widths(IReadOnlyList<OndaInkPoint> pts, float minW, float maxW)
    {
        var w = new float[pts.Count];
        if (pts.Count == 0) return w;
        var st = new InkWidthState { Width = InitialWidth(minW, maxW) };
        w[0] = st.Width;
        for (int i = 1; i < pts.Count; i++) w[i] = Advance(ref st, pts[i - 1], pts[i], minW, maxW);
        return w;
    }

    // ---------------- Yumuşatma ----------------

    static float Mid(float a, float b) => (a + b) * 0.5f;

    /// <summary>
    /// A'dan B'ye, C kontrol noktalı ikinci derece Bezier parçasını örnekler (kalınlık A'dan B'ye doğrusal).
    /// Hedef listede zaten örnek varsa başlangıç noktası tekrar eklenmez.
    /// </summary>
    public static void AppendPiece(List<InkSample> dst, float ax, float ay, float aw, float cx, float cy, float bx, float by, float bw)
    {
        float len = Dist(ax, ay, cx, cy) + Dist(cx, cy, bx, by);
        int n = Math.Max(1, (int)Math.Ceiling(len / Step));
        for (int k = dst.Count == 0 ? 0 : 1; k <= n; k++)
        {
            float t = (float)k / n, u = 1f - t;
            float x = u * u * ax + 2f * u * t * cx + t * t * bx;
            float y = u * u * ay + 2f * u * t * cy + t * t * by;
            dst.Add(new InkSample(x, y, Lerp(aw, bw, t)));
        }
    }

    static float Dist(float x1, float y1, float x2, float y2)
    {
        float dx = x2 - x1, dy = y2 - y1;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    static void Line(List<InkSample> dst, float ax, float ay, float aw, float bx, float by, float bw)
        => AppendPiece(dst, ax, ay, aw, Mid(ax, bx), Mid(ay, by), bx, by, bw);

    /// <summary>
    /// Bütün vuruşun yumuşatılmış örnekleri: ilk nokta → ilk orta nokta (doğru), ardından her nokta kontrol
    /// noktası olacak şekilde orta noktalar arası Bezier'ler, son orta noktadan son noktaya doğru.
    /// </summary>
    public static List<InkSample> Smooth(IReadOnlyList<OndaInkPoint> p, IReadOnlyList<float> w)
    {
        var s = new List<InkSample>();
        int n = p.Count;
        if (n == 0) return s;
        if (n == 1) { s.Add(new InkSample(p[0].X, p[0].Y, w[0])); return s; }
        Line(s, p[0].X, p[0].Y, w[0], Mid(p[0].X, p[1].X), Mid(p[0].Y, p[1].Y), Mid(w[0], w[1]));
        for (int i = 1; i <= n - 2; i++) AppendPiece(s, Mid(p[i - 1].X, p[i].X), Mid(p[i - 1].Y, p[i].Y), Mid(w[i - 1], w[i]), p[i].X, p[i].Y,
            Mid(p[i].X, p[i + 1].X), Mid(p[i].Y, p[i + 1].Y), Mid(w[i], w[i + 1]));
        Line(s, Mid(p[n - 2].X, p[n - 1].X), Mid(p[n - 2].Y, p[n - 1].Y), Mid(w[n - 2], w[n - 1]), p[n - 1].X, p[n - 1].Y, w[n - 1]);
        return s;
    }

    /// <summary>
    /// Çizim sırasında son nokta eklenince kesinleşen parça (yalnız bu parça önbelleğe çizilir).
    /// En az 2 nokta gerekir; ikinci noktada ilk doğru parçası, sonrakilerde Bezier.
    /// </summary>
    public static List<InkSample> CommittedPiece(IReadOnlyList<OndaInkPoint> p, IReadOnlyList<float> w)
    {
        var s = new List<InkSample>();
        int n = p.Count;
        if (n < 2) return s;
        if (n == 2)
        {
            Line(s, p[0].X, p[0].Y, w[0], Mid(p[0].X, p[1].X), Mid(p[0].Y, p[1].Y), Mid(w[0], w[1]));
            return s;
        }
        int i = n - 2;
        AppendPiece(s, Mid(p[i - 1].X, p[i].X), Mid(p[i - 1].Y, p[i].Y), Mid(w[i - 1], w[i]), p[i].X, p[i].Y,
            Mid(p[i].X, p[i + 1].X), Mid(p[i].Y, p[i + 1].Y), Mid(w[i], w[i + 1]));
        return s;
    }

    /// <summary>Henüz kesinleşmemiş kuyruk: son orta noktadan son noktaya (tek noktada yalnız nokta).</summary>
    public static List<InkSample> Tail(IReadOnlyList<OndaInkPoint> p, IReadOnlyList<float> w)
    {
        var s = new List<InkSample>();
        int n = p.Count;
        if (n == 0) return s;
        if (n == 1) { s.Add(new InkSample(p[0].X, p[0].Y, w[0])); return s; }
        Line(s, Mid(p[n - 2].X, p[n - 1].X), Mid(p[n - 2].Y, p[n - 1].Y), Mid(w[n - 2], w[n - 1]), p[n - 1].X, p[n - 1].Y, w[n - 1]);
        return s;
    }

    // ---------------- Çizim ----------------

    /// <summary>Örnekleri (mantıksal birim) mevcut dönüşümle doldurur: her örnekte daire, ardışık örnekler arasında dörtgen.</summary>
    public static void Draw(Graphics g, IReadOnlyList<InkSample> s, Brush brush)
    {
        var quad = new PointF[4];
        for (int i = 0; i < s.Count; i++)
        {
            var c = s[i];
            float r = c.W / 2f;
            g.FillEllipse(brush, c.X - r, c.Y - r, c.W, c.W);
            if (i == 0) continue;
            var a = s[i - 1];
            float dx = c.X - a.X, dy = c.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f) continue;
            float nx = -dy / len, ny = dx / len, ha = a.W / 2f;
            quad[0] = new PointF(a.X + nx * ha, a.Y + ny * ha);
            quad[1] = new PointF(c.X + nx * r, c.Y + ny * r);
            quad[2] = new PointF(c.X - nx * r, c.Y - ny * r);
            quad[3] = new PointF(a.X - nx * ha, a.Y - ny * ha);
            g.FillPolygon(brush, quad);
        }
    }

    /// <summary>Bütün vuruşların (kalem kalınlığı dahil) sınır kutusu; çizgi yoksa boş dikdörtgen.</summary>
    public static RectangleF Bounds(IEnumerable<IReadOnlyList<InkSample>> strokes)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        bool any = false;
        foreach (var st in strokes)
            foreach (var s in st)
            {
                float r = s.W / 2f;
                x0 = Math.Min(x0, s.X - r); y0 = Math.Min(y0, s.Y - r);
                x1 = Math.Max(x1, s.X + r); y1 = Math.Max(y1, s.Y + r);
                any = true;
            }
        return any ? RectangleF.FromLTRB(x0, y0, x1, y1) : RectangleF.Empty;
    }

    // ---------------- Ölçekleme ----------------

    /// <summary>
    /// Mürekkep alanını (refW × refH mantıksal) piksel alanına (areaW × areaH) oranı bozmadan sığdırır ve ortalar.
    /// X/Y: mantıksal (0,0) noktasının pikseldeki yeri; S: mantıksal birim başına piksel.
    /// </summary>
    public static (float S, float X, float Y) Fit(float refW, float refH, float areaW, float areaH)
    {
        if (refW <= 0f || refH <= 0f || areaW <= 0f || areaH <= 0f) return (1f, 0f, 0f);
        float s = Math.Min(areaW / refW, areaH / refH);
        return (s, (areaW - refW * s) / 2f, (areaH - refH * s) / 2f);
    }

    /// <summary>Bir sınır kutusunu kenar boşluğuyla hedef boyuta sığdırıp ortalar (dışa aktarım).</summary>
    public static (float S, float X, float Y) FitBox(RectangleF box, float width, float height, float margin)
    {
        float bw = Math.Max(box.Width, 1f), bh = Math.Max(box.Height, 1f);
        float aw = Math.Max(1f, width - margin * 2f), ah = Math.Max(1f, height - margin * 2f);
        float s = Math.Min(aw / bw, ah / bh);
        float x = (width - bw * s) / 2f - box.X * s;
        float y = (height - bh * s) / 2f - box.Y * s;
        return (s, x, y);
    }

    // ---------------- Kompakt veri ----------------

    static void WriteVar(Stream s, uint v)
    {
        while (v >= 0x80) { s.WriteByte((byte)(v | 0x80)); v >>= 7; }
        s.WriteByte((byte)v);
    }

    static uint Zig(int v) => (uint)((v << 1) ^ (v >> 31));
    static int Unzig(uint v) => (int)(v >> 1) ^ -(int)(v & 1);

    static uint ReadVar(byte[] b, ref int pos)
    {
        uint r = 0;
        int shift = 0;
        while (true)
        {
            if (pos >= b.Length || shift > 28) throw new FormatException("İmza verisi bozuk.");
            byte x = b[pos++];
            r |= (uint)(x & 0x7F) << shift;
            if ((x & 0x80) == 0) return r;
            shift += 7;
        }
    }

    static int Q(float v) => (int)Math.Round(MathX.Clamp(v, -100000f, 100000f) * 10f, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Vuruşları metne çevirir: "OSG1." + base64(sürüm, alan boyutu, vuruşlar). Koordinatlar 0,1 birim hassasiyetle,
    /// ilk noktadan sonrası öncekine göre farklarla (zigzag + 7 bit değişken uzunluk) saklanır. Hiç vuruş yoksa boş metin.
    /// </summary>
    public static string Encode(IReadOnlyList<OndaSignatureStroke> strokes, float refW, float refH)
    {
        if (strokes.Count == 0) return "";
        using var ms = new MemoryStream();
        ms.WriteByte(1);
        WriteVar(ms, (uint)Math.Max(0, Q(refW)));
        WriteVar(ms, (uint)Math.Max(0, Q(refH)));
        WriteVar(ms, (uint)strokes.Count);
        foreach (var st in strokes)
        {
            var pts = st.Points;
            WriteVar(ms, (uint)pts.Count);
            int px = 0, py = 0, pt = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                int qx = Q(pts[i].X), qy = Q(pts[i].Y);
                int t = Math.Max(pt, pts[i].T);
                WriteVar(ms, Zig(qx - px));
                WriteVar(ms, Zig(qy - py));
                WriteVar(ms, (uint)(t - pt));
                px = qx; py = qy; pt = t;
            }
        }
        return DataPrefix + Convert.ToBase64String(ms.ToArray());
    }

    /// <summary><see cref="Encode"/> çıktısını çözer; bozuk veride <see cref="FormatException"/> fırlatır.</summary>
    public static (List<OndaSignatureStroke> Strokes, float W, float H) Decode(string data)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        string text = data.Trim();
        if (!text.StartsWith(DataPrefix, StringComparison.Ordinal)) throw new FormatException("Tanınmayan imza verisi.");
        try
        {
            var b = Convert.FromBase64String(text.Substring(DataPrefix.Length));
            int pos = 0;
            if (b.Length == 0 || b[pos++] != 1) throw new FormatException("Desteklenmeyen imza sürümü.");
            float w = ReadVar(b, ref pos) / 10f, h = ReadVar(b, ref pos) / 10f;
            uint count = ReadVar(b, ref pos);
            if ((long)count * 4 > b.Length - pos) throw new FormatException("İmza verisi bozuk.");
            var list = new List<OndaSignatureStroke>((int)count);
            for (uint s = 0; s < count; s++)
            {
                uint n = ReadVar(b, ref pos);
                if (n == 0 || (long)n * 3 > b.Length - pos) throw new FormatException("İmza verisi bozuk.");
                var pts = new OndaInkPoint[n];
                int qx = 0, qy = 0, t = 0;
                for (int i = 0; i < n; i++)
                {
                    qx = checked(qx + Unzig(ReadVar(b, ref pos)));
                    qy = checked(qy + Unzig(ReadVar(b, ref pos)));
                    t = checked(t + (int)ReadVar(b, ref pos));
                    pts[i] = new OndaInkPoint(qx / 10f, qy / 10f, t);
                }
                list.Add(new OndaSignatureStroke(pts));
            }
            return (list, w, h);
        }
        catch (OverflowException) { throw new FormatException("İmza verisi bozuk."); }
    }

    // ---------------- SVG ----------------

    static string F(float v)
    {
        float r = (float)Math.Round(v, 2);
        if (r == 0f) r = 0f;
        return r.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Vuruşları dolu şekil olarak yazar: her vuruş sol ve sağ kenar noktalarından oluşan bir yol
    /// (kalınlık değişimi şeklin kendisinde), uçlarda ve keskin dönüşlerde yuvarlak daireler.
    /// </summary>
    public static string ToSvg(IReadOnlyList<List<InkSample>> strokes, RectangleF view, Color color)
    {
        var sb = new StringBuilder();
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(F(view.Width)).Append("\" height=\"").Append(F(view.Height))
          .Append("\" viewBox=\"").Append(F(view.X)).Append(' ').Append(F(view.Y)).Append(' ').Append(F(view.Width)).Append(' ').Append(F(view.Height)).Append("\">\n");
        sb.Append("<g fill=\"#").Append(color.R.ToString("x2")).Append(color.G.ToString("x2")).Append(color.B.ToString("x2")).Append("\">\n");
        foreach (var s in strokes)
        {
            if (s.Count == 0) continue;
            if (s.Count == 1) { Circle(sb, s[0]); continue; }
            Outline(sb, s);
        }
        sb.Append("</g>\n</svg>");
        return sb.ToString();
    }

    static void Circle(StringBuilder sb, InkSample c)
        => sb.Append("<circle cx=\"").Append(F(c.X)).Append("\" cy=\"").Append(F(c.Y)).Append("\" r=\"").Append(F(c.W / 2f)).Append("\"/>\n");

    static void Outline(StringBuilder sb, List<InkSample> s)
    {
        int n = s.Count;
        var left = new PointF[n];
        var right = new PointF[n];
        var dirX = new float[n];
        var dirY = new float[n];
        float nx = 0f, ny = -1f, ux = 1f, uy = 0f;
        for (int i = 0; i < n; i++)
        {
            int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1);
            float dx = s[b].X - s[a].X, dy = s[b].Y - s[a].Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len > 1e-5f) { ux = dx / len; uy = dy / len; nx = -uy; ny = ux; }
            dirX[i] = ux; dirY[i] = uy;
            float h = s[i].W / 2f;
            left[i] = new PointF(s[i].X + nx * h, s[i].Y + ny * h);
            right[i] = new PointF(s[i].X - nx * h, s[i].Y - ny * h);
        }

        // yolu seyrelt: en az 2 birim arayla (ilk ve son nokta her zaman)
        var keep = new List<int> { 0 };
        for (int i = 1; i < n - 1; i++)
        {
            var last = s[keep[keep.Count - 1]];
            if (Dist(last.X, last.Y, s[i].X, s[i].Y) >= 2f) keep.Add(i);
        }
        keep.Add(n - 1);

        sb.Append("<path d=\"M").Append(F(left[0].X)).Append(' ').Append(F(left[0].Y));
        for (int k = 1; k < keep.Count; k++) sb.Append('L').Append(F(left[keep[k]].X)).Append(' ').Append(F(left[keep[k]].Y));
        for (int k = keep.Count - 1; k >= 0; k--) sb.Append('L').Append(F(right[keep[k]].X)).Append(' ').Append(F(right[keep[k]].Y));
        sb.Append("Z\"/>\n");

        Circle(sb, s[0]);
        Circle(sb, s[n - 1]);
        for (int i = 1; i < n - 1; i++)
            if (dirX[i] * dirX[i - 1] + dirY[i] * dirY[i - 1] < 0.8f) Circle(sb, s[i]);
    }
}
