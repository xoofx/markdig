// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;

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

        renderer.PushIndent(indents);
        if (quoteBlock.Count == 0)
        {
            // With no children to write the lines, each line break emits its own indent.
            foreach (var line in quoteBlock.QuoteLines)
            {
                renderer.WriteLine(line.NewLine);
            }
        }
        else
        {
            renderer.WriteChildren(quoteBlock);
        }
        renderer.PopIndent();
        renderer.RenderLinesAfter(quoteBlock);
    }
}
