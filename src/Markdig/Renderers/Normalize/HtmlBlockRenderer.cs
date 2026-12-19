// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// Represents the HtmlBlockRenderer type.
/// </summary>
public class HtmlBlockRenderer : NormalizeObjectRenderer<HtmlBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, HtmlBlock obj)
    {
        renderer.WriteLeafRawLines(obj, false, false);
        // A blank line ends the HTML block: without it, the next block would be read as a part of it.
        // Directly in a tight list item, the block already ended on its own and a blank line would make the list loose.
        renderer.FinishBlock(!(renderer.CompactParagraph && obj.Parent is ListItemBlock));
    }
}
