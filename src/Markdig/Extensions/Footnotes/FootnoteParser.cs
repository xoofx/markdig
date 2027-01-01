// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Extensions.Footnotes;

/// <summary>
/// The block parser for a <see cref="Footnote"/>.
/// </summary>
/// <seealso cref="BlockParser" />
public class FootnoteParser : BlockParser
{
    /// <summary>
    /// The key used to store at the document level the pending <see cref="FootnoteGroup"/>
    /// </summary>
    private static readonly object DocumentKey = typeof(Footnote);

    /// <summary>
    /// Initializes a new instance of the FootnoteParser class.
    /// </summary>
    public FootnoteParser()
    {
        OpeningCharacters = ['['];
    }

    /// <summary>
    /// Attempts to open a block at the current parser position.
    /// </summary>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        return TryOpen(processor, false);
    }

    private BlockState TryOpen(BlockProcessor processor, bool isContinue)
    {
        // We expect footnote to appear only at document level and not indented more than a code indent block
        var currentContainer = processor.GetCurrentContainerOpened();
        if (processor.IsCodeIndent || (!isContinue && currentContainer.GetType() != typeof(MarkdownDocument)) || (isContinue && !(currentContainer is FootnoteGroup)))
        {
            return BlockState.None;
        }

        var saved = processor.Column;
        int start = processor.Start;
        if (!LinkHelper.TryParseLabel(ref processor.Line, false, out string? label, out SourceSpan labelSpan, out string? labelKey) || !label.StartsWith("^") || processor.CurrentChar != ':')
        {
            processor.GoToColumn(saved);
            return BlockState.None;
        }

        // Advance the column
        int deltaColumn = processor.Start - start;
        processor.Column += deltaColumn;

        processor.NextChar(); // Skip ':'

        var footnote = new Footnote(this)
        {
            Label = label,
            LabelSpan = labelSpan,
            Column = processor.Column,
            Span = new SourceSpan(processor.Start, processor.Line.End),
        };

        // Maintain a list of all footnotes at document level
        var footnotes = processor.Document.GetData(DocumentKey) as FootnoteGroup;
        if (footnotes == null)
        {
            footnotes = new FootnoteGroup(this);
            processor.Document.Add(footnotes);
            processor.Document.SetData(DocumentKey, footnotes);
            processor.Document.ProcessInlinesEnd += Document_ProcessInlinesEnd;
        }
        footnotes.Add(footnote);

        var linkRef = new FootnoteLinkReferenceDefinition(footnote)
        {
            CreateLinkInline = CreateLinkToFootnote,
            Line = processor.LineIndex,
            Column = saved,
            Span = new SourceSpan(start, processor.Start - 2), // account for ]:
            LabelSpan = labelSpan,
            Label = label
        };
        LinkHelper.SetLabelKey(footnote, label, labelKey);
        LinkHelper.SetLabelKey(linkRef, label, labelKey);
        processor.Document.SetLinkReferenceDefinition(footnote.Label, linkRef, true);
        processor.NewBlocks.Push(footnote);
        return BlockState.Continue;
    }

    /// <summary>
    /// Attempts to continue parsing the specified block.
    /// </summary>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        var footnote = (Footnote) block;

        if (processor.CurrentBlock == null || processor.CurrentBlock.IsBreakable)
        {
            if (processor.IsBlankLine)
            {
                footnote.IsLastLineEmpty = true;
                return BlockState.ContinueDiscard;
            }

            if (processor.Column == 0)
            {
                if (footnote.IsLastLineEmpty)
                {
                    // Close the current footnote
                    processor.Close(footnote);

                    // Parse any opening footnote
                    return TryOpen(processor);
                }

                // Make sure that consecutive footnotes without a blanklines are parsed correctly
                if (TryOpen(processor, true) == BlockState.Continue)
                {
                    processor.Close(footnote);
                    return BlockState.Continue;
                }
            }
        }
        footnote.IsLastLineEmpty = false;

        if (processor.IsCodeIndent)
        {
            processor.GoToCodeIndent();
        }

        return BlockState.Continue;
    }

    /// <summary>
    /// Add footnotes to the end of the document
    /// </summary>
    /// <param name="state">The processor.</param>
    /// <param name="inline">The inline.</param>
    private void Document_ProcessInlinesEnd(InlineProcessor state, Inline? inline)
    {
        var footnotes = (FootnoteGroup)state.Document.GetData(DocumentKey)!;
        // Remove the footnotes from the document and readd them at the end
        state.Document.Remove(footnotes);
        state.Document.Add(footnotes);
        state.Document.RemoveData(DocumentKey);

        footnotes.Sort(
            (leftObj, rightObj) =>
            {
                var left = (Footnote)leftObj;
                var right = (Footnote)rightObj;

                return left.Order.CompareTo(right.Order);
            });

        int linkIndex = 0;
        for (int i = 0; i < footnotes.Count; i++)
        {
            var footnote = (Footnote)footnotes[i];
            if (footnote.Order < 0)
            {
                // Remove this footnote if it doesn't have any links
                footnotes.RemoveAt(i);
                i--;
                continue;
            }

            // Insert all footnote backlinks
            var paragraphBlock = footnote.LastChild as ParagraphBlock;
            if (paragraphBlock is null)
            {
                paragraphBlock = new ParagraphBlock();
                footnote.Add(paragraphBlock);
            }

            paragraphBlock.Inline ??= new ContainerInline();

            foreach (var link in footnote.Links)
            {
                linkIndex++;
                link.Index = linkIndex;
                var backLink = new FootnoteLink(footnote)
                {
                    Index = linkIndex,
                    IsBackLink = true
                };
                paragraphBlock.Inline.AppendChild(backLink);
            }
        }
    }

    private static Inline CreateLinkToFootnote(InlineProcessor state, LinkReferenceDefinition linkRef, Inline? child)
    {
        var footnote = ((FootnoteLinkReferenceDefinition)linkRef).Footnote;
        if (footnote.Order < 0)
        {
            var footnotes = (FootnoteGroup)state.Document.GetData(DocumentKey)!;
            footnotes.CurrentOrder++;
            footnote.Order = footnotes.CurrentOrder;
        }

        var link = new FootnoteLink(footnote);
        footnote.Links.Add(link);

        return link;
    }
}
