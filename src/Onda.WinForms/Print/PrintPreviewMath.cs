namespace Onda;

/// <summary>Önizleme penceresinin saf (arayüzsüz) hesapları: yakınlaştırma, sayfa konumları, geçerli sayfa, küçük resim yerleşimi.</summary>
internal static class PrintPreviewMath
{
    /// <summary>En küçük ve en büyük yakınlaştırma (gerçek boyuta göre oran).</summary>
    public const float MinZoom = 0.25f, MaxZoom = 4f;

    /// <summary>Gerçek boyut: ekranın DPI'ında 1 mm kaç piksel.</summary>
    public static float ActualPxPerMm(float dpi) => dpi / 25.4f;

    /// <summary>Sayfa genişliği görünüme sığsın: mm başına piksel.</summary>
    public static float FitWidth(float viewW, float pageWmm, float pad)
        => Math.Max(0.01f, (viewW - pad * 2) / pageWmm);

    /// <summary>Sayfanın tamamı görünüme sığsın (genişlik ve yükseklikten küçüğü): mm başına piksel.</summary>
    public static float FitPage(float viewW, float viewH, float pageWmm, float pageHmm, float pad)
        => Math.Min(FitWidth(viewW, pageWmm, pad), Math.Max(0.01f, (viewH - pad * 2) / pageHmm));

    /// <summary>Yakınlaştırmayı gerçek boyutun 0,25–4 katı aralığında tutar.</summary>
    public static float ClampZoom(float pxPerMm, float dpi)
    {
        float a = ActualPxPerMm(dpi);
        return MathX.Clamp(pxPerMm, a * MinZoom, a * MaxZoom);
    }

    /// <summary>Tekerlek adımlarıyla yeni yakınlaştırma: her 120 birim yaklaşık %12.</summary>
    public static float WheelZoom(float pxPerMm, int delta, float dpi)
        => ClampZoom(pxPerMm * (float)Math.Pow(1.12, delta / 120.0), dpi);

    /// <summary>Gösterilecek yüzde (gerçek boyut = 100).</summary>
    public static int Percent(float pxPerMm, float dpi) => (int)Math.Round(pxPerMm / ActualPxPerMm(dpi) * 100f);

    /// <summary>Sayfaların dikey konumları (üstten): her sayfa <paramref name="pad"/> ile başlar, aralarında <paramref name="gap"/> kalır.</summary>
    public static float[] PageTops(IReadOnlyList<float> heights, float pad, float gap)
    {
        var t = new float[heights.Count];
        float y = pad;
        for (int i = 0; i < heights.Count; i++) { t[i] = y; y += heights[i] + gap; }
        return t;
    }

    /// <summary>Toplam içerik yüksekliği (üst ve alt boşluk dahil).</summary>
    public static float ContentHeight(IReadOnlyList<float> heights, float pad, float gap)
    {
        if (heights.Count == 0) return pad * 2;
        float sum = 0f;
        foreach (var h in heights) sum += h;
        return pad * 2 + sum + gap * (heights.Count - 1);
    }

    /// <summary>Görünümde en çok yer kaplayan sayfa (eşitlikte öndeki). Sayfa yoksa -1.</summary>
    public static int CurrentPage(IReadOnlyList<float> tops, IReadOnlyList<float> heights, float scrollY, float viewH)
    {
        int best = -1;
        float bestVis = -1f;
        for (int i = 0; i < tops.Count; i++)
        {
            float vis = Math.Min(tops[i] + heights[i], scrollY + viewH) - Math.Max(tops[i], scrollY);
            if (vis > bestVis + 0.5f) { bestVis = vis; best = i; }
        }
        return best;
    }

    /// <summary>Sayfaya gitmek için kaydırma konumu (sayfanın üstü, <paramref name="pad"/> boşlukla), geçerli aralığa çekilmiş.</summary>
    public static float ScrollForPage(IReadOnlyList<float> tops, int page, float pad, float contentH, float viewH)
    {
        if (tops.Count == 0) return 0f;
        float y = tops[MathX.Clamp(page, 0, tops.Count - 1)] - pad;
        return MathX.Clamp(y, 0f, Math.Max(0f, contentH - viewH));
    }

    /// <summary>Küçük resim yüksekliği (piksel): sayfa oranı korunur.</summary>
    public static int ThumbHeight(int thumbW, float pageW, float pageH) => Math.Max(1, (int)Math.Round(thumbW * pageH / pageW));

    /// <summary>Verilen sayfayı görünür kılmak için küçük resim şeridinin kaydırma konumu (görünüyorsa değişmez).</summary>
    public static float EnsureVisible(float scroll, float top, float height, float viewH)
    {
        if (top < scroll) return top;
        if (top + height > scroll + viewH) return top + height - viewH;
        return scroll;
    }
}
