using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Onda.DocGen;

/// <summary>
/// docs/*.md kılavuzundan, internetsiz de açılan HTML kılavuz üretir (indirilen zip'e ve siteye konur).
/// Kullanım: dotnet run --project tools/Onda.DocGen -c Release -- --html çıktı-klasörü
/// </summary>
static partial class Html
{
    static readonly MarkdownPipeline Pipe = new MarkdownPipelineBuilder().UsePipeTables().UseAutoLinks().Build();

    sealed record Page(string Source, string Target, bool English, string Title, MarkdownDocument Doc);

    public static int Run(string root, string outDir)
    {
        string docs = Path.Combine(root, "docs");
        outDir = Path.GetFullPath(outDir);
        Directory.CreateDirectory(outDir);
        if (Directory.EnumerateFileSystemEntries(outDir).Any()) { Console.Error.WriteLine("Klasör boş değil: " + outDir); return 1; }

        var files = Directory.GetFiles(docs, "*.md", SearchOption.AllDirectories).Select(f => (Path: f, Rel: Path.GetRelativePath(docs, f).Replace('\\', '/'))).ToList();
        files.Add((Path.Combine(root, "CHANGELOG.md"), "surum-notlari.md"));
        var pages = new List<Page>();
        foreach (var (path, rel) in files)
        {
            var doc = Markdown.Parse(File.ReadAllText(path), Pipe);
            string title = doc.Descendants<HeadingBlock>().FirstOrDefault(h => h.Level == 1) is { } h1 ? Plain(h1.Inline) : rel.StartsWith("en/") ? "Onda guide" : "Onda kılavuzu";
            pages.Add(new Page(rel, Target(rel), rel.StartsWith("en/"), title, doc));
        }

        var known = pages.Select(p => p.Target).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var anchors = pages.ToDictionary(p => p.Target, p => SetAnchors(p.Doc), StringComparer.OrdinalIgnoreCase);
        var broken = new List<string>();
        foreach (var p in pages)
        {
            string file = Path.Combine(outDir, p.Target);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            FixLinks(p, known, anchors, docs, broken);
            File.WriteAllText(file, Shell(p, pages), new UTF8Encoding(false));
        }
        foreach (var img in Directory.GetFiles(Path.Combine(docs, "images")))
        {
            Directory.CreateDirectory(Path.Combine(outDir, "images"));
            File.Copy(img, Path.Combine(outDir, "images", Path.GetFileName(img)));
        }
        File.Copy(Path.Combine(root, "assets", "icon.png"), Path.Combine(outDir, "onda.png"));
        File.WriteAllText(Path.Combine(outDir, "kilavuz.css"), Css);
        File.WriteAllText(Path.Combine(outDir, "kilavuz.js"), Js);
        foreach (bool en in new[] { false, true })
            File.WriteAllText(Path.Combine(outDir, en ? "ara-en.js" : "ara-tr.js"), "window.ONDA_ARA=" + JsonSerializer.Serialize(pages.Where(p => p.English == en || p.Source.StartsWith("api/")).SelectMany(Entries)) + ";");

        foreach (var b in broken.Distinct()) Console.Error.WriteLine("kırık bağlantı: " + b);
        Console.WriteLine($"{pages.Count} sayfa, {broken.Distinct().Count()} kırık bağlantı -> {outDir}");
        return broken.Count == 0 ? 0 : 1;
    }

    static string Target(string rel) => Regex.Replace(Regex.Replace(rel, @"README\.md$", "index.md"), @"\.md$", ".html");

    static string Plain(ContainerInline? c)
    {
        if (c == null) return "";
        var sb = new StringBuilder();
        foreach (var x in c.Descendants())
            if (x is LiteralInline l) sb.Append(l.Content); else if (x is CodeInline code) sb.Append(code.Content);
        return sb.ToString();
    }

    /// <summary>GitHub'ın başlık adresleriyle aynı kural: belgelerdeki #bağlantılar değişmeden çalışsın.</summary>
    static HashSet<string> SetAnchors(MarkdownDocument doc)
    {
        var used = new HashSet<string>();
        foreach (var h in doc.Descendants<HeadingBlock>())
        {
            string slug = Regex.Replace(Plain(h.Inline).Replace('İ', 'i').ToLowerInvariant(), @"[^\p{L}\p{M}\p{N}\- _]", "").Replace(' ', '-');
            string id = slug;
            for (int i = 1; !used.Add(id); i++) id = slug + "-" + i;
            h.GetAttributes().Id = id;
        }
        return used;
    }

