// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Renderers.Normalize;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

[TestFixture]
public class TestNormalize
{
    [Test]
    public void SyntaxCodeBlock()
    {
        AssertSyntax("````csharp\npublic void HelloWorld()\n{\n}\n````", new FencedCodeBlock(null)
        {
            FencedChar = '`',
            OpeningFencedCharCount = 4,
            ClosingFencedCharCount = 4,
            Info = "csharp",
            Lines = new StringLineGroup(4)
            {
                new StringSlice("public void HelloWorld()"),
                new StringSlice("{"),
                new StringSlice("}"),
            }
        });

        AssertSyntax("    public void HelloWorld()\n    {\n    }", new CodeBlock(null)
        {
            Lines = new StringLineGroup(4)
            {
                new StringSlice("public void HelloWorld()"),
                new StringSlice("{"),
                new StringSlice("}"),
            }
        });
    }

    [Test]
    public void SyntaxHeadline()
    {
        AssertSyntax("## Headline", new HeadingBlock(null)
        {
            HeaderChar = '#',
            Level = 2,
            Inline = new ContainerInline().AppendChild(new LiteralInline("Headline")),
        });
    }

    [Test]
    public void SyntaxHeadlineEndingWithLineBreak()
    {
        // A line break that ends the heading does not split its text: the heading stays an ATX heading
        AssertSyntax("# Headline\n", new HeadingBlock(null)
        {
            HeaderChar = '#',
            Level = 1,
            Inline = new ContainerInline().AppendChild(new LiteralInline("Headline")).AppendChild(new LineBreakInline()),
        });
    }

    [Test]
    public void SyntaxHeadlineWithLineBreak()
    {
        AssertSyntax("Head\nline\n---", new HeadingBlock(null)
        {
            HeaderChar = '#',
            Level = 2,
            Inline = new ContainerInline().AppendChild(new LiteralInline("Head")).AppendChild(new LineBreakInline()).AppendChild(new LiteralInline("line")),
        });
    }

    [Test]
    public void SyntaxHeadlineLevel7()
    {
        AssertSyntax("####### Headline", new HeadingBlock(null) {
            HeaderChar = '#',
            Level = 7,
            Inline = new ContainerInline().AppendChild(new LiteralInline("Headline")),
        });
    }

    [Test]
    public void SyntaxParagraph()
    {
        AssertSyntax("This is a normal paragraph", new ParagraphBlock()
        {
            Inline = new ContainerInline()
                .AppendChild(new LiteralInline("This is a normal paragraph")),
        });

        AssertSyntax("This is a\nnormal\nparagraph", new ParagraphBlock()
        {
            Inline = new ContainerInline()
                .AppendChild(new LiteralInline("This is a"))
                .AppendChild(new LineBreakInline())
                .AppendChild(new LiteralInline("normal"))
                .AppendChild(new LineBreakInline())
                .AppendChild(new LiteralInline("paragraph")),
        });
    }

    [Test]
    public void CodeBlock()
    {
        AssertNormalizeNoTrim("    public void HelloWorld();\n    {\n    }");
        AssertNormalizeNoTrim("    public void HelloWorld();\n    {\n    }\n\ntext after two newlines");
        AssertNormalizeNoTrim("````\npublic void HelloWorld();\n{\n}\n````\n\ntext after two newlines");
        AssertNormalizeNoTrim("````csharp\npublic void HelloWorld();\n{\n}\n````");
        AssertNormalizeNoTrim("````csharp hideNewKeyword=true\npublic void HelloWorld();\n{\n}\n````");
    }

