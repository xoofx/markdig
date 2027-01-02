// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Extensions.Tables;
using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// A Normalize renderer for a <see cref="ParagraphBlock"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{ParagraphBlock}" />
public class ParagraphRenderer : NormalizeObjectRenderer<ParagraphBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, ParagraphBlock obj)
    {
        // Only the default pipe table parser parses all cells as one paragraph.
        if (obj.Parent is not TableCell { Parent.Parent: Table { Parser: null } })
        {
            renderer.HasLiteralBacktick = false;
        }
        renderer.WriteLeafInline(obj);
        renderer.FinishBlock(!renderer.CompactParagraph);
    }
}
