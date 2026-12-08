using Markdig.Extensions.Yaml;
using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;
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
    [TestCase("---\r\nkey1: value1\n---\r")]
    [TestCase("---  \nkey1: value1\n--- \t\nText\n")]
    [TestCase("---\n--- \t")]
    [TestCase("---\nkey1: value1\n...\nText\n")]
    [TestCase("---\n...\n")]
    [TestCase("---\n---\n\n")]
    [TestCase("---\n---\n\n\nText\n")]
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

    [TestCase("---\r\nkey1: value1\n---\r")]
    [TestCase("---\nkey1: value1\r\n---")]
    public void FrontMatterWithoutTrackTriviaKeepsEachNewLine(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().UseYamlFrontMatter().Build();

        Assert.That(ParseAndRender(markdown, pipeline), Is.EqualTo(markdown));
    }

    [TestCase("Text\n\n---  \nkey1: value1\n...\t\n\nEnd\n")]
    [TestCase("Text\n\n\n  ---\nkey1: value1\n---\n\n\n")]
    public void FrontMatterInMiddleOfDocumentIsPreserved(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .EnableTrackTrivia()
            .Use(new YamlFrontMatterExtension { AllowInMiddleOfDocument = true })
            .Build();

        Assert.That(Markdown.Parse(markdown, pipeline).Descendants<YamlFrontMatterBlock>(), Has.Exactly(1).Items);
        Assert.That(ParseAndRender(markdown, pipeline), Is.EqualTo(markdown));
    }

    [TestCase("+++ \ntitle = \"Hello\"\n+++\t\n\nText\n")]
    [TestCase("+++\n+++\n\n")]
    public void TomlFrontMatterIsPreserved(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().EnableTrackTrivia().UseTomlFrontMatter().Build();

        Assert.That(ParseAndRender(markdown, pipeline), Is.EqualTo(markdown));
    }

    private static string ParseAndRender(string markdown, MarkdownPipeline pipeline)
    {
        var document = Markdown.Parse(markdown, pipeline);
        using var writer = new StringWriter();
        var renderer = new RoundtripRenderer(writer);
        pipeline.Setup(renderer);
        renderer.Write(document);
        return writer.ToString();
    }
}
