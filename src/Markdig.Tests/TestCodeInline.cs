namespace Markdig.Tests;

public class TestCodeInline
{
    [Test]
    public void UnpairedCodeInlineWithTrailingChars()
    {
        TestParser.TestSpec("*`\n\f", "<p>*`\n\f</p>");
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
