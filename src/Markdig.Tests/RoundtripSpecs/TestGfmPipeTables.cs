using Markdig.Extensions.Tables;
using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests.RoundtripSpecs;

[TestFixture]
public class TestGfmPipeTables
{
    private static void AssertGfmPipeTableRoundTrip(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .EnableTrackTrivia()
            .UsePipeTables(new PipeTableOptions { UseGfmRules = true })
            .Build();

        var doc = Markdown.Parse(markdown, pipeline);
        Assert.That(Render(doc, pipeline), Is.EqualTo(markdown));
    }

    private static string Render(MarkdownDocument doc, MarkdownPipeline pipeline)
    {
        using var sw = new StringWriter();
        var renderer = new RoundtripRenderer(sw);
        pipeline.Setup(renderer);
        renderer.Write(doc);

        return sw.ToString();
    }

    [TestCase("| 1 |", 1, "| 1 | x\\|y |")]
    [TestCase("| 1 |", 2, "| 1 |  | x\\|y |")]
    [TestCase("1", 1, "1 | x\\|y")]
    [TestCase("1", 2, "1 |  | x\\|y")]
    public void EditsToPaddedCellsKeepTheirColumn(string row, int column, string expected)
    {
        const string header = "| a | b | c |\r\n| --- | --- | --- |\r\n";
        var pipeline = new MarkdownPipelineBuilder().EnableTrackTrivia()
            .UsePipeTables(new PipeTableOptions { UseGfmRules = true }).Build();
        var doc = Markdown.Parse(header + row, pipeline);
        var table = (Table)doc[0];
        var cell = (TableCell)((TableRow)table[1])[column];
        ((ParagraphBlock)cell[0]).Inline.AppendChild(new LiteralInline("x|y"));

        var output = Render(doc, pipeline);
        Assert.AreEqual(header + expected, output);
        Assert.AreEqual(doc.ToHtml(pipeline), Markdown.ToHtml(output, pipeline));
        Assert.AreEqual(output, Render(doc, pipeline));
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    public void OtherPipelinesRetainTheirExistingRoundtripBehavior(bool gfm, bool trackTrivia)
    {
        var pipeline = new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }
            .UsePipeTables(new PipeTableOptions { UseGfmRules = gfm }).Build();
        var doc = Markdown.Parse("| a | b |\n| --- | --- |\n| 1 | 2 |\n", pipeline);
        using var sw = new StringWriter();
        new RoundtripRenderer(sw).Write(doc);
        Assert.AreEqual(sw.ToString(), Render(doc, pipeline));
    }

    [TestCase("| a | b |\n| --- | --- |\n| 1 | 2 |\n")]
    [TestCase("| a | b |\n| --- | --- |\n| 1 | 2 |")]
    [TestCase("| a | b |\r\n| --- | --- |\r\n| 1 | 2 |\r\n")]
    [TestCase("a | b\n--- | ---\n1 | 2\n")]
    [TestCase("  |  a   |   b  |  \n  | :--- | :---: |\n  | 1 | 2 |\n")]
    [TestCase("| a | b |\n| --- | --- |\n")]
    [TestCase("| a | b |\n| --- | --- |\n| 1 |\n")]
    [TestCase("| | |\n| --- | --- |\n| x | |\n")]
    [TestCase("|||\n|---|---|\n|a|b|\n")]
    [TestCase("| a \\| b | c |\n| --- | --- |\n| x \\| y | z |\n")]
    [TestCase("| **bold** | `code` | [link](https://example.com) |\n| --- | :---: | ---: |\n| *em* | 42 | ok |\n")]
    [TestCase("Before\n\n| a | b |\n| --- | --- |\n| 1 | 2 |\n\nAfter\n")]
    [TestCase("Before\n| a | b |\n| --- | --- |\n| 1 | 2 |\nAfter\n")]
    [TestCase("> | a | b |\n> | --- | --- |\n> | 1 | 2 |\n")]
    [TestCase("- | a | b |\n  | --- | --- |\n  | 1 | 2 |\n")]
    [TestCase("| a | b |\n| --- | --- |\n| 1 | 2 | 3 |\n")]
    [TestCase("a | b\n--- | ---\n1 | 2 | 3\n")]
    [TestCase("| a | b |\n| --- | --- |\n| `x \\| y` | 2 |\n")]
    [TestCase("| a | b |\n| --- | --- |\n| [t](/a\\|b \"x\\|y\") | 2 |\n")]
    [TestCase("| a | b |\n| --- | --- |\n| <b title=\"x\\|y\">q</b> | 2 |\n")]
    [TestCase("> - | a | b |\r\n>   | --- | --- |\r\n>   | 1 | 2 | 3 |\r\n")]
    [TestCase("| a | b |\r\n| --- | --- |\r\n| <https://example.org/a\\|b> | 2 |\r\n")]
    [TestCase("a | b\n--- | ---\n  a\\\\\\|b |  | extra  ")]
    [TestCase("| a | b |\n| --- | --- |\n| 1 |  | 3 |")]
    [TestCase("> a|b\n> --|--\n> \u00a0\n> tail|end")]
    [TestCase("> - a|b\r\n>   --|--\r\n>   \u2003\r\n>   tail|end")]
    [TestCase("before\\|text\r\n| a | b |\r\n| --- | --- |\r\n| x | y |")]
    [TestCase("`a\\|b`\na|b\n--|--\nx|y")]
    public void GfmPipeTableRoundTrip(string markdown)
    {
        AssertGfmPipeTableRoundTrip(markdown);
    }
}
