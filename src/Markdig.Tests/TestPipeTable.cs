using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Tests;

[TestFixture]
public sealed class TestPipeTable
{
    [TestCase("| S | T |\r\n|---|---| \r\n| G | H |")]
    [TestCase("| S | T |\r\n|---|---|\t\r\n| G | H |")]
    [TestCase("| S | T |\r\n|---|---|\f\r\n| G | H |")]
    [TestCase("| S | \r\n|---|\r\n| G |\r\n\r\n| D | D |\r\n| ---| ---| \r\n| V | V |", 2)]
    [TestCase("a\r| S | T |\r|---|---|")]
    [TestCase("a\n| S | T |\r|---|---|")]
    [TestCase("a\r\n| S | T |\r|---|---|")]
    public void TestTableBug(string markdown, int tableCount = 1)
    {
        MarkdownDocument document =
            Markdown.Parse(markdown, new MarkdownPipelineBuilder().UseAdvancedExtensions().Build());

        Table[] tables = document.Descendants().OfType<Table>().ToArray();

        Assert.AreEqual(tableCount, tables.Length);
    }

    [TestCase("A | B\r\n---|---", new[] {50.0f, 50.0f})]
    [TestCase("A | B\r\n-|---", new[] {25.0f, 75.0f})]
    [TestCase("A | B\r\n-|---\r\nA | B\r\n---|---", new[] {25.0f, 75.0f})]
    [TestCase("A | B\r\n---|---|---", new[] {33.33f, 33.33f, 33.33f})]
    [TestCase("A | B\r\n---|---|---|", new[] {33.33f, 33.33f, 33.33f})]
    [TestCase("| A | B | C |\r\n| |---|---|", new[] {0.0f, 50.0f, 50.0f})]
    [TestCase("| A | B | C |\r\n||---|---|", new[] {0.0f, 50.0f, 50.0f})]
    [TestCase("| A | B | C |\r\n|---|\t|---|", new[] {50.0f, 0.0f, 50.0f})]
    [TestCase("| A | B | C |\r\n|---||---|", new[] {50.0f, 0.0f, 50.0f})]
    [TestCase("| A | B | C |\r\n|---|---| |", new[] {50.0f, 50.0f, 0.0f})]
    [TestCase("| A | B | C |\r\n|---|---||", new[] {50.0f, 50.0f, 0.0f})]
    [TestCase("A | B | C\r\n---||------\r\n1 | 2 | 3", new[] {33.33f, 0.0f, 66.67f})]
    [TestCase("| A | B | C |\r\n||---||\r\n| 1 | 2 | 3 |", new[] {0.0f, 100.0f, 0.0f})]
    public void TestColumnWidthByHeaderLines(string markdown, float[] expectedWidth)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables(new PipeTableOptions() {InferColumnWidthsFromSeparator = true})
            .Build();
        var document = Markdown.Parse(markdown, pipeline);
        var table = document.Descendants().OfType<Table>().FirstOrDefault();
        Assert.IsNotNull(table);
        var actualWidths = table.ColumnDefinitions.Select(x => x.Width).ToList();
        Assert.AreEqual(actualWidths.Count, expectedWidth.Length);
        for (int i = 0; i < expectedWidth.Length; i++)
        {
            Assert.AreEqual(actualWidths[i], expectedWidth[i], 0.01);
        }
    }

    [Test]
    public void InvalidSeparatorRemainsParagraph(
        [Values("|||", "| | | |", "|\t|\t|\t|", "| : | : | : |", "|---|text||", "|---|:||")] string separator,
        [Values(false, true)] bool inferColumnWidths,
        [Values(false, true)] bool headerOnly)
    {
        var markdown = "| A | B | C |\n" + separator;
        if (!headerOnly)
        {
            markdown += "\n| 1 | 2 | 3 |";
        }

        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables(new PipeTableOptions { InferColumnWidthsFromSeparator = inferColumnWidths })
            .Build();

        Assert.That(Markdown.ToHtml(markdown, pipeline), Is.EqualTo("<p>" + markdown + "</p>\n"));
    }

    [Test]
    public void TestColumnWidthIsNotSetWithoutConfigurationFlag()
    {
        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables(new PipeTableOptions() {InferColumnWidthsFromSeparator = false})
            .Build();
        var document = Markdown.Parse("| A | B | C |\r\n|---|---|---|", pipeline);
        var table = document.Descendants().OfType<Table>().FirstOrDefault();
        Assert.IsNotNull(table);
        foreach (var column in table.ColumnDefinitions)
        {
            Assert.AreEqual(0, column.Width);
        }
    }

    [Test]
    public void TableWithUnbalancedCodeSpanParsesWithoutDepthLimitError()
    {
        const string markdown = """
| Count | A | B | C | D | E |
|-------|---|---|---|---|---|
|     0 | B | C | D | E | F |
|     1 | B | `C | D | E | F |
|     2 | B | `C | D | E | F |
|     3 | B | C | D | E | F |
|     4 | B | C | D | E | F |
|     5 | B | C | D | E | F |
|     6 | B | C | D | E | F |
|     7 | B | C | D | E | F |
|     8 | B | C | D | E | F |
|     9 | B | C | D | E | F |
|    10 | B | C | D | E | F |
|    11 | B | C | D | E | F |
|    12 | B | C | D | E | F |
|    13 | B | C | D | E | F |
|    14 | B | C | D | E | F |
|    15 | B | C | D | E | F |
|    16 | B | C | D | E | F |
|    17 | B | C | D | E | F |
|    18 | B | C | D | E | F |
|    19 | B | C | D | E | F |
""";

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        MarkdownDocument document = null!;
        Assert.DoesNotThrow(() => document = Markdown.Parse(markdown, pipeline));

        var tables = document.Descendants().OfType<Table>().ToArray();
        Assert.That(tables, Has.Length.EqualTo(1));

        string html = string.Empty;
        Assert.DoesNotThrow(() => html = Markdown.ToHtml(markdown, pipeline));
        Assert.That(html, Does.Contain("<table"));
        Assert.That(html, Does.Contain("<td>`C</td>"));
    }

    [Test]
    public void CodeInlineWithPipeDelimitersRemainsCodeInline()
    {
        const string markdown = "`|| hidden text ||`";

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var document = Markdown.Parse(markdown, pipeline);

        var codeInline = document.Descendants().OfType<CodeInline>().SingleOrDefault();
        Assert.IsNotNull(codeInline);
        Assert.That(codeInline!.Content, Is.EqualTo("|| hidden text ||"));
        Assert.That(document.ToHtml(), Is.EqualTo("<p><code>|| hidden text ||</code></p>\n"));
    }

    [Test]
    public void MultiLineCodeInlineWithPipeDelimitersRendersAsCode()
    {
        string markdown =
            """
            `
            || hidden text ||
            `
            """.ReplaceLineEndings("\n");

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var html = Markdown.ToHtml(markdown, pipeline);

        Assert.That(html, Is.EqualTo("<p><code>|| hidden text ||</code></p>\n"));
    }

    [Test]
    public void TableCellWithCodeInlineRendersCorrectly()
    {
        const string markdown =
            """
            | Count | A | B | C | D | E |
            |-------|---|---|---|---|---|
            |     0 | B | C | D | E | F |
            |     1 | B | `Code block` | D | E | F |
            |     2 | B | C | D | E | F |
            """;

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var html = Markdown.ToHtml(markdown, pipeline);

        Assert.That(html, Does.Contain("<td><code>Code block</code></td>"));
    }

    [Test]
    public void BoldTableCellWithUnmatchedSubscriptDelimiterDoesNotAddCells()
    {
        const string markdown =
            """
            | Component | Per query | Per 1,000 queries |
            |-----------|-----------|-------------------|
            | Embedding | ~$0.00001 | ~$0.01 |
            | LLM | ~$0.0015 | ~$1.50 |
            | **Total** | **~$0.0015** | **~$1.50** |
            """;

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var document = Markdown.Parse(markdown, pipeline);
        var table = document.Descendants().OfType<Table>().Single();
        var rows = table.OfType<TableRow>().ToArray();

        Assert.That(rows, Has.Length.EqualTo(4));
        Assert.That(rows, Has.All.Count.EqualTo(3));

        var html = Markdown.ToHtml(markdown, pipeline);

        Assert.That(html, Does.Contain("<td><strong>~$0.0015</strong></td>"));
        Assert.That(html, Does.Contain("<td><strong>~$1.50</strong></td>"));
    }

    [Test]
    public void EmphasisDelimiterAcrossCellsKeepsInlineOrderAndLinks()
    {
        // The `|` delimiters sit inside unresolved emphasis containers, followed by several inlines
        // that are moved out of the container when the cells are split.
        const string markdown = "| *a `b` c | d **e `f` g | h* i |\n|---|---|---|";

        var pipeline = new MarkdownPipelineBuilder().UsePipeTables().UsePreciseSourceLocation().Build();
        var document = Markdown.Parse(markdown, pipeline);
        var table = document.Descendants().OfType<Table>().Single();
        var cells = table.OfType<TableRow>().Single().OfType<TableCell>().ToArray();

        Assert.That(cells, Has.Length.EqualTo(3));
        foreach (var cell in cells)
        {
            AssertLinks(cell, ((ParagraphBlock)cell[0]).Inline!);
        }

        static void AssertLinks(TableCell cell, ContainerInline parent)
        {
            for (var child = parent.FirstChild; child is not null; child = child.NextSibling)
            {
                Assert.That(child.Parent, Is.SameAs(parent));
                Assert.That(child.PreviousSibling?.NextSibling ?? parent.FirstChild, Is.SameAs(child));
                Assert.That(child.NextSibling?.PreviousSibling ?? parent.LastChild, Is.SameAs(child));
                Assert.That(child.Span.Start, Is.GreaterThanOrEqualTo(cell.Span.Start));
                Assert.That(child.Span.End, Is.LessThanOrEqualTo(cell.Span.End));
                if (child is ContainerInline container)
                {
                    AssertLinks(cell, container);
                }
            }
        }

        Assert.That(Markdown.ToHtml(markdown, pipeline), Is.EqualTo(
            "<table>\n<thead>\n<tr>\n<th>*a <code>b</code> c</th>\n<th>d **e <code>f</code> g</th>\n<th>h* i</th>\n</tr>\n</thead>\n</table>\n"));
    }

    [Test]
    public void CodeInlineWithIndentedContentPreservesWhitespace()
    {
        const string markdown = "`\n   foo\n`";

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var document = Markdown.Parse(markdown, pipeline);
        var codeInline = document.Descendants().OfType<CodeInline>().Single();

        Assert.That(codeInline.Content, Is.EqualTo("foo"));
        Assert.That(Markdown.ToHtml(markdown, pipeline), Is.EqualTo("<p><code>foo</code></p>\n"));
    }

    [Test]
    public void TableWithIndentedPipeAfterCodeInlineParsesCorrectly()
    {
        var markdown =
            """
            `
            	|| hidden text ||
            `

              | Count | Value |
              |-------|-------|
              | 0     | B |

            """.ReplaceLineEndings("\n");

        var pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        var html = Markdown.ToHtml(markdown, pipeline);

        Assert.That(html, Does.Contain("<p><code>|| hidden text ||</code></p>"));
        Assert.That(html, Does.Contain("<table"));
        Assert.That(html, Does.Contain("<td>B</td>"));
    }

    // https://github.com/xoofx/markdig/issues/977
    [TestCase("| Type | `float` | `double` |\n|---|---|---|\n| **Alias** | `single` | `double` |\n|")]
    [TestCase("| Type | `float` | `double` |\n|---|---|---|\n| **Alias** | `single` | `double` |\n|\n")]
    [TestCase("| Type | `float` | `double` |\r\n|---|---|---|\r\n| **Alias** | `single` | `double` |\r\n|")]
    [TestCase("| Type | `float` |\n|---|---|\n| *Alias* | `single` |\n|")]
    [TestCase("| a | b |\n|---|---|\n| **x** | y |\n| ")]
    [TestCase("| a | b |\n|---|---|\n| x | **y** |\n|")]
    public void TableWithEmphasisAndTrailingLonePipeHasNoLeadingParagraph(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables()
            .Build();

        var document = Markdown.Parse(markdown, pipeline);

        Assert.That(document, Has.Count.EqualTo(1));
        Assert.That(document[0], Is.InstanceOf<Table>());
        Assert.That(Markdown.ToHtml(markdown, pipeline), Does.Not.Contain("<p>"));
    }

    [Test]
    public void TableWithEmphasisAndTrailingLonePipeKeepsLeadingParagraph()
    {
        const string markdown = "Some text\n| a | b |\n|---|---|\n| **x** | y |\n|";

        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables()
            .Build();

        var document = Markdown.Parse(markdown, pipeline);

        Assert.That(document, Has.Count.EqualTo(2));
        var paragraph = document[0] as ParagraphBlock;
        Assert.That(paragraph, Is.Not.Null);
        Assert.That(paragraph!.Inline!.FirstChild, Is.InstanceOf<LiteralInline>());
        Assert.That(((LiteralInline)paragraph.Inline.FirstChild!).Content.ToString(), Is.EqualTo("Some text"));
        Assert.That(document[1], Is.InstanceOf<Table>());
    }

    // https://github.com/xoofx/markdig/issues/1039
    [TestCase(false)]
    [TestCase(true)]
    public void PaddingShortRowsIsBoundedOverTheWholeDocument(bool useHeaderForColumnCount)
    {
        var pipeline = new MarkdownPipelineBuilder()
            .UsePipeTables(new PipeTableOptions
            {
                UseHeaderForColumnCount = useHeaderForColumnCount
            })
            .Build();

        // Ordinary short rows are still padded to the table width.
        var small = Markdown.Parse("| a | b | c |\n|---|---|---|\n| x |", pipeline);
        var smallCounts = small.Descendants<TableRow>().Select(row => row.Count);
        Assert.That(smallCounts, Is.EquivalentTo(new[] { 3, 3 }));

        // Each table needs 513 * 512 padded cells; together they pass the
        // 524,288 limit, so the last rows keep only their real cell.
        var table = string.Concat(Enumerable.Repeat("a|", 513)) + "\n"
            + string.Concat(Enumerable.Repeat("-|", 513)) + "\n"
            + string.Concat(Enumerable.Repeat("a|\n", 513));
        var document = Markdown.Parse(table + "\n" + table, pipeline);

        var rows = document.Descendants<TableRow>().ToArray();
        Assert.That(rows, Has.Length.EqualTo(2 * 514));
        Assert.That(rows.Sum(row => row.Count),
            Is.LessThanOrEqualTo(2 * 1026 + 524288));
        Assert.That(rows[^1].Count, Is.EqualTo(1));
    }
}
