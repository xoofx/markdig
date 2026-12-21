// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Extensions.CustomContainers;
using Markdig.Syntax;

namespace Markdig.Tests;

[TestFixture]
public class TestCustomContainers
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseCustomContainers()
        .Build();

    [Test]
    public void Issue232NestedContainersWithBlankLinesStayNested()
    {
        const string markdown =
            ":::section-columns\n" +
            "\n" +
            ":::section-column\n" +
            "\n" +
            "column 1\n" +
            "\n" +
            ":::\n" +
            "\n" +
            ":::section-column\n" +
            "\n" +
            "column 2\n" +
            "\n" +
            ":::\n" +
            "\n" +
            ":::\n";

        Assert.AreEqual(
            "<div class=\"section-columns\">\n" +
            "<div class=\"section-column\"><p>column 1</p>\n" +
            "</div>\n" +
            "<div class=\"section-column\"><p>column 2</p>\n" +
            "</div>\n" +
            "</div>\n",
            Markdown.ToHtml(markdown, Pipeline));
    }

    [Test]
    public void NestedContainersWithTheSameFenceLengthStayNested()
    {
        const string markdown =
            ":::section-columns\n" +
            ":::section-column\n" +
            "column 1\n" +
            ":::\n" +
            ":::section-column\n" +
            "column 2\n" +
            ":::\n" +
            ":::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        Assert.AreEqual(1, document.Count);

        var outer = (CustomContainer)document[0];
        Assert.AreEqual("section-columns", outer.Info);
        Assert.AreEqual(3, outer.OpeningFencedCharCount);
        Assert.AreEqual(3, outer.ClosingFencedCharCount);
        Assert.AreEqual(2, outer.Count);

        var first = (CustomContainer)outer[0];
        var second = (CustomContainer)outer[1];
        Assert.AreEqual("section-column", first.Info);
        Assert.AreEqual("section-column", second.Info);
        Assert.AreEqual(3, first.ClosingFencedCharCount);
        Assert.AreEqual(3, second.ClosingFencedCharCount);

        TestParser.TestSpec(
            markdown,
            "<div class=\"section-columns\">\n" +
            "<div class=\"section-column\"><p>column 1</p>\n" +
            "</div>\n" +
            "<div class=\"section-column\"><p>column 2</p>\n" +
            "</div>\n" +
            "</div>",
            "customcontainers");
    }

    [Test]
    public void NestedContainersCloseInnermostFirst()
    {
        const string markdown =
            ":::outer\n" +
            ":::inner\n" +
            "x\n" +
            ":::\n" +
            ":::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        var outer = (CustomContainer)document[0];
        Assert.AreEqual("outer", outer.Info);
        Assert.AreEqual(3, outer.ClosingFencedCharCount);
        Assert.AreEqual(1, outer.Count);

        var inner = (CustomContainer)outer[0];
        Assert.AreEqual("inner", inner.Info);
        Assert.AreEqual(3, inner.ClosingFencedCharCount);

        Assert.AreEqual(
            "<div class=\"outer\">\n<div class=\"inner\"><p>x</p>\n</div>\n</div>\n",
            Markdown.ToHtml(markdown, Pipeline));
    }

    [Test]
    public void LongerOuterFenceStillNestsShorterInnerContainers()
    {
        const string markdown =
            "::::outer\n" +
            ":::inner\n" +
            "x\n" +
            ":::\n" +
            "::::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        var outer = (CustomContainer)document[0];
        Assert.AreEqual(4, outer.OpeningFencedCharCount);
        Assert.AreEqual(4, outer.ClosingFencedCharCount);
        Assert.AreEqual(1, outer.Count);
        Assert.AreEqual(3, ((CustomContainer)outer[0]).ClosingFencedCharCount);
    }

    [Test]
    public void NestedContainerInsideListItemClosesBeforeTheOuterContainer()
    {
        const string markdown =
            ":::outer\n" +
            "- item\n" +
            "  :::inner\n" +
            "  x\n" +
            "  :::\n" +
            ":::\n";

        var html = Markdown.ToHtml(markdown, Pipeline);
        Assert.AreEqual(
            "<div class=\"outer\">\n<ul>\n<li>item\n<div class=\"inner\">x</div>\n</li>\n</ul>\n</div>\n",
            html);
    }

    [Test]
    public void NestedContainerInsideListItemStillWorksWhenTheOuterFenceIsLonger()
    {
        const string markdown =
            "::::outer\n" +
            "- item\n" +
            "  :::inner\n" +
            "  x\n" +
            "  :::\n" +
            "::::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        var outer = (CustomContainer)document[0];
        Assert.AreEqual(4, outer.ClosingFencedCharCount);
        var list = (ListBlock)outer[0];
        var inner = (CustomContainer)((ListItemBlock)list[0])[1];
        Assert.AreEqual("inner", inner.Info);
        Assert.AreEqual(3, inner.ClosingFencedCharCount);
    }

    [Test]
    public void NestedContainerInsideQuoteClosesBeforeTheOuterContainer()
    {
        const string markdown =
            ":::outer\n" +
            "> :::inner\n" +
            "> x\n" +
            "> :::\n" +
            ":::\n";

        Assert.AreEqual(
            "<div class=\"outer\">\n<blockquote>\n<div class=\"inner\"><p>x</p>\n</div>\n</blockquote>\n</div>\n",
            Markdown.ToHtml(markdown, Pipeline));
    }

    [Test]
    public void TripleNestedContainersCloseFromTheInsideOut()
    {
        const string markdown =
            ":::a\n" +
            ":::b\n" +
            ":::c\n" +
            "x\n" +
            ":::\n" +
            ":::\n" +
            ":::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        var a = (CustomContainer)document[0];
        var b = (CustomContainer)a[0];
        var c = (CustomContainer)b[0];
        Assert.AreEqual("a", a.Info);
        Assert.AreEqual("b", b.Info);
        Assert.AreEqual("c", c.Info);
        Assert.AreEqual(3, a.ClosingFencedCharCount);
        Assert.AreEqual(3, b.ClosingFencedCharCount);
        Assert.AreEqual(3, c.ClosingFencedCharCount);
    }

    [Test]
    public void ClosingFenceLongerThanTheInnerOpeningStillClosesTheInnerContainerFirst()
    {
        const string markdown =
            ":::outer\n" +
            ":::inner\n" +
            "x\n" +
            "::::\n" +
            ":::\n";

        var document = Markdown.Parse(markdown, Pipeline);
        var outer = (CustomContainer)document[0];
        Assert.AreEqual(3, outer.ClosingFencedCharCount);
        var inner = (CustomContainer)outer[0];
        Assert.AreEqual(4, inner.ClosingFencedCharCount);
    }
}
