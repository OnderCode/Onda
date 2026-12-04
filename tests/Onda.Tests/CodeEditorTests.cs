using Xunit;

namespace Onda.Tests;

/// <summary>Kod düzenleyici: metin modeli, geri alma, düzenleme komutları, belirteç ayırıcılar, bul/değiştir, parantez eşleştirme, tamamlama süzme.</summary>
[Collection("Motion")]
public class CodeEditorTests
{
    static CodeBuffer B(string text, int line = 0, int col = 0, OndaCodeLanguage lang = OndaCodeLanguage.PlainText)
    {
        var b = new CodeBuffer { Language = lang };
        b.SetText(text);
        b.SetCaret(new CodePos(line, col), false);
        return b;
    }

    static CodeBuffer AtEnd(string text, OndaCodeLanguage lang = OndaCodeLanguage.PlainText)
    {
        var b = new CodeBuffer { Language = lang };
        b.SetText(text);
        b.DocEnd(false);
        return b;
    }

    static string Text(CodeBuffer b) => b.Doc.GetText();

    static string[] Tok(OndaCodeLanguage lang, string line, int state = 0) => Tok(lang, line, state, out _);

    static string[] Tok(OndaCodeLanguage lang, string line, int state, out int end) =>
        CodeTokenizer.Tokens(lang, line, state, out end).Select(t => line.Substring(t.Start, t.Length) + ":" + t.Kind).ToArray();

    // ---------------- belge ----------------

    [Fact]
    public void Replace_insert_inside_line()
    {
        var d = new CodeDocument();
        d.SetText("hello world");
        d.Replace(new CodePos(0, 5), new CodePos(0, 5), ",");
        Assert.Equal("hello, world", d.GetText());
    }

    [Fact]
    public void Replace_multiline_insert_splits_lines()
    {
        var d = new CodeDocument();
        d.SetText("ab");
        var e = d.Replace(new CodePos(0, 1), new CodePos(0, 1), "x\ny\nz");
        Assert.Equal(new[] { "ax", "y", "zb" }, d.Lines.ToArray());
        Assert.Equal(new CodePos(2, 1), e.End);
    }

    [Fact]
    public void Replace_delete_across_lines_joins()
    {
        var d = new CodeDocument();
        d.SetText("abc\ndef\nghi");
        var e = d.Replace(new CodePos(0, 2), new CodePos(2, 1), "");
        Assert.Equal("abhi", d.GetText());
        Assert.Equal("c\ndef\ng", e.Removed);
    }

    [Fact]
    public void EndOf_counts_newlines()
    {
        Assert.Equal(new CodePos(3, 4), CodeDocument.EndOf(new CodePos(3, 1), "abc"));
        Assert.Equal(new CodePos(5, 2), CodeDocument.EndOf(new CodePos(3, 1), "a\nb\nxy"));
    }

    [Fact]
    public void Offset_and_position_roundtrip()
    {
        var d = new CodeDocument();
        d.SetText("ab\ncde\nf");
        foreach (var p in new[] { new CodePos(0, 0), new CodePos(0, 2), new CodePos(1, 3), new CodePos(2, 1) })
            Assert.Equal(p, d.PosOf(d.OffsetOf(p)));
        Assert.Equal(4, d.OffsetOf(new CodePos(1, 1)));
        Assert.Equal(d.End, d.PosOf(999));
    }

    [Fact]
    public void SetText_normalizes_line_endings()
    {
        var d = new CodeDocument();
        d.SetText("a\r\nb\rc\nd");
        Assert.Equal(4, d.LineCount);
        Assert.Equal("a\nb\nc\nd", d.GetText());
        d.SetText("");
        Assert.Equal(1, d.LineCount);
    }

    [Fact]
    public void GetText_range_spans_lines()
    {
        var d = new CodeDocument();
        d.SetText("one\ntwo\nthree");
        Assert.Equal("e\ntwo\nth", d.GetText(new CodePos(0, 2), new CodePos(2, 2)));
        Assert.Equal("e\ntwo\nth", d.GetText(new CodePos(2, 2), new CodePos(0, 2)));
    }

    // ---------------- geri alma ----------------

    [Fact]
    public void Typing_one_word_is_one_undo_step()
    {
        var b = B("");
        foreach (char c in "abc") b.Type(c.ToString());
        Assert.Equal("abc", Text(b));
        b.Undo();
        Assert.Equal("", Text(b));
        Assert.False(b.CanUndo);
    }

    [Fact]
    public void Typing_splits_undo_at_word_boundaries()
    {
        var b = B("");
        foreach (char c in "ab cd") b.Type(c.ToString());
        b.Undo(); Assert.Equal("ab ", Text(b));
        b.Undo(); Assert.Equal("ab", Text(b));
        b.Undo(); Assert.Equal("", Text(b));
    }

