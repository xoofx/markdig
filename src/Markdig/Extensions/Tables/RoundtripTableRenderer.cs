// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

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

        bool previousEscapeTablePipes = renderer.EscapeTablePipes;
        renderer.EscapeTablePipes = table.Parser is GfmPipeTableParser;
        try
        {
            for (int c = 0; c < row.Count; c++)
            {
                if (row[c] is not TableCell cell || cell.IsAutocompleted)
                {
                    continue;
                }

                renderer.Write(cell.TriviaBefore);
                if (cell.Count == 1 && cell[0] is ParagraphBlock paragraph)
                {
                    renderer.WriteLeafInline(paragraph);
                }
                else
                {
                    renderer.WriteChildren(cell);
                }
                renderer.Write(cell.TriviaAfter);
            }
        }
        finally
        {
            renderer.EscapeTablePipes = previousEscapeTablePipes;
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

        bool previousEscapeTablePipes = renderer.EscapeTablePipes;
        renderer.EscapeTablePipes = table.Parser is GfmPipeTableParser;
        try
        {
            for (int c = 0; c < row.Count; c++)
            {
                renderer.Write(' ');
                if (row[c] is TableCell cell)
                {
                    renderer.Render(cell);
                }
                renderer.Write(" |");
            }
        }
        finally
        {
            renderer.EscapeTablePipes = previousEscapeTablePipes;
        }

        renderer.WriteLine(row.NewLine);

        if (row.IsHeader)
        {
            renderer.Write('|');
            for (int columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                var column = columnIndex < table.ColumnDefinitions.Count ? table.ColumnDefinitions[columnIndex] : null;
                var alignment = table.ColumnDefinitions.Count > 0
                    ? table.ColumnDefinitions[Math.Min(columnIndex, table.ColumnDefinitions.Count - 1)].Alignment
                    : null;
                renderer.Write(' ');
                if (alignment == TableColumnAlign.Left || alignment == TableColumnAlign.Center)
                {
                    renderer.Write(':');
                }
                renderer.Write('-', column?.SeparatorDashCount ?? 3);
                if (alignment == TableColumnAlign.Right || alignment == TableColumnAlign.Center)
                {
                    renderer.Write(':');
                }
                renderer.Write(" |");
            }
            renderer.WriteLine(row.NewLine);
        }
    }
}
