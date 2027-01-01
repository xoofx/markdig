// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using System.Linq;

using Markdig.Extensions.Footnotes;
using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Parsers.Inlines;
using Markdig.Renderers.Html;
using Markdig.Syntax.Inlines;

namespace Markdig.Syntax;

/// <summary>
/// Implementation of <see cref="MarkdownObjectExtensions.CompleteOpenElements"/>.
/// </summary>
internal static class OpenElements
{
    private static readonly object CompletedKey = new();

    public static void Complete(MarkdownDocument document, string markdown)
    {
        if (document.ContainsData(CompletedKey))
        {
            return;
        }

        var leaf = FindLastLeaf(document);
        if (leaf is null || !IsOpenTail(leaf, markdown))
        {
            return;
        }

        document.SetData(CompletedKey, CompletedKey);
        if (leaf is ThematicBreakBlock { ThematicChar: '*' or '_', ThematicCharCount: <= 4, Content.NewLine: NewLine.None })
        {
            // Can still become emphasis (e.g. `***both***` or `* ***both***`)
            leaf.Parent!.Remove(leaf);
            return;
        }

        if (leaf is not (ParagraphBlock or HeadingBlock) || leaf.Inline is not { } root)
        {
            return;
        }

        if (leaf is HeadingBlock { IsSetext: true } heading)
        {
            // A single `-` below a text can still become a list item
            if (heading is { Level: 2, HeaderCharCount: 1 })
            {
                heading.Inline = null;
                var paragraph = new ParagraphBlock { Inline = root, Span = heading.Span, Line = heading.Line, Column = heading.Column };
                if (heading.TryGetAttributes() is { } attributes)
                {
                    attributes.Id = null;
                    paragraph.SetAttributes(attributes);
                }
                heading.ReplaceBy(paragraph);
            }
            return;
        }

        // The links back from a footnote and a tracked line break come after the text
        Stack<Inline>? suffix = null;
        while (root.LastChild is FootnoteLink { IsBackLink: true } or LineBreakInline)
        {
            var last = root.LastChild;
            last.Remove();
            suffix ??= new Stack<Inline>();
            suffix.Push(last);
        }

        while (root.LastChild is LinkDelimiterInline delimiter)
        {
            delimiter.ReplaceByLiteral();
        }

        if (IsOpenTask(leaf, root))
        {
            root.Clear();
        }

        CompleteCode(leaf, root);
        CompleteLinks(leaf, root);
        RemoveTrailingMarkers(root);
        CompleteEmphasis(root);

        while (suffix is { Count: > 0 })
        {
            root.AppendChild(suffix.Pop());
        }
    }

    private static bool IsOpenTail(LeafBlock leaf, string markdown)
    {
        int end = leaf.Span.End;
        if (leaf.Parent is TableCell)
        {
            // A pipe table's cell span can stop at an unmatched '[' instead of its label text.
            var last = leaf.Inline?.LastChild;
            while (last is LinkDelimiterInline { LastChild: { } child })
            {
                end = Math.Max(end, child.Span.End);
                last = child;
            }
        }

        if (leaf.Span.IsEmpty || (uint)end >= (uint)markdown.Length)
        {
            return false;
        }

        var suffix = markdown.AsSpan(end + 1);
        if (suffix.IsEmpty || leaf is not ParagraphBlock)
        {
            return suffix.IsEmpty;
        }

        // One line ending can continue a paragraph, but not a heading or table cell.
        // Another blank line or a closing container marker ends the previous block.
        return leaf.Parent is TableCell
            ? suffix.Trim(" \t".AsSpan()).IsEmpty
            : suffix is "\n" or "\r" or "\r\n";
    }

    private static LeafBlock? FindLastLeaf(ContainerBlock container)
    {
        Block? last = container;
        while (last is ContainerBlock parent)
        {
            last = null;
            for (int i = parent.Count - 1; i >= 0; i--)
            {
                var child = parent[i];
                // Extensions add blocks that are not in the source, such as the missing cells of a table row
                if (child.Span.IsEmpty && child is not (TableRow or Footnote))
                {
                    continue;
                }

                // Footnotes are moved to the end of the document
                if (last is null || child.Span.End > last.Span.End)
                {
                    last = child;
                }
                if (child is not (FootnoteGroup or Footnote))
                {
                    break;
                }
            }
        }
        return last as LeafBlock;
    }

    /// <summary>
    /// Returns true for <c>- [x</c>, which can still become the check box <c>- [x]</c>.
    /// </summary>
    private static bool IsOpenTask(LeafBlock leaf, ContainerInline root)
        => leaf.Parent is ListItemBlock
            && root.FirstChild is LiteralInline { IsFirstCharacterEscaped: false } bracket && bracket.Content.AsSpan() is "["
            && bracket.NextSibling is LiteralInline { NextSibling: null } text && text.Content.AsSpan() is "x" or "X";

