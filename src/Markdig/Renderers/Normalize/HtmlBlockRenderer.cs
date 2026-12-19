// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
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
        var lines = obj.Lines;
        for (int i = 0; i < lines.Count; i++)
        {
            ref var line = ref lines.Lines[i];
            var slice = line.Slice;
            if (i > 0)
            {
                renderer.WriteLine();
            }
            else
            {
                // A tab is as wide as its column makes it. Written at another column, a tab before the tag
                // could indent it by four columns and make it code: write the same indent with spaces.
                var afterIndent = slice;
                int column = line.Column;
                bool hasTab = false;
                for (var c = afterIndent.CurrentChar; c is ' ' or '\t'; c = afterIndent.NextChar())
                {
                    hasTab |= c == '\t';
                    column = c == '\t' ? CharHelper.AddTab(column) : column + 1;
                }

                if (obj.Parent is ListItemBlock { Count: > 0 } listItem && ReferenceEquals(listItem[0], obj))
                {
                    // Written right after the marker of its list item, the indent would move the content of the item.
                    slice = afterIndent;
                }
                else if (hasTab)
                {
                    renderer.Write(' ', column - line.Column);
                    slice = afterIndent;
                }
            }

            renderer.Write(ref slice);
        }

        // A blank line ends the HTML block: without it, the next block would be read as a part of it.
        // Directly in a tight list item, the block already ended on its own and a blank line would make the list loose.
        renderer.FinishBlock(!(renderer.CompactParagraph && obj.Parent is ListItemBlock));
    }
}
