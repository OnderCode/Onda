using System.ComponentModel;
using System.Text;

namespace Onda;

/// <summary>Metne eklenmiş bir etiket (@kişi, #kayıt): tetik karakteri, kayıt kimliği, görünen ad ve metindeki yeri.</summary>
public sealed class OndaMention
{
    /// <summary>Etiketi oluşturur.</summary>
    public OndaMention(char trigger, string id, string text, int start, int length)
    {
        Trigger = trigger; Id = id ?? ""; Text = text ?? ""; Start = start; Length = length;
    }

    /// <summary>Etiketi başlatan karakter ('@', '#').</summary>
    public char Trigger { get; }

    /// <summary>Etiketlenen kişinin/kaydın kimliği.</summary>
    public string Id { get; }

    /// <summary>Görünen ad (tetik karakteri olmadan).</summary>
    public string Text { get; }

    /// <summary><see cref="OndaMentionBox.PlainText"/> içindeki başlangıç konumu.</summary>
    public int Start { get; }

    /// <summary>Metindeki uzunluk (tetik karakteri dahil).</summary>
    public int Length { get; }

    /// <summary>Metinde göründüğü hâli ("@Ayşe Demir").</summary>
    public string Display => Trigger + Text;

    /// <inheritdoc />
    public override string ToString() => Display;
}

/// <summary>Etiket önerisi: kişi ya da kayıt.</summary>
public sealed class OndaMentionItem
{
    /// <summary>Boş öneri oluşturur.</summary>
    public OndaMentionItem() { }

    /// <summary>Öneriyi kimliği, adı, alt yazısı ve ikonuyla oluşturur.</summary>
    public OndaMentionItem(string id, string text, string subtitle = "", string icon = "")
    {
        Id = id ?? ""; Text = text ?? ""; Subtitle = subtitle ?? ""; Icon = icon ?? "";
    }

    /// <summary>Kimlik (markup'ta saklanır).</summary>
    public string Id { get; set; } = "";

    /// <summary>Görünen ad; etikette tetik karakterinden sonra yazılır.</summary>
    public string Text { get; set; } = "";

    /// <summary>Adın altında silik görünen açıklama (departman, kayıt durumu).</summary>
    public string Subtitle { get; set; } = "";

    /// <summary>Segoe Fluent ikon glifi. Boşsa kişi gibi avatar (baş harfler ya da <see cref="Image"/>) çizilir.</summary>
    public string Icon { get; set; } = "";

    /// <summary>Avatar fotoğrafı (isteğe bağlı).</summary>
    public Image? Image { get; set; }

    /// <summary>Uygulamanın öneriye bağladığı veri.</summary>
    public object? Tag { get; set; }
}

/// <summary>Etiket eklenince.</summary>
public sealed class OndaMentionEventArgs : EventArgs
{
    /// <summary>Olay verisini oluşturur.</summary>
    public OndaMentionEventArgs(OndaMention mention) { Mention = mention; }

    /// <summary>Eklenen etiket.</summary>
    public OndaMention Mention { get; }
}

/// <summary>Gönderilen yorum.</summary>
public sealed class OndaMentionSubmitEventArgs : EventArgs
{
    /// <summary>Olay verisini oluşturur.</summary>
    public OndaMentionSubmitEventArgs(string plainText, string markup, IReadOnlyList<OndaMention> mentions)
    {
        PlainText = plainText; Markup = markup; Mentions = mentions;
    }

    /// <summary>Etiketlerin görünen adlarıyla düz metin.</summary>
    public string PlainText { get; }

    /// <summary>Etiketleri "@[Ad](u:id)" biçiminde taşıyan metin (saklamak için).</summary>
    public string Markup { get; }

    /// <summary>Metindeki etiketler.</summary>
    public IReadOnlyList<OndaMention> Mentions { get; }
}

/// <summary>Belgedeki bir etiket aralığı (düz metin içinde tetik + ad olarak durur).</summary>
internal sealed class MentionSpan
{
    public char Trigger; public string Id = ""; public string Label = ""; public int Start, Length;
    public int End => Start + Length;
    public MentionSpan Clone() => new() { Trigger = Trigger, Id = Id, Label = Label, Start = Start, Length = Length };
}

/// <summary>Metin + etiket aralıkları. Etiket bölünmez: onunla çakışan her düzenleme etiketi bütünüyle siler.</summary>
internal sealed class MentionDoc
{
    public string Text { get; private set; } = "";
    public List<MentionSpan> Spans { get; } = new();

    public void Set(string text, IEnumerable<MentionSpan> spans)
    {
        Text = text ?? "";
        Spans.Clear();
        foreach (var s in spans) Spans.Add(s);
    }