    [Fact]
    public void Redo_reapplies_and_new_edit_clears_redo()
    {
        var b = B("");
        b.Type("a");
        b.Undo();
        Assert.True(b.CanRedo);
        b.Redo();
        Assert.Equal("a", Text(b));
        b.Undo();
        b.Type("b");
        Assert.False(b.CanRedo);
    }

    [Fact]
    public void Undo_restores_selection()
    {
        var b = B("hello");
        b.SelectAll();
        b.Type("x");
        Assert.Equal("x", Text(b));
        b.Undo();
        Assert.Equal("hello", Text(b));
        Assert.Equal(new CodePos(0, 0), b.SelStart);
        Assert.Equal(new CodePos(0, 5), b.SelEnd);
    }

    [Fact]
    public void Backspaces_merge_into_one_undo_step()
    {
        var b = AtEnd("abc");
        b.Backspace(); b.Backspace(); b.Backspace();
        Assert.Equal("", Text(b));
        b.Undo();
        Assert.Equal("abc", Text(b));
    }

    [Fact]
    public void Moving_the_caret_breaks_typing_groups()
    {
        var b = B("");
        b.Type("a");
        b.MoveLeft(false, false);
        b.MoveRight(false, false);
        b.Type("b");
        b.Undo();
        Assert.Equal("a", Text(b));
    }

    // ---------------- yazma ----------------

    [Fact]
    public void Enter_copies_indent()
    {
        var b = AtEnd("    foo");
        b.Enter();
        Assert.Equal("    foo\n    ", Text(b));
        Assert.Equal(new CodePos(1, 4), b.Caret);
    }

    [Fact]
    public void Enter_between_braces_expands_block()
    {
        var b = B("{}", 0, 1, OndaCodeLanguage.CSharp);
        b.Enter();
        Assert.Equal("{\n    \n}", Text(b));
        Assert.Equal(new CodePos(1, 4), b.Caret);
    }

    [Fact]
    public void Enter_after_open_brace_indents_deeper()
    {
        var b = AtEnd("if (x) {", OndaCodeLanguage.CSharp);
        b.Enter();
        Assert.Equal(new CodePos(1, 4), b.Caret);
    }

    [Fact]
    public void Enter_between_xml_tags_expands()
    {
        var b = B("<a></a>", 0, 3, OndaCodeLanguage.Xml);
        b.Enter();
        Assert.Equal("<a>\n    \n</a>", Text(b));
    }

    [Fact]
    public void AutoClose_inserts_pair_and_overtypes_closer()
    {
        var b = B("");
        b.Type("(");
        Assert.Equal("()", Text(b));
        Assert.Equal(new CodePos(0, 1), b.Caret);
        b.Type(")");
        Assert.Equal("()", Text(b));
        Assert.Equal(new CodePos(0, 2), b.Caret);
    }

    [Fact]
    public void AutoClose_surrounds_selection()
    {
        var b = B("abc");
        b.SelectAll();
        b.Type("(");
        Assert.Equal("(abc)", Text(b));
        Assert.Equal(new CodePos(0, 1), b.SelStart);
        Assert.Equal(new CodePos(0, 4), b.SelEnd);
    }

    [Fact]
    public void AutoClose_quote_skipped_after_word_character()
    {
        var b = AtEnd("a", OndaCodeLanguage.Sql);
        b.Type("'");
        Assert.Equal("a'", Text(b));
        var c = B("", 0, 0, OndaCodeLanguage.Sql);
        c.Type("'");
        Assert.Equal("''", Text(c));
    }

    [Fact]
    public void AutoClose_quotes_not_paired_in_plain_text()
    {
        var b = B("");
        b.Type("\"");
        Assert.Equal("\"", Text(b));
    }

    [Fact]
    public void AutoClose_can_be_turned_off()
    {
        var b = B("");
        b.AutoClose = false;
        b.Type("(");
        Assert.Equal("(", Text(b));
    }

    [Fact]
    public void Backspace_between_pair_removes_both()
    {
        var b = B("");
        b.Type("[");
        b.Backspace();
        Assert.Equal("", Text(b));
    }

    [Fact]
    public void Backspace_removes_whole_surrogate_pair()
    {
        var b = AtEnd("a\U0001F600");
        Assert.Equal(3, b.Doc[0].Length);
        b.Backspace();
        Assert.Equal("a", Text(b));
    }

    [Fact]
    public void Backspace_at_line_start_joins_lines()
    {
        var b = B("ab\ncd", 1, 0);
        b.Backspace();
        Assert.Equal("abcd", Text(b));
        Assert.Equal(new CodePos(0, 2), b.Caret);
    }

