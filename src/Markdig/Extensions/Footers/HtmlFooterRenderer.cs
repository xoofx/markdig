// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Renderers;
using Markdig.Renderers.Html;

namespace Markdig.Extensions.Footers;

/// <summary>
/// A HTML renderer for a <see cref="FooterBlock"/>.
/// </summary>
/// <seealso cref="HtmlObjectRenderer{FooterBlock}" />
public class HtmlFooterBlockRenderer : HtmlObjectRenderer<FooterBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(HtmlRenderer renderer, FooterBlock footer)
    {
        renderer.EnsureLine();
        if (renderer.EnableHtmlForBlock)
        {
            renderer.Write("<footer").WriteAttributes(footer).Write(">");
        }
        var implicitParagraph = renderer.ImplicitParagraph;
        // Without HTML, the paragraphs of the footer are written on their own lines
        renderer.ImplicitParagraph = renderer.EnableHtmlForBlock;
        renderer.WriteChildren(footer);
        renderer.ImplicitParagraph = implicitParagraph;
        if (renderer.EnableHtmlForBlock)
        {
            renderer.WriteLine("</footer>");
        }
        else
        {
            renderer.EnsureLine();
        }
    }
}
