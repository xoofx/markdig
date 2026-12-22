// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Normalize.Inlines;

/// <summary>
/// A Normalize renderer for a <see cref="LinkInline"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{LinkInline}" />
public class LinkInlineRenderer : NormalizeObjectRenderer<LinkInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, LinkInline link)
    {
        if (link.IsAutoLink && !renderer.Options.ExpandAutoLinks)
        {
            renderer.Write(link.Url);
            return;
        }

        if (link.IsImage)
        {
            renderer.Write('!');
        }
        renderer.Write('[');
        renderer.WriteChildren(link);
        renderer.Write(']');

        if (link.Label != null)
        {
            // The text of a collapsed or shortcut link is its label, so it must be a single literal equal to the label
            if (link.FirstChild is LiteralInline literal && literal.NextSibling is null &&
                literal.Content.Length == link.Label.Length && literal.Content.Match(link.Label))
            {
                // collapsed reference and shortcut links
                if (!link.IsShortcut)
                {
                    renderer.Write("[]");
                }
            }
            else
            {
                // full link
                var label = NormalizeLinkFormatter.FormatLabel(link.Label)!;
                renderer.Write('[').Write(renderer.EscapeTablePipes ? label.Replace("|", "\\|") : label).Write(']');
            }
        }
        else if (link.Url is { } url)
        {
            // An empty destination followed by a title needs angle brackets, otherwise the title is parsed as the destination
            var title = link.Title;
            renderer.Write('(').Write(NormalizeLinkFormatter.FormatDestination(url, title is not null, renderer.EscapeTablePipes));

            if (title is not null)
            {
                renderer.Write(' ').Write(NormalizeLinkFormatter.FormatTitle(title, renderer.EscapeTablePipes));
            }

            renderer.Write(')');
        }
    }
}