    // ---------------- girinti ----------------

    [Fact]
    public void Tab_inserts_spaces_up_to_next_stop()
    {
        var b = AtEnd("ab");
        b.Tab(false);
        Assert.Equal("ab  ", Text(b));
    }

    [Fact]
    public void Tab_inserts_tab_character_when_spaces_are_off()
    {
        var b = AtEnd("ab");
        b.InsertSpaces = false;
        b.Tab(false);
        Assert.Equal("ab\t", Text(b));
    }

    [Fact]
    public void Tab_on_multiple_lines_indents_each()
    {
        var b = B("a\nb\nc");
        b.Select(new CodePos(0, 0), new CodePos(2, 1));
        b.Tab(false);
        Assert.Equal("    a\n    b\n    c", Text(b));
        Assert.Equal(new CodePos(0, 0), b.SelStart);
        Assert.Equal(new CodePos(2, 5), b.SelEnd);
    }

    [Fact]
    public void ShiftTab_outdents_spaces_and_tabs()
    {
        var b = B("    a\n  b\n\tc");
        b.SelectAll();
        b.Tab(true);
        Assert.Equal("a\nb\nc", Text(b));
    }

    [Fact]
    public void Indent_is_one_undo_step()
    {
        var b = B("a\nb");
        b.SelectAll();
        b.Tab(false);
        b.Undo();
        Assert.Equal("a\nb", Text(b));
    }

    // ---------------- satır komutları ----------------

    [Fact]
    public void MoveLines_swaps_with_neighbour_and_follows_selection()
    {
        var b = B("a\nb\nc", 1, 0);
        b.MoveLines(-1);
        Assert.Equal("b\na\nc", Text(b));
        Assert.Equal(0, b.Caret.Line);
        b.MoveLines(1);
        b.MoveLines(1);
        Assert.Equal("a\nc\nb", Text(b));
        Assert.Equal(2, b.Caret.Line);
    }

    [Fact]
    public void MoveLines_at_the_edges_does_nothing()
    {
        var b = B("a\nb", 0, 0);
        b.MoveLines(-1);
        Assert.Equal("a\nb", Text(b));
        var c = B("a\nb", 1, 0);
        c.MoveLines(1);
        Assert.Equal("a\nb", Text(c));
    }

    [Fact]
    public void MoveLines_moves_a_selected_block()
    {
        var b = B("a\nb\nc\nd");
        b.Select(new CodePos(1, 0), new CodePos(2, 1));
        b.MoveLines(1);
        Assert.Equal("a\nd\nb\nc", Text(b));
    }

    [Fact]
    public void DuplicateLines_copies_below()
    {
        var b = B("a\nb", 0, 1);
        b.DuplicateLines();
        Assert.Equal("a\na\nb", Text(b));
        Assert.Equal(new CodePos(1, 1), b.Caret);
    }

    [Fact]
    public void ToggleComment_sql_adds_and_removes()
    {
        var b = B("select 1\n  from t", 0, 0, OndaCodeLanguage.Sql);
        b.SelectAll();
        b.ToggleComment();
        Assert.Equal("-- select 1\n--   from t", Text(b));
        b.ToggleComment();
        Assert.Equal("select 1\n  from t", Text(b));
    }

    [Fact]
    public void ToggleComment_adds_when_only_some_lines_are_commented()
    {
        var b = B("// a\nb", 0, 0, OndaCodeLanguage.CSharp);
        b.SelectAll();
        b.ToggleComment();
        Assert.Equal("// // a\n// b", Text(b));
    }

    [Fact]
    public void ToggleComment_indented_lines_use_the_common_indent()
    {
        var b = B("    a\n      b", 0, 0, OndaCodeLanguage.CSharp);
        b.SelectAll();
        b.ToggleComment();
        Assert.Equal("    // a\n    //   b", Text(b));
    }

    [Fact]
    public void ToggleComment_xml_wraps_each_line()
    {
        var b = B("<a/>", 0, 0, OndaCodeLanguage.Xml);
        b.ToggleComment();
        Assert.Equal("<!-- <a/> -->", Text(b));
        b.ToggleComment();
        Assert.Equal("<a/>", Text(b));
    }

    [Fact]
    public void ToggleComment_plain_text_does_nothing()
    {
        var b = B("a");
        b.ToggleComment();
        Assert.Equal("a", Text(b));
    }

    [Fact]
    public void DeleteLine_removes_current_and_last_line()
    {
        var b = B("a\nb\nc", 1, 0);
        b.DeleteLine();
        Assert.Equal("a\nc", Text(b));
        var c = B("a\nb\nc", 2, 0);
        c.DeleteLine();
        Assert.Equal("a\nb", Text(c));
    }

    // ---------------- gezinme ----------------