    [TestCase("```csharp\nConsole.WriteLine(1);\n", "```csharp\nConsole.WriteLine(1);\n```")]
    [TestCase("````markdown\n```csharp\nvar x = 1;\n```\n", "````markdown\n```csharp\nvar x = 1;\n```\n````")]
    [TestCase("~~~python\nprint(1)\n", "~~~python\nprint(1)\n~~~")]
    [TestCase("> ```csharp\n> var x = 1;\n\nAfter", "> ```csharp\n> var x = 1;\n> ```\n\nAfter")]
    [TestCase("```csharp\nvar x = 1;\n`````", "```csharp\nvar x = 1;\n```")]
    [TestCase("```", "```\n```")]
    [TestCase("- ```js\n  var x = 1;", "- ```js\n  var x = 1;\n  ```")]
    [TestCase("~~~\nx\n\n", "~~~\nx\n\n~~~")]
    public void UnclosedFencedCodeBlockPreservesDelimiters(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    // Without the indent of the opening fence, these lines of code would close the block
    [TestCase(" ~~~\n    ~~~\n~~~", "~~~~\n   ~~~\n~~~~")]
    [TestCase("  ```\n     ````  \nx\n```", "`````\n   ````  \nx\n`````")]
    [TestCase("  ```\n    ``\n     ~~~\n```", "```\n  ``\n   ~~~\n```")]
    public void FencesAreLongerThanCodeLinesThatWouldCloseThem(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    // Without the indent, the second line would start a block on its own
    [TestCase("x\n    * a", "x\n    * a")]
    [TestCase("x\n    - a", "x\n    - a")]
    [TestCase("[x\n    * ](u)", "[x\n    * ](u)")]
    [TestCase("[x\n    1. ](u)", "[x\n    1. ](u)")]
    [TestCase("x\n    + \u2003", "x\n    + \u2003")]
    [TestCase("x\n    + a", "x\n    + a")]
    [TestCase("x\n    1. a", "x\n    1. a")]
    [TestCase("x\n    01) a", "x\n    01) a")]
    [TestCase("x\n    > a", "x\n    > a")]
    [TestCase("x\n    >", "x\n    >")]
    [TestCase("x\n    # a", "x\n    # a")]
    [TestCase("x\n    ###### a", "x\n    ###### a")]
    [TestCase("x\n    #", "x\n    #")]
    [TestCase("x\n    ```", "x\n    ```")]
    [TestCase("x\n    ``` a", "x\n    ``` a")]
    [TestCase("x\n    ~~~", "x\n    ~~~")]
    [TestCase("x\n    ~~~ a`b", "x\n    ~~~ a`b")]
    [TestCase("x\n    ---", "x\n    ---")]
    [TestCase("x\n    -", "x\n    -")]
    [TestCase("x\n    ===", "x\n    ===")]
    [TestCase("x\n    * * *", "x\n    * * *")]
    [TestCase("x\n    _ _ _", "x\n    _ _ _")]
    [TestCase("x\n    <div>", "x\n    <div>")]
    [TestCase("x\n    </div", "x\n    </div")]
    [TestCase("x\n    <!-- a -->", "x\n    <!-- a -->")]
    [TestCase("x\n    <?a", "x\n    <?a")]
    [TestCase("x\n    <!a>", "x\n    <!a>")]
    [TestCase("x\n    <![CDATA[a]]>", "x\n    <![CDATA[a]]>")]
    [TestCase("x\n    <script>", "x\n    <script>")]
    [TestCase("x  \n    - a", "x  \n    - a")]
    [TestCase("x\\\n    - a", "x\\\n    - a")]
    [TestCase("*x\n    - a*", "*x\n    - a*")]
    [TestCase("x\n    - *a*", "x\n    - *a*")]
    [TestCase("> x\n>     - a", "> x\n>     - a")]
    [TestCase("- x\n      - a", "- x\n      - a")]
    [TestCase("x\n\t# a", "x\n    # a")]
    [TestCase("x\n          - a", "x\n    - a")]
    [TestCase("> x\n    - a", "> x\n>     - a")]
    [TestCase("- x\n      # a\ny", "- x\n      # a\n  y")]
    public void ParagraphLinesThatWouldStartABlockAreIndented(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    [TestCase("x\n    *", "x\n*")]
    [TestCase("x\n    +", "x\n+")]
    [TestCase("x\n    -a", "x\n-a")]
    [TestCase("[x\n    -](u)", "[x\n-](u)")]
    [TestCase("x\n    1.", "x\n1.")]
    [TestCase("x\n    2. a", "x\n2. a")]
    [TestCase("x\n    10. a", "x\n10. a")]
    [TestCase("x\n    1.a", "x\n1.a")]
    [TestCase("x\n    #a", "x\n#a")]
    [TestCase("x\n    ####### a", "x\n####### a")]
    [TestCase("x\n    ``", "x\n``")]
    [TestCase("x\n    ``` a`", "x\n``` a`")]
    [TestCase("x\n    ~~", "x\n~~")]
    [TestCase("x\n    = a", "x\n= a")]
    [TestCase("x\n    --a", "x\n--a")]
    [TestCase("x\n    __", "x\n__")]
    [TestCase("x\n    _ _", "x\n_ _")]
    [TestCase("x\n    <a>", "x\n<a>")]
    [TestCase("x\n    <div]", "x\n<div]")]
    [TestCase("x\n    <divx>", "x\n<divx>")]
    [TestCase("x\n    <", "x\n<")]
    [TestCase("x\n    \\- a", "x\n\\- a")]
    [TestCase("x\n    \\# a", "x\n\\# a")]
    [TestCase("x\n    \\> a", "x\n\\> a")]
    [TestCase("x\n    \\---", "x\n\\---")]
    [TestCase("x\n    a - b", "x\na - b")]
    [TestCase("x\n    *** *a*** b", "x\n*** *a*** b")]
    [TestCase("*x\n    -*", "*x\n-*")]
    [TestCase("x\n    --\\\ny", "x\n--\\\ny")]
    [TestCase("*x\n    **", "*x\n**")]
    public void OtherParagraphLinesAreNotIndented(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    [Test]
    public void FencedCodeBlockWithoutFenceLengthGetsThreeFenceCharacters()
    {
        var document = Markdown.Parse("```\nx\n```");
        document.Descendants<FencedCodeBlock>().Single().OpeningFencedCharCount = 0;

        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        renderer.Render(document);

        Assert.AreEqual("```\nx\n```", writer.ToString());
    }

    [TestCase("```a&#96;b\nx\n```", "```a&#96;b\nx\n```", "a`b", "")]
    [TestCase("~~~a&#96;b\nx\n~~~", "~~~a`b\nx\n~~~", "a`b", "")]
    [TestCase("~~~a&#32;b\nx\n~~~", "~~~a&#32;b\nx\n~~~", "a b", "")]
    [TestCase("```a&#9;b\nx\n```", "```a&#9;b\nx\n```", "a\tb", "")]
    [TestCase("~~~ ~\nx\n~~~", "~~~ ~\nx\n~~~", "~", "")]
    [TestCase("```a\\\\*b\nx\n```", "```a\\\\*b\nx\n```", "a\\*b", "")]
    [TestCase("```c&#92;\nx\n```", "```c\\\\\nx\n```", "c\\", "")]
    [TestCase("```a&amp;copy;\nx\n```", "```a&amp;copy;\nx\n```", "a&copy;", "")]
    [TestCase("~~~a\\&amp;\nx\n~~~", "~~~a&amp;amp;\nx\n~~~", "a&amp;", "")]
    [TestCase("```js x&#96;y &#32;z\nx\n```", "```js x&#96;y  z\nx\n```", "js", "x`y  z")]
    [TestCase("```csharp hideNewKeyword=true\nx\n```", "```csharp hideNewKeyword=true\nx\n```", "csharp", "hideNewKeyword=true")]
    public void FencedCodeInfoAndArgumentsParseBack(string input, string expected, string info, string arguments)
    {
        var pipeline = new MarkdownPipelineBuilder().Build();

        var block = Markdown.Parse(input, pipeline).Descendants<FencedCodeBlock>().Single();
        Assert.AreEqual(info, block.Info);
        Assert.AreEqual(arguments, block.Arguments);

        AssertNormalizeKeepsHtml(input, expected, pipeline);

        var reparsed = Markdown.Parse(expected, pipeline).Descendants<FencedCodeBlock>().Single();
        Assert.AreEqual(info, reparsed.Info);
        Assert.AreEqual(arguments, reparsed.Arguments);
    }

    [Test]
    public void UnclosedMathBlockPreservesDoubleDollarDelimiters()
    {
        AssertNormalizeKeepsHtml("$$\nx + 1\n", "$$\nx + 1\n$$", new MarkdownPipelineBuilder().UseMathematics().Build());
    }

    [Test]
    public void Heading()
    {
        AssertNormalizeNoTrim("# Heading");
        AssertNormalizeNoTrim("## Heading");
        AssertNormalizeNoTrim("### Heading");
        AssertNormalizeNoTrim("#### Heading");
        AssertNormalizeNoTrim("##### Heading");
        AssertNormalizeNoTrim("###### Heading");
        AssertNormalizeNoTrim("###### Heading\n\ntext after two newlines");
        AssertNormalizeNoTrim("# Heading\nAnd Text1\n\nAndText2", options: new NormalizeOptions() { EmptyLineAfterHeading = false });

        AssertNormalizeNoTrim("Heading\n=======\n\ntext after two newlines", "# Heading\n\ntext after two newlines");
    }

    [TestCase("a\nb\n---", "a\nb\n---")]
    [TestCase("a\nb\n=", "a\nb\n===")]
    [TestCase("a\\\nb  \nc\n-\ntext", "a\\\nb  \nc\n---\n\ntext")]
    [TestCase("> a\n> *b\n> c*\n> ===", "> a\n> *b\n> c*\n> ===")]
    [TestCase("- a\n  b\n  ---\n- c", "- a\n  b\n  ---\n- c")]
    public void SetextHeadingWithLineBreaksStaysSetext(string input, string expected)
    {
        // An ATX heading cannot span several lines
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    // Without an additional closing sequence, the one at the end of the text would be removed
    [TestCase("C #\n===", "# C # #")]
    [TestCase("a ##\n---", "## a ## #")]
    [TestCase("# a # #", "# a # #")]
    [TestCase("# a # ###", "# a # #")]
    [TestCase("# # #", "# # #")]
    [TestCase("# a\t##  ##", "# a\t## #")]
    [TestCase("[a #\n===", "# [a # #")]
    [TestCase("# a *b* # #", "# a *b* # #")]
    [TestCase("> # a # #", "> # a # #")]
    [TestCase("# a #", "# a")]
    [TestCase("# a#", "# a#")]
    [TestCase("# a \\#", "# a \\#")]
    [TestCase("# a \\##", "# a \\##")]
    [TestCase("# `a #`", "# `a #`")]
    [TestCase("# *a #*", "# *a #*")]
    [TestCase("# a # b", "# a # b")]
    [TestCase("[#\n===", "# [#")]
    [TestCase("# a &#35;", "# a &#35;")]
    public void HeadingTextThatEndsWithAClosingSequence(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    [Test]
    public void AutoIdentifiersDoNotEmitGeneratedLinkReferenceDefinitions()
    {
        var pipeline = new MarkdownPipelineBuilder().UseAutoIdentifiers().Build();
        var document = Markdown.Parse("# Test\n\n## Test", pipeline);
        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);

        renderer.Render(document);

        Assert.AreEqual("# Test\n\n## Test", writer.ToString());
    }

    [TestCase("[foo]: /url\n\n# Foo\n\n[foo] [Foo]", "[foo]: /url\n\n# Foo\n\n[foo] [Foo]")]
    [TestCase("# Foo\n\n[Foo] [foo]\n\n[foo]: /url", "# Foo\n\n[Foo] [foo]\n\n[foo]: /url")]
    public void AutoIdentifiersDoNotEmitGeneratedLinkReferenceDefinitionsBesideParsedOnes(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().UseAutoIdentifiers().Build());
    }

    [TestCase("::: note\nHello\n:::\n\n# Foo", "::: note\nHello\n:::\n\n# Foo")]
    [TestCase(":::\n:::", ":::\n:::")]
    [TestCase("::: note\nHello", "::: note\nHello\n:::")]
    [TestCase(":::: outer arg1 arg2\n::: inner\nText ::inline::\n:::\n::::", ":::: outer arg1 arg2\n::: inner\nText ::inline::\n:::\n::::")]
    [TestCase("::: outer\n::: inner\nText\n:::\n:::", "::: outer\n::: inner\nText\n:::\n:::")]
    [TestCase("- item\n\n  ::: note\n  > quote\n  :::\n- next", "- item\n  \n  ::: note\n  > quote\n  :::\n\n- next")]
    public void CustomContainer(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().UseCustomContainers().Build());
    }

    [TestCase("Text[^1]\n\n[^1]: Hello\n\n# Foo", "Text[^1]\n\n# Foo\n\n[^1]: Hello")]
    [TestCase(
        "A[^a] B[^b] A again[^a]\n\n[^b]: Second\n\n    with more\n\n[^a]: First\n\n    ```\n    code\n    ```\n\n[^unused]: Unused",
        "A[^a] B[^b] A again[^a]\n\n[^a]: First\n    \n    ```\n    code\n    ```\n\n[^b]: Second\n    \n    with more")]
    [TestCase("Text[^1]\n\n[^1]: - item", "Text[^1]\n\n[^1]: \n    - item")]
    [TestCase("[foo]: /url\n\nSee [foo] and[^1].\n\n[^1]: Note", "[foo]: /url\n\nSee [foo] and[^1].\n\n[^1]: Note")]
    [TestCase("Text[^a\\\\b]\n\n[^a\\\\b]: Note", "Text[^a\\\\b]\n\n[^a\\\\b]: Note")]
    [TestCase("Text[^a\\[\\_]\n\n[^a\\[\\_]: Note", "Text[^a\\[\\_]\n\n[^a\\[\\_]: Note")]
    public void Footnotes(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().UseFootnotes().Build());
    }

    [TestCase("::: note\nHello\n:::\n\n# Foo")]
    [TestCase("Text[^1]\n\n[^1]: Hello\n\n# Foo")]
    [TestCase("[foo]: /url\n\n# Foo\n\n::: note\nSee [foo], [Foo] and[^1].\n:::\n\n[^1]: Note")]
    public void AdvancedExtensionsKeepHtml(string input)
    {
        AssertNormalizeKeepsHtml(input, null, new MarkdownPipelineBuilder().UseAdvancedExtensions().Build());
    }

    private static void AssertNormalizeKeepsHtml(string input, string expected, MarkdownPipeline pipeline)
    {
        string normalized = Markdown.Normalize(input, pipeline: pipeline);

        if (expected is not null)
        {
            Assert.AreEqual(expected, normalized);
        }
        Assert.AreEqual(Markdown.ToHtml(input, pipeline), Markdown.ToHtml(normalized, pipeline));
        Assert.AreEqual(normalized, Markdown.Normalize(normalized, pipeline: pipeline));
    }

    [Test]
    public void Backslash()
    {
        AssertNormalizeNoTrim("This is a hardline  \nAnd this is another hardline\\\nThis is standard newline");
        AssertNormalizeNoTrim("This is a line\nWith another line\nAnd a last line");
    }

    [Test]
    public void HtmlBlock()
    {
        /*AssertNormalizeNoTrim(@"<div id=""foo"" class=""bar
baz"">
</ div >");*/ // TODO: Bug: Throws Exception during emit
    }

    [TestCase("<div>\n\ntext")]
    [TestCase("<div>\ntext\n</div>\n\n# Heading")]
    [TestCase("<div>\n\n[a]: /a\n\n[a]")]
    [TestCase("> <div>\n> \n> text")]
    [TestCase("- <div>\n  \n  text")]
    [TestCase("<!-- comment -->\n\ntext\n\n<div>")]
    public void HtmlBlockIsSeparatedFromTheNextBlock(string input)
    {
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().Build());
    }

    [TestCase("-\t> \t<pre>", "- >   <pre>", "<blockquote>\n  <pre>\n</blockquote>")]
    [TestCase(">  \t<pre>\n> \ta", ">   <pre>\n> \ta", "<blockquote>\n  <pre>\n\ta\n</blockquote>")]
    [TestCase("  <pre>\n\ta", "  <pre>\n\ta", "  <pre>\n\ta")]
    [TestCase("-\n   <div>\n   a", "- <div>\n   a", "<li><div>\n a\n</li>")]
    public void HtmlBlockIndentIsWrittenWithSpaces(string input, string expected, string expectedHtml)
    {
        // The tab is two columns wide after `-\t> `, but four columns wide after `- > `, where it would start code.
        // An HTML block that starts a list item is written right after the marker, without its indent.
        string normalized = Markdown.Normalize(input);

        Assert.AreEqual(expected, normalized);
        Assert.That(Markdown.ToHtml(normalized), Does.Contain(expectedHtml));
        Assert.AreEqual(normalized, Markdown.Normalize(normalized));
    }

    [Test]
    public void Paragraph()
    {
        AssertNormalizeNoTrim("This is a plain paragraph");
        AssertNormalizeNoTrim(@"This
is
a
plain
paragraph");
    }

    [Test]
    public void ParagraphMulti()
    {
        AssertNormalizeNoTrim(@"line1

line2

line3");
    }

    [Test]
    public void ListUnordered()
    {
        AssertNormalizeNoTrim(@"- a
- b
- c");
    }

    [Test]
    public void ListUnorderedLoose()
    {
        AssertNormalizeNoTrim(@"- a

- b

- c");
    }

    [Test]
    public void ListUnorderedSingleLineNested()
    {
        AssertNormalizeNoTrim("- - a");
    }

    [Test]
    public void ListUnorderedWithQuoteBlock()
    {
        AssertNormalizeNoTrim("- > p");
    }

    [TestCase("- > a\n  > \n  > b")]
    [TestCase("1. > a\n   > \n   > b\n2. c")]
    [TestCase("- > > a\n  > > \n  > > b")]
    [TestCase("- > a\n- b\n  - > c\n    > \n    > d\n  - e")]
    [TestCase("> - a\n> - > b\n>   > \n>   > c\n> - d")]
    public void QuoteInTightListKeepsItsParagraphs(string markdown)
    {
        AssertNormalizeNoTrim(markdown);
    }

    [TestCase("- >", "- > ")]
    [TestCase("1. >", "1. > ")]
    [TestCase("- >\n- a", "- > \n- a")]
    [TestCase("1. >\n2. a", "1. > \n2. a")]
    [TestCase("- > >", "- > > ")]
    [TestCase("- >\n\ntext", "- > \n\ntext")]
    [TestCase(">", "> ")]
    public void EmptyQuotePreservesMarkers(string markdown, string expected)
    {
        AssertNormalizeNoTrim(markdown, expected);
        AssertNormalizeNoTrim(expected);
    }

    [Test]
    public void EmptyQuoteWithoutSpacePreservesMarkers()
    {
        AssertNormalizeNoTrim("- >", options: new NormalizeOptions { SpaceAfterQuoteBlock = false });
    }

    [Test]
    public void ListOrderedWithQuoteBlocks()
    {
        AssertNormalizeNoTrim("List of blockquotes\n1. > first\n2. > second\n3. > third",
            "List of blockquotes\n\n1. > first\n2. > second\n3. > third");
        AssertNormalizeNoTrim("9. > first\n   > continuation\n10. > second\n    > continuation");
    }

    [Test]
    public void HangingIndentUsesMarkerOnceAndComposesWithNestedIndents()
    {
        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        renderer.PushHangingIndent("10. ");
        renderer.PushIndent("> ");
        renderer.WriteLine("first");
        renderer.WriteLine("second");
        renderer.PopIndent();
        renderer.WriteLine("third");
        renderer.PopIndent();
        renderer.Write("last");

        Assert.AreEqual("10. > first\n    > second\n    third\nlast", writer.ToString());
    }

    [Test]
    public void HangingIndentRejectsNullWithoutChangingState()
    {
        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        var exception = Assert.Throws<ArgumentNullException>(() => renderer.PushHangingIndent(null));
        Assert.AreEqual("marker", exception.ParamName);
        renderer.Write("text");
        Assert.AreEqual("text", writer.ToString());
    }

    [Test]
    public void LineSpecificIndentRejectsNullWithoutChangingState()
    {
        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        renderer.PushIndent("> ");
        renderer.Write("first");

        var exception = Assert.Throws<ArgumentNullException>(() => renderer.PushIndent((string[])null));
        Assert.AreEqual("lineSpecific", exception.ParamName);
        renderer.WriteLine(" second");
        renderer.Write("third");
        renderer.PopIndent();

        Assert.AreEqual("> first second\n> third", writer.ToString());
    }

    [Test]
    public void LineSpecificIndentStopsAfterLastEntry()
    {
        using var writer = new StringWriter();
        var renderer = new NormalizeRenderer(writer);
        renderer.PushIndent(new[] { "first: ", "next: " });
        renderer.WriteLine("a");
        renderer.WriteLine("b");
        renderer.Write("c");
        renderer.PopIndent();

        Assert.AreEqual("first: a\nnext: b\nc", writer.ToString());
    }

    [TestCase("A. First\nB. Second")]
    [TestCase("z) Last\nz) Again")]
    [TestCase("z) Last\na) Restart")]
    [TestCase("xxxx. Forty\ni. Again")]
    [TestCase("XXXIX) Before\nXXXX) After")]
    [TestCase("I) First\nII) Second\n    i. Nested\n    ii. Nested again\nIII) Third")]
    public void NormalizeListExtrasPreservesMarkers(string input)
    {
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().UseListExtras().Build());
    }

    [TestCase("A. First\nA. Second", "A. First\nB. Second")]
    [TestCase("y. First\na. Second\nb. Third", "y. First\nz. Second\nb. Third")]
    [TestCase("XXXVIII. First\nI. Second\nI. Third", "XXXVIII. First\nXXXIX. Second\nI. Third")]
    [TestCase("h. Eight\nh. Nine", "h. Eight\ni. Nine")]
    [TestCase("iv. Fourth\nix. Fifth", "iv. Fourth\nv. Fifth")]
    [TestCase("iii. Third\ni. Fourth\n   - child", "iii. Third\niv. Fourth\n    - child")]
    [TestCase("iiii. Fourth\n      ii. Nested", "iv. Fourth\n    ii. Nested")]
    [TestCase("a. First\niiv. Fifth", "a. First\n\niiiii. Fifth")]
    [TestCase("> A)\tFirst\r\n> VV) Tenth", "> A) First\n> \n> VV) Tenth")]
    [TestCase("- outer\n  a. First\n  vv. Tenth", "- outer\n  a. First\n  vv. Tenth")]
    [TestCase("I. One\nI.", "I. One\nII. ")]
    public void NormalizeListExtrasKeepsListTypeAndStart(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().UseListExtras().Build());
    }

    [TestCase("h. First\nh. Second", 'a', 8)]
    [TestCase("iiii. First\ni. Second", 'i', 4)]
    public void NormalizeListExtrasRenumbersWithTrivia(string input, char bulletType, int start)
    {
        var pipeline = new MarkdownPipelineBuilder().UseListExtras().EnableTrackTrivia().Build();
        var normalized = Markdown.Normalize(input, pipeline: pipeline);
        var list = (ListBlock)Markdown.Parse(normalized, pipeline)[0];
        Assert.AreEqual(bulletType, list.BulletType);
        Assert.AreEqual(new[] { start, start + 1 }, list.Select(item => ((ListItemBlock)item).Order).ToArray());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void OrderedListNormalizationRenumbersWithoutSourceBullets(bool trackTrivia)
    {
        var builder = new MarkdownPipelineBuilder();
        if (trackTrivia)
        {
            builder.EnableTrackTrivia();
        }
        var normalized = Markdown.Normalize("3. first\n9. second\n9. third", pipeline: builder.Build());
        var list = (ListBlock)Markdown.Parse(normalized)[0];
        Assert.AreEqual(new[] { 3, 4, 5 }, list.Select(item => ((ListItemBlock)item).Order).ToArray());
    }

    [Test]
    public void ListUnorderedEmpty()
    {
        AssertNormalizeNoTrim("-", "- ");
        AssertNormalizeNoTrim("- ");
    }

    [Test]
    public void ListOrderedLooseAndCodeBlock()
    {
        AssertNormalizeNoTrim(@"1. ```
   foo
   ```
   
   bar");
    }

    [Test]
    public void ListUnorderedLooseTop()
    {
        AssertNormalizeNoTrim(@"* foo
  * bar
  
  baz", @"* foo
  
  * bar
  
  baz", options: new NormalizeOptions() { ListItemCharacter = '*' });
    }

    [Test]
    public void ListUnorderedLooseMultiParagraph()
    {
        AssertNormalizeNoTrim(
@"- a
  
  And another paragraph a

- b
  
  And another paragraph b

- c");
    }


    [Test]
    public void ListOrdered()
    {
        AssertNormalizeNoTrim(@"1. a
2. b
3. c");
    }


    [Test]
    public void ListOrderedAndIntended()
    {
        AssertNormalizeNoTrim(@"1. a
2. b
   - foo
   - bar
     a) 1234
     b) 1324
3. c
4. c
5. c
6. c
7. c
8. c
9. c
10. c
    - Foo
    - Bar
11. c
12. c");
    }

    [Test]
    public void ListOrderedEmpty()
    {
        AssertNormalizeNoTrim("1.", "1. ");
        AssertNormalizeNoTrim("1. ");
    }

    [Test]
    public void HeaderAndParagraph()
    {
        AssertNormalizeNoTrim(@"# heading

paragraph

paragraph2 without newlines");
    }


    [Test]
    public void QuoteBlock()
    {
        AssertNormalizeNoTrim(@"> test1
> 
> test2");

        AssertNormalizeNoTrim(@"> test1
This is a continuation
> test2",
            @"> test1
> This is a continuation
> test2"
);

        AssertNormalizeNoTrim(@"> test1
> -foobar

asdf

> test2
> -foobar sen.");
    }

    [Test]
    public void ThematicBreak()
    {
        AssertNormalizeNoTrim("***\n");

        AssertNormalizeNoTrim("* * *\n", "***\n");
    }

    [Test]
    public void AutolinkInline()
    {
        AssertNormalizeNoTrim("This has a <auto.link.com>");
    }

    [Test]
    public void CodeInline()
    {
        AssertNormalizeNoTrim("This has a ` ` in it");
        AssertNormalizeNoTrim("This has a `HelloWorld()` in it");
        AssertNormalizeNoTrim(@"This has a ``Hello`World()`` in it");
        AssertNormalizeNoTrim(@"This has a ``` Hello`World() ``` in it", @"This has a ``Hello`World()`` in it");
        AssertNormalizeNoTrim(@"This has a ``Hello`World()` `` in it");
        AssertNormalizeNoTrim(@"This has a ```` ``Hello```World()` ```` in it");
        AssertNormalizeNoTrim(@"This has a `` `Hello`World()`` in it");
        AssertNormalizeNoTrim(@"This has a ``` ``Hello`World()` ``` in it");
    }

    [TestCase("`` `code ``")]
    [TestCase("`` code` ``")]
    [TestCase("`  code  `")]
    [TestCase("`  \t  `")]
    [TestCase("`   `")]
    public void CodeInlinePreservesPadding(string input)
    {
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().Build());
    }

    // Shorter or longer delimiters would match the backticks in the text before the code
    [TestCase("a ` and ``b``", "a ` and ``b``")]
    [TestCase("``` `a``b`", "``` `a``b`")]
    [TestCase("*a `* ``b``", "*a `* ``b``")]
    [TestCase("[a `](b) ``c``", "[a `](b) ``c``")]
    [TestCase("a `\n``b``", "a `\n``b``")]
    [TestCase("[` ``b``", "[` ``b``")]
    [TestCase("``a`` `", "`a` `")]
    [TestCase("`a` ``b``", "`a` `b`")]
    [TestCase("a ``b``", "a `b`")]
    [TestCase("a `\n\n``b``", "a `\n\n`b`")]
    [TestCase("a `\n\n# ``b``", "a `\n\n# `b`")]
    public void CodeInlineAfterBacktickKeepsDelimiters(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().Build());
    }

    [Test]
    public void NormalizingManyCodeSpansDoesNotRescanTheParagraph()
    {
        static long RenderAllocations(int count)
        {
            var document = Markdown.Parse(string.Join(" ", Enumerable.Repeat("``x``", count)));
            using var writer = new StringWriter();
            var renderer = new NormalizeRenderer(writer);

            var before = GC.GetAllocatedBytesForCurrentThread();
            renderer.Render(document);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(writer.ToString(), Is.EqualTo(string.Join(" ", Enumerable.Repeat("`x`", count))));
            return allocated;
        }

        // Four times as many spans should cost about 4x, not 16x from walking every prefix.
        var baseline = RenderAllocations(250);
        Assert.That(RenderAllocations(1000), Is.LessThan(8 * baseline));
    }

    [Test]
    public void GfmTableCellsHaveIndependentCodeDelimiters()
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions { UseGfmRules = true }).Build();
        AssertNormalizeKeepsHtml("| ` | ``x`` |\n| --- | --- |", "| ` | `x` |\n| --- | --- |", pipeline);
    }

    [TestCase("a `\n\n| a | ``b`` |\n| --- | --- |", "a `\n\n| a | `b` |\n| --- | --- |")]
    [TestCase("| ` | ``x`` |\n| --- | --- |\n| a | b |", "| ` | ``x`` |\n| --- | --- |\n| a | b |")]
    [TestCase("| a | ` |\n| --- | --- |\n| ``x`` | b |", "| a | ` |\n| --- | --- |\n| ``x`` | b |")]
    [TestCase("| a | ``x`` |\n| --- | --- |\n| a | b |", "| a | `x` |\n| --- | --- |\n| a | b |")]
    public void CodeInlineAfterBacktickInPipeTableKeepsDelimiters(string input, string expected)
    {
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder().UsePipeTables().Build());
    }

