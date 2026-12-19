using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

public class TestCodeInline
{
    [Test]
    public void UnpairedCodeInlineWithTrailingChars()
    {
        TestParser.TestSpec("*`\n\f", "<p>*`\n\f</p>");
    }

    [TestCase("\r")]
    [TestCase("\n")]
    [TestCase("\r\n")]
    public void EscapedBacktickBeforeMultilineCodeSpan(string newline)
    {
        TestParser.TestSpec($"\\``{newline}x `", "<p>`<code>x</code></p>");
        TestParser.TestSpec($"\\``{newline}`", "<p>`<code> </code></p>");
    }

    [Test]
    public void EscapedBacktickIsOutsideCodeSpan()
    {
        const string markdown = "> x\r\n> \\``` a\r\n> b ``";
        var pipeline = new MarkdownPipelineBuilder().UsePreciseSourceLocation().EnableTrackTrivia().Build();
        var code = Markdown.Parse(markdown, pipeline).Descendants<CodeInline>().Single();

        Assert.That(code.Span, Is.EqualTo(new SourceSpan(9, markdown.Length - 1)));
        Assert.That(code.Line, Is.EqualTo(1));
        Assert.That(code.Column, Is.EqualTo(4));
        Assert.That(code.DelimiterCount, Is.EqualTo(2));
        Assert.That(code.Content, Is.EqualTo("a b"));
        Assert.That(code.ContentWithTrivia.ToString(), Is.EqualTo(" a\r\nb "));
    }

    [Test]
    public void EscapedBacktickBeforeCodeSpan()
    {
        // An escaped backtick is not part of a backtick string, so the next backtick can open a code span.
        TestParser.TestSpec("\\``a`", "<p>`<code>a</code></p>");
        TestParser.TestSpec("x\\``a` y", "<p>x`<code>a</code> y</p>");
        TestParser.TestSpec("\\```a``", "<p>`<code>a</code></p>");
        TestParser.TestSpec("\\\\``a`", "<p>\\``a`</p>");
    }
}
