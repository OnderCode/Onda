using System.Globalization;
using System.Text;

namespace Onda;

/// <summary>
/// Basit RTF → HTML çevirici (<see cref="OndaRichTextEditor.Html"/> ve <see cref="OndaRichTextEditor.RtfToHtml"/> için).
/// Desteklenen: paragraf (&lt;p&gt;), satır sonu (&lt;br&gt;), kalın, italik, altı çizili, üstü çizili, yazı rengi, yazı boyutu (belge varsayılanından farklıysa),
/// paragraf hizalama, madde işaretli liste (&lt;ul&gt;/&lt;li&gt;), Unicode ve kod sayfası karakterleri.
/// Desteklenmeyen (atlanır): yazı tipi ailesi, tablo, resim, numaralı liste, girinti, köprü hedefi (metin kalır), yazı rengi dışındaki renkler (arka plan vb.).
/// </summary>
internal static class RtfHtmlConverter
{
    sealed class Run
    {
        public string Text = "";
        public bool Bold, Italic, Underline, Strike;
        public int Color;        // renk tablosu sırası (0 = otomatik)
        public int Size;         // yarım punto
        public bool SameFormat(State s) => Bold == s.Bold && Italic == s.Italic && Underline == s.Underline && Strike == s.Strike && Color == s.Color && Size == s.Size;
    }

    sealed class Para
    {
        public List<Run> Runs = new();
        public bool Bullet;
        public char Align = 'l';
    }

    struct State
    {
        public bool Bold, Italic, Underline, Strike, Skip, ColorTable;
        public int Color, Size, Font;
    }

    static RtfHtmlConverter()
    {
#if !NETFRAMEWORK
        // 1252/1254 gibi kod sayfaları .NET Core'da kayıt gerektirir
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
#endif
    }

    /// <summary>RTF yazı tipi karakter kümesi (\fcharset) → Windows kod sayfası.</summary>
    static int CodePageOf(int charset) => charset switch
    {
        162 => 1254, 238 => 1250, 204 => 1251, 161 => 1253, 177 => 1255, 178 => 1256, 186 => 1257, 163 => 1258,
        222 => 874, 128 => 932, 134 => 936, 136 => 950, 129 => 949, 130 => 1361, 77 => 10000, _ => 0,
    };

