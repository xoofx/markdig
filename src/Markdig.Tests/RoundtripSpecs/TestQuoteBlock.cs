using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;
using static Markdig.Tests.TestRoundtrip;

namespace Markdig.Tests.RoundtripSpecs;

[TestFixture]
public class TestQuoteBlock
{
    [TestCase(">q")]
    [TestCase(" >q")]
    [TestCase("  >q")]
    [TestCase("   >q")]
    [TestCase("> q")]
    [TestCase(" > q")]
    [TestCase("  > q")]
    [TestCase("   > q")]
    [TestCase(">  q")]
    [TestCase(" >  q")]
    [TestCase("  >  q")]
    [TestCase("   >  q")]

    [TestCase(">q\n>q")]
    [TestCase(">q\n >q")]
    [TestCase(">q\n  >q")]
    [TestCase(">q\n   >q")]
    [TestCase(">q\n> q")]
    [TestCase(">q\n > q")]
    [TestCase(">q\n  > q")]
    [TestCase(">q\n   > q")]
    [TestCase(">q\n>  q")]
    [TestCase(">q\n >  q")]
    [TestCase(">q\n  >  q")]
    [TestCase(">q\n   >  q")]

    [TestCase(" >q\n>q")]
    [TestCase(" >q\n >q")]
    [TestCase(" >q\n  >q")]
    [TestCase(" >q\n   >q")]
    [TestCase(" >q\n> q")]
    [TestCase(" >q\n > q")]
    [TestCase(" >q\n  > q")]
    [TestCase(" >q\n   > q")]
    [TestCase(" >q\n>  q")]
    [TestCase(" >q\n >  q")]
    [TestCase(" >q\n  >  q")]
    [TestCase(" >q\n   >  q")]

    [TestCase("  >q\n>q")]
    [TestCase("  >q\n >q")]
    [TestCase("  >q\n  >q")]
    [TestCase("  >q\n   >q")]
    [TestCase("  >q\n> q")]
    [TestCase("  >q\n > q")]
    [TestCase("  >q\n  > q")]
    [TestCase("  >q\n   > q")]
    [TestCase("  >q\n>  q")]
    [TestCase("  >q\n >  q")]
    [TestCase("  >q\n  >  q")]
    [TestCase("  >q\n   >  q")]

    [TestCase("> q\n>q")]
    [TestCase("> q\n >q")]
    [TestCase("> q\n  >q")]
    [TestCase("> q\n   >q")]
    [TestCase("> q\n> q")]
    [TestCase("> q\n > q")]
    [TestCase("> q\n  > q")]
    [TestCase("> q\n   > q")]
    [TestCase("> q\n>  q")]
    [TestCase("> q\n >  q")]
    [TestCase("> q\n  >  q")]
    [TestCase("> q\n   >  q")]

    [TestCase(" > q\n>q")]
    [TestCase(" > q\n >q")]
    [TestCase(" > q\n  >q")]
    [TestCase(" > q\n   >q")]
    [TestCase(" > q\n> q")]
    [TestCase(" > q\n > q")]
    [TestCase(" > q\n  > q")]
    [TestCase(" > q\n   > q")]
    [TestCase(" > q\n>  q")]
    [TestCase(" > q\n >  q")]
    [TestCase(" > q\n  >  q")]
    [TestCase(" > q\n   >  q")]

    [TestCase("  > q\n>q")]
    [TestCase("  > q\n >q")]
    [TestCase("  > q\n  >q")]
    [TestCase("  > q\n   >q")]
    [TestCase("  > q\n> q")]
    [TestCase("  > q\n > q")]
    [TestCase("  > q\n  > q")]
    [TestCase("  > q\n   > q")]
    [TestCase("  > q\n>  q")]
    [TestCase("  > q\n >  q")]
    [TestCase("  > q\n  >  q")]
    [TestCase("  > q\n   >  q")]

    [TestCase("   > q\n>q")]
    [TestCase("   > q\n >q")]
    [TestCase("   > q\n  >q")]
    [TestCase("   > q\n   >q")]
    [TestCase("   > q\n> q")]
    [TestCase("   > q\n > q")]
    [TestCase("   > q\n  > q")]
    [TestCase("   > q\n   > q")]
    [TestCase("   > q\n>  q")]
    [TestCase("   > q\n >  q")]
    [TestCase("   > q\n  >  q")]
    [TestCase("   > q\n   >  q")]

    [TestCase(">  q\n>q")]
    [TestCase(">  q\n >q")]
    [TestCase(">  q\n  >q")]
    [TestCase(">  q\n   >q")]
    [TestCase(">  q\n> q")]
    [TestCase(">  q\n > q")]
    [TestCase(">  q\n  > q")]
    [TestCase(">  q\n   > q")]
    [TestCase(">  q\n>  q")]
    [TestCase(">  q\n >  q")]
    [TestCase(">  q\n  >  q")]
    [TestCase(">  q\n   >  q")]

