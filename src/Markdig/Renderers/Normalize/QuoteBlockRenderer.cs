// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// A Normalize renderer for a <see cref="QuoteBlock"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{QuoteBlock}" />
public class QuoteBlockRenderer : NormalizeObjectRenderer<QuoteBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, QuoteBlock obj)
    {
        var quoteIndent = renderer.Options.SpaceAfterQuoteBlock ? obj.QuoteChar + " " : obj.QuoteChar.ToString();
        renderer.PushIndent(quoteIndent);
        // The paragraphs of a quote are always separated, even when the quote is in a tight list
        var compact = renderer.CompactParagraph;
        renderer.CompactParagraph = false;
        if (obj.Count == 0)
        {
            // Emit the quote prefix and any pending list marker even without children.
            renderer.Write("");
        }
        else
        {
            renderer.WriteChildren(obj);
        }
        renderer.CompactParagraph = compact;
        renderer.PopIndent();

        renderer.FinishBlock(true);
    }
}
