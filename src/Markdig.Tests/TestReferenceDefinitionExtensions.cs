// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Renderers.Normalize;
using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;

namespace Markdig.Tests;

[TestFixture]
public class TestReferenceDefinitionExtensions
{
    [Test, Combinatorial]
    public void MixedExtensionsKeepOneSourceOwner(
        [Values("Advanced", "AutoIdentifiers", "Footnotes")] string extension,
        [Values(false, true)] bool trackTrivia,
        [Values("ParsedFirst", "FootnoteFirst", "HeadingFirst")] string order)
    {
        var pipeline = CreatePipeline(extension, trackTrivia);
        var document = Markdown.Parse(CreateInput(order), pipeline);
        var definitions = document.Descendants<LinkReferenceDefinition>().ToArray();
        var parsed = definitions.Where(d => d.Label is "a" or "b").ToArray();
        var groups = document.Descendants<LinkReferenceDefinitionGroup>().ToArray();

        Assert.AreEqual(extension == "AutoIdentifiers" ? 3 : 2, definitions.Length);
        Assert.IsEmpty(groups);
        Assert.AreEqual(2, parsed.Length);
        Assert.AreEqual(2, parsed.Distinct(ReferenceEqualityComparer.Instance).Count());
        Assert.AreEqual(definitions.Length, definitions.Distinct(ReferenceEqualityComparer.Instance).Count());
        AssertOwnership(document);

        foreach (var definition in parsed)
        {
            Assert.True(definition.Parent.Any(child => ReferenceEquals(child, definition)));
            Assert.True(document.TryGetLinkReferenceDefinition(definition.Label, out var registered));
            Assert.AreSame(definition, registered);
            Assert.AreSame(definition, document.FindBlockAtPosition(definition.LabelSpan.Start));
            Assert.AreSame(definition, document.FindClosestBlock(definition.Line));
        }

        var registry = document.GetLinkReferenceDefinitions(false);
        Assert.IsNull(registry.Parent);
        Assert.AreSame(registry, document.GetLinkReferenceDefinitions(true));
        document.SetLinkReferenceDefinition("extension", new LinkReferenceDefinition("extension", "/extension", null), true);
        Assert.IsNull(registry.Parent);
        Assert.AreEqual(definitions.Length, document.Descendants<LinkReferenceDefinition>().Count());
        AssertOwnership(document);
    }

    [Test, Combinatorial]
    public void MixedExtensionsRenderParsedDefinitionsOnce(
        [Values("Advanced", "AutoIdentifiers", "Footnotes")] string extension,
        [Values(false, true)] bool trackTrivia,
        [Values("ParsedFirst", "FootnoteFirst", "HeadingFirst")] string order)
    {
        var input = CreateInput(order);
        var pipeline = CreatePipeline(extension, trackTrivia);
        var document = Markdown.Parse(input, pipeline);
        using var normalizedWriter = new StringWriter();
        var normalizer = new NormalizeRenderer(normalizedWriter);
        pipeline.Setup(normalizer);
        normalizer.Render(document);
        var normalized = normalizedWriter.ToString();

        Assert.AreEqual(1, Count(normalized, "[a]: /a"));
        Assert.AreEqual(1, Count(normalized, "[b]: /b"));
        Assert.Less(normalized.IndexOf("[a]: /a", StringComparison.Ordinal), normalized.IndexOf("[b]: /b", StringComparison.Ordinal));

        using var roundtripWriter = new StringWriter();
        var roundtripRenderer = new RoundtripRenderer(roundtripWriter);
        pipeline.Setup(roundtripRenderer);
        roundtripRenderer.Render(document);
        var roundtrip = roundtripWriter.ToString();
        if (trackTrivia)
        {
            Assert.AreEqual(1, Count(roundtrip, "[a]: /a"));
            Assert.AreEqual(1, Count(roundtrip, "[b]: /b"));
            Assert.AreEqual(0, Count(roundtrip, "[]:"));
            if (extension == "AutoIdentifiers")
            {
                Assert.AreEqual(input, roundtrip);
            }
        }
    }

    [Test]
    public void StandaloneAttributesSkipDefinitions()
    {
        const string input = "[a]: /a\n\n{.red}\n\n[b]: /b\n[c]: /c\n\n# Hi";
        var pipeline = new MarkdownPipelineBuilder().UseGenericAttributes().Build();
        Assert.AreEqual("<h1 class=\"red\">Hi</h1>\n", Markdown.ToHtml(input, pipeline));
    }

    [Test]
    public void DefinitionsDoNotWrapSimpleDefinitionListParagraphs()
    {
        const string input = "[a]: /a\n\nterm\n: [b]: /b\n  [a]";
        var pipeline = new MarkdownPipelineBuilder().UseDefinitionLists().Build();
        Assert.AreEqual("<dl>\n<dt>term</dt>\n<dd><a href=\"/a\">a</a></dd>\n</dl>\n", Markdown.ToHtml(input, pipeline));
    }

    [TestCase("[a]")]
    [TestCase("[a] [^n]")]
    public void DefinitionsInMovedOrDroppedFootnotesKeepPrecedence(string body)
    {
        var input = "[^n]: [a]: /first\n\n[a]: /last\n\n" + body;
        var pipeline = new MarkdownPipelineBuilder().UseFootnotes().Build();
        var normalized = Markdown.Normalize(input, pipeline: pipeline);
        Assert.True(Markdown.Parse(normalized, pipeline).TryGetLinkReferenceDefinition("a", out var definition));
        Assert.AreEqual("/first", definition.Url);
        Assert.AreEqual(1, Count(normalized, "[a]: /first"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FootnoteLabelsRemainLocatableWithParsedDefinitions(bool trackTrivia)
    {
        const string input = "[a]: /a\n\n[^n]: Note\n\n[a] [^n]";
        var pipeline = new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }.UseFootnotes().Build();
        var document = Markdown.Parse(input, pipeline);
        Assert.True(document.TryGetLinkReferenceDefinition("^n", out var footnote));
        Assert.AreSame(footnote, document.FindBlockAtPosition(footnote.LabelSpan.Start));
    }

    private static void AssertOwnership(ContainerBlock container)
    {
        foreach (var child in container)
        {
            Assert.AreSame(container, child.Parent);
            if (child is ContainerBlock nested)
            {
                AssertOwnership(nested);
            }
        }
    }

    private static int Count(string text, string value) => text.Split(new[] { value }, StringSplitOptions.None).Length - 1;

    private static MarkdownPipeline CreatePipeline(string extension, bool trackTrivia)
    {
        var builder = new MarkdownPipelineBuilder();
        builder.TrackTrivia = trackTrivia;
        switch (extension)
        {
            case "Advanced": builder.UseAdvancedExtensions(); break;
            case "AutoIdentifiers": builder.UseAutoIdentifiers(); break;
            case "Footnotes": builder.UseFootnotes(); break;
        }
        return builder.Build();
    }

    private static string CreateInput(string order)
    {
        const string parsed = "[a]: /a\n\n";
        const string footnote = "[^n]: Note\n\n";
        const string heading = "# Heading\n\n";
        const string body = "See [a], [b], [Heading] and[^n].\n\n[b]: /b\n";
        return order switch
        {
            "ParsedFirst" => parsed + heading + body + "\n" + footnote,
            "FootnoteFirst" => footnote + parsed + heading + body,
            _ => heading + parsed + body + "\n" + footnote
        };
    }
}
