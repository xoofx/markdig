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
            renderer.Write(renderer.EscapeTablePipes ? link.Url?.Replace("|", "\\|") : link.Url);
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
            var label = NormalizeLinkFormatter.FormatLabel(link, link.Label)!;
            // Repeating a shortcut or collapsed label with an unmatched backtick can create a code span.
            if (((link.IsShortcut || link.IsCollapsed) && label.IndexOf('`') >= 0) ||
                (link.FirstChild is LiteralInline literal && literal.NextSibling is null &&
                 literal.Content.Length == label.Length && literal.Content.Match(label)))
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
