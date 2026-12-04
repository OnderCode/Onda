namespace Onda;

/// <summary>Sözdizimi renklendirmede bir belirtecin türü (düz metin ayrıca belirtilmez).</summary>
internal enum CodeTokenKind : byte { Plain, Keyword, Type, Function, String, Number, Comment, Punct, Property, Tag, Attribute }

/// <summary>Satırdaki renklendirilecek bir aralık.</summary>
internal readonly struct CodeToken
{
    public readonly int Start, Length;
    public readonly CodeTokenKind Kind;
    public CodeToken(int start, int length, CodeTokenKind kind) { Start = start; Length = length; Kind = kind; }
    public int End => Start + Length;
}

/// <summary>
/// Satır bazlı, durumlu belirteç ayırıcı. Bir satır, önceki satırın bitiş durumuyla çözülür; çok satırlı yorum ve dizeler
/// durum sayısıyla (0 = normal) satırlar arasında taşınır. Düz metin belirteç üretmez.
/// </summary>
internal static class CodeTokenizer
{
    // durumlar (dile göre)
    internal const int InBlockComment = 1, InVerbatimString = 2, InRawString = 3;      // SQL/JSON: 1; C#: 1-3
    internal const int XmlComment = 1, XmlCData = 2, XmlTag = 3, XmlPi = 4, XmlAttrDq = 5, XmlAttrSq = 6;

    static readonly HashSet<string> SqlKeywords = Set(
        "select from where group by order having join inner left right full outer cross on as and or not in is null like between exists union all distinct top limit offset " +
        "insert into values update set delete create alter drop table view index primary key foreign references default case when then else end asc desc with over partition " +
        "declare begin commit rollback transaction exec execute procedure function return returns if while fetch next rows only true false using constraint unique check add " +
        "column truncate grant revoke use go any some intersect except apply merge matched output identity rename to cascade temporary temp");

    static readonly HashSet<string> SqlTypes = Set(
        "int integer bigint smallint tinyint decimal numeric float real money smallmoney bit char varchar nvarchar nchar text ntext date datetime datetime2 smalldatetime time timestamp " +
        "uniqueidentifier binary varbinary xml json boolean blob double serial");

    static readonly HashSet<string> SqlFunctions = Set(
        "count sum avg min max coalesce isnull nullif cast convert getdate now dateadd datediff datepart year month day len length substring upper lower trim ltrim rtrim replace " +
        "round floor ceiling abs row_number rank dense_rank concat string_agg format iif eomonth charindex left right newid sysdatetime current_timestamp lag lead");

    static readonly HashSet<string> CsKeywords = Set(
        "abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for " +
        "foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte " +
        "sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while " +
        "var async await record init get set value when where yield partial required with and or not global nameof dynamic select from let orderby group into join on equals " +
        "ascending descending file scoped");

    static HashSet<string> Set(string words) => new(words.Split(' '), StringComparer.OrdinalIgnoreCase);

    /// <summary>Verilen satırı <paramref name="state"/> durumundan başlayarak çözer; bitiş durumunu döner. <paramref name="output"/> null ise yalnız durum hesaplanır.</summary>
    public static int Tokenize(OndaCodeLanguage lang, string line, int state, List<CodeToken>? output)
    {
        switch (lang)
        {
            case OndaCodeLanguage.Sql: return Sql(line, state, output);
            case OndaCodeLanguage.Json: return Json(line, state, output);
            case OndaCodeLanguage.CSharp: return CSharp(line, state, output);
            case OndaCodeLanguage.Xml: return Xml(line, state, output);
            default: return 0;
        }
    }

    /// <summary>Satırın belirteçlerini yeni bir listeyle döner (testler ve tek seferlik kullanım için).</summary>
    public static List<CodeToken> Tokens(OndaCodeLanguage lang, string line, int state, out int endState)
    {
        var list = new List<CodeToken>();
        endState = Tokenize(lang, line, state, list);
        return list;
    }

    // ---------------- ortak ----------------

    static void Add(List<CodeToken>? o, int start, int end, CodeTokenKind kind)
    {
        if (o != null && end > start && kind != CodeTokenKind.Plain) o.Add(new CodeToken(start, end - start, kind));
    }