    [Test]
    public void EmphasisInline()
    {
        AssertNormalizeNoTrim("This is a plain **paragraph**");
        AssertNormalizeNoTrim("This is a plain *paragraph*");
        AssertNormalizeNoTrim("This is a plain _paragraph_");
        AssertNormalizeNoTrim("This is a plain __paragraph__");
        AssertNormalizeNoTrim("This is a pl*ai*n **paragraph**");
    }

    [Test]
    public void LineBreakInline()
    {
        AssertNormalizeNoTrim("normal\nline break");
        AssertNormalizeNoTrim("hard  \nline break");
        AssertNormalizeNoTrim("This is a hardline  \nAnd this is another hardline\\\nThis is standard newline");
        AssertNormalizeNoTrim("This is a line\nWith another line\nAnd a last line");
    }

    [Test]
    public void LinkInline()
    {
        AssertNormalizeNoTrim("This is a [link](http://company.com)");
        AssertNormalizeNoTrim("This is an ![image](http://company.com)");

        AssertNormalizeNoTrim(@"This is a [link](http://company.com ""Crazy Company"")");
        AssertNormalizeNoTrim(@"This is a [link](http://company.com ""Crazy \"" Company"")");
    }

    [TestCase("[link]()")]
    [TestCase("![image]()")]
    [TestCase("[link](<> \"title\")")]
    [TestCase("[label][] and [label]()\n\n[label]: target")]
    public void PreserveEmptyLinkDestination(string markdown)
    {
        AssertNormalizeNoTrim(markdown);
    }

