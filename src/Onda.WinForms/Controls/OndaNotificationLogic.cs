using System.Globalization;

namespace Onda;

/// <summary>Bildirim panelindeki zaman grupları.</summary>
internal enum NotificationGroup { Today, Yesterday, ThisWeek, Earlier }

/// <summary>Panel satırı: ya grup başlığı ya da bir bildirim.</summary>
internal readonly record struct NotificationRow(NotificationGroup? Group, OndaNotification? Item)
{
    public bool IsHeader => Group.HasValue;
}

/// <summary>Bildirim merkezinin arayüzden bağımsız mantığı: sıralama, gruplama, rozet metni, yerleşim ve kaydırma matematiği.</summary>
internal static class OndaNotificationLogic
{
    /// <summary>Bildirimin hangi gruba girdiği: bugün, dün, son 7 gün ya da daha eski. Gelecekteki zamanlar "bugün" sayılır.</summary>
    public static NotificationGroup GroupOf(DateTime time, DateTime now)
    {
        int days = (now.Date - time.Date).Days;
        if (days <= 0) return NotificationGroup.Today;
        if (days == 1) return NotificationGroup.Yesterday;
        if (days < 7) return NotificationGroup.ThisWeek;
        return NotificationGroup.Earlier;
    }

    /// <summary>Grup başlığı metni.</summary>
    public static string GroupText(NotificationGroup g)
    {
        var s = OndaStrings.Current;
        return g switch
        {
            NotificationGroup.Today => s.NotifGroupToday,
            NotificationGroup.Yesterday => s.NotifGroupYesterday,
            NotificationGroup.ThisWeek => s.NotifGroupThisWeek,
            _ => s.NotifGroupEarlier,
        };
    }

    /// <summary>Zil rozetinin metni: 0 → boş, 1..9 → sayı, 10 ve üstü → "9+".</summary>
    public static string BadgeText(int unread) => unread <= 0 ? "" : unread > 9 ? "9+" : unread.ToString(CultureInfo.InvariantCulture);

    /// <summary>Göreli zaman metni ("3 dk önce"); <see cref="OndaTimeline"/> ile ortak.</summary>
    public static string Relative(DateTime time, DateTime now) => OndaTimeline.FormatRelative(time, now);

    /// <summary>Zamanı en eski bildirim (eşitlikte listede önce eklenen); liste boşsa null.</summary>
    public static OndaNotification? Oldest(IList<OndaNotification> items)
    {
        OndaNotification? best = null;
        foreach (var n in items)
            if (best == null || n.Time < best.Time) best = n;
        return best;
    }

    /// <summary>En yeni üstte: zamana göre azalan; zamanı eşit olanlarda sonradan eklenen üstte (kararlı).</summary>
    public static OndaNotification[] Sort(IEnumerable<OndaNotification> items)
        => items.Select((n, i) => (n, i)).OrderByDescending(x => x.n.Time).ThenByDescending(x => x.i).Select(x => x.n).ToArray();

    /// <summary>Sıralı bildirimlerden satırları kurar: her grubun başına başlık eklenir. <paramref name="unreadOnly"/> okunmuşları eler.</summary>
    public static List<NotificationRow> BuildRows(IEnumerable<OndaNotification> sorted, DateTime now, bool unreadOnly)
    {
        var rows = new List<NotificationRow>();
        NotificationGroup? last = null;
        foreach (var n in sorted)
        {
            if (unreadOnly && n.IsRead) continue;
            var g = GroupOf(n.Time, now);
            if (last != g) { rows.Add(new NotificationRow(g, null)); last = g; }
            rows.Add(new NotificationRow(null, n));
        }
        return rows;
    }

    /// <summary>Yükseklikleri <paramref name="startY"/>'den başlayarak alt alta dizer; üst konumları verir, toplam yüksekliği (son satırın altı + <paramref name="endPad"/>) döner.</summary>
    public static int Stack(IReadOnlyList<int> heights, int startY, int endPad, out int[] tops)
    {
        tops = new int[heights.Count];
        int y = startY;
        for (int i = 0; i < heights.Count; i++) { tops[i] = y; y += heights[i]; }
        return y + endPad;
    }

