using System.Text.RegularExpressions;

using Markdig.Extensions.AutoLinks;
using Markdig.Extensions.Tables;
using Markdig.Parsers;
using Markdig.Syntax;
using NUnit.Framework;

namespace Markdig.Tests;

public class MiscTests
{
    [Test]
    public void LinkWithInvalidNonAsciiDomainNameIsIgnored()
    {
        // Url from https://github.com/lunet-io/markdig/issues/438
        _ = Markdown.ToHtml("[minulém díle](http://V%20minulém%20díle%20jsme%20nainstalovali%20SQL%20Server,%20který%20je%20nutný%20pro%20běh%20Configuration%20Manageru.%20Dnes%20nás%20čeká%20instalace%20WSUS,%20což%20je%20produkt,%20jež%20je%20možné%20používat%20i%20jako%20samostatnou%20funkci%20ve%20Windows%20Serveru,%20který%20se%20stará%20o%20stažení%20a%20instalaci%20aktualizací%20z%20Microsoft%20Update%20na%20klientské%20počítače.%20Stejně%20jako%20v%20předchozích%20dílech,%20tak%20i%20v%20tomto%20si%20ukážeme%20obě%20varianty%20instalace%20–%20a%20to%20jak%20instalaci%20z%20PowerShellu,%20tak%20instalaci%20pomocí%20GUI.) ");

        // Valid IDN
        TestParser.TestSpec("[foo](http://ünicode.com)", "<p><a href=\"http://xn--nicode-2ya.com\">foo</a></p>");
        TestParser.TestSpec("[foo](http://ünicode.ünicode.com)", "<p><a href=\"http://xn--nicode-2ya.xn--nicode-2ya.com\">foo</a></p>");

        // Invalid IDN
        TestParser.TestSpec("[foo](http://ünicode..com)", "<p><a href=\"http://%C3%BCnicode..com\">foo</a></p>");
    }

    [TestCase("link [foo [bar]]")] // https://spec.commonmark.org/0.29/#example-508
    [TestCase("link [foo][bar]")]
    [TestCase("link [][foo][bar][]")]
    [TestCase("link [][foo][bar][[]]")]
    [TestCase("link [foo] [bar]")]
    [TestCase("link [[foo] [] [bar] [[abc]def]]")]
    [TestCase("[]")]
    [TestCase("[ ]")]
    [TestCase("[bar][]")]
    [TestCase("[bar][ foo]")]
    [TestCase("[bar][foo ][]")]
    [TestCase("[bar][fo[ ]o ][][]")]
    [TestCase("[a]b[c[d[e]f]g]h")]
    [TestCase("a[b[c[d]e]f[g]h]i foo [j]k[l[m]n]o")]
    [TestCase("[foo][bar] baz")]
    [TestCase("foo [bar][baz] [bim][bam] bom")]
    [TestCase("a[b[c[d]e]f[g]h]i[] [][foo][bar][] foo [j]k[l[m]n]o")]
    [TestCase("a[b[c[d]e]f[g]h]i foo [j]k[l[m]n]o[][]")]
    public void LinkTextMayContainBalancedBrackets(string linkText)
    {
        string markdown = $"[{linkText}](/uri)";
        string expected = $@"<p><a href=""/uri"">{linkText}</a></p>";

        TestParser.TestSpec(markdown, expected);

        // Make the link text unbalanced
        foreach (var bracketIndex in linkText
            .Select((c, i) => new Tuple<char, int>(c, i))
            .Where(t => t.Item1 == '[' || t.Item1 == ']')
            .Select(t => t.Item2))
        {
            string brokenLinkText = linkText.Remove(bracketIndex, 1);

            markdown = $"[{brokenLinkText}](/uri)";
            expected = $@"<p><a href=""/uri"">{brokenLinkText}</a></p>";

            string actual = Markdown.ToHtml(markdown);
            Assert.AreNotEqual(expected, actual);
        }
    }