    private static void CompleteCode(LeafBlock leaf, ContainerInline root)
    {
        foreach (var literal in root.Descendants<LiteralInline>())
        {
            int start = GetUnescapedStart(literal);
            int index = literal.Content.AsSpan().Slice(start - literal.Content.Start).IndexOf('`');
            if (index < 0 || !IsInEmphasisOnly(literal, root))
            {
                continue;
            }

            // The parser has read the text after the backticks as Markdown, so take it from the source
            index += start;
            var source = GetSourceText(literal, index, GetSourceEnd(leaf, root, literal));
            var code = source.TrimStart('`');
            int delimiterCount = source.Length - code.Length;
            var trimmedCode = code.TrimEnd('`');
            if (code.Length - trimmedCode.Length < delimiterCount)
            {
                code = trimmedCode;
            }

            for (Inline inline = literal; inline != root; inline = inline.Parent!)
            {
                RemoveNextSiblings(inline);
            }

            if (!code.IsWhiteSpace())
            {
                literal.InsertAfter(new CodeInline(CodeInlineParser.ReplaceNewLines(code)) { Delimiter = '`', DelimiterCount = delimiterCount });
            }
            TrimEndAt(literal, index);
            return;
        }
    }

    private static bool IsInEmphasisOnly(Inline inline, ContainerInline root)
    {
        var parent = inline.Parent;
        while (parent is EmphasisInline)
        {
            parent = parent.Parent;
        }
        return parent == root;
    }

    private static void CompleteLinks(LeafBlock leaf, ContainerInline root)
    {
        Stack<LiteralInline>? openBrackets = null;
        int? sourceEnd = null;
        int checkedEnd = 0;
        for (var child = root.FirstChild; child is not null; child = child.NextSibling)
        {
            if (IsLink(child) || (child is EmphasisInline emphasis && emphasis.Descendants<LinkInline>().Any(IsLink)))
            {
                // A link can't contain another link, so the brackets before it are text, but the text of an image can contain a link
                while (openBrackets is { Count: > 0 } && openBrackets.Peek().Content.CurrentChar == '[')
                {
                    openBrackets.Pop();
                }
                continue;
            }

            if (child is not LiteralInline literal)
            {
                continue;
            }

            if (!literal.IsFirstCharacterEscaped && literal.Content.AsSpan() is "[" or "![")
            {
                openBrackets ??= new Stack<LiteralInline>();
                openBrackets.Push(literal);
                continue;
            }

            for (int i = GetUnescapedStart(literal); i <= literal.Content.End && openBrackets is { Count: > 0 }; i++)
            {
                if (literal.Content.Text[i] != ']')
                {
                    continue;
                }

                var openBracket = openBrackets.Pop();
                if (i < checkedEnd)
                {
                    continue;
                }

                sourceEnd ??= GetSourceEnd(leaf, root, literal);
                int length = CheckLinkTarget(GetSourceText(literal, i + 1, sourceEnd.Value));
                if (length >= 0)
                {
                    checkedEnd = i + 1 + length;
                    continue;
                }

                RemoveNextSiblings(literal);
                TrimEndAt(literal, i);
                openBrackets.Push(openBracket);
                RemoveOpenBrackets(openBrackets);
                return;
            }
        }

        if (openBrackets is not null)
        {
            RemoveOpenBrackets(openBrackets);
        }
    }

    private static bool IsLink(Inline inline) => inline is LinkInline { IsImage: false, IsAutoLink: false };

    private static void RemoveOpenBrackets(Stack<LiteralInline> openBrackets)
    {
        while (openBrackets.Count > 0)
        {
            var openBracket = openBrackets.Pop();
            if (openBracket.Content.CurrentChar == '!')
            {
                RemoveNextSiblings(openBracket);
            }
            openBracket.Remove();
        }
    }

    /// <summary>
    /// Returns -1 if the text is an open link target, otherwise the number of characters that don't have to be checked again.
    /// </summary>
    private static int CheckLinkTarget(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            return -1;
        }

        if (text[0] == '[')
        {
            // A label can have spaces, but text such as `a[i][j is` is more common
            int labelEnd = text.IndexOfAny(']', ' ', '\n');
            return labelEnd < 0 || (labelEnd == text.Length - 1 && text[labelEnd] == ']') ? -1 : 0;
        }

        if (text[0] != '(')
        {
            return 0;
        }

        var rest = text.Slice(1).TrimStart();
        int checkedLength = 0;
        if (rest.StartsWith('<'))
        {
            int urlLength = rest.Slice(1).IndexOfAny('<', '>', '\n');
            if (urlLength < 0)
            {
                return -1;
            }

            rest = rest.Slice(urlLength + 1);
            if (rest[0] != '>')
            {
                return 0;
            }
        }
        else
        {
            int urlEnd = rest.IndexOfAny(' ', '\t', '\n');
            if (urlEnd < 0)
            {
                return -1;
            }

            // The other brackets in the URL have the same end
            rest = rest.Slice(urlEnd);
            checkedLength = text.Length - rest.Length;
        }

        rest = rest.Slice(1).TrimStart();
        if (rest.IsEmpty)
        {
            return -1;
        }

        char titleStart = rest[0];
        if (titleStart is not ('"' or '\'' or '('))
        {
            return checkedLength;
        }