    static void FixLinks(Page p, HashSet<string> known, Dictionary<string, HashSet<string>> anchors, string docs, List<string> broken)
    {
        foreach (var a in p.Doc.Descendants<LinkInline>().ToList())
        {
            string url = a.Url ?? "";
            if (Regex.IsMatch(url, "^[a-z]+:", RegexOptions.IgnoreCase))
            {
                if (!a.IsImage) { a.GetAttributes().AddProperty("target", "_blank"); a.GetAttributes().AddProperty("rel", "noopener"); }
                continue;
            }
            int cut = url.IndexOf('#');
            string path = cut < 0 ? url : url[..cut], hash = cut < 0 ? "" : Uri.UnescapeDataString(url[(cut + 1)..]);
            if (p.Target == "surum-notlari.html" && path.StartsWith("docs/")) path = path[5..]; // CHANGELOG depo kökünde durur
            string full = path.Length == 0 ? p.Target : Path.GetRelativePath(docs, Path.GetFullPath(Path.Combine(docs, Path.GetDirectoryName(p.Source) ?? "", path))).Replace('\\', '/');
            if (a.IsImage || path.EndsWith(".png"))
            {
                if (!File.Exists(Path.Combine(docs, full))) broken.Add(p.Source + " -> " + url);
                continue;
            }
            string target = path.Length == 0 ? p.Target : full == "../CHANGELOG.md" ? "surum-notlari.html" : Target(full);
            if (full.StartsWith("../") && target != "surum-notlari.html")
            {
                // depodaki kod ya da kural dosyası: kılavuzda karşılığı yok, düz yazı kalsın
                var text = new ContainerInline();
                foreach (var child in a.ToList()) { child.Remove(); text.AppendChild(child); }
                a.ReplaceBy(text, false);
                continue;
            }
            if (!known.Contains(target)) { broken.Add(p.Source + " -> " + url); continue; }
            if (hash.Length > 0 && !anchors[target].Contains(hash)) broken.Add(p.Source + " -> " + url);
            string up = string.Concat(Enumerable.Repeat("../", p.Target.Count(c => c == '/')));
            a.Url = (path.Length == 0 ? "" : up + target) + (hash.Length > 0 ? "#" + hash : "");
        }
    }

    /// <summary>Arama dizini: her bölüm bir satır (başlık, sayfa, adres, ilk sözcükler).</summary>
    static IEnumerable<object> Entries(Page p)
    {
        HeadingBlock? head = null;
        var text = new StringBuilder();
        object Row() => new { t = head == null ? p.Title : Plain(head.Inline), p = p.Title, u = p.Target + (head == null || head.Level == 1 ? "" : "#" + head.GetAttributes().Id), x = text.Length > 400 ? text.ToString(0, 400) : text.ToString() };
        foreach (var b in p.Doc)
        {
            if (b is HeadingBlock h && h.Level <= 3)
            {
                if (head != null || text.Length > 0) yield return Row();
                head = h; text.Clear();
            }
            else if (b is ParagraphBlock or ListBlock or Markdig.Extensions.Tables.Table && text.Length < 400)
                foreach (var leaf in b is LeafBlock lb ? [lb] : ((ContainerBlock)b).Descendants<LeafBlock>())
                {
                    text.Append(Plain(leaf.Inline)).Append(' ');
                    if (text.Length >= 400) break;
                }
        }
        if (head != null) yield return Row();
    }

    static readonly string[] OrderTr = { "index", "baslarken", "tablo", "liste-ve-form", "girisler", "kabuk-ve-gezinme", "geri-bildirim", "tema-ve-yerellestirme", "yazdirma", "ice-aktarma", "tasarimci", "gelistirici-araclari", "pro", "karsilastirma" };
    static readonly string[] OrderEn = { "index", "getting-started", "grid", "list-and-form", "inputs", "shell-and-navigation", "feedback", "theme-and-localization", "printing", "import", "designer", "developer-tools", "pro", "comparison" };