    [TestCase("[foo][bar] baz](/url)", "<p>[foo][bar] baz](/url)</p>")]
    [TestCase("![foo][bar] baz](/url)", "<p>![foo][bar] baz](/url)</p>")]
    [TestCase("[foo][bar] baz][def]\n\n[def]: /url", "<p>[foo][bar] baz]<a href=\"/url\">def</a></p>")]
    public void UndefinedFullReferenceDoesNotStartAnotherLink(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    [Theory]
    [TestCase('[', 9 * 1024, true, false)]
    [TestCase('[', 11 * 1024, true, true)]
    [TestCase('[', 100, false, false)]
    [TestCase('[', 150, false, true)]
    [TestCase('>', 100, true, false)]
    [TestCase('>', 150, true, true)]
    public void GuardsAgainstHighlyNestedNodes(char c, int count, bool parseOnly, bool shouldThrow)
    {
        var markdown = new string(c, count);
        Action test = parseOnly ? () => Markdown.Parse(markdown) : () => Markdown.ToHtml(markdown);

        if (shouldThrow)
        {
            Exception e = Assert.Throws<ArgumentException>(test);
            Assert.True(e.Message.Contains("depth limit"));
        }
        else
        {
            test();
        }
    }

    [Theory]
    [TestCase("[a](", "<a href=\"\">a</a>")]
    [TestCase("[a](u (", "[a](u ()")]
    public void UnclosedInlineLinksAreNotQuadratic(string pattern, string lastPattern)
    {
        // Each failed inline link must stop early instead of scanning to the end of the text
        var count = 100_000 / pattern.Length;
        var markdown = string.Concat(Enumerable.Repeat(pattern, count)) + ")";
        var expected = "<p>" + string.Concat(Enumerable.Repeat(pattern, count - 1)) + lastPattern + "</p>\n";

        Assert.AreEqual(expected, Markdown.ToHtml(markdown));
    }

    [Test]
    public void MaximumNestingDepthCanBeRaisedForDeepListExtras()
    {
        var markdown = "Krankenhaus\nD. " + string.Join(" ", Enumerable.Repeat("M.", 160));
        var pipeline = new MarkdownPipelineBuilder
        {
            MaximumNestingDepth = 512,
        }.UseListExtras().Build();

        Assert.DoesNotThrow(() => Markdown.ToHtml(markdown, pipeline));
    }

    [Test]
    public void MaximumNestingDepthCanBeLowered()
    {
        var pipeline = new MarkdownPipelineBuilder
        {
            MaximumNestingDepth = 16,
        }.Build();

        Exception e = Assert.Throws<ArgumentException>(() => Markdown.ToHtml(new string('>', 20), pipeline));
        Assert.True(e.Message.Contains("depth limit"));
    }

    [Test]
    public void IsIssue356Corrected()
    {
        string input = @"https://foo.bar/path/\#m4mv5W0GYKZpGvfA.97";
        string expected = @"<p><a href=""https://foo.bar/path/%5C#m4mv5W0GYKZpGvfA.97"">https://foo.bar/path/\#m4mv5W0GYKZpGvfA.97</a></p>";

        TestParser.TestSpec($"<{input}>", expected);
        TestParser.TestSpec(input, expected, "autolinks|advanced");
    }

    [Test]
    public void IsIssue365Corrected()
    {
        // The scheme must be escaped too...
        string input = "![image](\"onclick=\"alert&amp;#40;'click'&amp;#41;\"://)";
        string expected = "<p><img src=\"%22onclick=%22alert&amp;#40;%27click%27&amp;#41;%22://\" alt=\"image\" /></p>";

        TestParser.TestSpec(input, expected);
    }

    [Test]
    public void ThematicBreakIndentedToListItemContentStaysInTheItem()
    {
        TestParser.TestSpec("- item one\n\n  ---\n\n- item two", "<ul>\n<li>\n<p>item one</p>\n<hr />\n</li>\n<li>\n<p>item two</p>\n</li>\n</ul>");
        TestParser.TestSpec("1. o\n\n   ***", "<ol>\n<li>\n<p>o</p>\n<hr />\n</li>\n</ol>");
        TestParser.TestSpec("-\n  ***", "<ul>\n<li>\n<hr />\n</li>\n</ul>");
        TestParser.TestSpec("> - o\n>\n>   ---", "<blockquote>\n<ul>\n<li>\n<p>o</p>\n<hr />\n</li>\n</ul>\n</blockquote>");
    }

    [Test]
    public void OrderedListMarkerIndentedFourColumnsDoesNotStartAnItem()
    {
        // Short of the item content, but indented 4 columns: code block or paragraph continuation, not a new item
        TestParser.TestSpec("   1.\n    2. b", "<ol>\n<li></li>\n</ol>\n<pre><code>2. b\n</code></pre>");
        TestParser.TestSpec("  10.\n    1) b", "<ol start=\"10\">\n<li></li>\n</ol>\n<pre><code>1) b\n</code></pre>");
        TestParser.TestSpec("   1. a\n    2. b", "<ol>\n<li>a\n2. b</li>\n</ol>");
        TestParser.TestSpec("100. a\n    101. b", "<ol start=\"100\">\n<li>a\n101. b</li>\n</ol>");
        // Indented to the item content it starts a nested list, and up to 3 columns a sibling item
        TestParser.TestSpec("1.\n    1. x", "<ol>\n<li>\n<ol>\n<li>x</li>\n</ol>\n</li>\n</ol>");
        TestParser.TestSpec("10. a\n   11. b", "<ol start=\"10\">\n<li>a</li>\n<li>b</li>\n</ol>");
    }

    [Test]
    public void ParagraphAfterFirstLinkReferenceDefinitionsStaysTheLastBlock()
    {
        // "===" is not an underline of a paragraph that only has definitions: it starts a paragraph,
        // which an empty list item or an ordered list not starting at 1 cannot interrupt
        TestParser.TestSpec("[a]: /a\n===\n- ", "<h2>===</h2>");
        TestParser.TestSpec("[a]: /a\n===\n- \nb", "<h2>===</h2>\n<p>b</p>");
        TestParser.TestSpec("[a]: /a\n===\n2. b", "<p>===\n2. b</p>");
        TestParser.TestSpec("[a]: /a\n===\n1. b", "<p>===</p>\n<ol>\n<li>b</li>\n</ol>");
        TestParser.TestSpec("[a]: /a\n===\n[a]", "<p>===\n<a href=\"/a\">a</a></p>");
        TestParser.TestSpec("> [a]: /a\n> ===\n> - ", "<blockquote>\n<h2>===</h2>\n</blockquote>");
        TestParser.TestSpec("- [a]: /a\n  ===\n  - ", "<ul>\n<li>\n<h2>===</h2>\n</li>\n</ul>");

        // The paragraph is also the term of a definition list
        TestParser.TestSpec("[a]: /a\n===\n: b", "<dl>\n<dt>===</dt>\n<dd>b</dd>\n</dl>", "definitionlists");
    }

    [Test]
    public void TestAltTextIsCorrectlyEscaped()
    {
        TestParser.TestSpec(
            @"![This is image alt text with quotation ' and double quotation ""hello"" world](girl.png)",
            @"<p><img src=""girl.png"" alt=""This is image alt text with quotation ' and double quotation &quot;hello&quot; world"" /></p>");
    }

    [Test]
    public void TestFixHang()
    {
        var input = File.ReadAllText(Path.Combine(TestParser.TestsDirectory, "hang.md"));
        _ = Markdown.ToHtml(input);
    }

    [Test]
    public void TestInvalidHtmlEntity()
    {
        var input = "9&ddr;&*&ddr;&de��__";
        TestParser.TestSpec(input, "<p>9&amp;ddr;&amp;*&amp;ddr;&amp;de��__</p>");
    }

    [Test]
    public void TestInvalidCharacterHandling()
    {
        var input = File.ReadAllText(Path.Combine(TestParser.TestsDirectory, "ArgumentOutOfRangeException.md"));
        _ = Markdown.ToHtml(input);
    }

    [Test]
    public void TestInvalidCodeEscape()
    {
        var input = "```**Header**	";
        _ = Markdown.ToHtml(input);
    }

    [Test]
    public void TestEmphasisAndHtmlEntity()
    {
        var markdownText = "*Unlimited-Fun&#174;*&#174;";
        TestParser.TestSpec(markdownText, "<p><em>Unlimited-Fun®</em>®</p>");
    }

    [Test]
    public void TestThematicInsideCodeBlockInsideList()
    {
        var input = @"1. In the :

   ```
   Id                                   DisplayName         Description
   --                                   -----------         -----------
   62375ab9-6b52-47ed-826b-58e47e0e304b Group.Unified       ...
   ```";
        TestParser.TestSpec(input, @"<ol>
<li><p>In the :</p>
<pre><code>Id                                   DisplayName         Description
--                                   -----------         -----------
62375ab9-6b52-47ed-826b-58e47e0e304b Group.Unified       ...
</code></pre></li>
</ol>");
    }

    [TestCase("```{.c}\nint x;\n```", "<pre><code class=\"c\">int x;\n</code></pre>")]
    [TestCase("# A {#a}", "<h1 id=\"a\">A</h1>")]
    [TestCase("[a](/b){.c}", "<p><a href=\"/b\" class=\"c\">a</a></p>")]
    [TestCase("# A {#}", "<h1>A {#}</h1>")]
    [TestCase("# A {.}", "<h1>A {.}</h1>")]
    public void AttributeIdAndClassCanBeOneCharacterLong(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected, "attributes");
    }

    [Test]
    public void VisualizeMathExpressions()
    {
        string math = @"Math expressions

$\frac{n!}{k!(n-k)!} = \binom{n}{k}$

$$\frac{n!}{k!(n-k)!} = \binom{n}{k}$$

$$
\frac{n!}{k!(n-k)!} = \binom{n}{k}
$$

<div class=""math"">
\begin{align}
\sqrt{37} & = \sqrt{\frac{73^2-1}{12^2}} \\
 & = \sqrt{\frac{73^2}{12^2}\cdot\frac{73^2-1}{73^2}} \\
 & = \sqrt{\frac{73^2}{12^2}}\sqrt{\frac{73^2-1}{73^2}} \\
 & = \frac{73}{12}\sqrt{1 - \frac{1}{73^2}} \\
 & \approx \frac{73}{12}\left(1 - \frac{1}{2\cdot73^2}\right)
\end{align}
</div>
";
        //Console.WriteLine("Math Expressions:\n");
        var pl = new MarkdownPipelineBuilder().UseMathematics().Build(); // UseEmphasisExtras(EmphasisExtraOptions.Subscript).Build()
        var html = Markdown.ToHtml(math, pl);
        //Console.WriteLine(html);
    }

    [Test]
    public void InlineMathExpression()
    {
        string math = @"Math expressions

$\frac{n!}{k!(n-k)!} = \binom{n}{k}$
";
        var pl = new MarkdownPipelineBuilder().UseMathematics().Build(); // UseEmphasisExtras(EmphasisExtraOptions.Subscript).Build()

        var html = Markdown.ToHtml(math, pl);

        var test1 = html.Contains("<p><span class=\"math\">\\(");
        var test2 = html.Contains("\\)</span></p>");
        if (!test1 || !test2)
        {
            Console.WriteLine(html);
        }

        Assert.IsTrue(test1, "Leading bracket missing");
        Assert.IsTrue(test2, "Trailing bracket missing");
    }

    [Test]
    public void BlockMathExpression()
    {
        string math = @"Math expressions

$$
\frac{n!}{k!(n-k)!} = \binom{n}{k}
$$
";
        var pl = new MarkdownPipelineBuilder().UseMathematics().Build(); // UseEmphasisExtras(EmphasisExtraOptions.Subscript).Build()

        var html = Markdown.ToHtml(math, pl);
        var test1 = html.Contains("<div class=\"math\">\n\\[");
        var test2 = html.Contains("\\]</div>");
        if (!test1 || !test2)
        {
            Console.WriteLine(html);
        }

        Assert.IsTrue(test1, "Leading bracket missing");
        Assert.IsTrue(test2, "Trailing bracket missing");
    }

    [TestCase("## The `{name}` placeholder", "<h2>The <code>{name}</code> placeholder</h2>")]
    [TestCase("# `{a}` and {#id}", "<h1 id=\"id\"><code>{a}</code> and </h1>")]
    [TestCase("# A {.wide} b", "<h1 class=\"wide\">A  b</h1>")]
    [TestCase("# A {#id}", "<h1 id=\"id\">A</h1>")]
    [TestCase("# A {#id} ##", "<h1 id=\"id\">A</h1>")]
    [TestCase("# A {.wide}##", "<h1 class=\"wide\">A ##</h1>")]
    [TestCase("# A {.wide}\t##\t", "<h1 class=\"wide\">A</h1>")]
    public void HeadingKeepsTheTextAfterBraces(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected, "attributes");
    }

