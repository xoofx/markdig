namespace Markdig.Tests;

[TestFixture]
public class TestPlainText
{
    [Test]
    [TestCase(/* markdownText: */ "foo bar", /* expected: */ "foo bar\n")]
    [TestCase(/* markdownText: */ "foo\nbar", /* expected: */ "foo\nbar\n")]
    [TestCase(/* markdownText: */ "*foo\nbar*", /* expected: */ "foo\nbar\n")]
    [TestCase(/* markdownText: */ "[foo\nbar](http://example.com)", /* expected: */ "foo\nbar\n")]
    [TestCase(/* markdownText: */ "<http://foo.bar.baz>", /* expected: */ "http://foo.bar.baz\n")]
    [TestCase(/* markdownText: */ "# foo bar", /* expected: */ "foo bar\n")]
    [TestCase(/* markdownText: */ "# foo\nbar", /* expected: */ "foo\nbar\n")]
    [TestCase(/* markdownText: */ "> foo", /* expected: */ "foo\n")]
    [TestCase(/* markdownText: */ "> foo\nbar\n> baz", /* expected: */ "foo\nbar\nbaz\n")]
    [TestCase(/* markdownText: */ "`foo`", /* expected: */ "foo\n")]
    [TestCase(/* markdownText: */ "`foo\nbar`", /* expected: */ "foo bar\n")] // new line within codespan is treated as whitespace (Example317)
    [TestCase(/* markdownText: */ "```\nfoo bar\n```", /* expected: */ "foo bar\n")]
    [TestCase(/* markdownText: */ "- foo\n- bar\n- baz", /* expected: */ "foo\nbar\nbaz\n")]
    [TestCase(/* markdownText: */ "- foo<baz", /* expected: */ "foo<baz\n")]
    [TestCase(/* markdownText: */ "- foo&lt;baz", /* expected: */ "foo<baz\n")]
    [TestCase(/* markdownText: */ "## foo `bar::baz >`", /* expected: */ "foo bar::baz >\n")]
    public void TestPlainEnsureNewLine(string markdownText, string expected)
    {
        var actual = Markdown.ToPlainText(markdownText);
        Assert.AreEqual(expected, actual);
    }

    [Test]
    [TestCase(/* markdownText: */ "```\nConsole.WriteLine(\"Hello, World!\");\n```", /* expected: */ "Console.WriteLine(\"Hello, World!\");\n")]
    public void TestPlainCodeBlock(string markdownText, string expected)
    {
        var actual = Markdown.ToPlainText(markdownText);
        Assert.AreEqual(expected, actual);
    }

    [Test]
    [TestCase(/* markdownText: */ ":::\nfoo\n:::", /* expected: */ "foo\n", /*extensions*/ "customcontainers|advanced")]
    [TestCase(/* markdownText: */ ":::bar\nfoo\n:::", /* expected: */ "foo\n", /*extensions*/ "customcontainers+attributes|advanced")]
    [TestCase(/* markdownText: */ "::foo::", /* expected: */ "foo\n", /*extensions*/ "customcontainers|advanced")]
    [TestCase(/* markdownText: */ "| Header1 | Header2 | Header3 |\n|--|--|--|\nt**es**t|value2|value3", /* expected: */ "Header1 Header2 Header3 test value2 value3","pipetables")]
    [TestCase(/* markdownText: */ "foo[^1]\n\n[^1]: bar", /* expected: */ "foo\nbar\n", /*extensions*/ "footnotes|advanced")]
    [TestCase(/* markdownText: */ "foo[^1] bar[^2] baz[^1]\n\n[^1]: one\n\n[^2]: two", /* expected: */ "foo bar baz\none\ntwo\n", /*extensions*/ "footnotes|advanced")]
    [TestCase(/* markdownText: */ "![clip](clip.mp4)", /* expected: */ "clip\n", /*extensions*/ "medialinks|advanced")]
    [TestCase(/* markdownText: */ "![yt](https://www.youtube.com/watch?v=dQw4w9WgXcQ)", /* expected: */ "yt\n", /*extensions*/ "medialinks|advanced")]
    [TestCase(/* markdownText: */ "> [!NOTE]\n> Hello world", /* expected: */ "Note\nHello world\n", /*extensions*/ "alerts|advanced")]
    [TestCase(/* markdownText: */ "> [!WARNING]\n> Watch out", /* expected: */ "Warning\nWatch out\n", /*extensions*/ "alerts|advanced")]
    [TestCase(/* markdownText: */ "> [!Tip]\n> Helpful hint", /* expected: */ "Tip\nHelpful hint\n", /*extensions*/ "alerts|advanced")]
    [TestCase(/* markdownText: */ "Term\n:   Definition", /* expected: */ "Term\nDefinition\n", /*extensions*/ "definitionlists|advanced")]
    [TestCase(/* markdownText: */ "Term 1\nTerm 2\n:   Def 1\n:   Def 2", /* expected: */ "Term 1\nTerm 2\nDef 1\nDef 2\n", /*extensions*/ "definitionlists|advanced")]
    [TestCase(/* markdownText: */ "^^^\nBody\n^^^ Caption", /* expected: */ "Body\nCaption\n", /*extensions*/ "figures|advanced")]
    [TestCase(/* markdownText: */ "^^ Footer text", /* expected: */ "Footer text\n", /*extensions*/ "footers|advanced")]
    public void TestPlainWithExtensions(string markdownText, string expected, string extensions)
    {
        TestParser.TestSpec(markdownText, expected, extensions, plainText: true);
    }

    public static void TestSpec(string markdownText, string expected, string extensions, string context = null)
    {
        TestParser.TestSpec(markdownText, expected, extensions, plainText: true, context: context);
    }
}