    [Fact]
    public void Home_toggles_between_first_character_and_line_start()
    {
        var b = B("  foo", 0, 5);
        b.Home(false); Assert.Equal(2, b.Caret.Col);
        b.Home(false); Assert.Equal(0, b.Caret.Col);
        b.Home(false); Assert.Equal(2, b.Caret.Col);
    }

    [Fact]
    public void Word_boundaries()
    {
        const string s = "foo bar baz";
        Assert.Equal(4, CodeText.WordRight(s, 0));
        Assert.Equal(8, CodeText.WordLeft(s, 11));
        Assert.Equal(4, CodeText.WordLeft(s, 8));
        Assert.Equal(11, CodeText.WordRight(s, 8));
    }

    [Fact]
    public void WordAt_selects_identifier_or_whitespace_run()
    {
        CodeText.WordAt("foo_1 bar", 2, out int s, out int e);
        Assert.Equal((0, 5), (s, e));
        CodeText.WordAt("foo   bar", 4, out s, out e);
        Assert.Equal((3, 6), (s, e));
        CodeText.WordAt("foo bar", 7, out s, out e);
        Assert.Equal((4, 7), (s, e));
    }

    [Fact]
    public void Vertical_movement_keeps_the_wanted_column_across_tabs()
    {
        var b = B("\tab\nxxxxxxxx", 0, 3);
        b.MoveVertical(1, false);
        Assert.Equal(new CodePos(1, 6), b.Caret);
        b.MoveVertical(-1, false);
        Assert.Equal(new CodePos(0, 3), b.Caret);
    }

    [Fact]
    public void Shift_movement_extends_selection()
    {
        var b = B("abc");
        b.MoveRight(true, false);
        b.MoveRight(true, false);
        Assert.Equal("ab", b.SelectedText);
        b.MoveLeft(false, false);
        Assert.False(b.HasSelection);
        Assert.Equal(0, b.Caret.Col);
    }

    [Fact]
    public void Visual_column_expands_tabs()
    {
        Assert.Equal(4, CodeText.VisualCol("\tx", 1, 4));
        Assert.Equal(4, CodeText.VisualCol("ab\tx", 3, 4));
        Assert.Equal(1, CodeText.ColFromVisual("\tx", 4, 4));
        Assert.Equal(0, CodeText.ColFromVisual("\tx", 1, 4));
        string ex = CodeText.Expand("a\tb", 4, out var map);
        Assert.Equal("a   b", ex);
        Assert.Equal(new[] { 0, 1, 4, 5 }, map);
    }

    [Fact]
    public void DeleteWordLeft_removes_the_previous_word()
    {
        var b = AtEnd("foo bar");
        b.DeleteWordLeft();
        Assert.Equal("foo ", Text(b));
    }

    [Fact]
    public void ReplaceMatches_is_one_undo_step()
    {
        var b = B("aa aa");
        var m = CodeFind.FindAll(b.Doc, "aa", true);
        Assert.Equal(2, b.ReplaceMatches(m, "b"));
        Assert.Equal("b b", Text(b));
        b.Undo();
        Assert.Equal("aa aa", Text(b));
    }

    // ---------------- belirteçler: SQL ----------------

    [Fact]
    public void Sql_keywords_are_case_insensitive()
    {
        Assert.Equal(new[] { "SELECT:Keyword", "FROM:Keyword", "WHERE:Keyword", "=:Punct", "5:Number" }, Tok(OndaCodeLanguage.Sql, "SELECT name FROM t WHERE id = 5"));
        Assert.Equal(new[] { "select:Keyword", "from:Keyword" }, Tok(OndaCodeLanguage.Sql, "select a from b"));
    }

    [Fact]
    public void Sql_string_with_doubled_quote_is_one_token()
    {
        Assert.Equal(new[] { "=:Punct", "'it''s':String" }, Tok(OndaCodeLanguage.Sql, "x = 'it''s'"));
    }

    [Fact]
    public void Sql_block_comment_carries_across_lines()
    {
        Assert.Equal(new[] { "/* a:Comment" }, Tok(OndaCodeLanguage.Sql, "/* a", 0, out int s1));
        Assert.Equal(CodeTokenizer.InBlockComment, s1);
        Assert.Equal(new[] { "b */:Comment", "select:Keyword" }, Tok(OndaCodeLanguage.Sql, "b */ select", s1, out int s2));
        Assert.Equal(0, s2);
    }