    static Encoding Enc(int codePage, Encoding fallback)
    {
        if (codePage <= 0) return fallback;
        try { return Encoding.GetEncoding(codePage); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { return fallback; }
    }

    public static string Convert(string? rtf) => Convert(rtf, null);

    /// <summary>RTF'yi HTML'e çevirir. <paramref name="defaultColor"/> verilirse bu renkteki yazı "renksiz" sayılır (düzenleyicinin tema yazı rengi).</summary>
    public static string Convert(string? rtf, Color? defaultColor)
    {
        if (string.IsNullOrEmpty(rtf) || !rtf!.TrimStart().StartsWith("{\\rtf", StringComparison.Ordinal)) return "";

        var paras = new List<Para>();
        var cur = new Para();
        var colors = new List<Color?>();
        int r = 0, g = 0, b = 0; bool haveRgb = false;
        var stack = new Stack<State>();
        var st = new State { Size = 24 };
        int uc = 1, pendingSkip = 0, baseSize = -1;
        Encoding enc = Encoding.GetEncoding(1252);
        var fontCp = new Dictionary<int, int>();
        char align = 'l';
        bool bullet = false;

        void AddText(string t)
        {
            if (t.Length == 0 || st.Skip || st.ColorTable) return;
            if (baseSize < 0) baseSize = st.Size;
            if (cur.Runs.Count > 0 && cur.Runs[cur.Runs.Count - 1].SameFormat(st)) { cur.Runs[cur.Runs.Count - 1].Text += t; return; }
            cur.Runs.Add(new Run { Text = t, Bold = st.Bold, Italic = st.Italic, Underline = st.Underline, Strike = st.Strike, Color = st.Color, Size = st.Size });
        }

        void EndPara()
        {
            cur.Bullet = bullet;
            cur.Align = align;
            paras.Add(cur);
            cur = new Para();
            bullet = false;
        }

        void PushColor()
        {
            colors.Add(haveRgb ? Color.FromArgb(r, g, b) : null);
            r = g = b = 0; haveRgb = false;
        }

        int i = 0, n = rtf.Length;
        while (i < n)
        {
            char c = rtf[i];
            switch (c)
            {
                case '{':
                    stack.Push(st); i++;
                    break;
                case '}':
                    if (st.ColorTable && colors.Count >= 0 && haveRgb) PushColor();
                    if (stack.Count > 0) st = stack.Pop();
                    i++;
                    break;
                case '\r':
                case '\n':
                    i++;
                    break;
                case ';':
                    if (st.ColorTable) PushColor();
                    else if (pendingSkip > 0) pendingSkip--;
                    else AddText(";");
                    i++;
                    break;
                case '\\':
                    i++;
                    if (i >= n) break;
                    char d = rtf[i];
                    if (d == '\\' || d == '{' || d == '}')
                    {
                        if (pendingSkip > 0) pendingSkip--; else AddText(d.ToString());
                        i++;
                    }
                    else if (d == '\'')
                    {
                        int v = 0;
                        if (i + 2 < n && int.TryParse(rtf.Substring(i + 1, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v))
                        {
                            i += 3;
                            if (pendingSkip > 0) pendingSkip--;
                            else AddText((fontCp.TryGetValue(st.Font, out int fcp) ? Enc(fcp, enc) : enc).GetString(new[] { (byte)v }));
                        }
                        else i++;
                    }
                    else if (d == '*') { st.Skip = true; i++; }
                    else if (d == '~') { if (pendingSkip > 0) pendingSkip--; else AddText(" "); i++; }
                    else if (d == '_') { AddText("-"); i++; }
                    else if (d == '-' || d == ':' || d == '|') i++;
                    else if (d == '\r' || d == '\n') { EndPara(); i++; }
                    else if (char.IsLetter(d))
                    {
                        int s = i;
                        while (i < n && char.IsLetter(rtf[i]) && rtf[i] < 128) i++;
                        string word = rtf.Substring(s, i - s);
                        int sign = 1, num = 0; bool hasNum = false;
                        if (i < n && rtf[i] == '-') { sign = -1; i++; }
                        while (i < n && rtf[i] >= '0' && rtf[i] <= '9') { num = num * 10 + (rtf[i] - '0'); hasNum = true; i++; if (num > 10_000_000) break; }
                        num *= sign;
                        if (i < n && rtf[i] == ' ') i++;

                        switch (word)
                        {
                            case "ansicpg":
                                try { enc = Encoding.GetEncoding(num); } catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { enc = Encoding.GetEncoding(1252); }
                                break;
                            case "uc": uc = Math.Max(0, num); break;
                            case "f": st.Font = num; break;
                            case "fcharset": { int cp = CodePageOf(num); if (cp > 0) fontCp[st.Font] = cp; break; }
                            case "fonttbl": case "stylesheet": case "info": case "pict": case "object": case "header": case "footer":
                            case "headerl": case "headerr": case "headerf": case "footerl": case "footerr": case "footerf": case "footnote":
                            case "generator": case "themedata": case "colorschememapping": case "listtable": case "listoverridetable":
                            case "rsidtbl": case "latentstyles": case "datastore": case "xmlnstbl": case "fldinst": case "filetbl": case "revtbl":
                            case "pgptbl": case "mmathPr": case "wgrffmtfilter": case "defchp": case "defpap":
                                st.Skip = true; break;
                            case "pntext": bullet = true; st.Skip = true; break;
                            case "pn": st.Skip = true; break;
                            case "pnlvlblt": bullet = true; break;
                            case "colortbl": st.ColorTable = true; r = g = b = 0; haveRgb = false; break;
                            case "red": if (st.ColorTable) { r = MathX.Clamp(num, 0, 255); haveRgb = true; } break;
                            case "green": if (st.ColorTable) { g = MathX.Clamp(num, 0, 255); haveRgb = true; } break;
                            case "blue": if (st.ColorTable) { b = MathX.Clamp(num, 0, 255); haveRgb = true; } break;
                            case "pard": bullet = false; align = 'l'; break;
                            case "ql": align = 'l'; break;
                            case "qc": align = 'c'; break;
                            case "qr": align = 'r'; break;
                            case "qj": align = 'j'; break;
                            case "plain": st.Bold = st.Italic = st.Underline = st.Strike = false; st.Color = 0; break;
                            case "b": st.Bold = !hasNum || num != 0; break;
                            case "i": st.Italic = !hasNum || num != 0; break;
                            case "ul": case "uld": case "uldb": case "ulth": case "ulw": case "ulwave": case "uldash": case "uldashd": case "ulldash": case "ulhwave":
                                st.Underline = !hasNum || num != 0; break;
                            case "ulnone": st.Underline = false; break;
                            case "strike": case "striked": st.Strike = !hasNum || num != 0; break;
                            case "cf": st.Color = Math.Max(0, num); break;
                            case "fs": if (num > 0) st.Size = num; break;
                            case "par": if (!st.Skip) EndPara(); break;
                            case "line": AddText("\n"); break;
                            case "tab": AddText("\t"); break;
                            case "bullet": AddText("•"); break;
                            case "endash": AddText("–"); break;
                            case "emdash": AddText("—"); break;
                            case "lquote": AddText("‘"); break;
                            case "rquote": AddText("’"); break;
                            case "ldblquote": AddText("“"); break;
                            case "rdblquote": AddText("”"); break;
                            case "emspace": case "enspace": AddText(" "); break;
                            case "u":
                                {
                                    int cp = num < 0 ? num + 65536 : num;
                                    if (pendingSkip > 0) pendingSkip--;
                                    AddText(((char)cp).ToString());
                                    pendingSkip = uc;
                                    break;
                                }
                        }
                    }
                    else i++;
                    break;
                default:
                    if (pendingSkip > 0) { pendingSkip--; i++; break; }
                    if (st.Skip || st.ColorTable) { i++; break; }
                    {
                        int s = i;
                        while (i < n && rtf[i] != '\\' && rtf[i] != '{' && rtf[i] != '}' && rtf[i] != '\r' && rtf[i] != '\n' && rtf[i] != ';') i++;
                        AddText(rtf.Substring(s, i - s));
                    }
                    break;
            }
        }
        if (cur.Runs.Count > 0) EndPara();
        if (baseSize < 0) baseSize = 24;
        return Render(paras, colors, baseSize, defaultColor);
    }

    static string Render(List<Para> paras, List<Color?> colors, int baseSize, Color? defaultColor)
    {
        var sb = new StringBuilder();
        bool inList = false;
        foreach (var p in paras)
        {
            if (p.Bullet && !inList) { sb.Append("<ul>"); inList = true; }
            else if (!p.Bullet && inList) { sb.Append("</ul>"); inList = false; }

            if (p.Bullet) sb.Append("<li>");
            else
            {
                sb.Append("<p");
                if (p.Align == 'c') sb.Append(" style=\"text-align:center\"");
                else if (p.Align == 'r') sb.Append(" style=\"text-align:right\"");
                else if (p.Align == 'j') sb.Append(" style=\"text-align:justify\"");
                sb.Append('>');
            }

            if (p.Runs.Count == 0) sb.Append("<br>");
            foreach (var run in p.Runs) RenderRun(sb, run, colors, baseSize, defaultColor);

            sb.Append(p.Bullet ? "</li>" : "</p>");
        }
        if (inList) sb.Append("</ul>");
        return sb.ToString();
    }

    static void RenderRun(StringBuilder sb, Run run, List<Color?> colors, int baseSize, Color? defaultColor)
    {
        string style = "";
        if (run.Color > 0 && run.Color < colors.Count && colors[run.Color] is Color col && !(defaultColor is Color dc && dc.R == col.R && dc.G == col.G && dc.B == col.B))
            style += "color:#" + col.R.ToString("x2") + col.G.ToString("x2") + col.B.ToString("x2") + ";";
        if (run.Size != baseSize && run.Size > 0)
            style += "font-size:" + (run.Size / 2f).ToString("0.#", CultureInfo.InvariantCulture) + "pt;";
        if (style.Length > 0) sb.Append("<span style=\"").Append(style).Append("\">");
        if (run.Bold) sb.Append("<strong>");
        if (run.Italic) sb.Append("<em>");
        if (run.Underline) sb.Append("<u>");
        if (run.Strike) sb.Append("<s>");
        Escape(sb, run.Text);
        if (run.Strike) sb.Append("</s>");
        if (run.Underline) sb.Append("</u>");
        if (run.Italic) sb.Append("</em>");
        if (run.Bold) sb.Append("</strong>");
        if (style.Length > 0) sb.Append("</span>");
    }

    static void Escape(StringBuilder sb, string text)
    {
        foreach (char c in text)
        {
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case ' ': sb.Append("&nbsp;"); break;
                case '\n': sb.Append("<br>"); break;
                case '\t': sb.Append("&emsp;"); break;
                default: sb.Append(c); break;
            }
        }
    }
}
