namespace Onda;

/// <summary>Form yerleşiminin satır türleri.</summary>
internal enum FormEntryKind { Field, Group, Separator, Spacer, Row }

/// <summary>Yerleşim motorunun girdisi: bir satır öğesinin ölçüleri (kontrolden bağımsız).</summary>
internal sealed class FormEntry
{
    public FormEntryKind Kind;
    /// <summary>false: yer kaplamaz.</summary>
    public bool Visible = true;
    /// <summary>Kaç kolona yayılır (yalnız alanlar).</summary>
    public int Span = 1;
    /// <summary>Etiket metninin (zorunlu yıldızı dahil) genişliği.</summary>
    public int LabelTextWidth;
    /// <summary>Etiketin dikey ortalanacağı ilk satır yüksekliği (tek satırlık kutu yüksekliği).</summary>
    public int FirstLineHeight;
    public int EditorHeight;
    /// <summary>Editörün altındaki ipucu/hata satırının yüksekliği (yoksa 0).</summary>
    public int HintHeight;
    /// <summary>Editörün altında boş duran ve satır aralığı yerine sayılabilen şerit (OndaInputBase'in yardım satırı).</summary>
    public int BottomSlack;
    /// <summary>Satır (düğme) kontrollerinin doğal boyutları.</summary>
    public Size[] ChildSizes = Array.Empty<Size>();
    /// <summary>true: satırdaki kontroller sağa yaslanır; false: satır genişliğine eşit bölüşülür.</summary>
    public bool RightAlign;
}

/// <summary>Yerleşim ölçüleri (DPI ile ölçeklenmiş piksel).</summary>
internal sealed class FormMetrics
{
    public int RowGap = 14, ColumnGap = 24, LabelGap = 12;
    public int MaxLabelWidth = 160, MinColumnWidth = 260;
    public int GroupHeight = 28, GroupTopGap = 10, GroupBodyGap = 8;
    public int SeparatorHeight = 1, SpacerHeight = 16;
    public int TopLabelHeight = 20, TopLabelGap = 4;
    public int ChildGap = 8;
    public Padding Padding;
}

/// <summary>Bir öğenin hesaplanmış dikdörtgenleri (içerik koordinatları, kaydırma ofseti yok).</summary>
internal sealed class FormEntryLayout
{
    public Rectangle Bounds, Label, Editor, Hint;
    public Rectangle[] Children = Array.Empty<Rectangle>();
    public int Row, Column;
}

internal sealed class FormLayoutResult
{
    /// <summary>Girdi sırasıyla; görünmeyenler için null.</summary>
    public FormEntryLayout?[] Entries = Array.Empty<FormEntryLayout?>();
    public int ContentHeight;
    public int Columns = 1;
    public int[] LabelWidths = Array.Empty<int>();
}

/// <summary>
/// OndaFormLayout'un saf yerleşim hesabı: ölçüler girer, dikdörtgenler çıkar. Kontrole, çizime, tutamağa bağımlı değildir.
/// </summary>
internal static class FormLayoutEngine
{
    /// <summary>Genişliğe sığan kolon sayısı: en çok <paramref name="columns"/>, en az 1.</summary>
    public static int EffectiveColumns(int width, int columns, FormMetrics m)
    {
        columns = Math.Max(1, columns);
        int avail = Math.Max(0, width - m.Padding.Horizontal);
        int fit = (avail + m.ColumnGap) / Math.Max(1, m.MinColumnWidth + m.ColumnGap);
        return MathX.Clamp(fit, 1, columns);
    }