    public MentionSpan? SpanContaining(int index) { foreach (var s in Spans) if (index > s.Start && index < s.End) return s; return null; }
    public MentionSpan? SpanEndingAt(int index) { foreach (var s in Spans) if (s.End == index) return s; return null; }
    public MentionSpan? SpanStartingAt(int index) { foreach (var s in Spans) if (s.Start == index) return s; return null; }

    /// <summary>Etiketin içine düşen konumu en yakın kenara çeker.</summary>
    public int Snap(int index, bool forward)
    {
        index = MathX.Clamp(index, 0, Text.Length);
        var s = SpanContaining(index);
        return s == null ? index : forward ? s.End : s.Start;
    }

    /// <summary>[start, start+len) aralığını <paramref name="insert"/> ile değiştirir; çakışan etiketler bütünüyle silinir. Yeni imleç konumunu döner.</summary>
    public int Replace(int start, int len, string insert)
    {
        start = MathX.Clamp(start, 0, Text.Length);
        int end = MathX.Clamp(start + Math.Max(0, len), start, Text.Length);
        insert ??= "";
        if (len <= 0)
        {
            start = end = Snap(start, true);
        }
        else
        {
            foreach (var s in Spans)
            {
                if (s.End > start && s.Start < end) { start = Math.Min(start, s.Start); end = Math.Max(end, s.End); }
            }
        }
        int removed = end - start;
        Spans.RemoveAll(s => s.End > start && s.Start < end && removed > 0);
        int delta = insert.Length - removed;
        foreach (var s in Spans) if (s.Start >= end) s.Start += delta;
        Text = Text.Substring(0, start) + insert + Text.Substring(end);
        return start + insert.Length;
    }

    /// <summary>[start, start+len) aralığını bir etiketle (ve ardından bir boşlukla) değiştirir; imleci döner.</summary>
    public int ReplaceWithMention(int start, int len, char trigger, string id, string label, bool trailingSpace = true)
    {
        string disp = trigger + label;
        int caret = Replace(start, len, disp);
        int s0 = caret - disp.Length;
        Spans.Add(new MentionSpan { Trigger = trigger, Id = id, Label = label, Start = s0, Length = disp.Length });
        Spans.Sort((a, b) => a.Start.CompareTo(b.Start));
        if (trailingSpace && !(caret < Text.Length && Text[caret] == ' ')) caret = Replace(caret, 0, " ");
        else if (trailingSpace) caret++;
        return caret;
    }

    public MentionDoc Clone()
    {
        var d = new MentionDoc();
        d.Set(Text, Spans.Select(s => s.Clone()));
        return d;
    }
}

/// <summary>Etiketleme kutusunun arayüzsüz mantığı: tetik bulma, markup, kelime sınırları, yerleşim.</summary>
internal static class MentionLogic
{
    internal readonly record struct Trigger(int Index, char Char, string Query);

    /// <summary>İmleçten geriye bakıp "@ali" gibi yazılmakta olan etiketi bulur. Tetik satır başında ya da boşluktan sonra olmalı (e-posta adresi tetiklemez).</summary>
    internal static Trigger? FindTrigger(string text, int caret, ICollection<char> triggers, IReadOnlyList<MentionSpan> spans, int maxQuery = 30)
    {
        caret = MathX.Clamp(caret, 0, text.Length);
        int spaces = 0;
        for (int i = caret - 1; i >= 0 && caret - i <= maxQuery + 1; i--)
        {
            char c = text[i];
            if (c == '\n') return null;
            if (triggers.Contains(c))
            {
                bool inSpan = false;
                foreach (var s in spans) if (i >= s.Start && i < s.End) { inSpan = true; break; }
                if (inSpan) return null;
                if (i > 0 && !char.IsWhiteSpace(text[i - 1])) return null;
                return new Trigger(i, c, text.Substring(i + 1, caret - i - 1));
            }
            if (c == ' ' && ++spaces > 1) return null;
            foreach (var s in spans) if (i >= s.Start && i < s.End) return null;
        }
        return null;
    }

    /// <summary>İmleçten önceki kelimenin başı (Ctrl+Backspace, Ctrl+←).</summary>
    internal static int PrevWord(string t, int i)
    {
        i = MathX.Clamp(i, 0, t.Length);
        while (i > 0 && char.IsWhiteSpace(t[i - 1])) i--;
        while (i > 0 && !char.IsWhiteSpace(t[i - 1])) i--;
        return i;
    }

    /// <summary>İmleçten sonraki kelimenin sonu (Ctrl+Delete, Ctrl+→).</summary>
    internal static int NextWord(string t, int i)
    {
        i = MathX.Clamp(i, 0, t.Length);
        while (i < t.Length && !char.IsWhiteSpace(t[i])) i++;
        while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
        return i;
    }

    static string KindOf(char trigger) => trigger == '@' ? "u" : trigger == '#' ? "r" : "x";

