using System.Net;
using System.Text.RegularExpressions;

using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

[TestFixture]
public class TestCompleteOpenElements
{
    private static readonly MarkdownPipeline s_default = new MarkdownPipelineBuilder().Build();
    private static readonly MarkdownPipeline s_advanced = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
    private static readonly MarkdownPipeline s_gfmTables = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions { UseGfmRules = true }).Build();

    private static string Complete(string markdown, MarkdownPipeline pipeline)
    {
        var document = Markdown.Parse(markdown, pipeline);
        document.CompleteOpenElements(markdown);
        return document.ToHtml(pipeline);
    }

    [TestCase("*Italic", "<p><em>Italic</em></p>")]
    [TestCase("**Bold", "<p><strong>Bold</strong></p>")]
    [TestCase("***Both", "<p><em><strong>Both</strong></em></p>")]
    [TestCase("___Both", "<p><em><strong>Both</strong></em></p>")]
    [TestCase("**_italic_ and bold", "<p><strong><em>italic</em> and bold</strong></p>")]
    [TestCase("**bold *italic", "<p><strong>bold <em>italic</em></strong></p>")]
    [TestCase("中文**粗体", "<p>中文<strong>粗体</strong></p>")]
    [TestCase("**bold\nnext line", "<p><strong>bold\nnext line</strong></p>")]
    [TestCase("*a *b", "<p>*a <em>b</em></p>")]
    [TestCase("*a **b** c", "<p><em>a <strong>b</strong> c</em></p>")]
    [TestCase("**bold*", "<p><strong>bold</strong></p>")]
    [TestCase("***both*", "<p><strong><em>both</em></strong></p>")]
    [TestCase("***both**", "<p><em><strong>both</strong></em></p>")]
    [TestCase("text **", "<p>text </p>")]
    [TestCase("**bold **", "<p><strong>bold </strong></p>")]
    public void TestEmphasis(string markdown, string expected) => TestBoth(markdown, expected);

    [TestCase("2 * 3 and 5*3", "<p>2 * 3 and 5*3</p>")]
    [TestCase("COUNT(*) and snake_case", "<p>COUNT(*) and snake_case</p>")]
    [TestCase(@"\*text \\", @"<p>*text \</p>")]
    [TestCase(@"text \*", "<p>text *</p>")]
    [TestCase(@"\[text", "<p>[text</p>")]
    [TestCase(@"\`text", "<p>`text</p>")]
    [TestCase("array[0] and more", "<p>array[0] and more</p>")]
    [TestCase("[text](not a link) and more", "<p>[text](not a link) and more</p>")]
    [TestCase("**text\n\ntext", "<p>**text</p>\n<p>text</p>")]
    [TestCase("```\n**text", "<pre><code>**text\n</code></pre>")]
    public void TestTextIsKept(string markdown, string expected) => TestBoth(markdown, expected);

    [TestCase("Text with `code", "<p>Text with <code>code</code></p>")]
    [TestCase("``code ` code`", "<p><code>code ` code</code></p>")]
    [TestCase("`a *b* **c", "<p><code>a *b* **c</code></p>")]
    [TestCase("`List<int> [a](b", "<p><code>List&lt;int&gt; [a](b</code></p>")]
    [TestCase("`two\nlines", "<p><code>two lines</code></p>")]
    [TestCase("**bold `code", "<p><strong>bold <code>code</code></strong></p>")]
    [TestCase("**bold `src/**/*.cs", "<p><strong>bold <code>src/**/*.cs</code></strong></p>")]
    [TestCase("[text `code", "<p>text <code>code</code></p>")]
    [TestCase(@"\`text `code", "<p>`text <code>code</code></p>")]
    [TestCase("text `", "<p>text </p>")]
    [TestCase("text ``", "<p>text </p>")]
    [TestCase("text `code``", "<p>text <code>code``</code></p>")]
    public void TestCode(string markdown, string expected) => TestBoth(markdown, expected);

    [TestCase("before [", "<p>before </p>")]
    [TestCase("before [link", "<p>before link</p>")]
    [TestCase("before [link]", "<p>before link</p>")]
    [TestCase("before [link](", "<p>before link</p>")]
    [TestCase("before [link](https://example.com/a_b", "<p>before link</p>")]
    [TestCase("before [link](https://example.com \"Some tit", "<p>before link</p>")]
    [TestCase("before [link](https://example.com \"Some title\"", "<p>before link</p>")]
    [TestCase("before [link][ref", "<p>before link</p>")]
    [TestCase("before [link][ref]", "<p>before link</p>")]
    [TestCase("before [link][ref] after", "<p>before [link][ref] after</p>")]
    [TestCase("before a[i][j is after", "<p>before a[i]j is after</p>")]
    [TestCase("[a [b", "<p>a b</p>")]
    [TestCase("[a [b](c) [d", "<p>[a <a href=\"c\">b</a> d</p>")]
    [TestCase("[a *[b](c)*](d)", "<p>[a <em><a href=\"c\">b</a></em>](d)</p>")]
    [TestCase("[a](b \"c) and [link](https://example.com \"tit", "<p>[a](b &quot;c) and link</p>")]
    [TestCase("[a](b (c [link](<d e", "<p>[a](b (c link</p>")]
    [TestCase("range [0, 10)", "<p>range 0, 10)</p>")]
    [TestCase("**[a [b] `c`](https", "<p><strong>a [b] <code>c</code></strong></p>")]
    [TestCase("[**bold", "<p><strong>bold</strong></p>")]
    [TestCase("before ![image", "<p>before </p>")]
    [TestCase("before ![*image*](https://example.com/a.png", "<p>before </p>")]
    [TestCase("![image [b](c)](https", "<p></p>")]
    [TestCase("[![image](a.png)](https", "<p><img src=\"a.png\" alt=\"image\" /></p>")]
    public void TestLinks(string markdown, string expected) => TestBoth(markdown, expected);

    [TestCase("1. **", "<ol>\n<li></li>\n</ol>")]
    [TestCase("- a\n  > - **b", "<ul>\n<li>a\n<blockquote>\n<ul>\n<li><strong>b</strong></li>\n</ul>\n</blockquote>\n</li>\n</ul>")]
    [TestCase("1. Text\n   -", "<ol>\n<li>Text</li>\n</ol>")]
    [TestCase("* a\n* **", "<ul>\n<li>a</li>\n</ul>")]
    [TestCase("* a\n* ***", "<ul>\n<li>a</li>\n</ul>")]
    [TestCase("a\n\n***\n", "<p>a</p>\n<hr />")]
    public void TestContainers(string markdown, string expected) => TestBoth(markdown, expected);

    [TestCase("~~deleted", "<p><del>deleted</del></p>")]
    [TestCase("~~deleted~", "<p><del>deleted</del></p>")]
    [TestCase("in ~5 minutes", "<p>in ~5 minutes</p>")]
    [TestCase("~~*deleted", "<p><del><em>deleted</em></del></p>")]
    [TestCase("a::b ==c ++d", "<p>a::b ==c ++d</p>")]
    [TestCase("a | b\n- | -\n1 | `x **y", "<table>\n<thead>\n<tr>\n<th>a</th>\n<th>b</th>\n</tr>\n</thead>\n<tbody>\n<tr>\n<td>1</td>\n<td><code>x **y</code></td>\n</tr>\n</tbody>\n</table>")]
    public void TestExtensions(string markdown, string expected)
    {
        Assert.AreEqual(expected, Complete(markdown, s_advanced).Trim());
    }

    [Test]
    public void TestDisabledExtensionIsNotCompleted()
    {
        Assert.AreEqual("<p>~~<em>text</em></p>\n", Complete("~~*text", s_default));
    }

    [TestCase("text **\n", "<p>text </p>")]
    [TestCase("[text\n", "<p>text</p>")]
    public void TestTrackTrivia(string markdown, string expected)
    {
        var pipeline = new MarkdownPipelineBuilder().EnableTrackTrivia().Build();
        Assert.AreEqual(expected, Regex.Replace(Complete(markdown, pipeline), @"\n", ""));
    }

    [Test]
    public void TestAttributesOfSetextHeadingAreKept()
    {
        var pipeline = new MarkdownPipelineBuilder().UseGlobalization().UseAutoIdentifiers().Build();
        Assert.AreEqual("<p dir=\"rtl\">مرحبا</p>\n", Complete("مرحبا\n-", pipeline));
    }

    [Test]
    public void TestDeepEmphasis()
    {
        const int depth = 10_000;
        var markdown = string.Concat(Enumerable.Repeat("*a ", depth)) + "`b" + new string('*', depth);
        var document = Markdown.Parse(markdown, s_default);
        document.CompleteOpenElements(markdown);
        Assert.AreEqual(1, document.Descendants<CodeInline>().Count());
    }

    [TestCase("**b ", "<strong>b</strong>")]
    [TestCase("[b", "b")]
    [TestCase("[b](https://exam", "b")]
    [TestCase("`[1, 2, 3", "<code>[1, 2, 3</code>")]
    [TestCase("`a *b* [", "<code>a *b* [</code>")]
    public void TestFirstCellOfTableRow(string cell, string expected)
    {
        foreach (var pipeline in new[] { s_advanced, s_gfmTables })
        {
            string html = Complete($"**a:\n| a | b |\n|---|---|\n| {cell}", pipeline);
            StringAssert.StartsWith("<p>**a:</p>", html);
            StringAssert.Contains($"<td>{expected}</td>\n<td></td>", html);
        }
    }

    [TestCase("| a |\n|---|\n| **b |\n| |", "<td>**b</td>")]
    [TestCase("a[^1] b[^2]\n\n[^1]: **note\n\n[^2]:", "<p>**note")]
    public void TestLastRowOrFootnoteIsEmpty(string markdown, string expected)
    {
        StringAssert.Contains(expected, Complete(markdown, s_advanced));
    }

    [TestCase("`b")]
    [TestCase("`b`")]
    public void TestCellOfGridTable(string line)
    {
        StringAssert.Contains("<td>[a]\n<code>b</code></td>", Complete($"+---+\n| [a] |\n| {line}", s_advanced));
    }

    [TestCase("# **Title", "<h1><strong>Title</strong></h1>")]
    [TestCase("**Title\n===", "<h1>**Title</h1>")]
    public void TestHeading(string markdown, string expected)
    {
        Assert.AreEqual(expected, Complete(markdown, s_default).Trim());
    }

    [TestCase("**note", "<strong>note</strong>")]
    [TestCase("`note", "<code>note</code>")]
    [TestCase("[note](https://exam", "note")]
    [TestCase("note **", "note ")]
    public void TestFootnote(string markdown, string expected)
    {
        string html = Complete($"text[^1] and[^1]\n\n[^1]: {markdown}", s_advanced);
        StringAssert.Contains(
            $"<p>{expected}<a href=\"#fnref:1\" class=\"footnote-back-ref\">&#8617;</a><a href=\"#fnref:2\" class=\"footnote-back-ref\">&#8617;</a></p>",
            html);
    }

    [Test]
    public void TestSmartyPants()
    {
        var pipeline = new MarkdownPipelineBuilder().UseSmartyPants().Build();
        Assert.AreEqual("<p>&mdash;<strong>bold</strong></p>\n", Complete(@"\---**bold", pipeline));
    }

    [Test]
    public void TestLastBlockIsBeforeFootnotes()
    {
        string html = Complete("text[^1]\n\n[^1]: **note\n\nlast **bold", s_advanced);
        StringAssert.Contains("<p>last <strong>bold</strong></p>", html);
        StringAssert.Contains("<p>**note", html);
    }

    [Test]
    public void TestOnlyTheOpenTailIsCompleted()
    {
        const string markdown = "> `a\n\n**b";
        Assert.AreEqual("<blockquote>\n<p>`a</p>\n</blockquote>\n<p><strong>b</strong></p>\n", Complete(markdown, s_default));
    }

    [Test]
    public void TestEveryPrefixShowsOnlyTextOfTheCompleteDocument()
    {
        const string markdown = """
            # Reading a file in **C#**

            To read a file, use `File.ReadAllTextAsync`. It returns a `Task<string>`, so ***always*** await it.

            - Use `File.OpenRead(path)` for **large *text* files**
              - Look for **all `src/**/*.cs` files**
              - See [the *documentation*](https://learn.microsoft.com/dotnet/api/system.io_file "Some docs")
            - __Close__ the file
            - [x] Read `a.txt`
            - [ ] Write [b.txt](b.txt)

            > **Note:** `items[0]` is _never_ null, and 5 * 3 = 15.
            > More in [`Stream`](<https://example.com/a b>) and ~~[here](https://example.com/a_(b))~~.

            Text in Chinese: 中文**粗体**文字和`代码`。
            """;

        string complete = GetText(Markdown.ToHtml(markdown, s_advanced));
        int previousLength = 0;
        for (int length = 1; length <= markdown.Length; length++)
        {
            string received = markdown.Substring(0, length);
            string text = GetText(Complete(received, s_advanced));
            StringAssert.StartsWith(text, complete, $"Received: {received}");
            Assert.GreaterOrEqual(text.Length, previousLength, $"Received: {received}");
            previousLength = text.Length;
        }

        static string GetText(string html)
            => Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", "")), @"\s+", "");
    }

    [TestCase("Title\n-\n\n")]
    [TestCase("Title\r\n-\r\n")]
    [TestCase("# abc_\n\n")]
    [TestCase("# abc_\r\n")]
    [TestCase("# abc_\r")]
    [TestCase("**done\n\n")]
    [TestCase("**done\r\n \t\r\n")]
    [TestCase("**done\n  ")]
    [TestCase("> [done\n>\n")]
    [TestCase("- **done\r\n\r\n")]
    [TestCase("- # abc_\n")]
    [TestCase("> title\n> -\n")]
    [TestCase("**first\n\n- ")]
    [TestCase("**first\n\n```\ntext\n```")]
    public void ClosedBlocksStayUntouched(string markdown)
    {
        foreach (var pipeline in new[] { s_default, s_advanced })
        {
            Assert.AreEqual(Markdown.ToHtml(markdown, pipeline), Complete(markdown, pipeline));
        }
    }

    [TestCase("::: box\n**done\n:::")]
    [TestCase("| a | b |\n|---|---|\n| [done | |")]
    [TestCase("| a | b |\n|---|---|\n| **done\r\n")]
    public void ClosedExtensionBlocksStayUntouched(string markdown)
    {
        Assert.AreEqual(Markdown.ToHtml(markdown, s_advanced), Complete(markdown, s_advanced));
    }

    [TestCase("*a *b")]
    [TestCase("**a *b")]
    [TestCase("Text `code")]
    [TestCase("[link](url")]
    [TestCase("Title\n-")]
    [TestCase("**first\n\n***")]
    public void CompletingTwiceIsStable(string markdown)
    {
        var document = Markdown.Parse(markdown, s_default);
        document.CompleteOpenElements(markdown);
        string once = document.ToHtml(s_default);
        document.CompleteOpenElements(markdown);
        Assert.AreEqual(once, document.ToHtml(s_default));
    }

    [Test]
    public void TestNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => ((MarkdownDocument)null!).CompleteOpenElements(""));
        Assert.Throws<ArgumentNullException>(() => Markdown.Parse("").CompleteOpenElements(null!));
    }

    private static void TestBoth(string markdown, string expected)
    {
        Assert.AreEqual(expected, Complete(markdown, s_default).Trim());
        Assert.AreEqual(expected, Complete(markdown, s_advanced).Trim());
    }
}
