using Markdig.Extensions.Tables;
using Markdig.Renderers.Roundtrip;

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
        using var sw = new StringWriter();
        var renderer = new RoundtripRenderer(sw);
        pipeline.Setup(renderer);
        renderer.Write(doc);

        Assert.That(sw.ToString(), Is.EqualTo(markdown));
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
    public void GfmPipeTableRoundTrip(string markdown)
    {
        AssertGfmPipeTableRoundTrip(markdown);
    }
}