    // Destinations and titles are escaped so that they parse back to the same values
    [TestCase("[a](<> \"\")", "[a](<> \"\")")]
    [TestCase("[a](<> \"t\\\\\")", "[a](<> \"t\\\\\")")]
    [TestCase("[a](/u \"q\\\"&amp;copy; \\\\\")", "[a](/u \"q\\\"&amp;copy; \\\\\")")]
    [TestCase("[a](/u&amp;copy;)", "[a](/u&amp;copy;)")]
    [TestCase("[a](<p q>)", "[a](<p q>)")]
    [TestCase("[a](<\\<p>)", "[a](<\\<p>)")]
    [TestCase("[a](p\\))", "[a](p\\))")]
    [TestCase("[a](p\\\\)", "[a](p\\\\)")]
    [TestCase("[a](p&#10;q)", "[a](<p&#10;q>)")]
    [TestCase("[a](/u?b=1&c=2)", "[a](/u?b=1&c=2)")]
    [TestCase("[a](/wiki/Foo_(bar))", "[a](/wiki/Foo_(bar))")]
    [TestCase("[a*b*][r]\n\n[r]: <>", "[a*b*][r]\n\n[r]: <>")]
    [TestCase("[r][]\n\n[r]: <p q> \"t\\\\\"", "[r][]\n\n[r]: <p q> \"t\\\\\"")]
    [TestCase("[r]\n\n[r]: /u?b=1&amp;c=2 \"Q&amp;A\"", "[r]\n\n[r]: /u?b=1&amp;c=2 \"Q&amp;A\"")]
    [TestCase("[r]\n\n[r]: /f&ouml; \"f&#246;\"", "[r]\n\n[r]: /f&ouml; \"f&#246;\"")]
    [TestCase("[r]\n\n[r]: /p&#10;q \"&quot;\"", "[r]\n\n[r]: /p&#10;q \"&quot;\"")]
    [TestCase("[r]\n\n[r]: /u\\\\&amp;copy; \"\\\"&amp;copy;\"", "[r]\n\n[r]: /u\\\\&amp;copy; \"\\\"&amp;copy;\"")]
    [TestCase("[r]\n\n[r]: /u?b=1&c=2 \"Q&A\"", "[r]\n\n[r]: /u?b=1&c=2 \"Q&A\"")]
    public void LinkDestinationAndTitleParseBack(string markdown, string expected)
    {
        AssertNormalizeNoTrim(markdown, expected);
        AssertLinksParseBack(markdown);
    }

