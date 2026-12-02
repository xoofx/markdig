using Markdig.Renderers.Roundtrip;
using static Markdig.Tests.TestRoundtrip;

namespace Markdig.Tests.RoundtripSpecs;

[TestFixture]
public class TestYamlFrontMatterBlock
{
    [TestCase("---\nkey1: value1\nkey2: value2\n---\n\nContent\n")]
    [TestCase("---\nkey1: value1\n---")]
    [TestCase("---\n---\n")]
    [TestCase("---\r\n---\r\n")]
    [TestCase("---\r\nkey1: value1\r\n---\r\n")]
    [TestCase("---\r---\r")]
    [TestCase("No front matter")]
    [TestCase("Looks like front matter but actually is not\n---\nkey1: value1\nkey2: value2\n---")]
    public void FrontMatterBlockIsPreserved(string value)
    {
        RoundTrip(value);
    }

    [Test]
    public void EmptyFrontMatterWithoutTrackTriviaKeepsClosingNewLine()
    {
        var pipeline = new MarkdownPipelineBuilder().UseYamlFrontMatter().Build();
        var document = Markdown.Parse("---\n---\n# Heading\n", pipeline);
        using var writer = new StringWriter();
        var renderer = new RoundtripRenderer(writer);
        pipeline.Setup(renderer);

        renderer.Write(document);

        Assert.That(writer.ToString(), Does.StartWith("---\n---\n"));
    }
}
