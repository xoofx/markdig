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

    [TestCase("[a]: /a\nterm\n\n:   def", "<dl>\n<dt>term</dt>\n<dd>def</dd>\n</dl>\n")]
    [TestCase("term\n\n[a]: /a\n\n:   def", "<dl>\n<dt>term</dt>\n<dd>def</dd>\n</dl>\n")]
    [TestCase("[x]: /x\n\nterm\n\n[a]: /a\n\n:   def", "<dl>\n<dt>term</dt>\n<dd>def</dd>\n</dl>\n")]
    [TestCase("t1\n:   d1\n\n[a]: /a\n\nt2\n:   d2", "<dl>\n<dt>t1</dt>\n<dd>d1</dd>\n<dt>t2</dt>\n<dd>d2</dd>\n</dl>\n")]
    [TestCase("[x]: /x\n\nt1\n:   d1\n\n[a]: /a\n\nt2\n:   d2", "<dl>\n<dt>t1</dt>\n<dd>d1</dd>\n<dt>t2</dt>\n<dd>d2</dd>\n</dl>\n")]
    [TestCase("t1\n:   d1\n\n[a]: /a\n\nt2\n:   d2\n\n[b]: /b\n[c]: /c\n\nt3\n:   [a] [b]",
        "<dl>\n<dt>t1</dt>\n<dd>d1</dd>\n<dt>t2</dt>\n<dd>d2</dd>\n<dt>t3</dt>\n<dd><a href=\"/a\">a</a> <a href=\"/b\">b</a></dd>\n</dl>\n")]
    [TestCase("# h\n\n[a]: /a\n\n:   def", "<h1>h</h1>\n<p>:   def</p>\n")]
    public void DefinitionsDoNotSeparateTermsFromTheirDefinition(string input, string expected)
    {
        var pipeline = new MarkdownPipelineBuilder().UseDefinitionLists().Build();
        Assert.AreEqual(expected, Markdown.ToHtml(input, pipeline));
    }

    [TestCase("[a]: /a\nterm\n:   def\n\n[a]", "<dl>\n<dt>term</dt>\n<dd>def</dd>\n</dl>\n<p><a href=\"/a\">a</a></p>\n")]
    [TestCase("[a]: /a\n[b]: /b\nt1\nt2\n:   [a] [b]", "<dl>\n<dt>t1</dt>\n<dt>t2</dt>\n<dd><a href=\"/a\">a</a> <a href=\"/b\">b</a></dd>\n</dl>\n")]
    [TestCase("[a]: /a\n:   def\n\n[a]", "<p>:   def</p>\n<p><a href=\"/a\">a</a></p>\n")]
    [TestCase("- [a]: /a\n:   def", "<ul>\n<li>:   def</li>\n</ul>\n")]
    [TestCase("[a] text\n:   def", "<dl>\n<dt>[a] text</dt>\n<dd>def</dd>\n</dl>\n")]
    [TestCase("- [a]: /a\n  term\n  :   [a]\n- b", "<ul>\n<li>\n<dl>\n<dt>term</dt>\n<dd><a href=\"/a\">a</a></dd>\n</dl>\n</li>\n<li>b</li>\n</ul>\n")]
    public void DefinitionsBeforeTermsAreNotTerms(string input, string expected)
    {
        var pipeline = new MarkdownPipelineBuilder().UseDefinitionLists().Build();
        Assert.AreEqual(expected, Markdown.ToHtml(input, pipeline));

        var document = Markdown.Parse(input, pipeline);
        AssertOwnership(document);
    }

    [TestCase("- [a]: /a\n\n  text\n- b", "<ul>\n<li><p>text</p>\n</li>\n<li><p>b</p>\n</li>\n</ul>\n")]
    [TestCase("- [a]: /a\n  [b]: /b\n\n  text\n\n  more", "<ul>\n<li><p>text</p>\n<p>more</p>\n</li>\n</ul>\n")]
    public void ParagraphAfterDefinitionsIsWrittenAsTheFirstBlock(string input, string expected)
    {
        Assert.AreEqual(expected, Markdown.ToHtml(input));
    }

    // As in commonmark.js: a definition is a block of the item, so a blank line next to it makes the list loose
    [TestCase("- a\n\n  [b]: /b", "<ul>\n<li><p>a</p>\n</li>\n</ul>\n")]
    [TestCase("- [b]: /b\n\n  a", "<ul>\n<li><p>a</p>\n</li>\n</ul>\n")]
    [TestCase("- a\n  [b]: /b", "<ul>\n<li>a\n[b]: /b</li>\n</ul>\n")]
    [TestCase("- [b]: /b\n  a", "<ul>\n<li>a</li>\n</ul>\n")]
    public void BlankLineNextToDefinitionMakesTheListLoose(string input, string expected)
    {
        Assert.AreEqual(expected, Markdown.ToHtml(input));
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
