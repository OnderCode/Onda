namespace Onda;

/// <summary>Turun balonunun yerleşim sonucu.</summary>
internal readonly struct TourPlacement
{
    public TourPlacement(Rectangle bubble, OndaTourPlacement side, int arrowPos)
    {
        Bubble = bubble;
        Side = side;
        ArrowPos = arrowPos;
    }

    /// <summary>Balonun dikdörtgeni (katman koordinatlarında).</summary>
    public Rectangle Bubble { get; }

    /// <summary>Balonun hedefe göre yeri: Top = hedefin üstünde. <see cref="OndaTourPlacement.Auto"/> = oku yok (ortada ya da hedefin içinde).</summary>
    public OndaTourPlacement Side { get; }

    /// <summary>Okun balonun kenarındaki konumu: Top/Bottom'da balonun solundan, Left/Right'ta üstünden uzaklık.</summary>
    public int ArrowPos { get; }
}

/// <summary>Tur balonu için saf yerleşim hesapları (arayüzsüz, test edilebilir).</summary>
internal static class TourLayout
{
    static readonly OndaTourPlacement[] Order =
    {
        OndaTourPlacement.Bottom, OndaTourPlacement.Top, OndaTourPlacement.Right, OndaTourPlacement.Left,
    };

    /// <summary>Hedefin etrafına boşluk ekleyip alana kırpar; sığmıyorsa boş döner.</summary>
    internal static Rectangle Spot(Rectangle target, int padding, Rectangle bounds)
    {
        var r = Rectangle.Inflate(target, padding, padding);
        r.Intersect(bounds);
        return r.Width <= 0 || r.Height <= 0 ? Rectangle.Empty : r;
    }

    /// <summary>Verilen yönün karşısı.</summary>
    internal static OndaTourPlacement Opposite(OndaTourPlacement s) => s switch
    {
        OndaTourPlacement.Top => OndaTourPlacement.Bottom,
        OndaTourPlacement.Bottom => OndaTourPlacement.Top,
        OndaTourPlacement.Left => OndaTourPlacement.Right,
        OndaTourPlacement.Right => OndaTourPlacement.Left,
        _ => OndaTourPlacement.Auto,
    };

    /// <summary>Balonu alanın ortasına koyar (oksuz).</summary>
    internal static TourPlacement Centered(Size bubble, Rectangle bounds)
        => new(new Rectangle(bounds.X + (bounds.Width - bubble.Width) / 2, bounds.Y + (bounds.Height - bubble.Height) / 2, bubble.Width, bubble.Height),
            OndaTourPlacement.Auto, 0);

    static int Clamp(int v, int lo, int hi) => hi < lo ? lo : MathX.Clamp(v, lo, hi);

    /// <summary>Hedefin bu yanında balon için kalan boş yer (balon + boşluk + ok hariç, ekran kenar payı düşülmüş).</summary>
    internal static int Space(OndaTourPlacement side, Rectangle hole, Rectangle bounds, int gap, int arrow, int margin) => side switch
    {
        OndaTourPlacement.Top => hole.Top - gap - arrow - (bounds.Top + margin),
        OndaTourPlacement.Bottom => bounds.Bottom - margin - (hole.Bottom + gap + arrow),
        OndaTourPlacement.Left => hole.Left - gap - arrow - (bounds.Left + margin),
        OndaTourPlacement.Right => bounds.Right - margin - (hole.Right + gap + arrow),
        _ => 0,
    };

    /// <summary>
    /// Balonun yerini hesaplar. <paramref name="hole"/> boşsa ortaya koyar. İstenen yön sığmıyorsa karşısı, o da sığmıyorsa
    /// en çok yer olan yön seçilir; hiçbiri sığmıyorsa balon hedefin içine (ortasına) konur. Balon her zaman
    /// <paramref name="bounds"/> içinde, kenardan en az <paramref name="margin"/> uzakta kalır.
    /// </summary>
    /// <param name="bubble">Balonun boyutu.</param>
    /// <param name="hole">Vurgulanan alan.</param>
    /// <param name="bounds">Kullanılabilir alan (katman ∩ çalışma alanı).</param>
    /// <param name="requested">İstenen yön (Auto: otomatik).</param>
    /// <param name="gap">Delik ile ok ucu arası.</param>
    /// <param name="arrow">Ok yüksekliği.</param>
    /// <param name="margin">Alanın kenarından en az boşluk.</param>
    /// <param name="minArrow">Okun balonun köşesinden en az uzaklığı.</param>
    internal static TourPlacement Place(Size bubble, Rectangle hole, Rectangle bounds, OndaTourPlacement requested,
        int gap, int arrow, int margin, int minArrow)
    {
        if (hole.Width <= 0 || hole.Height <= 0) return Centered(bubble, bounds);

        bool Fits(OndaTourPlacement s)
            => Space(s, hole, bounds, gap, arrow, margin) >= (s is OndaTourPlacement.Top or OndaTourPlacement.Bottom ? bubble.Height : bubble.Width);

        var side = OndaTourPlacement.Auto;
        if (requested != OndaTourPlacement.Auto)
        {
            if (Fits(requested)) side = requested;
            else if (Fits(Opposite(requested))) side = Opposite(requested);
        }
        if (side == OndaTourPlacement.Auto)
        {
            // sığanlar arasında artan yeri (boş alan - balon boyu) en çok olan; eşitlikte Alt, Üst, Sağ, Sol sırası
            int best = int.MinValue;
            foreach (var s in Order)
            {
                if (!Fits(s)) continue;
                int slack = Space(s, hole, bounds, gap, arrow, margin) - (s is OndaTourPlacement.Top or OndaTourPlacement.Bottom ? bubble.Height : bubble.Width);
                if (slack > best) { best = slack; side = s; }
            }
        }

        if (side == OndaTourPlacement.Auto)
        {
            // hiçbir yöne sığmıyor: hedefin içinde ortala
            int cx = hole.X + hole.Width / 2 - bubble.Width / 2, cy = hole.Y + hole.Height / 2 - bubble.Height / 2;
            cx = Clamp(cx, bounds.Left + margin, bounds.Right - margin - bubble.Width);
            cy = Clamp(cy, bounds.Top + margin, bounds.Bottom - margin - bubble.Height);
            return new TourPlacement(new Rectangle(cx, cy, bubble.Width, bubble.Height), OndaTourPlacement.Auto, 0);
        }

        int x, y, pos;
        if (side is OndaTourPlacement.Top or OndaTourPlacement.Bottom)
        {
            x = Clamp(hole.X + hole.Width / 2 - bubble.Width / 2, bounds.Left + margin, bounds.Right - margin - bubble.Width);
            y = side == OndaTourPlacement.Bottom ? hole.Bottom + gap + arrow : hole.Top - gap - arrow - bubble.Height;
            pos = Clamp(hole.X + hole.Width / 2 - x, minArrow, bubble.Width - minArrow);
            if (bubble.Width < minArrow * 2) pos = bubble.Width / 2;
        }
        else
        {
            y = Clamp(hole.Y + hole.Height / 2 - bubble.Height / 2, bounds.Top + margin, bounds.Bottom - margin - bubble.Height);
            x = side == OndaTourPlacement.Right ? hole.Right + gap + arrow : hole.Left - gap - arrow - bubble.Width;
            pos = Clamp(hole.Y + hole.Height / 2 - y, minArrow, bubble.Height - minArrow);
            if (bubble.Height < minArrow * 2) pos = bubble.Height / 2;
        }
        return new TourPlacement(new Rectangle(x, y, bubble.Width, bubble.Height), side, pos);
    }
}
