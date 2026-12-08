// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax;

namespace Markdig.Parsers;

/// <summary>
/// Block parser for a <see cref="ParagraphBlock"/>.
/// </summary>
/// <seealso cref="BlockParser" />
public class ParagraphBlockParser : BlockParser
{
    /// <summary>
    /// Gets or sets a value indicating whether setext headings are parsed.
    /// </summary>
    public bool ParseSetextHeadings { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether setext headings are parsed.
    /// </summary>
    [Obsolete("Use ParseSetextHeadings instead.", error: false)]
    public bool ParseSetexHeadings
    {
        get => ParseSetextHeadings;
        set => ParseSetextHeadings = value;
    }

    /// <summary>
    /// Attempts to open a block at the current parser position.
    /// </summary>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        if (processor.IsBlankLine)
        {
            return BlockState.None;
        }

        // We continue trying to match by default
        var paragraph = new ParagraphBlock(this)
        {
            Column = processor.Column,
            Span = new SourceSpan(processor.Line.Start, processor.Line.End),
        };

        if (processor.TrackTrivia)
        {
            paragraph.LinesBefore = processor.TakeLinesBefore();
            paragraph.NewLine = processor.Line.NewLine;
        }

        processor.NewBlocks.Push(paragraph);
        return BlockState.Continue;
    }

    /// <summary>
    /// Attempts to continue parsing the specified block.
    /// </summary>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (processor.IsBlankLine)
        {
            return BlockState.BreakDiscard;
        }

