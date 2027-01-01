// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace Markdig.Tests;

public class TestAutoIdentifiers
{
    private static readonly MarkdownPipeline s_pipeline = new MarkdownPipelineBuilder().UseAutoIdentifiers().Build();

    [TestCase("a|a|a", "a|a-1|a-2")]
    [TestCase("a-1|a|a|a", "a-1|a|a-2|a-3")]
    [TestCase("a|a|a-1|a|a-2|a", "a|a-1|a-1-1|a-2|a-2-1|a-3")]
    [TestCase("a|a|a-3|a|a|a-3", "a|a-1|a-3|a-2|a-4|a-3-1")]
    [TestCase("a|b|a|b|a|b", "a|b|a-1|b-1|a-2|b-2")]
    [TestCase("|section||section-1|", "section|section-1|section-2|section-1-1|section-3")]
    public void TestCollisions(string headings, string expectedIds)
    {
        Assert.That(string.Join("|", GetIds(headings.Split('|'))), Is.EqualTo(expectedIds));
    }

    [TestCase("a", "a")]
    [TestCase("", "section")]
    public void TestManyCollisions(string heading, string baseId)
    {
        const int count = 5000;
        var headings = Enumerable.Repeat(heading, count).ToArray();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var ids = GetIds(headings);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        Assert.That(ids, Is.EqualTo(Enumerable.Range(0, count).Select(i => i == 0 ? baseId : $"{baseId}-{i}")));
        Assert.That(allocated, Is.LessThan(50_000_000));
    }

    private static string[] GetIds(string[] headings)
    {
        var markdown = string.Concat(headings.Select(heading => $"# {heading}\n"));
        return Markdown.Parse(markdown, s_pipeline).Descendants<HeadingBlock>().Select(heading => heading.GetAttributes().Id).ToArray();
    }
}
