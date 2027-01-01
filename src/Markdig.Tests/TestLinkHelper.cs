// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Text;

using Markdig.Helpers;
using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

[TestFixture]
public class TestLinkHelper
{
    [Test]
    public void TestUrlSimple()
    {
        var text = new StringSlice("toto tutu");
        Assert.True(LinkHelper.TryParseUrl(ref text, out string link, out _));
        Assert.AreEqual("toto", link);
        Assert.AreEqual(' ', text.CurrentChar);
    }

    [Test]
    public void TestUrlUrl()
    {
        var text = new StringSlice("http://google.com)");
        Assert.True(LinkHelper.TryParseUrl(ref text, out string link, out _));
        Assert.AreEqual("http://google.com", link);
        Assert.AreEqual(')', text.CurrentChar);
    }

    [Test]
    [TestCase("http://google.com.")]
    [TestCase("http://google.com. ")]
    public void TestUrlTrailingFullStop(string uri)
    {
        var text = new StringSlice(uri);
        Assert.True(LinkHelper.TryParseUrl(ref text, out string link, out _, true));
        Assert.AreEqual("http://google.com", link);
        Assert.AreEqual('.', text.CurrentChar);
    }

    [Test]
    public void TestUrlNestedParenthesis()
    {
        var text = new StringSlice("(toto)tutu(tata) nooo");
        Assert.True(LinkHelper.TryParseUrl(ref text, out string link, out _));
        Assert.AreEqual("(toto)tutu(tata)", link);
        Assert.AreEqual(' ', text.CurrentChar);
    }

    [Test]
    [TestCase(32, true)]
    [TestCase(33, false)]
    public void TestUrlNestedParenthesisLimit(int depth, bool isValid)
    {
        var url = new string('(', depth) + "a" + new string(')', depth);
        var text = new StringSlice(url + " nooo");
        Assert.AreEqual(isValid, LinkHelper.TryParseUrl(ref text, out string link, out _));
        Assert.AreEqual(isValid ? url : null, link);

        text = new StringSlice(url + " nooo");
        Assert.AreEqual(isValid, LinkHelper.TryParseUrlTrivia(ref text, out link, out _));
    }

    [Test]
    public void TestUrlAlternate()
    {
        var text = new StringSlice("<toto_tata_tutu> nooo");
        Assert.True(LinkHelper.TryParseUrl(ref text, out string link, out _));
        Assert.AreEqual("toto_tata_tutu", link);
        Assert.AreEqual(' ', text.CurrentChar);
    }

    [Test]
    public void TestUrlAlternateInvalid()
    {
        var text = new StringSlice("<toto_tata_tutu");
        Assert.False(LinkHelper.TryParseUrl(ref text, out string link, out _));
    }

    [Test]
    public void TestTitleSimple()
    {
        var text = new StringSlice(@"'tata\tutu\''");
        Assert.True(LinkHelper.TryParseTitle(ref text, out string title, out _));
        Assert.AreEqual(@"tata\tutu'", title);
    }