        if (!processor.IsCodeIndent && ParseSetextHeadings)
        {
            return TryParseSetextHeading(processor, block);
        }
        block.NewLine = processor.Line.NewLine;
        block.UpdateSpanEnd(processor.Line.End);
        return BlockState.Continue;
    }

    /// <summary>
    /// Performs the close operation.
    /// </summary>
    public override bool Close(BlockProcessor processor, Block block)
    {
        if (block is ParagraphBlock paragraph)
        {
            ref var lines = ref paragraph.Lines;

            if (processor.TrackTrivia)
            {
                TryMatchLinkReferenceDefinitionTrivia(ref lines, processor, paragraph);
            }
            else
            {
                TryMatchLinkReferenceDefinition(ref lines, processor, paragraph);
            }

            int lineCount = lines.Count;

            // If Paragraph is empty, we can discard it
            if (lineCount == 0)
            {
                return false;
            }

            if (!processor.TrackTrivia)
            {
                for (int i = 0; i < lineCount; i++)
                {
                    lines.Lines[i].Slice.TrimStartSpaceOrTab();
                }
                lines.Lines[lineCount - 1].Slice.TrimEndSpaceOrTab();
            }
        }

        return true;
    }

    private BlockState TryParseSetextHeading(BlockProcessor state, Block block)
    {
        var line = state.Line;
        var sourcePosition = line.Start;
        int count = 0;
        char headingChar = GetHeadingChar(ref line, ref count);

        if (headingChar != 0)
        {
            var paragraph = (ParagraphBlock)block;

            bool foundLrd;
            if (state.TrackTrivia)
            {
                foundLrd = TryMatchLinkReferenceDefinitionTrivia(ref paragraph.Lines, state, paragraph);
            }
            else
            {
                foundLrd = TryMatchLinkReferenceDefinition(ref paragraph.Lines, state, paragraph);
            }

            // If we matched a LinkReferenceDefinition before matching the heading, and the remaining
            // lines are empty, we can early exit and remove the paragraph
            var parent = block.Parent;
            // A setext underline cannot be a lazy continuation line, so every container
            // around the paragraph must continue on this line
            bool isSetTextHeading = !state.IsLazy || !state.HasUnmatchedBlocks || !(parent is QuoteBlock || parent is ListItemBlock);
            if (!(foundLrd && paragraph.Lines.Count == 0) && isSetTextHeading)
            {
                // We discard the paragraph that will be transformed to a heading
                state.Discard(paragraph);

                while (state.CurrentChar == headingChar)
                {
                    state.NextChar();
                }

                int level = headingChar == '=' ? 1 : 2;

                var heading = new HeadingBlock(this)
                {
                    Column = paragraph.Column,
                    Span = new SourceSpan(paragraph.Span.Start, line.End),
                    Level = level,
                    Lines = paragraph.Lines,
                    IsSetext = true,
                    HeaderCharCount = count,
                };

                if (state.TrackTrivia)
                {
                    heading.LinesBefore = paragraph.LinesBefore;
                    heading.TriviaBefore = state.UseTrivia(sourcePosition - 1); // remove dashes
                    heading.TriviaAfter = new StringSlice(state.Line.Text, state.Start, line.End);
                    heading.NewLine = state.Line.NewLine;
                    heading.SetextNewline = paragraph.NewLine;
                }
                else
                {
                    // Trim like a paragraph: the trailing spaces of a line before the last one
                    // can make a hard line break
                    var lines = heading.Lines.Lines;
                    for (int i = 0; i < heading.Lines.Count; i++)
                    {
                        lines[i].Slice.TrimStartSpaceOrTab();
                    }
                    lines[heading.Lines.Count - 1].Slice.TrimEndSpaceOrTab();
                }

                // Remove the paragraph as a pending block
                state.NewBlocks.Push(heading);

                return BlockState.BreakDiscard;
            }
        }

        block.UpdateSpanEnd(state.Line.End);

        return BlockState.Continue;
    }

    private static char GetHeadingChar(ref StringSlice line, ref int count)
    {
        char headingChar = line.CurrentChar;

        if (headingChar == '=' || headingChar == '-')
        {
            count = line.CountAndSkipChar(headingChar);

            while (line.CurrentChar.IsSpaceOrTab())
            {
                line.NextChar();
            }

            if (line.IsEmpty)
            {
                return headingChar;
            }
        }

        return (char)0;
    }

    private static bool TryMatchLinkReferenceDefinition(ref StringLineGroup lines, BlockProcessor state, ParagraphBlock paragraph)
    {
        bool atLeastOneFound = false;

        while (true)
        {
            // If we have found a LinkReferenceDefinition, we can discard the previous paragraph
            var iterator = lines.ToCharIterator();
            if (LinkReferenceDefinition.TryParse(ref iterator, out LinkReferenceDefinition? linkReferenceDefinition))
            {
                state.Document.SetLinkReferenceDefinition(linkReferenceDefinition.Label!, linkReferenceDefinition, true);
                atLeastOneFound = true;

                // Correct the locations of each field
                linkReferenceDefinition.Line = lines.Lines[0].Line;

                linkReferenceDefinition.Span = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.Span);
                linkReferenceDefinition.LabelSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.LabelSpan);
                linkReferenceDefinition.UrlSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.UrlSpan);
                linkReferenceDefinition.TitleSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.TitleSpan);
                lines = iterator.Remaining();
            }
            else
            {
                break;
            }
        }

        UpdateStartOfRemainingParagraph(atLeastOneFound, ref lines, paragraph);
        return atLeastOneFound;
    }

    // The paragraph that remains after its link reference definitions starts at its first remaining line
    private static void UpdateStartOfRemainingParagraph(bool atLeastOneFound, ref StringLineGroup lines, ParagraphBlock paragraph)
    {
        if (atLeastOneFound && lines.Count > 0)
        {
            ref var firstLine = ref lines.Lines[0];
            paragraph.Line = firstLine.Line;
            paragraph.Column = firstLine.Column;
            paragraph.Span.Start = firstLine.Slice.Start;
        }
    }

    private static bool TryMatchLinkReferenceDefinitionTrivia(ref StringLineGroup lines, BlockProcessor state, ParagraphBlock paragraph)
    {
        bool atLeastOneFound = false;

        while (true)
        {
            // If we have found a LinkReferenceDefinition, we can discard the previous paragraph
            var iterator = lines.ToCharIterator();
            if (LinkReferenceDefinition.TryParseTrivia(
                ref iterator,
                out LinkReferenceDefinition? lrd,
                out SourceSpan triviaBeforeLabel,
                out SourceSpan labelWithTrivia,
                out SourceSpan triviaBeforeUrl,
                out SourceSpan unescapedUrl,
                out SourceSpan triviaBeforeTitle,
                out SourceSpan unescapedTitle,
                out SourceSpan triviaAfterTitle))
            {
                state.Document.SetLinkReferenceDefinition(lrd.Label!, lrd, false);
                lrd.Parent = null; // remove LRDG parent from lrd
                atLeastOneFound = true;

                // Correct the locations of each field
                lrd.Line = lines.Lines[0].Line;
                var text = lines.Lines[0].Slice.Text;

                triviaBeforeLabel = lines.ConvertToAbsoluteSpan(triviaBeforeLabel);
                labelWithTrivia = lines.ConvertToAbsoluteSpan(labelWithTrivia);
                triviaBeforeUrl = lines.ConvertToAbsoluteSpan(triviaBeforeUrl);
                unescapedUrl = lines.ConvertToAbsoluteSpan(unescapedUrl);
                triviaBeforeTitle = lines.ConvertToAbsoluteSpan(triviaBeforeTitle);
                unescapedTitle = lines.ConvertToAbsoluteSpan(unescapedTitle);
                triviaAfterTitle = lines.ConvertToAbsoluteSpan(triviaAfterTitle);
                lrd.Span = lines.ConvertToAbsoluteSpan(lrd.Span);
                lrd.TriviaBefore = new StringSlice(text, triviaBeforeLabel.Start, triviaBeforeLabel.End);
                lrd.LabelSpan = lines.ConvertToAbsoluteSpan(lrd.LabelSpan);
                lrd.LabelWithTrivia = new StringSlice(text, labelWithTrivia.Start, labelWithTrivia.End);
                lrd.TriviaBeforeUrl = new StringSlice(text, triviaBeforeUrl.Start, triviaBeforeUrl.End);
                lrd.UrlSpan = lines.ConvertToAbsoluteSpan(lrd.UrlSpan);
                lrd.UnescapedUrl = new StringSlice(text, unescapedUrl.Start, unescapedUrl.End);
                lrd.TriviaBeforeTitle = new StringSlice(text, triviaBeforeTitle.Start, triviaBeforeTitle.End);
                lrd.TitleSpan = lines.ConvertToAbsoluteSpan(lrd.TitleSpan);
                lrd.UnescapedTitle = new StringSlice(text, unescapedTitle.Start, unescapedTitle.End);
                lrd.TriviaAfter = new StringSlice(text, triviaAfterTitle.Start, triviaAfterTitle.End);
                // The blank lines before the paragraph go to its first definition
                lrd.LinesBefore = paragraph.LinesBefore;
                paragraph.LinesBefore = null;

                lines = iterator.Remaining();
                if (lines.Count == 0)
                {
                    state.LinesBefore = paragraph.LinesAfter; // ensure closed paragraph with linesafter placed back on stack
                }
                var index = paragraph.Parent!.IndexOf(paragraph);
                paragraph.Parent.Insert(index, lrd);
            }
            else
            {
                break;
            }
        }

        UpdateStartOfRemainingParagraph(atLeastOneFound, ref lines, paragraph);
        return atLeastOneFound;
    }

}