    static void Esc(StringBuilder sb, string s, bool inner)
    {
        foreach (char c in s)
        {
            if (c == '\\' || (inner && (c == ']' || c == ')'))) sb.Append('\\');
            sb.Append(c);
        }
    }

    /// <summary>Düz metin + etiketler → "@[Ad](u:id)" biçimli metin. Düz metindeki ters bölü ve "[" öncesi karakter kaçırılır.</summary>
    internal static string ToMarkup(string text, IReadOnlyList<MentionSpan> spans)
    {
        var sb = new StringBuilder();
        int i = 0, si = 0;
        var ordered = spans.OrderBy(s => s.Start).ToList();
        while (i < text.Length)
        {
            if (si < ordered.Count && ordered[si].Start == i)
            {
                var s = ordered[si++];
                sb.Append(s.Trigger).Append('[');
                Esc(sb, s.Label, true);
                sb.Append("](").Append(KindOf(s.Trigger)).Append(':');
                Esc(sb, s.Id, true);
                sb.Append(')');
                i = s.End;
                continue;
            }
            char c = text[i];
            if (c == '\\') sb.Append('\\');
            else if (i + 1 < text.Length && text[i + 1] == '[' && !char.IsWhiteSpace(c)) sb.Append('\\');
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    /// <summary>"@[Ad](u:id)" biçimli metni düz metin ve etiket aralıklarına çözer. Bozuk kalıplar düz metin sayılır.</summary>
    internal static (string Text, List<MentionSpan> Spans) ParseMarkup(string? markup)
    {
        var text = new StringBuilder();
        var spans = new List<MentionSpan>();
        string m = markup ?? "";
        int n = m.Length, i = 0;
        while (i < n)
        {
            char c = m[i];
            if (c == '\\' && i + 1 < n) { text.Append(m[i + 1]); i += 2; continue; }
            if (i + 1 < n && m[i + 1] == '[' && !char.IsWhiteSpace(c) && c != '\\' && TryChip(m, i, out var label, out var id, out int next))
            {
                spans.Add(new MentionSpan { Trigger = c, Id = id, Label = label, Start = text.Length, Length = label.Length + 1 });
                text.Append(c).Append(label);
                i = next;
                continue;
            }
            text.Append(c);
            i++;
        }
        return (text.ToString(), spans);
    }

    static bool TryChip(string m, int at, out string label, out string id, out int next)
    {
        label = id = ""; next = at;
        int i = at + 2, n = m.Length;
        var sb = new StringBuilder();
        while (i < n && m[i] != ']') { if (m[i] == '\\' && i + 1 < n) i++; sb.Append(m[i]); i++; }
        if (i >= n || i + 1 >= n || m[i + 1] != '(') return false;
        label = sb.ToString();
        i += 2;
        int colon = i;
        while (colon < n && char.IsLetter(m[colon])) colon++;
        if (colon == i || colon >= n || m[colon] != ':') return false;
        i = colon + 1;
        sb.Clear();
        while (i < n && m[i] != ')') { if (m[i] == '\\' && i + 1 < n) i++; sb.Append(m[i]); i++; }
        if (i >= n) return false;
        id = sb.ToString();
        next = i + 1;
        return label.Length > 0;
    }

    // ---------------- Yerleşim ----------------

    internal sealed class Piece
    {
        public int Start, End, X, W;
        public bool Chip;
        public MentionSpan? Span;
    }

    internal sealed class Line
    {
        public int Start, End;       // End: satır sonu (yeni satır karakteri hariç)
        public bool Hard;            // satır "\n" ile mi bitiyor
        public List<Piece> Pieces = new();
    }

    /// <summary>Metni sarılmış satırlara böler. <paramref name="measure"/>(metin, etiketMi) genişliği piksel döner; etiketin genişliği <paramref name="chipPad"/>*2 artar.</summary>
    internal static List<Line> Layout(string text, IReadOnlyList<MentionSpan> spans, int maxWidth, Func<string, bool, int> measure, int chipPad, int chipGap)
    {
        var lines = new List<Line>();
        var byStart = new Dictionary<int, MentionSpan>();
        foreach (var s in spans) byStart[s.Start] = s;
        maxWidth = Math.Max(20, maxWidth);

        int pos = 0;
        while (true)
        {
            int nl = text.IndexOf('\n', pos);
            int paraEnd = nl < 0 ? text.Length : nl;
            LayoutParagraph(text, pos, paraEnd, nl >= 0, byStart, maxWidth, measure, chipPad, chipGap, lines);
            if (nl < 0) break;
            pos = nl + 1;
        }
        return lines;
    }

    static void LayoutParagraph(string t, int s, int e, bool hard, Dictionary<int, MentionSpan> byStart, int maxW,
        Func<string, bool, int> measure, int chipPad, int chipGap, List<Line> lines)
    {
        var line = new Line { Start = s, End = s };
        lines.Add(line);
        int x = 0, i = s;
        while (i < e)
        {
            Piece p;
            if (byStart.TryGetValue(i, out var span) && span.End <= e)
            {
                int w = measure(t.Substring(i, span.Length), true) + chipPad * 2;
                p = new Piece { Start = i, End = span.End, W = w, Chip = true, Span = span };
                i = span.End;
                if (x > 0 && x + w > maxW) { line = NewLine(lines, p.Start); x = 0; }
                p.X = x; line.Pieces.Add(p); line.End = p.End; x += w + chipGap;
                continue;
            }
            int j = i;
            while (j < e && t[j] != ' ' && !byStart.ContainsKey(j)) j++;
            int wordEnd = j;
            while (j < e && t[j] == ' ' && !byStart.ContainsKey(j)) j++;
            int ww = measure(t.Substring(i, wordEnd - i), false);
            if (x > 0 && x + ww > maxW) { line = NewLine(lines, i); x = 0; }
            if (ww <= maxW)
            {
                int full = j > wordEnd ? measure(t.Substring(i, j - i), false) : ww;
                p = new Piece { Start = i, End = j, X = x, W = full };
                line.Pieces.Add(p); line.End = j; x += full;
                i = j;
                continue;
            }
            // tek başına sığmayan uzun kelime: karakter karakter böl
            int k = i;
            while (k < wordEnd)
            {
                int c = k + 1;
                while (c < wordEnd && x + measure(t.Substring(k, c + 1 - k), false) <= maxW) c++;
                int cw = measure(t.Substring(k, c - k), false);
                if (x > 0 && x + cw > maxW) { line = NewLine(lines, k); x = 0; continue; }
                p = new Piece { Start = k, End = c, X = x, W = cw };
                line.Pieces.Add(p); line.End = c; x += cw;
                k = c;
                if (k < wordEnd) { line = NewLine(lines, k); x = 0; }
            }
            if (j > wordEnd)
            {
                int sw = measure(t.Substring(wordEnd, j - wordEnd), false);
                line.Pieces.Add(new Piece { Start = wordEnd, End = j, X = x, W = sw }); line.End = j; x += sw;
            }
            i = j;
        }
        line.End = Math.Max(line.End, e);
        line.Hard = hard;
        // Not: son satırın End'i paragraf sonudur
        if (lines.Count > 0) lines[lines.Count - 1].End = e;
        lines[lines.Count - 1].Hard = hard;
    }

    static Line NewLine(List<Line> lines, int start)
    {
        var l = new Line { Start = start, End = start };
        lines.Add(l);
        return l;
    }

    /// <summary>İmleç konumunun satırı: sarma sınırındaki konum <paramref name="preferPrev"/> değilse sonraki satıra aittir.</summary>
    internal static int LineOf(IReadOnlyList<Line> lines, int index, bool preferPrev = false)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            bool last = i == lines.Count - 1;
            if (index < l.End) return i;
            if (index == l.End)
            {
                if (last) return i;
                var nx = lines[i + 1];
                if (nx.Start != l.End) return i;     // yeni satır karakteri arada (sert kırılma)
                return preferPrev ? i : i + 1;
            }
        }
        return Math.Max(0, lines.Count - 1);
    }

