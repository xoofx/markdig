// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

namespace Markdig.Tests;

// https://github.com/xoofx/markdig/issues/1040
[TestFixture]
public class TestReferenceExpansionLimit
{
    [Test]
    public void LongAddressIsNotExpandedPastTheLimit()
    {
        var url = "http://x/" + new string('a', 60_000);
        var html = Markdown.ToHtml($"[a]: {url}\n\n[a] [a] [a]");

        Assert.That(Count(html, url), Is.EqualTo(1));
        Assert.That(Count(html, "[a]"), Is.EqualTo(2));
    }

    [Test]
    public void LongTitleIsNotExpandedPastTheLimit()
    {
        var title = new string('t', 60_000);
        var html = Markdown.ToHtml($"[a]: /url \"{title}\"\n\n[a] [a]");

        Assert.That(Count(html, title), Is.EqualTo(1));
        Assert.That(Count(html, "[a]"), Is.EqualTo(1));
    }

    [Test]
    public void LongAbbreviationTitleIsNotExpandedPastTheLimit()
    {
        var title = new string('b', 60_000);
        var pipeline = new MarkdownPipelineBuilder().UseAbbreviations().Build();
        var html = Markdown.ToHtml($"*[a]: {title}\n\na a a", pipeline);

        Assert.That(Count(html, "<abbr"), Is.EqualTo(1));
        Assert.That(Count(html, title), Is.EqualTo(1));
        Assert.That(html, Does.Contain(">a</abbr> a a"));
    }

    [Test]
    public void LinkReferencesAndAbbreviationsShareTheLimit()
    {
        var url = "http://x/" + new string('a', 40_000);
        var title = new string('b', 40_000);
        var pipeline = new MarkdownPipelineBuilder().UseAbbreviations().Build();
        var markdown = $"[a]: {url}\n\n*[b]: {title}\n\n[a] [a] b";
        var html = Markdown.ToHtml(markdown, pipeline);

        Assert.That(Count(html, url), Is.EqualTo(2));
        Assert.That(Count(html, "<abbr"), Is.EqualTo(0));
    }

    [Test]
    public void OrdinaryDefinitionsAreExpandedEveryTime()
    {
        var uses = string.Join(" ", Enumerable.Repeat("[a]", 100));
        var html = Markdown.ToHtml($"[a]: /url \"title\"\n\n{uses}");

        Assert.That(Count(html, "href=\"/url\""), Is.EqualTo(100));
    }

    private static int Count(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal);
             index >= 0;
             index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