        rest = rest.Slice(1);
        int titleEnd = titleStart == '(' ? rest.IndexOfAny('(', ')') : rest.IndexOf(titleStart);
        if (titleEnd < 0)
        {
            return -1;
        }
        return rest[titleEnd] != '(' && rest.Slice(titleEnd + 1).IsWhiteSpace() ? -1 : checkedLength;
    }

    private static void RemoveTrailingMarkers(ContainerInline root)
    {
        while (root.LastChild is LiteralInline literal)
        {
            int start = GetUnescapedStart(literal);
            int end = literal.Content.End + 1;
            while (end > start && literal.Content.Text[end - 1] is '*' or '_' or '~')
            {
                end--;
            }

            if (end > literal.Content.Start)
            {
                literal.Content.End = end - 1;
                return;
            }
            literal.Remove();
        }
    }

    private static void CompleteEmphasis(ContainerInline root)
    {
        // The parser matches a closing marker with the last opening one, so start from the end.
        // Opening each marker only once limits the depth of the tree.
        int completed = 0;
        Inline? previous;
        for (var child = root.LastChild; child is not null; child = previous)
        {
            previous = child.PreviousSibling;
            if (child is not LiteralInline literal || !IsMarker(literal, out char c, out int count))
            {
                continue;
            }

            // The first half of a closing marker has been received (e.g. `**bold*`)
            if (count == 1 && literal.NextSibling is EmphasisInline { DelimiterCount: 1, NextSibling: null } half && half.DelimiterChar == c)
            {
                half.DelimiterCount = 2;
                literal.Remove();
                continue;
            }

            int flag = 1 << (count + (c switch { '*' => 0, '_' => 4, _ => 8 }));
            if ((completed & flag) != 0 || !CanOpenEmphasis(literal, c, count))
            {
                continue;
            }
            completed |= flag;

            var emphasis = new EmphasisInline { DelimiterChar = c, DelimiterCount = count == 2 ? 2 : 1 };
            var parent = emphasis;
            if (count == 3)
            {
                parent = new EmphasisInline { DelimiterChar = c, DelimiterCount = 2 };
                emphasis.AppendChild(parent);
            }

            while (literal.NextSibling is { } next)
            {
                next.Remove();
                parent.AppendChild(next);
            }
            literal.ReplaceBy(emphasis);
        }
    }

    private static bool IsMarker(LiteralInline literal, out char c, out int count)
    {
        // The parser replaces an unmatched marker by a closed literal
        c = literal.Content.CurrentChar;
        count = literal.Content.Length;
        return literal.IsClosed && count <= 3 && c is '*' or '_' or '~';
    }

    private static bool CanOpenEmphasis(LiteralInline literal, char c, int count)
    {
        if (c == '~' && count != 2)
        {
            return false;
        }

        int before = -1;
        while (literal.Content.PeekCharExtra(before) == c)
        {
            before--;
        }

        int after = count;
        while (literal.Content.PeekCharExtra(after) == c)
        {
            after++;
        }

        CharHelper.CheckOpenCloseDelimiter(
            literal.Content.PeekRuneExtra(before),
            literal.Content.PeekRuneExtra(after),
            enableWithinWord: c != '_',
            allowPunctuationExceptions: c == '~',
            out bool canOpen,
            out bool canClose);

        // A single character that could also close is more often text (e.g. `5*3` or `COUNT(*)`)
        return canOpen && (count > 1 || !canClose);
    }

    private static int GetUnescapedStart(LiteralInline literal)
        => literal.Content.Start + (literal.IsFirstCharacterEscaped && !literal.Content.IsEmpty ? 1 : 0);

    private static int GetSourceEnd(LeafBlock leaf, ContainerInline root, LiteralInline literal)
    {
        if (leaf.Parent is not TableCell { Parser: not GridTableParser })
        {
            return leaf.Span.End;
        }

        // In a pipe table, the text of a cell can be the text of the whole table, which doesn't start at the same position as the document.
        // Some literals have another text, such as an emoji.
        string text = literal.Content.Text;
        int end = root.Descendants<LiteralInline>().Last(other => ReferenceEquals(other.Content.Text, text)).Content.End;
        var rest = text.AsSpan(end + 1);
        int length = rest.IndexOfAny('|', '\r', '\n');
        return end + rest.Slice(0, length < 0 ? rest.Length : length).TrimEnd().Length;
    }

    private static ReadOnlySpan<char> GetSourceText(LiteralInline literal, int start, int sourceEnd)
    {
        // The text of a block with one line is the whole document, otherwise it is only the lines of the block
        string text = literal.Content.Text;
        int end = Math.Max(literal.Content.End, Math.Min(text.Length - 1, sourceEnd));
        return text.AsSpan(start, end + 1 - start);
    }

    private static void TrimEndAt(LiteralInline literal, int index)
    {
        literal.Content.End = index - 1;
        if (literal.Content.IsEmpty)
        {
            literal.Remove();
        }
    }

    private static void RemoveNextSiblings(Inline inline)
    {
        while (inline.NextSibling is { } next)
        {
            next.Remove();
        }
    }
}