    /// <summary>Satır içinde <paramref name="index"/> konumunun x'i.</summary>
    internal static int CaretX(Line line, int index, string text, Func<string, bool, int> measure)
    {
        foreach (var p in line.Pieces)
        {
            if (index < p.Start || index > p.End) continue;
            if (p.Chip) return index == p.Start ? p.X : p.X + p.W;
            if (index == p.Start) return p.X;
            if (index == p.End) return p.X + p.W;
            return p.X + measure(text.Substring(p.Start, index - p.Start), false);
        }
        if (line.Pieces.Count == 0) return 0;
        var lp = line.Pieces[line.Pieces.Count - 1];
        return index <= line.Start ? 0 : lp.X + lp.W;
    }

    /// <summary>Satırda x piksel konumuna en yakın metin indeksi (etiket içinde kenara yapışır).</summary>
    internal static int IndexAt(Line line, int x, string text, Func<string, bool, int> measure)
    {
        if (line.Pieces.Count == 0 || x <= 0) return line.Start;
        foreach (var p in line.Pieces)
        {
            if (x >= p.X + p.W) continue;
            if (p.Chip) return x < p.X + p.W / 2 ? p.Start : p.End;
            int prev = p.X;
            for (int i = p.Start + 1; i <= p.End; i++)
            {
                int cx = p.X + (i == p.End ? p.W : measure(text.Substring(p.Start, i - p.Start), false));
                if (x < (prev + cx) / 2) return i - 1;
                prev = cx;
            }
            return p.End;
        }
        var last = line.Pieces[line.Pieces.Count - 1];
        return line.End;
    }
}
