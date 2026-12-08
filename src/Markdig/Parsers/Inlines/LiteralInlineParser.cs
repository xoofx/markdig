// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Parsers.Inlines;

/// <summary>
/// An inline parser for parsing <see cref="LiteralInline"/>.
/// </summary>
/// <seealso cref="InlineParser" />
public sealed class LiteralInlineParser : InlineParser
{
    /// <summary>
    /// Represents the void type.
    /// </summary>
    public delegate void PostMatchDelegate(InlineProcessor processor, ref StringSlice slice);

    /// <summary>
    /// We don't expect the LiteralInlineParser to be instantiated a end-user, as it is part
    /// of the default parser pipeline (and should always be the last), working as a literal character
    /// collector.
    /// </summary>
    public LiteralInlineParser()
    {
    }

    /// <summary>
    /// Gets or sets the post match delegate called after the inline has been processed.
    /// </summary>
    public PostMatchDelegate? PostMatch { get; set; }

    /// <summary>
    /// Attempts to match the parser at the current position.
    /// </summary>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        return Match(processor, ref slice, searchPossibleMatches: false);
    }

    /// <summary>
    /// Matches a literal from the inline loop of <see cref="InlineProcessor"/>. When <paramref name="searchPossibleMatches"/>
    /// is <c>true</c>, the literal continues over opening characters at which no parser can match.
    /// </summary>
    internal bool Match(InlineProcessor processor, ref StringSlice slice, bool searchPossibleMatches)
    {
        string text = slice.Text;

        // PostMatch expects to be called at every opening character. A caller of the public Match expects the
        // literal to stop at the next opening character, as the search would make it longer.
        int nextStart = searchPossibleMatches && PostMatch is null
            ? processor.Parsers.IndexOfOpeningCharacterThatMayMatch(processor, text, slice.Start + 1, slice.End)
            : processor.Parsers.IndexOfOpeningCharacter(text, slice.Start + 1, slice.End);
        int length;

        if ((uint)nextStart >= (uint)text.Length)
        {
            nextStart = slice.End + 1;
            length = nextStart - slice.Start;
        }
        else
        {
            // Remove line endings if the next char is a new line
            length = nextStart - slice.Start;

            if (!processor.TrackTrivia)
            {
                if (text[nextStart] is '\n' or '\r')
                {
                    int end = nextStart - 1;
                    while (length > 0 && text[end].IsSpace())
                    {
                        length--;
                        end--;
                    }
                }
            }
        }

        // The LiteralInlineParser is always matching (at least an empty string)
        var endPosition = slice.Start + length - 1;

        if (processor.Inline is { } previousInline
            && !previousInline.IsContainer
            && processor.Inline is LiteralInline previousLiteral
            && ReferenceEquals(previousLiteral.Content.Text, slice.Text)
            && previousLiteral.Content.End + 1 == slice.Start)
        {
            previousLiteral.Content.End = endPosition;
            previousLiteral.Span.End = processor.GetSourcePosition(endPosition);
        }
        else
        {
            // Create a new LiteralInline only if it is not empty
            var newSlice = length > 0 ? new StringSlice(slice.Text, slice.Start, endPosition) : StringSlice.Empty;
            if (!newSlice.IsEmpty)
            {
                processor.Inline = new LiteralInline
                {
                    Content = length > 0 ? newSlice : StringSlice.Empty,
                    Span = new SourceSpan(processor.GetSourcePosition(slice.Start, out int line, out int column), processor.GetSourcePosition(endPosition)),
                    Line = line,
                    Column = column,
                };
            }
        }

        slice.Start = nextStart;

        // Call only PostMatch if necessary
        if (processor.Inline is LiteralInline)
        {
            PostMatch?.Invoke(processor, ref slice);
        }

        return true;
    }
}