    [Test]
    public void TestTitleSimpleAlternate()
    {
        var text = new StringSlice(@"""tata\tutu\"""" ");
        Assert.True(LinkHelper.TryParseTitle(ref text, out string title, out _));
        Assert.AreEqual(@"tata\tutu""", title);
        Assert.AreEqual(' ', text.CurrentChar);
    }

    [Test]
    [TestCase(@"(tata\(tutu\))", true)]
    [TestCase("(tata(tutu))", false)]
    [TestCase("'tata(tutu)'", true)]
    public void TestTitleUnescapedParenthesis(string input, bool isValid)
    {
        var text = new StringSlice(input);
        Assert.AreEqual(isValid, LinkHelper.TryParseTitle(ref text, out _, out _));

        text = new StringSlice(input);
        Assert.AreEqual(isValid, LinkHelper.TryParseTitleTrivia(ref text, out _, out _));
    }

    // A failed destination or title must stop where it becomes invalid instead of scanning the rest of the text
    [Test]
    public void TestInvalidUrlAndTitleStopEarly()
    {
        var tail = new string('a', 1000) + ")";

        var text = new StringSlice(new string('(', 33) + tail);
        Assert.False(LinkHelper.TryParseUrl(ref text, out _, out _));
        Assert.AreEqual(32, text.Start);

        text = new StringSlice(new string('(', 33) + tail);
        Assert.False(LinkHelper.TryParseUrlTrivia(ref text, out _, out _));
        Assert.AreEqual(32, text.Start);

        text = new StringSlice("(a(" + tail);
        Assert.False(LinkHelper.TryParseTitle(ref text, out _, out _));
        Assert.AreEqual(2, text.Start);

        text = new StringSlice("(a(" + tail);
        Assert.False(LinkHelper.TryParseTitleTrivia(ref text, out _, out _));
        Assert.AreEqual(2, text.Start);
    }

    [Test]
    public void TestTitleMultiline()
    {
        var text = new StringSlice("'this\ris\r\na\ntitle'");
        Assert.True(LinkHelper.TryParseTitle(ref text, out string title, out _));
        Assert.AreEqual("this\ris\r\na\ntitle", title);
    }

    [Test]
    public void TestTitleMultilineWithSpaceAndBackslash()
    {
        var text = new StringSlice("'a\n\\ \\\ntitle'");
        Assert.True(LinkHelper.TryParseTitle(ref text, out string title, out _));
        Assert.AreEqual("a\n\\ \\\ntitle", title);
    }

    [Test]
    public void TestUrlAndTitle()
    {
        //                           0         1         2         3
        //                           0123456789012345678901234567890123456789
        var text = new StringSlice(@"(http://google.com 'this is a title')ABC");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual("http://google.com", link);
        Assert.AreEqual("this is a title", title);
        Assert.AreEqual(new SourceSpan(1, 17), linkSpan);
        Assert.AreEqual(new SourceSpan(19, 35), titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }

    [Test]
    public void TestUrlEmptyAndTitleNull()
    {
        //                           01234
        var text = new StringSlice(@"(<>)A");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual(string.Empty, link);
        Assert.AreEqual(null, title);
        Assert.AreEqual(new SourceSpan(1, 2), linkSpan);
        Assert.AreEqual(SourceSpan.Empty, titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }

    [Test]
    public void TestUrlEmptyAndTitleNull2()
    {
        //                           012345
        var text = new StringSlice(@"( <> )A");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual(string.Empty, link);
        Assert.AreEqual(null, title);
        Assert.AreEqual(new SourceSpan(2, 3), linkSpan);
        Assert.AreEqual(SourceSpan.Empty, titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }


    [Test]
    public void TestUrlEmptyWithTitleWithMultipleSpaces()
    {
        //                           0         1         2
        //                           0123456789012345678901234567
        var text = new StringSlice(@"(   <>      'toto'       )A");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual(string.Empty, link);
        Assert.AreEqual("toto", title);
        Assert.AreEqual(new SourceSpan(4, 5), linkSpan);
        Assert.AreEqual(new SourceSpan(12, 17), titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }

    [Test]
    public void TestUrlEmpty()
    {
        var text = new StringSlice(@"()A");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual(string.Empty, link);
        Assert.AreEqual(null, title);
        Assert.AreEqual(SourceSpan.Empty, linkSpan);
        Assert.AreEqual(SourceSpan.Empty, titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }

    [Test]
    public void TestMultipleLines()
    {
        //                          0          1         2          3
        //                          01 2345678901234567890 1234567890123456789
        var text = new StringSlice("(\n<http://google.com>\n    'toto' )A");
        Assert.True(LinkHelper.TryParseInlineLink(ref text, out string link, out string title, out SourceSpan linkSpan, out SourceSpan titleSpan));
        Assert.AreEqual("http://google.com", link);
        Assert.AreEqual("toto", title);
        Assert.AreEqual(new SourceSpan(2, 20), linkSpan);
        Assert.AreEqual(new SourceSpan(26, 31), titleSpan);
        Assert.AreEqual('A', text.CurrentChar);
    }

    [Test]
    public void TestLabelSimple()
    {
        //                          01234
        var text = new StringSlice("[foo]");
        Assert.True(LinkHelper.TryParseLabel(ref text, out string label, out SourceSpan labelSpan));
        Assert.AreEqual(new SourceSpan(1, 3), labelSpan);
        Assert.AreEqual("foo", label);
    }

    [Test]
    public void TestLabelEscape()
    {
        //                           012345678
        var text = new StringSlice(@"[fo\[\]o]");
        Assert.True(LinkHelper.TryParseLabel(ref text, out string label, out SourceSpan labelSpan));
        Assert.AreEqual(new SourceSpan(1, 7), labelSpan);
        Assert.AreEqual(@"fo[]o", label);
    }

    [Test]
    public void TestLabelEscape2()
    {
        //                           0123
        var text = new StringSlice(@"[\]]");
        Assert.True(LinkHelper.TryParseLabel(ref text, out string label, out SourceSpan labelSpan));
        Assert.AreEqual(new SourceSpan(1, 2), labelSpan);
        Assert.AreEqual(@"]", label);
    }

    // Public labels retain the existing decoding of escaped brackets and backslashes.
    [TestCase(@"[\x]", @"\x", 1, 2)]
    [TestCase(@"[C\#]", @"C\#", 1, 3)]
    [TestCase(@"[a\\]", @"a\", 1, 3)]
    [TestCase(@"[a\\\]b]", @"a\]b", 1, 6)]
    [TestCase(@"[a\  b]", @"a\ b", 1, 5)]
    [TestCase(@"[\ ]", @"\ ", 1, 2)]
    [TestCase(@"[a\   ]", @"a\ ", 1, 3)]
    [TestCase(@"[a\\ ]", @"a\", 1, 3)]
    public void TestLabelKeepsBackslashes(string text, string expectedLabel, int start, int end)
    {
        Assert.True(LinkHelper.TryParseLabel(new StringSlice(text), out string label, out SourceSpan labelSpan));
        Assert.AreEqual(expectedLabel, label);
        Assert.AreEqual(new SourceSpan(start, end), labelSpan);

        var slice = new StringSlice(text);
        Assert.True(LinkHelper.TryParseLabelTrivia(ref slice, out label, out labelSpan));
        Assert.AreEqual(expectedLabel, label);
        Assert.AreEqual(new SourceSpan(start, end), labelSpan);
    }

    // Same links as cmark: any backslash escape is allowed in a label
    [TestCase(@"[C\#]", @"C\#", "<p><a href=\"/url\">C#</a></p>")]
    [TestCase(@"[my\_func][]", @"my\_func", "<p><a href=\"/url\">my_func</a></p>")]
    [TestCase(@"[docs][my\_func]", @"my\_func", "<p><a href=\"/url\">docs</a></p>")]
    [TestCase(@"![x][a\*b]", @"a\*b", "<p><img src=\"/url\" alt=\"x\" /></p>")]
    [TestCase(@"[a\b]", @"a\b", "<p><a href=\"/url\">a\\b</a></p>")]
    [TestCase(@"[a\]b]", @"a\]b", "<p><a href=\"/url\">a]b</a></p>")]
    [TestCase(@"[x][a\[b]", @"a\[b", "<p><a href=\"/url\">x</a></p>")]
    [TestCase(@"[a\\]", @"a\\", "<p><a href=\"/url\">a\\</a></p>")]
    // Labels are compared as written, not by the text they render
    [TestCase(@"[x][C#]", @"C\#", null)]
    [TestCase(@"[x][C\#]", "C#", null)]
    [TestCase(@"[x][a\b]", @"a\\b", null)]
    [TestCase(@"[x][a\\b]", @"a\b", null)]
    public void TestReferenceLinkWithBackslashInLabel(string link, string label, string expected)
    {
        var markdown = $"{link}\n\n[{label}]: /url";
        foreach (var trackTrivia in new[] { false, true })
        {
            var builder = new MarkdownPipelineBuilder();
            if (trackTrivia)
            {
                builder.EnableTrackTrivia();
            }

            var html = Markdown.ToHtml(markdown, builder.Build()).TrimEnd('\n');
            if (expected is null)
            {
                Assert.That(html, Does.Not.Contain("<a "));
            }
            else
            {
                Assert.AreEqual(expected, html);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PublicLabelsKeepEscapedBackslashesButMatchingUsesTheSource(bool trackTrivia)
    {
        const string input = @"[one][a\\b] [two][a\b]

[a\\b]: /double
[a\b]: /single";
        var pipeline = new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }.Build();
        var document = Markdown.Parse(input, pipeline);
        var links = document.Descendants<LinkInline>().ToArray();
        CollectionAssert.AreEqual(new[] { "/double", "/single" }, links.Select(link => link.Url));
        Assert.AreEqual(@"a\b", links[0].Label);
        Assert.AreEqual(@"a\b", links[0].Reference.Label);
        Assert.True(document.TryGetLinkReferenceDefinition(@"a\b", out var definition));
        Assert.AreSame(links[0].Reference, definition);
        var normalized = Markdown.Normalize(input, pipeline: pipeline);
        Assert.AreEqual(document.ToHtml(pipeline), Markdown.ToHtml(normalized, pipeline));
    }

    [TestCase(@"# C:\dir", @"[C:\\dir]", "#cdir")]
    [TestCase(@"# C\#", @"[C\#]", "#c")]
    public void HeadingReferencesWithEscapedLabels(string heading, string reference, string target)
    {
        var pipeline = new MarkdownPipelineBuilder().UseAutoIdentifiers().Build();
        string html = Markdown.ToHtml(heading + "\n\n" + reference, pipeline);
        StringAssert.Contains($"href=\"{target}\"", html);
    }

    [Test]
    public void TestLabelInvalids()
    {
        Assert.False(LinkHelper.TryParseLabel(new StringSlice(@"a"), out string label));
        Assert.False(LinkHelper.TryParseLabel(new StringSlice(@"["), out label));
        Assert.False(LinkHelper.TryParseLabel(new StringSlice(@"[[]"), out label));
        Assert.False(LinkHelper.TryParseLabel(new StringSlice(@"[     ]"), out label));
        Assert.False(LinkHelper.TryParseLabel(new StringSlice("[  \t \n  ]"), out label));
    }

    [Test]
    public void TestLabelWhitespaceCollapsedAndTrim()
    {
        //                           0         1         2         3
        //                           0123456789012345678901234567890123456789
        var text = new StringSlice(@"[     fo    o    z     ]");
        Assert.True(LinkHelper.TryParseLabel(ref text, out string label, out SourceSpan labelSpan));
        Assert.AreEqual(new SourceSpan(6, 17), labelSpan);
        Assert.AreEqual(@"fo o z", label);
    }

    [Test]
    public void TestlLinkReferenceDefinitionSimple()
    {
        //                           0         1         2         3
        //                           0123456789012345678901234567890123456789
        var text = new StringSlice(@"[foo]: /toto 'title'");
        Assert.True(LinkHelper.TryParseLinkReferenceDefinition(ref text, out string label, out string url, out string title, out SourceSpan labelSpan, out SourceSpan urlSpan, out SourceSpan titleSpan));
        Assert.AreEqual(@"foo", label);
        Assert.AreEqual(@"/toto", url);
        Assert.AreEqual(@"title", title);
        Assert.AreEqual(new SourceSpan(1, 3), labelSpan);
        Assert.AreEqual(new SourceSpan(7, 11), urlSpan);
        Assert.AreEqual(new SourceSpan(13, 19), titleSpan);

    }

    [Test]
    public void TestlLinkReferenceDefinitionInvalid()
    {
        var text = new StringSlice("[foo]: /url (title) x\n");
        Assert.False(LinkHelper.TryParseLinkReferenceDefinition(ref text, out _, out _, out _, out _, out _, out _));
    }

    [Test]
    public void TestLinkReferenceDefinitionUnclosedTitleOnNextLine()
    {
        var text = new StringSlice("[foo]: /url\n(title\n");
        Assert.True(LinkHelper.TryParseLinkReferenceDefinition(ref text, out string label, out string url, out string title, out _, out _, out SourceSpan titleSpan));
        Assert.AreEqual("foo", label);
        Assert.AreEqual("/url", url);
        Assert.IsNull(title);
        Assert.AreEqual(SourceSpan.Empty, titleSpan);
        // The definition ends after the url line, the unclosed title stays for the paragraph
        Assert.AreEqual('(', text.CurrentChar);
    }

    [TestCase("[foo]: /url\n(title\n\n[foo]", "<p>(title</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url\n\"title\n\n[foo]", "<p>&quot;title</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url\n'title\nnext line\n\n[foo]", "<p>'title\nnext line</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]:\n/url\n(title\n\n[foo]", "<p>(title</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url (title\n\n[foo]", "<p>[foo]: /url (title</p>\n<p>[foo]</p>")]
    [TestCase("[foo]: /url \n(title\n\n[foo]", "<p>(title</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url\t\n(title\n\n[foo]", "<p>(title</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url \n\"title\" ok\n\n[foo]", "<p>&quot;title&quot; ok</p>\n<p><a href=\"/url\">foo</a></p>")]
    // An unescaped ( is not allowed in a title enclosed in parentheses, so the title fails to parse
    [TestCase("[foo]: /url\n(a(b))\n\n[foo]", "<p>(a(b))</p>\n<p><a href=\"/url\">foo</a></p>")]
    [TestCase("[foo]: /url (a(b))\n\n[foo]", "<p>[foo]: /url (a(b))</p>\n<p>[foo]</p>")]
    // Only spaces and tabs may follow the url on its line
    [TestCase("[foo]: /url  \n(title\n\n[foo]", "<p>[foo]: /url  \n(title</p>\n<p>[foo]</p>")]
    [TestCase("[foo]: /url  \n\"title\" ok\n\n[foo]", "<p>[foo]: /url  \n&quot;title&quot; ok</p>\n<p>[foo]</p>")]
    [TestCase("[foo]: /url  \nnext\n\n[foo]", "<p>[foo]: /url  \nnext</p>\n<p>[foo]</p>")]
    [TestCase("[foo]: /url  ", "<p>[foo]: /url  </p>")]
    public void TestLinkReferenceDefinitionUnclosedTitle(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
        TestParser.TestSpec(markdown, expected, new MarkdownPipelineBuilder().EnableTrackTrivia().Build());
    }

    // The definition ends after the url and the paragraph starts at the line of the unclosed title
    [TestCase("[r]: /u\n(t", 1, 8)]
    [TestCase("[r]:\r\n/u \t\r(t", 2, 11)]
    [TestCase("[r]: /u\n[s]: /v\nnext", 2, 16)]
    public void TestParagraphAfterLinkReferenceDefinitionStartsAtItsLine(string markdown, int line, int start)
    {
        foreach (var trackTrivia in new[] { false, true })
        {
            var pipeline = new MarkdownPipelineBuilder();
            pipeline.TrackTrivia = trackTrivia;
            var document = Markdown.Parse(markdown, pipeline.Build());

            var definition = document.Descendants<LinkReferenceDefinition>().First();
            Assert.AreEqual(0, definition.Span.Start);
            Assert.AreEqual("/u", definition.Url);
            Assert.IsNull(definition.Title);

            var paragraph = document.Descendants<ParagraphBlock>().Single();
            Assert.AreEqual(line, paragraph.Line);
            Assert.AreEqual(0, paragraph.Column);
            Assert.AreEqual(start, paragraph.Span.Start);
            Assert.AreEqual(markdown.Length - 1, paragraph.Span.End);
            Assert.AreSame(paragraph, document.FindBlockAtPosition(start));
        }
    }

    [Test]
    [SetCulture("en-US")]
    public void TestConsecutiveLinkReferenceDefinitionsKeepTheirLocations()
    {
        const string markdown = "[a]: /a\n[b]:\n/b\n'title b'\n  [c]: </c> \"t\"\ntext [a] [b] [c]\n";
        foreach (var trackTrivia in new[] { false, true })
        {
            var pipeline = new MarkdownPipelineBuilder();
            pipeline.TrackTrivia = trackTrivia;
            var document = Markdown.Parse(markdown, pipeline.Build());

            var definitions = document.Descendants<LinkReferenceDefinition>().Where(d => d.Label is not null).ToList();
            var locations = definitions.Select(d => $"{d.Label}:{d.Line}:{d.Span}:{d.LabelSpan}:{d.UrlSpan}:{d.TitleSpan}");
            Assert.That(locations, Is.EqualTo(new[]
            {
                "a:0:0-6:1-1:5-6:0--1",
                "b:1:8-24:9-9:13-14:16-24",
                // With trivia, the span of a definition starts at its indent
                trackTrivia ? "c:4:26-40:29-29:33-36:38-40" : "c:4:28-40:29-29:33-36:38-40",
            }), $"trackTrivia: {trackTrivia}");

            var paragraph = document.Descendants<ParagraphBlock>().Single();
            Assert.AreEqual(5, paragraph.Line);
            Assert.AreEqual(42, paragraph.Span.Start);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TestSeparatedLinkReferenceDefinitionsKeepDocumentWideLookup(bool trackTrivia)
    {
        const string markdown = "[same]: /first\n\n[same] [later]\n\n[same]: /second\n\n[later]: /later";
        var builder = new MarkdownPipelineBuilder();
        builder.TrackTrivia = trackTrivia;
        var document = Markdown.Parse(markdown, builder.Build());
        var definitions = document.Descendants<LinkReferenceDefinition>().ToArray();

        Assert.AreEqual(3, definitions.Length);
        Assert.True(document.ContainsLinkReferenceDefinition("same"));
        Assert.True(document.TryGetLinkReferenceDefinition("same", out var first));
        Assert.AreSame(definitions[0], first);
        Assert.AreEqual("/first", first.Url);
        Assert.True(document.TryGetLinkReferenceDefinition("later", out var later));
        Assert.AreSame(definitions[2], later);
        Assert.AreEqual("/later", later.Url);
        Assert.AreEqual(3, document.GetLinkReferenceDefinitions(false).Count);
        Assert.AreEqual(2, document.GetLinkReferenceDefinitions(false).Links.Count);
        Assert.AreEqual("<p><a href=\"/first\">same</a> <a href=\"/later\">later</a></p>\n", document.ToHtml());

        foreach (var definition in definitions)
        {
            Assert.AreSame(definition, document.FindBlockAtPosition(definition.Span.Start));
            Assert.AreSame(definition, document.FindClosestBlock(definition.Line));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TestSourceLookupIgnoresRemovedLinkReferenceDefinitions(bool trackTrivia)
    {
        var builder = new MarkdownPipelineBuilder();
        builder.TrackTrivia = trackTrivia;
        var document = Markdown.Parse("[a]: /a\n\ntext", builder.Build());
        var definition = document.Descendants<LinkReferenceDefinition>().Single();
        document.Remove(definition);

        Assert.AreNotSame(definition, document.FindBlockAtPosition(definition.Span.Start));
        Assert.AreNotSame(definition, document.FindClosestBlock(definition.Line));
    }

    [TestCase("[a]: /a\n===\ntext", 1, 8, 15, false)]
    [TestCase("[a]: /a\n===\ntext", 1, 8, 15, true)]
    [TestCase("[a]: /a\n[b]: /b\n---\n\nnext", 2, 16, 18, false)]
    [TestCase("> [a]: /a\n> ===\n> text", 1, 12, 21, false)]
    public void TestParagraphLeftByItsDefinitionsStartsAtItsFirstLine(string markdown, int line, int start, int end, bool trackTrivia)
    {
        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }.Build());
        var paragraph = document.Descendants<ParagraphBlock>().First();

        Assert.AreEqual(line, paragraph.Line);
        Assert.AreEqual(new SourceSpan(start, end), paragraph.Span);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TestNestedDefinitionsPrecedeRemainingParagraph(bool trackTrivia)
    {
        const string markdown = "> - [a]: /a\r\n>   [b]: /b\r\n>   [a] [b]";
        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }.Build());
        var item = document.Descendants<ListItemBlock>().Single();
        Assert.AreEqual(3, item.Count);
        Assert.IsInstanceOf<ParagraphBlock>(item[2]);
        Assert.AreEqual(2, item[2].Line);
        for (int i = 0; i < 2; i++)
        {
            var definition = (LinkReferenceDefinition)item[i];
            Assert.AreSame(item, definition.Parent);
            Assert.AreEqual(i, definition.Line);
            // With trivia the first definition includes the space after the list marker.
            int column = trackTrivia && i == 0 ? 3 : 4;
            Assert.AreEqual(column, definition.Column);
            Assert.AreEqual(i == 0 ? column : 17, definition.Span.Start);
            Assert.AreSame(definition, item.FindClosestBlock(i));
            Assert.AreSame(definition, document.FindBlockAtPosition(definition.UrlSpan.Start));
        }
    }

    [Test]
    public void TestLinkReferenceDefinitionGroupAddsADefinitionOnce()
    {
        var group = new LinkReferenceDefinitionGroup();
        var link = new LinkReferenceDefinition("a", "/a", null);
        var other = new LinkReferenceDefinition("a", "/other", null);

        group.Set("a", link);
        group.Set("a", link);
        group.Set("a", other);

        Assert.AreEqual(2, group.Count);
        Assert.AreSame(group, link.Parent);
        Assert.AreSame(link, group.Links["a"]);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void TestManyConsecutiveLinkReferenceDefinitions(bool trackTrivia)
    {
        var markdown = new StringBuilder();
        for (int i = 0; i < 5000; i++)
        {
            markdown.Append("[r").Append(i).Append("]: /u").Append(i).Append(i % 2 == 0 ? " 'title'\n" : "\n");
        }
        markdown.Append("[r0] [r4999]\n");

        var builder = new MarkdownPipelineBuilder();
        builder.TrackTrivia = trackTrivia;
        var pipeline = builder.Build();
        var document = Markdown.Parse(markdown.ToString(), pipeline);

        Assert.AreEqual(5000, document.Descendants<LinkReferenceDefinition>().Count(d => d.Label is not null));
        var paragraph = document.Descendants<ParagraphBlock>().Single();
        Assert.AreEqual(5000, paragraph.Line);
        if (trackTrivia)
        {
            var writer = new StringWriter();
            new RoundtripRenderer(writer).Write(document);
            Assert.AreEqual(markdown.ToString(), writer.ToString());
        }
        else
        {
            Assert.AreEqual("<p><a href=\"/u0\" title=\"title\">r0</a> <a href=\"/u4999\">r4999</a></p>\n", document.ToHtml(pipeline));
        }
    }

    [Test]
    public void TestAutoLinkUrlSimple()
    {
        var text = new StringSlice(@"<http://google.com>");
        Assert.True(LinkHelper.TryParseAutolink(ref text, out string url, out bool isEmail));
        Assert.False(isEmail);
        Assert.AreEqual("http://google.com", url);
    }

    [Test]
    public void TestAutoLinkEmailSimple()
    {
        var text = new StringSlice(@"<user@host.com>");
        Assert.True(LinkHelper.TryParseAutolink(ref text, out string email, out bool isEmail));
        Assert.True(isEmail);
        Assert.AreEqual("user@host.com", email);
    }

    [Test]
    public void TestAutoLinkUrlSchemeLength()
    {
        // A scheme is any sequence of 2-32 characters
        var text = new StringSlice(@"<ws://localhost:8080>");
        Assert.True(LinkHelper.TryParseAutolink(ref text, out string url, out bool isEmail));
        Assert.False(isEmail);
        Assert.AreEqual("ws://localhost:8080", url);

        Assert.True(LinkHelper.TryParseAutolink(new StringSlice("<" + new string('a', 32) + ":b>"), out _, out _));
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice("<" + new string('a', 33) + ":b>"), out _, out _));
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice("<m:abc>"), out _, out _));
    }

    [Test]
    public void TestAutolinkInvalid()
    {
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice(@""), out string text, out bool isEmail));
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice(@"<"), out text, out isEmail));
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice(@"<ab"), out text, out isEmail));
        Assert.False(LinkHelper.TryParseAutolink(new StringSlice(@"<user@>"), out text, out isEmail));
    }

    [TestCase("Header identifiers in HTML", "header-identifiers-in-html")]
    [TestCase("* Dogs*?--in *my* house?", "dogs-in-my-house")] // Not Pandoc equivalent: dogs--in...
    [TestCase("[HTML], [S5], or [RTF]?", "html-s5-or-rtf")]
    [TestCase("3. Applications", "applications")]
    [TestCase("33", "")]
    public void TestUrilizeNonAscii_Pandoc(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, false));
    }

    [TestCase("Header identifiers in HTML", "header-identifiers-in-html")]
    [TestCase("* Dogs*?--in *my* house?", "-dogs--in-my-house")]
    [TestCase("[HTML], [S5], or [RTF]?", "html-s5-or-rtf")]
    [TestCase("3. Applications", "3-applications")]
    [TestCase("33", "33")]
    [TestCase("\u0627\u0644\u0633\u0651\u064E\u0644\u0627\u0645 \u0639\u0644\u064A\u0643\u0645", "\u0627\u0644\u0633\u0651\u064E\u0644\u0627\u0645-\u0639\u0644\u064A\u0643\u0645")] // Arabic shadda + fatha
    [TestCase("\u0939\u093F\u0928\u094D\u0926\u0940 \u092D\u093E\u0937\u093E", "\u0939\u093F\u0928\u094D\u0926\u0940-\u092D\u093E\u0937\u093E")] // Devanagari matras + virama
    [TestCase("\u0E2A\u0E27\u0E31\u0E2A\u0E14\u0E35 \u0E04\u0E23\u0E31\u0E1A", "\u0E2A\u0E27\u0E31\u0E2A\u0E14\u0E35-\u0E04\u0E23\u0E31\u0E1A")] // Thai mai han-akat + sara ii
    [TestCase("e\u0301", "e\u0301")] // decomposed acute accent
    public void TestUrilizeGfm(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.UrilizeAsGfm(input));
    }

    [TestCase("abc", "abc")]
    [TestCase("a-c", "a-c")]
    [TestCase("a c", "a-c")]
    [TestCase("a_c", "a_c")]
    [TestCase("a.c", "a.c")]
    [TestCase("a,c", "ac")]
    [TestCase("a--", "a")] // Not Pandoc-equivalent: a--
    [TestCase("a__", "a")] // Not Pandoc-equivalent: a__
    [TestCase("a..", "a")] // Not Pandoc-equivalent: a..
    [TestCase("a??", "a")]
    [TestCase("a  ", "a")]
    [TestCase("a--d", "a-d")]
    [TestCase("a__d", "a_d")]
    [TestCase("a??d", "ad")]
    [TestCase("a  d", "a-d")]
    [TestCase("a..d", "a.d")]
    [TestCase("-bc", "bc")]
    [TestCase("_bc", "bc")]
    [TestCase(" bc", "bc")]
    [TestCase("?bc", "bc")]
    [TestCase(".bc", "bc")]
    [TestCase("a-.-", "a")] // Not Pandoc equivalent: a-.-
    public void TestUrilizeOnlyAscii_Simple(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }

    [TestCase("bær", "baer")]
    [TestCase("bør", "boer")]
    [TestCase("bΘr", "br")]
    [TestCase("四五", "")]
    public void TestUrilizeOnlyAscii_NonAscii(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }

    [TestCase("bár", "bar")]
    [TestCase("àrrivé", "arrive")]
    public void TestUrilizeOnlyAscii_Normalization(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }

    // Tests for NormalizeScandinavianOrGermanChar method mappings when allowOnlyAscii=true.
    // Note: NFD (Canonical Decomposition) is applied first:
    // - German umlauts ä,ö,ü decompose to base letter + combining mark (ü -> u + ¨)
    //   The combining mark is then stripped, leaving just the base letter (ü -> u)
    // - å decomposes similarly (å -> a + ˚ -> a)
    // - But ø, æ, ß, þ, ð do NOT decompose, so they use NormalizeScandinavianOrGermanChar
    [TestCase("Straße", "strasse")]    // ß -> ss
    [TestCase("æble", "aeble")]        // æ -> ae
    [TestCase("Ærø", "aeroe")]         // Æ -> Ae, ø -> oe (then lowercase)
    [TestCase("København", "koebenhavn")] // ø -> oe
    [TestCase("Øresund", "oeresund")]  // Ø -> Oe (then lowercase)
    [TestCase("þing", "thing")]        // þ (thorn) -> th
    [TestCase("bað", "bad")]           // ð (eth) -> d
    [TestCase("øst-æble", "oest-aeble")] // ø->oe, æ->ae
    public void TestUrilizeOnlyAscii_ScandinavianGermanChars(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }
    
    // Tests specific to allowOnlyAscii=true behavior
    // German umlauts (ä, ö, ü) and å decompose with NFD, so they become base letter only
    [TestCase("schön", "schon")]       // ö decomposes to o (NFD strips combining mark)
    [TestCase("Mädchen", "madchen")]   // ä decomposes to a
    [TestCase("Übung", "ubung")]       // Ü decomposes to U (then lowercase to u)
    [TestCase("Düsseldorf", "dusseldorf")] // ü decomposes to u
    [TestCase("Käse", "kase")]         // ä decomposes to a
    [TestCase("gå", "ga")]             // å decomposes to a
    [TestCase("Ålesund", "alesund")]   // Å decomposes to A (then lowercase)
    [TestCase("grüßen", "grussen")]    // ü decomposes to u, ß -> ss
    [TestCase("Þór", "thor")]          // Þ -> Th, ó decomposes to o (then lowercase)
    [TestCase("Íslandsbanki", "islandsbanki")] // Í decomposes to I (then lowercase)
    public void TestUrilizeOnlyAscii_GermanUmlautsDecompose(string input, string expectedResult)
    {
        // With allowOnlyAscii=true, these characters decompose via NFD and lose their diacritics
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }
    
    // Tests specific to allowOnlyAscii=false behavior: non-ASCII letters are kept, not expanded to ASCII.
    [TestCase("zeilenumbrüche", "zeilenumbrüche")]
    [TestCase("schön", "schön")]
    [TestCase("Mädchen", "mädchen")]
    [TestCase("Übung", "übung")]
    [TestCase("Düsseldorf", "düsseldorf")]
    [TestCase("Käse", "käse")]
    [TestCase("gå", "gå")]
    [TestCase("Ålesund", "ålesund")]
    [TestCase("grüßen", "grüßen")]
    [TestCase("Þór", "þór")]
    [TestCase("Straße", "straße")]
    [TestCase("æble", "æble")]
    [TestCase("Ærø", "ærø")]
    [TestCase("København", "københavn")]
    [TestCase("Øresund", "øresund")]
    [TestCase("þing", "þing")]
    [TestCase("bað", "bað")]
    [TestCase("øst-æble", "øst-æble")]
    [TestCase("Íslandsbanki", "íslandsbanki")] // í is kept as-is when allowOnlyAscii=false
    public void TestUrilizeNonAscii_KeepsNonAsciiLetters(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, false));
    }
    
    [TestCase("123", "")]
    [TestCase("1,-b", "b")]
    [TestCase("b1,-", "b1")] // Not Pandoc equivalent: b1-
    [TestCase("ab3", "ab3")]
    [TestCase("ab3de", "ab3de")]
    public void TestUrilizeOnlyAscii_Numeric(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, true));
    }

    [TestCase("一二三四五", "一二三四五")]
    [TestCase("一,-b", "一-b")]
    public void TestUrilizeNonAscii_NonAsciiNumeric(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, false));
    }

    [TestCase("bær", "bær")]
    [TestCase("æ5el", "æ5el")]
    [TestCase("-æ5el", "æ5el")]
    [TestCase("-frø-", "frø")]
    [TestCase("-fr-ø", "fr-ø")]
    public void TestUrilizeNonAscii_Simple(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, false));
    }

    // Just to be sure, test for characters expressly forbidden in URI fragments:
    [TestCase("b#r", "br")]
    [TestCase("b%r", "br")] // Invalid except as an escape character
    [TestCase("b^r", "br")]
    [TestCase("b[r", "br")]
    [TestCase("b]r", "br")]
    [TestCase("b{r", "br")]
    [TestCase("b}r", "br")]
    [TestCase("b<r", "br")]
    [TestCase("b>r", "br")]
    [TestCase(@"b\r", "br")]
    [TestCase(@"b""r", "br")]
    [TestCase(@"Requirement 😀", "requirement")]
    public void TestUrilizeNonAscii_NonValidCharactersForFragments(string input, string expectedResult)
    {
        Assert.AreEqual(expectedResult, LinkHelper.Urilize(input, false));
    }

    [Test]
    public void TestUnicodeInDomainNameOfLinkReferenceDefinition()
    {
        TestParser.TestSpec("[Foo]\n\n[Foo]: http://ünicode.com", "<p><a href=\"http://xn--nicode-2ya.com\">Foo</a></p>");
    }
}