    // Labels are matched as written, so they keep their escapes
    [TestCase("[x][C\\#]\n\n[C\\#]: /u", "[x][C\\#]\n\n[C\\#]: /u")]
    [TestCase("[x][a\\\\]\n\n[a\\\\]: /u", "[x][a\\\\]\n\n[a\\\\]: /u")]
    [TestCase("[x][a\\[\\]\\*]\n\n[a\\[\\]\\*]: /u", "[x][a\\[\\]\\*]\n\n[a\\[\\]\\*]: /u")]
    [TestCase("[x][a\\ ]\n\n[a\\  ]: /u", "[x][a\\ ]\n\n[a\\ ]: /u")]
    public void LinkLabelParsesBack(string markdown, string expected)
    {
        AssertNormalizeNoTrim(markdown, expected);
        AssertLinksParseBack(markdown);
    }

    [TestCase("[a\\\\b] [a\\b]\n\n[a\\b]: /single\n[a\\\\b]: /double")]
    [TestCase("[one][a\\b] [two][a\\\\b]\n\n[a\\b]: /single\n[a\\\\b]: /double")]
    public void DistinctReferenceSpellingsKeepTheirTargets(string input)
    {
        AssertNormalizeKeepsHtml(input, null, new MarkdownPipelineBuilder().Build());
    }