    public static FormLayoutResult Compute(IReadOnlyList<FormEntry> entries, int width, int columns, bool labelTop, FormMetrics m)
    {
        int cols = EffectiveColumns(width, columns, m);
        int left = m.Padding.Left;
        int avail = Math.Max(0, width - m.Padding.Horizontal);

        // kolon genişlikleri: artan piksel son kolona gider (tam genişlikli satırlarla sağ kenar hizalı kalır)
        var colW = new int[cols];
        var colX = new int[cols];
        int each = Math.Max(0, (avail - (cols - 1) * m.ColumnGap) / cols);
        for (int i = 0; i < cols; i++)
        {
            colW[i] = each;
            colX[i] = left + i * (each + m.ColumnGap);
        }
        colW[cols - 1] = Math.Max(0, avail - (cols - 1) * (each + m.ColumnGap));

        // 1) satırlara dağıt
        var rows = new List<List<int>>();
        var colOf = new int[entries.Count];
        var rowOf = new int[entries.Count];
        List<int>? cur = null;
        int col = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!e.Visible) continue;
            if (e.Kind == FormEntryKind.Field)
            {
                int span = MathX.Clamp(e.Span, 1, cols);
                if (cur == null || col + span > cols) { cur = new List<int>(); rows.Add(cur); col = 0; }
                colOf[i] = col;
                rowOf[i] = rows.Count - 1;
                cur.Add(i);
                col += span;
                if (col >= cols) cur = null;
            }
            else
            {
                rows.Add(new List<int> { i });
                rowOf[i] = rows.Count - 1;
                cur = null;
            }
        }

        // 2) kolon başına etiket genişliği: o kolonda başlayan alanların en uzun etiketi (üst sınırlı)
        var labelW = new int[cols];
        if (!labelTop)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!e.Visible || e.Kind != FormEntryKind.Field) continue;
                labelW[colOf[i]] = Math.Max(labelW[colOf[i]], Math.Min(e.LabelTextWidth, m.MaxLabelWidth));
            }
        }

        // 3) geometri
        var res = new FormLayoutResult { Entries = new FormEntryLayout?[entries.Count], Columns = cols, LabelWidths = labelW };
        int y = m.Padding.Top;
        FormEntryKind? prev = null;
        int prevSlack = 0;
        foreach (var row in rows)
        {
            var first = entries[row[0]];
            if (prev != null)
            {
                if (prev == FormEntryKind.Group && first.Kind != FormEntryKind.Group) y += m.GroupBodyGap; // daralmış grubun ardından gelen grup normal aralıkla ayrılır
                else y += m.RowGap - Math.Min(prevSlack, m.RowGap * 2 / 3) + (first.Kind == FormEntryKind.Group ? m.GroupTopGap : 0);
            }
            int rowH = 0;
            int rowSlack = first.Kind == FormEntryKind.Field ? int.MaxValue : 0;
            foreach (int i in row)
            {
                var e = entries[i];
                var l = new FormEntryLayout { Row = rowOf[i], Column = colOf[i] };
                int h;
                switch (e.Kind)
                {
                    case FormEntryKind.Field:
                        h = PlaceField(e, l, y, colX, colW, labelW, cols, labelTop, m);
                        break;
                    case FormEntryKind.Group:
                        h = m.GroupHeight;
                        l.Bounds = new Rectangle(left, y, avail, h);
                        break;
                    case FormEntryKind.Separator:
                        h = m.SeparatorHeight;
                        l.Bounds = new Rectangle(left, y, avail, h);
                        break;
                    case FormEntryKind.Spacer:
                        h = m.SpacerHeight;
                        l.Bounds = new Rectangle(left, y, avail, h);
                        break;
                    default:
                        h = PlaceRow(e, l, y, left, avail, m);
                        break;
                }
                res.Entries[i] = l;
                if (e.Kind == FormEntryKind.Field) rowSlack = Math.Min(rowSlack, e.HintHeight > 0 ? 0 : e.BottomSlack);
                rowH = Math.Max(rowH, h);
            }
            y += rowH;
            prev = first.Kind;
            prevSlack = rowSlack == int.MaxValue ? 0 : rowSlack;
        }
        res.ContentHeight = y + m.Padding.Bottom;
        return res;
    }

    static int PlaceField(FormEntry e, FormEntryLayout l, int y, int[] colX, int[] colW, int[] labelW, int cols, bool labelTop, FormMetrics m)
    {
        int c = l.Column;
        int span = MathX.Clamp(e.Span, 1, cols);
        int x0 = colX[c];
        int w = colX[c + span - 1] + colW[c + span - 1] - x0;
        int ex, ey, ew, labelBlock;
        if (labelTop)
        {
            labelBlock = m.TopLabelHeight + m.TopLabelGap;
            l.Label = new Rectangle(x0, y, w, m.TopLabelHeight);
            ex = x0; ew = w; ey = y + labelBlock;
        }
        else
        {
            labelBlock = 0;
            int lw = labelW[c];
            ex = x0 + lw + (lw > 0 ? m.LabelGap : 0);
            ew = Math.Max(0, w - (ex - x0));
            ey = y;
            l.Label = new Rectangle(x0, y, lw, Math.Max(e.FirstLineHeight, 0));
        }
        l.Editor = new Rectangle(ex, ey, ew, e.EditorHeight);
        l.Hint = e.HintHeight > 0 ? new Rectangle(ex, ey + e.EditorHeight, ew, e.HintHeight) : Rectangle.Empty;
        int h = labelBlock + e.EditorHeight + e.HintHeight;
        l.Bounds = new Rectangle(x0, y, w, h);
        return h;
    }

    static int PlaceRow(FormEntry e, FormEntryLayout l, int y, int left, int avail, FormMetrics m)
    {
        int n = e.ChildSizes.Length;
        int h = 0;
        foreach (var s in e.ChildSizes) h = Math.Max(h, s.Height);
        l.Bounds = new Rectangle(left, y, avail, h);
        var rects = new Rectangle[n];
        if (n > 0)
        {
            if (e.RightAlign)
            {
                int x = left + avail;
                for (int i = n - 1; i >= 0; i--)
                {
                    var s = e.ChildSizes[i];
                    x -= s.Width;
                    rects[i] = new Rectangle(x, y + (h - s.Height) / 2, s.Width, s.Height);
                    x -= m.ChildGap;
                }
            }
            else
            {
                int each = Math.Max(0, (avail - (n - 1) * m.ChildGap) / n);
                for (int i = 0; i < n; i++)
                {
                    var s = e.ChildSizes[i];
                    int cw = i == n - 1 ? Math.Max(0, avail - (n - 1) * (each + m.ChildGap)) : each;
                    rects[i] = new Rectangle(left + i * (each + m.ChildGap), y + (h - s.Height) / 2, cw, s.Height);
                }
            }
        }
        l.Children = rects;
        return h;
    }
}