    [TestCase(" >  q\n>q")]
    [TestCase(" >  q\n >q")]
    [TestCase(" >  q\n  >q")]
    [TestCase(" >  q\n   >q")]
    [TestCase(" >  q\n> q")]
    [TestCase(" >  q\n > q")]
    [TestCase(" >  q\n  > q")]
    [TestCase(" >  q\n   > q")]
    [TestCase(" >  q\n>  q")]
    [TestCase(" >  q\n >  q")]
    [TestCase(" >  q\n  >  q")]
    [TestCase(" >  q\n   >  q")]

    [TestCase("  >  q\n>q")]
    [TestCase("  >  q\n >q")]
    [TestCase("  >  q\n  >q")]
    [TestCase("  >  q\n   >q")]
    [TestCase("  >  q\n> q")]
    [TestCase("  >  q\n > q")]
    [TestCase("  >  q\n  > q")]
    [TestCase("  >  q\n   > q")]
    [TestCase("  >  q\n>  q")]
    [TestCase("  >  q\n >  q")]
    [TestCase("  >  q\n  >  q")]
    [TestCase("  >  q\n   >  q")]

    [TestCase("   >  q\n>q")]
    [TestCase("   >  q\n >q")]
    [TestCase("   >  q\n  >q")]
    [TestCase("   >  q\n   >q")]
    [TestCase("   >  q\n> q")]
    [TestCase("   >  q\n > q")]
    [TestCase("   >  q\n  > q")]
    [TestCase("   >  q\n   > q")]
    [TestCase("   >  q\n>  q")]
    [TestCase("   >  q\n >  q")]
    [TestCase("   >  q\n  >  q")]
    [TestCase("   >  q\n   >  q")]

    [TestCase(">q\n>q\n>q")]
    [TestCase(">q\n>\n>q")]
    [TestCase(">q\np\n>q")]
    [TestCase(">q\n>\n>\n>q")]
    [TestCase(">q\n>\n>\n>\n>q")]
    [TestCase(">q\n>\n>q\n>\n>q")]
    [TestCase("p\n\n> **q**\n>p\n")]

    [TestCase("> q\np\n> q")] // lazy
    [TestCase("> q\n> q\np")] // lazy

    [TestCase(">>q")]
    [TestCase(" >  >   q")]

    [TestCase("> **q**\n>p\n")]
    [TestCase("> **q**")]
    public void Test(string value)
    {
        RoundTrip(value);
    }

    [TestCase(">     q")] // 5
    [TestCase(">      q")] // 6
    [TestCase(" >     q")] //5
    [TestCase(" >      q")] //6
    [TestCase(" > \tq")]
    [TestCase(">     q\n>     q")] // 5, 5
    [TestCase(">     q\n>      q")] // 5, 6
    [TestCase(">      q\n>     q")] // 6, 5
    [TestCase(">      q\n>      q")] // 6, 6
    [TestCase(">     q\n\n>     5")] // 5, 5
    public void TestIndentedCodeBlock(string value)
    {
        RoundTrip(value);
    }

    [TestCase("\n> q")]
    [TestCase("\n> q\n")]
    [TestCase("\n> q\n\n")]
    [TestCase("> q\n\np")]
    [TestCase("p\n\n> q\n\n# h")]

    [TestCase(">\np")]
    [TestCase(">**b**\n>\n>p\n>\np\n")]
    public void TestParagraph(string value)
    {
        RoundTrip(value);
    }

    [TestCase("> q\n\n# h\n")]
    public void TestAtxHeader(string value)
    {
        RoundTrip(value);
    }

    [TestCase(">- i")]
    [TestCase("> - i")]
    [TestCase(">- i\n>- i")]
    [TestCase(">- >p")]
    [TestCase("> - >p")]
    [TestCase(">- i1\n>- i2\n")]
    [TestCase("> **p** p\n>- i1\n>- i2\n")]
    public void TestUnorderedList(string value)
    {
        RoundTrip(value);
    }

    [TestCase("> *q*\n>p\n")]
    [TestCase("> *q*")]
    public void TestEmphasis(string value)
    {
        RoundTrip(value);
    }

    [TestCase("> **q**\n>p\n")]
    [TestCase("> **q**")]
    public void TestStrongEmphasis(string value)
    {
        RoundTrip(value);
    }

    [TestCase(">p\n")]
    [TestCase(">p\r")]
    [TestCase(">p\r\n")]

    [TestCase(">p\n>p")]
    [TestCase(">p\r>p")]
    [TestCase(">p\r\n>p")]

    [TestCase(">p\n>p\n")]
    [TestCase(">p\r>p\n")]
    [TestCase(">p\r\n>p\n")]