    [TestCase("[C\\#`]")]
    [TestCase("[C\\#`][]")]
    [TestCase("![C\\#`]")]
    public void EscapedReferenceWithAnUnmatchedBacktick(string reference)
    {
        var input = reference + "\n\n[C\\#`]: /x";
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().Build());
    }

    // More than 32 nested parentheses need angle brackets or escaped parentheses
    [Test]
    public void DeeplyNestedLinkDestinationParsesBack()
    {
        var url = new string('(', 33) + "x" + new string(')', 33);
        var escaped = url.Replace("(", "\\(").Replace(")", "\\)");

        AssertNormalizeNoTrim($"[a](<{url}>)", $"[a]({escaped})");
        AssertLinksParseBack($"[a](<{url}>)");
    }

    private static void AssertLinksParseBack(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().Build();
        var document = Markdown.Parse(markdown, pipeline);
        var normalized = Markdown.Parse(Markdown.Normalize(markdown, pipeline: pipeline), pipeline);

        Assert.That(Links(normalized), Is.EqualTo(Links(document)));
        Assert.That(Links(document), Is.Not.Empty);

        static string[] Links(MarkdownDocument document) =>
            document.Descendants<LinkInline>().Select(link => $"link [{link.Url}] [{link.Title}]")
                .Concat(document.Descendants<LinkReferenceDefinition>().Select(def => $"definition {def.Label} [{def.Url}] [{def.Title}]"))
                .ToArray();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LinkReferenceDefinitionsKeepTheirSourcePositions(bool advancedExtensions)
    {
        var builder = new MarkdownPipelineBuilder();
        if (advancedExtensions)
        {
            builder.UseAdvancedExtensions();
        }
        var pipeline = builder.Build();
        const string input = "[first]: /one\n\nFirst section.\n\n[second]: /two\n\nSecond section.";

        AssertNormalizeKeepsHtml(input, input, pipeline);
    }

    [TestCase("[a]: /a\n[b]: /b\n\n[a] [b]")]
    [TestCase("[a]: /a\n\n# Section\n\n[b]: /b\n\n[a] [b]")]
    [TestCase("> [a]: /a\n> \n> [a]")]
    [TestCase("- [a]: /a\n  \n  [a]")]
    [TestCase("- [a]: /a\n  [a]\n- b")]
    [TestCase("> - [a]: /a\n>   [b]: /b\n>   [a] [b]")]
    [TestCase("- > [a]: /a\n  > \n  > (hello)\n\n[a]")]
    [TestCase("[a]: /a\n\n[a]\n\n[a]: /other")]
    public void LinkReferenceDefinitionsKeepTheirContainersAndResolution(string input)
    {
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().Build());
        AssertNormalizeKeepsHtml(input, input, new MarkdownPipelineBuilder().UseAdvancedExtensions().Build());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LinkReferenceDefinitionRunsBeforeText(bool trackTrivia)
    {
        const string input = "[a]: /a\r\n[b]:\t/b\r\n\r\n[c]: /c\r\n[a] [b] [c]";
        const string expected = "[a]: /a\n[b]: /b\n[c]: /c\n\n[a] [b] [c]";
        AssertNormalizeKeepsHtml(input, expected, new MarkdownPipelineBuilder { TrackTrivia = trackTrivia }.Build());
    }

    [Test]
    public void LinkReferenceDefinition()
    {
        // Full link
        AssertNormalizeNoTrim("This is a [link][MyLink]\n\n[MyLink]: http://company.com");

        AssertNormalizeNoTrim("[MyLink]: http://company.com\nThis is a [link][MyLink]",
            "[MyLink]: http://company.com\n\nThis is a [link][MyLink]");

        AssertNormalizeNoTrim("This is a [link][MyLink] a normal link [link](http://google.com) and another def link [link2][MyLink2]\n\n[MyLink]: http://company.com\n[MyLink2]: http://company2.com");

        // Collapsed link
        AssertNormalizeNoTrim("This is a [link][]\n\n[link]: http://company.com");

        // Shortcut link
        AssertNormalizeNoTrim("This is a [link]\n\n[link]: http://company.com");
    }

    [Test]
    public void EscapeInline()
    {
        AssertNormalizeNoTrim("This is an escape \\* with another \\[");
    }

    [Test]
    public void HtmlEntityInline()
    {
        AssertNormalizeNoTrim("This is a &auml; blank");
    }

    [Test]
    public void HtmlInline()
    {
        AssertNormalizeNoTrim("foo <hr/> bar");
        AssertNormalizeNoTrim(@"foo <hr foo=""bar""/> bar");
    }


    [Test]
    public void SpaceBetweenNodes()
    {
        AssertNormalizeNoTrim("# Hello World\nFoobar is a better bar.",
                              "# Hello World\n\nFoobar is a better bar.");
    }

    [Test]
    public void SpaceBetweenNodesEvenForHeadlines()
    {
        AssertNormalizeNoTrim("# Hello World\n## Chapter 1\nFoobar is a better bar.",
                              "# Hello World\n\n## Chapter 1\n\nFoobar is a better bar.");
    }

    [Test]
    public void SpaceRemoveAtStartAndEnd()
    {
        AssertNormalizeNoTrim("\n\n# Hello World\n## Chapter 1\nFoobar is a better bar.\n\n",
                              "# Hello World\n\n## Chapter 1\n\nFoobar is a better bar.");
    }

    [Test]
    public void SpaceShortenBetweenNodes()
    {
        AssertNormalizeNoTrim("# Hello World\n\n\n\nFoobar is a better bar.",
                              "# Hello World\n\nFoobar is a better bar.");
    }

    [Test]
    public void BiggerSample()
    {
        var input = @"# Heading 1

This is a paragraph

This is another paragraph

- This is a list item 1
- This is a list item 2
- This is a list item 3

```C#
This is a code block
```

> This is a quote block

    This is an indented code block
    line 2 of indented

This is a last line";
        AssertNormalizeNoTrim(input);
    }

    [Test]
    public void TaskLists()
    {
        AssertNormalizeNoTrim("- [X] This is done");
        AssertNormalizeNoTrim("- [x] This is done",
                              "- [X] This is done");
        AssertNormalizeNoTrim("- [ ] This is not done");

        // ignore
        AssertNormalizeNoTrim("[x] This is not a task list");
        AssertNormalizeNoTrim("[ ] This is not a task list");
    }

    [Test]
    public void JiraLinks()
    {
        AssertNormalizeNoTrim("FOO-1234");
        AssertNormalizeNoTrim("AB-1");

        AssertNormalizeNoTrim("**Hello World AB-1**");
    }

    [Test]
    public void AutoLinks()
    {
        AssertNormalizeNoTrim("Hello from http://example.com/foo", "Hello from [http://example.com/foo](http://example.com/foo)", new NormalizeOptions() { ExpandAutoLinks = true, });
        AssertNormalizeNoTrim("Hello from www.example.com/foo", "Hello from [www.example.com/foo](http://www.example.com/foo)", new NormalizeOptions() { ExpandAutoLinks = true, });
        AssertNormalizeNoTrim("Hello from ftp://example.com", "Hello from [ftp://example.com](ftp://example.com)", new NormalizeOptions() { ExpandAutoLinks = true, });
        AssertNormalizeNoTrim("Hello from mailto:hello@example.com", "Hello from [hello@example.com](mailto:hello@example.com)", new NormalizeOptions() { ExpandAutoLinks = true, });

        AssertNormalizeNoTrim("Hello from http://example.com/foo", "Hello from http://example.com/foo", new NormalizeOptions() { ExpandAutoLinks = false, });
        AssertNormalizeNoTrim("Hello from www.example.com/foo", "Hello from http://www.example.com/foo", new NormalizeOptions() { ExpandAutoLinks = false, });
        AssertNormalizeNoTrim("Hello from mailto:hello@example.com", "Hello from mailto:hello@example.com", new NormalizeOptions() { ExpandAutoLinks = false, });
    }

    [Test]
    public void InlineMathInGfmTable()
    {
        const string markdown = "| $a\\|b$ | c |\n| --- | --- |";
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions { UseGfmRules = true }).UseMathematics().Build();
        AssertNormalizeKeepsHtml(markdown, markdown, pipeline);
    }

    [TestCase(@"a $ x\ $ b")]
    [TestCase("Let $x=1$ hold, **$a_b$** and [$c$](/url).")]
    [TestCase("# The $n$ term")]
    [TestCase("$$x^2$$ and $a \\$ b$")]
    [TestCase("$*a*$ is not emphasis")]
    [TestCase("| $a$ | b |\n| --- | --- |\n| 1 | $$c$$ |")]
    public void InlineMath(string markdown)
    {
        AssertNormalizeKeepsHtml(markdown, markdown, new MarkdownPipelineBuilder().UsePipeTables().UseMathematics().Build());
    }

    [Test]
    public void PipeTables()
    {
        AssertNormalizeNoTrim(@"Foo | Bar
--- | ---
Hello | *World*",            @"| Foo | Bar |
| --- | --- |
| Hello | *World* |");
        AssertNormalizeNoTrim(@"
Foo | Bar
:---: | ---:
Hello | *World*",             @"| Foo | Bar |
| :---: | ---: |
| Hello | *World* |");
        AssertNormalizeNoTrim(@"| Foo |
| --- |
| Hello World |");
        AssertNormalizeNoTrim(@"| Foo | Bar |
| --- | --- |
| Hello World | *World* |");
        AssertNormalizeNoTrim(@"| Foo | Bar |
| :--- | ---: |
| Hello World | *World* |");
    }

    [Test]
    public void PipeTablesFollowedByText()
    {
        AssertNormalizeNoTrim(@"| Foo |
| --- |
| Hello World |

Text following the table.");
    }

    [TestCase("| A |\n| :--- |\n| x |")]
    [TestCase("| A | B |\n| :--- | :--- |\n| x | y |")]
    [TestCase("| A | B |\n| --- | :--- |\n| x | y |")]
    public void PipeTableAlignmentSurvivesNormalization(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables().Build();
        var normalized = Markdown.Normalize(markdown, pipeline: pipeline);
        Assert.AreEqual(markdown, normalized);
        Assert.AreEqual(Markdown.ToHtml(markdown, pipeline), Markdown.ToHtml(normalized, pipeline));
    }

    [TestCase("---")]
    [TestCase(":---")]
    [TestCase("---:")]
    public void PipeTableSeparatorMatchesExpandedHeader(string separator)
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables().Build();
        var markdown = $"| A |\n| {separator} |\n| x | y |";
        var normalized = Markdown.Normalize(markdown, pipeline: pipeline);
        Assert.AreEqual($"| A |  |\n| {separator} | {separator} |\n| x | y |", normalized);
        Assert.AreEqual(Markdown.ToHtml(markdown, pipeline), Markdown.ToHtml(normalized, pipeline));
        Assert.AreEqual(normalized, Markdown.Normalize(normalized, pipeline: pipeline));
    }

    [TestCase("---", "---------")]
    [TestCase(":---", "-------:")]
    [TestCase(":-----:", ":-------")]
    [TestCase("", "---")]
    [TestCase("---", "")]
    public void PipeTableInferredWidthsSurviveNormalization(string first, string second)
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions
        {
            InferColumnWidthsFromSeparator = true
        }).Build();
        var markdown = $"| A | B |\n| {first} | {second} |\n| x | y |";
        var normalized = Markdown.Normalize(markdown, pipeline: pipeline);
        Assert.AreEqual(markdown, normalized);
        Assert.AreEqual(Markdown.ToHtml(markdown, pipeline), Markdown.ToHtml(normalized, pipeline));
        Assert.AreEqual(normalized, Markdown.Normalize(normalized, pipeline: pipeline));
    }

    [Test]
    public void PipeTableWithoutWidthInferenceUsesStandardSeparators()
    {
        AssertNormalizeNoTrim("| A | B |\n| --- | --------- |\n| x | y |",
            "| A | B |\n| --- | --- |\n| x | y |");
        AssertNormalizeNoTrim("| A | B |\n| --- | |\n| x | y |",
            "| A | B |\n| --- | --- |\n| x | y |");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EmptyMiddleSeparatorPreservesInferredWidths(bool headerOnly)
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions
        {
            InferColumnWidthsFromSeparator = true
        }).Build();
        var markdown = "| A | B | C |\n| --- |  | --- |" + (headerOnly ? "" : "\n| x | y | z |");
        var normalized = Markdown.Normalize(markdown, pipeline: pipeline);
        Assert.AreEqual(markdown, normalized);
        var table = (Table)Markdown.Parse(normalized, pipeline)[0];
        Assert.AreEqual(new[] { 50f, 0f, 50f }, table.ColumnDefinitions.Select(column => column.Width).ToArray());
        Assert.AreEqual(Markdown.ToHtml(markdown, pipeline), Markdown.ToHtml(normalized, pipeline));
        Assert.AreEqual(normalized, Markdown.Normalize(normalized, pipeline: pipeline));
    }

    [Test]
    public void ChangingInferredWidthDiscardsOriginalSeparatorCount()
    {
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new PipeTableOptions
        {
            InferColumnWidthsFromSeparator = true
        }).Build();
        var table = (Table)Markdown.Parse("| A | B |\n| --- | --------- |", pipeline)[0];
        var column = table.ColumnDefinitions[1];
        Assert.AreEqual(9, column.SeparatorDashCount);
        column.Width = column.Width;
        Assert.AreEqual(9, column.SeparatorDashCount);
        column.Width = 0;
        Assert.IsNull(column.SeparatorDashCount);
    }

    private static void AssertSyntax(string expected, MarkdownObject syntax)
    {
        var writer = new StringWriter();
        var normalizer = new NormalizeRenderer(writer);
        var document = new MarkdownDocument();
        if (syntax is Block)
        {
            document.Add(syntax as Block);
        }
        else
        {
            throw new InvalidOperationException();
        }
        normalizer.Render(document);

        var actual = writer.ToString();

        Assert.AreEqual(expected, actual);
    }

    public static void TestSpec(string inputText, string expectedOutputText, string extensions = null, string context = null)
    {
        foreach (var pipeline in TestParser.GetPipeline(extensions))
        {
            AssertNormalize(inputText, expectedOutputText, trim: false, pipeline: pipeline.Value, context: context);
        }
    }

    public static void AssertNormalizeNoTrim(string input, string expected = null, NormalizeOptions options = null)
        => AssertNormalize(input, expected, false, options);

    public static void AssertNormalize(string input, string expected = null, bool trim = true, NormalizeOptions options = null, MarkdownPipeline pipeline = null, string context = null)
    {
        expected = expected ?? input;
        input = NormText(input, trim);
        expected = NormText(expected, trim);

        pipeline = pipeline ?? new MarkdownPipelineBuilder()
            .UseAutoLinks()
            .UseJiraLinks(new Extensions.JiraLinks.JiraLinkOptions("https://jira.example.com"))
            .UseTaskLists()
            .UsePipeTables()
            .Build();

        var result = Markdown.Normalize(input, options, pipeline: pipeline);
        result = NormText(result, trim);

        TestParser.PrintAssertExpected(input, result, expected, context);
    }

    private static string NormText(string text, bool trim)
    {
        if (trim)
        {
            text = text.Trim();
        }
        return text.Replace("\r\n", "\n").Replace('\r', '\n');
    }
}
