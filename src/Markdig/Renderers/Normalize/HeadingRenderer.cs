// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// An Normalize renderer for a <see cref="HeadingBlock"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{HeadingBlock}" />
public class HeadingRenderer : NormalizeObjectRenderer<HeadingBlock>
{
    private static readonly string[] HeadingTexts = [
        "#",
        "##",
        "###",
        "####",
        "#####",
        "######",
    ];

    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, HeadingBlock obj)
    {
        renderer.HasLiteralBacktick = false;

        // An ATX heading cannot span several lines: only a setext heading keeps the line breaks
        if (obj.Level is 1 or 2 && HasLineBreak(obj))
        {
            renderer.WriteLeafInline(obj);
            renderer.EnsureLine();
            renderer.Write(obj.Level == 1 ? "===" : "---");
            renderer.FinishBlock(renderer.Options.EmptyLineAfterHeading);
            return;
        }

        if (obj.Level is > 0 and <= 6)
        {
            renderer.Write(HeadingTexts[obj.Level - 1]);
        }
        else
        {
            renderer.Write('#', obj.Level);            
        }        

        renderer.Write(' ');
        renderer.WriteLeafInline(obj);

        // Only the last sequence is removed when parsing, so an additional one keeps the text
        if (EndsWithClosingSequence(obj))
        {
            renderer.Write(" #");
        }

        renderer.FinishBlock(renderer.Options.EmptyLineAfterHeading);
    }

    /// <summary>
    /// Checks if the end of the text would be parsed as the optional closing sequence of an ATX heading.
    /// </summary>
    private static bool EndsWithClosingSequence(HeadingBlock heading)
    {
        // The text after an unmatched delimiter like '[' is inside of it
        ContainerInline? container = heading.Inline;
        while (container?.LastChild is DelimiterInline { LastChild: not null } delimiter)
        {
            container = delimiter;
        }

        bool hasSequence = false;
        for (var inline = container?.LastChild; inline is not null; inline = inline.PreviousSibling)
        {
            if (inline is not LiteralInline literal)
            {
                return false;
            }

            var text = literal.Content.AsSpan();
            for (int i = text.Length - 1; i >= 0; i--)
            {
                if (text[i] == '#')
                {
                    hasSequence = true;
                }
                else if (!text[i].IsSpaceOrTab())
                {
                    return false;
                }
                else if (hasSequence)
                {
                    return true;
                }
            }

            if (literal.IsFirstCharacterEscaped)
            {
                return false;
            }
        }

        return hasSequence && container == heading.Inline;
    }

    private static bool HasLineBreak(HeadingBlock heading)
    {
        if (heading.Inline is { } inline)
        {
            foreach (var lineBreak in inline.Descendants<LineBreakInline>())
            {
                // A line break that ends the heading does not split its text
                for (Inline? current = lineBreak; current is not null; current = current.Parent)
                {
                    if (current.NextSibling is not null)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
