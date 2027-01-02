// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Text;

using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Normalize.Inlines;

/// <summary>
/// A Normalize renderer for a <see cref="LineBreakInline"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{LineBreakInline}" />
public class LineBreakInlineRenderer : NormalizeObjectRenderer<LineBreakInline>
{
    /// <summary>
    /// Gets or sets a value indicating whether to render this softline break as a Normalize hardline break tag (&lt;br /&gt;)
    /// </summary>
    public bool RenderAsHardlineBreak { get; set; }

    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, LineBreakInline obj)
    {
        if (obj.IsHard)
        {
            renderer.Write(obj.IsBackslash ? "\\" : "  ");
        }
        renderer.WriteLine();

        // The line was indented or a lazy continuation when it would start a block on its own. Indented code cannot
        // interrupt a paragraph, so the indent keeps the line in it.
        if (StartsBlock(GetNextLine(obj)))
        {
            renderer.Write("    ");
        }
    }

    /// <summary>
    /// Gets the text up to the next line break, or an empty string if its first character cannot start a block.
    /// </summary>
    private static string GetNextLine(LineBreakInline lineBreak)
    {
        StringBuilder? line = null;
        for (var inline = lineBreak.NextSibling; inline is not null; inline = inline.NextSibling)
        {
            if (inline is LineBreakInline next)
            {
                if (next.IsHard && next.IsBackslash)
                {
                    line?.Append('\\');
                }
                break;
            }

            // Most continuation lines are plain text. Check the slice before allocating a string.
            const string markers = "#>-+*=_`~<01";
            if (line is null && inline is LiteralInline first && !first.Content.IsEmpty
                && (first.IsFirstCharacterEscaped || !markers.Contains(first.Content.CurrentChar)))
            {
                break;
            }

            string text = inline switch
            {
                LiteralInline literal => literal.IsFirstCharacterEscaped ? "\\" + literal.Content : literal.Content.ToString(),
                HtmlInline html => html.Tag,
                // Only the delimiters matter, as they can be a part of a code fence
                EmphasisInline emphasis => new string(emphasis.DelimiterChar, emphasis.DelimiterCount) + "x",
                _ => "x",
            };

            if (line is null)
            {
                if (text.Length == 0)
                {
                    continue;
                }
                if (!markers.Contains(text[0]))
                {
                    break;
                }
                line = new StringBuilder();
            }
            line.Append(text);

            // Closing delimiters are part of the line too. In a link, the ']'
            // makes an otherwise empty list marker nonempty.
            if (inline.NextSibling is null)
            {
                if (inline.Parent is EmphasisInline parent)
                {
                    line.Append(parent.DelimiterChar, parent.DelimiterCount);
                }
                else if (inline.Parent is LinkInline)
                {
                    line.Append(']');
                }
            }
        }

        return line?.ToString() ?? string.Empty;
    }

    private static bool StartsBlock(string line)
    {
        if (line.Length == 0)
        {
            return false;
        }

        char c = line[0];
        int run = 1;
        while (run < line.Length && line[run] == c)
        {
            run++;
        }

        // Only spaces and tabs count as indentation. Other whitespace is list content.
        bool HasContent(int offset)
        {
            while (offset < line.Length && line[offset].IsSpaceOrTab())
            {
                offset++;
            }
            return offset < line.Length;
        }

        bool IsListMarker(int length) => length < line.Length && line[length].IsSpaceOrTab() && HasContent(length + 1);

        switch (c)
        {
            case '>':
                return true;
            case '#':
                return run <= 6 && (run == line.Length || line[run].IsSpaceOrTab());
            case '`':
                return run >= 3 && line.IndexOf('`', run) < 0;
            case '~':
                return run >= 3;
            case '<':
                return HtmlBlockParser.TryGetInterruptingType(new StringSlice(line, 1, line.Length - 1), out _);
            case '0' or '1':
                // Only a list that starts with 1 can interrupt a paragraph
                int digits = c == '0' ? run : 0;
                return digits + 1 < line.Length && line[digits] == '1' && line[digits + 1] is '.' or ')' && IsListMarker(digits + 2);
            default:
                // The underline of a setext heading
                if (c is '-' or '=' && !HasContent(run))
                {
                    return true;
                }
                return (c is '-' or '+' or '*' && IsListMarker(1)) || (c is '-' or '*' or '_' && IsThematicBreak(line, c));
        }
    }

    private static bool IsThematicBreak(string line, char c)
    {
        int count = 0;
        foreach (char other in line)
        {
            if (other == c)
            {
                count++;
            }
            else if (!other.IsSpaceOrTab())
            {
                return false;
            }
        }
        return count >= 3;
    }
}
