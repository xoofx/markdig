using System.Text;

using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

[TestFixture]
public sealed class TestInlineProcessor
{
    [Test]
    public void TestLastContainerSearchKeepsSyntaxTreeOfRandomDocuments()
    {
        string[] tokens =
        [
            "*", "**", "*", "**", "_", "~", "^", "==", "|", "|", " | ", "\n", "\n", "\n|---|---|\n", "\n\n", "[", "]", "](u)",
            "![", "`", "`c`", "\\", "\\*", "&amp;", "<br>", "http://a.com", "{.c}", "$m$", "word", "the", "a", " ", " ", "@", "@",
        ];
        var random = new Random(988);

        for (int i = 0; i < 2000; i++)
        {
            var markdown = new StringBuilder(i % 2 == 0 ? "a | b\n--|--\n" : "");
            for (int count = random.Next(1, 60); count > 0; count--)
            {
                markdown.Append(tokens[random.Next(tokens.Length)]);
            }

            AssertSameSyntaxTreeAsFromRoot<ClosingInlineParser>(markdown.ToString());
        }
    }

    // The parser of '@' closes the last open delimiter, so the next inlines are not added to it
    [TestCase("*a **b @c")]
    [TestCase("*a **b @@c *d @e")]
    [TestCase("a | b\n--|--\n**c** | *d @e\nf | **g** @")]
    public void TestLastContainerSearchAfterParserClosesContainer(string markdown)
    {
        AssertSameSyntaxTreeAsFromRoot<ClosingInlineParser>(markdown);
    }

    // The parser of '@' adds an open container that closes itself when it gets its first child
    [TestCase("@a`b`c")]
    [TestCase("*a @b **c `d` e")]
    public void TestLastContainerSearchAfterContainerClosesItself(string markdown)
    {
        AssertSameSyntaxTreeAsFromRoot<SelfClosingContainerInlineParser>(markdown);
    }

    // The parser of '@' sets a PostMatch that closes the last open delimiter and then removes itself
    [TestCase("*a @`b`c d*")]
    [TestCase("*a **b @c `d` *e")]
    public void TestLastContainerSearchAfterPostMatchRemovesItself(string markdown)
    {
        AssertSameSyntaxTreeAsFromRoot<PostMatchInlineParser>(markdown);
    }

    [TestCase("@ *a&b")]
    [TestCase("@ *a&amp;b")]
    public void TestLastContainerSearchAfterOpeningParserIsReplaced(string markdown)
    {
        AssertSameSyntaxTreeAsFromRoot<ReplacingInlineParser>(markdown);
    }

    [Test]
    public void TestManyPipeTableRowsWithEmphasis()
    {
        const int count = 3000;
        var markdown = "| a | b |\n|---|---|\n" + string.Concat(Enumerable.Range(0, count).Select(i => $"| **r{i}** | text |\n"));

        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder().UsePipeTables().Build());

        Assert.That(document.Descendants<TableRow>().Count(), Is.EqualTo(count + 1));
        Assert.That(document.Descendants<EmphasisInline>().Select(emphasis => emphasis.FirstChild!.ToString()),
            Is.EqualTo(Enumerable.Range(0, count).Select(i => $"r{i}")));
    }

    private static void AssertSameSyntaxTreeAsFromRoot<TParser>(string markdown) where TParser : InlineParser, new()
    {
        // A global parser may change any container, so every search starts from the root
        Assert.That(Dump(markdown, new TParser()), Is.EqualTo(Dump(markdown, new TParser(), new GlobalInlineParser())), markdown);
    }

    private static string Dump(string markdown, params InlineParser[] parsers)
    {
        var builder = new MarkdownPipelineBuilder().UsePreciseSourceLocation().UseAdvancedExtensions();
        builder.InlineParsers.AddRange(parsers);

        var writer = new StringWriter();
        foreach (var node in Markdown.Parse(markdown, builder.Build()).Descendants())
        {
            writer.WriteLine($"{node.GetType().Name} ({node.Line},{node.Column}) {node.Span}");
            if (node is LeafBlock { Inline: { } inline })
            {
                inline.DumpTo(writer);
            }
        }
        return writer.ToString();
    }

    private sealed class ClosingInlineParser : InlineParser
    {
        public ClosingInlineParser()
        {
            OpeningCharacters = ['@'];
        }

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            if (processor.Inline?.FirstParentOfType<DelimiterInline>() is { } delimiter)
            {
                delimiter.IsClosed = true;
            }
            return false;
        }
    }

    private sealed class SelfClosingContainerInlineParser : InlineParser
    {
        public SelfClosingContainerInlineParser()
        {
            OpeningCharacters = ['@'];
        }

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            slice.SkipChar();
            processor.Inline = new SelfClosingContainerInline { IsClosed = false };
            return true;
        }
    }

    private sealed class SelfClosingContainerInline : ContainerInline
    {
        public override ContainerInline AppendChild(Inline child)
        {
            base.AppendChild(child);
            IsClosed = true;
            return this;
        }
    }

    private sealed class PostMatchInlineParser : InlineParser
    {
        public PostMatchInlineParser()
        {
            OpeningCharacters = ['@'];
        }

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            var delimiter = processor.Inline?.FirstParentOfType<DelimiterInline>();
            processor.LiteralInlineParser.PostMatch = (InlineProcessor processor, ref StringSlice slice) =>
            {
                if (delimiter is not null)
                {
                    delimiter.IsClosed = true;
                }
                processor.LiteralInlineParser.PostMatch = null;
            };

            slice.SkipChar();
            processor.Inline = new LiteralInline("@");
            return true;
        }
    }

    private sealed class ReplacingInlineParser : InlineParser
    {
        public ReplacingInlineParser()
        {
            OpeningCharacters = ['@'];
        }

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            processor.Parsers.GetParsersForOpeningCharacter('&')![0] = new ReplacingEntityParser();
            return false;
        }
    }

    private sealed class ReplacingEntityParser : Parsers.Inlines.HtmlEntityParser
    {
        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            // The old container is gone even if the entity match fails and a literal is emitted.
            processor.Inline?.FirstParentOfType<DelimiterInline>()?.Remove();
            processor.Inline = null;
            return base.Match(processor, ref slice);
        }
    }

    private sealed class GlobalInlineParser : InlineParser
    {
        public override bool Match(InlineProcessor processor, ref StringSlice slice) => false;
    }
}
