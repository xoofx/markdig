// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using System.IO;
using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;

namespace Markdig.Extensions.Tables;

/// <summary>
/// A Roundtrip renderer for a <see cref="Table"/> preserving source trivia.
/// </summary>
/// <seealso cref="RoundtripObjectRenderer{Table}" />
public class RoundtripTableRenderer : RoundtripObjectRenderer<Table>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(RoundtripRenderer renderer, Table table)
    {
        renderer.RenderLinesBefore(table);
        renderer.Write(table.TriviaBefore);

        bool hasTrivia = table.DelimiterRow.Text is not null && !table.DelimiterRow.IsEmpty;
        for (int r = 0; r < table.Count; r++)
        {
            if (table[r] is not TableRow row)
            {
                continue;
            }

            if (hasTrivia)
            {
                WriteRowWithTrivia(renderer, table, row);
            }
            else
            {
                WriteRowFallback(renderer, table, row);
            }
        }

        renderer.RenderLinesAfter(table);
    }

    private static void WriteRowWithTrivia(RoundtripRenderer renderer, Table table, TableRow row)
    {
        renderer.Write(row.TriviaBefore);

        bool escapeTablePipes = table.Parser is GfmPipeTableParser;
        for (int c = 0; c < row.Count; c++)
        {
            if (row[c] is not TableCell cell || cell.IsAutocompleted)
            {
                continue;
            }

            renderer.Write(cell.TriviaBefore);
            WriteCellContent(renderer, cell, escapeTablePipes, renderWholeCell: false);
            renderer.Write(cell.TriviaAfter);
        }

        renderer.Write(row.TriviaAfter);
        renderer.WriteLine(row.NewLine);

        if (row.IsHeader)
        {
            renderer.Write(table.DelimiterRowTriviaBefore);
            var delimiter = table.DelimiterRow;
            renderer.Write(ref delimiter);
            renderer.WriteLine(delimiter.NewLine);
        }
    }

    private static void WriteRowFallback(RoundtripRenderer renderer, Table table, TableRow row)
    {
        renderer.Write('|');

        bool escapeTablePipes = table.Parser is GfmPipeTableParser;
        for (int c = 0; c < row.Count; c++)
        {
            renderer.Write(' ');
            if (row[c] is TableCell cell)
            {
                WriteCellContent(renderer, cell, escapeTablePipes, renderWholeCell: true);
            }
            renderer.Write(" |");
        }

        renderer.WriteLine(row.NewLine);

        if (row.IsHeader)
        {
            renderer.Write('|');
            for (int columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                var column = columnIndex < table.ColumnDefinitions.Count ? table.ColumnDefinitions[columnIndex] : null;
                var alignment = table.ColumnDefinitions.Count > 0
                    ? column?.Alignment ?? table.ColumnDefinitions[0].Alignment
                    : TableColumnAlign.Left;

                renderer.Write(alignment switch
                {
                    TableColumnAlign.Center => " :---: |",
                    TableColumnAlign.Right => " ---: |",
                    TableColumnAlign.Left => " :--- |",
                    _ => " --- |",
                });
            }
            renderer.WriteLine(row.NewLine);
        }
    }

    private static void WriteCellContent(RoundtripRenderer renderer, TableCell cell, bool escapeTablePipes, bool renderWholeCell)
    {
        if (!escapeTablePipes)
        {
            RenderCell(renderer, cell, renderWholeCell);
            return;
        }

        var writer = renderer.Writer;
        using var cellWriter = new StringWriter(writer.FormatProvider);
        renderer.Writer = cellWriter;
        try
        {
            RenderCell(renderer, cell, renderWholeCell);
        }
        finally
        {
            renderer.Writer = writer;
        }

        string rendered = cellWriter.ToString();
        if (rendered.IndexOf('|') >= 0)
        {
            rendered = rendered.Replace("|", "\\|");
        }
        writer.Write(rendered);
    }

    private static void RenderCell(RoundtripRenderer renderer, TableCell cell, bool renderWholeCell)
    {
        if (renderWholeCell)
        {
            renderer.Render(cell);
        }
        else if (cell.Count == 1 && cell[0] is ParagraphBlock paragraph)
        {
            renderer.WriteLeafInline(paragraph);
        }
        else
        {
            renderer.WriteChildren(cell);
        }
    }
}
