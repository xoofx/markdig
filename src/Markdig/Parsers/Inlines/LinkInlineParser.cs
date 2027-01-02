// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Parsers.Inlines;

/// <summary>
/// An inline parser for <see cref="LinkInline"/>.
/// </summary>
/// <seealso cref="InlineParser" />
public class LinkInlineParser : InlineParser
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LinkInlineParser"/> class.
    /// </summary>
    public LinkInlineParser() : this(new LinkOptions())
    {

    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkInlineParser"/> class.
    /// </summary>
    public LinkInlineParser(LinkOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));
        OpeningCharacters = ['[', ']', '!'];
    }

    /// <summary>
    /// Gets or sets the options.
    /// </summary>
    public readonly LinkOptions Options;

    /// <summary>
    /// Attempts to match the parser at the current position.
    /// </summary>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        // The following methods are inspired by the "An algorithm for parsing nested emphasis and links"
        // at the end of the CommonMark specs.

        var c = slice.CurrentChar;

        var startPosition = processor.GetSourcePosition(slice.Start, out int line, out int column);

        bool isImage = false;
        if (c == '!')
        {
            isImage = true;
            c = slice.NextChar();
            if (c != '[')
            {
                return false;
            }
        }
        string? label;
        SourceSpan labelWithTriviaSpan = SourceSpan.Empty;
        switch (c)
        {
            case '[':
                // If this is not an image, we may have a reference link shortcut
                // so we try to resolve it here
                var saved = slice;

                if (LinkHelper.TryParseLabel(ref slice, false, out label, out var labelSpan, out var labelKey))
                {
                    labelWithTriviaSpan = labelSpan;
                    if (!processor.Document.ContainsLinkReferenceDefinition(label))
                    {
                        label = null;
                    }
                }
                slice = saved;

                // Else we insert a LinkDelimiter
                slice.SkipChar();
                var linkDelimiter = new LinkDelimiterInline(this)
                {
                    Type = DelimiterType.Open,
                    Label = label,
                    LabelSpan = processor.GetSourcePositionFromLocalSpan(labelSpan),
                    IsImage = isImage,
                    Span = new SourceSpan(startPosition, processor.GetSourcePosition(slice.Start - 1)),
                    Line = line,
                    Column = column
                };

                LinkHelper.SetLabelKey(linkDelimiter, label, labelKey);
                if (processor.TrackTrivia)
                {
                    linkDelimiter.LabelWithTrivia = new StringSlice(slice.Text, labelWithTriviaSpan.Start, labelWithTriviaSpan.End);
                }

                processor.Inline = linkDelimiter;
                return true;

            case ']':
                slice.SkipChar();
                if (processor.Inline != null)
                {
                    if (TryProcessLinkOrImage(processor, ref slice))
                    {
                        return true;
                    }
                }

                // If we don’t find one, we return a literal slice node ].
                // (Done after by the LiteralInline parser)
                return false;
        }

        // We don't have an emphasis
        return false;
    }

    private bool ProcessLinkReference(
        InlineProcessor state,
        StringSlice text,
        string label,
        string? labelKey,
        SourceSpan labelWithriviaSpan,
        bool isShortcut,
        SourceSpan labelSpan,
        LinkDelimiterInline parent,
        int endPosition,
        LocalLabel localLabel)
    {
        if (state.Document.GetLinkReferenceDefinitionGroupOrNull() is not { } references ||
            !references.TryGetParsed(label, labelKey, out var linkRef))
        {
            return false;
        }

        // A definition that requires its own brackets (such as a footnote) cannot
        // be targeted by a full reference link like [text][^label].
        if (localLabel == LocalLabel.Local && !linkRef.AllowFullReference)
        {
            return false;
        }

        // An implicit definition must not hijack a bracket nested inside a
        // still-open link, which would break the outer one.
        if (!linkRef.AllowResolutionInsideOpenLink && HasActiveAncestorLink(parent))
        {
            return false;
        }

        // Every use writes the address and title out again, so charge
        // their length against the document budget.
        var expansionSize = (linkRef.Url?.Length ?? 0) + (linkRef.Title?.Length ?? 0);
        if (!ReferenceExpansionBudget.TryCharge(state.Document, expansionSize))
        {
            return false;
        }

        Inline? link = null;
        // Try to use a callback directly defined on the LinkReferenceDefinition
        if (linkRef.CreateLinkInline != null)
        {
            link = linkRef.CreateLinkInline(state, linkRef, parent.FirstChild);
            link.Span = new SourceSpan(parent.Span.Start, endPosition);
            link.Line = parent.Line;
            link.Column = parent.Column;
        }

        // Create a default link if the callback was not found
        if (link is null)
        {
            // Inline Link
            var linkInline = new LinkInline()
            {
                Url = HtmlHelper.Unescape(linkRef.Url, removeBackSlash: false),
                Title = HtmlHelper.Unescape(linkRef.Title, removeBackSlash: false),
                Label = label,
                LabelSpan = labelSpan,
                UrlSpan = linkRef.UrlSpan,
                IsImage = parent.IsImage,
                IsShortcut = isShortcut,
                IsCollapsed = localLabel == LocalLabel.Empty,
                Reference = linkRef,
                Span = new SourceSpan(parent.Span.Start, endPosition),
                Line = parent.Line,
                Column = parent.Column,
            };

            LinkHelper.SetLabelKey(linkInline, label, labelKey);
            if (state.TrackTrivia)
            {
                linkInline.LabelWithTrivia = new StringSlice(text.Text, labelWithriviaSpan.Start, labelWithriviaSpan.End);
                linkInline.LinkRefDefLabel = linkRef.Label;
                linkInline.LinkRefDefLabelWithTrivia = linkRef.LabelWithTrivia;
                linkInline.LocalLabel = localLabel;
            }

            if (Options.OpenInNewWindow)
            {
                linkInline.GetAttributes().AddPropertyIfNotExist("target", "_blank");
            }

            link = linkInline;
        }

        if (link is ContainerInline containerLink)
        {
            var child = parent.FirstChild;
            if (child is null)
            {
                child = new LiteralInline()
                {
                    Content = StringSlice.Empty,
                    IsClosed = true,
                    // Not exact but we leave it like this
                    Span = parent.Span,
                    Line = parent.Line,
                    Column = parent.Column,
                };
                containerLink.AppendChild(child);
            }
            else
            {
                // Insert all child into the link
                while (child != null)
                {
                    var next = child.NextSibling;
                    child.Remove();
                    containerLink.AppendChild(child);
                    child = next;
                }
            }
        }

        link.IsClosed = true;

        // Process emphasis delimiters
        state.PostProcessInlines(0, link, null, false);

        state.Inline = link;

        return true;
    }

    private bool TryProcessLinkOrImage(InlineProcessor inlineState, ref StringSlice text)
    {
        LinkDelimiterInline? openParent = inlineState.Inline!.FirstParentOfType<LinkDelimiterInline>();

        if (openParent is null)
        {
            return false;
        }

        // If we do find one, but it’s not active,
        // we remove the inactive delimiter from the stack,
        // and return a literal text node ].
        if (!openParent.IsActive)
        {
            inlineState.Inline = new LiteralInline()
            {
                Content = new StringSlice("["),
                Span = openParent.Span,
                Line = openParent.Line,
                Column = openParent.Column,
            };
            openParent.ReplaceBy(inlineState.Inline);
            return false;
        }

        // If we find one and it’s active,
        // then we parse ahead to see if we have
        // an inline link/image, reference link/image,
        // compact reference link/image,
        // or shortcut reference link/image
        var parentDelimiter = openParent.Parent;
        var savedText = text;

        if (text.CurrentChar == '(')
        {
            LinkInline? link = null;

            if (inlineState.TrackTrivia)
            {
                link = TryParseInlineLinkTrivia(ref text, inlineState, openParent);
            }
            else
            {
                if (LinkHelper.TryParseInlineLink(ref text, out string? url, out string? title, out SourceSpan linkSpan, out SourceSpan titleSpan))
                {
                    // Inline Link
                    link = new LinkInline()
                    {
                        Url = HtmlHelper.Unescape(url, removeBackSlash: false),
                        Title = title is null ? null : HtmlHelper.Unescape(title, removeBackSlash: false),
                        IsImage = openParent.IsImage,
                        LabelSpan = openParent.LabelSpan,
                        UrlSpan = inlineState.GetSourcePositionFromLocalSpan(linkSpan),
                        TitleSpan = inlineState.GetSourcePositionFromLocalSpan(titleSpan),
                        Span = new SourceSpan(openParent.Span.Start, inlineState.GetSourcePosition(text.Start - 1)),
                        Line = openParent.Line,
                        Column = openParent.Column,
                    };
                }
            }

            if (link is not null)
            {
                openParent.ReplaceBy(link);
                // Notifies processor as we are creating an inline locally
                inlineState.Inline = link;

                // Process emphasis delimiters
                inlineState.PostProcessInlines(0, link, null, false);

                // If we have a link (and not an image),
                // we also set all [ delimiters before the opening delimiter to inactive.
                // (This will prevent us from getting links within links.)
                if (!openParent.IsImage)
                {
                    MarkParentAsInactive(parentDelimiter);
                }

                link.IsClosed = true;

                return true;
            }

            text = savedText;
        }

        var labelSpan = SourceSpan.Empty;
        string? label = null;
        bool isLabelSpanLocal = true;

        bool isShortcut = false;
        LocalLabel localLabel = LocalLabel.Local;
        // Handle Collapsed links
        if (text.CurrentChar == '[')
        {
            if (text.PeekChar() == ']')
            {
                label = openParent.Label;
                labelSpan = openParent.LabelSpan;
                isLabelSpanLocal = false;
                localLabel = LocalLabel.Empty;
                text.SkipChar(); // Skip [
                text.SkipChar(); // Skip ]
            }
        }
        else
        {
            localLabel = LocalLabel.None;
            label = openParent.Label;
            isShortcut = true;
        }

        string? labelKey = label is null ? null : LinkHelper.GetLabelKey(openParent, label);
        // Only a full reference reads a second label. A collapsed reference whose own label
        // is undefined must not take the brackets that follow it, as in [nope][][^1].
        if (label != null || (localLabel == LocalLabel.Local && LinkHelper.TryParseLabel(ref text, true, out label, out labelSpan, out labelKey)))
        {
            var labelWithTrivia = new SourceSpan(labelSpan.Start, labelSpan.End);
            if (isLabelSpanLocal)
            {
                labelSpan = inlineState.GetSourcePositionFromLocalSpan(labelSpan);
            }

            if (ProcessLinkReference(inlineState, text, label!, labelKey, labelWithTrivia, isShortcut, labelSpan, openParent, inlineState.GetSourcePosition(text.Start - 1), localLabel))
            {
                // Remove the open parent
                openParent.Remove();
                if (!openParent.IsImage)
                {
                    MarkParentAsInactive(parentDelimiter);
                }
                return true;
            }
        }

        // If a full reference [label][...] did not resolve, still resolve [label] as a
        // shortcut when its own definition cannot be targeted by a full reference (e.g. [^1][^2]).
        if (localLabel == LocalLabel.Local && !openParent.IsImage && openParent.Label is not null)
        {
            text = savedText;
            var openLabelKey = LinkHelper.GetLabelKey(openParent, openParent.Label);
            if (inlineState.Document.GetLinkReferenceDefinitionGroupOrNull() is { } references &&
                references.TryGetParsed(openParent.Label, openLabelKey, out var openLinkRef) &&
                !openLinkRef.AllowFullReference &&
                ProcessLinkReference(inlineState, text, openParent.Label, openLabelKey, SourceSpan.Empty, isShortcut: true, inlineState.GetSourcePositionFromLocalSpan(SourceSpan.Empty), openParent, inlineState.GetSourcePosition(text.Start - 1), LocalLabel.None))
            {
                openParent.Remove();
                MarkParentAsInactive(parentDelimiter);
                return true;
            }
        }

        // The brackets don't form a link, so the opening [ can't match a later ]
        // The opening [ will be transformed to a literal followed by all the children of the [

        var literal = new LiteralInline()
        {
            Span = openParent.Span,
            Content = new StringSlice(openParent.IsImage ? "![" : "[")
        };

        inlineState.Inline = openParent.ReplaceBy(literal);
        return false;

        static LinkInline? TryParseInlineLinkTrivia(ref StringSlice text, InlineProcessor inlineState, LinkDelimiterInline openParent)
        {
            if (LinkHelper.TryParseInlineLinkTrivia(
                ref text,
                out string? url,
                out SourceSpan unescapedUrlSpan,
                out string? title,
                out SourceSpan unescapedTitleSpan,
                out char titleEnclosingCharacter,
                out SourceSpan linkSpan,
                out SourceSpan titleSpan,
                out SourceSpan triviaBeforeLink,
                out SourceSpan triviaAfterLink,
                out SourceSpan triviaAfterTitle,
                out bool urlHasPointyBrackets))
            {
                var wsBeforeLink = new StringSlice(text.Text, triviaBeforeLink.Start, triviaBeforeLink.End);
                var wsAfterLink = new StringSlice(text.Text, triviaAfterLink.Start, triviaAfterLink.End);
                var wsAfterTitle = new StringSlice(text.Text, triviaAfterTitle.Start, triviaAfterTitle.End);
                var unescapedUrl = new StringSlice(text.Text, unescapedUrlSpan.Start, unescapedUrlSpan.End);
                var unescapedTitle = new StringSlice(text.Text, unescapedTitleSpan.Start, unescapedTitleSpan.End);

                return new LinkInline()
                {
                    TriviaBeforeUrl = wsBeforeLink,
                    Url = HtmlHelper.Unescape(url, removeBackSlash: false),
                    UnescapedUrl = unescapedUrl,
                    UrlHasPointyBrackets = urlHasPointyBrackets,
                    TriviaAfterUrl = wsAfterLink,
                    Title = HtmlHelper.Unescape(title, removeBackSlash: false),
                    UnescapedTitle = unescapedTitle,
                    TitleEnclosingCharacter = titleEnclosingCharacter,
                    TriviaAfterTitle = wsAfterTitle,
                    IsImage = openParent.IsImage,
                    LabelSpan = openParent.LabelSpan,
                    UrlSpan = inlineState.GetSourcePositionFromLocalSpan(linkSpan),
                    TitleSpan = inlineState.GetSourcePositionFromLocalSpan(titleSpan),
                    Span = new SourceSpan(openParent.Span.Start, inlineState.GetSourcePosition(text.Start - 1)),
                    Line = openParent.Line,
                    Column = openParent.Column,
                };
            }

            return null;
        }
    }

    /// <summary>
    /// Determines whether the delimiter is nested inside another link/image
    /// delimiter that may still resolve.
    /// </summary>
    private static bool HasActiveAncestorLink(LinkDelimiterInline delimiter)
    {
        var inline = delimiter.Parent;
        while (inline != null)
        {
            if (inline is LinkDelimiterInline { IsActive: true })
            {
                return true;
            }
            inline = inline.Parent;
        }
        return false;
    }

    private static void MarkParentAsInactive(Inline? inline)
    {
        while (inline != null)
        {
            if (inline is LinkDelimiterInline linkInline)
            {
                if (linkInline.IsImage)
                {
                    break;
                }

                linkInline.IsActive = false;
            }

            inline = inline.Parent;
        }
    }
}