    [Fact]
    public void Sql_line_comment_function_param_and_type()
    {
        Assert.Equal(new[] { "select:Keyword", "-- hi:Comment" }, Tok(OndaCodeLanguage.Sql, "select -- hi"));
        Assert.Contains("COUNT:Function", Tok(OndaCodeLanguage.Sql, "COUNT(*)"));
        Assert.Contains("foo:Function", Tok(OndaCodeLanguage.Sql, "foo(1)"));
        Assert.Contains("@id:Attribute", Tok(OndaCodeLanguage.Sql, "x = @id"));
        Assert.Contains("varchar:Type", Tok(OndaCodeLanguage.Sql, "a varchar(10)"));
        Assert.Contains("1.5e3:Number", Tok(OndaCodeLanguage.Sql, "x > 1.5e3"));
    }

    // ---------------- belirteçler: JSON ----------------

    [Fact]
    public void Json_keys_strings_numbers_and_literals()
    {
        var t = Tok(OndaCodeLanguage.Json, "{\"a\": \"b\", \"n\": -1.5, \"t\": true, \"z\": null}");
        Assert.Contains("\"a\":Property", t);
        Assert.Contains("\"b\":String", t);
        Assert.Contains("-1.5:Number", t);
        Assert.Contains("true:Keyword", t);
        Assert.Contains("null:Keyword", t);
        Assert.Contains("{:Punct", t);
    }

    [Fact]
    public void Json_comments_are_supported()
    {
        Assert.Equal(new[] { "// x:Comment" }, Tok(OndaCodeLanguage.Json, "// x"));
        Tok(OndaCodeLanguage.Json, "/* a", 0, out int s);
        Assert.Equal(1, s);
    }

    // ---------------- belirteçler: C# ----------------

    [Fact]
    public void CSharp_keywords_types_functions_and_comments()
    {
        var t = Tok(OndaCodeLanguage.CSharp, "public static int Foo(string s) // x");
        Assert.Contains("public:Keyword", t);
        Assert.Contains("static:Keyword", t);
        Assert.Contains("int:Keyword", t);
        Assert.Contains("Foo:Function", t);
        Assert.Contains("string:Keyword", t);
        Assert.Contains("// x:Comment", t);
        Assert.Contains("Foo:Type", Tok(OndaCodeLanguage.CSharp, "var a = new Foo();"));
        var c = Tok(OndaCodeLanguage.CSharp, "Console.WriteLine(x);");
        Assert.Contains("Console:Type", c);
        Assert.Contains("WriteLine:Function", c);
    }

    [Fact]
    public void CSharp_verbatim_string_carries_across_lines()
    {
        Tok(OndaCodeLanguage.CSharp, "var s = @\"a", 0, out int s1);
        Assert.Equal(CodeTokenizer.InVerbatimString, s1);
        var t = Tok(OndaCodeLanguage.CSharp, "b\"\"c\" + x;", s1, out int s2);
        Assert.Equal(0, s2);
        Assert.Equal("b\"\"c\":String", t[0]);
    }

    [Fact]
    public void CSharp_raw_string_and_block_comment_states()
    {
        Tok(OndaCodeLanguage.CSharp, "var s = \"\"\"", 0, out int s1);
        Assert.Equal(CodeTokenizer.InRawString, s1);
        var t = Tok(OndaCodeLanguage.CSharp, "text\"\"\";", s1, out int s2);
        Assert.Equal(0, s2);
        Assert.Equal("text\"\"\":String", t[0]);
        Tok(OndaCodeLanguage.CSharp, "/* x", 0, out int s3);
        Assert.Equal(CodeTokenizer.InBlockComment, s3);
    }

    [Fact]
    public void CSharp_numbers_escapes_chars_and_preprocessor()
    {
        var n = Tok(OndaCodeLanguage.CSharp, "0xFF + 12L");
        Assert.Contains("0xFF:Number", n);
        Assert.Contains("12L:Number", n);
        Assert.Equal(new[] { "\"a\\\"b\":String" }, Tok(OndaCodeLanguage.CSharp, "\"a\\\"b\""));
        Assert.Contains("'x':String", Tok(OndaCodeLanguage.CSharp, "var c = 'x';"));
        Assert.Equal(new[] { "#region Foo:Attribute" }, Tok(OndaCodeLanguage.CSharp, "#region Foo"));
    }

    // ---------------- belirteçler: XML / düz metin ----------------

    [Fact]
    public void Xml_tags_attributes_and_strings()
    {
        Assert.Equal(
            new[] { "<:Punct", "a:Tag", "id:Attribute", "=:Punct", "\"1\":String", ">:Punct", "</:Punct", "a:Tag", ">:Punct" },
            Tok(OndaCodeLanguage.Xml, "<a id=\"1\">t</a>", 0, out int end));
        Assert.Equal(0, end);
    }

