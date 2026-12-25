// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Extensions.CustomContainers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace Markdig.Tests;

[TestFixture]
public class TestCustomContainers
{
    [TestCase("::: a\n:::", "<div class=\"a\"></div>\n")]
    [TestCase("::: a b\n:::", "<div class=\"a b\"></div>\n")]
    [TestCase("::: a b c d\n:::", "<div class=\"a b c d\"></div>\n")]
    [TestCase(":::   a  \t b \t\tc  \n:::", "<div class=\"a b c\"></div>\n")]
    [TestCase("::: a b a b\n:::", "<div class=\"a b\"></div>\n")]
    [TestCase("::: a \"b\n:::", "<div class=\"a &quot;b\"></div>\n")]
    [TestCase(":::: a b\n::: c d\n:::\n::::", "<div class=\"a b\">\n<div class=\"c d\"></div>\n</div>\n")]
    [TestCase("``` a b\n```", "<pre><code class=\"language-a\"></code></pre>\n")]
    public void ArgumentsAreRenderedAsClasses(string markdown, string expected)
    {
        Assert.AreEqual(expected, Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseCustomContainers().Build()));
        Assert.AreEqual(expected, Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseAdvancedExtensions().Build()));
    }

    [Test]
    public void ArgumentsAreCombinedWithAttributes()
    {
        var pipeline = new MarkdownPipelineBuilder().UseCustomContainers().UseGenericAttributes().Build();

        Assert.AreEqual(
            "<div id=\"id\" class=\"extra a b c\" key=\"value\"></div>\n",
            Markdown.ToHtml("::: a b c {#id .extra key=value}\n:::", pipeline));
    }

    [Test]
    public void ArgumentsAreRenderedAsClassesWhenTrackingTrivia()
    {
        var pipeline = new MarkdownPipelineBuilder().UseCustomContainers().EnableTrackTrivia().Build();

        Assert.AreEqual("<div class=\"a b\"></div>\n", Markdown.ToHtml("::: a b\n:::", pipeline));
        Assert.AreEqual("<div class=\"a b\"></div>\n", Markdown.ToHtml(":::a b\n:::", pipeline));
    }

    [Test]
    public void ArgumentsAreNotRenderedWhenSwitchedOff()
    {
        var options = new CustomContainerOptions { RenderArgumentsAsClasses = false };
        const string markdown = "::: a b c {#id .extra}\n:::";
        const string expected = "<div id=\"id\" class=\"extra a\"></div>\n";

        // The options apply whether the extension is already registered or not
        Assert.AreEqual(expected, Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseCustomContainers(options).UseGenericAttributes().Build()));
        Assert.AreEqual(expected, Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseCustomContainers(options).UseAdvancedExtensions().Build()));
        Assert.AreEqual(expected, Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseAdvancedExtensions().UseCustomContainers(options).Build()));
    }

    [Test]
    public void NullOptionsUseTheDefaults()
    {
        var pipeline = new MarkdownPipelineBuilder().UseCustomContainers(null).Build();

        Assert.AreEqual("<div class=\"a b\"></div>\n", Markdown.ToHtml("::: a b\n:::", pipeline));
    }

    [Test]
    public void RenderingDoesNotModifyTheDocument()
    {
        var pipeline = new MarkdownPipelineBuilder().UseCustomContainers().Build();
        var document = Markdown.Parse("::: a b c\n:::", pipeline);

        Assert.AreEqual("<div class=\"a b c\"></div>\n", document.ToHtml(pipeline));
        Assert.AreEqual("<div class=\"a b c\"></div>\n", document.ToHtml(pipeline));

        var container = document.Descendants<CustomContainer>().Single();
        Assert.AreEqual("a", container.Info);
        Assert.AreEqual("b c", container.Arguments);
        CollectionAssert.AreEqual(new[] { "a" }, container.GetAttributes().Classes);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void NormalizeKeepsArguments(bool renderArgumentsAsClasses)
    {
        var options = new CustomContainerOptions { RenderArgumentsAsClasses = renderArgumentsAsClasses };
        var pipeline = new MarkdownPipelineBuilder().UseCustomContainers(options).Build();

        Assert.AreEqual("::: a b c\ntext\n:::", Markdown.Normalize("::: a b c\ntext\n:::", pipeline: pipeline));
    }
}
