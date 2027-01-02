// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Renderers.Html;
using Markdig.Syntax.Inlines;
using System.Buffers;
using System.Diagnostics;

namespace Markdig.Extensions.AutoLinks;

/// <summary>
/// The inline parser used to for autolinks.
/// </summary>
/// <seealso cref="InlineParser" />
public class AutoLinkParser : InlineParser
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AutoLinkParser"/> class.
    /// </summary>
    public AutoLinkParser(AutoLinkOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));

        OpeningCharacters =
        [
            'h', // for http:// and https://
            'f', // for ftp://
            'm', // for mailto:
            't', // for tel:
            'w', // for www.
        ];

        _validPreviousCharacters = SearchValues.Create(options.ValidPreviousCharacters);
    }

    /// <summary>
    /// Gets or sets the options.
    /// </summary>
    public readonly AutoLinkOptions Options;

    private readonly SearchValues<char> _validPreviousCharacters;

    internal override bool KeepsOpenContainers => GetType() == typeof(AutoLinkParser);

    /// <summary>
    /// Attempts to match the parser at the current position.
    /// </summary>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        return (PrecheckMatch(slice) || IsStartOfTableCell(processor, slice)) && MatchCore(processor, ref slice);
    }

    // The opening characters are common letters, so the literal parser asks for the possible matches where it would
    // otherwise stop at each of them. A derived parser can override Match, so only this exact type offers the search.
    internal override bool CanSearchPossibleMatch => GetType() == typeof(AutoLinkParser);

    internal override int IndexOfPossibleMatch(string text, int start, int end)
    {
        // A link starts with "www." or with a scheme and its ':'. Both characters are rare in prose, unlike the
        // opening characters.
        int position = start;

        while (position <= end)
        {
            int anchor = text.AsSpan(position, end - position + 1).IndexOfAny(':', 'w');
            if (anchor < 0)
            {
                break;
            }

            anchor += position;
            int candidate = anchor;

            if (text[anchor] == ':')
            {
                ReadOnlySpan<char> scheme = text.AsSpan(start, anchor - start);
                candidate = scheme.EndsWith("http", StringComparison.Ordinal) ? anchor - 4
                    : scheme.EndsWith("https", StringComparison.Ordinal) ? anchor - 5
                    : scheme.EndsWith("mailto", StringComparison.Ordinal) ? anchor - 6
                    : scheme.EndsWith("ftp", StringComparison.Ordinal) ? anchor - 3
                    : scheme.EndsWith("tel", StringComparison.Ordinal) ? anchor - 3
                    : -1;
            }
            else if (anchor == end || text[anchor + 1] != 'w')
            {
                candidate = -1;
            }

            // The parser is only tried at its opening characters, which may not include every scheme
            if (candidate >= 0 && Array.IndexOf(OpeningCharacters!, text[candidate]) >= 0 &&
                PrecheckMatch(new StringSlice(text, candidate, end)))
            {
                return candidate;
            }

            position = anchor + 1;
        }

        return -1;
    }

    private bool PrecheckMatch(in StringSlice slice)
    {
        if (!StartsWithLinkPrefix(slice))
        {
            return false;
        }

        // Previous char must be a whitespace or a punctuation
        var previousChar = slice.PeekCharExtra(-1);
        return previousChar.IsWhiteSpaceOrZero() || _validPreviousCharacters.Contains(previousChar);
    }

    private static bool StartsWithLinkPrefix(in StringSlice slice)
    {
        ReadOnlySpan<char> span = slice.AsSpan();

        Debug.Assert(span[0] is 'h' or 'f' or 'm' or 't' or 'w');

        // Precheck URL before the previous char, as it rejects almost every word. These comparisons are almost never
        // true, which the CPU predicts better than a switch on the first letter.
        return span.StartsWith("https://", StringComparison.Ordinal) ||
            span.StartsWith("http://", StringComparison.Ordinal) ||
            span.StartsWith("www.", StringComparison.Ordinal) || // We won't match http:/www. or /www.xxx
            span.StartsWith("ftp://", StringComparison.Ordinal) ||
            span.StartsWith("mailto:", StringComparison.Ordinal) ||
            span.StartsWith("tel:", StringComparison.Ordinal);
    }

    /// <summary>
    /// A link can follow the pipe that starts its table cell without a space.
    /// </summary>
    private bool IsStartOfTableCell(InlineProcessor processor, in StringSlice slice)
    {
        if (slice.PeekCharExtra(-1) != '|' || !StartsWithLinkPrefix(slice))
        {
            return false;
        }

        // With the GFM rules each cell is a leaf block, otherwise the cells are made from the inlines of a paragraph
        return processor.Block!.Parser is GfmPipeTableParser
            ? processor.Inline is null
            : processor.Inline is PipeTableDelimiterInline && IsInPipeTable(processor, slice);
    }

    private bool IsInPipeTable(InlineProcessor processor, in StringSlice slice)
    {
        var state = GetState(processor);
        int start = state.TableStart ??= processor.Parsers.FindExact<PipeTableParser>()?.FindTableStart(processor, slice.Text) ?? int.MaxValue;
        return slice.Start >= start;
    }

    /// <summary>
    /// Gets the end of the text that a link can use: a link in a table ends before the pipe that ends its cell.
    /// </summary>
    private int GetMaximumLinkEnd(InlineProcessor processor, in StringSlice slice)
    {
        bool isEscaped = false;
        for (int i = slice.Start; i <= slice.End; i++)
        {
            char c = slice.Text[i];
            if (LinkHelper.IsEndOfUri(c, isAutoLink: true))
            {
                break;
            }

            if (c == '|' && !isEscaped)
            {
                return IsInPipeTable(processor, slice) ? i - 1 : slice.End;
            }

            isEscaped = c == '\\' && !isEscaped;
        }

        return slice.End;
    }

    private bool MatchCore(InlineProcessor processor, ref StringSlice slice)
    {
        char c = slice.CurrentChar;
        var startPosition = slice.Start;

        // We don't bother disposing the builder as it'll realistically never grow beyond the initial stack size.
        var pendingEmphasis = new ValueStringBuilder(stackalloc char[32]);

        // Check that an autolink is possible in the current context
        if (!IsAutoLinkValidInCurrentContext(processor, ref pendingEmphasis))
        {
            return false;
        }

        // Parse URL
        var urlSlice = new StringSlice(slice.Text, slice.Start, GetMaximumLinkEnd(processor, slice));
        if (!LinkHelper.TryParseUrl(ref urlSlice, out string? link, out _, true))
        {
            return false;
        }
        slice.Start = urlSlice.Start;

        // If we have any pending emphasis, remove any pending emphasis characters from the end of the link
        if (pendingEmphasis.Length > 0)
        {
            for (int i = link.Length - 1; i >= 0; i--)
            {
                if (pendingEmphasis.AsSpan().Contains(link[i]))
                {
                    slice.Start--;
                }
                else
                {
                    if (i < link.Length - 1)
                    {
                        link = link.Substring(0, i + 1);
                    }
                    break;
                }
            }
        }

        int domainOffset = 0;

        // Post-check URL
        switch (c)
        {
            case 'h':
                if (string.Equals(link, "http://", StringComparison.Ordinal) ||
                    string.Equals(link, "https://", StringComparison.Ordinal))
                {
                    return false;
                }
                domainOffset = link[4] == 's' ? 8 : 7; // https:// or http://
                break;

            case 'w':
                domainOffset = 4; // www.
                break;

            case 'f':
                if (string.Equals(link, "ftp://", StringComparison.Ordinal))
                {
                    return false;
                }
                domainOffset = 6; // ftp://
                break;

            case 't':
                if (string.Equals(link, "tel", StringComparison.Ordinal) ||
                    string.Equals(link, "tel:", StringComparison.Ordinal))
                {
                    return false;
                }
                break;

            case 'm':
                int atIndex = link.IndexOf('@');
                if (atIndex == -1 ||
                    atIndex == 7) // mailto:@ - no email part
                {
                    return false;
                }
                domainOffset = atIndex + 1;
                break;
        }

        // Do not need to check if a telephone number is a valid domain
        if (c != 't' && !LinkHelper.IsValidDomain(link, domainOffset, Options.AllowDomainWithoutPeriod))
        {
            return false;
        }

        var inline = new LinkInline()
        {
            Span =
            {
                Start = processor.GetSourcePosition(startPosition, out int line, out int column),
            },
            Line = line,
            Column = column,
            Url = c == 'w' ? ((Options.UseHttpsForWWWLinks ? "https://" : "http://") + link) : link,
            IsClosed = true,
            IsAutoLink = true,
        };

        int skipFromBeginning = c switch
        {
            'm' => 7, // For mailto: skip "mailto:" for content
            't' => 4, // Same but for tel:
            _ => 0
        };

        // A GFM cell may have removed pipe escapes before inline parsing.
        inline.Span.End = processor.PreciseSourceLocation
            ? processor.GetSourcePosition(startPosition + link.Length - 1)
            : inline.Span.Start + link.Length - 1;
        inline.UrlSpan = inline.Span;
        inline.AppendChild(new LiteralInline()
        {
            Span = inline.Span,
            Line = line,
            Column = column,
            Content = new StringSlice(slice.Text, startPosition + skipFromBeginning, startPosition + link.Length - 1),
            IsClosed = true
        });
        processor.Inline = inline;

        if (Options.OpenInNewWindow)
        {
            inline.GetAttributes().AddPropertyIfNotExist("target", "_blank");
        }

        return true;
    }

    private bool IsAutoLinkValidInCurrentContext(InlineProcessor processor, ref ValueStringBuilder pendingEmphasis)
    {
        // Check that we don't have any pending brackets opened (where we could have a possible markdown link)
        // NOTE: This assume that [ and ] are used for links, otherwise autolink will not work properly
        // It only walks the parents, so it comes before the walk over the previous siblings.
        var currentInline = processor.Inline;
        int countBrackets = 0;
        while (currentInline != null)
        {
            if (currentInline is LinkDelimiterInline linkDelimiterInline && linkDelimiterInline.IsActive)
            {
                if (linkDelimiterInline.Type == DelimiterType.Open)
                {
                    countBrackets++;
                }
                else if (linkDelimiterInline.Type == DelimiterType.Close)
                {
                    countBrackets--;
                }
            }
            else
            {
                // Record all pending characters for emphasis
                if (currentInline is EmphasisDelimiterInline emphasisDelimiter)
                {
                    if (!pendingEmphasis.AsSpan().Contains(emphasisDelimiter.DelimiterChar))
                    {
                        pendingEmphasis.Append(emphasisDelimiter.DelimiterChar);
                    }
                }
            }
            currentInline = currentInline.Parent;
        }

        return countBrackets <= 0 && !IsInsideHtmlLink(processor);
    }

    /// <summary>
    /// Finds whether a pending <c>&lt;a&gt;</c> HtmlInline comes before the current inline, by walking its previous
    /// siblings and parents up to the first <c>&lt;a</c> or <c>&lt;/a</c> tag.
    /// </summary>
    private bool IsInsideHtmlLink(InlineProcessor processor)
    {
        var startInline = processor.Inline;
        if (startInline is null)
        {
            return false;
        }

        // The walk stops at the start of the previous walk of the same leaf block, if it reaches it, and takes its
        // result: the inlines before it do not change while the leaf is parsed, so a paragraph full of links is
        // walked once instead of once per link. The start of a walk that is later moved into a closed link is not
        // reached any more, and the walk then goes on to the start of the leaf.
        var state = GetState(processor);
        bool isInsideHtmlLink = false;
        var currentInline = startInline;
        while (currentInline != null)
        {
            if (ReferenceEquals(currentInline, state.HtmlLinkWalkStart))
            {
                isInsideHtmlLink = state.IsInsideHtmlLink;
                break;
            }

            if (currentInline is HtmlInline htmlInline)
            {
                // If we have a </a> we don't expect nested <a>
                if (htmlInline.Tag.StartsWith("</a", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }

                // If there is a pending <a>, we can't allow a link
                if (htmlInline.Tag.StartsWith("<a", StringComparison.OrdinalIgnoreCase))
                {
                    isInsideHtmlLink = true;
                    break;
                }
            }

            // Check previous sibling and parents in the tree
            currentInline = currentInline.PreviousSibling ?? currentInline.Parent;
        }

        state.HtmlLinkWalkStart = startInline;
        state.IsInsideHtmlLink = isInsideHtmlLink;
        return isInsideHtmlLink;
    }

    private LeafState GetState(InlineProcessor processor)
    {
        if (processor.ParserStates[Index] is not LeafState state)
        {
            processor.ParserStates[Index] = state = new LeafState();
        }

        return state;
    }

    /// <summary>
    /// What is known about the leaf block being parsed.
    /// </summary>
    private sealed class LeafState
    {
        public Inline? HtmlLinkWalkStart;

        public bool IsInsideHtmlLink;

        public int? TableStart;
    }
}