    [Fact]
    public void Xml_comment_and_attribute_string_carry_across_lines()
    {
        Assert.Equal(new[] { "<!-- a:Comment" }, Tok(OndaCodeLanguage.Xml, "<!-- a", 0, out int s1));
        Assert.Equal(CodeTokenizer.XmlComment, s1);
        Assert.Equal(new[] { "b -->:Comment" }, Tok(OndaCodeLanguage.Xml, "b -->", s1, out int s2));
        Assert.Equal(0, s2);

        Tok(OndaCodeLanguage.Xml, "<a b=\"x", 0, out int s3);
        Assert.Equal(CodeTokenizer.XmlAttrDq, s3);
        Tok(OndaCodeLanguage.Xml, "<a", 0, out int s4);
        Assert.Equal(CodeTokenizer.XmlTag, s4);
        var t = Tok(OndaCodeLanguage.Xml, "c='1'/>", s4, out int s5);
        Assert.Equal(new[] { "c:Attribute", "=:Punct", "'1':String", "/>:Punct" }, t);
        Assert.Equal(0, s5);
    }

    [Fact]
    public void Xml_entities_cdata_and_declaration()
    {
        Assert.Contains("&amp;:Number", Tok(OndaCodeLanguage.Xml, "a &amp; b"));
        Assert.Equal(new[] { "<![CDATA[ x ]]>:String" }, Tok(OndaCodeLanguage.Xml, "<![CDATA[ x ]]>"));
        Assert.Equal(new[] { "<?xml version=\"1.0\"?>:Attribute" }, Tok(OndaCodeLanguage.Xml, "<?xml version=\"1.0\"?>"));
    }

    [Fact]
    public void PlainText_has_no_tokens()
    {
        Assert.Empty(Tok(OndaCodeLanguage.PlainText, "SELECT 1 // x"));
    }

    [Fact]
    public void Syntax_states_are_invalidated_after_an_edit()
    {
        var doc = new CodeDocument();
        doc.SetText("/*\na\nb");
        var syn = new CodeSyntax(doc) { Language = OndaCodeLanguage.Sql };
        Assert.Equal(CodeTokenizer.InBlockComment, syn.StateAt(2));
        doc.Replace(new CodePos(0, 0), new CodePos(0, 2), "x");
        Assert.Equal(0, syn.StateAt(2));
        Assert.Equal(CodeTokenKind.Comment, new CodeSyntax(doc) { Language = OndaCodeLanguage.Sql }.KindAt(0, 0) == CodeTokenKind.Plain ? CodeTokenKind.Comment : CodeTokenKind.Plain);
    }

    [Fact]
    public void Syntax_kind_at_position()
    {
        var doc = new CodeDocument();
        doc.SetText("select 'a'");
        var syn = new CodeSyntax(doc) { Language = OndaCodeLanguage.Sql };
        Assert.Equal(CodeTokenKind.Keyword, syn.KindAt(0, 2));
        Assert.Equal(CodeTokenKind.Plain, syn.KindAt(0, 6));
        Assert.Equal(CodeTokenKind.String, syn.KindAt(0, 8));
    }

    // ---------------- bul / değiştir ----------------

    [Fact]
    public void FindAll_folds_turkish_letters()
    {
        var d = new CodeDocument();
        d.SetText("ISI ısı İsi\nxisix");
        var m = CodeFind.FindAll(d, "isi", false);
        Assert.Equal(4, m.Count);
        Assert.Equal(new CodePos(0, 8), m[2].Start);
        Assert.Equal(new CodePos(1, 1), m[3].Start);
    }

    [Fact]
    public void FindAll_match_case_is_exact()
    {
        var d = new CodeDocument();
        d.SetText("ISI ısı İsi\nxisix");
        Assert.Single(CodeFind.FindAll(d, "isi", true));
        Assert.Empty(CodeFind.FindAll(d, "", false));
        Assert.Empty(CodeFind.FindAll(d, "a\nb", false));
    }

    [Fact]
    public void FindAll_does_not_overlap()
    {
        var d = new CodeDocument();
        d.SetText("aaaa");
        Assert.Equal(2, CodeFind.FindAll(d, "aa", true).Count);
    }

    [Fact]
    public void Next_wraps_and_goes_backwards()
    {
        var d = new CodeDocument();
        d.SetText("ab ab\nab");
        var m = CodeFind.FindAll(d, "ab", true);
        Assert.Equal(1, CodeFind.Next(m, new CodePos(0, 1), true));
        Assert.Equal(0, CodeFind.Next(m, new CodePos(1, 1), true));
        Assert.Equal(-1, CodeFind.Next(m, new CodePos(1, 1), true, wrap: false));
        Assert.Equal(0, CodeFind.Next(m, new CodePos(0, 3), false));
        Assert.Equal(2, CodeFind.Next(m, new CodePos(0, 0), false));
        Assert.Equal(-1, CodeFind.Next(m, new CodePos(0, 0), false, wrap: false));
        Assert.Equal(1, CodeFind.IndexOf(m, new CodePos(0, 3), new CodePos(0, 5)));
    }

