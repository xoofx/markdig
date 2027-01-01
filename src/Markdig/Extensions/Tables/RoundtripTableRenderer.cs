// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using System.IO;
using System.Text;

using Markdig.Renderers.Roundtrip;
using Markdig.Syntax;

namespace Markdig.Extensions.Tables;

internal sealed class RoundtripTableRenderer : RoundtripObjectRenderer<Table>
{
    protected override void Write(RoundtripRenderer renderer, Table table)
    {
        if (table.Parser is not GfmPipeTableParser || table.DelimiterRow.IsEmpty)
        {
            // Preserve the usual traversal for grid tables and tables without tracked trivia.
            renderer.WriteChildren(table);
            return;
        }

        renderer.RenderLinesBefore(table);
        var writer = renderer.Writer;
        var pipes = new PipeWriter(writer);
        renderer.Writer = pipes;
        try
        {
            foreach (TableRow row in table)
            {
                renderer.Write(row.TriviaBefore);
                int count = row.Count;
                // Suppress only the unedited end of a padded row. Earlier empty cells keep their column.
                while (count > 0 && row[count - 1] is TableCell { IsAutocompleted: true, Count: 1 } cell &&
                       cell[0] is ParagraphBlock { Inline.FirstChild: null })
                {
                    count--;
                }

                for (int i = 0; i < count; i++)
                {
                    var current = (TableCell)row[i];
                    if (current.IsAutocompleted)
                    {
                        renderer.Write(" | ");
                    }
                    else
                    {
                        renderer.Write(current.TriviaBefore);
                    }

                    pipes.Escape = true;
                    if (current.Count == 1 && current[0] is ParagraphBlock paragraph)
                    {
                        // ParagraphRenderer would restart the enclosing list or quote indent mid-row.
                        renderer.WriteLeafInline(paragraph);
                    }
                    else
                    {
                        renderer.WriteChildren(current);
                    }
                    pipes.Escape = false;
                }

                renderer.Write(row.TriviaAfter);
                renderer.WriteLine(row.NewLine);
                if (row.IsHeader)
                {
                    renderer.Write(table.DelimiterRowTriviaBefore);
                    renderer.Write(table.DelimiterRow);
                    renderer.WriteLine(table.DelimiterRow.NewLine);
                }
            }
        }
        finally
        {
            renderer.Writer = writer;
        }
        renderer.RenderLinesAfter(table);
    }

    // GFM removes one backslash before each pipe before parsing *any* inline. Restore it
    // while streaming the cell, without allocating a writer and a string per cell.
    private sealed class PipeWriter(TextWriter output) : TextWriter(output.FormatProvider)
    {
        public bool Escape { get; set; }
        public override Encoding Encoding => output.Encoding;

        public override void Write(char value)
        {
            if (Escape && value == '|') output.Write('\\');
            output.Write(value);
        }

        public override void Write(string? value) => output.Write(Escape ? value?.Replace("|", "\\|") : value);

        public override void Write(char[] buffer, int index, int count)
        {
            if (Escape)
            {
                base.Write(buffer, index, count);
            }
            else
            {
                output.Write(buffer, index, count);
            }
        }

#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_1_OR_GREATER
        public override void Write(ReadOnlySpan<char> buffer)
        {
            if (Escape)
            {
                int index;
                while ((index = buffer.IndexOf('|')) >= 0)
                {
                    output.Write(buffer.Slice(0, index));
                    output.Write("\\|");
                    buffer = buffer.Slice(index + 1);
                }
            }
            output.Write(buffer);
        }
#endif
    }
}