    [TestCase(@"# A \{#long}", "<h1>A {#long}</h1>")]
    [TestCase(@"# A \{.wide} ##", "<h1>A {.wide}</h1>")]
    [TestCase(@"# A \\{#long}", @"<h1 id=""long"">A \</h1>")]
    [TestCase(@"# A \\\{.wide}", @"<h1>A \{.wide}</h1>")]
    [TestCase(@"# A \\\\{.wide}", @"<h1 class=""wide"">A \\</h1>")]
    [TestCase(@"# A `\{#long}`", @"<h1>A <code>\{#long}</code></h1>")]
    [TestCase(@"# A \{#long} {#other}", "<h1 id=\"other\">A {#long} </h1>")]
    [TestCase("~~~csharp{#long .wide}\ntext\n~~~", "<pre><code id=\"long\" class=\"wide language-csharp\">text\n</code></pre>")]
    public void AttributeOpeningBraceEscapesInHeadings(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected, "attributes");
    }

    [Test]
    public void CanDisableParsingHeadings()
    {
        var noHeadingsPipeline = new MarkdownPipelineBuilder().DisableHeadings().Build();

        TestParser.TestSpec("Foo\n===", "<h1>Foo</h1>");
        TestParser.TestSpec("Foo\n===", "<p>Foo\n===</p>", noHeadingsPipeline);

        TestParser.TestSpec("# Heading 1", "<h1>Heading 1</h1>");
        TestParser.TestSpec("# Heading 1", "<p># Heading 1</p>", noHeadingsPipeline);

        // Does not also disable link reference definitions
        TestParser.TestSpec("[Foo]\n\n[Foo]: bar", "<p><a href=\"bar\">Foo</a></p>");
        TestParser.TestSpec("[Foo]\n\n[Foo]: bar", "<p><a href=\"bar\">Foo</a></p>", noHeadingsPipeline);
    }

    [Test]
    public void ObsoleteParseSetexHeadingsForwardsToParseSetextHeadings()
    {
        var parser = new ParagraphBlockParser();
#pragma warning disable CS0618 // Type or member is obsolete
        parser.ParseSetexHeadings = false;
        Assert.IsFalse(parser.ParseSetextHeadings);
        parser.ParseSetextHeadings = true;
        Assert.IsTrue(parser.ParseSetexHeadings);
#pragma warning restore CS0618
    }

    [Test]
    public void FootnotesKeepTheOrderOfTheirReferencesWhenOneIsUnused()
    {
        var html = Markdown.ToHtml("First[^x], second[^y], third[^z].\n\n[^y]: Y\n\n[^unused]: Unused\n\n[^x]: X\n\n[^z]: Z", new MarkdownPipelineBuilder().UseFootnotes().Build());

        Assert.That(Regex.Matches(html, "<li id=\"(.*?)\">\\s*<p>(.)").Select(match => match.Groups[1].Value + match.Groups[2].Value), Is.EqualTo(new[] { "fn:1X", "fn:2Y", "fn:3Z" }));
    }

    [Test]
    public void CanOpenAutoLinksInNewWindow()
    {
        var pipeline = new MarkdownPipelineBuilder().UseAutoLinks().Build();
        var newWindowPipeline = new MarkdownPipelineBuilder().UseAutoLinks(new AutoLinkOptions() { OpenInNewWindow = true }).Build();

        TestParser.TestSpec("www.foo.bar", "<p><a href=\"http://www.foo.bar\">www.foo.bar</a></p>", pipeline);
        TestParser.TestSpec("www.foo.bar", "<p><a href=\"http://www.foo.bar\" target=\"_blank\">www.foo.bar</a></p>", newWindowPipeline);
    }

    [Test]
    public void CanUseHttpsPrefixForWWWAutoLinks()
    {
        var pipeline = new MarkdownPipelineBuilder().UseAutoLinks().Build();
        var httpsPipeline = new MarkdownPipelineBuilder().UseAutoLinks(new AutoLinkOptions() { UseHttpsForWWWLinks = true }).Build();

        TestParser.TestSpec("www.foo.bar", "<p><a href=\"http://www.foo.bar\">www.foo.bar</a></p>", pipeline);
        TestParser.TestSpec("www.foo.bar", "<p><a href=\"https://www.foo.bar\">www.foo.bar</a></p>", httpsPipeline);
    }

    [Test]
    public void RootInlineHasCorrectSourceSpan()
    {
        var pipeline = new MarkdownPipelineBuilder().UsePreciseSourceLocation().Build();
        pipeline.TrackTrivia = true;

        var document = Markdown.Parse("0123456789\n", pipeline);

        var expectedSourceSpan = new SourceSpan(0, 10);
        Assert.That(((LeafBlock)document.LastChild).Inline.Span == expectedSourceSpan);
    }

    [Test]
    public void RootInlineInTableCellHasCorrectSourceSpan()
    {
        var pipeline = new MarkdownPipelineBuilder().UsePreciseSourceLocation().UseAdvancedExtensions().Build();
        pipeline.TrackTrivia = true;

        var document = Markdown.Parse("| a | b |\n| --- | --- |\n| <span id=\"dest\"></span><span id=\"DEST\"></span>*dest*<br/> | \\[in\\] The address of the result of the operation.<br/> |", pipeline);

        var paragraph = (ParagraphBlock)((TableCell)((TableRow)((Table)document.LastChild).LastChild).First()).LastChild;
        Assert.That(paragraph.Inline.Span.Start == paragraph.Inline.FirstChild.Span.Start);
        Assert.That(paragraph.Inline.Span.End == paragraph.Inline.LastChild.Span.End);
    }

    [Test]
    public void TestGridTableShortLine()
    {
        var input = @"
+--+
|  |
+-";

        var expected = @"<table>
<col style=""width:100%"" />
<tbody>
<tr>
<td></td>
</tr>
</tbody>
</table>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseGridTables().Build());
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void TestGridTableLastCellWithoutClosingPipe(string lineEnding)
    {
        // The last cell is open and shorter than the column, and the next line has
        // a `|` where this one would end: https://github.com/xoofx/markdig/issues/494
        var input = @"
+-----+----------+
| 6   |  1
|     |
+-----+----------+".ReplaceLineEndings(lineEnding);

        var expected = @"<table>
<col style=""width:33.33%"" />
<col style=""width:66.67%"" />
<tbody>
<tr>
<td>6</td>
<td>1</td>
</tr>
</tbody>
</table>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseGridTables().Build());
    }

    [TestCase("+-\ntext", "<p>+-\ntext</p>")]
    [TestCase("+-\n# h", "<p>+-</p>\n<h1>h</h1>")]
    [TestCase("+-\n> q", "<p>+-</p>\n<blockquote>\n<p>q</p>\n</blockquote>")]
    [TestCase("+-\n\ntext", "<p>+-</p>\n<p>text</p>")]
    [TestCase("+-\n\n===", "<p>+-</p>\n<p>===</p>")]
    [TestCase("+-+\n| a |\ntext", "<table>\n<col style=\"width:100%\" />\n<tbody>\n<tr>\n<td>a</td>\n</tr>\n</tbody>\n</table>\n<p>text</p>")]
    [TestCase("+-+\n| a |\n\ntext", "<table>\n<col style=\"width:100%\" />\n<tbody>\n<tr>\n<td>a</td>\n</tr>\n</tbody>\n</table>\n<p>text</p>")]
    public void TestGridTableKeepsTheLineThatEndsIt(string input, string expected)
    {
        // The line that ends a grid table is not one of its lines: when the table is invalid
        // and becomes a paragraph, this line is parsed only once, after the paragraph
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseGridTables().Build());
    }

    // The content of a cell starts at the column of the cell: text right after the `|` is not indented by that column.
    [TestCase("+---+---+\n|a  |b  |\n+---+---+", "<td>a</td>\n<td>b</td>")]
    [TestCase("+------+------+\n|a     |b     |\n|c     |d     |\n+------+------+", "<td>a\nc</td>\n<td>b\nd</td>")]
    [TestCase("+------+------+\n|- a   |> b   |\n|- c   |> d   |\n+------+------+", "<td>\n<ul>\n<li>a</li>\n<li>c</li>\n</ul>\n</td>\n<td>\n<blockquote>\n<p>b\nd</p>\n</blockquote>\n</td>")]
    [TestCase("+---+---------+\n|a  |    code |\n+---+---------+", "<td>a</td>\n<td>\n<pre><code>code\n</code></pre>\n</td>")]
    [TestCase("+----+-----+\n|a\t  |    x|\n+----+-----+", "<td>a</td>\n<td>\n<pre><code>x\n</code></pre>\n</td>")]
    public void TestGridTableCellStartsAtItsColumn(string input, string expectedCells)
    {
        foreach (var pipeline in new[] { new MarkdownPipelineBuilder().UseGridTables().Build(), new MarkdownPipelineBuilder().UseAdvancedExtensions().Build() })
        {
            Assert.That(Markdown.ToHtml(input, pipeline), Does.Contain(expectedCells));
        }
    }

    [Test]
    public void TestDefinitionListInListItemWithBlankLine()
    {
        var input = @"
- 

  term
  :   definition
";

        // An item starting with a blank line ends at the next blank line (CommonMark example 280),
        // so the definition list follows the empty list item.
        var expected = @"<ul>
<li></li>
</ul>
<dl>
<dt>term</dt>
<dd>definition</dd>
</dl>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseDefinitionLists().Build());
    }

    [Test]
    public void TestAlertWithinAlertOrNestedBlock()
    {
        var input = @"
>[!NOTE]
[!NOTE]
The second one is not a note.

>>[!NOTE]
Also not a note.
";

        var expected = @"<div class=""markdown-alert markdown-alert-note"">
<p class=""markdown-alert-title""><svg viewBox=""0 0 16 16"" version=""1.1"" width=""16"" height=""16"" aria-hidden=""true""><path d=""M0 8a8 8 0 1 1 16 0A8 8 0 0 1 0 8Zm8-6.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM6.5 7.75A.75.75 0 0 1 7.25 7h1a.75.75 0 0 1 .75.75v2.75h.25a.75.75 0 0 1 0 1.5h-2a.75.75 0 0 1 0-1.5h.25v-2h-.25a.75.75 0 0 1-.75-.75ZM8 6a1 1 0 1 1 0-2 1 1 0 0 1 0 2Z""></path></svg>Note</p>
<p>[!NOTE]
The second one is not a note.</p>
</div>
<blockquote>
<blockquote>
<p>[!NOTE]
Also not a note.</p>
</blockquote>
</blockquote>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseAlertBlocks().Build());
    }

    [Test]
    public void TestNestedAlertInsideBlockquote()
    {
        // >>[!NOTE] should become a blockquote wrapping an alert when AllowNestedAlerts is enabled
        var input = @">>[!NOTE]
Also a note.
";

        var expected = @"<blockquote>
<div class=""markdown-alert markdown-alert-note"">
<p class=""markdown-alert-title""><svg viewBox=""0 0 16 16"" version=""1.1"" width=""16"" height=""16"" aria-hidden=""true""><path d=""M0 8a8 8 0 1 1 16 0A8 8 0 0 1 0 8Zm8-6.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM6.5 7.75A.75.75 0 0 1 7.25 7h1a.75.75 0 0 1 .75.75v2.75h.25a.75.75 0 0 1 0 1.5h-2a.75.75 0 0 1 0-1.5h.25v-2h-.25a.75.75 0 0 1-.75-.75ZM8 6a1 1 0 1 1 0-2 1 1 0 0 1 0 2Z""></path></svg>Note</p>
<p>Also a note.</p>
</div>
</blockquote>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseAlertBlocks(allowNestedAlerts: true).Build());
    }

    [Test]
    public void TestNestedAlertInsideAlert()
    {
        // An alert inside another alert is never recognized, even with AllowNestedAlerts
        var input = @">[!NOTE]
> >[!TIP]
> > A tip inside a note
";

        var expected = @"<div class=""markdown-alert markdown-alert-note"">
<p class=""markdown-alert-title""><svg viewBox=""0 0 16 16"" version=""1.1"" width=""16"" height=""16"" aria-hidden=""true""><path d=""M0 8a8 8 0 1 1 16 0A8 8 0 0 1 0 8Zm8-6.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM6.5 7.75A.75.75 0 0 1 7.25 7h1a.75.75 0 0 1 .75.75v2.75h.25a.75.75 0 0 1 0 1.5h-2a.75.75 0 0 1 0-1.5h.25v-2h-.25a.75.75 0 0 1-.75-.75ZM8 6a1 1 0 1 1 0-2 1 1 0 0 1 0 2Z""></path></svg>Note</p>
<p></p>
<blockquote>
<p>[!TIP]
A tip inside a note</p>
</blockquote>
</div>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseAlertBlocks(allowNestedAlerts: true).Build());
    }

    [Test]
    public void TestAlertInsideListItem()
    {
        // Alerts inside list items require AllowNestedAlerts
        var input = @"- > [!NOTE]
  > A note inside a list item
";

        var expected = @"<ul>
<li>
<div class=""markdown-alert markdown-alert-note"">
<p class=""markdown-alert-title""><svg viewBox=""0 0 16 16"" version=""1.1"" width=""16"" height=""16"" aria-hidden=""true""><path d=""M0 8a8 8 0 1 1 16 0A8 8 0 0 1 0 8Zm8-6.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM6.5 7.75A.75.75 0 0 1 7.25 7h1a.75.75 0 0 1 .75.75v2.75h.25a.75.75 0 0 1 0 1.5h-2a.75.75 0 0 1 0-1.5h.25v-2h-.25a.75.75 0 0 1-.75-.75ZM8 6a1 1 0 1 1 0-2 1 1 0 0 1 0 2Z""></path></svg>Note</p>
<p>A note inside a list item</p>
</div>
</li>
</ul>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseAlertBlocks(allowNestedAlerts: true).Build());
    }

    [Test]
    public void TestAlertInsideNestedListItem()
    {
        // Alert inside a nested list item (list item indented under another list item) requires AllowNestedAlerts
        var input = @"- list item 1
- list item 2
  - > [!NOTE]
    > A note inside a nested list item
";

        var expected = @"<ul>
<li>list item 1</li>
<li>list item 2
<ul>
<li>
<div class=""markdown-alert markdown-alert-note"">
<p class=""markdown-alert-title""><svg viewBox=""0 0 16 16"" version=""1.1"" width=""16"" height=""16"" aria-hidden=""true""><path d=""M0 8a8 8 0 1 1 16 0A8 8 0 0 1 0 8Zm8-6.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM6.5 7.75A.75.75 0 0 1 7.25 7h1a.75.75 0 0 1 .75.75v2.75h.25a.75.75 0 0 1 0 1.5h-2a.75.75 0 0 1 0-1.5h.25v-2h-.25a.75.75 0 0 1-.75-.75ZM8 6a1 1 0 1 1 0-2 1 1 0 0 1 0 2Z""></path></svg>Note</p>
<p>A note inside a nested list item</p>
</div>
</li>
</ul>
</li>
</ul>
";
        TestParser.TestSpec(input, expected, new MarkdownPipelineBuilder().UseAlertBlocks(allowNestedAlerts: true).Build());
    }

    [Test]
    public void TestIssue887ListAfterNestedBlockQuote()
    {
        var input = @"> >* _Unordered 1_ QL2 level 1 no space sep
> >  Continued 1
> > * Unordered 2 level 1
> > 1. **Ordered 1** QL2 level 1
> >    Continued 1
> > > Not continued QL3
> > 2. Ordered 2 QL2 level 1
> > Continued 2a
> >
> >    Continued 2b
> >
> >    Continued 2c
> >
> >    3. Ordered 3 QL2 level 2
> >       Continued 3a
> >
> >       Continued 3b
";

        var expected = @"<blockquote>
<blockquote>
<ul>
<li><em>Unordered 1</em> QL2 level 1 no space sep
Continued 1</li>
<li>Unordered 2 level 1</li>
</ul>
<ol>
<li><strong>Ordered 1</strong> QL2 level 1
Continued 1</li>
</ol>
<blockquote>
<p>Not continued QL3</p>
</blockquote>
<ol start=""2"">
<li><p>Ordered 2 QL2 level 1
Continued 2a</p>
<p>Continued 2b</p>
<p>Continued 2c</p>
<ol start=""3"">
<li><p>Ordered 3 QL2 level 2
Continued 3a</p>
<p>Continued 3b</p>
</li>
</ol>
</li>
</ol>
</blockquote>
</blockquote>";

        TestParser.TestSpec(input, expected);
    }

    [Test]
    public void TestIssue845ListItemBlankLine()
    {
        TestParser.TestSpec("-\n\n  foo",@"
<ul>
<li></li>
</ul>
<p>foo</p>");
        TestParser.TestSpec("-\n-\n\n  foo",@"
<ul>
<li></li>
<li></li>
</ul>
<p>foo</p>");
        TestParser.TestSpec("-\n\n-\n\n  foo",@"
<ul>
<li></li>
<li></li>
</ul>
<p>foo</p>");
    }

    // An empty list item cannot interrupt a paragraph, but it can start a list once the paragraph
    // is closed by a blank line or the line does not continue the block quote around it.
    [TestCase("foo\n\n-", "<p>foo</p>\n<ul>\n<li></li>\n</ul>\n")]
    [TestCase("A\n\n-\n-", "<p>A</p>\n<ul>\n<li></li>\n<li></li>\n</ul>\n")]
    [TestCase("foo\n\n-\n  bar", "<p>foo</p>\n<ul>\n<li>bar</li>\n</ul>\n")]
    [TestCase("foo\n\n2.", "<p>foo</p>\n<ol start=\"2\">\n<li></li>\n</ol>\n")]
    [TestCase("> foo\n-", "<blockquote>\n<p>foo</p>\n</blockquote>\n<ul>\n<li></li>\n</ul>\n")]
    [TestCase("> foo\n>\n> -", "<blockquote>\n<p>foo</p>\n<ul>\n<li></li>\n</ul>\n</blockquote>\n")]
    public void TestEmptyListItemAfterParagraph(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // A setext underline cannot be a lazy continuation line. A line that continues every container
    // of the paragraph can underline it, however far the paragraph itself is indented.
    [TestCase("-\n   bar\n  -", "<ul>\n<li>\n<h2>bar</h2>\n</li>\n</ul>\n")]
    [TestCase("- foo\n\n   bar\n  ===", "<ul>\n<li>\n<p>foo</p>\n<h1>bar</h1>\n</li>\n</ul>\n")]
    [TestCase(">  bar\n> -", "<blockquote>\n<h2>bar</h2>\n</blockquote>\n")]
    [TestCase(">   foo\n> ---", "<blockquote>\n<h2>foo</h2>\n</blockquote>\n")]
    [TestCase("> foo\n  ---", "<blockquote>\n<p>foo</p>\n</blockquote>\n<hr />\n")]
    [TestCase("> foo\n  ===", "<blockquote>\n<p>foo\n===</p>\n</blockquote>\n")]
    [TestCase("> foo\n---", "<blockquote>\n<p>foo</p>\n</blockquote>\n<hr />\n")]
    public void TestSetextUnderlineInContainers(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // A list marker followed only by spaces or tabs starts the item with a blank line, exactly like a bare marker:
    // the item requires the indentation of the marker plus one column and ends at the first blank line.
    [TestCase("- \n\n  foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("- \t\n\n  foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("- \n\n\n  foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("- \n  \n  foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("-      \n\n  foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("1. \n\n   foo", "<ol>\n<li></li>\n</ol>\n<p>foo</p>\n")]
    [TestCase("1.      \n\n   foo", "<ol>\n<li></li>\n</ol>\n<p>foo</p>\n")]
    [TestCase("- a\n- \n\n  foo", "<ul>\n<li>a</li>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("> - \n>\n>   foo", "<blockquote>\n<ul>\n<li></li>\n</ul>\n<p>foo</p>\n</blockquote>\n")]
    [TestCase("- \n foo", "<ul>\n<li></li>\n</ul>\n<p>foo</p>\n")]
    [TestCase("- \n  foo", "<ul>\n<li>foo</li>\n</ul>\n")]
    [TestCase("-      \n  foo", "<ul>\n<li>foo</li>\n</ul>\n")]
    [TestCase("a\n* ", "<p>a\n*</p>\n")]
    [TestCase("a\n*      ", "<p>a\n*</p>\n")]
    public void TestEmptyListItemWithTrailingWhitespace(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // Only an empty list item ends at the first blank line. An item with content on the line
    // after the marker continues like any other item.
    [TestCase("-\n  foo\n\n  bar", "<ul>\n<li>\n<p>foo</p>\n<p>bar</p>\n</li>\n</ul>\n")]
    [TestCase("- \n  foo\n\n\n  bar", "<ul>\n<li>\n<p>foo</p>\n<p>bar</p>\n</li>\n</ul>\n")]
    [TestCase("1.\n   foo\n\n   bar", "<ol>\n<li>\n<p>foo</p>\n<p>bar</p>\n</li>\n</ol>\n")]
    [TestCase("-\n  ```\n  foo\n  ```\n\n  bar", "<ul>\n<li>\n<pre><code>foo\n</code></pre>\n<p>bar</p>\n</li>\n</ul>\n")]
    [TestCase("-\n  - foo\n\n  bar", "<ul>\n<li>\n<ul>\n<li>foo</li>\n</ul>\n<p>bar</p>\n</li>\n</ul>\n")]
    [TestCase("-\n  foo\n\n-\n\n  bar", "<ul>\n<li>\n<p>foo</p>\n</li>\n<li></li>\n</ul>\n<p>bar</p>\n")]
    [TestCase("-\n  foo\n\n bar", "<ul>\n<li>foo</li>\n</ul>\n<p>bar</p>\n")]
    public void TestListItemStartingWithBlankLine(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // A blank line ends an empty list item, but any number of blank lines can separate two items of a list.
    [TestCase("*\n\n* b", "<ul>\n<li></li>\n<li><p>b</p>\n</li>\n</ul>\n")]
    [TestCase("*\n\n\n* b", "<ul>\n<li></li>\n<li><p>b</p>\n</li>\n</ul>\n")]
    [TestCase("*\n  \n\t\n\n* b\n* c", "<ul>\n<li></li>\n<li><p>b</p>\n</li>\n<li><p>c</p>\n</li>\n</ul>\n")]
    [TestCase("1.\n\n\n2. b", "<ol>\n<li></li>\n<li><p>b</p>\n</li>\n</ol>\n")]
    [TestCase("- a\n-\n\n\n- c", "<ul>\n<li><p>a</p>\n</li>\n<li></li>\n<li><p>c</p>\n</li>\n</ul>\n")]
    [TestCase("> -\n>\n>\n> - b", "<blockquote>\n<ul>\n<li></li>\n<li><p>b</p>\n</li>\n</ul>\n</blockquote>\n")]
    [TestCase("- -\n\n\n  - b\n- c", "<ul>\n<li>\n<ul>\n<li></li>\n<li><p>b</p>\n</li>\n</ul>\n</li>\n<li>c</li>\n</ul>\n")]
    [TestCase("-\n\n\n+ b", "<ul>\n<li></li>\n</ul>\n<ul>\n<li>b</li>\n</ul>\n")]
    [TestCase("-\n\n\n  b", "<ul>\n<li></li>\n</ul>\n<p>b</p>\n")]
    [TestCase("-\n\n\nb\n- c", "<ul>\n<li></li>\n</ul>\n<p>b</p>\n<ul>\n<li>c</li>\n</ul>\n")]
    public void TestBlankLinesAfterEmptyListItem(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // The lines of a setext heading are inline content like the lines of a paragraph,
    // so two or more trailing spaces make a hard line break.
    [TestCase("foo  \nbar\n---", "<h2>foo<br />\nbar</h2>\n")]
    [TestCase("foo  \nbar\n===", "<h1>foo<br />\nbar</h1>\n")]
    [TestCase("*foo  \nbar*\n---", "<h2><em>foo<br />\nbar</em></h2>\n")]
    [TestCase("> foo  \n> bar\n> ---", "<blockquote>\n<h2>foo<br />\nbar</h2>\n</blockquote>\n")]
    [TestCase("`foo  \nbar`\n---", "<h2><code>foo   bar</code></h2>\n")]
    [TestCase("foo \nbar\n---", "<h2>foo\nbar</h2>\n")]
    public void TestSetextHeadingLineBreaks(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // The optional space after a block quote marker takes one column of a following tab, whatever
    // column the tab starts at. A tab that only spans that one column is consumed entirely.
    [TestCase("  >\tfoo", "<blockquote>\n<p>foo</p>\n</blockquote>\n")]
    [TestCase("  >\tfoo\n  >\tbar", "<blockquote>\n<p>foo\nbar</p>\n</blockquote>\n")]
    [TestCase("  > a\n  >\n  >\tb", "<blockquote>\n<p>a</p>\n<p>b</p>\n</blockquote>\n")]
    [TestCase("- >\tfoo", "<ul>\n<li>\n<blockquote>\n<p>foo</p>\n</blockquote>\n</li>\n</ul>\n")]
    [TestCase("   >\t\tfoo", "<blockquote>\n<pre><code>   foo\n</code></pre>\n</blockquote>\n")]
    [TestCase("   > a\n   >\n   >\t\tb", "<blockquote>\n<p>a</p>\n<pre><code>   b\n</code></pre>\n</blockquote>\n")]
    public void TestTabAfterQuoteMarker(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // A tab that starts exactly where the content of an indented code block starts is kept, even when
    // that column is not a tab stop. Only a tab that the indentation partially consumed becomes spaces.
    [TestCase(">     \tfoo", "<blockquote>\n<pre><code>\tfoo\n</code></pre>\n</blockquote>\n")]
    [TestCase(">     \t\tfoo", "<blockquote>\n<pre><code>\t\tfoo\n</code></pre>\n</blockquote>\n")]
    [TestCase("1. >     \tfoo", "<ol>\n<li>\n<blockquote>\n<pre><code>\tfoo\n</code></pre>\n</blockquote>\n</li>\n</ol>\n")]
    [TestCase("- a\n\n      \tfoo", "<ul>\n<li>\n<p>a</p>\n<pre><code>\tfoo\n</code></pre>\n</li>\n</ul>\n")]
    [TestCase("-\t  \t  \tfoo", "<ul>\n<li>\n<pre><code>\t  \tfoo\n</code></pre>\n</li>\n</ul>\n")]
    [TestCase(">    \tfoo", "<blockquote>\n<pre><code>  foo\n</code></pre>\n</blockquote>\n")]
    [TestCase(">      \tfoo", "<blockquote>\n<pre><code> \tfoo\n</code></pre>\n</blockquote>\n")]
    [TestCase("1. >     abc\r\n   >     \tfoo\r\n   >    \tbar", "<ol>\n<li>\n<blockquote>\n<pre><code>abc\n\tfoo\n   bar\n</code></pre>\n</blockquote>\n</li>\n</ol>\n")]
    public void TestTabAtStartOfIndentedCode(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }

    // Trailing lines with only spaces or tabs left after the indent are blank lines and are not part of the code.
    [TestCase("    a\n      \nb", "<pre><code>a\n</code></pre>\n<p>b</p>\n")]
    [TestCase("    a\n      ", "<pre><code>a\n</code></pre>\n")]
    [TestCase("    a\n\t \n\t\nb", "<pre><code>a\n</code></pre>\n<p>b</p>\n")]
    [TestCase("    a\r\n      \r\n", "<pre><code>a\n</code></pre>\n")]
    [TestCase(">     a\n>       \n> b", "<blockquote>\n<pre><code>a\n</code></pre>\n<p>b</p>\n</blockquote>\n")]
    [TestCase("    a\n      \n    b", "<pre><code>a\n  \nb\n</code></pre>\n")]
    [TestCase("    a\n    \u00A0\nb", "<pre><code>a\n\u00A0\n</code></pre>\n<p>b</p>\n")]
    [TestCase("    a\n    \u2003", "<pre><code>a\n\u2003\n</code></pre>\n")]
    [TestCase("    a\n     \n\t \n", "<pre><code>a\n</code></pre>\n")]
    public void TestIndentedCodeTrailingWhitespaceLines(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
        TestRoundtrip.RoundTrip(markdown);
    }

    [TestCase(" ~~~\n \tfoo\n\tbar\n ~~~", "<pre><code>\tfoo\n   bar\n</code></pre>\n")]
    [TestCase("> ~~~\n> \tfoo\n>\tbar\n> ~~~", "<blockquote>\n<pre><code>\tfoo\n  bar\n</code></pre>\n</blockquote>\n")]
    [TestCase("> <pre>\n> \tfoo\n>\tbar\n> </pre>", "<blockquote>\n<pre>\n\tfoo\n  bar\n</pre>\n</blockquote>\n")]
    [TestCase("- > a\n  \tb", "<ul>\n<li>\n<blockquote>\n<p>a\nb</p>\n</blockquote>\n</li>\n</ul>\n")]
    public void TestTabOnContinuationLine(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
        TestRoundtrip.RoundTrip(markdown);
    }

    [Test]
    public void TestTabInGridTableCodeContinuation()
    {
        // A tab in the previous cell must not affect the indentation of the code in this cell.
        const string markdown = "+----+--------+\n|a   |    x   |\n|a\t  |    \ty  |\n|a\t  |   \tz   |\n+----+--------+";
        var html = Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().UseGridTables().Build());
        Assert.That(html, Does.Contain("<pre><code>x\n\ty\n  z\n</code></pre>"));
    }

    // A list item takes the columns of its content only: the rest of the indent of a line belongs to the block it continues.
    [TestCase("- ~~~\n   x\n  ~~~", "<ul>\n<li>\n<pre><code> x\n</code></pre>\n</li>\n</ul>\n")]
    [TestCase("- ```\n   x\n    y\n  z", "<ul>\n<li>\n<pre><code> x\n  y\nz\n</code></pre>\n</li>\n</ul>\n")]
    [TestCase("1. ~~~\n    x", "<ol>\n<li>\n<pre><code> x\n</code></pre>\n</li>\n</ol>\n")]
    [TestCase("> - ~~~\n>    x", "<blockquote>\n<ul>\n<li>\n<pre><code> x\n</code></pre>\n</li>\n</ul>\n</blockquote>\n")]
    [TestCase("- <div>\n   x", "<ul>\n<li>\n<div>\n x\n</li>\n</ul>\n")]
    public void TestIndentAfterListItemContentColumn(string markdown, string expected)
    {
        TestParser.TestSpec(markdown, expected);
    }
}