    static bool IsDigit(char c) => c >= '0' && c <= '9';
    static bool IsHex(char c) => IsDigit(c) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_';
    static bool IsIdentPart(char c) => char.IsLetterOrDigit(c) || c == '_';
    static bool IsNameChar(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ':' || c == '.';

    /// <summary>Tırnaklı dizenin bittiği konumdan sonraki indeks (kapanış yoksa satır sonu).</summary>
    static int ScanQuoted(string s, int start, char quote, bool doubled, bool backslash)
    {
        int n = s.Length, i = start + 1;
        while (i < n)
        {
            char c = s[i];
            if (backslash && c == '\\') { i += 2; continue; }
            if (c == quote)
            {
                if (doubled && i + 1 < n && s[i + 1] == quote) { i += 2; continue; }
                return i + 1;
            }
            i++;
        }
        return n;
    }

    static int ScanNumber(string s, int start, bool suffix)
    {
        int n = s.Length, i = start;
        if (s[i] == '0' && i + 1 < n && (s[i + 1] == 'x' || s[i + 1] == 'X'))
        {
            i += 2;
            while (i < n && (IsHex(s[i]) || s[i] == '_')) i++;
            return suffix ? SkipSuffix(s, i) : i;
        }
        if (s[i] == '0' && i + 1 < n && (s[i + 1] == 'b' || s[i + 1] == 'B') && suffix)
        {
            i += 2;
            while (i < n && (s[i] == '0' || s[i] == '1' || s[i] == '_')) i++;
            return SkipSuffix(s, i);
        }
        while (i < n && (IsDigit(s[i]) || (suffix && s[i] == '_'))) i++;
        if (i + 1 < n && s[i] == '.' && IsDigit(s[i + 1]))
        {
            i++;
            while (i < n && (IsDigit(s[i]) || (suffix && s[i] == '_'))) i++;
        }
        if (i < n && (s[i] == 'e' || s[i] == 'E'))
        {
            int j = i + 1;
            if (j < n && (s[j] == '+' || s[j] == '-')) j++;
            if (j < n && IsDigit(s[j]))
            {
                while (j < n && IsDigit(s[j])) j++;
                i = j;
            }
        }
        return suffix ? SkipSuffix(s, i) : i;
    }

    static int SkipSuffix(string s, int i)
    {
        int n = s.Length;
        while (i < n && "uUlLfFdDmM".IndexOf(s[i]) >= 0) i++;
        return i;
    }

    static char NextSignificant(string s, int from)
    {
        for (int i = from; i < s.Length; i++) if (!char.IsWhiteSpace(s[i])) return s[i];
        return '\0';
    }

    static bool At(string s, int i, string what) => string.CompareOrdinal(s, i, what, 0, what.Length) == 0;

    // ---------------- SQL ----------------

    static int Sql(string s, int state, List<CodeToken>? o)
    {
        int n = s.Length, i = 0;
        if (state == InBlockComment)
        {
            int e = s.IndexOf("*/", StringComparison.Ordinal);
            if (e < 0) { Add(o, 0, n, CodeTokenKind.Comment); return InBlockComment; }
            Add(o, 0, e + 2, CodeTokenKind.Comment);
            i = e + 2;
        }
        while (i < n)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '-' && i + 1 < n && s[i + 1] == '-') { Add(o, i, n, CodeTokenKind.Comment); return 0; }
            if (c == '/' && i + 1 < n && s[i + 1] == '*')
            {
                int e = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (e < 0) { Add(o, i, n, CodeTokenKind.Comment); return InBlockComment; }
                Add(o, i, e + 2, CodeTokenKind.Comment);
                i = e + 2;
                continue;
            }
            if (c == '\'') { int e = ScanQuoted(s, i, '\'', true, false); Add(o, i, e, CodeTokenKind.String); i = e; continue; }
            if (c == '"') { i = ScanQuoted(s, i, '"', true, false); continue; }
            if (c == '[') { int e = s.IndexOf(']', i + 1); i = e < 0 ? n : e + 1; continue; }
            if (IsDigit(c) || (c == '.' && i + 1 < n && IsDigit(s[i + 1])))
            {
                int e = ScanNumber(s, i, false);
                Add(o, i, e, CodeTokenKind.Number);
                i = e;
                continue;
            }
            if ((c == '@' || c == ':') && i + 1 < n && (IsIdentStart(s[i + 1]) || (c == '@' && s[i + 1] == '@')))
            {
                int j = i + 1;
                while (j < n && s[j] == '@') j++;
                while (j < n && IsIdentPart(s[j])) j++;
                Add(o, i, j, CodeTokenKind.Attribute);
                i = j;
                continue;
            }
            if (IsIdentStart(c))
            {
                int j = i + 1;
                while (j < n && (IsIdentPart(s[j]) || s[j] == '$')) j++;
                string w = s.Substring(i, j - i);
                CodeTokenKind k = SqlKeywords.Contains(w) ? CodeTokenKind.Keyword
                    : SqlTypes.Contains(w) ? CodeTokenKind.Type
                    : SqlFunctions.Contains(w) || NextSignificant(s, j) == '(' ? CodeTokenKind.Function
                    : CodeTokenKind.Plain;
                Add(o, i, j, k);
                i = j;
                continue;
            }
            if ("=<>!+-*/%|&^~,;().".IndexOf(c) >= 0) { Add(o, i, i + 1, CodeTokenKind.Punct); i++; continue; }
            i++;
        }
        return 0;
    }

    // ---------------- JSON ----------------

    static int Json(string s, int state, List<CodeToken>? o)
    {
        int n = s.Length, i = 0;
        if (state == InBlockComment)
        {
            int e = s.IndexOf("*/", StringComparison.Ordinal);
            if (e < 0) { Add(o, 0, n, CodeTokenKind.Comment); return InBlockComment; }
            Add(o, 0, e + 2, CodeTokenKind.Comment);
            i = e + 2;
        }
        while (i < n)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '/' && i + 1 < n && s[i + 1] == '/') { Add(o, i, n, CodeTokenKind.Comment); return 0; }
            if (c == '/' && i + 1 < n && s[i + 1] == '*')
            {
                int e = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (e < 0) { Add(o, i, n, CodeTokenKind.Comment); return InBlockComment; }
                Add(o, i, e + 2, CodeTokenKind.Comment);
                i = e + 2;
                continue;
            }
            if (c == '"')
            {
                int e = ScanQuoted(s, i, '"', false, true);
                Add(o, i, e, NextSignificant(s, e) == ':' ? CodeTokenKind.Property : CodeTokenKind.String);
                i = e;
                continue;
            }
            if (IsDigit(c) || (c == '-' && i + 1 < n && IsDigit(s[i + 1])))
            {
                int e = ScanNumber(s, c == '-' ? i + 1 : i, false);
                Add(o, i, e, CodeTokenKind.Number);
                i = e;
                continue;
            }
            if (IsIdentStart(c))
            {
                int j = i + 1;
                while (j < n && IsIdentPart(s[j])) j++;
                string w = s.Substring(i, j - i);
                if (w == "true" || w == "false" || w == "null") Add(o, i, j, CodeTokenKind.Keyword);
                i = j;
                continue;
            }
            if ("{}[],:".IndexOf(c) >= 0) Add(o, i, i + 1, CodeTokenKind.Punct);
            i++;
        }
        return 0;
    }

    // ---------------- C# ----------------

    static int CSharp(string s, int state, List<CodeToken>? o)
    {
        int n = s.Length, i = 0;
        char prevSig = ' ';
        string prevWord = "";
        bool lineStart = true;

        if (state == InBlockComment)
        {
            int e = s.IndexOf("*/", StringComparison.Ordinal);
            if (e < 0) { Add(o, 0, n, CodeTokenKind.Comment); return InBlockComment; }
            Add(o, 0, e + 2, CodeTokenKind.Comment);
            i = e + 2;
            lineStart = false;
        }
        else if (state == InVerbatimString)
        {
            int e = VerbatimEnd(s, 0);
            if (e < 0) { Add(o, 0, n, CodeTokenKind.String); return InVerbatimString; }
            Add(o, 0, e, CodeTokenKind.String);
            i = e;
            lineStart = false;
        }
        else if (state == InRawString)
        {
            int e = s.IndexOf("\"\"\"", StringComparison.Ordinal);
            if (e < 0) { Add(o, 0, n, CodeTokenKind.String); return InRawString; }
            int end = e + 3;
            while (end < n && s[end] == '"') end++;
            Add(o, 0, end, CodeTokenKind.String);
            i = end;
            lineStart = false;
        }

        while (i < n)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            bool first = lineStart;
            lineStart = false;

            if (first && c == '#') { Add(o, i, n, CodeTokenKind.Attribute); return 0; }
            if (c == '/' && i + 1 < n && s[i + 1] == '/') { Add(o, i, n, CodeTokenKind.Comment); return 0; }
            if (c == '/' && i + 1 < n && s[i + 1] == '*')
            {
                int e = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (e < 0) { Add(o, i, n, CodeTokenKind.Comment); return InBlockComment; }
                Add(o, i, e + 2, CodeTokenKind.Comment);
                i = e + 2;
                continue;
            }

            // dizeler: "..." $"..." @"..." $@"..." @$"..." """..."""
            int q = i;
            bool verbatim = false;
            while (q < n && (s[q] == '$' || s[q] == '@') && q - i < 2) { if (s[q] == '@') verbatim = true; q++; }
            if (q < n && s[q] == '"')
            {
                if (q == i && At(s, i, "\"\"\""))
                {
                    int e = s.IndexOf("\"\"\"", i + 3, StringComparison.Ordinal);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.String); return InRawString; }
                    int end = e + 3;
                    while (end < n && s[end] == '"') end++;
                    Add(o, i, end, CodeTokenKind.String);
                    i = end;
                }
                else if (verbatim)
                {
                    int e = VerbatimEnd(s, q + 1);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.String); return InVerbatimString; }
                    Add(o, i, e, CodeTokenKind.String);
                    i = e;
                }
                else
                {
                    int e = ScanQuoted(s, q, '"', false, true);
                    Add(o, i, e, CodeTokenKind.String);
                    i = e;
                }
                prevSig = '"';
                continue;
            }

            if (c == '\'')
            {
                int e = i + 1, lim = Math.Min(n, i + 12);
                while (e < lim && s[e] != '\'') e += s[e] == '\\' ? 2 : 1;
                if (e < lim && s[e] == '\'') { Add(o, i, e + 1, CodeTokenKind.String); i = e + 1; prevSig = '\''; continue; }
                Add(o, i, i + 1, CodeTokenKind.Punct);
                i++;
                continue;
            }

            if (IsDigit(c) || (c == '.' && i + 1 < n && IsDigit(s[i + 1])))
            {
                int e = ScanNumber(s, i, true);
                Add(o, i, e, CodeTokenKind.Number);
                i = e;
                prevSig = '0';
                continue;
            }

            if (IsIdentStart(c) || (c == '@' && i + 1 < n && IsIdentStart(s[i + 1])))
            {
                int j = c == '@' ? i + 2 : i + 1;
                while (j < n && IsIdentPart(s[j])) j++;
                string w = s.Substring(i, j - i);
                CodeTokenKind k;
                if (c != '@' && CsKeywords.Contains(w) && w == w.ToLowerInvariant()) k = CodeTokenKind.Keyword;
                else if (NextSignificant(s, j) == '(') k = prevWord == "new" ? CodeTokenKind.Type : CodeTokenKind.Function;
                else if (prevSig != '.' && char.IsUpper(w[c == '@' ? 1 : 0])) k = CodeTokenKind.Type;
                else k = CodeTokenKind.Plain;
                Add(o, i, j, k);
                prevWord = w;
                prevSig = 'a';
                i = j;
                continue;
            }

            prevWord = "";
            prevSig = c;
            if ("{}()[];,.:<>=!+-*/%|&^~?".IndexOf(c) >= 0) Add(o, i, i + 1, CodeTokenKind.Punct);
            i++;
        }
        return 0;
    }

    /// <summary>@"..." içinde kapanış tırnağından sonraki indeks; yoksa -1 ("" kaçış sayılır).</summary>
    static int VerbatimEnd(string s, int from)
    {
        int n = s.Length, i = from;
        while (i < n)
        {
            if (s[i] == '"')
            {
                if (i + 1 < n && s[i + 1] == '"') { i += 2; continue; }
                return i + 1;
            }
            i++;
        }
        return -1;
    }

    // ---------------- XML ----------------

    static int Xml(string s, int state, List<CodeToken>? o)
    {
        int n = s.Length, i = 0;
        while (i < n)
        {
            switch (state)
            {
                case XmlComment:
                {
                    int e = s.IndexOf("-->", i, StringComparison.Ordinal);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.Comment); return XmlComment; }
                    Add(o, i, e + 3, CodeTokenKind.Comment);
                    i = e + 3; state = 0;
                    continue;
                }
                case XmlCData:
                {
                    int e = s.IndexOf("]]>", i, StringComparison.Ordinal);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.String); return XmlCData; }
                    Add(o, i, e + 3, CodeTokenKind.String);
                    i = e + 3; state = 0;
                    continue;
                }
                case XmlPi:
                {
                    int e = s.IndexOf("?>", i, StringComparison.Ordinal);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.Attribute); return XmlPi; }
                    Add(o, i, e + 2, CodeTokenKind.Attribute);
                    i = e + 2; state = 0;
                    continue;
                }
                case XmlAttrDq:
                case XmlAttrSq:
                {
                    int e = s.IndexOf(state == XmlAttrDq ? '"' : '\'', i);
                    if (e < 0) { Add(o, i, n, CodeTokenKind.String); return state; }
                    Add(o, i, e + 1, CodeTokenKind.String);
                    i = e + 1; state = XmlTag;
                    continue;
                }
                case XmlTag:
                {
                    char c = s[i];
                    if (char.IsWhiteSpace(c)) { i++; continue; }
                    if (c == '>') { Add(o, i, i + 1, CodeTokenKind.Punct); i++; state = 0; continue; }
                    if (c == '/' && i + 1 < n && s[i + 1] == '>') { Add(o, i, i + 2, CodeTokenKind.Punct); i += 2; state = 0; continue; }
                    if (c == '"' || c == '\'')
                    {
                        int e = s.IndexOf(c, i + 1);
                        if (e < 0) { Add(o, i, n, CodeTokenKind.String); return c == '"' ? XmlAttrDq : XmlAttrSq; }
                        Add(o, i, e + 1, CodeTokenKind.String);
                        i = e + 1;
                        continue;
                    }
                    if (c == '=') { Add(o, i, i + 1, CodeTokenKind.Punct); i++; continue; }
                    if (IsNameChar(c))
                    {
                        int j = i + 1;
                        while (j < n && IsNameChar(s[j])) j++;
                        Add(o, i, j, CodeTokenKind.Attribute);
                        i = j;
                        continue;
                    }
                    i++;
                    continue;
                }
                default:
                {
                    char c = s[i];
                    if (c == '<')
                    {
                        if (At(s, i, "<!--"))
                        {
                            int e = s.IndexOf("-->", i + 4, StringComparison.Ordinal);
                            if (e < 0) { Add(o, i, n, CodeTokenKind.Comment); return XmlComment; }
                            Add(o, i, e + 3, CodeTokenKind.Comment);
                            i = e + 3;
                            continue;
                        }
                        if (At(s, i, "<![CDATA["))
                        {
                            int e = s.IndexOf("]]>", i + 9, StringComparison.Ordinal);
                            if (e < 0) { Add(o, i, n, CodeTokenKind.String); return XmlCData; }
                            Add(o, i, e + 3, CodeTokenKind.String);
                            i = e + 3;
                            continue;
                        }
                        if (i + 1 < n && s[i + 1] == '?')
                        {
                            int e = s.IndexOf("?>", i + 2, StringComparison.Ordinal);
                            if (e < 0) { Add(o, i, n, CodeTokenKind.Attribute); return XmlPi; }
                            Add(o, i, e + 2, CodeTokenKind.Attribute);
                            i = e + 2;
                            continue;
                        }
                        if (i + 1 < n && s[i + 1] == '!')
                        {
                            int e = s.IndexOf('>', i);
                            int end = e < 0 ? n : e + 1;
                            Add(o, i, end, CodeTokenKind.Attribute);
                            i = end;
                            continue;
                        }
                        int j = i + 1;
                        if (j < n && s[j] == '/') j++;
                        int nameStart = j;
                        while (j < n && IsNameChar(s[j])) j++;
                        if (j == nameStart) { i++; continue; }
                        Add(o, i, nameStart, CodeTokenKind.Punct);
                        Add(o, nameStart, j, CodeTokenKind.Tag);
                        i = j; state = XmlTag;
                        continue;
                    }
                    if (c == '&')
                    {
                        int e = s.IndexOf(';', i);
                        if (e > 0 && e - i <= 10) { Add(o, i, e + 1, CodeTokenKind.Number); i = e + 1; continue; }
                    }
                    i++;
                    continue;
                }
            }
        }
        return state;
    }
}