    [Fact]
    public void Matches_compares_with_folding()
    {
        Assert.True(CodeFind.Matches("ISI", "ısı", false));
        Assert.False(CodeFind.Matches("ISI", "ısı", true));
        Assert.False(CodeFind.Matches("ab", "a", false));
        Assert.False(CodeFind.Matches("", "", false));
    }

    // ---------------- parantez eşleştirme ----------------

    static bool Bracket(string text, int line, int col, OndaCodeLanguage lang, out CodePos a, out CodePos b)
    {
        var buf = B(text, line, col, lang);
        return CodeFind.FindBracket(buf.Doc, buf.Syntax, new CodePos(line, col), out a, out b);
    }

    [Fact]
    public void Bracket_matches_nested_and_skips_strings()
    {
        Assert.True(Bracket("f(a[1], \"(\")", 0, 1, OndaCodeLanguage.CSharp, out var a, out var b));
        Assert.Equal(new CodePos(0, 1), a);
        Assert.Equal(new CodePos(0, 11), b);
    }

    [Fact]
    public void Bracket_matches_backwards_from_after_the_closer()
    {
        Assert.True(Bracket("f(a[1], \"(\")", 0, 12, OndaCodeLanguage.CSharp, out var a, out var b));
        Assert.Equal(new CodePos(0, 11), a);
        Assert.Equal(new CodePos(0, 1), b);
    }

    [Fact]
    public void Bracket_matches_across_lines()
    {
        Assert.True(Bracket("{\n  {\n  }\n}", 0, 0, OndaCodeLanguage.CSharp, out _, out var b));
        Assert.Equal(new CodePos(3, 0), b);
    }

    [Fact]
    public void Bracket_unmatched_and_xml_return_false()
    {
        Assert.False(Bracket("(a", 0, 0, OndaCodeLanguage.PlainText, out _, out _));
        Assert.False(Bracket("(a)", 0, 0, OndaCodeLanguage.Xml, out _, out _));
        Assert.False(Bracket("abc", 0, 1, OndaCodeLanguage.PlainText, out _, out _));
    }

    // ---------------- tamamlama süzme ----------------

    static OndaCompletionItem I(string label, OndaCompletionKind k = OndaCompletionKind.Text) => new(label, k);

    [Fact]
    public void Completion_prefix_matches_come_first_then_contains_then_fuzzy()
    {
        var items = new[] { I("Siparisler"), I("ID"), I("SET"), I("SELECT"), I("Reset") };
        var r = CodeFind.FilterCompletions(items, "se").Select(i => i.Label).ToArray();
        Assert.Equal(new[] { "SET", "SELECT", "Reset", "Siparisler" }, r);
    }

    [Fact]
    public void Completion_uses_turkish_folding()
    {
        var r = CodeFind.FilterCompletions(new[] { I("Işık"), I("Kapı") }, "isi");
        Assert.Equal(new[] { "Işık" }, r.Select(i => i.Label).ToArray());
    }

    [Fact]
    public void Completion_empty_word_keeps_provider_order_and_removes_duplicates()
    {
        var items = new[] { I("b"), I("a"), I("b"), I("c", OndaCompletionKind.Keyword), I("c") };
        var r = CodeFind.FilterCompletions(items, "");
        Assert.Equal(new[] { "b", "a", "c", "c" }, r.Select(i => i.Label).ToArray());
        Assert.Empty(CodeFind.FilterCompletions(null, "x"));
        Assert.Single(CodeFind.FilterCompletions(items, "", 1));
    }

    // ---------------- denetim ----------------

    [Fact]
    public void Control_text_lines_and_selection()
    {
        using var ed = new OndaCodeEditor { Text = "hello\r\nworld" };
        Assert.Equal("hello\nworld", ed.Text);
        Assert.Equal(2, ed.LineCount);
        Assert.Equal("world", ed.Lines[1]);
        ed.Select(3, 5);
        Assert.Equal("lo\nwo", ed.SelectedText);
        Assert.Equal(3, ed.SelectionStart);
        Assert.Equal(5, ed.SelectionLength);
        Assert.Equal(2, ed.CaretLine);
        Assert.Equal(3, ed.CaretColumn);
    }

    [Fact]
    public void Control_goto_line_is_one_based_and_clamped()
    {
        using var ed = new OndaCodeEditor { Text = "a\nb\nc" };
        ed.GoToLine(2);
        Assert.Equal((2, 1), (ed.CaretLine, ed.CaretColumn));
        ed.GoToLine(99);
        Assert.Equal(3, ed.CaretLine);
        ed.GoToLine(-4);
        Assert.Equal(1, ed.CaretLine);
    }

