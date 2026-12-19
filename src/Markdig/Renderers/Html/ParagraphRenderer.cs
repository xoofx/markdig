// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;

namespace Markdig.Renderers.Html;

/// <summary>
/// A HTML renderer for a <see cref="ParagraphBlock"/>.
/// </summary>
/// <seealso cref="HtmlObjectRenderer{ParagraphBlock}" />
public class ParagraphRenderer : HtmlObjectRenderer<ParagraphBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(HtmlRenderer renderer, ParagraphBlock obj)
    {
        if (!renderer.ImplicitParagraph && renderer.EnableHtmlForBlock)
        {
            if (!renderer.IsFirstInContainer && !FollowsOnlyDefinitions(renderer, obj))
            {
                renderer.EnsureLine();
            }

            renderer.Write("<p");
            renderer.WriteAttributes(obj);
            renderer.WriteRaw('>');
        }
        renderer.WriteLeafInline(obj);
        if (!renderer.ImplicitParagraph)
        {
            if (renderer.EnableHtmlForBlock)
            {
                renderer.WriteLine("</p>");
            }

            renderer.EnsureLine();
        }
    }

    // Link reference definitions write nothing: a paragraph that only follows definitions is the first block written.
    private static bool FollowsOnlyDefinitions(HtmlRenderer renderer, ParagraphBlock paragraph)
    {
        int index = renderer.GetSiblingIndex(paragraph);
        if (index <= 0)
        {
            return false;
        }

        var parent = paragraph.Parent!;
        while (index > 0 && parent[index - 1] is LinkReferenceDefinition)
        {
            index--;
        }
        return index == 0;
    }
}