    /// <summary>Aynı sayfanın öbür dildeki karşılığı; yoksa o dilin ana sayfası.</summary>
    static string Other(Page p, List<Page> pages)
    {
        string name = Path.GetFileNameWithoutExtension(p.Target);
        var (from, to) = p.English ? (OrderEn, OrderTr) : (OrderTr, OrderEn);
        int i = p.Source.Contains("api/") ? -1 : Array.IndexOf(from, name);
        string t = (p.English ? "" : "en/") + (i < 0 ? "index" : to[i]) + ".html";
        return pages.Any(x => x.Target == t) ? t : p.English ? "index.html" : "en/index.html";
    }

    static string Shell(Page p, List<Page> pages)
    {
        bool en = p.English, api = p.Source.StartsWith("api/");
        string up = string.Concat(Enumerable.Repeat("../", p.Target.Count(c => c == '/')));
        var nav = new StringBuilder();
        void Link(string target, string title) =>
            nav.Append($"<a href=\"{up}{target}\"{(target == p.Target || api && target == "api/index.html" ? " class=\"on\" aria-current=\"page\"" : "")}>{WebUtility.HtmlEncode(title)}</a>");
        foreach (var name in en ? OrderEn : OrderTr)
            if (pages.FirstOrDefault(x => x.Target == (en ? "en/" : "") + name + ".html") is { } q) Link(q.Target, name == "index" ? en ? "Contents" : "İçindekiler" : q.Title);
        Link("api/index.html", en ? "API reference (Turkish)" : "API başvurusu");
        Link("surum-notlari.html", en ? "Release notes (Turkish)" : "Sürüm notları");

        var toc = new StringBuilder();
        if (p.Target != "index.html" && p.Target != "en/index.html")
            foreach (var h in p.Doc.Descendants<HeadingBlock>().Where(h => h.Level == 2))
                toc.Append($"<a href=\"#{WebUtility.HtmlEncode(h.GetAttributes().Id)}\">{WebUtility.HtmlEncode(Plain(h.Inline))}</a>");