    [Fact]
    public void Control_find_replace_and_replace_all()
    {
        using var ed = new OndaCodeEditor { Text = "Isı isi" };
        Assert.True(ed.Find("ISI"));
        Assert.Equal((0, 3), (ed.SelectionStart, ed.SelectionLength));
        Assert.True(ed.Find("ISI"));
        Assert.Equal(4, ed.SelectionStart);
        Assert.False(ed.Find("yok"));
        Assert.Equal(2, ed.FindCount("isi"));
        Assert.Equal(1, ed.FindCount("isi", true));
        Assert.Equal(2, ed.ReplaceAll("isi", "x"));
        Assert.Equal("x x", ed.Text);
    }

    [Fact]
    public void Control_replace_steps_to_the_next_match()
    {
        using var ed = new OndaCodeEditor { Text = "aa aa" };
        Assert.True(ed.Find("aa"));
        Assert.True(ed.Replace("aa", "b"));
        Assert.Equal("b aa", ed.Text);
        Assert.Equal((2, 2), (ed.SelectionStart, ed.SelectionLength));
        Assert.False(ed.Replace("zz", "q"));
    }

    [Fact]
    public void Control_undo_redo_and_read_only()
    {
        using var ed = new OndaCodeEditor();
        ed.InsertText("abc");
        Assert.True(ed.CanUndo);
        ed.Undo();
        Assert.Equal("", ed.Text);
        ed.Redo();
        Assert.Equal("abc", ed.Text);
        ed.ReadOnly = true;
        ed.InsertText("x");
        ed.Undo();
        Assert.Equal("abc", ed.Text);
        Assert.Equal(0, ed.ReplaceAll("a", "b"));
    }

    [Fact]
    public void Control_raises_text_and_caret_events()
    {
        using var ed = new OndaCodeEditor();
        int text = 0, caret = 0;
        ed.TextChanged += (_, _) => text++;
        ed.CaretMoved += (_, _) => caret++;
        ed.InsertText("a\nb");
        Assert.Equal(1, text);
        Assert.True(caret >= 1);
        int c0 = caret;
        ed.Select(0, 1);
        Assert.Equal(c0 + 1, caret);
        ed.Text = "z";
        Assert.Equal(2, text);
    }

    [Fact]
    public void Control_properties_are_forwarded()
    {
        using var ed = new OndaCodeEditor { TabSize = 2, InsertSpaces = false, Language = OndaCodeLanguage.Sql };
        Assert.Equal(2, ed.TabSize);
        ed.InsertText("");
        ed.Text = "a";
        ed.SelectAll();
        ed.SelectionStart = 1;
        Assert.Equal(1, ed.SelectionStart);
        Assert.Equal(OndaCodeLanguage.Sql, ed.Language);
        ed.TabSize = 99;
        Assert.Equal(16, ed.TabSize);
    }

    [Fact]
    public void Control_markers_are_clamped_and_replaceable()
    {
        using var ed = new OndaCodeEditor { Text = "select 1" };
        ed.SetMarkers(new[]
        {
            new OndaCodeMarker(1, 1, 6, "tür"),
            new OndaCodeMarker(99, 99, 3, "taşan", OndaMarkerSeverity.Warning),
            new OndaCodeMarker(1, 3, 1, 5, "çok satırlı", OndaMarkerSeverity.Info),
        });
        Assert.Equal(3, ed.Markers.Count);
        Assert.Equal(OndaMarkerSeverity.Error, ed.Markers[0].Severity);
        Assert.Equal(7, ed.Markers[0].EndColumn);
        ed.ClearMarkers();
        Assert.Empty(ed.Markers);
        ed.SetMarkers(null);
        Assert.Empty(ed.Markers);
    }

    [Fact]
    public void Control_accessibility_exposes_the_current_line()
    {
        using var ed = new OndaCodeEditor { Text = "ilk\nikinci" };
        ed.GoToLine(2);
        var a = (IOndaAccessible)ed;
        Assert.Equal(AccessibleRole.Text, a.A11yRole);
        Assert.Equal("ikinci", a.A11yValue);
        Assert.False(string.IsNullOrEmpty(a.A11yName));
        ed.ReadOnly = true;
        Assert.True((a.A11yState & AccessibleStates.ReadOnly) != 0);
    }

    [Fact]
    public void Strings_have_english_translations()
    {
        var tr = OndaStrings.Turkish();
        var en = OndaStrings.English();
        Assert.NotEqual(tr.CodeNoResults, en.CodeNoResults);
        Assert.Contains("{0}", en.CodeGoToPlaceholder);
        Assert.Contains("{0}", tr.CodeGoToPlaceholder);
    }
}