    /// <summary>Kaydırma konumunda ekrana giren ilk satırın dizini (yoksa satır sayısı); sanal çizimin başlangıcı.</summary>
    public static int FirstVisible(int[] tops, int[] heights, int scroll)
    {
        int lo = 0, hi = tops.Length - 1, res = tops.Length;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (tops[mid] + heights[mid] > scroll) { res = mid; hi = mid - 1; } else lo = mid + 1;
        }
        return res;
    }

    /// <summary>Görünür aralıktaki satır sayısı (sanal çizimde gerçekten çizilenler).</summary>
    public static int VisibleCount(int[] tops, int[] heights, int scroll, int viewH)
    {
        int first = FirstVisible(tops, heights, scroll), n = 0;
        for (int i = first; i < tops.Length && tops[i] < scroll + viewH; i++) n++;
        return n;
    }

    /// <summary>Kaydırmayı 0..(içerik - görünüm) aralığına alır.</summary>
    public static int ClampScroll(int scroll, int contentH, int viewH) => MathX.Clamp(scroll, 0, Math.Max(0, contentH - viewH));

    /// <summary>Satırı görünür alana getiren en yakın kaydırma değeri; zaten görünüyorsa değişmez.</summary>
    public static int ScrollToReveal(int scroll, int top, int height, int viewH, int margin = 0)
    {
        if (top - margin < scroll) return Math.Max(0, top - margin);
        if (top + height + margin > scroll + viewH) return top + height + margin - viewH;
        return scroll;
    }

    /// <summary>
    /// Açılır panelin ekrandaki yeri: zilin altında, zilin sağ kenarıyla hizalı; çalışma alanına sığmazsa kaydırılır,
    /// altta yer yoksa zilin üstüne çıkar, iki yanda da sığmazsa yüksekliği küçülür (en az <paramref name="minHeight"/>).
    /// </summary>
    public static Rectangle Place(Size size, Rectangle anchor, Rectangle wa, int gap, int minHeight)
    {
        int w = Math.Min(size.Width, wa.Width);
        int h = Math.Min(size.Height, wa.Height);
        int x = MathX.Clamp(anchor.Right - w, wa.Left, Math.Max(wa.Left, wa.Right - w));
        int below = wa.Bottom - (anchor.Bottom + gap);
        int above = anchor.Top - gap - wa.Top;
        int y;
        if (h <= below) y = anchor.Bottom + gap;
        else if (h <= above) y = anchor.Top - gap - h;
        else
        {
            bool useBelow = below >= above;
            int space = useBelow ? below : above;
            if (space >= Math.Min(minHeight, h))
            {
                h = Math.Min(h, space);
                y = useBelow ? anchor.Bottom + gap : anchor.Top - gap - h;
            }
            else
            {
                // zil çalışma alanının ucunda: pencereyi ekrana oturt
                y = MathX.Clamp(anchor.Bottom + gap, wa.Top, Math.Max(wa.Top, wa.Bottom - h));
            }
        }
        return new Rectangle(x, y, w, h);
    }

    /// <summary>Klavyeyle seçimi taşır (-1 = seçili yok): aşağı ilk, yukarı son satırdan başlar; uçlarda durur.</summary>
    public static int MoveSelection(int current, int delta, int count)
    {
        if (count <= 0) return -1;
        if (current < 0) return delta >= 0 ? 0 : count - 1;
        return MathX.Clamp(current + delta, 0, count - 1);
    }

    /// <summary>Bir öğe silinince seçimin yeni dizini (aynı sıra, sondaysa bir önceki; liste boşsa -1).</summary>
    public static int SelectionAfterRemove(int removedIndex, int newCount)
        => newCount <= 0 ? -1 : MathX.Clamp(removedIndex, 0, newCount - 1);

    /// <summary>Zilin ekran okuyucu adı: okunmamış yoksa yalnız "Bildirimler", varsa "Bildirimler, 3 okunmamış".</summary>
    public static string BellName(int unread)
    {
        var s = OndaStrings.Current;
        return unread > 0 ? string.Format(CultureInfo.CurrentCulture, s.NotifBellNameFormat, unread) : s.NotifBellName;
    }
}
