// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Roundtrip;

/// <summary>
/// A Roundtrip renderer for a <see cref="QuoteBlock"/>.
/// </summary>
public class QuoteBlockRenderer : RoundtripObjectRenderer<QuoteBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(RoundtripRenderer renderer, QuoteBlock quoteBlock)
    {
        renderer.RenderLinesBefore(quoteBlock);
        renderer.Write(quoteBlock.TriviaBefore);

        var indents = new string[quoteBlock.QuoteLines.Count];
        for (int i = 0; i < quoteBlock.QuoteLines.Count; i++)
        {
            var quoteLine = quoteBlock.QuoteLines[i];
            var wsb = quoteLine.TriviaBefore.ToString();
            var quoteChar = quoteLine.QuoteChar ? ">" : "";
            var spaceAfterQuoteChar = quoteLine.HasSpaceAfterQuoteChar ? " " : "";
            var wsa = quoteLine.TriviaAfter.ToString();
            indents[i] = (wsb + quoteChar + spaceAfterQuoteChar + wsa);
        }
        int emptyQuoteLines = 0;
        if (quoteBlock.Count == 0)
        {
            // since this QuoteBlock instance has no children, indents will not be rendered. We
            // work around this by adding empty LineBreakInlines to a ParagraphBlock.
            // Wanted: a more elegant/better solution (although this is not *that* bad).
            foreach (var quoteLine in quoteBlock.QuoteLines)
            {
                // A quote without children cannot have lazy lines: a line without a quote char
                // is the line that closed the quote and is rendered by the block that follows
                if (!quoteLine.QuoteChar)
                {
                    continue;
                }

                emptyQuoteLines++;
                var emptyLeafBlock = new ParagraphBlock
                {
                    NewLine = quoteLine.NewLine
                };
                var newLine = new LineBreakInline
                {
                    NewLine = quoteLine.NewLine
                };
                var container = new ContainerInline();
                container.AppendChild(newLine);
                emptyLeafBlock.Inline = container;
                quoteBlock.Add(emptyLeafBlock);
            }
        }

        renderer.PushIndent(indents);
        renderer.WriteChildren(quoteBlock);
        renderer.PopIndent();

        if (emptyQuoteLines == 0)
        {
            renderer.RenderLinesAfter(quoteBlock);
        }
        else if (quoteBlock.LinesAfter is not null)
        {
            // The first lines after are the empty quote lines rendered above
            for (int i = emptyQuoteLines; i < quoteBlock.LinesAfter.Count; i++)
            {
                var line = quoteBlock.LinesAfter[i];
                renderer.Write(line);
                renderer.WriteLine(line.NewLine);
            }
        }
    }
}