        using var w = new StringWriter();
        var r = new HtmlRenderer(w);
        Pipe.Setup(r);
        r.ObjectRenderers.ReplaceOrAdd<CodeBlockRenderer>(new Code());
        r.Render(p.Doc);
        string body = w.ToString().Replace("src=\"../assets/icon.png\"", "src=\"onda.png\"").Replace("src=\"../../assets/icon.png\"", "src=\"../onda.png\"")
            .Replace("<table>", "<div class=\"tbl\"><table>").Replace("</table>", "</table></div>").Replace("<img ", "<img loading=\"lazy\" ");
        string title = p.Title.StartsWith("Onda") ? p.Title : p.Title + " · Onda";
        return $"""
            <!DOCTYPE html>
            <html lang="{(en ? "en" : "tr")}" data-up="{up}">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{WebUtility.HtmlEncode(title)}</title>
            <link rel="icon" href="{up}onda.png"><link rel="stylesheet" href="{up}kilavuz.css"></head>
            <body>
            <header><a class="logo" href="{up}{(en ? "en/" : "")}index.html"><img src="{up}onda.png" alt="" width="28" height="28">Onda</a>
            <input id="ara" type="search" autocomplete="off" placeholder="{(en ? "Search the guide  ( / )" : "Kılavuzda ara  ( / )")}" aria-label="{(en ? "Search the guide" : "Kılavuzda ara")}">
            <a class="dil" href="{up}{Other(p, pages)}" hreflang="{(en ? "tr" : "en")}">{(en ? "Türkçe" : "English")}</a></header>
            <div id="sonuc" hidden></div>
            <div class="orta"><nav>{nav}</nav><main>{body}</main><aside>{toc}</aside></div>
            <script src="{up}ara-{(en ? "en" : "tr")}.js" defer></script><script src="{up}kilavuz.js" defer></script>
            </body></html>
            """;
    }

    /// <summary>Kod kutusu: dil etiketi ve derleme sırasında yapılan sade renklendirme.</summary>
    sealed partial class Code : CodeBlockRenderer
    {
        protected override void Write(HtmlRenderer r, CodeBlock b)
        {
            string lang = (b as FencedCodeBlock)?.Info ?? "", text = WebUtility.HtmlEncode(b.Lines.ToString());
            if (lang is "csharp" or "razor" or "powershell" or "json" or "xml" or "sql")
                text = Token().Replace(text, m => $"<i class=\"{(m.Groups["c"].Success ? "c" : m.Groups["s"].Success ? "s" : m.Groups["k"].Success ? "k" : "t")}\">{m.Value}</i>");
            r.EnsureLine();
            r.Write("<pre><code>").Write(text).Write("</code></pre>");
            r.EnsureLine();
        }

        [GeneratedRegex(@"(?<c>(?<![:/])//[^\n]*|(?<=^|\s)\#(?!if|endif|region|else)\s[^\n]*|&lt;!--.*?--&gt;)|(?<s>\$?@?&quot;.*?&quot;)|(?<k>\b(?:using|namespace|public|private|protected|internal|sealed|partial|static|readonly|override|class|record|struct|interface|enum|new|return|if|else|for|foreach|while|switch|case|break|continue|in|is|as|not|and|or|null|true|false|var|void|int|string|bool|decimal|double|object|long|async|await|this|base|get|set|init|try|catch|finally|throw|typeof|nameof|when|where|out|ref|event|const|default)\b)|(?<t>\bI?Onda[A-Z]\w*\b)", RegexOptions.Singleline)]
        private static partial Regex Token();
    }

    const string Css = """
        :root{color-scheme:light dark;--bg:#f6f7fa;--sf:#fff;--tx:#161b26;--mt:#5b6577;--bd:#dfe3ea;--ac:#2460e4;--sel:#e7eefc;--cd:#f2f4f8;--k:#8a2bb0;--s:#1c7a45;--c:#6d7686;--t:#0f6d86}
        @media(prefers-color-scheme:dark){:root{--bg:#101216;--sf:#181b22;--tx:#e8ebf1;--mt:#9aa4b5;--bd:#2a2f3a;--ac:#7ea6ff;--sel:#1e2a45;--cd:#12151b;--k:#d4a0f0;--s:#86d3a4;--c:#8791a3;--t:#7fd0e6}}
        *{box-sizing:border-box}html{scroll-padding-top:72px}body{margin:0;background:var(--bg);color:var(--tx);font:16px/1.6 "Segoe UI",system-ui,sans-serif}
        a{color:var(--ac);text-decoration:none}a:hover{text-decoration:underline}a:focus-visible,input:focus-visible{outline:2px solid var(--ac);outline-offset:2px}
        header{position:sticky;top:0;z-index:3;display:flex;gap:16px;align-items:center;padding:10px 24px;background:var(--sf);border-bottom:1px solid var(--bd)}
        .logo{display:flex;gap:10px;align-items:center;font-weight:600;font-size:18px;color:var(--tx)}
        #ara{flex:1;min-width:0;max-width:520px;margin:0 auto;padding:8px 14px;font:inherit;color:inherit;background:var(--bg);border:1px solid var(--bd);border-radius:8px}
        #sonuc{position:fixed;z-index:4;top:58px;left:50%;transform:translateX(-50%);width:min(680px,94vw);max-height:70vh;overflow:auto;background:var(--sf);border:1px solid var(--bd);border-radius:10px;box-shadow:0 12px 32px #0004;padding:6px}
        #sonuc a{display:block;padding:8px 12px;border-radius:6px;color:var(--tx);text-decoration:none}#sonuc a.on,#sonuc a:hover{background:var(--sel)}
        #sonuc small{display:block;color:var(--mt);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}#sonuc p{margin:10px 12px;color:var(--mt)}
        .orta{display:grid;grid-template-columns:240px minmax(0,1fr) 220px;gap:32px;max-width:1480px;margin:0 auto;padding:24px}
        nav,aside{position:sticky;top:76px;align-self:start;max-height:calc(100vh - 92px);overflow:auto;font-size:14.5px}
        nav a,aside a{display:block;padding:6px 12px;border-radius:6px;color:var(--mt)}nav a.on{background:var(--sel);color:var(--ac);font-weight:600}
        aside a{padding:4px 12px;font-size:13.5px}
        main{background:var(--sf);border:1px solid var(--bd);border-radius:12px;padding:16px 36px 40px;min-width:0;overflow-wrap:break-word}
        h1{font-size:30px;line-height:1.25}h2{margin-top:44px;padding-top:20px;border-top:1px solid var(--bd);font-size:23px}h3{margin-top:28px;font-size:18px}
        img{max-width:100%;height:auto}main p>img:only-child{border:1px solid var(--bd);border-radius:8px}p[align] img{border:0!important}[align=center]{text-align:center}
        code{font:.9em/1.5 Consolas,"Cascadia Mono","Segoe Fluent Icons","Segoe MDL2 Assets",monospace;background:var(--cd);padding:2px 5px;border-radius:4px}
        pre{background:var(--cd);border:1px solid var(--bd);border-radius:8px;padding:14px 16px;overflow:auto}pre code{background:none;padding:0;font-size:14px}
        pre i{font-style:normal}pre .k{color:var(--k)}pre .s{color:var(--s)}pre .c{color:var(--c)}pre .t{color:var(--t)}
        .tbl{overflow-x:auto}table{border-collapse:collapse;width:100%;font-size:14.5px}th,td{text-align:left;vertical-align:top;padding:8px 10px;border-bottom:1px solid var(--bd)}th{color:var(--mt);font-weight:600}td code{white-space:nowrap}
        blockquote{margin:16px 0;padding:2px 18px;border-left:3px solid var(--ac);background:var(--bg)}hr{border:0;border-top:1px solid var(--bd);margin:32px 0}
        @media(max-width:1180px){.orta{grid-template-columns:220px minmax(0,1fr)}aside{display:none}}
        @media(max-width:800px){header{padding:10px 14px}.orta{display:block;padding:12px}nav{position:static;max-height:none;display:flex;gap:4px;overflow-x:auto;margin-bottom:12px}nav a{white-space:nowrap}main{padding:8px 16px 24px}}
        @media print{header,nav,aside,#sonuc{display:none}.orta{display:block}main{border:0}}
        """;

    const string Js = """
        (function(){
          var q=document.getElementById("ara"),box=document.getElementById("sonuc"),up=document.documentElement.dataset.up||"",en=document.documentElement.lang==="en",on=-1;
          // Onda'daki gibi: ı/i ve aksan farkı aramayı bozmaz
          function f(s){return s.replace(/[İIı]/g,"i").toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g,"");}
          var all=null;
          function draw(){
            var w=f(q.value).split(/\s+/).filter(Boolean);box.textContent="";on=-1;
            if(!w.length){box.hidden=true;return;}
            if(!all)all=(window.ONDA_ARA||[]).map(function(e){return{e:e,t:f(e.t),p:f(e.p),x:f(e.x)};});
            var hit=[];
            all.forEach(function(a){var n=0;for(var i=0;i<w.length;i++){var k=w[i],s=a.t===k?60:a.t.indexOf(k)===0?30:a.t.indexOf(k)>=0?20:a.p.indexOf(k)>=0?8:a.x.indexOf(k)>=0?3:0;if(!s)return;n+=s;}hit.push([n,a.e]);});
            hit.sort(function(a,b){return b[0]-a[0];});
            hit.slice(0,30).forEach(function(h){var a=document.createElement("a"),s=document.createElement("small");a.href=up+h[1].u;a.textContent=h[1].t;s.textContent=h[1].p===h[1].t?h[1].x:h[1].p+" · "+h[1].x;a.appendChild(s);box.appendChild(a);});
            if(!hit.length){var p=document.createElement("p");p.textContent=en?"No results.":"Sonuç yok.";box.appendChild(p);}
            box.hidden=false;
          }
          q.addEventListener("input",draw);
          q.addEventListener("keydown",function(e){
            var l=box.querySelectorAll("a");
            if(e.key==="Escape"){q.value="";draw();q.blur();}
            else if((e.key==="ArrowDown"||e.key==="ArrowUp")&&l.length){e.preventDefault();if(on>=0)l[on].classList.remove("on");on=(on+(e.key==="ArrowDown"?1:-1)+l.length)%l.length;l[on].classList.add("on");l[on].scrollIntoView({block:"nearest"});}
            else if(e.key==="Enter"&&l.length){location.href=l[Math.max(0,on)].href;box.hidden=true;}
          });
          box.addEventListener("click",function(){box.hidden=true;});
          document.addEventListener("click",function(e){if(e.target!==q&&!box.contains(e.target))box.hidden=true;});
          document.addEventListener("keydown",function(e){if(e.key==="/"&&document.activeElement!==q&&!e.ctrlKey&&!e.altKey){e.preventDefault();q.focus();q.select();}});
        })();
        """;
}