    [TestCase(">p\n>p\r")]
    [TestCase(">p\r>p\r")]
    [TestCase(">p\r\n>p\r")]

    [TestCase(">p\n>p\r\n")]
    [TestCase(">p\r>p\r\n")]
    [TestCase(">p\r\n>p\r\n")]
    public void TestNewline(string value)
    {
        RoundTrip(value);
    }

    [TestCase(">\n>q")]
    [TestCase(">\n>\n>q")]
    [TestCase(">q\n>\n>q")]
    [TestCase(">q\n>\n>\n>q")]
    [TestCase(">q\n> \n>q")]
    [TestCase(">q\n>  \n>q")]
    [TestCase(">q\n>   \n>q")]
    [TestCase(">q\n>\t\n>q")]
    [TestCase(">q\n>\v\n>q")]
    [TestCase(">q\n>\f\n>q")]
    public void TestEmptyLines(string value)
    {
        RoundTrip(value);
    }

    [TestCase(">\n\n")]
    [TestCase(">\r\n\r\n")]
    [TestCase(">\n>\n\n")]
    [TestCase(">\n\np")]
    [TestCase(">\n# h")]
    [TestCase(">\n    c")]
    [TestCase("p\n\n>\n\n\np")]
    [TestCase(">")]
    [TestCase(" >  \t\r\n  >\t\r\n \t\r\np")]
    [TestCase("- >\n- b")]
    [TestCase("- >\n\n  p")]
    [TestCase("1. >\r\n2. b")]
    [TestCase("> >\n>\n> p")]
    [TestCase("> >\n> >\n")]
    [TestCase("> >\n\np")]
    [TestCase(">\n>\t\r\n> - a")]
    [TestCase(">\n> >\n> p")]
    public void TestEmptyQuoteBlock(string value)
    {
        RoundTrip(value);
    }

    [Test]
    public void TestNonBreakingSpaceStartsQuoteContent()
    {
        const string markdown = ">\n>\u00A0";
        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder().EnableTrackTrivia().Build());
        var quote = (QuoteBlock)document[0];

        Assert.That(quote[0], Is.TypeOf<ParagraphBlock>());
        Assert.That(quote[0].LinesBefore, Has.Count.EqualTo(1));
        Assert.That(quote[0].LinesBefore[0].Start, Is.EqualTo(1));
    }

    [Test]
    public void TestEmptyQuoteTrivia()
    {
        const string markdown = ">\r\n> \t\n \n\np";
        var pipeline = new MarkdownPipelineBuilder().EnableTrackTrivia().UsePreciseSourceLocation().Build();
        var document = Markdown.Parse(markdown, pipeline);
        var quote = (QuoteBlock)document[0];

        Assert.That(quote.QuoteLines, Has.Count.EqualTo(2));
        Assert.That(quote.Span, Is.EqualTo(new SourceSpan(0, 5)));
        Assert.That(quote.LinesAfter, Has.Count.EqualTo(1));
        Assert.That(quote.LinesAfter[0].ToString(), Is.EqualTo(" "));
        Assert.That(document[1].LinesBefore, Has.Count.EqualTo(1));
        Assert.That(document[1].LinesBefore[0].Start, Is.EqualTo(9));
    }

    [Test]
    public void TestRenderEmptyQuoteTwice()
    {
        const string markdown = ">\np";
        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder().EnableTrackTrivia().Build());
        var quote = (QuoteBlock)document[0];

        Assert.That(quote.QuoteLines, Has.Count.EqualTo(1));
        Assert.That(quote.LinesAfter, Is.Null);
        Assert.That(document[1].LinesBefore, Is.Null);
        for (int i = 0; i < 2; i++)
        {
            using var writer = new StringWriter();
            new RoundtripRenderer(writer).Write(document);
            Assert.That(writer.ToString(), Is.EqualTo(markdown));
            Assert.That(quote.Count, Is.Zero);
        }
    }

    // Lazy continuation lines indented by 4 or more spaces
    [TestCase(">p\n    p\n>p")]
    [TestCase("> p\n     p\n> p\n")]
    [TestCase(">p\n\tp\n>p")]
    [TestCase("> - p\n    p\n> p")]
    [TestCase(">p\n    p\n>---")]
    public void TestIndentedLazyLines(string value)
    {
        RoundTrip(value);
    }

    // A tab after the quote char, also when the quote marker consumes all of it
    [TestCase("  >\tfoo")]
    [TestCase("  >\tfoo\n  >\tbar")]
    [TestCase("  > a\n  >\n  >\tb")]
    [TestCase("  >\t\n  >\tb")]
    [TestCase("   > a\n   >\n   >\tb")]
    [TestCase("   > a\n   >\n   >\t\tb")]
    public void TestTabAfterQuoteChar(string value)
    {
        RoundTrip(value);
    }
}
